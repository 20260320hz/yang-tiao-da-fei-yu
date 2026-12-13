using UnityEngine;
using UnityEditor.SceneManagement;
using System.IO;
using System.Reflection;
using Luma;
using Object=UnityEngine.Object;
public static class GardenReview {
    const BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
    public static void Refresh(){
        ReefMaker.AddOrgans();Run();
    }
    public static void Run(){
        Review();
        VerifyTouchPaths.Check();
    }
    static void Review(){
        if(!Application.isBatchMode)throw new System.Exception("Batch only");
        string path="Assets/Scenes/FirstLight.unity";
        EditorSceneManager.OpenScene(path);
        var c=Object.FindFirstObjectByType<FirstLight>();c.preview=true;c.Bind();
        var type=c.GetType();c.SeedPreview(734);
        void Do(string name,params object[] args)=>type.GetMethod(name,Flags).Invoke(c,args);
        var dome=c.transform.Find("Horizon").GetComponent<MeshRenderer>();
        var sky=Object.Instantiate(dome.sharedMaterial);dome.sharedMaterial=sky;type.GetField("sky",Flags).SetValue(c,sky);
        var cam=Camera.main;
        var rt=RenderTexture.GetTemporary(1280,800,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,2);
        var old=RenderTexture.active;
        cam.targetTexture=rt;
        var tex=new Texture2D(1280,800,TextureFormat.RGB24,false);
        float now=15.2f;
        void Advance(float dt=.05f){now+=dt;c.Seek(now);}
        void Command(int id){Do("Key",id,now);Advance();}
        void Shot(string name){
            cam.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,1280,800),0,0,false);
            File.WriteAllBytes("Logs/Garden-"+name+".jpg",tex.EncodeToJPG(94));
        }
        try{
            c.Seek(now);Shot("egg");c.Choose(0,now);Advance(2);Shot("guide");
            c.Choose(1,now);Advance(.55f);Shot("open");
            var save=(string)type.GetMethod("CheckpointJson",Flags).Invoke(c,new object[]{c.Step});
            string previous="";
            for(int run=0;run<2;run++){
                if(run==1){Do("ResumeCheckpoint",save,now);Advance();}
                for(int i=0;i<540;i++){
                    float x=.338f*Mathf.Sin(i*.049f),y=run==0?.094f:.372f;
                    Do("GuideLight",x,y,true);Advance();
                    if(i==150)Shot("follow"+run);
                }
                var g=(Genome)type.GetField("friend",Flags).GetValue(c);
                Debug.Log($"GardenReview path {run} lift {g.lift} shell {g.shell} pulse {g.pulse} molts {c.Trial}");
                string specimen=System.Convert.ToBase64String(g.Pack());
                if(previous==specimen || c.Trial==0 || (run==0?g.shell<=Mathf.Max(g.lift,g.pulse):g.lift<=Mathf.Max(g.shell,g.pulse)))
                    throw new System.Exception("Guided growth did not diverge");
                previous=specimen;
                Shot("body"+run);
            }
            Command(1);Shot("pause");Command(6);Shot("quit");Command(7);Command(3);
            Command(10);
            for(int i=0;i<710 && c.Step==FirstLight.Chapter.Fight;i++){
                Advance();if(i==69)Shot("duel");
            }
            Advance(.61f);Shot("end");Command(13);Do("DrawReplay",2.1f);Shot("replay");
            var moment=(float)type.GetField("cutAt",Flags).GetValue(c);
            type.GetField("replayTime",Flags).SetValue(c,moment);Do("DrawReplay",0f);Shot("moment");
            Command(15);Do("DrawReplay",.5f);Shot("angle");Command(14);Advance(.65f);c.Choose(0,now);Advance();
            Shot("return");
            Debug.Log("GardenReview returned to "+c.Step);
        }finally{
            cam.targetTexture=null;RenderTexture.active=old;RenderTexture.ReleaseTemporary(rt);
            Object.DestroyImmediate(tex);EditorSceneManager.OpenScene(path);
        }
    }
}