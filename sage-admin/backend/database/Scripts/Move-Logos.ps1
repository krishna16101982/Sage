<#
.SYNOPSIS
  Moves the product / module logos into the logo folder and keeps each file's path in the database (DDL 044).

.DESCRIPTION
  The Admin Panel saves logos as files in the logo folder (appsettings OrderFormPdf:LogoPath of both APIs, by default
  storage/assets/logos next to storage/order-forms) and the path in dbo.Products.LogoPath / dbo.ProductModules.LogoPath.
  The User API prints the order form PDF / Word logo from that path. This script moves the logos kept elsewhere:

    - a logo uploaded before DDL 044 (dbo.Products.Logo / dbo.ProductModules.Logo, a PNG in the database);
    - for a product with no logo at all: the file product-{Code}.png in -SourceFolder (by default
      backend/database/Logos: LinkedIn, greytHR and Zoho, which used to be in the User API's Assets/OrderForm folder).

  Each one becomes {LogoFolder}/product-{Id}.png (module-{Id}.png); the row gets LogoPath and its Logo column is
  emptied. Logos that are already files are left alone, so the script is safe to run again. -WhatIf shows what it
  would do without changing anything.

  Windows authentication by default. For SQL authentication pass -SqlUser and set $env:SQLCMDPASSWORD first.
  Run it after DDL 044 (Deploy-Database.ps1 or the 2026-11-30 release) and before or after deploying the APIs.

.EXAMPLE
  ./Move-Logos.ps1 -Server 'tcp:localhost,1433' -Database SageAdmin_Dev -LogoFolder 'D:\Project\Sage\storage\assets\logos'

.EXAMPLE
  # On the server: the folder the APIs use (D:\Sage\...\backend + ../../../storage/assets/logos)
  $env:SQLCMDPASSWORD = '<password>'
  ./Move-Logos.ps1 -Server 'SR-52334-VM01\SQLEXPRESS' -Database SageAdmin_Dev -SqlUser sage_user -LogoFolder 'D:\storage\assets\logos' -WhatIf
#>
[CmdletBinding(SupportsShouldProcess)]
param(
    [Parameter(Mandatory)][string]$Server,
    [Parameter(Mandatory)][string]$Database,
    [Parameter(Mandatory)][string]$LogoFolder,
    [string]$SourceFolder,
    [string]$SqlUser
)

$ErrorActionPreference = 'Stop'
# Default: the Logos folder next to this script's folder. Set here, not in param(): Windows PowerShell 5.1 has no
# $PSScriptRoot yet while it works out parameter defaults.
if (-not $SourceFolder) {
    $scriptFolder = if ($PSScriptRoot) { $PSScriptRoot } else { Split-Path -Parent $MyInvocation.MyCommand.Path }
    $SourceFolder = Join-Path (Split-Path -Parent $scriptFolder) 'Logos'
}

$connectionString = "Server=$Server;Database=$Database;TrustServerCertificate=True;"
if ($SqlUser) {
    if (-not $env:SQLCMDPASSWORD) { throw 'Set $env:SQLCMDPASSWORD to the password of -SqlUser first.' }
    $connectionString += "User ID=$SqlUser;Password=$($env:SQLCMDPASSWORD);"
} else {
    $connectionString += 'Integrated Security=True;'
}

function Test-Png([byte[]]$Bytes) {
    return $Bytes -and $Bytes.Length -ge 24 -and $Bytes[0] -eq 0x89 -and $Bytes[1] -eq 0x50 -and $Bytes[2] -eq 0x4E -and $Bytes[3] -eq 0x47
}

function Get-Rows([System.Data.SqlClient.SqlConnection]$Connection, [string]$Query) {
    $command = $Connection.CreateCommand()
    $command.CommandText = $Query
    $table = New-Object System.Data.DataTable
    $reader = $command.ExecuteReader()
    try { $table.Load($reader) } finally { $reader.Dispose() }
    return , $table
}

# Writes the PNG as {LogoFolder}/{name} (aside first, then moved into place) and points the row at it.
function Save-Logo([System.Data.SqlClient.SqlConnection]$Connection, [string]$Table, [long]$Id, [string]$Name, [byte[]]$Bytes, [string]$From) {
    $target = Join-Path $LogoFolder $Name
    if (-not $PSCmdlet.ShouldProcess("$Table Id $Id", "save $From as $target")) { return }
    New-Item -ItemType Directory -Force -Path $LogoFolder | Out-Null
    $temp = "$target.$([guid]::NewGuid().ToString('N')).tmp"
    [System.IO.File]::WriteAllBytes($temp, $Bytes)
    Move-Item -LiteralPath $temp -Destination $target -Force

    $command = $Connection.CreateCommand()
    # $Table is one of two fixed names, never from input.
    $command.CommandText = "UPDATE $Table SET LogoPath = @path, Logo = NULL, LogoUpdatedAtUtc = SYSUTCDATETIME() WHERE Id = @id"
    [void]$command.Parameters.AddWithValue('@path', $Name)
    [void]$command.Parameters.AddWithValue('@id', $Id)
    [void]$command.ExecuteNonQuery()
    Write-Host ("  moved   {0,-22} Id {1,-6} {2} -> {3}" -f $Table, $Id, $From, $Name)
}

function Move-TableLogos([System.Data.SqlClient.SqlConnection]$Connection, [string]$Table, [string]$Prefix, [bool]$UseSourceFiles) {
    $codeColumn = if ($UseSourceFiles) { 'Code' } else { 'Name' }
    $rows = Get-Rows $Connection "SELECT Id, $codeColumn AS Label, LogoPath, Logo FROM $Table ORDER BY Id"
    foreach ($row in $rows.Rows) {
        $id = [long]$row.Id
        $label = [string]$row.Label
        $path = if ($row.LogoPath -is [DBNull]) { $null } else { [string]$row.LogoPath }
        $inDatabase = if ($row.Logo -is [DBNull]) { $null } else { [byte[]]$row.Logo }

        if ($path -and (Test-Path -LiteralPath (Join-Path $LogoFolder $path)) -and -not $inDatabase) {
            Write-Host ("  ok      {0,-22} Id {1,-6} {2}: already {3}" -f $Table, $id, $label, $path)
            continue
        }
        if ($inDatabase) {
            if (-not (Test-Png $inDatabase)) { Write-Warning "$Table Id $id ($label): the logo in the database is not a PNG; left as it is."; continue }
            Save-Logo $Connection $Table $id "$Prefix-$id.png" $inDatabase "$label (database)"
            continue
        }
        if ($UseSourceFiles) {
            $source = Join-Path $SourceFolder "product-$label.png"
            if (Test-Path -LiteralPath $source) {
                $bytes = [System.IO.File]::ReadAllBytes($source)
                if (-not (Test-Png $bytes)) { Write-Warning "$source is not a PNG; skipped."; continue }
                Save-Logo $Connection $Table $id "$Prefix-$id.png" $bytes "$label (product-$label.png)"
                continue
            }
        }
        if ($path) { Write-Warning "$Table Id $id ($label): LogoPath is $path but the file is not in $LogoFolder." }
        elseif ($UseSourceFiles) { Write-Host ("  none    {0,-22} Id {1,-6} {2}: no logo (upload one on the product form)" -f $Table, $id, $label) }
    }
}

Write-Host "Moving logos in [$Server] / [$Database] to $LogoFolder (source files: $SourceFolder)"
$connection = New-Object System.Data.SqlClient.SqlConnection $connectionString
$connection.Open()
try {
    Move-TableLogos $connection 'dbo.Products' 'product' $true
    Move-TableLogos $connection 'dbo.ProductModules' 'module' $false
} finally {
    $connection.Dispose()
}
Write-Host 'Done.'
