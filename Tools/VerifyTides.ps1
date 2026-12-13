$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath (Split-Path -Parent $PSScriptRoot)
Add-Type -Path @('Assets/Reef/Genome.cs','Assets/Reef/TideDuel.cs','Assets/Reef/TideArts.cs','Assets/Reef/CurrentPhysics.cs','Tools/CurrentChecks.cs')
[CurrentChecks]::Run()
$rng=[Random]::new(22)
$patterns=[System.Collections.Generic.HashSet[int]]::new()
$cases=$unfinished=$skills=$misses=$guards=$rams=$overlaps=0
foreach($recipe in 0..5){
    $wins=$draws=$seconds=0
    foreach($j in 1..70){
        $a=[Luma.Genome]::new()
        $b=[Luma.Genome]::new()
        $a.seed=$rng.Next()
        $b.seed=$rng.Next()
        foreach($k in 1..3){
            $a.Inherit($recipe,$null,$rng)
            $b.Inherit($rng.Next(6),$null,$rng)
        }
        [void]$patterns.Add($a.Pattern)
        $cases++
        $copy=$null
        $bytes=$a.Pack()
        if($bytes.Length -ne 48 -or $bytes.Length -gt 2000 -or ![Luma.Genome]::TryRead($bytes,[ref]$copy)){throw "Snapshot $cases"}
        $bytes[9]=$bytes[9] -bxor 1
        $bad=$null
        if([Luma.Genome]::TryRead($bytes,[ref]$bad)){throw "Corrupt $cases"}
        $d=[Luma.TideDuel]::new($a,$b)
        $replay=[Luma.TideDuel]::new($copy,$b)
        if($d.events.Count -ne 0 -or $d.Finished){throw 'Future results at spawn'}
        if($j -le 3){
            foreach($f in 1..768){$d.Advance($f/24.0);if($d.Finished){break}}
            foreach($f in 1..2880){$replay.Advance($f/90.0);if($replay.Finished){break}}
        }else{
            $d.Advance(32)
            foreach($second in 1..32){$replay.Advance($second)}
        }
        if(![float]::IsFinite($d.units[0].pos.LengthSquared()+$d.units[1].pos.LengthSquared())){throw "Invalid motion"}
        if(!$d.Finished -or !$replay.Finished -or $d.events.Count -ne $replay.events.Count -or $d.EndTime -ne $replay.EndTime -or $d.Victory -ne $replay.Victory -or $d.Draw -ne $replay.Draw){throw "Finish $cases"}
        $prev=0
        for($i=0;$i -lt $d.events.Count;$i++){
            $e=$d.events[$i]
            if(!$e.Equals($replay.events[$i]) -or $e.when -lt $prev -or $e.damage -le 0){throw "Bad contact $cases/$i"}
            $prev=$e.when
            $skills+=[int]$e.charged
            $guards+=[int]$e.blocked
            $rams+=[int]$e.ram
        }
        foreach($u in $d.units){$misses+=$u.misses}
        $overlaps+=[int]($d.ConcurrentTicks -gt 0)
        $wins+=[int]$d.Victory
        $draws+=[int]$d.Draw
        $seconds+=$d.EndTime
        $unfinished+=[int]($d.EndTime -ge 32)
    }
    "$recipe / 70 : wins $wins, draws $draws, mean $([Math]::Round($seconds/70,2)) s"
}
$v=[System.Numerics.Vector3]
if(![Luma.TideDuel]::Swept(-$v::UnitX,$v::UnitX,.1) -or [Luma.TideDuel]::Swept($v::UnitX,$v::UnitY,.1)){throw 'Swept contacts'}
$hostPet=[Luma.Genome]::new()
$donor=[Luma.Genome]::new()
$donor.pulse=100
$donor.Express()
$hostPet.Inherit(6,$donor,[Random]::new(19))
if($hostPet.pulse -le $hostPet.lift -or $hostPet.pulse -le $hostPet.shell){throw 'Fusion'}
if($patterns.Count -ne 7 -or !$skills -or !$guards -or !$rams -or !$misses -or !$overlaps){throw 'Coverage'}
"$cases round trips, corrupt rejects and identical replays. Patterns=$($patterns.Count) charged=$skills guarded=$guards rams=$rams misses=$misses simultaneous=$overlaps timeout=$unfinished"
