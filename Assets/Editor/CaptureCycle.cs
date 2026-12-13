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
            var replay=typeof(FirstLight).GetMethod("DrawReplay",BindingFlags.NonPublic|BindingFlags.Instance);
            var habitat=typeof(FirstLight).GetField("habitat",BindingFlags.NonPublic|BindingFlags.Instance);
            var visitor=habitat.FieldType.GetField("visitor");
            var rescues=habitat.FieldType.GetField("rescues");
            int previous=0,earned=-1,stamp=0;
            ctrl.previewSignal=n=>cues.Add(stamp+" "+n);
            for(int i=0;i<4096;i++){
                stamp=i;
                float t=i/24f;
                int age=i-changed;
                int choice=-1;
                switch(ctrl.Step){
                    case FirstLight.Chapter.Shell: if(i==409)choice=0;break;
                    case FirstLight.Chapter.Guide: if(age==40)choice=0;break;
                    case FirstLight.Chapter.Result:if(age==42 && duels==1)choice=0;break;
                    case FirstLight.Chapter.Hub:
                        var h=habitat.GetValue(ctrl);
                        int live=(int)visitor.GetValue(h);
                        if(live!=previous){
                            if(live!=0)cues.Add(i+" Visitor"+live);
                            else{earned=i;cues.Add(i+" Departure");}
                            previous=live;
                        }
                        float x=.332f*Mathf.Sin(age*.044f),y=.348f+.041f*Mathf.Sin(age*.032f);
                        if(live!=0){
                            float at=(float)habitat.FieldType.GetField("visitClock").GetValue(h);
                            int d=(int)habitat.FieldType.GetField("companionSide").GetValue(h);
                            if(live==1){x=d*(.34f-.68f*Mathf.Clamp01((at-2)/9));y=.112f;}
                            if(live==2){x=Mathf.Repeat(at,4.9f)<1.5f?-.34f:.34f;y=.09f;}
                            if(live==3){x=at<2.65f?-.315f:at<4.7f?0f:.324f;y=.078f;}
                            if(live==4)y=.192f+.13f*Mathf.Sin(at*2.5f);
                        }
                        guide.Invoke(ctrl,new object[]{x,y,true});
                        if(earned>0 && i-earned==102){
                            if((int)rescues.GetValue(h)==0)throw new System.Exception("No visitor reward in preview");
                            key.Invoke(ctrl,new object[]{10,t});
                        }
                        break;
                }
                if(choice>=0){ctrl.Choose(choice,t);}
                if(finish>=0 && i==finish+57){key.Invoke(ctrl,new object[]{13,t});cues.Add(i+" Replay");}
                if(finish>=0 && i==finish+169)key.Invoke(ctrl,new object[]{15,t});
                if(finish>=0 && i>finish+57)replay.Invoke(ctrl,new object[]{1f/24});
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
                if(finish>0 && i==finish+291){cues.Add((i+1)+" end");break;}
            }
        }finally{
            cam.targetTexture=target;RenderTexture.active=prev;RenderTexture.ReleaseTemporary(rt);
            if(Application.isPlaying)Object.Destroy(tex);else Object.DestroyImmediate(tex);
            ctrl.previewSignal=null;ctrl.preview=false;
        }
        if(finish<0 || ctrl.Step!=Luma.FirstLight.Chapter.Result)throw new System.Exception("No second result: "+ctrl.Step+" "+ctrl.Trial+" "+string.Join(",",cues)+"");
        Debug.Log($"Captured two fights, a visit and replay. Frames {finish+292}");
        if(!dry)File.WriteAllLines("Logs/Prologue/cues.txt",cues);
    }
}
