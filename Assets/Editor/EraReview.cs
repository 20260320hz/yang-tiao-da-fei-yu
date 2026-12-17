using System;
using System.IO;
using System.Reflection;
using UnityEditor.SceneManagement;
using UnityEngine;
using Luma;
using Object=UnityEngine.Object;

// All routes use the live garden and fight clock. Do not set the trial, victor or form directly.
public static class EraReview {
    const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
    const string folder="Logs/Playful/";
    static void Check(bool ok,string error){if(!ok)throw new InvalidOperationException(error);}
    public static void Verify(){
        Run();SkyReview.Run();GreetingReview.Run();RangeReview.Run();VerifyVisitors.Suite();
    }
    public static void Run(){
        const string path="Assets/Scenes/FirstLight.unity";
        Directory.CreateDirectory(folder);
        EditorSceneManager.OpenScene(path);
        var c=Object.FindFirstObjectByType<FirstLight>();c.preview=true;c.Bind();c.SeedPreview(4016);
        var type=c.GetType();
        object Read(string key)=>type.GetField(key,flags).GetValue(c);
        object Act(string key,params object[] a)=>type.GetMethod(key,flags).Invoke(c,a);
        var dome=c.transform.Find("Horizon").GetComponent<MeshRenderer>();
        var sky=Object.Instantiate(dome.sharedMaterial);dome.sharedMaterial=sky;type.GetField("sky",flags).SetValue(c,sky);
        var cam=Camera.main;
        var rt=RenderTexture.GetTemporary(1280,800,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,2);
        var old=RenderTexture.active;cam.targetTexture=rt;
        var tex=new Texture2D(1280,800,TextureFormat.RGB24,false);
        float time=15.2f;
        void Step(float dt=1f/24){time+=dt;c.Seek(time);}
        void Snap(string name){
            cam.Render();RenderTexture.active=rt;
            tex.ReadPixels(new Rect(0,0,1280,800),0,0,false);
            File.WriteAllBytes(folder+name+".jpg",tex.EncodeToJPG(91));
        }
        void Click(int n){
            var b=c.transform.Find("TideDesk/Key"+n);
            Check(b.gameObject.activeInHierarchy && (int)Act("Pick",b)==10+n &&
                (int)Act("Contact",b.position,0f)==10+n,"Unavailable button "+n+" at "+c.Step+" / "+c.Trial);
            Act("Key",n,time);Step();Step();
        }
        Genome Pet()=>(Genome)Read("friend");
        bool Active(string key)=>c.transform.Find(key).gameObject.activeInHierarchy;
        string DNA()=>Convert.ToBase64String(Pet().Pack());
        void Advance(int n){for(int i=0;i<n;i++)Step();}
        // These are unmodified companions. Their first two visible ages use one
        // nursery model while the original expression remains in the snapshot.
        string Form(FrameKind id)=>Pet().VisibleAge<=1 && !Pet().Ash?"Fry/Head/Eyes":"Body"+(int)id;
        void Inspect(string image){
            var g=Pet();var plan=new LifePlan(g);
            string dna=DNA();
            Advance(27);Snap(image);
            Check(Active("Garden/Cub/Lineage/"+Form(plan.frame)),"Wrong companion "+image);
            Check(Active("Garden/Cub/Lineage/Fry")!=Active("Garden/Cub/Lineage/Body"+(int)plan.frame),"Duplicate or missing character");
            Check((bool)Read("completed") && !Active("Garden/Fruit2"),"Still feeding");
            Check((int)Act("CallStar",c.transform.Find("Garden/Fruit2"))<0,"Hit disabled fruit");
            Check(Genome.TryRead(g.Pack(),out var twin) && new LifePlan(twin).frame==plan.frame,"Lost stage in transit");
            Advance(17);Check(DNA()==dna,"Molt during freeze");
        }
        void Spar(string tag){
            var body=new LifePlan(Pet()).frame;
            string dna=DNA();
            Click(Active("TideDesk/Key23")?23:10);
            Check(c.Step==FirstLight.Chapter.Fight,"Failed to enter "+tag);
            Advance(36);
            string torso="Voyage/Forum/Runner0/Lineage/"+Form(body);
            Check(Active(torso),"Mismatched player in fight "+tag);
            Snap("fight-"+tag);
            bool contact=false;
            var duel=(TideDuel)Read("duel");
            int cameos=0;
            for(int i=0;i<1400 && c.Step==FirstLight.Chapter.Fight;i++){
                Step();
                for(int side=0;side<2;side++){
                    var panel=c.transform.Find("Voyage/Closeup"+side);
                    if(!panel.gameObject.activeInHierarchy)continue;
                    Check(panel.GetComponentsInChildren<MeshRenderer>().Length>0,"Empty portrait "+tag);
                    if(cameos++==6)Snap("cameo-"+tag);
                }
                if(duel.units[0].damage+duel.units[1].damage>0 && !contact){
                    Snap("hit-"+tag);contact=true;
                }
            }
            Check(contact && c.Step==FirstLight.Chapter.Result,"No fight or result "+tag);
            Advance(13);
            Check(Active("Garden/Cub/Lineage/"+Form(body)),"Lost form at result");
            Click(13);Advance(13);Snap("replay-"+tag);
            Check(Active(torso),"Lost form in replay");
            Click(14);Advance(21);c.Choose(0,time);Step();Step();
            Check(c.Step==FirstLight.Chapter.Hub && DNA()==dna,"Changed after fight "+tag);
        }
        try{
            c.Seek(time);c.Choose(0,time);Step(2);c.Choose(1,time);Step(.58f);
            Click(30);Check(c.Trial==0,"Initial age");
            Inspect("egg");Spar("egg");
            Click(31);int previous=0;float duration=0;
            for(int f=0;f<4500 && c.Trial<6;f++){
                float aim=.36f*Mathf.Sin(duration*1.74f);
                if(c.Trial<2)Act("GuideLight",aim,.092f,true);
                else Act("GuideLight",aim,.234f,true);
                Step();duration+=1f/24;
                if(c.Trial!=previous){
                    previous=c.Trial;
                    Snap("stage-"+previous);
                    if(previous==2){
                        Click(30);Inspect("toddler");Spar("toddler");Click(31);
                        Click(24);Click(25);
                    }
                }
            }
            Check(c.Trial==6 && Pet().Age==6,"Did not grow");
            Inspect("adult");
            string grown=DNA();
            Click(34);Inspect("dust");Check(Pet().Ash,"No stardust");Spar("dust");
            Click(33);Check(DNA()==grown,"Rebirth changed genes");
            for(int a=5;a>=0;a--){
                Click(32);
                Check(Pet().VisibleAge==a,"Age skipped");
                Inspect("past-"+a);
            }
            Check(new LifePlan(Pet()).frame==FrameKind.Bud,"Cannot become egg");
            Spar("return");Click(33);Check(DNA()==grown,"Cannot return to adulthood");
            Debug.Log($"RangeTest Keepsake PASS growth={duration:F1}s trials={c.Trial} egg+juvenile+dust+rewind=4 fights & replays pack={Pet().Pack().Length}");
        }finally{
            cam.targetTexture=null;RenderTexture.active=old;RenderTexture.ReleaseTemporary(rt);
            Object.DestroyImmediate(tex);Object.DestroyImmediate(sky);
            EditorSceneManager.OpenScene(path);
        }
    }
}
