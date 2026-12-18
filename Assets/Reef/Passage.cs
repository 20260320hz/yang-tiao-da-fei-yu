using System;
using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using Random=System.Random;

namespace Luma
{
    public sealed partial class FirstLight
    {
        public enum Chapter { Shell, Hatch, Feed, Change, Match, Fight, Result, Guide, Resume, Confirm, Hub, Sculpt, Forge, Tune, Event, Course, Debrief, League, Sanctum }
        public Chapter Step {get;private set;}
        public AudioClip[] music;
        Transform world,title,dais,rival,finA,finB,lab,records;
        readonly Transform[] mantle=new Transform[2], trains=new Transform[2];
        readonly Transform[] options=new Transform[3], halos=new Transform[2], bars=new Transform[2];
        readonly int[] labels=new int[3], samples=new int[2];
        Transform profile,gauges;
        readonly Transform[] morphs=new Transform[2],orbs=new Transform[2],guards=new Transform[2],
            charges=new Transform[2],trails=new Transform[2];
        static readonly int[] sampleTags={0,1,2,28,29,30,19};
        Random rng=new Random();
        Genome friend,enemy,best,imported;
        int round,trait,index,score,peak,duels;
        float entered,clock;
        TideDuel duel;
        const string Record="crest.record";
        void BindVoyage()
        {
            if(F("Fry"))welcome=new FryView(F("Fry"));
            world=F("Voyage");BindResonance();BindForum();BindDispatch();BindCourse();options[2]=world.Find("Option2");profile=world.Find("Profile");gauges=world.Find("Traits");
            title=world.Find("Title");dais=world.Find("Dais");rival=world.Find("Rival");
            finA=rival.Find("WingL");finB=rival.Find("WingR");
            lab=world.Find("Atrium");
            records=world.Find("Records");
            for(int i=0;i<2;i++){
                var model=i==0?F("Aster"):rival;
                mantle[i]=model.Find("Mantle");trains[i]=model.Find("Train");
                morphs[i]=world.Find("Morph"+i);orbs[i]=world.Find("Spark"+i);
                guards[i]=world.Find("Guard"+i);charges[i]=world.Find("BuildUp"+i);
                trails[i]=world.Find("Trail"+i);
                options[i]=world.Find("Option"+i);
                halos[i]=world.Find("Halo"+i);
                bars[i]=world.Find("Health"+i);
            }
        }
        static Genome ReadSnapshot(byte[] bytes)
        {
            if(!Genome.TryRead(bytes,out var g))return null;
            var check=new Genome{lift=g.lift,shell=g.shell,pulse=g.pulse};
            check.Express();
            return check.hp==g.hp && check.power==g.power && check.speed==g.speed &&
                check.style==g.style && check.skill==g.skill && check.color==g.color ? g:null;
        }
        void BeginLab()
        {
            friend=new Genome{seed=(uint)rng.Next()};friend.Express();
            round=score=duels=0;
            try{
                rank=Isolated?0:Clamp(PlayerPrefs.GetInt(Slot+".rank",0),0,11);
                if(Isolated){peak=0;best=imported=null;return;}
                best=ReadSnapshot(Convert.FromBase64String(PlayerPrefs.GetString(Record,"")));
                peak=best==null?0:PlayerPrefs.GetInt(Record+".score",0);
                var file=new FileInfo(Path.Combine(Application.persistentDataPath,"challenger.pt"));
                if(file.Exists && Genome.Supported(file.Length))imported=ReadSnapshot(File.ReadAllBytes(file.FullName));
            }catch(Exception ex){ Debug.LogWarning(ex.Message); }
        }
        int nurseryFrame;
#if UNITY_EDITOR
        public System.Action<string> previewSignal;
        public System.Action<AudioClip,float,bool> previewSound;
#endif
        void Signal(int id,float volume){
#if UNITY_EDITOR
            if(preview){previewSignal?.Invoke(music[id].name);previewSound?.Invoke(music[id],volume,false);return;}
#endif
            source.PlayOneShot(music[id],volume);
        }
        void SetTrack(int id){
#if UNITY_EDITOR
            if(preview)previewSound?.Invoke(music[id],.74f,true);
#endif
            if(preview)return;
            if(source.isPlaying && source.clip==music[id])return;
            if(source.clip==music[0])nurseryFrame=source.timeSamples;
            source.Stop();source.clip=music[id];source.loop=true;source.volume=.74f;
            if(id==0 && nurseryFrame>0 && nurseryFrame<music[id].samples)source.timeSamples=nurseryFrame;
            source.Play();
        }
        void Play(int id){
#if UNITY_EDITOR
            if(preview && previewSound!=null){previewSound(music[id],.81f,false);return;}
#endif
            source.PlayOneShot(music[id],.81f);
        }
        static void Show(Transform obj,bool state){
            if(obj.gameObject.activeSelf!=state)obj.gameObject.SetActive(state);
        }
        static void Label(Transform parent,int tag){
            string key="Tag"+tag;
            foreach(Transform row in parent)Show(row,row.name==key);
        }
        void State(Chapter next,float t){
            if(fryVoice)fryVoice.Stop();
            ResetWarm();
            if(Step==Chapter.Hub && next!=Chapter.Hub){
                InterruptDailyLife();
                ClearGreeting();Stow();EndBall();CancelTaste();
                if(roaming)petPos=homePosition;
                ResetTrip();
                garden.localScale=V.one;
            }
            entered=t;Step=next;buttons=0;
            Show(wilds,next==Chapter.Hub);
            F("Horizon").localScale=V.one*(next==Chapter.Hub?2.12f:1f);
            lastGarden=-1;
            Show(garden,false);
            // Combat has a dedicated callout. The generic heading shared the
            // weather banner's exact sightline and was unreadable in stereo.
            Show(title,next!=Chapter.Fight);
            int header=-1;
            switch(next){
            case Chapter.Hatch:
                BeginLab();SetTrack(0);friend=Starter();break;
            case Chapter.Change:header=12+trait;break;
            case Chapter.Fight:
                header=16;SetTrack(1);ResetReplay();ClearCutaway();signs[0].at=signs[1].at=-2;
                duel?.Dispose();duel=new TideDuel(friend,enemy,rng.Next(),OwnPet && !ladder?(1+friend.life.played)%4:0);index=0;
                if(IsQuestFight)RecallTrial();else RecallOpening();
                FreshCrowd();
                Show(nova,false);Show(shock,false);
                break;
            case Chapter.Result:
                SetTrack(0);duels++;
                if(IsQuestFight)ResolveQuest();else RememberSparring();
                if(OwnPet && duel.Finished){
                    friend.life.Finish(duel,friend);
                    if(!duel.Draw)RememberCare(duel.Victory?FryExperience.BattleWin:FryExperience.BattleLoss);
                    Voice(duel.Draw?FryVoice.Cue.Think:duel.Victory?FryVoice.Cue.Victory:FryVoice.Cue.Defeat);
                }
                Play(duel.Draw?3:duel.Victory?6:7);
                if(!teaching && !trial)firstDuel=false;
                if(ladder && duel.Victory){
                    summit=rank==11;
                    rank=Min(11,rank+1);
                    if(!Isolated){PlayerPrefs.SetInt(Slot+".rank",rank);PlayerPrefs.Save();}
                }
                if(ladder){
                    score=duel.Draw?score:duel.Victory?Min(999,score+1):0;
                    if(!Isolated && score>peak){
                        var bytes=friend.Pack();best=ReadSnapshot(bytes);peak=score;
                        PlayerPrefs.SetString(Record,Convert.ToBase64String(bytes));
                        PlayerPrefs.SetInt(Record+".score",score);PlayerPrefs.Save();
                        try{File.WriteAllBytes(Path.Combine(Application.persistentDataPath,"best.pt"),bytes);}
                        catch(Exception ex){Debug.LogWarning(ex.Message);}
                    }
                }
                header=LabScreen(next,t);
                if(!trial && !teaching)SaveLab(Chapter.Hub);
                break;
            default: header=LabScreen(next,t);break;
            }
            bool fight=next==Chapter.Fight;
            if(!fight){
                Show(portraits[0],false);Show(portraits[1],false);Show(medals[0],false);Show(medals[1],false);
                Row(dispatch,-1,ref dispatchId);
            }
            Label(title,header);
            Label(profile,friend.Pattern==6?27:20+friend.Pattern);
            Show(records,ladder && (next==Chapter.Match || next==Chapter.Result));
            if(records.gameObject.activeSelf){
                for(int j=0;j<2;j++){
                    string digits=(j==0?score:peak).ToString("D3");
                    for(int k=0;k<3;k++){
                        var slot=records.Find("Slot"+j+k);
                        for(int m=0;m<10;m++)Show(slot.GetChild(m),digits[k]-'0'==m);
                    }
                }
            }
            for(int i=0;i<3;i++){
                Show(options[i],i<buttons);
                if(i<buttons){
                    Label(options[i],labels[i]);
                    if(i==2)continue;
                    var gem=options[i].Find("Sample");
                    Show(gem,next==Chapter.Feed);
                    if(next==Chapter.Feed){
                        int mask=samples[i]==6?enemy.Organs:samples[i]<3?1<<samples[i]:samples[i]==3?3:samples[i]==4?5:6;
                        for(int j=0;j<3;j++){
                            var jewel=gem.GetChild(j);
                            Show(jewel,(mask&(1<<j))!=0);
                            jewel.localPosition=new V(samples[i]<3?0:(j-1)*.079f,0,0);
                            jewel.localScale=V.one*(samples[i]<3?1:.73f);
                        }
                    }
                }
            }
            for(int i=0;i<2;i++){
                Show(bars[i],fight);
                Show(flow[i],fight);
                Show(actions[i],fight);Show(answers[i],fight);
                actionId[i]=answerId[i]=-2;
            }
            Show(run,next==Chapter.Course);
            UpdateLesson();
            SaveLab(next);Layout(t);
            Debug.Log($"[Crest] {next} / round {round} / stage {challenge} / tier {rank+1}");
        }
        public void Choose(int side,float t){
            if(side<0 || side>2 || t<TutorialAt || t-touched<.42f ||
                (Step==Chapter.Shell?side!=0:side>=buttons))return;
            touched=t;
            switch(Step){
            case Chapter.Shell:
                answered=t;State(Chapter.Hatch,t);source.PlayOneShot(wake);break;
            case Chapter.Feed:
                int a=friend.lift,b=friend.shell,c=friend.pulse;
                friend.Inherit(samples[side],enemy,rng);
                learned=friend.imprint;
                int x=friend.lift-a,y=friend.shell-b,z=friend.pulse-c;
                trait=x>=y && x>=z?0:y>=z?1:2;
                round++;Play(2);State(Chapter.Change,t);break;
            default:LabChoice(side,t);break;
            }
        }
        static V ToScene(System.Numerics.Vector3 p)=>new V(p.X,p.Y,p.Z);
        V Place(System.Numerics.Vector3 p)=>new V(p.X,eyeY-FloorDrop+Chest+p.Y,CourtDepth+p.Z);
        void Swim(int who,Genome gene,V pos,float size,Quaternion rotation,float t){
            var actor=who==0?beast:rival;
            Scale(actor,size);
            actor.localPosition=pos;
            actor.localRotation=rotation;
            var motion=Step==Chapter.Fight?duel.units[who]:null;
            float load=motion!=null && motion.wind>0?1-motion.wind/motion.prep:0;
            float burst=motion==null?0:Clamp01(motion.force*.014f);
            float spread=(.63f+gene.fin*.0025f+gene.lift*.0036f+.07f*gene.Allele(0))*(1-.48f*load+.16f*burst);
            (who==0?wingL:finA).localScale=(who==0?wingR:finB).localScale=new V(spread,1,spread);
            mantle[who].localScale=new V(1+gene.shell*.0026f,1+gene.shell*.0026f,1);
            trains[who].localScale=new V(1+gene.pulse*.006f,1,1+gene.pulse*.007f);
            float flap=Sin(t*(3+gene.lift*.04f)+gene.Allele(4)*3)*22+32*load-48*burst;
            SwimBody(who,gene,actor,pos,size,rotation,t);
            (who==0?wingL:finA).localRotation=Quaternion.Euler(0,0,flap);
            (who==0?wingR:finB).localRotation=Quaternion.Euler(0,0,-flap);
            var additions=morphs[who];
            Scale(additions,size);
            additions.localPosition=pos;
            additions.localRotation=rotation;
            for(int k=0;k<3;k++){
                var part=additions.GetChild(k);
                Show(part,gene.Has(1<<k));
                if(!part.gameObject.activeSelf)continue;
                float amount=gene.Trait(k)*.01f;
                part.localScale=new V(.93f+.21f*amount,.71f+.46f*amount+.19f*gene.Allele(9+k),1+.11f*amount);
                part.localRotation=k==0?Quaternion.Euler(flap*.17f,0,0):
                    k==2?Quaternion.Euler(5*Sin(4*t),11*Sin(2.5f*t),0):Quaternion.identity;
            }
            var ring=halos[who];
            if(!ring.GetChild(gene.Dominant-1).gameObject.activeSelf)
                for(int k=0;k<3;k++)Show(ring.GetChild(k),k==gene.Dominant-1);
            Scale(ring,Step!=Chapter.Fight && gene.Organs!=0?size*2.06f:0);
            ring.localPosition=pos+new V(0,0,size*1.36f);
            ring.localRotation=Quaternion.Euler(10,13*Sin(t),t*32);
        }
        void Arena(float dt,float t){
            duel.Advance(dt);Stadium(duel.Time);
            while(index<duel.events.Count){
                var hit=duel.events[index++];
                CheersHit(hit);
                signs[hit.side].last=hit;signs[hit.side].at=hit.when;
                if(dt-hit.when<.21f)Play(hit.charged||hit.ram?4:5);
            }
            for(int i=0;i<2;i++){
                var u=duel.units[i];
                float dir=i==0?1:-1;
                V pos=Place(u.pos),forward=ToScene(u.face),speed=ToScene(u.vel);
                float fade=u.hp<=0?1-E(dt-duel.EndTime,.04f,.77f):1;
                FightView(i,u,pos,t);
                PoseRunner(i,u,t,fade);ShowIntent(i,u,dt);Flair(i,u,dt);
                ShapeImpact(i,dt);
                float ratio=(float)u.hp/u.maximum;
                // Keep both bars on the near side of the arena. Scale
                // with depth to retain the same apparent width and anchor.
                const float plane=1.12f, scale=plane/2.75f;
                bars[i].localScale=new V(Max(.001f,ratio),1,1)*scale;
                bars[i].localPosition=new V(-dir*(1.35f-ratio*.53f)*scale,eyeY+.39f,plane);
                V nose=pos+forward*.365f;
                var s=duel.sparks[i];
                Scale(orbs[i],s.life>0 && !duel.Finished?(s.charged?1.79f:1.17f):0);
                if(s.life>0){orbs[i].localPosition=Place(s.pos);if(s.vel.LengthSquared()>.001f)orbs[i].localRotation=Quaternion.LookRotation(ToScene(s.vel));}
                // ShowIntent already supplies a directional, open-faced shield.
                Show(guards[i],false);
                Scale(charges[i],u.wind>0 && !duel.Finished?(u.Charged?1.64f:.72f+.49f*(1-u.wind/u.prep))*(1+.1f*Cos(39*t)):0);
                charges[i].localPosition=nose;charges[i].localRotation=Quaternion.Euler(0,0,240*t);
                bool fast=(u.trail>0 || u.dodge>0) && !duel.Finished;
                Scale(trails[i],fast?(u.dash>0?1.46f:1.04f):0);
                if(fast && speed.sqrMagnitude>.0001f){
                    trails[i].localPosition=pos;
                    trails[i].localRotation=Quaternion.LookRotation(speed);
                }
            }
            Show(beam,false);Show(shield,false);
            // Opening-film effects are never layered over real combat contacts.
            Show(nova,false);Show(shock,false);
            Crowd(dt);TrackReplay(dt);ReadDispatch();
            if(duel.Finished && dt-duel.EndTime>(duel.Headline>=32?1.64f:1.05f))State(Chapter.Result,t);
        }
        void Voyage(float t){
            Show(world,true);
            float dt=t-entered;
            if(welcome!=null && arrival && Step==Chapter.Hatch && dt<2.15f){
                Show(world,false);Show(beast,false);Show(garden,false);
                Show(keeper,false);Show(gate,false);Show(shield,false);
                foreach(var star in stars)Show(star,false);
                RevealFry(t);return;
            }
            if(welcome!=null)Show(welcome.rig,false);
            if(Step==Chapter.Hatch && dt>=1.5f){
                if(!Isolated && PlayerPrefs.HasKey(Slot)){arrival=false;State(Chapter.Resume,t);}
                else if(arrival)FirstMeal(t);
                else State(Chapter.Guide,t);
                dt=0;
            }
            if(Step==Chapter.Change && dt>=1.45f){FinishRound(t);dt=0;}
            bool fight=Step==Chapter.Fight;
            bool grow=Step==Chapter.Change || Step==Chapter.Hatch;
            Show(lab,!fight && Step!=Chapter.Hub);
            Show(garden,Step==Chapter.Hub || Step==Chapter.Result || Step==Chapter.Guide || Step==Chapter.Match || Step==Chapter.League);
            Show(forum,fight);
            if(fight){
                forum.localPosition=new V(0,eyeY-FloorDrop,CourtDepth);
                Show(beast,false);Show(rival,false);
                for(int k=0;k<2;k++){Show(spines[k],false);Show(morphs[k],false);Show(halos[k],false);}
            }
            lab.localPosition=new V(0,eyeY,0);
            // Keep the readout inside the front rim of the dais (z=1.15).
            records.localPosition=new V(0,eyeY-.565f,1.06f);
            records.localRotation=Quaternion.Euler(28,0,0);
            records.localScale=V.one*.87f;
            if(sky)sky.SetColor("_BaseColor",fight?new Color(.87f,.63f,.53f,1):new Color(.54f,.68f,.94f,1));
            Readout(fight);
            for(int i=0;i<buttons;i++){
                int sign=i==2?0:i==0?-1:1;
                PlaceCard(i,sign);
            }
            Scale(dais,fight?0:.81f);
            dais.localPosition=new V(0,eyeY-(fight?.72f:.47f),fight?3.12f:1.96f);
            dais.localRotation=Quaternion.Euler(90,t*14,0);
            float bloom=grow?Bell(dt,.1f,1.42f):0;
            for(int i=0;i<stars.Length;i++){
                float a=i*2.4f+1.73f*t;
                var r=.26f+.69f*bloom;
                stars[i].localPosition=new V(r*Cos(a),eyeY+r*Sin(a),1.81f+.29f*Cos(3*a));
                Scale(stars[i],Step==Chapter.Hub?0:.92f*bloom);
            }
            eyes.localScale=V.one;
            tail.localRotation=Quaternion.Euler(0,17*Sin(t*2),0);
            if(fight){Arena(dt,t);return;}
            Show(rival,false);Show(spines[1],false);Show(halos[1],false);Show(morphs[1],false);
            for(int i=0;i<2;i++){
                Show(orbs[i],false);Show(guards[i],false);Show(charges[i],false);Show(trails[i],false);
            }
            Show(shock,false);Show(beam,false);Show(shield,false);Show(nova,false);
            if(Step==Chapter.Hub){GardenFrame(t);return;}
            if(Step==Chapter.Result || Step==Chapter.Guide || Step==Chapter.Match || Step==Chapter.League){
                Showcase(t);return;
            }
            if(Step==Chapter.Course){SwimCourse(t,dt);return;}
            float birth=E(t-answered,.48f,1.21f);
            Swim(0,Step==Chapter.Match?enemy:friend,new V(.08f*Sin(t),eyeY+.06f*Sin(t*2),1.96f-.19f*bloom),
                birth*(.177f+.018f*Min(round,5)+.039f*bloom),Quaternion.Euler(7*Sin(t*2),Step==Chapter.Sculpt?t*44:-31+19*Sin(t*.89f),9*Sin(t*1.7f)),t);
        }
    }
}
