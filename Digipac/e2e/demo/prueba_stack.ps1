<#
  Entorno de DEMO aislado: digipac-api-prueba (base DIGIPAC_PRUEBA) + digipac-front-prueba en http://localhost:4280.

  - Nunca toca digipac-sqlserver, digipac-backend ni digipac-frontend, ni las bases LOGAPI_CON / DIGIPAC_E2E.
  - Lee los secretos del .env de la raíz y no los imprime.
  - El timbrado en segundo plano queda apagado (Cfdi__BackgroundStamping=false) para que los CFDI con error de la
    demo sigan ahí hasta que se pulse «Timbrar ahora» en el Monitor fiscal SAT.

  Uso:
    .\prueba_stack.ps1 up              # levanta (o recrea) API + front de pruebas en modo Sandbox
    .\prueba_stack.ps1 up -PacOutage   # API con el PAC "caído" (solo para sembrar CFDI con error)
    .\prueba_stack.ps1 down            # detiene y elimina SOLO los dos contenedores de prueba
#>
param(
    [Parameter(Mandatory)][ValidateSet('up', 'down')][string]$Action,
    [switch]$PacOutage,
    # Vacío = la compilación de pruebas más reciente (:1.0.1-dev) si existe; si no, la versión publicada (:1.0.1).
    [string]$ApiImage = '',
    [string]$FrontImage = ''
)
$ErrorActionPreference = 'Stop'
function Resolve-Image([string]$name) {
    docker image inspect "${name}:1.0.1-dev" *> $null
    if ($LASTEXITCODE -eq 0) { "${name}:1.0.1-dev" } else { "${name}:1.0.1" }
}
if (-not $ApiImage) { $ApiImage = Resolve-Image 'digipac-api' }
if (-not $FrontImage) { $FrontImage = Resolve-Image 'digipac-front' }
$root = Resolve-Path (Join-Path $PSScriptRoot '..\..\..')
$names = 'digipac-api-prueba', 'digipac-front-prueba'

foreach ($name in $names) {
    if (docker ps -a --format '{{.Names}}' | Where-Object { $_ -eq $name }) { docker rm -f $name | Out-Null; "eliminado $name" }
}
if ($Action -eq 'down') { return }

$vars = @{}
Get-Content (Join-Path $root '.env') | ForEach-Object { if ($_ -match '^\s*([A-Z0-9_]+)\s*=\s*(.*)$') { $vars[$Matches[1]] = $Matches[2].Trim('"', "'") } }
$sa = $vars['MSSQL_SA_PASSWORD']
if ($sa -match '[;{}=]') { throw 'La contraseña SA tiene caracteres que requieren comillas en la cadena de conexión.' }
$public = 'http://localhost:4280'

$e = @(
    'ASPNETCORE_ENVIRONMENT=Production', 'TZ=America/Merida',
    "ConnectionStrings__DefaultConnection=Server=digipac-sqlserver,1433;Database=DIGIPAC_PRUEBA;User Id=sa;Password=$sa;TrustServerCertificate=True;Encrypt=True",
    # Sin migraciones automáticas: los cambios de esquema en DIGIPAC_PRUEBA solo entran por su script SQL, con respaldo
    # COPY_ONLY + VERIFYONLY previo. Si a la base le falta una migración, la API se niega a arrancar (no la aplica sola).
    'Database__ApplyMigrationsOnStartup=false', 'Database__StartupRetry__MaxAttempts=15', 'Database__StartupRetry__DelaySeconds=4', 'Database__SeedSampleData=true',
    "Auth__Jwt__Issuer=$($vars['JWT_ISSUER'])", "Auth__Jwt__Audience=$($vars['JWT_AUDIENCE'])", "Auth__Jwt__SigningKey=$($vars['JWT_SIGNING_KEY'])",
    "Auth__PasswordReset__ResetUrl=$public/reset-password",
    "Auth__BootstrapUser__Username=$($vars['BOOTSTRAP_ADMIN_USERNAME'])", "Auth__BootstrapUser__Email=$($vars['BOOTSTRAP_ADMIN_USERNAME'])", "Auth__BootstrapUser__Password=$($vars['BOOTSTRAP_ADMIN_PASSWORD'])",
    "Cors__AllowedOrigins__0=$public", 'ForwardedHeaders__KnownNetworks__0=172.30.10.0/24',
    'Business__TimeZone=America/Merida', "GoogleMaps__ApiKey=$($vars['GOOGLE_MAPS_SERVER_KEY'])", 'GoogleMaps__DefaultCitySuffix=Mérida, Yucatán, México',
    'DemoData__Enabled=true', 'Cfdi__BackgroundStamping=false',
    'Logging__LogLevel__Default=Information', 'Logging__LogLevel__Microsoft.AspNetCore=Warning'
)
if ($PacOutage) {
    # PAC real apuntando a un puerto cerrado: cada timbrado queda en Error (PAC_UNAVAILABLE), igual que una caída del proveedor.
    $e += 'PAC_SANDBOX_MODE=false', 'PAC_API_URL=http://127.0.0.1:9/', 'PAC_USER=demo-caido', 'PAC_PASSWORD=demo-caido'
} else {
    $e += 'PAC_SANDBOX_MODE=true'
}
$envArgs = @(); $e | ForEach-Object { $envArgs += @('-e', $_) }
# App_Data en un volumen propio (como backend-evidence en producción): los PDF del historial crediticio y las evidencias
# sobreviven a cada 'up'. 'down' no lo borra; para limpiarlo: docker volume rm digipac-prueba-appdata
docker run -d --name digipac-api-prueba --network digipac-net -v digipac-prueba-appdata:/app/App_Data @envArgs $ApiImage | Out-Null

$conf = Join-Path $PSScriptRoot 'digipac-prueba.conf'
docker run -d --name digipac-front-prueba --network digipac-net -p 127.0.0.1:4280:80 -v "${conf}:/etc/nginx/conf.d/digipac.conf:ro" $FrontImage | Out-Null

# Listo = /api/health responde 200 a través de Nginx (API arriba y base conectada).
$ready = $false
for ($i = 0; $i -lt 40; $i++) {
    try { if ((Invoke-WebRequest -UseBasicParsing "$public/api/health" -TimeoutSec 3 -ErrorAction Stop).StatusCode -eq 200) { $ready = $true; break } }
    catch { }
    if (-not (docker ps -q --filter 'name=^digipac-api-prueba$')) { break }
    Start-Sleep 3
}
if (-not $ready) {
    docker logs digipac-api-prueba 2>&1 | Select-Object -Last 15
    throw "La API de pruebas no respondió en $public/api/health (¿migración pendiente en DIGIPAC_PRUEBA? revisa el log de arriba)."
}
"Entorno de demo listo en $public (DIGIPAC_PRUEBA, PAC $(if ($PacOutage) { 'CAÍDO' } else { 'Sandbox' }), imágenes $ApiImage y $FrontImage)."
