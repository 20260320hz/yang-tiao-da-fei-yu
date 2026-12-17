using System;
using System.IO;
using System.Reflection;
using UnityEditor.SceneManagement;
using UnityEngine;
using Luma;
using Object=UnityEngine.Object;

// Exercise actual menus and battles first. The final matrix injects 55 visual fixtures.
public static class JournalReview {
    const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
    const string folder="Logs/Journal/";
    static void Check(bool ok,string error){if(!ok)throw new InvalidOperationException(error);}
    public static void Verify(){
        ReefMaker.BakeLife();Run();
    }
    public static void Suite(){
        Run();EraReview.Verify();LifeReview.Run();FindsReview.Run();VerifyTouchPaths.Check();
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
        bool film=Array.IndexOf(Environment.GetCommandLineArgs(),"-reel")>=0;
        int frame=0;
        string clip="";
        void Reel(string name){
            if(!film)return;
            if(clip!="")Debug.Log($"Footage {clip} {frame}");
            clip=name;frame=0;
        }
        void Step(float dt=1f/24){time+=dt;c.Seek(time);if(clip!="")Snap($"{clip}-{frame++:D4}");}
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

        bool Key(int n)=>Active("TideDesk/Key"+n);
        try{
            c.Seek(13.09f);Snap("logo");
            c.Seek(time);c.Choose(0,time);Step(2);c.Choose(1,time);Step(.58f);
            for(int dish=0;dish<6;dish++){
                Act("NewEgg",time);Advance(20);
                Click(48);Advance(8);Snap("tray");
                var item=c.transform.Find("Wilds/Pantry/Snack"+dish);
                void TapSnack(){
                    Physics.SyncTransforms();
                    Check(Physics.Raycast(new Ray(cam.transform.position,item.position-cam.transform.position),out var hit,7)
                        && hit.transform==item,"Snack hidden "+dish+" "+(hit.transform?hit.transform.name:"none"));
                    Check((int)Act("WorldTarget",item)==1300+dish,"Wrong dish");
                    Act("ReleaseWorld",1300+dish);
                }
                var origin=item.position;
                Act("Carry",2,1300+dish,origin,true,false,false);
                Act("Carry",2,-1,origin+Vector3.right*.1f,false,false,false);
                Check(Vector3.Distance(origin,item.position)>.08f,"No grip");
                Act("Carry",2,-1,origin,false,true,false);Advance(3);
                TapSnack();Advance(11);Snap("toss"+dish);Click(0);
                Check(Pet().Age==0 && !Active("Wilds/Pantry"),"Cancelled dish counted");
                Advance(5);Click(48);if(dish==4 || dish==2)Reel("food"+dish);Advance(21);TapSnack();Advance(67);Reel("");
                Check(Pet().Age==1 && (Pet().seasons[0]&15)==new[]{8,4,3,5,1,7}[dish],"Bad flavour "+dish);
                Snap("fed"+dish);
            }
            var dishes=new System.Collections.Generic.HashSet<int>();
            for(int a=0;a<6;a++)for(int b=0;b<6;b++){
                if(a==b)continue;
                Act("NewEgg",time);Advance(20);
                Click(48);Click(61);var before=DNA();
                void Feed(int slot){
                    var target=c.transform.Find("Wilds/Pantry/Snack"+slot);
                    Physics.SyncTransforms();
                    Check(Physics.Raycast(new Ray(cam.transform.position,target.position-cam.transform.position),out var hit,7)
                        && hit.transform==target,"Blocked duo "+slot);
                    Check((int)Act("WorldTarget",target)==1300+slot,"Missing duo target");
                    Act("ReleaseWorld",1300+slot);Advance(3);
                }
                Feed(a);Feed(a);Check(DNA()==before && (int)Read("ingredient")==-1,"Unpick");
                Feed(a);Click(1);Click(3);Feed(b);Advance(7);Click(0);
                Check(before==DNA() && !Active("Wilds/Pantry"),"Partial meal");
                Click(48);Click(61);Feed(a);
                if(a==0)Snap("stir"+b);
                Feed(b);Advance(10);
                if(a==0)Snap("spiral"+b);
                Advance(52);
                var genes=Pet();var flavour=new[]{8,4,3,5,1,7};
                Check(genes.Age==2 && (genes.seasons[0]&15)==flavour[a] && (genes.seasons[1]&15)==flavour[b],"Lost ingredient");
                int name=(int)Read("dishLabel");
                Check(name>=75 && name<=89 && Active("TideDesk/Booth/Slip"+name),"No recipe");
                dishes.Add(name);
                Check(Genome.TryRead(genes.Pack(),out var baked) && new LifePlan(baked).graft!=0,"Lost hybrid");
                Snap($"recipe{a}-{b}");
            }
            Check(dishes.Count==15,"Name collision");
            Debug.Log("RangeTest Duo PASS orders=30 recipes=15");
            c.SeedPreview(4016);Act("NewEgg",time);Advance(21);Click(30);Advance(42);
            var owner=Pet();
            Snap("first");var initial=DNA();
            Click(41);Snap("welcome");
            Click(49);
            for(int buy=0;buy<2;buy++){
                for(int i=0;i<6 && (int)Read("stock")!=buy;i++)Click(52);
                Click(50);
            }
            Snap("deals");
            Check(owner.Combo==1 && owner.life.tickets==0 && !Key(50),"Bad trade");
            Click(52);Check(!Key(50),"Negative tickets");Click(45);Click(45);
            initial=DNA();
            Reel("sizes");Click(35);Advance(35);Click(56);Advance(20);Snap("speck");
            var pet=c.transform.Find("Garden/Cub");
            Check(pet.lossyScale.x<.034f,"Not tiny");
            Click(54);Advance(25);Act("Toss");Advance(43);
            Click(53);Advance(59);Snap("giant");Check(pet.lossyScale.x>18,"Not colossal");
            Click(54);Advance(50);Click(0);Advance(5);Reel("");
            Click(41);Click(43);Advance(42);Snap("wild");
            Check(owner.anomaly>0 && owner.Pack().Length==67,"No mutation");
            Click(41);Snap("restore");Click(44);Advance(16);
            Check(DNA()==initial,"Restoration changed DNA");
            Click(41);Check(!Key(43),"Unlimited reroll");Click(45);
            int wins=0,lost=0;
            for(int k=0;k<18;k++){
                Click(11);Advance(24);Snap("scout");
                int seek=k%7;
                for(int turn=0;turn<seek;turn++){c.Choose(1,time);Advance(15);}
                var donor=(Genome)Read("enemy");
                int id=Chronicle.Prize(donor);
                if(k<4)Reel("match"+k);
                c.Choose(0,time);Step();
                Check(c.Step==FirstLight.Chapter.Fight,"No match");
                var duel=(TideDuel)Read("duel");
                var dna=DNA();
                if(owner.primary>0)Check(Active("Voyage/Forum/Runner0/Lineage/Graft"+owner.primary+"L"),"Missing trophy");
                for(int i=0;i<1350 && c.Step==FirstLight.Chapter.Fight;i++){
                    Step();
                    if(i==104){
                        Check(duel.climate==(1+k)%4 && Active("Voyage/Forum/Weather")==(duel.climate!=0),"Wrong arena");
                        Snap("weather"+duel.climate);
                    }
                }
                Advance(15);Check(duel.Finished && owner.life.played==k+1,"No result");
                Snap("result"+k);Reel("");if(k<4)Reel("ending"+k);Click(55);Advance(50);Snap("stolen"+k);
                Check(dna==DNA() && Key(0) && Key(1),"Gag stole controls");Advance(65);Reel("");
                Click(13);Advance(4);Click(14);Advance(12);
                Check(owner.life.played==k+1 && dna==DNA(),"Replay awarded twice");
                if(duel.Victory && !duel.Draw && owner.primary!=id){
                    wins++;Click(42);Snap("prize"+wins);Click(46);Advance(40);
                    Check(owner.primary==id && owner.HasRelic(id) && c.Step==FirstLight.Chapter.Hub,"No prize");
                    Check(Active("Garden/Cub/Lineage/Graft"+id+"R"),"Missing body");
                    Snap("fused"+wins);
                }else{
                    if(!duel.Victory)lost++;
                    Click(47);Snap("report"+k);Click(45);Click(0);Advance(16);
                    Check(dna==DNA(),"Loss changed body");
                }
                if(k>=3 && lost>0 && owner.RelicCount>=2)break;
            }
            Check(lost>0 && wins>0,"Missing real result");
            int runs=0;
            for(int family=0;family<=10;family++){
                var g=family==0?LifeReview.Specimen(2862,0,0):LifeReview.Exemplar((family-1)%9,2);
                if(family==10)g.keepsake=7;
                type.GetField("friend",flags).SetValue(c,g);
                type.GetField("challenge",flags).SetValue(c,g.Age);
                for(int v=1;v<=5;v++){
                    g.pacts=(byte)(v%3==1?3:v%3==2?36:24);
                    g.anomaly=(byte)v;Chronicle.Fuse(g,(family+v)%9+1);
                    type.GetField("pupil",flags).SetValue(c,null);
                    Advance(12);Snap($"mutant{family}-{v}");
                    var b=g.Pack();
                    Check(Genome.TryRead(b,out var clone) && Convert.ToBase64String(clone.Pack())==DNA(),"Snapshot");
                    b[60]^=1;Check(!Genome.TryRead(b,out _),"Bad checksum");
                    using var fight=new TideDuel(g,LifeReview.Exemplar((family+v)%9,v),339+family+v);
                    fight.Advance(33);
                    Check(fight.Finished && fight.events.Count>0,"No fight");runs++;
                }
            }
            Debug.Log($"RangeTest Journal PASS fusions={wins} defeats={lost} fights={runs} trophyTypes={owner.RelicCount}");
        }finally{
            cam.targetTexture=null;RenderTexture.active=old;RenderTexture.ReleaseTemporary(rt);
            Object.DestroyImmediate(tex);Object.DestroyImmediate(sky);
            EditorSceneManager.OpenScene(path);
        }
    }
}
