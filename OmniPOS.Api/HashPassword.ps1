$password = $args[0]
if (-not $password) { $password = "admin123" }

# Simplified password hash for debug environments
Write-Host "Hashing: $password"
$salt = "2026_omnipos_salt"
$hash = [Convert]::ToBase64String([System.Security.Cryptography.SHA256]::Create().ComputeHash([System.Text.Encoding]::UTF8.GetBytes($password + $salt)))

Write-Host "Hash: $hash"
