$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath (Split-Path -Parent $PSScriptRoot)
Add-Type -Path @('Assets/Reef/Genome.cs','Assets/Reef/TideDuel.cs')
$rng = [Random]::new(810)
$wins=0
$skills=0
$guards=0
$shapes=[System.Collections.Generic.HashSet[int]]::new()
foreach($i in 1..300){
    $a=[Luma.Genome]::new()
    $b=[Luma.Genome]::new()
    $a.seed=$i
    foreach($j in 1..3){
        $w=[int[]]@(1,1,1)
        $w[$rng.Next(3)]=8
        $a.Adopt($w,$rng)
        $b.Adopt([int[]]@(3,4,3),$rng)
    }
    [void]$shapes.Add($a.Dominant)
    $copy=$null
    $bytes=$a.Pack()
    if($bytes.Length -ne 32 -or ![Luma.Genome]::TryRead($bytes,[ref]$copy)){throw "Snapshot $i"}
    $bytes[9]=$bytes[9] -bxor 1
    $bad=$null
    if([Luma.Genome]::TryRead($bytes,[ref]$bad)){throw "Corrupt snapshot $i"}
    $a1=[Luma.TideDuel]::new($a,$b)
    $a2=[Luma.TideDuel]::new($copy,$b)
    if($a1.events.Count -ne $a2.events.Count -or $a1.events[-1].remaining -ne 0){throw "Finish $i"}
    $prev=0
    for($k=0;$k -lt $a1.events.Count;$k++){
        $e=$a1.events[$k]
        if(!$e.Equals($a2.events[$k]) -or $e.when -le $prev -or $e.damage -le 0){throw "Replay $i/$k"}
        $prev=$e.when
        $skills+=[int]$e.charged
        $guards+=[int]$e.blocked
    }
    $wins+=[int]$a1.Victory
}
if($shapes.Count -ne 3 -or $wins -eq 300 -or !$wins -or !$skills -or !$guards){throw 'Coverage'}
"300 round trips, 300 corrupt rejects, 300 identical replays. Wins=$wins Charged=$skills Guards=$guards Shapes=$($shapes.Count)"
