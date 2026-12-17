using System;
using System.Reflection;
using Luma;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

// Unity batch entry: -executeMethod FryQuestReview.Run
public static class FryQuestReview {
    const BindingFlags Flags=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
    static void Need(bool condition,string message){
        if(!condition)throw new InvalidOperationException("[FryQuest] "+message);
    }
    static void Temperaments(){
        int found=0;
        for(uint i=1;i<=128;i++){
            var g=new Genome{origin=i,seed=19*i};
            int natural=FryTemper.Kind(g);
            found|=1<<natural;
            g.life.pats=6;
            Need(FryTemper.Kind(g)==FryTemper.Cuddly,"missing cuddle response");
            g.life.pats=0;g.life.encores=5;
            Need(FryTemper.Kind(g)==FryTemper.Showoff,"missing encore response");
            g.life.encores=0;
            for(int k=0;k<6;k++)g.Remember(0,i%2==0?2:1,0);
            Need(FryTemper.Kind(g)==(i%2==0?FryTemper.Hungry:FryTemper.Shy),"feeding preference");
            g.keepsake=1;
            Need(FryTemper.Kind(g)==natural,"future habits leaked into earlier age");
        }
        Need(found==15,"missing innate temperament");
    }
    public static void Run(){
        Temperaments();
        EditorSceneManager.OpenScene("Assets/Scenes/FirstLight.unity");
        var c=Object.FindFirstObjectByType<FirstLight>();
        c.preview=true;c.Bind();c.SeedPreview(8246);
        var type=typeof(FirstLight);
        object Get(string key)=>type.GetField(key,Flags).GetValue(c);
        object Do(string key,params object[] args)=>type.GetMethod(key,Flags).Invoke(c,args);
        T Prop<T>(string key)=>(T)type.GetProperty(key,Flags).GetValue(c);
        int Cue()=>Prop<int>("QuestCue");
        var dome=c.transform.Find("Horizon").GetComponent<MeshRenderer>();
        var sky=Object.Instantiate(dome.sharedMaterial);dome.sharedMaterial=sky;
        type.GetField("sky",Flags).SetValue(c,sky);
        float t=FirstLight.TutorialAt+.3f;
        void Tick(int count){
            for(int i=0;i<count;i++){
                t+=.05f;c.Seek(t);
                if(c.Step!=FirstLight.Chapter.Fight)Do("GuideFrame",t);
            }
        }
        var portal=c.transform.Find("ReefTrial/Portal");
        void TapPortal(){
            Need(portal && portal.gameObject.activeInHierarchy,"portal not visible");
            int target=(int)Do("WorldTarget",portal);
            Need(target==1188,"portal not pickable");
            Do("ReleaseWorld",target);
            Need(c.Step==FirstLight.Chapter.Fight && Prop<bool>("IsQuestFight"),"portal did not start a story battle");
        }
        try{
            Do("BeginArrival");c.Seek(t);c.Choose(0,t);Tick(50);
            Need(c.Step==FirstLight.Chapter.Hub && Cue()==-1 && !(bool)Do("StartQuest",t),"unfed entry");
            Do("ThrowSnack",1300+Prop<int>("OrchardSlot"));Tick(270);
            Need(Cue()==0 && c.Trial==1,"first meal");
            var pet=(Genome)Get("friend");
            int rank=c.StageRank;
            TapPortal();Tick(6);Do("GoHome",t);Tick(3);
            Need(Cue()==0 && pet.life.played==0,"abandon counted");
            TapPortal();
            int stage=0,attempts=0,previousMass=0;
            int[] prizes={8,7,9};
            while(stage<3 && attempts<30){
                Need(Cue()==stage && Prop<bool>("IsQuestFight"),"wrong opponent");
                var battle=(TideDuel)Get("duel");
                var rival=battle.units[1];
                Need(Chronicle.Prize(rival.gene)==prizes[stage],"wrong reward");
                Need(stage!=1 || rival.anatomy.wings==4,"missing wings");
                Need(stage!=2 || rival.anatomy.heads==3,"missing heads");
                Need(Genome.TryRead(rival.gene.Pack(),out _),"invalid rival");
                if(previousMass>0)Need(rival.gene.Mass<=previousMass,"retry difficulty increased");
                for(int n=0;n<1050 && c.Step==FirstLight.Chapter.Fight;n++)Tick(1);
                Need(c.Step==FirstLight.Chapter.Result && battle.Finished && battle.events.Count>0,"no contact or result");
                bool won=battle.Victory && !battle.Draw;
                attempts++;
                int expected=stage+(won?3:6);
                Need(Cue()==expected && pet.life.played==attempts,"incorrect settlement");
                Need(Prop<bool>("CanFuse")==won,"reward state");
                Do("ResolveQuest");Do("OpenReplay",t);
                Need(Prop<bool>("Frozen"),"missing replay");
                Do("DrawReplay",.16f);Do("CloseReplay",t);
                Need(Cue()==expected && pet.life.played==attempts && c.StageRank==rank,"replay changed progress");
                if(won){stage++;previousMass=0;}else previousMass=rival.gene.Mass;
                Need((int)Get("questStage")==stage,"duplicate advancement");
                c.Choose(stage==3?0:1,t);Tick(2);
            }
            Need(c.Step==FirstLight.Chapter.Hub && Cue()==9,"campaign not cleared");
            Need(Prop<bool>("CanFuse") && (int)Get("prizeBag")==((1<<7)|(1<<8)|(1<<9)),"missing saved scales");
            foreach(int id in new[]{7,8,9}){
                Do("OpenBook",t);Do("ApplyDiscovery",true,t);Tick(2);
                Need(pet.primary==id && Cue()==9,"cannot fuse stored scale");
            }
            Need(!Prop<bool>("CanFuse") && (int)Get("prizeBag")==0,"scale duplicated");
            Do("NewEgg",t);Tick(2);
            Need(Cue()==-1 && (int)Get("questStage")==0,"new pet inherited progress");
            Debug.Log($"[FryQuest] PASS temperaments=4 wins=3 fights={attempts} replay, abort, reset");
        }finally{
            ((TideDuel)Get("duel"))?.Dispose();
            Object.DestroyImmediate(sky);
        }
    }
}
