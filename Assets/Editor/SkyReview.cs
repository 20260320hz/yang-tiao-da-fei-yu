using System;
using System.IO;
using System.Reflection;
using UnityEditor.SceneManagement;
using UnityEngine;
using Luma;
using Object=UnityEngine.Object;
using V=UnityEngine.Vector3;

public static class SkyReview {
    const BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
    const string folder="Logs/Parade/";
    static void Check(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
    public static void Valley(){
        ReefMaker.BakeValley();Run();
    }
    public static void Bake(){
        ReefMaker.BakeLife();
        Run();
    }
    public static void Refresh(){
        ReefMaker.BakePlaymates();Run();
    }
    public static void Run(){
        int HiddenActor(V a,V b,float first,float second)=>(int)typeof(FirstLight)
            .GetMethod("HiddenActor",BindingFlags.NonPublic|BindingFlags.Static)
            .Invoke(null,new object[]{a,b,first,second});
        var flower=new V(.31f,0,2.47f);var small=new V(0,0,3.11f);
        Check(HiddenActor(flower,small,.45f,.23f)==1 && HiddenActor(small,flower,.23f,.45f)==0,"Missed large flower");
        Check(HiddenActor(new V(.38f,0,4.1f),new V(0,0,5),.23f,.25f)==1,"Egg blocked the back row");
        Check(HiddenActor(flower,small,.21f,.23f)<0 && HiddenActor(small,flower+V.right,.23f,.45f)<0,"False cover");
        const string scene="Assets/Scenes/FirstLight.unity";
        if(!Application.isBatchMode)throw new InvalidOperationException("Batch only");
        EditorSceneManager.OpenScene(scene);
        Directory.CreateDirectory(folder);
        var c=Object.FindFirstObjectByType<FirstLight>();
        c.preview=true;c.Bind();c.SeedPreview(1306);
        var type=c.GetType();
        object Read(string key)=>type.GetField(key,Flags).GetValue(c);
        void Set(string key,object value)=>type.GetField(key,Flags).SetValue(c,value);
        object Do(string key,params object[] a)=>type.GetMethod(key,Flags).Invoke(c,a);
        var dome=c.transform.Find("Horizon").GetComponent<MeshRenderer>();
        var sky=Object.Instantiate(dome.sharedMaterial);dome.sharedMaterial=sky;Set("sky",sky);
        var cam=Camera.main;var eyes=cam.transform.position;
        int w=1280,h=800;
        var rt=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,2);
        var old=RenderTexture.active;cam.targetTexture=rt;
        var tex=new Texture2D(w,h,TextureFormat.RGB24,false);
        bool movie=Array.IndexOf(Environment.GetCommandLineArgs(),"-procession")>=0;
        bool suite=Array.IndexOf(Environment.GetCommandLineArgs(),"-tourCasts")>=0;
        bool extended=suite && Array.IndexOf(Environment.GetCommandLineArgs(),"-allHabitats")>=0;
        int clips=0;
        bool showcase=suite || Array.IndexOf(Environment.GetCommandLineArgs(),"-encore")>=0;
        using var crops=new StreamWriter(folder+(suite?"fit.csv":"sample.csv"));
        crops.WriteLine("family,variant,beat,peak,low,left,right,topPart");
        int variant=0;
        string prefix=showcase?"encore":"orbit";
        int counter=0;
        float time=15.2f;
        Transform Find(string path)=>c.transform.Find(path);
        bool Active(string path)=>Find(path).gameObject.activeInHierarchy;
        var target=Find("Wilds/Nuzzle");var pet=Find("Garden/Cub");
        void Project(int kind,int beat){
            // Use mesh vertices, not axis-aligned world bounds, to catch a clipped
            // face or crown when the idol leans towards a narrow spectator camera.
            float peak=-1f,floor=2f,left=2f,right=-1f;
            string topName="";
            var clip=cam.projectionMatrix*cam.worldToCameraMatrix;
            foreach(var node in pet.GetComponentsInChildren<MeshFilter>()){
                var mesh=node.sharedMesh;
                if(!mesh || !mesh.isReadable || !node.GetComponent<MeshRenderer>().enabled)continue;
                var model=clip*node.transform.localToWorldMatrix;
                foreach(var v in mesh.vertices){
                    var q=model.MultiplyPoint(v);
                    if(q.y>peak){peak=q.y;topName=node.name;}
                    floor=Mathf.Min(floor,q.y);
                    left=Mathf.Min(left,q.x);right=Mathf.Max(right,q.x);
                }
            }
            if(peak>=1 || floor<=-1 || left<=-1 || right>=1)clips++;
            crops.WriteLine(FormattableString.Invariant($"{kind},{variant},{beat},{peak:F3},{floor:F3},{left:F3},{right:F3},{topName}"));
            if(!suite)Debug.Log($"Idol {kind} {beat} x={left:F2}/{right:F2} y={floor:F2}/{peak:F2}");
        }
        void Shot(string label){
            if(suite)return;
            cam.Render();RenderTexture.active=rt;
            tex.ReadPixels(new Rect(0,0,w,h),0,0,false);
            File.WriteAllBytes(folder+label+".jpg",tex.EncodeToJPG(92));
        }
        void CheckVisible(int form){
            Color32[] Screen(){
                cam.Render();RenderTexture.active=rt;
                tex.ReadPixels(new Rect(0,0,w,h),0,0,false);
                return tex.GetPixels32();
            }
            var on=Screen();
            pet.gameObject.SetActive(false);
            Color32[] off;
            try{off=Screen();}finally{pet.gameObject.SetActive(true);}
            int pixels=0;
            for(int i=0;i<on.Length;i++){
                var a=on[i];var b=off[i];
                if(Math.Abs(a.r-b.r)+Math.Abs(a.g-b.g)+Math.Abs(a.b-b.b)>30)pixels++;
            }
            Debug.Log($"Giant pixels form={form} visible={pixels} depth={pet.position.z:F2}");
            Check(pixels>w*h/80,"Occluded giant "+form);
        }
        bool record=false;
        void Step(float dt=1f/24){
            time+=dt;c.Seek(time);
            if(record && movie)Shot($"{prefix}-{counter++:D4}");
            if((bool)Read("showing")){
                Check(eyes==cam.transform.position,"Camera moved");
                Check(float.IsFinite(pet.position.y) && pet.position.z>.27f,"Near plane");
                Check(pet.lossyScale.x<pet.position.z*1.45f,"Filled viewing cone");
            }
        }
        void Wait(int ticks){for(int j=0;j<ticks;j++)Step();}
        void Click(int n){
            var b=Find("TideDesk/Key"+n);
            Check(b.gameObject.activeInHierarchy && (int)Do("Pick",b)==10+n &&
                (int)Do("Contact",b.position,0f)==10+n,"Unavailable "+n+" / "+c.Step+" / "+c.Trial);
            Do("Key",n,time);Step();
        }
        void Tap(){
            Physics.SyncTransforms();
            var ray=new Ray(eyes,target.position-eyes);
            Check(Physics.Raycast(ray,out var hit,12) && hit.transform==target,"Tap blocked by "+(hit.transform?hit.transform.name:"nothing"));
            int code=(int)Do("WorldTarget",target);
            Check(code>1000 && (int)Do("ReleaseWorld",code)==-2,"World release");
        }
        try{
            c.Seek(time);c.Choose(0,time);Step(2);c.Choose(1,time);Step(.58f);
            var habitat=Read("habitat");
            float Clock()=>(float)habitat.GetType().GetField("time").GetValue(habitat);
            float before=Clock();Click(35);Wait(22);
            Check(!Active("Garden/Fruit2"),"Invisible button");
            Click(1);float z=pet.position.z;Step(1.1f);time-=1.1f;
            Check(!Active("Garden/Cub") && pet.position.z==z,"Pause leaked");
            Click(3);Wait(8);Click(0);
            Check(!(bool)Read("showing") && Math.Abs(Clock()-before)<.001f,"View consumed growth");
            Wait(4);Check(Active("Garden/Fruit2"),"Feeding failed to resume");
            Click(30);
            float lo=100,hi=0,up=0;
            for(variant=0;variant<(extended?144:suite?48:1);variant++)for(int form=0;form<=10;form++){
                if(form>0 || variant>0){
                    // An authored fixture in the editor only. Runtime and replay use
                    // identical constructors and the real camera, transforms and hit tests.
                    Genome dna=form==0?LifeReview.Specimen(4857+variant,0,0):LifeReview.Exemplar((form-1)%9,variant%48);
                    if(form==10)dna.keepsake=7;
                    if(Array.IndexOf(Environment.GetCommandLineArgs(),"-wildcasts")>=0){
                        dna.anomaly=(byte)(1+(form+variant)%5);
                        Chronicle.Fuse(dna,1+(form+variant)%9);
                        Chronicle.Fuse(dna,1+(form+variant+5)%9);
                    }
                    Set("friend",dna);Set("pupil",null);Set("challenge",dna.Age);
                    Wait(3);
                }
                if(form>0 || variant>0)Click(24+(int)Read("biome"));
                if(extended && form==0 && variant>0 && variant%48==0)Click(24+(int)Read("biome"));
                string Signature()=>Convert.ToBase64String(((Genome)Read("friend")).Pack());
                string genome=Signature();before=Clock();
                record=form==3 || form==8 || form==9 || form==10;
                Click(35);Wait(27);Shot("tiny"+form);
                var genomeView=(Genome)Read("friend");
                if(genomeView.VisibleAge>=2){
                    int body=(int)new LifePlan(genomeView).frame;
                    Check(Active("Garden/Cub/Lineage/Body"+body) && !Active("Garden/Cub/Lineage/Fry"),"True form missing "+form);
                }
                Check(pet.lossyScale.x<.17f && pet.lossyScale.x>.1f && !Active("TideDesk/Key10"),"Too large");
                if(form%2==0){
                    float head=(float)Read("eyeY");
                    var tip=new V(.08f,head-.32f,.51f);
                    for(int t=0;t<10;t++){Do("Lift",true,tip);Step();}
                    Do("Lift",false,tip);Wait(7);
                    Do("Lift",true,tip+V.up*.22f);Step();
                    Check(!(bool)Read("big"),"Tracking warp flung pet");
                    for(int n=0;n<12;n++){
                        Do("Lift",true,tip+V.up*(.22f-.02f*n));Step();
                    }
                    Shot("finger"+form);
                    for(int n=0;n<11;n++){Do("Lift",true,tip+V.up*.021f*n);Step();}
                    Check(!(bool)Read("big"),"Raised hand revealed pet");
                    var face=c.transform.InverseTransformPoint(target.position);
                    void Probe(V sample,bool valid=true){Do("Lift",valid,sample);Step();}
                    for(int n=0;n<14;n++)Probe(face+V.right*(n*.02f-.13f));
                    for(int n=0;n<12;n++)Probe(face);
                    Check(!(bool)Read("big"),"Wave or resting finger revealed pet");
                    Probe(face-V.forward*.11f);Probe(face,false);Probe(face);
                    Check(!(bool)Read("big"),"Reacquired finger revealed pet");
                    face=c.transform.InverseTransformPoint(target.position);
                    Probe(face,false);
                    for(int n=0;n<8;n++)Probe(face-V.forward*(.121f-.015f*n));
                }else Tap();
                Check((bool)Read("big"),"Missed toss "+form);
                Wait(12);Shot("spin"+form);Wait(15);Shot("burst"+form);Wait(21);Shot("reveal"+form);
                Check(Active("Wilds/Circus") && pet.lossyScale.x>3,"No true size");
                lo=Mathf.Min(lo,pet.lossyScale.x);hi=Mathf.Max(hi,pet.lossyScale.x);
                up=Mathf.Max(up,pet.position.y+pet.lossyScale.x-eyes.y);
                if(form==4){
                    Click(1);Check(!Active("Garden/Cub") && !Active("Wilds/Circus"),"Visible while paused");
                    Click(3);Wait(6);Check(Active("Wilds/Circus"),"Lost the show");
                }
                if(showcase || form==0){
                    const string club="Wilds/Circus/Encore";
                    int family=(int)new LifePlan((Genome)Read("friend")).frame;
                    var fans=Find(club+"/Club"+family);
                    Check(Active(club) && fans.gameObject.activeInHierarchy && fans.childCount==6,"Wrong audience");
                    Check(Active("TideDesk/Key38") && !Active("TideDesk/Key36"),"Missing dance switch");
                    Check(Find(club).GetComponentsInChildren<Collider>(true).Length==0,"Decor caught input");
                    Project(family,-1);
                    if(Array.IndexOf(Environment.GetCommandLineArgs(),"-wildcasts")>=0){
                        Click(53);Wait(47);
                        Check(Mathf.Abs(pet.lossyScale.x-19)<.05f,"Extreme size missing");
                        Project(family,5);Wait(13);Project(family,6);Shot("horizon"+form);
                        if(!suite)CheckVisible(form);
                        Click(54);Wait(46);
                    }
                    int Votes()=>(int)Read("cheers");
                    float head=(float)Read("eyeY");
                    void Finger(float x,bool valid=true){
                        Do("Lift",valid,new V(x,head-.18f,.45f));Step();
                    }
                    Finger(-.18f);Finger(.20f);Finger(.08f,false);Finger(-.18f);
                    Wait(4);Finger(.12f);
                    Check(Votes()==0,"Lost hand started party");
                    for(int n=0;n<16;n++)Finger(n*.027f-.20f);
                    for(int n=0;n<14;n++){Do("Lift",true,new V(0,head-.32f+n*.024f,.42f));Step();}
                    Check(Votes()==0 && (bool)Read("big"),"Open hand or wave triggered encore");
                    int startFrame=counter;
                    for(int turn=0;turn<3;turn++){
                        Click(38);Wait(10);
                        Check(Votes()==turn+1,"Missed cue "+form+" / "+turn);
                        Check(Active(club+"/Bleachers")==(turn==2),"Wrong time for surround");
                        Click(38);Check(Votes()==turn+1,"Double tap counted twice");
                        Wait(5);Project(family,turn);Shot("party"+form+"-"+turn);
                        Wait(9);
                    }
                    Check(Clock()==before && genome==Signature(),"Dance changed the pet");
                    Wait(5);Shot("after"+form);
                    var ring=Find(club+"/Bleachers");
                    int behind=0;
                    Check(ring.childCount==12,"Small crowd");
                    foreach(Transform seat in ring){
                        var relative=seat.position-eyes;
                        Check(seat.gameObject.activeInHierarchy && relative.magnitude>2.4f &&
                            relative.magnitude<4.2f && V.Angle(relative,V.forward)>31,"Guest in front of player");
                        if(relative.z<0)behind++;
                    }
                    Check(behind>=6,"No fans behind");
                    if(!suite && (form==3 || form==8 || form==10)){
                        var oldRotation=cam.transform.rotation;
                        try{
                            foreach(int turn in new[]{90,180,270}){
                                cam.transform.rotation=Quaternion.AngleAxis(turn,V.up)*oldRotation;
                                Shot("crowd"+form+"-"+turn);
                            }
                        }finally{cam.transform.rotation=oldRotation;}
                    }
                    if(form==3 && !suite){
                        Click(1);Check(!ring.gameObject.activeInHierarchy,"Paused fans");
                        Click(3);Wait(6);Check(ring.gameObject.activeInHierarchy,"Lost surround");
                        Click(38);Wait(8);Check(Votes()==4,"No crowd wave");
                    }
                    Debug.Log($"Encore {form}: family={family} start={startFrame} end={counter} score={Votes()}");
                }
                Tap();Wait(29);Check(!(bool)Read("big") && pet.lossyScale.x<.17f,"Return");
                Click(36);Wait(4);record=false;
                Check(!Active("Wilds/Circus") && !Active("TideDesk/Key38") && Active("TideDesk/Key10") && !(bool)Read("showing"),"No return");
                Check(genome==Signature() && Clock()==before,"Changed on return");
            }
            Check(clips==0,"Out of frame "+clips+" times. Review the projection CSV");
            Debug.Log($"RangeTest Sky PASS casts={variant*11} egg+9+ash floorScale={lo:F2}..{hi:F2} upper={up:F2} directPoke={6*variant} gaze={5*variant} waveIgnored=true explicitCheers=true frames={counter}");
        }finally{
            cam.targetTexture=null;RenderTexture.active=old;RenderTexture.ReleaseTemporary(rt);
            Object.DestroyImmediate(sky);Object.DestroyImmediate(tex);
            EditorSceneManager.OpenScene(scene);
        }
    }
}
