# PowerShell 7. Check is read-only. No automatic selection of deployment targets.
[CmdletBinding()]
param(
    [ValidateSet('Check','Build','Emulator','Headset')][string]$Stage = 'Check',
    [string]$Apk,
    [string]$Device,
    [switch]$VerifyOnly,
    [switch]$CheckInstalled
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$package = 'com.reefworkshop.lumareef'
function Invoke-PreludePico {
    param([string[]]$Arguments)
    $raw = & pico-cli @Arguments --format json
    if ($LASTEXITCODE -ne 0) { throw ($raw -join ' ') }
    $result = ($raw -join '') | ConvertFrom-Json
    if ($result.tool_status -ne 'SUCCESS') { throw $result.summary }
    return $result.data
}
function Test-PreludeProject {
    foreach ($path in @('Assets/Scenes/FirstLight.unity','Assets/Reef/FirstLight.cs',
        'Assets/Editor/PreludeAndroid.cs','Packages/packages-lock.json','ProjectSettings/EditorBuildSettings.asset')) {
        if (!(Test-Path -LiteralPath (Join-Path $root $path))) { throw "Missing $path" }
    }
    $config = Get-Content "$root/.pico-cli/config.json" -Raw | ConvertFrom-Json
    if ($config.mode -ne 'picospatial' -or $config.platform -ne 'android') { throw 'Expected Android Spatial' }
    if ((Get-Content "$root/ProjectSettings/ProjectVersion.txt" -First 1) -ne "m_EditorVersion: $($config.unity_version)") { throw 'Unity version mismatch' }
    $build = Get-Content "$root/ProjectSettings/EditorBuildSettings.asset" -Raw
    if ($build -notmatch 'enabled: 1\s+path: Assets/Scenes/FirstLight\.unity' -or
        [regex]::Matches($build,'enabled: 1').Count -ne 1) { throw 'Check enabled scenes' }
    Write-Host "Project OK: Unity $($config.unity_version), FirstLight, Android Spatial"
}
function Get-PreludeHash([string]$File) {
    if (!$File -or !(Test-Path -LiteralPath $File -PathType Leaf) -or
        [IO.Path]::GetExtension($File) -ne '.apk' -or (Get-Item -LiteralPath $File).Length -eq 0) { throw 'Provide a non-empty -Apk file' }
    $hash = (Get-FileHash -Algorithm SHA256 -LiteralPath $File).Hash
    Write-Host "SHA256 $hash"
    return $hash
}
function Test-PreludeInstalled([string]$Serial, [string]$Expected) {
    # Compare the bytes that Package Manager actually exposes. A timed out
    # replace can have succeeded. Never retry blindly or remove an older app.
    $locations = @(adb -s $Serial shell pm path $package)
    if ($LASTEXITCODE -ne 0) { return $false }
    $base = @($locations | Where-Object { $_ -match '^package:/[A-Za-z0-9~_+=./-]+/base\.apk$' })
    if ($base.Count -ne 1) { return $false }
    $result = @(adb -s $Serial shell sha256sum $base[0].Substring(8))
    if ($LASTEXITCODE -ne 0 -or $result.Count -ne 1 -or $result[0] -notmatch '^([A-Fa-f0-9]{64})\s') { return $false }
    return $Matches[1] -eq $Expected
}
if ($CheckInstalled -and ($VerifyOnly -or $Stage -notin 'Headset','Emulator')) {
    throw 'Use -CheckInstalled with Headset or Emulator and without -VerifyOnly.'
}
Test-PreludeProject
if ($Stage -eq 'Check') {
    if ($Apk) { $null = Get-PreludeHash $Apk }
    return
}
if ($Stage -eq 'Build') {
    if ($VerifyOnly -or $Apk -or $Device) { throw 'Build creates a new APK. Do not pass other flags.' }
    $name = 'Prelude-' + (Get-Date -Format 'yyyyMMdd-HHmmss') + '.apk'
    $Apk = Join-Path $root "Builds/Android/$name"
    if (Test-Path $Apk) { throw 'Output already exists' }
    $code = @'
var s = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
if (s.isDirty || s.path != "Assets/Scenes/FirstLight.unity" || UnityEditor.EditorApplication.isPlaying ||
    UnityEditor.EditorApplication.isCompiling || UnityEditor.EditorUtility.scriptCompilationFailed ||
    UnityEditor.BuildPipeline.isBuildingPlayer || UnityEngine.Application.identifier != "com.reefworkshop.lumareef")
    throw new System.Exception("Save FirstLight and check package, compilation and play mode.");
var ears=UnityEngine.Object.FindObjectsByType<UnityEngine.AudioListener>(UnityEngine.FindObjectsSortMode.None);
if(ears.Length!=1 || !ears[0].enabled)
    throw new System.Exception("Expected one enabled AudioListener in FirstLight.");
var settings = new UnityEditor.SerializedObject(UnityEditor.AssetDatabase.LoadMainAssetAtPath("Assets/Settings/SpatialAdapterRuntimeSettings.asset"));
var def = settings.FindProperty("m_defaultSpatialCameraConfiguration").objectReferenceValue;
if (!def || new UnityEditor.SerializedObject(def).FindProperty("mode").enumValueIndex != 1)
    throw new System.Exception("Check the project default spatial camera.");
var camera = UnityEngine.Object.FindFirstObjectByType<ByteDance.PICO.SpatialAdapter.SpatialCamera>();
if (!camera || camera.Mode.ToString() != "Unconstrained" || !UnityEngine.Object.FindFirstObjectByType<Luma.FirstLight>())
    throw new System.Exception("Expected a Full Space opening");
if (!UnityEditor.EditorApplication.ExecuteMenuItem("Tools/Flower/Check Android Project"))
    throw new System.Exception("Project check missing");
if (!System.IO.File.ReadAllText("Logs/FlowerCheck.txt").Contains("Android validation errors 0"))
    throw new System.Exception("See Logs/FlowerCheck.txt");
PreludeAndroid.BuildApk("Builds/Android/OUTPUT_NAME");
return "built";
'@
    $out = & unity command --project-path $root --timeout 1500 --result-only script eval --code ($code.Replace('OUTPUT_NAME',$name))
    if ($LASTEXITCODE -ne 0 -or ($out -join '') -notmatch 'built') { throw ($out -join ' ') }
    $hash = Get-PreludeHash $Apk
    Set-Content -LiteralPath "$Apk.sha256" -Value $hash -Encoding ascii
    Write-Host "Built $Apk"
    return
}
if (!$Device -or $Device.StartsWith('-')) { throw 'Provide explicit -Device from pico-cli device list' }
$hash = Get-PreludeHash $Apk
$Apk = (Resolve-Path -LiteralPath $Apk).Path
if (!(Test-Path -LiteralPath "$Apk.sha256") -or
    (Get-Content -LiteralPath "$Apk.sha256" -Raw).Trim() -ne $hash) { throw 'Build again or check the artifact hash' }
$type = if ($Stage -eq 'Headset') { 'real-device' } else { 'emulator' }
$online = (Invoke-PreludePico @('device','list')).devices
$match = @($online | Where-Object { $_.id -ceq $Device -and $_.type -eq $type -and $_.state -eq 'device' })
if ($match.Count -ne 1) { throw "Expected one online $type matching -Device" }
if ($Stage -eq 'Emulator') {
    $status = Invoke-PreludePico @('emulator','status','--adb-device',$Device)
    if (!$status.adbOnline -or $status.adbDeviceId -ne $Device -or
        (adb -s $Device shell getprop sys.boot_completed) -ne '1') { throw 'Wait for emulator boot' }
}
Write-Host "Verified target: $type"
if ($VerifyOnly) { return }
$installIssue=$false
if (!$CheckInstalled) {
    try {
        $install = Invoke-PreludePico @('app','install',$Apk,'--device',$Device,'--replace')
        if (!$install.installed) { throw 'No install receipt' }
    } catch {
        $installIssue=$true
        Write-Warning 'PICO CLI did not confirm installation. Verifying the installed APK before launch.'
    }
}
if (!(Test-PreludeInstalled $Device $hash)) {
    throw 'Cannot verify the installed base.apk against the selected build. No launch, uninstall or data clearing.'
}
if ($installIssue) { Write-Warning 'The installed SHA256 matches despite the missing receipt.' }
Write-Host 'Installed APK verified by SHA256.'
if ($CheckInstalled) { return }
$launch = Invoke-PreludePico @('app','launch',$package,'--device',$Device)
if (!$launch.activityStarted) { throw 'Launch failed' }
Start-Sleep -Seconds 5
$appProcess = adb -s $Device shell pidof $package
if (!$appProcess) { throw 'App not running. Inspect crash log.' }
Write-Host "Started PID $appProcess. Verify pet visibility and interaction separately."
