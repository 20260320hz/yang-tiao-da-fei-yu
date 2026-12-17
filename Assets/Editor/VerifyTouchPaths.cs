using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Luma;
using Object=UnityEngine.Object;
using V=UnityEngine.Vector3;

// Batch entry point for the saved, upgraded opening, independent of a running editor window.
public static class VerifyTouchPaths
{
    static void Require(bool ok,string message){
        if(!ok)throw new InvalidOperationException(message);
    }
    static void Exercise(FirstLight c){
        const BindingFlags flags=BindingFlags.NonPublic|BindingFlags.Instance;
        var type=typeof(FirstLight);
        int Call(string key,params object[] args)=>(int)type.GetMethod(key,flags).Invoke(c,args);
        var seed=c.transform.Find("Seed");
        var tag=c.transform.Find("Dialogue/Line4");
        c.preview=true;c.Bind();c.Seek(8.6f);
        c.Choose(0,8.6f);
        Require(c.Step==FirstLight.Chapter.Shell && !tag.gameObject.activeInHierarchy,"Logo input");
        c.Seek(15.2f);
        var posture=type.GetMethod("CheckPosture",flags);
        void Measure(float height,int ticks){
            for(int j=0;j<ticks;j++)posture.Invoke(c,new object[]{height,.05f});
            c.Seek(15.2f);
        }
        float baseline=seed.position.y;
        Measure(0,12);Measure(1.46f,15);Measure(1.1f,6);
        Require(Mathf.Abs(baseline-seed.position.y)<.001f,"Tracking gap or brief lean moved egg");
        foreach(float height in new[]{1.10f,1.76f,1.52f}){
            Measure(height,12);
            var eyes=new V(0,height,0);
            float down=height-seed.position.y;
            Require(down>=.148f && down<=.164f && V.Distance(eyes,seed.position)<.6f,"Shell height/reach");
            Require(height-tag.position.y>.32f && V.Angle(seed.position-eyes,tag.position-eyes)>11,
                "Hint below egg");
            Require(Call("Contact",seed.position,0f)==0 && Call("Contact",tag.position,0f)==0,"Posture contact");
        }
        var head=new Pose(new V(0,1.52f,0),Quaternion.identity);
        Require(Call("Aim",head,false)==-1,"Passive forward gaze should not hatch");
        Require(Call("Pick",seed.GetChild(0))==0 && Call("Pick",tag)==0,"Target references");
        Require(Call("Contact",seed.position,0f)==0 && Call("Contact",tag.position,0f)==0,"Reachable hit regions");
        Require(Call("Contact",seed.position+V.right*.28f,0f)==-1,"Spurious contact");
        head.rotation=Quaternion.LookRotation(tag.position-head.position);
        Require(Call("Aim",head,false)==0,"Head target");
        Call("Hold",-1,.05f);
        for(int i=0;i<24;i++)Require(Call("Hold",0,.05f)==-1,"Early activation");
        Call("Hold",-1,.05f);
        for(int i=0;i<30;i++)Require(Call("Hold",0,.05f)==-1,"Interrupted hold");
        Require(Call("Hold",0,.06f)==0,"Dwell failed");
        var fingerType=type.GetNestedType("Finger",BindingFlags.NonPublic);
        object finger=Activator.CreateInstance(fingerType);
        int Sample(float gap,int id,bool away)=>(int)fingerType.GetMethod("Sample").Invoke(finger,new object[]{gap,id,0,away});
        Require(Sample(.08f,-1,true)<0 && Sample(.08f,0,false)==0 && Sample(.08f,0,false)<0,"Poke and stay");
        Require(Sample(.08f,-1,false)<0 && Sample(.08f,0,false)<0,"Contact jitter");
        Require(Sample(.08f,-1,true)<0 && Sample(.021f,-1,true)==0 && Sample(.022f,-1,true)<0,"Pinch edge");
        var pairType=type.GetNestedType("GuidePair",BindingFlags.NonPublic);
        object pair=Activator.CreateInstance(pairType);
        int Guide(float time,float ax,float bx,bool a=true,bool b=true)=>(int)pairType.GetMethod("Select")
            .Invoke(pair,new object[]{a,new V(ax,0,0),b,new V(bx,0,0),time});
        Require(Guide(0,-.1f,.1f)==2 && Guide(.1f,-.102f,.103f)==2,"Resting hands swapped");
        Require(Guide(.2f,-.19f,.1f)==1 && Guide(.3f,-.19f,.2f)==1,"Moving hand lost too soon");
        Require(Guide(.7f,-.19f,.28f)==2 && Guide(.8f,-.19f,0,true,false)==1,"Hand change");
        Require(Guide(.9f,0,0,false,false)==0,"Lost tracking kept guide");
        var tapType=type.GetNestedType("PendingTap",BindingFlags.NonPublic);
        object pending=Activator.CreateInstance(tapType);
        int Tap(bool begin,bool cancel,bool end,int hit,int point)=>
            (int)tapType.GetMethod("Sample").Invoke(pending,new object[]{4,begin,cancel,end,hit,point});
        Require(Tap(true,false,false,0,0)<0 && Tap(false,false,false,0,1)<0 &&
            Tap(false,false,true,0,-1)==1 && Tap(false,false,true,0,0)<0,"Stale press hit");
        Require(Tap(true,false,false,1,1)<0 && Tap(false,true,true,1,1)<0,"Canceled press");
        Require(Tap(true,false,true,1,-1)==1,"Short tap");
        Require(Tap(true,false,false,1024,-1)<0 && Tap(false,false,true,1024,20)==20,"Pet stole button at release");
        Require(Tap(true,false,false,1024,-1)<0 && Tap(false,false,true,20,-1)==20,"Pet stole target correction");
        Require(Tap(true,false,false,1024,-1)<0 && Tap(false,true,true,1024,-1)<0,"Canceled pet response");
        Require(Tap(true,false,true,1024,-1)==1024,"Single-frame pet tap lost");
        c.Choose(0,15.2f);
        Require(c.Step==FirstLight.Chapter.Hatch,"One action must hatch");
        c.Choose(0,15.3f);
        c.Seek(16.91f);
        Require(c.Step==FirstLight.Chapter.Guide,"Expected starter");
        for(int i=0;i<2;i++){
            var pad=c.transform.Find("Voyage/Option"+i);
            Require(Call("Contact",pad.position,0f)==i && Call("Pick",pad)==i,"Choice region");
            head.rotation=Quaternion.LookRotation(pad.position-head.position);
            Require(Call("Aim",head,false)==i,"Choice dwell");
        }
        Require(Call("Contact",new V(0,1.363f,.576f),0f)==-1,"Overlap");
        float now=17;
        void Wait(float amount){now+=amount;c.Seek(now);}
        void CheckStep(FirstLight.Chapter step){
            Require(c.Step==step,$"Wanted {step}, got {c.Step}");
            for(int j=0;j<c.Cards;j++){
                var pad=c.transform.Find("Voyage/Option"+j);
                Require(Call("Contact",pad.position,0f)==j,"Wrong card "+j);
                bool visible=false;
                foreach(Transform child in pad)
                    if(child.name.StartsWith("Tag") && child.gameObject.activeInHierarchy)visible=true;
                Require(visible,"Missing label: "+step+" "+j);
            }
        }
        void RoundTrip(FirstLight.Chapter step){
            var save=type.GetMethod("CheckpointJson",flags);
            string Save()=>(string)save.Invoke(c,new object[]{step});
            var json=Save();
            type.GetMethod("ResumeCheckpoint",flags).Invoke(c,new object[]{json,now});
            Wait(.1f);
            CheckStep(step);
            Require(json==Save(),"Checkpoint mismatch: "+step);
        }
        void Pick(int side,FirstLight.Chapter next){
            c.Choose(side,now);Wait(.58f);CheckStep(next);
        }
        void CheckResultPads(){
            var replay=c.transform.Find("TideDesk/Key13");
            Require(replay.gameObject.activeInHierarchy && Call("Contact",replay.position,.014f)==23,"Replay unreachable");
            for(int j=0;j<3;j++){
                var panel=c.transform.Find("Voyage/Option"+j);
                if(!panel.gameObject.activeInHierarchy)continue;
                Require(Call("Contact",panel.position,.014f)==j,"Option obscured by replay "+j);
                var eye=Camera.main.transform.position;
                Require(V.Angle(panel.position-eye,replay.position-eye)>10,"Overlapping result cards");
            }
        }
        Pick(0,FirstLight.Chapter.Fight);Wait(35);CheckStep(FirstLight.Chapter.Result);CheckResultPads();
        Pick(0,FirstLight.Chapter.Hub);
        void Command(int key){
            type.GetMethod("Key",flags).Invoke(c,new object[]{key,now});
            Wait(.08f);
        }
        void Light(float x,float y)=>type.GetMethod("GuideLight",flags).Invoke(c,new object[]{x,y,true});
        var deck=c.transform.Find("TideDesk");
        void KeyVisible(int key){
            var obj=deck.Find("Key"+key);
            Require(obj.gameObject.activeInHierarchy && Call("Contact",obj.position,0f)==10+key,"Missing key "+key);
        }
        KeyVisible(10);KeyVisible(11);KeyVisible(1);
        var star=c.transform.Find("Garden/Fruit2");
        Require(star.GetComponent<BoxCollider>()!=null && Call("CallStar",star)==2,"Missing tap target");
        var original=type.GetField("habitat",flags).GetValue(c);
        int Bites()=> (int)original.GetType().GetField("bites").GetValue(original);
        int before=Bites();
        for(int i=0;i<90 && Bites()==before;i++){Light(-.392f,.043f);Wait(.05f);}
        Require(Bites()==before+1 && !star.gameObject.activeSelf,"Tap lost the moving target");
        Require(Call("CallStar",star)<0,"Could pick a hidden seed");
        Command(1);
        Require(Call("CallStar",c.transform.Find("Garden/Fruit0"))<0,"Pause accepted a seed");
        Command(3);
        for(int i=0;i<360;i++)Wait(.05f);
        // One demonstration can now finish the short egg stage. Its counter resets on molt.
        Require(c.Trial==1 || Bites()>before+1,"No imitation after one demonstration");
        int afterPractice=Bites(),afterStage=c.Trial;
        for(int i=0;i<240;i++)Wait(.05f);
        Require(Bites()==afterPractice && c.Trial==afterStage && c.Trial<=1,"Unattended feeding loop");
        RoundTrip(FirstLight.Chapter.Hub);
        Command(1);KeyVisible(3);KeyVisible(6);
        Command(6);KeyVisible(8);Command(7);Command(3);
        Command(10);CheckStep(FirstLight.Chapter.Fight);Wait(.6f);
        var spar=(TideDuel)type.GetField("duel",flags).GetValue(c);
        Command(1);int tick=spar.Frames;Wait(10);
        Require(tick==spar.Frames,"Pause advanced physics");
        now-=10.16f;
        Command(3);Command(0);KeyVisible(9);Command(9);
        CheckStep(FirstLight.Chapter.Hub);
        for(int f=0;f<11500 && c.Trial<6;f++){
            Light(.372f*Mathf.Sin(f*.08f),.202f+.173f*Mathf.Cos(.052f*f));
            Wait(.08f);
            if(f==400)RoundTrip(FirstLight.Chapter.Hub);
        }
        Require(c.Trial==6 && c.Cards==0,"No metamorphosis");
        KeyVisible(12);
        Wait(.06f);
        Require(!star.gameObject.activeInHierarchy && Call("CallStar",star)<0,"Dormant food targets");
        var genes=Convert.ToBase64String(((Genome)type.GetField("friend",flags).GetValue(c)).Pack());
        Light(.29f,.19f);
        for(int n=0;n<21;n++)Wait(.05f);
        float Heading()=>(float)type.GetField("yawPet",flags).GetValue(c);
        Require(Mathf.Abs(Mathf.DeltaAngle(Heading(),180))>100,"Adult cannot turn");
        float pose=Heading();
        type.GetMethod("GuideLight",flags).Invoke(c,new object[]{-.28f,.18f,false});Wait(.08f);
        Require(Mathf.Abs(Mathf.DeltaAngle(Heading(),pose))<1,"Gaze moved grown pet");
        Light(0,.19f);
        for(int n=0;n<21;n++)Wait(.05f);
        Require(Mathf.Abs(Mathf.DeltaAngle(Heading(),180))<1 && genes==Convert.ToBase64String(((Genome)type.GetField("friend",flags).GetValue(c)).Pack()),"Viewing changed genome");
        Command(10);CheckStep(FirstLight.Chapter.Fight);
        for(int f=0;f<750 && c.Step==FirstLight.Chapter.Fight;f++)Wait(.05f);
        CheckStep(FirstLight.Chapter.Result);KeyVisible(13);CheckResultPads();
        var finished=(TideDuel)type.GetField("duel",flags).GetValue(c);
        int endedAt=finished.Frames;
        int winnerHP=finished.units[0].hp;
        Command(13);KeyVisible(15);
        float initial=(float)type.GetField("replayYaw",flags).GetValue(c);
        Command(15);
        var movie=type.GetMethod("DrawReplay",flags);
        int count=(int)type.GetField("bestFrameCount",flags).GetValue(c);
        var stamps=(float[])type.GetField("momentTimes",flags).GetValue(c);
        for(int r=1;r<count;r++)Require(stamps[r]>stamps[r-1],"Stale replay sample");
        for(int r=0;r<12;r++)movie.Invoke(c,new object[]{1f/72});
        float turn=(float)type.GetField("replayYaw",flags).GetValue(c);
        Require(turn>initial && turn<initial+36,"Replay turn jumped");
        for(int r=0;r<490;r++)movie.Invoke(c,new object[]{1f/72});
        Require(finished.Frames==endedAt && finished.units[0].hp==winnerHP,"Replay advanced duel");
        Command(16);movie.Invoke(c,new object[]{0f});
        Require((float)type.GetField("replayTime",flags).GetValue(c)==0,"Replay did not rewind");
        Command(14);
        var prior=(Genome)type.GetField("enemy",flags).GetValue(c);
        var faceRead=TideDuel.Observed(finished.units[1]);
        Pick(0,FirstLight.Chapter.Hub);
        KeyVisible(23);Command(23);
        var rematch=(TideDuel)type.GetField("duel",flags).GetValue(c);
        Require(rematch.units[1].gene.seed==prior.seed && rematch.units[0].reading==faceRead,"Lost exhibition opponent");
        Command(0);Command(9);CheckStep(FirstLight.Chapter.Hub);
        Command(11);CheckStep(FirstLight.Chapter.Match);
        Command(0);CheckStep(FirstLight.Chapter.Hub);
        Command(12);CheckStep(FirstLight.Chapter.Match);
        Pick(2,FirstLight.Chapter.League);
        Pick(0,FirstLight.Chapter.Match);
        for(int k=0;k<8;k++)Pick(1,FirstLight.Chapter.Match);
        Pick(2,FirstLight.Chapter.League);Pick(1,FirstLight.Chapter.Match);
        Pick(1,FirstLight.Chapter.Match);Pick(0,FirstLight.Chapter.Fight);
        Wait(1);
        var ranked=(TideDuel)type.GetField("duel",flags).GetValue(c);
        Require(ranked.units[0].reading==TideDuel.Habit.Unknown && ranked.units[1].reading==TideDuel.Habit.Unknown,"Scouting leaked to ladder");
        var ring=c.transform.Find("Voyage");
        Require(c.Step==FirstLight.Chapter.Fight && ring.Find("Health0").localPosition.z<1.2f &&
            ring.Find("Health1").localPosition.z<1.2f && ring.Find("Title").localPosition.z<1.2f,
            "Fight readout needs to stay in front of swimmers");
        for(int frame=0;frame<80;frame++){
            Wait(.025f);
            var court=ring.Find("Forum");
            Require(court.gameObject.activeInHierarchy && !ring.Find("Dais").gameObject.activeSelf,"Arena floor");
            for(int i=0;i<2;i++){
                var runner=court.Find("Runner"+i);
                var pet=((TideDuel)type.GetField("duel",flags).GetValue(c)).units[i];
                var anatomy=pet.anatomy;
                var sockets=runner.Find("Anatomy");
                var fish=runner.Find("Lineage/Fry");
                bool dressed=fish && fish.gameObject.activeInHierarchy;
                if(dressed){
                    Require(fish.Find("LegL").gameObject.activeInHierarchy && fish.Find("LegR").gameObject.activeInHierarchy,"Missing fry legs");
                    Require(!runner.Find("Lineage/Body"+(int)pet.plan.frame).gameObject.activeInHierarchy,"Duplicate legs/body");
                    // The visual rig now compensates for leaning and ankle rotation.
                    // Check the actual lowest shoe vertex in the physics frame.
                    if(pet.grounded){
                        float low=float.PositiveInfinity;
                        foreach(var name in new[]{"LegL","LegR"}){
                            var foot=fish.Find(name);
                            var toFrame=fish.parent.worldToLocalMatrix*foot.localToWorldMatrix;
                            foreach(var vertex in foot.GetComponent<MeshFilter>().sharedMesh.vertices)
                                low=Mathf.Min(low,toFrame.MultiplyPoint3x4(vertex).y);
                        }
                        Require(Mathf.Abs(low-pet.pos.Y)<.012f,"Sole not tracking physics "+(low-pet.pos.Y));
                    }else Require(Mathf.Abs(fish.localPosition.y-pet.pos.Y)<.001f,"Flying fish displaced");
                }
                for(int j=0;j<Anatomy.MaxSupports;j++){
                    var leg=(j<4?runner:sockets).Find("Leg"+j);
                    Require(leg.gameObject.activeSelf==(!dressed && j<anatomy.legs),"Support count");
                    if(j>=anatomy.legs)continue;
                    var part=anatomy.parts[j];
                    float expected=Mathf.Max(0,part.position.y-part.radius);
                    float y=leg.Find("Paw").localPosition.y;
                    Require(Mathf.Abs(y-expected)<.001f && leg.Find("Shin").localScale.y<.36f,"Limb pose");
                }
                Require(Mathf.Abs(sockets.Find("Stamina").localScale.x-1.12f/2.75f*pet.stamina/100)<.001f,"Stamina gauge");
            }
        }
        Wait(35);Require(c.Step==FirstLight.Chapter.Result,"Battle");
        Pick(0,FirstLight.Chapter.Hub);
        Debug.Log("[TouchCheck] PASS: grown pose, dual hand guide, replay card separation, seated/standing egg height, shell, tap, held contact, edge, dwell, cards, tutorial, pause, quit cancel, six garden molts, save/resume, practice, replay, ladder and foot contact");
    }
    public static void Check(){
        string path="Assets/Scenes/FirstLight.unity";
        Require(Application.isBatchMode,"Run with -batchmode only");
        var scene=EditorSceneManager.OpenScene(path);
        if(Array.IndexOf(Environment.GetCommandLineArgs(),"-upgradeReef")>=0){
            ReefMaker.RebuildVoyage();
            Require(EditorSceneManager.SaveScene(scene),"Save touch geometry");
        }
        var actor=Object.FindFirstObjectByType<FirstLight>();
        Exercise(actor);
        // Discard the preview before validating or building.
        EditorSceneManager.OpenScene(path);
        if(Array.IndexOf(Environment.GetCommandLineArgs(),"-captureReef")>=0){
            CaptureCycle.Run(Object.FindFirstObjectByType<FirstLight>());
            EditorSceneManager.OpenScene(path);
        }
        FlowerProjectCheck.Run();
        Require(File.ReadAllText("Logs/FlowerCheck.txt").Contains("Android validation errors 0"),"Android validation");
        var ears=Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None);
        Require(ears.Length==1 && ears[0].enabled,"Audio listener");
        var cam=Object.FindFirstObjectByType<ByteDance.PICO.SpatialAdapter.SpatialCamera>();
        Require(cam && cam.Mode.ToString()=="Unconstrained","Full space");
        var def=new SerializedObject(AssetDatabase.LoadMainAssetAtPath("Assets/Settings/SpatialAdapterRuntimeSettings.asset"))
            .FindProperty("m_defaultSpatialCameraConfiguration").objectReferenceValue;
        Require(def && new SerializedObject(def).FindProperty("mode").enumValueIndex==1,"Default spatial camera");
        if(Array.IndexOf(Environment.GetCommandLineArgs(),"-buildOutput")>=0)PreludeAndroid.Build();
    }
}
