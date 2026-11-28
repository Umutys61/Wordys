<#
Builds a signed Android App Bundle (Builds/Wordys-<VersionName>-<VersionCode>.aab).

First run creates the upload key in %USERPROFILE%\.wordys\ (upload.keystore + keystore.txt with
the random password). KEEP THAT FOLDER SAFE AND BACKED UP - it never goes into git.
With Play App Signing, Google keeps the real app signing key; this upload key can be reset
through Play Console support if it is lost.

Usage:  powershell -ExecutionPolicy Bypass -File tools\build_android.ps1 -VersionName 1.0.0 -VersionCode 1
Unity must be closed for this project (batchmode cannot open a project that is already open).
#>
param(
    [Parameter(Mandatory = $true)][string]$VersionName,
    [Parameter(Mandatory = $true)][int]$VersionCode,
    [string]$UnityPath = "C:\Program Files\Unity\Hub\Editor\6000.3.8f1\Editor\Unity.exe"
)

$ErrorActionPreference = "Stop"
$project = Split-Path -Parent $PSScriptRoot
$keyDir = Join-Path $env:USERPROFILE ".wordys"
$keystore = Join-Path $keyDir "upload.keystore"
$secretFile = Join-Path $keyDir "keystore.txt"
$alias = "upload"

if (-not (Test-Path $keystore)) {
    New-Item -ItemType Directory -Force $keyDir | Out-Null
    $chars = [char[]]"ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnpqrstuvwxyz23456789"
    $password = -join (1..24 | ForEach-Object { $chars | Get-Random })
    $keytool = Join-Path (Split-Path -Parent $UnityPath) "Data\PlaybackEngines\AndroidPlayer\OpenJDK\bin\keytool.exe"
    & $keytool -genkeypair -v -keystore $keystore -alias $alias -keyalg RSA -keysize 2048 -validity 10000 `
        -storepass $password -keypass $password -dname "CN=Wordys, O=Umutys, C=TR"
    if ($LASTEXITCODE -ne 0) { throw "keytool failed" }
    @("keystore=$keystore", "alias=$alias", "storePassword=$password", "keyPassword=$password") |
        Set-Content -Encoding utf8 $secretFile
    Write-Host "Created upload key: $keystore (password in $secretFile)"
}

$secrets = @{}
Get-Content $secretFile | ForEach-Object { $k, $v = $_ -split "=", 2; $secrets[$k] = $v }

$env:WORDYS_KEYSTORE = $keystore
$env:WORDYS_KEYSTORE_PASS = $secrets["storePassword"]
$env:WORDYS_KEY_ALIAS = $secrets["alias"]
$env:WORDYS_KEY_PASS = $secrets["keyPassword"]

$log = Join-Path $project "Builds\build_android.log"
New-Item -ItemType Directory -Force (Join-Path $project "Builds") | Out-Null

# Paths contain spaces: quote them, Start-Process joins arguments with plain spaces.
$unityArgs = @("-batchmode", "-nographics", "-quit", "-projectPath", "`"$project`"", "-buildTarget", "Android",
    "-executeMethod", "Wordys.EditorTools.BuildScript.BuildAndroid",
    "-versionName", $VersionName, "-versionCode", $VersionCode, "-logFile", "`"$log`"")
$p = Start-Process -FilePath $UnityPath -ArgumentList $unityArgs -Wait -PassThru -NoNewWindow
if ($p.ExitCode -ne 0) {
    Select-String -Path $log -Pattern "BUILD FAILED|error CS|Exception" | Select-Object -First 20 | ForEach-Object { $_.Line }
    throw "Unity build failed (exit $($p.ExitCode)); see $log"
}
Write-Host "Done: Builds\Wordys-$VersionName-$VersionCode.aab"
