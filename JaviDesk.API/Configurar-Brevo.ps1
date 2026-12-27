# Ejecutar desde PowerShell en el perfil de Windows que usa la API de desarrollo.
$ErrorActionPreference = 'Stop'
$project = Join-Path $PSScriptRoot 'JaviDesk.API.csproj'
$from = Read-Host 'Correo remitente verificado en Brevo'
$address = [System.Net.Mail.MailAddress]::new($from)
$username = Read-Host 'Usuario SMTP de Brevo'
$secret = Read-Host 'Clave SMTP de Brevo (entrada oculta)' -AsSecureString
if ([string]::IsNullOrWhiteSpace($username) -or $secret.Length -eq 0) {
    throw 'Faltan credenciales SMTP.'
}
try {
    $credentials = [System.Net.NetworkCredential]::new($username, $secret)
    $settings = @{
        'Smtp:Host' = 'smtp-relay.brevo.com'
        'Smtp:Port' = '587'
        'Smtp:From' = $address.Address
        'Smtp:Username' = $username.Trim()
        'Smtp:Password' = $credentials.Password
    }
    $settings | ConvertTo-Json -Compress | dotnet user-secrets set --project $project
    if ($LASTEXITCODE -ne 0) { throw 'No se guardó la configuración.' }
    Write-Host 'Configuración guardada en User Secrets para desarrollo. Reinicia la API.'
} finally {
    $settings = $null
    $credentials = $null
    $secret.Dispose()
}
