$ErrorActionPreference='Stop'
Set-Location -LiteralPath (Split-Path -Parent $PSScriptRoot)
pwsh -NoProfile -File Tools/PreviewPrelude.ps1 -EncodeOnly
if($LASTEXITCODE -ne 0){throw 'Encoding failed'}
$from='Logs/Passage.mp4';$to='Logs/Forum-Duel.mp4'
$events=Get-Content Logs/Prologue/cues.txt
$a=@($events|Where-Object {$_ -match ' Fight$'}|ForEach-Object {[int]($_.Split(' ')[0])/24.0})
$b=@($events|Where-Object {$_ -match ' Result$'}|ForEach-Object {[int]($_.Split(' ')[0])/24.0})
if($a.Count -ne 2 -or $b.Count -ne 2 -or $a[0] -ge $b[0] -or $b[0] -ge $a[1] -or $a[1] -ge $b[1]){throw 'Duels missing'}
$x=$a[0];$y=$b[0]+.7;$z=$a[1]
$filt="[0:v]trim=start=$x`:end=$y,setpts=PTS-STARTPTS[v0];[0:a]atrim=start=$x`:end=$y,asetpts=PTS-STARTPTS[a0];[0:v]trim=start=$z,setpts=PTS-STARTPTS[v1];[0:a]atrim=start=$z,asetpts=PTS-STARTPTS[a1];[v0][a0][v1][a1]concat=n=2:v=1:a=1[v][a]"
ffmpeg -v error -y -i $from -filter_complex $filt -map "[v]" -map "[a]" -threads 5 -c:v libx264 -crf 16 -preset fast -pix_fmt yuv420p -c:a aac -b:a 192k -movflags +faststart $to
if($LASTEXITCODE -ne 0){throw 'clip'}
foreach($item in @($from,$to)){
ffprobe -v error -show_entries stream=duration,nb_frames,width,height,channels -of compact $item
ffmpeg -v error -xerror -i $item -f null -
if($LASTEXITCODE -ne 0){throw 'decode'}}
