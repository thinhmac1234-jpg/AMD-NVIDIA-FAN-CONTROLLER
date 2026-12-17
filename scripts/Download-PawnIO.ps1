param(
    [Parameter(Mandatory = $true)]
    [string]$Destination
)

$ErrorActionPreference = 'Stop'
[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12

# Official PawnIO Setup release 2.2.0.
# SHA-256 is taken from the official GitHub release asset metadata.
$DownloadUrl = 'https://github.com/namazso/PawnIO.Setup/releases/download/2.2.0/PawnIO_setup.exe'
$ExpectedSha256 = '1F519A22E47187F70A1379A48CA604981C4FCF694F4E65B734AAA74A9FBA3032'

$destinationDirectory = Split-Path -Parent $Destination
if (-not [string]::IsNullOrWhiteSpace($destinationDirectory)) {
    New-Item -ItemType Directory -Path $destinationDirectory -Force | Out-Null
}

if (Test-Path -LiteralPath $Destination -PathType Leaf) {
    $existingHash = (Get-FileHash -LiteralPath $Destination -Algorithm SHA256).Hash.ToUpperInvariant()
    if ($existingHash -eq $ExpectedSha256) {
        Write-Host "PawnIO Setup 2.2.0 is already present and its SHA-256 is valid."
        exit 0
    }

    Remove-Item -LiteralPath $Destination -Force
}

$tempPath = "$Destination.download"
try {
    Write-Host 'Downloading official PawnIO Setup 2.2.0...'
    Invoke-WebRequest -Uri $DownloadUrl -OutFile $tempPath -UseBasicParsing

    $actualHash = (Get-FileHash -LiteralPath $tempPath -Algorithm SHA256).Hash.ToUpperInvariant()
    if ($actualHash -ne $ExpectedSha256) {
        throw "PawnIO installer hash mismatch. Expected $ExpectedSha256, got $actualHash."
    }

    Move-Item -LiteralPath $tempPath -Destination $Destination -Force
    Write-Host "PawnIO Setup 2.2.0 verified: $actualHash"
}
finally {
    if (Test-Path -LiteralPath $tempPath) {
        Remove-Item -LiteralPath $tempPath -Force -ErrorAction SilentlyContinue
    }
}