<#
.SYNOPSIS
  E2E real del módulo de contabilidad: API .NET + SQL Server (contenedor digipac-sqlserver) + migraciones + seed.

.DESCRIPTION
  1. Crea una base aislada (DIGIPAC_E2E por omisión) en el SQL Server de docker compose; nunca toca LOGAPI_CON.
  2. Arranca la API local con migraciones al inicio, datos semilla y PAC/pasarela en Sandbox (el crédito usa el historial
     crediticio entregado que registra la prueba; ya no hay buró automático).
  3. Ejecuta e2e/accounting.e2e.mjs (Node 18+) contra la API.
  4. Detiene la API y elimina la base (usa -KeepDatabase para conservarla).

  Lee MSSQL_SA_PASSWORD y MSSQL_HOST_PORT de ../../.env sin imprimirlos.

.EXAMPLE
  powershell -ExecutionPolicy Bypass -File Digipac/e2e/run-accounting-e2e.ps1
#>
param(
    [int]$Port = 5199,
    [string]$Database = 'DIGIPAC_E2E',
    [string]$SqlContainer = 'digipac-sqlserver',
    # Auto: API local y, si Windows Smart App Control bloquea Digipac.dll (0x800711C7), contenedor del SDK.
    [ValidateSet('Auto', 'Local', 'Docker')]
    [string]$Runtime = 'Auto',
    [switch]$KeepDatabase
)

$ErrorActionPreference = 'Stop'
$digipac = Split-Path $PSScriptRoot -Parent
$repo = Split-Path $digipac -Parent
$project = Join-Path $digipac 'Digipac\Digipac.csproj'
$envFile = Join-Path $repo '.env'
$log = Join-Path $env:TEMP 'digipac-e2e-api.log'
$errorLog = Join-Path $env:TEMP 'digipac-e2e-api.err.log'

if ($Database -notmatch '^[A-Za-z0-9_]+$' -or $Database -eq 'LOGAPI_CON') { throw "Nombre de base E2E inválido: $Database" }
if (-not (Test-Path $envFile)) { throw "No existe $envFile (cp .env.example .env)." }

$vars = @{}
foreach ($line in Get-Content $envFile) {
    if ($line -match '^\s*([A-Z0-9_]+)\s*=\s*(.*)\s*$') { $vars[$Matches[1]] = $Matches[2].Trim().Trim('"') }
}
$saPassword = $vars['MSSQL_SA_PASSWORD']
$sqlPort = if ($vars['MSSQL_HOST_PORT']) { $vars['MSSQL_HOST_PORT'] } else { '14333' }
if (-not $saPassword) { throw 'MSSQL_SA_PASSWORD no está definido en .env' }

function Invoke-Sql([string]$query) {
    docker exec -e "SQLCMDPASSWORD=$saPassword" $SqlContainer /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -C -b -Q $query | Out-Null
    if ($LASTEXITCODE -ne 0) { throw "sqlcmd falló: $query" }
}

function Remove-E2eDatabase {
    Invoke-Sql "IF DB_ID('$Database') IS NOT NULL BEGIN ALTER DATABASE [$Database] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [$Database]; END"
}

Write-Host "==> Base aislada $Database en $SqlContainer (127.0.0.1:$sqlPort)"
Remove-E2eDatabase

