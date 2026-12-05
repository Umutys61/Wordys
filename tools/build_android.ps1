<#
Builds a signed Android App Bundle (Builds/Wordys-<VersionName>-<VersionCode>.aab).

First run creates the upload key in %USERPROFILE%\.wordys\ (upload.keystore + keystore.txt with
the random password). KEEP THAT FOLDER SAFE AND BACKED UP - it never goes into git.
With Play App Signing, Google keeps the real app signing key; this upload key can be reset
through Play Console support if it is lost.

Usage:  powershell -ExecutionPolicy Bypass -File tools\build_android.ps1 -VersionName 1.0.0 -VersionCode 1 -LastCode 0 [-Ads test|live]
-Ads test (default): the AAB shows only Google's test ads -> Builds/Wordys-<V>-<C>-test-ads.aab. Use it for
  internal and closed testing: testers (and you) can tap ads without risking the AdMob account.
-Ads live: real ads -> Builds/Wordys-<V>-<C>-live-ads.aab. ONLY for the production track. Play promotes the same
  bundle between tracks, so a test-ads bundle promoted to production would earn nothing: build a new live one.
Check any AAB afterwards with: python tools\check_aab_ads.py <file.aab>
Python 3.11+ must be available as python on PATH for the release checks.
Use -DryRun to check the release settings without launching Unity.
Use -SkipCheck only for emergency builds.
Unity must be closed for this project (batchmode cannot open a project that is already open).
#>
param(
    [Parameter(Mandatory = $true)][string]$VersionName,
    [Parameter(Mandatory = $true)][int]$VersionCode,
    [Parameter(Mandatory = $true)][int]$LastCode,
    [ValidateSet("test", "live")][string]$Ads = "test",
    [switch]$SkipCheck,
    [switch]$DryRun,
    [string]$UnityPath = "C:\Program Files\Unity\Hub\Editor\6000.3.8f1\Editor\Unity.exe"
)

$ErrorActionPreference = "Stop"
if ($LastCode -lt 0 -or $VersionCode -le $LastCode) {
    throw "LastCode sıfır veya daha büyük olmalı ve VersionCode ($VersionCode), LastCode ($LastCode) değerinden büyük olmalı."
}

$project = Split-Path -Parent $PSScriptRoot
$relativeBundle = "Builds/Wordys-$VersionName-$VersionCode-$Ads-ads.aab"
if ($Ads -eq "live") {
    Write-Host "GERÇEK REKLAM: bu AAB yalnızca ÜRETİM (production) kanalına yüklenmeli. Kapalı/dahili test için -Ads test." -ForegroundColor Yellow
}
else {
    Write-Host "TEST REKLAMI: bu AAB yalnızca Google test reklamları gösterir (kapalı/dahili test). Üretime çıkarken -Ads live ile yeni AAB derle." -ForegroundColor Cyan
}

if ($SkipCheck) {
    Write-Host "UYARI: Yayın denetimi atlandı. -SkipCheck yalnızca acil durumlar içindir." -ForegroundColor Yellow
}
else {
    # Unity uses the versions passed to this script. Audit those values in memory,
    # keeping ProjectSettings.asset and the remaining release checks untouched.
    $checkRelease = @'
import sys
from pathlib import Path

script, name, code, *args = sys.argv[1:]
sys.path.insert(0, str(Path(script).parent))
import check_release

read_scalar = check_release.scalar
build_values = {'bundleVersion': name, 'AndroidBundleVersionCode': code}

def build_scalar(settings, key, indent=2):
    if key in build_values:
        return build_values[key]
    return read_scalar(settings, key, indent)

check_release.scalar = build_scalar
sys.argv = [script, *args]
raise SystemExit(check_release.main())
'@
    $checker = Join-Path $PSScriptRoot "check_release.py"
    $checkRelease | & python -X utf8 -B - $checker $VersionName $VersionCode --last-code $LastCode --ads $Ads
    if ($LASTEXITCODE -ne 0) {
        throw "Yayın denetimi başarısız (çıkış kodu $LASTEXITCODE)."
    }
}

if ($DryRun) {
    Write-Host "Kuru çalıştırma tamamlandı: $VersionName ($VersionCode), $relativeBundle. Unity çağrılmadı."
    return
}

$commit = & git -C $project rev-parse --short HEAD
if ($LASTEXITCODE -ne 0) {
    throw "Yayın kaydı için Git commit kimliği okunamadı."
}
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

$builds = Join-Path $project "Builds"
$log = Join-Path $builds "build_android.log"
New-Item -ItemType Directory -Force $builds | Out-Null

# Paths contain spaces: quote them, Start-Process joins arguments with plain spaces.
$unityArgs = @("-batchmode", "-nographics", "-quit", "-projectPath", "`"$project`"", "-buildTarget", "Android",
    "-executeMethod", "Wordys.EditorTools.BuildScript.BuildAndroid",
    "-versionName", "`"$VersionName`"", "-versionCode", $VersionCode, "-ads", $Ads, "-logFile", "`"$log`"")
$p = Start-Process -FilePath $UnityPath -ArgumentList $unityArgs -Wait -PassThru -WindowStyle Hidden
if ($p.ExitCode -ne 0) {
    Select-String -Path $log -Pattern "BUILD FAILED|error CS|Exception" | Select-Object -First 20 | ForEach-Object {
        $message = $_.Line
        foreach ($secret in @($secrets["storePassword"], $secrets["keyPassword"])) {
            if ($secret) { $message = $message.Replace($secret, "[gizli]") }
        }
        $message
    }
    throw "Unity build failed (exit $($p.ExitCode)); see $log"
}
$bundle = Get-Item -LiteralPath (Join-Path $project $relativeBundle)
if ($bundle.PSIsContainer -or $bundle.Length -le 0) {
    throw "AAB çıktısı boş veya geçersiz: $relativeBundle"
}

$releaseLog = Join-Path $builds "release-log.md"
if (-not (Test-Path -LiteralPath $releaseLog)) {
    @("# Wordys Android yayınları", "", "| Tarih | Sürüm | Kod | Git commit |", "| --- | --- | ---: | --- |") |
        Set-Content -Encoding utf8 -LiteralPath $releaseLog
}
# Read the mode back from the bundle itself: the file name could be renamed, the compiled marker cannot.
& python -X utf8 -B (Join-Path $PSScriptRoot "check_aab_ads.py") $bundle.FullName --expect $Ads
if ($LASTEXITCODE -ne 0) {
    throw "AAB içindeki reklam modu beklenen '$Ads' değil: $relativeBundle yüklenmemeli."
}
$adsLabel = if ($Ads -eq "live") { "gerçek reklam" } else { "test reklamı" }
$date = Get-Date -Format "yyyy-MM-dd"
Add-Content -Encoding utf8 -LiteralPath $releaseLog -Value "| $date | $VersionName ($adsLabel) | $VersionCode | $commit |"
Write-Host "AAB: $VersionName ($VersionCode) · $adsLabel · $($bundle.Length) bayt · $relativeBundle"
