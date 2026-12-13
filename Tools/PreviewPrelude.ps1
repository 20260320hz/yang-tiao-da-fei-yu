$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
Set-Location -LiteralPath $root
$code=@'
using UnityEngine;
using UnityEditor;
using System.IO;
using System.Reflection;
using System.Collections.Generic;
var ctrl=Object.FindFirstObjectByType<Luma.FirstLight>();
if(!EditorApplication.isPlaying || !ctrl || ctrl.Step!=Luma.FirstLight.Chapter.Shell)
    throw new System.Exception("Start FirstLight in Play and leave the egg untouched");
var cam=Camera.main;
var rt=RenderTexture.GetTemporary(1280,800,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,2);
var prev=RenderTexture.active;var target=cam.targetTexture;
var tex=new Texture2D(1280,800,TextureFormat.RGB24,false);
Directory.CreateDirectory("Logs/Prologue");
var cues=new List<string>();
var plan=typeof(Luma.FirstLight).GetField("duel",BindingFlags.Instance|BindingFlags.NonPublic);
var old=ctrl.Step;
var finish=-1;
try{
    ctrl.preview=true;
    cam.targetTexture=rt;
    for(int i=0;i<1440;i++){
        float t=i/24f;
        if(i==312 || i==388 || i==409 || i==471 || i==526 || i==585 || i==648 || i==finish+61 && finish>0)
            ctrl.Choose(i==526?1:0,t);
        if(i==388)cues.Add(i+" heart");
        ctrl.Seek(t);
        if(ctrl.Step!=old){
            old=ctrl.Step;
            cues.Add(i+" "+old);
            if(old==Luma.FirstLight.Chapter.Fight){
                var duel=(Luma.TideDuel)plan.GetValue(ctrl);
                foreach(var ev in duel.events)cues.Add((i+Mathf.RoundToInt(ev.when*24))+" "+(ev.charged?"cast":"hit"));
                cues.Add((i+Mathf.RoundToInt((duel.events[duel.events.Count-1].when+1.05f)*24))+" "+(duel.Victory?"win":"loss"));
            }
            if(old==Luma.FirstLight.Chapter.Result)finish=i;
        }
        cam.Render();RenderTexture.active=rt;
        tex.ReadPixels(new Rect(0,0,1280,800),0,0,false);
        File.WriteAllBytes("Logs/Prologue/"+i.ToString("D4")+".jpg",tex.EncodeToJPG(93));
        if(finish>0 && i==finish+114){cues.Add((i+1)+" end");break;}
    }
}finally{
    cam.targetTexture=target;RenderTexture.active=prev;RenderTexture.ReleaseTemporary(rt);
    Object.Destroy(tex);
    ctrl.preview=false;
}
if(finish<0 || ctrl.Step!=Luma.FirstLight.Chapter.Feed)throw new System.Exception("Cycle did not return to Feed");
File.WriteAllLines("Logs/Prologue/cues.txt",cues);
return "captured";
'@
$result= & unity command --project-path $root --timeout 420 --result-only script eval --code $code
if($LASTEXITCODE -ne 0 -or ($result -join '') -notmatch 'captured'){throw ($result -join ' ')}
python Tools/MixPass.py
if($LASTEXITCODE -ne 0){throw 'Mix failed'}
$frames=[int]((Get-Content Logs/Prologue/cues.txt -Tail 1).Split(' ')[0])
& ffmpeg -loglevel error -y -framerate 24 -i 'Logs/Prologue/%04d.jpg' -i Logs/Prologue/track.wav -map 0:v -map 1:a -frames:v $frames -shortest -c:v libx264 -crf 16 -preset fast -pix_fmt yuv420p -c:a aac -b:a 224k -movflags +faststart 'Logs/Passage.mp4'
if($LASTEXITCODE -ne 0){throw 'Video encoding failed'}
Get-Item Logs/Passage.mp4
