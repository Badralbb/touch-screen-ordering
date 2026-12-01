<#
.SYNOPSIS
    Manages which IP addresses may connect to the Azure SQL server (server-level firewall rules).

.DESCRIPTION
    Runs sp_set_firewall_rule / sp_delete_firewall_rule in the server's master database with the
    server admin login. sqlcmd asks for the password, so it is never stored or shown.

    The PC you run this from must already be allowed (for this PC: accept the "Add my client IP"
    prompt in Azure Data Studio / VS Code, or add it in the Azure portal once).

.EXAMPLE
    # Allow this PC's current public IP
    .\Database\kiosk-firewall.ps1 -Name "Office"

.EXAMPLE
    # Allow a kiosk location's IP (find it by opening whatismyip.com on a PC at that location)
    .\Database\kiosk-firewall.ps1 -Name "Kiosk-Downtown" -Ip 203.0.113.25

.EXAMPLE
    .\Database\kiosk-firewall.ps1 -List
    .\Database\kiosk-firewall.ps1 -Remove "Kiosk-Downtown"
#>
param(
    [string]$Name,            # rule name, e.g. Kiosk-Downtown (letters, digits, - _ . and spaces)
    [string]$Ip,              # IPv4 address; default = this PC's public IP
    [string]$EndIp,           # optional: last address of a range (default = same as -Ip)
    [switch]$List,
    [string]$Remove,
    [string]$Server,          # default = read from TouchScreenOrdering\appsettings.Local.json
    [string]$Login,           # server admin login; asked for if not given
    [switch]$DryRun           # only print the SQL
)

$ErrorActionPreference = 'Stop'

function Test-IPv4([string]$value) {
    $ip = $null
    return [System.Net.IPAddress]::TryParse($value, [ref]$ip) -and
           $ip.AddressFamily -eq [System.Net.Sockets.AddressFamily]::InterNetwork -and
           $value -match '^\d{1,3}(\.\d{1,3}){3}$'
}

# --- Server ------------------------------------------------------------------
if (-not $Server) {
    $settings = Join-Path $PSScriptRoot '..\TouchScreenOrdering\appsettings.Local.json'
    if (Test-Path $settings) {
        # Only the Server= part is read; the password in that file is not used.
        $match = [regex]::Match((Get-Content $settings -Raw), 'Server\s*=\s*(?:tcp:)?([^;,"]+)')
        if ($match.Success) { $Server = $match.Groups[1].Value }
    }
}
if (-not $Server) { $Server = Read-Host 'Azure SQL server name (e.g. grillhouse-sql-2026)' }
if ($Server -notmatch '\.') { $Server = "$Server.database.windows.net" }
if ($Server -notmatch '^[A-Za-z0-9.-]+$') { throw "Invalid server name: $Server" }

# --- What to run ---------------------------------------------------------------
if ($List) {
    $sql = "SET NOCOUNT ON; SELECT name, start_ip_address, end_ip_address, modify_date FROM sys.firewall_rules ORDER BY name;"
}
elseif ($Remove) {
    if ($Remove -notmatch '^[\w .-]{1,128}$') { throw "Invalid rule name: $Remove" }
    $sql = "EXECUTE sp_delete_firewall_rule @name = N'$Remove'; PRINT 'Removed rule: $Remove';"
}
else {
    if (-not $Ip) {
        $Ip = (Invoke-RestMethod 'https://api.ipify.org' -TimeoutSec 15).Trim()
        Write-Host "This PC's public IP: $Ip"
    }
    if (-not $EndIp) { $EndIp = $Ip }
    if (-not (Test-IPv4 $Ip) -or -not (Test-IPv4 $EndIp)) { throw "Not a valid IPv4 address: $Ip / $EndIp" }
    if ($Ip -eq '0.0.0.0' -or $EndIp -eq '255.255.255.255') {
        throw 'Refusing to open the server to the whole internet. Add each kiosk location''s IP instead.'
    }
    if (-not $Name) { $Name = Read-Host 'Rule name (e.g. Kiosk-Downtown)' }
    if ($Name -notmatch '^[\w .-]{1,128}$') { throw "Invalid rule name: $Name (use letters, digits, - _ . and spaces)" }
    $sql = "EXECUTE sp_set_firewall_rule @name = N'$Name', @start_ip_address = '$Ip', @end_ip_address = '$EndIp'; " +
           "PRINT 'Allowed $Ip - $EndIp as rule: $Name (can take up to 5 minutes to apply)';"
}

if ($DryRun) {
    Write-Host "Server: $Server  (database: master)"
    Write-Host $sql
    return
}

if (-not $Login) { $Login = Read-Host 'Server admin login' }
# No -P: sqlcmd asks for the password itself.
sqlcmd -S "tcp:$Server,1433" -d master -U $Login -b -W -Q $sql
if ($LASTEXITCODE -ne 0) { throw "sqlcmd failed (exit code $LASTEXITCODE)." }
