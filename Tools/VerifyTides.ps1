param(
    [switch]$Quick,
    [string]$UnityPath='D:\PICO\UnityEditors\6000.3.30f1\Editor\Unity.exe'
)
$ErrorActionPreference = 'Stop'
$root=(Resolve-Path "$PSScriptRoot/..").Path
if(Test-Path -LiteralPath "$root/Temp/UnityLockfile"){throw 'Close the Unity project before running physics checks.'}
New-Item -ItemType Directory -Path "$root/Logs" -Force | Out-Null
$log="$root/Logs/PhysXChecks.log"
$flags=@('-batchmode','-nographics','-quit','-projectPath',"`"$root`"",'-buildTarget','Android',
    '-executeMethod','VerifyArena.Run','-logFile',"`"$log`"")
if(!$Quick){$flags+='-fullArena'}
$job=Start-Process -FilePath $UnityPath -ArgumentList $flags -WindowStyle Hidden -Wait -PassThru
$report=Get-Content -LiteralPath $log | Select-String '^ArenaCheck|^Misses by form|^\d+ mirrored|error CS|Exception:'
$report | ForEach-Object Line
if($job.ExitCode -ne 0 -or !($report -match 'PASS')){throw "Check $log"}
