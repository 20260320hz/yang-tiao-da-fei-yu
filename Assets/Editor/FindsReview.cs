using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor.SceneManagement;
using UnityEngine;
using Luma;
using Object=UnityEngine.Object;
using V=UnityEngine.Vector3;
using Watch=System.Diagnostics.Stopwatch;

// Real materialized eggs. Start a new game and hit a live collider. Do not set a
// family, the gene, the habitat, the clock of an encounter or any quest flag.
public static class FindsReview {
    const string scene="Assets/Scenes/FirstLight.unity";
    const string folder="Logs/Strays/";
    const BindingFlags Flags=BindingFlags.NonPublic|BindingFlags.Instance;
    static void Test(bool yes,string message){if(!yes)throw new InvalidOperationException(message);}
    public static void Remake(){ReefMaker.BakeLife();Run();}
    public static void Run(){
        Test(Application.isBatchMode,"Batch only");
        Directory.CreateDirectory(folder);
        var args=Environment.GetCommandLineArgs();
        bool clip=Array.IndexOf(args,"-findMovie")>=0;
        bool real=Array.IndexOf(args,"-realFinds")>=0;
        bool tour=Array.IndexOf(args,"-mixTour")>=0;
        int runs=tour?9:1;
        using var report=new StreamWriter(folder+(real?"wild-pairs.csv":tour?"ordered-pairs.csv":"couples.csv"));
        report.WriteLine("sample,toy,genome,age,time,frames,wait,packed,second,accessory");
        for(int round=0;round<runs;round++){
            for(int item=0;item<9;item++){
                Trip(item,round,clip && round==0,real,tour,report);
                report.Flush();
            }
        }
        Debug.Log($"RangeTest Finds PASS hatches={runs*9} second-meals={runs*9} real={real}");
    }
    static void Trip(int n,int round,bool clip,bool real,bool tour,StreamWriter report){
        EditorSceneManager.OpenScene(scene);
        var c=Object.FindFirstObjectByType<FirstLight>();
        c.preview=true;c.Bind();c.SeedPreview(9276+round*161+n*13);
        var type=c.GetType();
        object Read(string key)=>type.GetField(key,Flags).GetValue(c);
        object Act(string key,params object[] a)=>type.GetMethod(key,Flags).Invoke(c,a);
        var dome=c.transform.Find("Horizon").GetComponent<MeshRenderer>();
        var sky=Object.Instantiate(dome.sharedMaterial);dome.sharedMaterial=sky;type.GetField("sky",Flags).SetValue(c,sky);
        var cam=Camera.main;var eyes=cam.transform.position;
        int w=real?864:1280,h=real?540:800;
        var rt=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,real?1:2);
        var old=RenderTexture.active;cam.targetTexture=rt;
        var tex=new Texture2D(w,h,TextureFormat.RGB24,false);
        Transform Find(string path)=>c.transform.Find(path);
        bool On(string path)=>Find(path).gameObject.activeInHierarchy;
        var charms=Find("Wilds/Strays");
        int frames=0,shot=0;
        float clock=15.2f,after=0;
        bool capture=false;
        var timer=Watch.StartNew();double last=0;
        void Save(string title){
            cam.Render();RenderTexture.active=rt;
            tex.ReadPixels(new Rect(0,0,w,h),0,0,false);
            File.WriteAllBytes(folder+title+".jpg",tex.EncodeToJPG(91));
        }
        float Tick(float step=-1){
            double stamp=timer.Elapsed.TotalSeconds;
            float dt=step>0?step:real?Mathf.Clamp((float)(stamp-last),.0001f,.099f):1f/24;
            last=stamp;clock+=dt;frames++;
            c.Seek(clock);
            if(real)cam.Render();
            if(clip && capture)Save($"grab{n}-{shot++:D4}");
            Test(eyes==cam.transform.position,"Viewer changed");
            return dt;
        }
        void Wait(float sec){float t=0;while(t<sec)t+=Tick();}
        void Click(int k){
            var b=Find("TideDesk/Key"+k);
            Test(b.gameObject.activeInHierarchy && (int)Act("Pick",b)==k+10 && (int)Act("Contact",b.position,0f)==k+10,"No key "+k);
            Act("Key",k,clock);Tick();
        }
        Genome Pet()=>(Genome)Read("friend");
        void Accept(Transform toy){
            Physics.SyncTransforms();
            var ray=new Ray(eyes,toy.position-eyes);
            Test(Physics.Raycast(ray,out var hit,12) && hit.transform==toy,"Toy "+toy.name+" hidden by "+(hit.transform?hit.transform.name:"empty"));
            int which=(int)Act("WorldTarget",toy);
            Test(which>=1200 && (int)Act("ReleaseWorld",which)==-2 && !(bool)Act("Offer",which),"Stale release");
            Test((int)Act("CallStar",Find("Garden/Fruit3"))<0 && !On("Wilds/Nuzzle"),"Stacked input");
        }
        try{
            c.Seek(clock);c.Choose(0,clock);Tick(2);c.Choose(1,clock);Tick(.58f);
            for(int j=0;j<n/3;j++)Click(24+j);
            var wanted=Find("Wilds/Strays/Trinket"+n);
            string initial=Convert.ToBase64String(Pet().Pack());
            float wait=0;
            bool Seen()=>wanted.gameObject.activeInHierarchy && charms.localScale.x>.88f;
            while(!Seen() && wait<20)wait+=Tick();
            Test(Seen() && c.Trial==0 && !Pet().Ash,"Unavailable imprint "+n);
            Accept(wanted);Wait(.21f);
            Click(0);Wait(.17f);
            Test(initial==Convert.ToBase64String(Pet().Pack()) && Seen(),"Cancel changed DNA");
            capture=true;Wait(.69f);
            Save("offering"+n);Accept(wanted);Wait(.28f);
            Save("flight"+n);
            if(!clip && n%3==0){
                Click(1);
                Test(!On("Wilds/Strays") && !On("Garden/Cub"),"Paused prop");
                Tick(.8f);clock-=.8f;Click(3);
            }
            while(c.Trial==0 && after<1.4f)after+=Tick();
            Test(c.Trial==1 && Pet().Age==1 && Pet().seasons[0]%16==n+1 &&
                (int)new LifePlan(Pet()).frame==n+1,"Imprint "+n+" got "+new LifePlan(Pet()).frame);
            Wait(.36f);Save("crack"+n);
            Test(On("Wilds/Hatching"),"No celebration");
            Click(30);Wait(1.32f);
            Save("baby"+n);
            var bytes=Pet().Pack();
            Test(!On("Wilds/Strays") && !On("Wilds/Hatching") && !On("Garden/Fruit1"),"Leaking");
            Test(bytes.Length==63 && Genome.TryRead(bytes,out var copy) && copy.Pack().SequenceEqual(bytes),"Snapshot");
            Wait(.63f);capture=false;
            Click(31);Wait(.96f);
            Test(On("Wilds/Strays") && On("Garden/Fruit1"),"No next stage");
            int wantedId=tour?(round+n+1)%9:(n+1)%3+3*(n/3);
            if(clip)wantedId=(int)Read("wandering");
            for(int j=0;j<3 && (int)Read("biome")!=wantedId/3;j++)Click(24+(int)Read("biome"));
            float secondWait=0;
            while((!On("Wilds/Strays/Trinket"+wantedId) || charms.localScale.x<.85f) && secondWait<30)
                secondWait+=Tick();
            Test(secondWait<30 && Pet().Age==1,"Missing second offering "+wantedId);
            int chosen=(int)Read("wandering");
            capture=true;Wait(.23f);
            Accept(Find("Wilds/Strays/Trinket"+chosen));Wait(1.21f);
            Test(Pet().Age==2 && !On("Wilds/Strays"),"Second ingredient failed");
            Click(30);Wait(1.57f);
            var look=new LifePlan(Pet());
            Test((Pet().seasons[1]&15)==wantedId+1,"Ingredient changed");
            Test(n==wantedId?look.graft==0:look.graft==n+1 || look.graft==wantedId+1,"Forgot one ingredient");
            string token="Garden/Cub/Lineage/Graft"+look.graft;
            if(look.graft>0)Test(On(token+"L") && On(token+"R"),"Missing limbs");
            Test(!On("Garden/Homecoming"),"Result keepsake leaked into habitat");
            Save("pair"+n+"-"+wantedId);Wait(.46f);capture=false;
            bytes=Pet().Pack();
            Test(bytes.Length==63 && Genome.TryRead(bytes,out var two) &&
                new LifePlan(two).graft==look.graft && two.Pack().SequenceEqual(bytes),"Pair restore");
            Click(32);Wait(.27f);
            Test(Pet().VisibleAge==1 && (look.graft==0 || !On(token+"R")),"Rewind leaked");
            Click(31);Wait(.94f);
            Test(Pet().VisibleAge==2 && (look.graft==0 || On(token+"L")),"Re-growth");
            // Later meals still count as diet. They must not skip all remaining stages.
            Test(On("Wilds/Strays"),"No next meal");
            Accept(Find("Wilds/Strays/Trinket"+Read("wandering")));Wait(1.21f);
            Test(Pet().Age==2 && !On("Wilds/Strays"),"Later stages skipped");
            Click(30);Wait(.22f);Click(31);Wait(.38f);
            Test(!On("Wilds/Strays"),"Retention minted an extra snack");
            report.WriteLine(FormattableString.Invariant($"{round},{n},{new LifePlan(Pet()).frame},{Pet().Age},{clock-17.78f:F3},{frames},{wait:F3},{bytes.Length},{chosen},{look.graft}"));
            Debug.Log($"Find sample {round}/{n} {new LifePlan(Pet()).frame} wait={wait:F2} frames={shot}");
        }finally{
            cam.targetTexture=null;RenderTexture.active=old;RenderTexture.ReleaseTemporary(rt);
            Object.DestroyImmediate(tex);Object.DestroyImmediate(sky);EditorSceneManager.OpenScene(scene);
        }
    }
}
