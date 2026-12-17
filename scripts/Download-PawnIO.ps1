param(
    [Parameter(Mandatory=$true)]
    [string]$Destination
)
$ErrorActionPreference = 'Stop'
$url = 'https://github.com/namazso/PawnIO.Setup/releases/download/2.2.0/PawnIO_setup.exe'
$expected = '1F519A22E47187F70A1379A48CA604981C4FCF694F4E65B734AAA74A9FBA3032'
$directory = Split-Path -Parent $Destination
if (-not (Test-Path $directory)) { New-Item -ItemType Directory -Path $directory -Force | Out-Null }
Invoke-WebRequest -Uri $url -OutFile $Destination
$actual = (Get-FileHash -Path $Destination -Algorithm SHA256).Hash
if ($actual -ne $expected) {
    Remove-Item -LiteralPath $Destination -Force -ErrorAction SilentlyContinue
    throw "PawnIO SHA-256 mismatch. Expected $expected, got $actual"
}
Write-Host "PawnIO Setup 2.2.0 verified: $actual"
