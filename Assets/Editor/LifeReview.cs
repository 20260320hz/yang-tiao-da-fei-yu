using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor.SceneManagement;
using UnityEngine;
using Luma;
using Object=UnityEngine.Object;
using V=UnityEngine.Vector3;

public static class LifeReview {
    const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
    const string directory="Logs/Lineup/";
    static void Check(bool ok,string error){if(!ok)throw new InvalidOperationException(error);}
    public static void Remake(){ReefMaker.BakeLife();Run();}
    public static void Cast(){Remake();EraReview.Verify();GardenJourneys.Run();}
    public static void Run(){Survey();Portraits();}
    public static Genome Specimen(int seed,int choice,int count=6,bool mixed=false){
        var rng=new System.Random(seed);
        var g=new Genome{seed=(uint)rng.Next(),origin=((ulong)(uint)rng.Next()<<32)|(uint)rng.Next(),width=112,fin=108};
        for(int j=0;j<count;j++){
            int k=mixed && j%3==1?rng.Next(9):choice;
            int mode=k%3;
            g.Remember(k/3,mode,rng.Next(4));
            int grow=j==0?22:13;
            if(mode==0){g.lift+=grow;g.fin=(byte)Math.Min(255,g.fin+39);}
            if(mode==1){g.shell+=grow;g.width=(byte)Math.Min(255,g.width+27);}
            if(mode==2){g.pulse+=grow;g.tail=(byte)Math.Min(255,g.tail+46);}
            g.memory|=1<<((j+mode)%6);
        }
        g.Express();return g;
    }
    public static Genome Exemplar(int channel,int variation){
        for(int n=1;n<160;n++){
            var g=Specimen(5321+channel*71+variation*233+n,channel,6,variation!=0);
            var traits=new LifePlan(g);
            if((int)traits.frame==channel+1 && (variation!=0 || traits.crest==(CrestKind)(new[]{1,0,1,2,6,2,5,4,3})[channel]))return g;
        }
        throw new Exception("No example for "+channel);
    }
    static string Key(LifePlan p){
        string face=p.HasFace?$"{p.mask}/{p.crest}/{p.pattern}/{p.eyeType}":"sculpture";
        string foot=p.frame==FrameKind.Crescent?"sneakers":p.frame==FrameKind.Bell?"tentacles":p.limb.ToString();
        return $"{p.frame}/{face}/{foot}/{p.arms}";
    }
    static string Palette(LifePlan p)=>ColorUtility.ToHtmlStringRGB(p.body)+ColorUtility.ToHtmlStringRGB(p.trim)+ColorUtility.ToHtmlStringRGB(p.light);
    static string ShapeKey(Genome g){
        var p=new LifePlan(g);
        int feet=4,heads=1,wings=0,tails=1,wheels=0;
        p.Structure(ref feet,ref heads,ref wings,ref tails,ref wheels);
        return Key(p)+"/"+feet+heads+wings+tails+wheels;
    }
    static void Seal(byte[] b){
        uint crc=uint.MaxValue;
        for(int i=0;i<b.Length-4;i++){
            crc^=b[i];
            for(int j=0;j<8;j++)crc=(crc>>1)^((crc&1)!=0?0xedb88320u:0u);
        }
        Array.Copy(BitConverter.GetBytes(~crc),0,b,b.Length-4,4);
    }
    public static void Survey(){
        Directory.CreateDirectory(directory);
        var frames=new int[10];
        var shapes=new HashSet<string>();var colors=new HashSet<string>();
        var ids=new HashSet<ulong>();var appearances=new HashSet<string>();
        int matched=0,roundTrips=0,manyHeads=0;
        using var sheet=new StreamWriter(directory+"sampling.csv",false);
        sheet.WriteLine("channel,n,torso_families,assemblies,color_sets,match");
        for(int channel=0;channel<9;channel++){
            var family=new HashSet<FrameKind>();var structures=new HashSet<string>();
            var swatches=new HashSet<string>();int target=0;
            for(int n=0;n<2048;n++){
                var g=Specimen(103417+channel*2048+n,channel,6,n%2==1);
                var p=new LifePlan(g);
                var dna=g.Pack();
                Check(dna.Length<=2048 && g.Age==6,"Sample size");
                Check(Genome.TryRead(dna,out var clone) && clone.Pack().SequenceEqual(dna),"Unstable DNA");
                var q=new LifePlan(clone);
                string key=ShapeKey(g),swatch=Palette(p);
                Check(key==ShapeKey(clone) && swatch==Palette(q),"Reconstruction");
                roundTrips++;
                ids.Add(g.origin);shapes.Add(key);family.Add(p.frame);structures.Add(key);
                appearances.Add(key+swatch);swatches.Add(swatch);colors.Add(swatch);
                frames[(int)p.frame]++;
                if((int)p.frame==1+channel){matched++;target++;}
                if(p.frame==FrameKind.Chorus){
                    var actor=new TideDuel.Swimmer(g,0);
                    Check(actor.anatomy.heads==3 && p.arms==6,"Lost a head or arm");
                    manyHeads++;
                }
            }
            Check(structures.Count>=30 && swatches.Count>=1990 && target>1024,"Convergence in "+channel);
            sheet.WriteLine($"{channel},2048,{family.Count},{structures.Count},{swatches.Count},{target}");
        }
        var baseline=Specimen(21,0);
        foreach(int len in new[]{32,48}){
            var old=baseline.Pack().Take(len).ToArray();
            old[2]=old[3]=(byte)(len==32?1:2);Seal(old);
            Check(Genome.TryRead(old,out var restored) && baseline.seed==restored.seed &&
                restored.lift==baseline.lift && restored.origin==0,"Legacy sample "+len);
        }
        foreach(int wrong in new[]{0,10,16,47,64,127,255}){
            var invalid=baseline.Pack();invalid[53]=(byte)wrong;Seal(invalid);
            Check(!Genome.TryRead(invalid,out _),"Uncanonical history accepted");
        }
        Check(frames.Skip(1).All(i=>i>1000),"Missing silhouette");
        Check(appearances.Count>=roundTrips*.999f && manyHeads>0,"Repeat");
        Debug.Log($"RangeTest GeneSurvey PASS n={roundTrips} ids={ids.Count} colors={colors.Count} structures={shapes.Count} combined={appearances.Count} intent={matched} threeHeads={manyHeads} bytes={Genome.SnapshotSize} frames={string.Join(",",frames)}");
    }
    static void Portraits(){
        const string path="Assets/Scenes/FirstLight.unity";
        EditorSceneManager.OpenScene(path);
        var c=Object.FindFirstObjectByType<FirstLight>();c.preview=true;c.Bind();c.SeedPreview(737);
        var type=c.GetType();
        object Read(string key)=>type.GetField(key,flags).GetValue(c);
        void Set(string key,object v)=>type.GetField(key,flags).SetValue(c,v);
        object Act(string key,params object[] a)=>type.GetMethod(key,flags).Invoke(c,a);
        var dome=c.transform.Find("Horizon").GetComponent<MeshRenderer>();
        var sky=Object.Instantiate(dome.sharedMaterial);dome.sharedMaterial=sky;Set("sky",sky);
        var cam=Camera.main;
        const int w=640;
        var rt=RenderTexture.GetTemporary(w,w,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,4);
        var old=RenderTexture.active;cam.targetTexture=rt;
        var tex=new Texture2D(w,w,TextureFormat.RGB24,false);
        float time=15.2f;
        void Step(float dt=1f/30){time+=dt;c.Seek(time);}
        void Snap(string name){
            cam.Render();RenderTexture.active=rt;
            tex.ReadPixels(new Rect(0,0,w,w),0,0,false);
            File.WriteAllBytes(directory+name+".jpg",tex.EncodeToJPG(95));
        }
        try{
            c.Seek(time);c.Choose(0,time);Step(2);c.Choose(1,time);Step(.45f);
            var cub=c.transform.Find("Garden/Cub");var kit=cub.Find("Lineage");
            var start=cam.transform.position;
            var normal=cam.transform.rotation;
            var original=cam.fieldOfView;
            var mask=cam.cullingMask;
            foreach(var part in cub.GetComponentsInChildren<Transform>(true))part.gameObject.layer=30;
            using var book=new StreamWriter(directory+"cast.csv");
            book.WriteLine("subject,seed,kit,swatches,legs,heads,wings,tails,meshes,triangles");
            int peak=0,peakTri=0;
            for(int shot=0;shot<27;shot++){
                int n=shot%9;
                Genome g=Exemplar(n,shot/9);
                Set("friend",g);Set("pupil",null);
                Set("interest",0f);Set("yawPet",180f);
                Step();
                var u=(TideDuel.Swimmer)Read("pupil");
                var p=u.plan;
                Check((int)p.frame==n+1 && kit.Find("Fry/Head").gameObject.activeInHierarchy,"Missing adult fish "+n);
                Check(!kit.Find("Body"+(n+1)).gameObject.activeInHierarchy,"Duplicate adult "+n);
                Check(kit.Find("Graft"+(n+1)+"L").gameObject.activeInHierarchy &&
                    kit.Find("Graft"+(n+1)+"R").gameObject.activeInHierarchy,"Missing family "+n);
                if(p.graft>0)Check(kit.Find("Graft"+p.graft+"L").gameObject.activeInHierarchy,"Lost second meal "+n);
                Check(kit.Find("Fry").localScale.x>kit.Find("Fry").localScale.z,"No growth "+n);
                Check(!cub.GetChild(0).gameObject.activeSelf,"Legacy body");
                var visible=kit.GetComponentsInChildren<MeshRenderer>(false);
                Check(visible.Length>=6,"Faint kit");
                int tri=0;
                Bounds box=visible[0].bounds;
                foreach(var r in visible){
                    box.Encapsulate(r.bounds);
                    tri+=(int)r.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0)/3;
                }
                peak=Math.Max(peak,visible.Length);peakTri=Math.Max(peakTri,tri);
                book.WriteLine($"{shot},{g.seed},{Key(p)},{Palette(p)},{u.anatomy.legs},{u.anatomy.heads},{u.anatomy.wings},{u.anatomy.tails},{visible.Length},{tri}");
                cam.cullingMask=1<<30;cam.clearFlags=CameraClearFlags.SolidColor;
                cam.backgroundColor=new Color(.066f,.136f,.21f,1);
                cam.fieldOfView=31;
                var focus=box.center;
                float extent=Mathf.Max(box.extents.x,box.extents.y,box.extents.z*.84f);
                void Pose(float yaw,float pitch,string name){
                    var direction=Quaternion.Euler(pitch,yaw,0);
                    cam.transform.SetPositionAndRotation(focus-direction*V.forward*(.25f+extent*4.97f),direction);
                    Snap(name);
                }
                Pose(0,6,"front"+shot);
                Pose(32,11,"quarter"+shot);
                if(shot<9)Pose(96,8,"side"+shot);
                cam.transform.SetPositionAndRotation(start,normal);cam.fieldOfView=original;cam.cullingMask=mask;
                if(shot<9){
                    Check((bool)Act("Greet",Read("nuzzle")),"Touch "+n);
                    for(int f=0;f<41;f++)Step();
                    Snap("hello"+shot);
                    Act("Greet",Read("nuzzle"));for(int f=0;f<18;f++)Step();
                    Snap("heart"+shot);
                    Act("Key",29,time);
                    for(int f=0;f<37;f++)Step();
                }
            }
            Check(peakTri<65000 && peak<100,"Excessive kit");
            Debug.Log($"RangeTest Portraits PASS cast=27 near=9 visible={peak} triangles={peakTri}");
        }finally{
            cam.targetTexture=null;RenderTexture.active=old;RenderTexture.ReleaseTemporary(rt);
            Object.DestroyImmediate(tex);Object.DestroyImmediate(sky);
            EditorSceneManager.OpenScene(path);
        }
    }
}
