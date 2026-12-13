using System;
using System.Reflection;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEditor.SceneManagement;
using Luma;
using Object=UnityEngine.Object;

public static class CaptureOrgans {
    const string PathName="Assets/Scenes/FirstLight.unity", Folder="Logs/OrganPreview";
    const BindingFlags Flags=BindingFlags.NonPublic|BindingFlags.Instance;
    static Genome Specimen(uint seed,int lift,int shell,int pulse,int fin,int tail,int width){
        var g=new Genome{seed=seed,lift=lift,shell=shell,pulse=pulse,fin=(byte)fin,tail=(byte)tail,width=(byte)width,memory=63};
        g.Express();return g;
    }
    static int FindEvasion(out float when,out int flyer){
        for(int i=0;i<42;i++){
            using var d=AnatomyChecks.Fixture(i);
            while(!d.Finished){
                d.Advance((d.Frames+1.01f)/60);
                if(d.cue!=TideDuel.Cue.FlyBy)continue;
                when=d.Time;flyer=d.speaker;
                Debug.Log($"ArenaCheck evasion #{i}, time {when}, flyer {flyer}");
                return i;
            }
        }
        when=0;flyer=0;return -1;
    }
    public static void Run(){
        if(!Application.isBatchMode)throw new InvalidOperationException("Use a clean batch session");
        Directory.CreateDirectory(Folder);
        var cues=new List<string>();
        var tex=new Texture2D(1280,800,TextureFormat.RGB24,false);
        var rt=RenderTexture.GetTemporary(1280,800,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,2);
        tex.hideFlags=HideFlags.HideAndDontSave;
        var prev=RenderTexture.active;
        int frame=0;
        try{
            int replay=FindEvasion(out float when,out int flyer);
            for(int round=replay>=0?-1:0;round<2;round++){
                bool highlight=round<0;
                EditorSceneManager.OpenScene(PathName);
                var ctrl=Object.FindFirstObjectByType<FirstLight>();
                ctrl.preview=true;ctrl.Bind();ctrl.SeedPreview(824+round);
                var type=ctrl.GetType();
                void Set(string key,object value)=>type.GetField(key,Flags).SetValue(ctrl,value);
                var sky=Object.Instantiate(ctrl.transform.Find("Horizon").GetComponent<MeshRenderer>().sharedMaterial);
                ctrl.transform.Find("Horizon").GetComponent<MeshRenderer>().sharedMaterial=sky;
                Set("sky",sky);
                ctrl.Seek(15.2f);ctrl.Choose(0,15.2f);ctrl.Seek(17.2f);
                var left=round==0?Specimen(75,84,16,52,246,211,89):Specimen(103,54,66,45,48,241,120);
                var right=round==0?Specimen(128,26,48,42,36,171,208):Specimen(211,54,66,45,148,90,125);
                using var sample=highlight?AnatomyChecks.Fixture(replay):null;
                if(highlight){left=sample.units[0].gene;right=sample.units[1].gene;}
                Set("friend",left);Set("enemy",right);Set("trial",true);
                if(round==0)ctrl.SeedPreview(824);
                type.GetMethod("State",Flags).Invoke(ctrl,new object[]{FirstLight.Chapter.Fight,18f});
                using var initial=(TideDuel)type.GetField("duel",Flags).GetValue(ctrl);
                var d=sample??initial;
                if(highlight)Set("duel",d);
                // Explicit fixtures stress combinations. No scripted damage, aiming, decisions or movement.
                var a=d.units[0];var b=d.units[1];
                if(!highlight)a.anatomy=round==0?new Anatomy(a,3,1,4,2):new Anatomy(a,0,2,0,3);
                if(!highlight)b.anatomy=round==0?new Anatomy(b,6,3,0,3,2):new Anatomy(b,5,1,2,1);
                var cam=Camera.main;
                cam.targetTexture=rt;
                var world=ctrl.transform.Find("Voyage");
                var court=world.Find("Forum");
                var ticker=world.Find("Dispatch");
                var pos=cam.transform.position;var rot=cam.transform.rotation;float fov=cam.fieldOfView;
                var hide=new List<GameObject>();
                var hud=new List<Transform>{world.Find("Title")};
                for(int k=0;k<2;k++){
                    foreach(string name in new[]{"Health","Action","Answer","Closeup"})hud.Add(world.Find(name+k));
                    hud.Add(court.Find("Runner"+k+"/Anatomy/Capacity"));hud.Add(court.Find("Runner"+k+"/Anatomy/Stamina"));
                }
                int start=frame,read=0,call=-1,subject=0,cut=-1000;
                Vector3 bearing=Vector3.zero;
                float t=highlight?Mathf.Max(0,when-1.05f):0;
                if(highlight){
                    subject=flyer;
                    d.Advance(t);
                    read=d.events.Count;
                }
                float maxY=0;
                cues.Add(frame+" Fight");
                for(int j=0;j<1200;j++){
                    ctrl.Seek(18+t);
                    if(ctrl.Step!=FirstLight.Chapter.Fight)break;
                    while(read<d.events.Count){
                        var e=d.events[read++];
                        cues.Add(frame+" "+(e.charged||e.ram?"cast":"hit"));
                    }
                    if(a.pos.Y>maxY)maxY=a.pos.Y;
                    if(call!=d.cueCount){
                        call=d.cueCount;
                        Debug.Log($"ArenaCheck cue {frame} {d.cue} side {d.speaker}");
                        if(!highlight && !d.Finished && (d.cue==TideDuel.Cue.FlyBy && frame-cut>36 || frame-cut>108 &&
                           (d.cue==TideDuel.Cue.Flight || d.cue==TideDuel.Cue.Rush || d.cue==TideDuel.Cue.Block || d.cue==TideDuel.Cue.Lead))){
                            subject=d.speaker;cut=frame;
                            var forward=court.Find("Runner"+subject+"/Coat").forward;
                            bearing=Vector3.ProjectOnPlane(forward,Vector3.up).normalized;
                        }
                    }
                    if(highlight && t>when+.63f)break;
                    if(highlight && cut<0){
                        cut=frame;
                        bearing=Vector3.ProjectOnPlane(court.Find("Runner"+subject+"/Coat").forward,Vector3.up).normalized;
                    }
                    int age=frame-cut;
                    bool close=highlight || age<36 && !d.Finished;
                    if(close){
                        var torso=court.Find("Runner"+subject+"/Coat");
                        float p=age/(highlight?86f:36f);
                        var target=torso.position+Vector3.up*.045f+bearing*.09f;
                        if(highlight)target=Vector3.Lerp(target,court.Find("Runner"+(1-subject)+"/Coat").position,.29f);
                        var approach=Quaternion.AngleAxis((subject==0?1:-1)*(highlight?91-13*p:63-19*p),Vector3.up)*bearing;
                        cam.transform.position=target+approach*(highlight?2.98f-.38f*p:2.1f-.26f*p)+Vector3.up*.44f;
                        cam.transform.LookAt(target,Vector3.up);cam.fieldOfView=40;
                        foreach(var h in hud)if(h.gameObject.activeSelf){hide.Add(h.gameObject);h.gameObject.SetActive(false);}
                        ticker.position=cam.transform.TransformPoint(new Vector3(0,-.259f,1));
                        ticker.rotation=cam.transform.rotation;
                        ticker.localScale=Vector3.one*1.27f;
                    }
                    cam.Render();RenderTexture.active=rt;
                    if(close){
                        foreach(var h in hide)h.SetActive(true);
                        hide.Clear();cam.transform.SetPositionAndRotation(pos,rot);cam.fieldOfView=fov;
                    }
                    t+=(close?.47f:1f)/24f;
                    tex.ReadPixels(new Rect(0,0,1280,800),0,0,false);
                    File.WriteAllBytes(Folder+"/"+frame.ToString("D4")+".jpg",tex.EncodeToJPG(94));
                    frame++;
                }
                if(highlight && d.confirmedFlyBy==0)throw new Exception("Evasion replay diverged");
                if(!highlight && (!d.Finished || d.events.Count==0))throw new Exception("No fight");
                if(!highlight)cues.Add((frame-17)+" "+(d.Victory?"win":"loss"));
                Debug.Log($"ArenaCheck preview {round} frames {start}..{frame} HP {a.hp}/{b.hp} air {maxY} wing {a.anatomy.launches} events {read}");
                cam.targetTexture=null;RenderTexture.active=prev;
            }
            cues.Add(frame+" end");
            File.WriteAllLines(Folder+"/cues.txt",cues);
        }finally{
            RenderTexture.active=prev;RenderTexture.ReleaseTemporary(rt);Object.DestroyImmediate(tex);
            EditorSceneManager.OpenScene(PathName);
        }
    }
}