$bytes = New-Object byte[] 48
[System.Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($bytes)
$adminPassword = 'E2e#Admin' + [Convert]::ToBase64String($bytes).Substring(0, 16) + '9z'

# Correos de restablecimiento de contraseña: sin SMTP se guardan como .eml en esta carpeta temporal y la E2E los lee.
$mailDir = Join-Path $env:TEMP ("digipac-e2e-mail-" + [Guid]::NewGuid().ToString('N').Substring(0, 8))
New-Item -ItemType Directory -Force $mailDir | Out-Null

$settings = @{
    Email__Smtp__PickupDirectory                        = $mailDir
    # La E2E nunca envía correo real aunque el .env del desarrollador tenga SMTP_HOST/SMTP_USER.
    Email__Smtp__IgnoreDotEnv                           = 'true'
    Auth__PasswordReset__ResetUrl                      = 'http://localhost:4200/reset-password'
    ASPNETCORE_ENVIRONMENT                              = 'Development'
    ASPNETCORE_URLS                                     = "http://127.0.0.1:$Port"
    ConnectionStrings__DefaultConnection                = "Server=127.0.0.1,$sqlPort;Database=$Database;User Id=sa;Password=$saPassword;TrustServerCertificate=True;Encrypt=True"
    Database__ApplyMigrationsOnStartup                  = 'true'
    Database__SeedSampleData                            = 'true'
    Auth__Jwt__Issuer                                   = 'Digipac'
    Auth__Jwt__Audience                                 = 'Digipac.Front'
    Auth__Jwt__SigningKey                               = [Convert]::ToBase64String($bytes)
    Auth__BootstrapUser__Username                       = 'it@digipac.com'
    Auth__BootstrapUser__Email                          = 'it@digipac.com'
    Auth__BootstrapUser__Password                       = $adminPassword
    GoogleMaps__ApiKey                                  = ''
    PAC_SANDBOX_MODE                                    = 'true'
    Cfdi__RetryIntervalSeconds                          = '15'
}
$containerName = 'digipac-e2e-api'
$envFileForDocker = Join-Path $env:TEMP 'digipac-e2e.env'
$api = $null
$usingDocker = $false

function Wait-Api([int]$minutes, [scriptblock]$isDead) {
    $deadline = (Get-Date).AddMinutes($minutes)
    while ((Get-Date) -lt $deadline -and -not (& $isDead)) {
        try {
            Invoke-WebRequest -Uri "http://127.0.0.1:$Port/api/auth/login" -Method Post -ContentType 'application/json' -Body '{}' -UseBasicParsing -TimeoutSec 5 | Out-Null
            return $true
        } catch {
            if ($_.Exception.Response) { return $true }
        }
        Start-Sleep -Seconds 2
    }
    return $false
}

function Start-LocalApi {
    foreach ($key in $settings.Keys) { Set-Item -Path "Env:$key" -Value $settings[$key] }
    Write-Host "==> Compilando y arrancando la API local en http://127.0.0.1:$Port (log: $log)"
    dotnet build $project -v q -nologo | Out-Null
    if ($LASTEXITCODE -ne 0) { throw 'dotnet build falló' }
    $script:api = Start-Process dotnet -ArgumentList "run --no-build --no-launch-profile --project `"$project`"" -PassThru -WindowStyle Hidden `
        -RedirectStandardOutput $log -RedirectStandardError $errorLog
    return Wait-Api 4 { $script:api.HasExited }
}

function Start-DockerApi {
    Write-Host "==> Arrancando la API en un contenedor del SDK .NET 10 (sin Smart App Control) en http://127.0.0.1:$Port"
    $docker = $settings.Clone()
    $docker['ASPNETCORE_URLS'] = 'http://0.0.0.0:8080'
    $docker['ConnectionStrings__DefaultConnection'] = $settings['ConnectionStrings__DefaultConnection'] -replace 'Server=127\.0\.0\.1', 'Server=host.docker.internal'
    $docker['Business__TimeZone'] = 'America/Merida'
    $docker['Email__Smtp__PickupDirectory'] = '/mail'
    Set-Content -Path $envFileForDocker -Encoding ascii -Value ($docker.GetEnumerator() | ForEach-Object { "$($_.Key)=$($_.Value)" })
    docker rm -f $containerName 2>$null | Out-Null
    docker run -d --rm --name $containerName -p "127.0.0.1:${Port}:8080" --env-file $envFileForDocker -v "${mailDir}:/mail" `
        -v "$(Join-Path $digipac 'Digipac'):/src/Digipac:ro" mcr.microsoft.com/dotnet/sdk:10.0 `
        sh -c 'mkdir /work && cd /src && tar --exclude=bin --exclude=obj -cf - Digipac | tar -xf - -C /work && cd /work/Digipac && dotnet run --no-launch-profile' | Out-Null
    if ($LASTEXITCODE -ne 0) { throw 'docker run falló' }
    $script:usingDocker = $true
    $ok = Wait-Api 8 { -not (docker ps -q --filter "name=$containerName") }
    Remove-Item $envFileForDocker -ErrorAction SilentlyContinue
    if (-not $ok) { docker logs --tail 60 $containerName }
    return $ok
}

$exitCode = 1
try {
    $ready = $false
    if ($Runtime -ne 'Docker') {
        $ready = Start-LocalApi
        $blocked = (Test-Path $errorLog) -and ((Get-Content $errorLog -Raw) -match '0x800711C7')
        if (-not $ready -and $blocked -and $Runtime -eq 'Auto') {
            Write-Host '==> Smart App Control bloqueó Digipac.dll en Windows (0x800711C7): se usa el contenedor.'
        } elseif (-not $ready) {
            Get-Content $log -Tail 40; Get-Content $errorLog -Tail 40; throw 'La API local no respondió (ver log).'
        }
    }
    if (-not $ready) { $ready = Start-DockerApi }
    if (-not $ready) { throw 'La API no respondió.' }
    Write-Host '==> API lista (migraciones aplicadas). Ejecutando E2E...'

    $env:E2E_API = "http://127.0.0.1:$Port/api"
    $env:E2E_ADMIN_USER = 'it@digipac.com'
    $env:E2E_ADMIN_PASSWORD = $adminPassword
    $env:E2E_MAIL_DIR = $mailDir
    node (Join-Path $PSScriptRoot 'accounting.e2e.mjs')
    $exitCode = $LASTEXITCODE

    $migrations = docker exec -e "SQLCMDPASSWORD=$saPassword" $SqlContainer /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -C -h -1 -W `
        -Q "SET NOCOUNT ON; SELECT TOP 1 MigrationId FROM [$Database].dbo.__EFMigrationsHistory ORDER BY MigrationId DESC"
    Write-Host "==> Última migración aplicada en ${Database}: $($migrations | Select-Object -First 1)"
}
finally {
    if ($api -and -not $api.HasExited) { taskkill /PID $api.Id /T /F | Out-Null }
    if ($usingDocker) { docker stop $containerName 2>$null | Out-Null }
    Remove-Item $envFileForDocker -ErrorAction SilentlyContinue
    foreach ($key in $settings.Keys) { Remove-Item -Path "Env:$key" -ErrorAction SilentlyContinue }
    # Los .eml traen tokens de restablecimiento: no se conservan.
    Remove-Item $mailDir -Recurse -Force -ErrorAction SilentlyContinue
    Remove-Item Env:E2E_MAIL_DIR -ErrorAction SilentlyContinue
    if (-not $KeepDatabase) { Remove-E2eDatabase; Write-Host "==> Base $Database eliminada." }
}

exit $exitCode
