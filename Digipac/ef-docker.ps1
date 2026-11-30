<#
.SYNOPSIS
  Ejecuta `dotnet ef` dentro del contenedor del SDK .NET 10, para cuando Windows Smart App Control
  bloquea Digipac.dll (0x800711C7) y `dotnet ef` / `dotnet run` fallan en el equipo.

.DESCRIPTION
  - Monta Digipac/Digipac en solo lectura, copia el código a /work (sin bin/obj) y compila allí.
  - La carpeta Digipac/Digipac/Database se monta como /out para guardar scripts SQL.
  - Usa valores JWT desechables solo para el diseño de EF (no se guardan ni se imprimen).
  - Sin -Connection no se conecta a ninguna base (scripts, list --no-connect, has-pending-model-changes).
  - LocalDB no es accesible desde el contenedor: para la base de desarrollo genera el script aquí y
    aplícalo en Windows con `sqlcmd -I` (ver Documentation/ValidacionYPruebas.md §9).

.EXAMPLE
  .\ef-docker.ps1 migrations has-pending-model-changes
.EXAMPLE
  .\ef-docker.ps1 migrations script 20261117192609_AddQuotesCustomerCreditAndOfficeSupplies 20261119014513_AddBranchesReturnsReconciliationAndBureauConsent --idempotent -o /out/005.sql
.EXAMPLE
  # Base en el contenedor SQL Server (p. ej. una base desechable; nunca DIGIPAC_E2E mientras corre el E2E)
  .\ef-docker.ps1 -Connection "Server=host.docker.internal,14333;Database=MI_BD;User Id=sa;Password=...;TrustServerCertificate=True" database update
#>
[CmdletBinding(PositionalBinding = $false)]
param(
    [string]$Connection,
    [Parameter(ValueFromRemainingArguments = $true)][string[]]$EfArgs
)
$ErrorActionPreference = 'Stop'
if (-not $EfArgs) { throw 'Indica los argumentos de dotnet ef, p. ej.: .\ef-docker.ps1 migrations list --no-connect' }
docker info *> $null
if ($LASTEXITCODE -ne 0) { throw 'Docker Desktop no está en ejecución.' }

$project = Join-Path $PSScriptRoot 'Digipac'
$database = Join-Path $project 'Database'
$bytes = New-Object byte[] 48
[Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($bytes)
$key = [Convert]::ToBase64String($bytes)
$quoted = ($EfArgs | ForEach-Object { "'" + ($_ -replace "'", "'\''") + "'" }) -join ' '
$sh = 'set -e; export PATH="$PATH:/root/.dotnet/tools"; dotnet tool install --global dotnet-ef --version 10.0.12 >/dev/null; ' +
      'mkdir /work && cd /src && tar --exclude=bin --exclude=obj -cf - Digipac | tar -xf - -C /work && cd /work/Digipac; ' +
      'dotnet build -nologo -v q >/dev/null; dotnet ef ' + $quoted + ' --no-build'

$envArgs = @('-e', 'ASPNETCORE_ENVIRONMENT=Development', '-e', 'Email__Smtp__IgnoreDotEnv=true',
             '-e', 'Auth__Jwt__Issuer=ef-design', '-e', 'Auth__Jwt__Audience=ef-design', '-e', "Auth__Jwt__SigningKey=$key")
if ($Connection) { $envArgs += @('-e', "ConnectionStrings__DefaultConnection=$Connection") }

docker run --rm @envArgs -v "${project}:/src/Digipac:ro" -v "${database}:/out" mcr.microsoft.com/dotnet/sdk:10.0 sh -c $sh
exit $LASTEXITCODE
