$ErrorActionPreference = 'Stop'
$entry = dotnet user-secrets list --project "$PSScriptRoot/Library.Api" |
    Where-Object { $_ -like 'Librarian:Password = *' }
if (-not $entry) { throw 'Missing Librarian:Password in User Secrets.' }
$body = @{ username = 'librarian'; password = ($entry -split ' = ', 2)[1] } | ConvertTo-Json
$result = Invoke-RestMethod -Method Post -Uri 'http://localhost:5211/api/auth/login' `
    -ContentType 'application/json' -Body ([Text.Encoding]::UTF8.GetBytes($body))
$result.accessToken | Set-Clipboard
Write-Host "JWT copied to clipboard. Expires: $($result.expiresAt)"
