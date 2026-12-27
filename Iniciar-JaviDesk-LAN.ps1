param(
    [Parameter(Mandatory)]
    [ipaddress]$LanIp
)

$ErrorActionPreference = 'Stop'
if ($LanIp.AddressFamily -ne [System.Net.Sockets.AddressFamily]::InterNetwork -or
    [ipaddress]::IsLoopback($LanIp) -or
    !(Get-NetIPAddress -IPAddress $LanIp.IPAddressToString -ErrorAction SilentlyContinue)) {
    throw 'Indica una dirección IPv4 de la tarjeta de red de esta PC.'
}

$envFile = Join-Path $PSScriptRoot '.env.lan'
if (!(Test-Path -LiteralPath $envFile)) {
    $jwtKey = [Convert]::ToHexString([System.Security.Cryptography.RandomNumberGenerator]::GetBytes(48))
    $sqlPassword = 'Jd!Aa9' + [Convert]::ToHexString([System.Security.Cryptography.RandomNumberGenerator]::GetBytes(24))
    @(
        "JAVIDESK_LAN_IP=$LanIp"
        "JAVIDESK_JWT_KEY=$jwtKey"
        "JAVIDESK_SQL_PASSWORD=$sqlPassword"
    ) | Set-Content -LiteralPath $envFile -Encoding utf8NoBOM
} else {
    $settings = Get-Content -LiteralPath $envFile
    $settings -replace '^JAVIDESK_LAN_IP=.*$', "JAVIDESK_LAN_IP=$LanIp" |
        Set-Content -LiteralPath $envFile -Encoding utf8NoBOM
}

$composeFile = Join-Path $PSScriptRoot 'compose.yaml'
docker compose --project-directory $PSScriptRoot --env-file $envFile -f $composeFile up -d --build
if ($LASTEXITCODE -ne 0) { throw 'Docker no pudo iniciar JaviDesk.' }

Write-Host "JaviDesk LAN: https://${LanIp}:8443/"
