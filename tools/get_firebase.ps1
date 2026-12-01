# Downloads the Firebase Unity SDK packages that Packages/manifest.json points at (they are not in git:
# the app package is about 60 MB) and puts the project's google-services.json in place.
# Run once on a new machine/clone, before opening the project in Unity:
#   powershell -ExecutionPolicy Bypass -File tools/get_firebase.ps1
$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$version = "14.2.0"
$dir = Join-Path $root "Packages\firebase"
New-Item -ItemType Directory -Force $dir | Out-Null

foreach ($name in "app", "analytics", "crashlytics", "remote-config") {
    $file = "com.google.firebase.$name-$version.tgz"
    $target = Join-Path $dir $file
    if (Test-Path $target) { Write-Host "ok  $file"; continue }
    $url = "https://dl.google.com/games/registry/unity/com.google.firebase.$name/$file"
    Write-Host "get $url"
    Invoke-WebRequest -Uri $url -OutFile $target -UseBasicParsing
}

# google-services.json is downloaded from the Firebase console (project "wordys", Android app com.umutys.wordys).
$config = Join-Path $root "Assets\google-services.json"
$backup = Join-Path $env:USERPROFILE ".wordys\google-services.json"
if (-not (Test-Path $config)) {
    if (Test-Path $backup) { Copy-Item $backup $config; Write-Host "ok  google-services.json (from $backup)" }
    else { Write-Warning "google-services.json missing: download it from the Firebase console into Assets/ (and keep a copy in $backup)." }
}
