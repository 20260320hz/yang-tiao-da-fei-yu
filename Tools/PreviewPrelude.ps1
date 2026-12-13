$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
Set-Location -LiteralPath $root
$code=@'
using UnityEngine;
using UnityEditor;
using System.IO;
using System.Reflection;
var ctrl=UnityEngine.Object.FindFirstObjectByType<Luma.FirstLight>();
if(!EditorApplication.isPlaying||!ctrl)throw new System.Exception("Play FirstLight first");
var field=typeof(Luma.FirstLight).GetField("answered",BindingFlags.Instance|BindingFlags.NonPublic);
var cam=Camera.main;
var before=cam.fieldOfView;
var rt=RenderTexture.GetTemporary(1440,900,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,2);
var prev=RenderTexture.active;
var target=cam.targetTexture;
var tex=new Texture2D(1440,900,TextureFormat.RGB24,false);
Directory.CreateDirectory("Logs/Prologue");
try{
    ctrl.preview=true;
    field.SetValue(ctrl,-99f);
    cam.fieldOfView=59;
    cam.targetTexture=rt;
    for(int i=0;i<990;i++){
        if(i==831)field.SetValue(ctrl,27.7f);
        ctrl.Seek(i/30f);
        cam.Render();
        RenderTexture.active=rt;
        tex.ReadPixels(new Rect(0,0,1440,900),0,0,false);
        File.WriteAllBytes("Logs/Prologue/"+i.ToString("D4")+".jpg",tex.EncodeToJPG(95));
    }
}finally{
    cam.targetTexture=target;
    cam.fieldOfView=before;
    RenderTexture.active=prev;
    RenderTexture.ReleaseTemporary(rt);
    UnityEngine.Object.Destroy(tex);
    ctrl.preview=false;
}
return "captured";
'@
$result= & unity command --project-path $root --timeout 420 --result-only script eval --code $code
if($LASTEXITCODE -ne 0 -or ($result -join '') -notmatch 'captured'){throw ($result -join ' ')}
& ffmpeg -y -loglevel error -framerate 30 -i 'Logs/Prologue/%04d.jpg' -i Assets/Reef/TideScore.wav -i Assets/Reef/wake.wav -filter_complex '[2:a]adelay=27700:all=1[ans];[1:a][ans]amix=inputs=2:duration=first:normalize=0[a]' -map 0:v -map '[a]' -c:v libx264 -preset fast -crf 16 -pix_fmt yuv420p -c:a aac -b:a 192k -t 33 -movflags +faststart 'Logs/FirstLight.mp4'
if($LASTEXITCODE -ne 0){throw 'Video encoding failed'}
Get-Item Logs/FirstLight.mp4
