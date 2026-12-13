using UnityEngine;
using System.IO;
using System.Reflection;
using System.Collections.Generic;
using Luma;
public static class CaptureCycle
{
    public static void Run(FirstLight ctrl){
        if(ctrl.Step!=FirstLight.Chapter.Shell)throw new System.Exception("Start with an untouched egg");
        if(!Application.isPlaying){
            ctrl.Bind();
            var sky=ctrl.transform.Find("Horizon").GetComponent<MeshRenderer>();
            var material=Object.Instantiate(sky.sharedMaterial);
            sky.sharedMaterial=material;
            typeof(FirstLight).GetField("sky",BindingFlags.NonPublic | BindingFlags.Instance).SetValue(ctrl,material);
        }
        var cam=Camera.main;
        var rt=RenderTexture.GetTemporary(1280,800,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,2);
        var prev=RenderTexture.active;var target=cam.targetTexture;
        var tex=new Texture2D(1280,800,TextureFormat.RGB24,false);
        Directory.CreateDirectory("Logs/Prologue");
        var cues=new List<string>();
        var plan=typeof(Luma.FirstLight).GetField("duel",BindingFlags.Instance|BindingFlags.NonPublic);
        var old=ctrl.Step;
        var finish=-1;int battleStart=0;
        bool dry=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-dryReef")>=0;
        try{
            ctrl.preview=true;
            cam.targetTexture=rt;
            ctrl.SeedPreview(145022);
            int changed=0,duels=0;
            var key=typeof(FirstLight).GetMethod("Key",BindingFlags.NonPublic|BindingFlags.Instance);
            var guide=typeof(FirstLight).GetMethod("GuideLight",BindingFlags.NonPublic|BindingFlags.Instance);
            for(int i=0;i<3200;i++){
                float t=i/24f;
                int age=i-changed;
                int choice=-1;
                switch(ctrl.Step){
                    case FirstLight.Chapter.Shell: if(i==409)choice=0;break;
                    case FirstLight.Chapter.Guide: if(age==40)choice=0;break;
                    case FirstLight.Chapter.Result:if(age==42 && duels==1)choice=0;break;
                    case FirstLight.Chapter.Hub:
                        guide.Invoke(ctrl,new object[]{.339f*Mathf.Sin(age*.044f),.21f+.151f*Mathf.Sin(age*.032f),true});
                        if(age==512)key.Invoke(ctrl,new object[]{10,t});
                        break;
                }
                if(choice>=0){ctrl.Choose(choice,t);}
                ctrl.Seek(t);
                if(ctrl.Step!=old){
                    old=ctrl.Step;changed=i;
                    cues.Add(i+" "+old);
                    if(old==Luma.FirstLight.Chapter.Fight)battleStart=i;
                    if(old==Luma.FirstLight.Chapter.Result){
                        duels++;if(duels==2)finish=i;
                        var duel=(Luma.TideDuel)plan.GetValue(ctrl);
                        foreach(var ev in duel.events)cues.Add((battleStart+Mathf.RoundToInt(ev.when*24))+" "+(ev.charged||ev.ram?"cast":"hit"));
                        cues.Add(i+" "+(duel.Draw?"heart":duel.Victory?"win":"loss"));
                    }
                }
                if(!dry){
                    cam.Render();RenderTexture.active=rt;
                    tex.ReadPixels(new Rect(0,0,1280,800),0,0,false);
                    File.WriteAllBytes("Logs/Prologue/"+i.ToString("D4")+".jpg",tex.EncodeToJPG(93));
                }
                if(finish>0 && i==finish+54){cues.Add((i+1)+" end");break;}
            }
        }finally{
            cam.targetTexture=target;RenderTexture.active=prev;RenderTexture.ReleaseTemporary(rt);
            if(Application.isPlaying)Object.Destroy(tex);else Object.DestroyImmediate(tex);
            ctrl.preview=false;
        }
        if(finish<0 || ctrl.Step!=Luma.FirstLight.Chapter.Result)throw new System.Exception("No second result: "+ctrl.Step+" "+ctrl.Trial+" "+string.Join(",",cues)+"");
        if(!dry)File.WriteAllLines("Logs/Prologue/cues.txt",cues);
    }
}
