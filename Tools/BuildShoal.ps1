param(
    [switch]$Capture,
    [switch]$Practice,
    [switch]$Rebuild,
    [string]$UnityPath='D:\PICO\UnityEditors\6000.3.30f1\Editor\Unity.exe'
)
$ErrorActionPreference='Stop'
$base=(Resolve-Path "$PSScriptRoot/..").Path
if (!(Test-Path -LiteralPath $UnityPath -PathType Leaf)) { throw 'Provide Unity 6000.3.30f1 via -UnityPath' }
if (Test-Path -LiteralPath "$base/Temp/UnityLockfile") { throw 'Close the Unity project first' }
Push-Location -LiteralPath $base
try {
    New-Item -ItemType Directory -Path 'Builds/Android','Logs' -Force | Out-Null
    $prefix=if($Practice){"Practice"}else{"Shoal"}
    $apk="Builds/Android/$prefix-"+(Get-Date -Format 'yyyyMMdd-HHmmss')+".apk"
    $log="Logs/ShoalBatch.log"
    if(Test-Path -LiteralPath $apk){throw "Output already exists: $apk"}
    $flags=@('-batchmode','-quit','-projectPath',"`"$base`"","-buildTarget","Android","-executeMethod","VerifyTouchPaths.Check")
    if($Practice){ $flags+='-practiceReef' }
    if($Rebuild){ $flags+='-upgradeReef' }
    if($Capture){ $flags+='-captureReef' }
    $flags+=@('-buildOutput',$apk,'-logFile',"`"$base/$log`"")
    $job=Start-Process -FilePath $UnityPath -WindowStyle Hidden -ArgumentList $flags -Wait -PassThru
    Get-Content $log | Select-String 'error CS|Exception:|\[TouchCheck\]|\[Prelude\]|^Aborting|^Exiting batchmode' | Select-Object -Last 14
    if($job.ExitCode -ne 0 -or !(Test-Path -LiteralPath $apk)){throw "Check $log"}
    $hash=(Get-FileHash $apk -Algorithm SHA256).Hash
    Set-Content "$apk.sha256" $hash -Encoding ascii
    Write-Output "$apk $hash"
    pwsh -NoProfile -File Tools/Prelude.ps1 Check -Apk $apk
    if($LASTEXITCODE -ne 0){throw 'Project or APK verification failed'}
} finally { Pop-Location }
