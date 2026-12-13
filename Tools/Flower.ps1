# PowerShell 7. Check is read-only. No automatic selection of deployment targets.
[CmdletBinding()]
param(
    [ValidateSet('Check','Build','Emulator','Headset')][string]$Stage = 'Check',
    [string]$Apk,
    [string]$Device,
    [switch]$VerifyOnly
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$package = 'com.flowerlab.flowerspatialdemo'
function Invoke-FlowerPico {
    param([string[]]$Arguments)
    $raw = & pico-cli @Arguments --format json
    if ($LASTEXITCODE -ne 0) { throw ($raw -join ' ') }
    $result = ($raw -join '') | ConvertFrom-Json
    if ($result.tool_status -ne 'SUCCESS') { throw $result.summary }
    return $result.data
}
function Test-FlowerProject {
    foreach ($path in @('Assets/Scenes/FlowerDemo.unity','Assets/Flower/Scripts/FlowerDrag.cs',
        'Assets/Editor/FlowerAndroid.cs','Packages/packages-lock.json','ProjectSettings/EditorBuildSettings.asset')) {
        if (!(Test-Path -LiteralPath (Join-Path $root $path))) { throw "Missing $path" }
    }
    $config = Get-Content "$root/.pico-cli/config.json" -Raw | ConvertFrom-Json
    if ($config.mode -ne 'picospatial' -or $config.platform -ne 'android') { throw 'Expected Android Spatial' }
    if ((Get-Content "$root/ProjectSettings/ProjectVersion.txt" -First 1) -ne "m_EditorVersion: $($config.unity_version)") { throw 'Unity version mismatch' }
    $build = Get-Content "$root/ProjectSettings/EditorBuildSettings.asset" -Raw
    if ($build -notmatch 'enabled: 1\s+path: Assets/Scenes/FlowerDemo\.unity' -or
        [regex]::Matches($build,'enabled: 1').Count -ne 1) { throw 'Check enabled scenes' }
    Write-Host "Project OK: Unity $($config.unity_version), FlowerDemo, Android Spatial"
}
function Get-FlowerHash([string]$File) {
    if (!$File -or !(Test-Path -LiteralPath $File -PathType Leaf) -or
        [IO.Path]::GetExtension($File) -ne '.apk' -or (Get-Item -LiteralPath $File).Length -eq 0) { throw 'Provide a non-empty -Apk file' }
    $hash = (Get-FileHash -Algorithm SHA256 -LiteralPath $File).Hash
    Write-Host "SHA256 $hash"
    return $hash
}
Test-FlowerProject
if ($Stage -eq 'Check') {
    if ($Apk) { $null = Get-FlowerHash $Apk }
    return
}
if ($Stage -eq 'Build') {
    if ($VerifyOnly -or $Apk -or $Device) { throw 'Build creates a new APK. Do not pass other flags.' }
    $name = 'Flower-' + (Get-Date -Format 'yyyyMMdd-HHmmss') + '.apk'
    $Apk = Join-Path $root "Builds/Android/$name"
    if (Test-Path $Apk) { throw 'Output already exists' }
    $code = @'
var s = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
if (s.isDirty || s.path != "Assets/Scenes/FlowerDemo.unity" || UnityEditor.EditorApplication.isPlaying ||
    UnityEditor.EditorApplication.isCompiling || UnityEditor.EditorUtility.scriptCompilationFailed ||
    UnityEditor.BuildPipeline.isBuildingPlayer || UnityEngine.Application.identifier != "com.flowerlab.flowerspatialdemo")
    throw new System.Exception("Save FlowerDemo and check package, compilation and play mode.");
if (!UnityEditor.EditorApplication.ExecuteMenuItem("Tools/Flower/Check Android Project"))
    throw new System.Exception("Project check missing");
if (!System.IO.File.ReadAllText("Logs/FlowerCheck.txt").Contains("Android validation errors 0"))
    throw new System.Exception("See Logs/FlowerCheck.txt");
FlowerAndroid.BuildApk("Builds/Android/OUTPUT_NAME");
return "built";
'@
    $out = & unity command --project-path $root --timeout 1500 --result-only script eval --code ($code.Replace('OUTPUT_NAME',$name))
    if ($LASTEXITCODE -ne 0 -or ($out -join '') -notmatch 'built') { throw ($out -join ' ') }
    $hash = Get-FlowerHash $Apk
    Set-Content -LiteralPath "$Apk.sha256" -Value $hash -Encoding ascii
    Write-Host "Built $Apk"
    return
}
if (!$Device -or $Device.StartsWith('-')) { throw 'Provide explicit -Device from pico-cli device list' }
$hash = Get-FlowerHash $Apk
$Apk = (Resolve-Path -LiteralPath $Apk).Path
$baseline = 'F65AD078244A5BE1C070D90D0114DE47930961D2D0918C7E6106E1A7ABE3B83B'
if ($hash -ne $baseline -and (!(Test-Path -LiteralPath "$Apk.sha256") -or
    (Get-Content -LiteralPath "$Apk.sha256" -Raw).Trim() -ne $hash)) { throw 'Build again or check the artifact hash' }
$type = if ($Stage -eq 'Headset') { 'real-device' } else { 'emulator' }
$online = (Invoke-FlowerPico @('device','list')).devices
$match = @($online | Where-Object { $_.id -ceq $Device -and $_.type -eq $type -and $_.state -eq 'device' })
if ($match.Count -ne 1) { throw "Expected one online $type matching -Device" }
if ($Stage -eq 'Emulator') {
    $status = Invoke-FlowerPico @('emulator','status','--adb-device',$Device)
    if (!$status.adbOnline -or $status.adbDeviceId -ne $Device -or
        (adb -s $Device shell getprop sys.boot_completed) -ne '1') { throw 'Wait for emulator boot' }
}
Write-Host "Verified target: $type"
if ($VerifyOnly) { return }
$install = Invoke-FlowerPico @('app','install',$Apk,'--device',$Device,'--replace')
if (!$install.installed) { throw 'Install failed' }
$launch = Invoke-FlowerPico @('app','launch',$package,'--device',$Device)
if (!$launch.activityStarted) { throw 'Launch failed' }
Start-Sleep -Seconds 5
$appProcess = adb -s $Device shell pidof $package
if (!$appProcess) { throw 'App not running. Inspect crash log.' }
Write-Host "Started PID $appProcess. Verify flower visibility and actual drag separately."
