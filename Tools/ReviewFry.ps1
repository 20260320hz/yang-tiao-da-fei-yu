param(
    [ValidateSet("Arrival","Home","Campaign","Endurance","Hands")]
    [string]$Check="Home",
    [switch]$Bake,
    [switch]$Screens,
    [switch]$Comfort,
    [switch]$AllMeals,
    [switch]$PairMeals,
    [switch]$VisitRetry,
    [ValidateRange(1,100)]
    [int]$Cycles=2,
    [ValidatePattern('^\d+(,\d+)*$')]
    [string]$Seeds="8246,8565",
    [string]$UnityPath="D:\PICO\UnityEditors\6000.3.30f1\Editor\Unity.exe"
)
$ErrorActionPreference="Stop"
$root=(Resolve-Path "$PSScriptRoot/..").Path
if (!(Test-Path -LiteralPath $UnityPath -PathType Leaf)) {throw "Provide the Unity 6000.3.30f1 executable via -UnityPath"}
if (Test-Path -LiteralPath "$root/Temp/UnityLockfile"){
    # Failed batch runs can leave a stale file. Unity owns the file and its cleanup.
    if (Get-Process Unity -ErrorAction SilentlyContinue) {throw "Check whether this project is open in Unity"}
    try {$handle=[IO.File]::Open("$root/Temp/UnityLockfile",'Open','Read','None'); $handle.Dispose()}
    catch {throw "Project lock is still held"}
}
if ($Check -eq 'Arrival' -and !$Bake){throw 'The arrival suite saves the scene. Use -Bake explicitly.'}
if ($Bake -and $Check -notin 'Home','Arrival'){throw 'Use -Bake with Home or Arrival.'}
if ($Check -in 'Home','Arrival','Hands' -and ($Screens -or $Comfort -or $AllMeals -or $PairMeals -or $VisitRetry)){throw 'Use gameplay flags for Campaign or Endurance.'}
if ($AllMeals -and $PairMeals){throw 'Use PairMeals for all six meals per seed or AllMeals for one per seed.'}
if ($VisitRetry -and !$Comfort){throw 'VisitRetry requires Comfort.'}
Push-Location -LiteralPath $root
try {
    New-Item -ItemType Directory -Force -Path Logs | Out-Null
    $log="Logs/Review-$Check-$(Get-Date -Format yyyyMMdd-HHmmss).log"
    $flags=@('-batchmode','-quit','-projectPath',"`"$root`"",'-buildTarget','Android','-executeMethod')
    switch ($Check) {
        "Hands" {
            $flags+=@('DeskPoseReview.Hands','-stressDesk')
            $ok='^DeskPoseReview PASS'
        }
        "Home" {
            if($Bake){$flags+='GuideSchoolReview.BakeAndCheck'}
            else{$flags+='FryFirstPlay.CheckHome'}
            $flags+=@('-seat','3','-players','3','-visitHome')
            $ok='^FirstPlay PASS'
        }
        "Arrival" {
            $flags+=@('ArrivalReview.TrialSuite','-routes','8','-encore','-salutes','-pokeMovie')
            $ok='^RangeTest Showcase regression PASS'
        }
        default {
            $flags+=@('FryCampaignReview.Run','-campaignSeeds',$Seeds,'-campaignCycles',$Cycles)
            if ($Comfort){$flags+='-comfort'}
            if ($AllMeals){$flags+='-allMeals'}
            if ($PairMeals){$flags+='-pairMeals'}
            if ($VisitRetry){$flags+='-visitRetry'}
            if ($Screens){$flags+='-campaignShots'}
            if ($Check -eq "Endurance"){$flags+='-campaignRealtime'}else{$flags+='-campaign72'}
            $ok='^FryCampaign PASS'
        }
    }
    Write-Output "Unity log $root/$log"
    $flags+=@('-logFile',"`"$root/$log`"")
    $job=Start-Process -FilePath $UnityPath -WindowStyle Hidden -ArgumentList $flags -Wait -PassThru
    $lines=Get-Content -LiteralPath $log
    if($job.ExitCode -ne 0 -or !($lines -match $ok)){
        $lines | Select-String -Pattern 'error CS|^\w+Exception:|^Aborting|^FryCampaign seed=' | Select-Object -Last 6
        throw "Check $log"
    }
    if ($Check -in 'Campaign','Endurance'){
        python -X utf8 -B Tools/CampaignReport.py $log
        if ($LASTEXITCODE -ne 0){throw 'Campaign report incomplete'}
    }else{
        if ($Check -eq 'Hands' -and (@($lines -match '^DeskStress PASS').Count -ne 2 -or !($lines -match '^SystemHandReview PASS'))){
            throw "Incomplete hand and motion checks in $log"
        }
        $lines | Select-String -Pattern '^(DeskStress|DeskPoseReview|GuideSchool|FirstPlay|RangeTest Showcase|SystemHandReview) PASS'
    }
}finally{Pop-Location}
