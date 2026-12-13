param([switch]$EncodeOnly)
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
Set-Location -LiteralPath $root
$code=@'
using UnityEngine;
using UnityEditor;
var ctrl=Object.FindFirstObjectByType<Luma.FirstLight>();
if(!EditorApplication.isPlaying || !ctrl || ctrl.Step!=Luma.FirstLight.Chapter.Shell)
    throw new System.Exception("Start FirstLight in Play and leave the egg untouched");
CaptureCycle.Run(ctrl);
return "captured";
'@
if(!$EncodeOnly){
    $result= & unity command --project-path $root --timeout 420 --result-only script eval --code $code
    if($LASTEXITCODE -ne 0 -or ($result -join '') -notmatch 'captured'){throw ($result -join ' ')}
}
python Tools/MixPass.py
if($LASTEXITCODE -ne 0){throw 'Mix failed'}
$frames=[int]((Get-Content Logs/Prologue/cues.txt -Tail 1).Split(' ')[0])
& ffmpeg -loglevel error -y -framerate 24 -i 'Logs/Prologue/%04d.jpg' -i Logs/Prologue/track.wav -map 0:v -map 1:a -frames:v $frames -shortest -c:v libx264 -crf 16 -preset fast -pix_fmt yuv420p -c:a aac -b:a 224k -movflags +faststart 'Logs/Passage.mp4'
if($LASTEXITCODE -ne 0){throw 'Video encoding failed'}
Get-Item Logs/Passage.mp4
