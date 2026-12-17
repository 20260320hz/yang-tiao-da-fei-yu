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

// Evaluate the new P3 roster against itself. Even/odd pairs swap both sides.
// The two-entry calibration is intentionally separate from legacy training checks.
public static class CarnivalLeague {
    const string folder="Logs/League/";
    const string scene="Assets/Scenes/FirstLight.unity";
    const BindingFlags Flags=BindingFlags.NonPublic|BindingFlags.Instance;
    static void Check(bool ok,string why){if(!ok)throw new Exception("League "+why);}
    static bool Option(string key)=>Array.IndexOf(Environment.GetCommandLineArgs(),key)>=0;
    public static Genome Member(int form,int alternative){
        var g=form==0?LifeReview.Specimen(53+alternative,0,0):
              LifeReview.Exemplar(form==10?alternative%9:form-1,alternative);
        if(form==10)g.keepsake=7;
        if(Option("-evenVitals")){
            // Isolate shape effects at equal investment while leaving the lived-in
            // physique, mobility, head count, build and recipe rolls intact.
            g.lift=39;g.pulse=39;g.shell=39;g.memory=63;g.Express();
        }
        if(Option("-evenVitals"))Check(g.lift==39 && g.shell==39 && g.pulse==39 && g.memory==63 &&
            TideArts.Level(g)==7,"Unequal training in control");
        return g;
    }
    static StreamWriter Book(string mode){
        Directory.CreateDirectory(folder);
        var path=folder+mode+(Option("-evenVitals")?"-even":"-native")+".csv";
        var table=new StreamWriter(path);
        table.WriteLine("id,one,two,score,time,total,melee,blocked,evaded,parries,charge,reversals,first,dry,losingHP,depth,stuck,lead,behind,missed,peak,visible,active");
        return table;
    }
    static void Measure(StreamWriter file,TideDuel d,int id,float depth=0,float stuck=0,float lead=0,
                        float behind=0,float missed=0,float peak=0,float visible=0,int active=0){
        var a=d.units[0];var b=d.units[1];
        Check(d.Finished && d.events.Count>0 && d.EndTime>0 && float.IsFinite(a.pos.Length()+b.pos.Length()),"Unfinished "+id);
        if(a.unhatched || b.unhatched){
            var egg=a.unhatched?a:b;
            Check(egg.plan.frame==FrameKind.Bud && egg.spring>=0 && egg.spring<=6 &&
                egg.storedHits-egg.spentHits==(egg.spring>0?1:0),"Duplicate spring");
            Check(egg.spentHits<=d.events.Count(e=>e.side==(egg==a?0:1) && !e.blocked && TideArts.IsMelee(e.skill)),"Free spring");
        }
        int w0=a.maximum,w1=b.maximum;
        int left=w0,right=w1,reversals=0,last=0;
        float near=0,dry=0;
        int melee=0,blocks=0,charge=0;
        foreach(var e in d.events){
            if(e.side==0)right=e.remaining;else left=e.remaining;
            int s=Math.Sign(left*w1-right*w0);
            if(last*s<0)reversals++;
            if(s!=0)last=s;
            if(TideArts.IsMelee(e.skill))melee++;
            if(e.blocked)blocks++;
            if(e.charged)charge++;
            dry=Mathf.Max(dry,e.when-near);near=e.when;
        }
        dry=Mathf.Max(dry,d.EndTime-near);
        double value=d.Draw?.5:d.Victory?1:0;
        int parries=a.blocks+b.blocks;
        file.WriteLine(FormattableString.Invariant($"{id},{a.plan.frame},{b.plan.frame},{value},{d.EndTime:F2},{d.events.Count},{melee},{blocks},{a.evades+b.evades},{parries},{charge},{reversals},{d.events[0].when:F2},{dry:F2},{Math.Min(a.hp,b.hp)},{depth:F2},{stuck:F2},{lead:F2},{behind:F2},{missed:F2},{peak:F2},{visible:F2},{active}"));
    }
    // Use the real progression methods, including gift and training thresholds.
    // Deliberately skip player input and elapsed time here. FindsReview and
    // GardenJourneys cover those separately.
    static Genome Raised(FirstLight c,int form,int rep,int stages){
        var type=c.GetType();
        object Do(string k,params object[] a)=>type.GetMethod(k,Flags).Invoke(c,a);
        int primary=form==10?rep%9:form-1;
        for(int k=0;k<160;k++){
            int code=9282+form*701+rep*1237+k*13;
            c.SeedPreview(code);
            Do("NewEgg",17f);
            var g=(Genome)type.GetField("friend",Flags).GetValue(c);
            if(form==0)return g;
            var r=new System.Random(code);
            int other=(primary+1+r.Next(8))%9;
            int alternate=r.Next(9);
            for(int j=0;j<stages;j++){
                int dish=j==1?other:j==4?alternate:primary;
                type.GetField("biome",Flags).SetValue(c,dish/3);
                for(int u=0;u<(j<2?1:3);u++)Do("LearnFromHunt",dish%3);
                Do("Molt");
            }
            if(form==10)g.keepsake=7;
            var plan=new LifePlan(g);
            if((int)plan.frame!=form)continue;
            Check(g.Age==stages && g.gifts!=0 && (form==10 || plan.graft>0),"Not a garden mix");
            return g;
        }
        throw new Exception("No garden mix for "+form);
    }
    public static void Sweep(){
        Check(Application.isBatchMode,"Batch");
        int repeats=Option("-deepLeague")?30:Option("-grandPrix")?10:2;
        var args=Environment.GetCommandLineArgs();
        int start=Array.IndexOf(args,"-season");
        int season=start<0?0:int.Parse(args[start+1]);
        int stages=Option("-twoBites")?2:Option("-raised")?6:0;
        FirstLight garden=null;
        if(stages>0){
            Check(!Option("-evenVitals"),"Use native traits for a garden cohort");
            EditorSceneManager.OpenScene(scene);
            garden=Object.FindFirstObjectByType<FirstLight>();
            garden.preview=true;garden.Bind();
            garden.Seek(15.2f);
        }
        bool eggOnly=Option("-shellLab");
        using var csv=Book((eggOnly?"shell-":"")+(stages==0?"seeds":"age"+stages)+(start<0?"":"-s"+season));
        int k=0;
        for(int rep=season;rep<season+repeats;rep++){
            var roster=new Genome[11];
            for(int i=0;i<roster.Length;i++)roster[i]=garden?Raised(garden,i,rep,stages):Member(i,rep);
            for(int first=0;first<(eggOnly?1:11);first++){
                for(int second=first+1;second<11;second++){
                    var p=roster[first];var q=roster[second];
                    for(int mirror=0;mirror<2;mirror++){
                        using var d=new TideDuel(mirror==0?p:q,mirror==0?q:p,413+first+second*17+rep*108);
                        d.Advance(33);
                        Measure(csv,d,k++);
                    }
                }
            }
            csv.Flush();
            Debug.Log($"League finished {k} matches");
        }
        Debug.Log($"League PASS rounds={k} equal={Option("-evenVitals")}");
    }
    public static void Remake(){ReefMaker.BakeFestival();Spectate();}
    public static void Reunion(){ReefMaker.BakePlaymates();Spectate();}
    public static void Spectate(){
        Check(Application.isBatchMode,"Batch only");
        var args=Environment.GetCommandLineArgs();
        bool live=Option("-stands"),movie=Option("-finals");
        int record=Array.IndexOf(args,"-season");
        int season=record<0?0:int.Parse(args[record+1]);
        int k=0;
        using var table=Book(movie?"showcase":live?"grandstand"+season:"actors");
        for(int home=0;home<11;home++){
            for(int offset=1;offset<=(live?10:1);offset++){
                int visitor=live?(home+offset)%11:(home+4)%11;
                if(movie && home!=0 && home!=3 && home!=8 && home!=9)continue;
                WatchMatch(home,visitor,season,k++,live,movie,table);
                table.Flush();
            }
        }
        Debug.Log($"League theatre PASS live={live} shots={movie} rounds={k}");
    }
    static void WatchMatch(int home,int visitor,int season,int id,bool live,bool movie,StreamWriter csv){
        EditorSceneManager.OpenScene(scene);
        var c=Object.FindFirstObjectByType<FirstLight>();
        c.preview=true;c.Bind();c.SeedPreview(5245+home*10+visitor+season*629);
        var type=c.GetType();
        object Read(string key)=>type.GetField(key,Flags).GetValue(c);
        void Set(string key,object val)=>type.GetField(key,Flags).SetValue(c,val);
        object Do(string k,params object[] a)=>type.GetMethod(k,Flags).Invoke(c,a);
        var dome=c.transform.Find("Horizon").GetComponent<MeshRenderer>();
        var sky=Object.Instantiate(dome.sharedMaterial);dome.sharedMaterial=sky;Set("sky",sky);
        var cam=Camera.main;V eyes=cam.transform.position;
        int w=live?864:1280,h=live?540:800;
        var rt=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,live?1:2);
        var old=RenderTexture.active;cam.targetTexture=rt;
        var tex=new Texture2D(w,h,TextureFormat.RGB24,false);
        float now=15.2f;
        void Tick(float dt=1f/24){now+=dt;c.Seek(now);}
        void Snap(string name){
            cam.Render();RenderTexture.active=rt;
            tex.ReadPixels(new Rect(0,0,w,h),0,0,false);
            File.WriteAllBytes(folder+name+".jpg",tex.EncodeToJPG(92));
        }
        void Click(int n){
            var b=c.transform.Find("TideDesk/Key"+n);
            Check(b.gameObject.activeInHierarchy && (int)Do("Pick",b)==n+10,"No key "+n);
            Do("Key",n,now);Tick();
        }
        var left=Member(home,season);var right=Member(visitor,season+1);
        bool carnival=Option("-festival");
        if(carnival){
            left.life.wins=id%4;
            void Dress(Genome g,int n){
                g.anomaly=(byte)(1+(n+season)%5);
                g.pacts=(byte)(n%3==0?3:n%3==1?36:24);
                Check(Chronicle.Fuse(g,1+n%9) && Chronicle.Fuse(g,1+(n+4)%9),"grafts");
            }
            Dress(left,id);Dress(right,id+7);
        }
        TideDuel battle=null;
        try{
            c.Seek(now);c.Choose(0,now);Tick(2);c.Choose(1,now);Tick(.58f);Click(30);
            Set("friend",left);Set("enemy",right);Set("trial",true);
            Do("State",FirstLight.Chapter.Fight,now);
            battle=(TideDuel)Read("duel");
            if(carnival)Check(battle.climate==(1+id)%4,"venue");
            var actors=(Transform[])Read("runners");var sides=(Transform[])Read("portraits");
            var fishHeads=new[]{actors[0].Find("Lineage/Fry/Head"),actors[1].Find("Lineage/Fry/Head")};
            // Measure the visible fish's head pivot, not the old hidden collision coat.
            V ActorCentre(int side)=>fishHeads[side].gameObject.activeInHierarchy?
                fishHeads[side].position:actors[side].GetChild(0).position;
            float age=0,depth=0,stalemate=0,both=0,miss=0,window=0,worst=0,show=0,occluded=0;
            var watch=Watch.StartNew();double last=0;
            int frames=0,events=0,peak=0;
            string prefix=home+"-"+visitor;
            bool saved=false,covered=false;
            int lastQuote=-1,slogans=0;
            var ticker=c.transform.Find("Voyage/Dispatch");
            while(c.Step==FirstLight.Chapter.Fight && age<50){
                double wall=watch.Elapsed.TotalSeconds;
                float dt=live?Mathf.Clamp((float)(wall-last),.0001f,.1f):1f/24;last=wall;
                Tick(dt);age+=dt;
                if(c.Step!=FirstLight.Chapter.Fight)break;
                if(movie)Snap($"bout{home}-{frames:D4}");else if(live)cam.Render();
                frames++;
                Check(cam.transform.position==eyes,"Camera");
                int line=battle.Headline;
                if(line!=lastQuote){
                    lastQuote=line;
                    Check(line>=0 && line<64 && ticker.Find("Tag"+line).gameObject.activeInHierarchy,"Commentary "+line);
                    if(line>=32){
                        int voice=(line-32)/16,kind=line%16;
                        bool fish=fishHeads[voice].gameObject.activeInHierarchy;
                        bool matches=fish?kind==0:kind!=0 && kind==(int)battle.units[voice].plan.frame;
                        Check(battle.speaker==voice && (kind>=11?battle.cue==TideDuel.Cue.Win:
                            battle.cue==TideDuel.Cue.Rush && matches),"Wrong call");
                        if(kind<11){
                            Check((slogans&(1<<voice))==0,"Repeating catchphrase");
                            slogans|=1<<voice;
                        }
                        Snap(prefix+"-quote"+voice+(kind>=11?"W":""));
                    }
                }
                if(battle.Finished)continue;
                if(frames==13){
                    for(int side=0;side<2;side++){
                        int graft=battle.units[side].plan.graft;
                        if(graft>0)Check(actors[side].Find("Lineage/Graft"+graft+"L").gameObject.activeInHierarchy,"No inherited limb");
                    }
                }
                if(frames==13)Snap(prefix+"-open");
                if(sides[0].gameObject.activeInHierarchy || sides[1].gameObject.activeInHierarchy)show+=dt;
                var m=ActorCentre(0)-eyes;
                var n=ActorCentre(1)-eyes;
                int far=m.magnitude>n.magnitude?0:1;
                float cone=V.Angle(m,n);
                bool hide=cone<5.4f && Math.Abs(m.magnitude-n.magnitude)>.38f;
                if(hide){
                    occluded+=dt;
                    if(!sides[far].gameObject.activeInHierarchy || sides[far].localScale.x<.082f){
                        miss+=dt;window+=dt;worst=Mathf.Max(worst,window);
                    }else{
                        if(!covered && sides[far].localScale.x>.30f){Snap(prefix+"-cover");covered=true;}
                        window=0;
                    }
                }else window=0;
                var a=battle.units[0];var b=battle.units[1];
                depth=Mathf.Max(depth,Mathf.Abs(a.pos.Z-b.pos.Z));
                if(a.vel.Length()+b.vel.Length()<.16f)stalemate+=dt;
                if(a.wind>0 && b.wind>0)both+=dt;
                if(events!=battle.events.Count){
                    events=battle.events.Count;
                    if(!saved && events>=2){Snap(prefix+"-hit");saved=true;}
                    if(battle.events[events-1].charged)Snap(prefix+"-charge");
                    int active=actors[0].GetComponentsInChildren<MeshRenderer>().Length+actors[1].GetComponentsInChildren<MeshRenderer>().Length;
                    peak=Mathf.Max(peak,active);
                }
            }
            Check(c.Step==FirstLight.Chapter.Result && battle.Finished,"Match "+prefix+" stuck");
            Measure(csv,battle,id,depth,stalemate,both,occluded,miss,worst,show,peak);
            for(int j=0;j<12;j++)Tick();
            Snap(prefix+"-result");
            if(Option("-salutes")){
                int key=battle.Victory && !battle.Draw?39:40;
                bool Returns(string path)=>c.transform.Find(path).gameObject.activeInHierarchy;
                var token=c.transform.Find("TideDesk/Key"+key);
                Check(Returns("TideDesk/Key"+key) && !Returns("TideDesk/Key"+(79-key)) &&
                    (int)Do("Contact",token.position,0f)==10+key,"Bad greeting");
                var card=left.Pack();var hp=battle.units[0].hp;var done=battle.Frames;
                int start=frames;
                Click(key);
                for(int j=0;j<80;j++){
                    Tick();
                    if(movie)Snap($"bout{home}-{frames++:D4}");
                    if(j==29){
                        Check(Returns("Garden/Homecoming") && !Returns("TideDesk/Key"+key),"Lost greeting");
                        var place=c.transform.Find("Garden/Cub").position;
                        Check(place.z>.58f && place.z<1f && cam.transform.position==eyes,"Proximity");
                        Snap(prefix+"-salute");
                        if(!movie){
                            Click(1);Check(!Returns("Garden/Homecoming") && !Returns("TideDesk/Key39"),"Pause leak");
                            Click(3);Check(Returns("Garden/Homecoming"),"Failed to resume");
                        }
                    }
                }
                Check(!Returns("Garden/Homecoming") && Returns("TideDesk/Key"+key) &&
                     battle.Frames==done && battle.units[0].hp==hp && card.SequenceEqual(left.Pack()),"Mutated match");
                Debug.Log($"Warm {home} {visitor} key={key} at={start} end={frames}");
            }
            Click(13);Do("DrawReplay",.75f);Snap(prefix+"-repeat");
            for(int side=0;side<2;side++){
                int graft=battle.units[side].plan.graft;
                if(graft>0)Check(actors[side].Find("Lineage/Graft"+graft+"R").gameObject.activeInHierarchy,"Replay lost inherited limb");
            }
            Click(14);
            Tick(.64f);c.Choose(0,now);Tick();
            Check(c.Step==FirstLight.Chapter.Hub && left.Pack().SequenceEqual(((Genome)Read("friend")).Pack()),"Return");
            Debug.Log($"Stands {id} {home}v{visitor} seconds={age:F1} frames={frames} overlap={occluded:F2} lost={miss:F2} worst={worst:F2} meshes={peak} quotes={slogans}");
        }finally{
            battle?.Dispose();
            cam.targetTexture=null;RenderTexture.active=old;RenderTexture.ReleaseTemporary(rt);
            Object.DestroyImmediate(tex);Object.DestroyImmediate(sky);
            EditorSceneManager.OpenScene(scene);
        }
    }
}
