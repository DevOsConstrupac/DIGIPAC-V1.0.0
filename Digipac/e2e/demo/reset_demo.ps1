<#
  Revierte la base de DEMO (DIGIPAC_PRUEBA) a un respaldo. No toca LOGAPI_CON ni DIGIPAC_E2E ni reinicia digipac-sqlserver.

    .\reset_demo.ps1 -To lista   # vuelve al estado "demo lista" (para ensayar otra vez desde el inicio)
    .\reset_demo.ps1 -To pre     # quita TODO lo sembrado el 20/11/2026 (estado previo a la demo)
    .\reset_demo.ps1 -To pre -KeepStopped   # además deja apagado el entorno de pruebas

  Pasos: detiene digipac-api-prueba/front-prueba (para soltar conexiones), RESTORE ... WITH REPLACE de DIGIPAC_PRUEBA,
  verifica y vuelve a levantar el entorno en http://localhost:4280.
#>
param(
    [Parameter(Mandatory)][ValidateSet('lista', 'pre')][string]$To,
    [switch]$KeepStopped
)
$ErrorActionPreference = 'Stop'
$root = Resolve-Path (Join-Path $PSScriptRoot '..\..\..')
$database = 'DIGIPAC_PRUEBA'   # fijo: este script no restaura ninguna otra base
# «lista» = 23/11/2026: incluye la migración 006 y el historial crediticio entregado (los PDF viven en el volumen
# digipac-prueba-appdata). El respaldo «lista» del 20/11 sigue en el servidor por si se necesita.
$file = @{ lista = 'DIGIPAC_PRUEBA_demo_lista_20261123.bak'; pre = 'DIGIPAC_PRUEBA_pre_demo_20261120.bak' }[$To]

$vars = @{}
Get-Content (Join-Path $root '.env') | ForEach-Object { if ($_ -match '^\s*([A-Z0-9_]+)\s*=\s*(.*)$') { $vars[$Matches[1]] = $Matches[2].Trim('"', "'") } }
function Invoke-Sql([string]$query) {
    docker exec -e "SQLCMDPASSWORD=$($vars['MSSQL_SA_PASSWORD'])" digipac-sqlserver /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -C -b -W -Q $query
    if ($LASTEXITCODE -ne 0) { throw "sqlcmd falló ($LASTEXITCODE)." }
}

& (Join-Path $PSScriptRoot 'prueba_stack.ps1') down

Invoke-Sql @"
ALTER DATABASE [$database] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
RESTORE DATABASE [$database] FROM DISK = N'/var/opt/mssql/backup/$file' WITH REPLACE, CHECKSUM;
ALTER DATABASE [$database] SET MULTI_USER;
"@
Invoke-Sql "SET NOCOUNT ON; SELECT 'Clientes demo: ' + CAST(COUNT(*) AS varchar(5)) FROM [$database].dbo.CUSTOMERS WHERE CustomerCode LIKE 'DEMO-%'"

if (-not $KeepStopped) { & (Join-Path $PSScriptRoot 'prueba_stack.ps1') up }
"DIGIPAC_PRUEBA restaurada desde $file."
