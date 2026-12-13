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
        public enum Chapter { Shell, Hatch, Feed, Change, Match, Fight, Result }
        public Chapter Step {get;private set;}
        public AudioClip[] music;
        Transform world,title,dais,rival,finA,finB,lab,stadium,moon,records;
        readonly Transform[] mantle=new Transform[2], trains=new Transform[2];
        readonly Transform[] options=new Transform[2], halos=new Transform[2], bars=new Transform[2];
        readonly int[] labels=new int[2], samples=new int[2];
        Transform profile,gauges;
        readonly Transform[] morphs=new Transform[2],orbs=new Transform[2],guards=new Transform[2],
            charges=new Transform[2],trails=new Transform[2];
        static readonly int[] sampleTags={0,1,2,28,29,30,19};
        readonly Random rng=new Random();
        Genome friend,enemy,best,imported;
        int round,trait,index,score,peak,duels;
        float entered,clock;
        TideDuel duel;
        const string Record="crest.record";
        void BindVoyage()
        {
            world=F("Voyage");profile=world.Find("Profile");gauges=world.Find("Traits");
            title=world.Find("Title");dais=world.Find("Dais");rival=world.Find("Rival");
            finA=rival.Find("WingL");finB=rival.Find("WingR");
            lab=world.Find("Atrium");stadium=world.Find("Stadium");moon=world.Find("Moon");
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
                best=ReadSnapshot(Convert.FromBase64String(PlayerPrefs.GetString(Record,"")));
                peak=best==null?0:PlayerPrefs.GetInt(Record+".score",0);
                var file=new FileInfo(Path.Combine(Application.persistentDataPath,"challenger.pt"));
                if(file.Exists && file.Length==32)imported=ReadSnapshot(File.ReadAllBytes(file.FullName));
            }catch(Exception ex){ Debug.LogWarning(ex.Message); }
        }
        void SetTrack(int id){
            source.Stop();source.clip=music[id];source.loop=true;source.volume=.74f;source.Play();
        }
        void Play(int id)=>source.PlayOneShot(music[id],.81f);
        static void Show(Transform obj,bool state){
            if(obj.gameObject.activeSelf!=state)obj.gameObject.SetActive(state);
        }
        static void Label(Transform parent,int tag){
            string key="Tag"+tag;
            foreach(Transform row in parent)Show(row,row.name==key);
        }
        void State(Chapter next,float t){
            entered=t;Step=next;
            bool offer=next==Chapter.Feed || next==Chapter.Match || next==Chapter.Result;
            int header=-1;
            switch(next){
            case Chapter.Hatch:
                BeginLab();SetTrack(0);break;
            case Chapter.Feed:
                header=round<3?9+round:9;
                samples[0]=round>=3 && enemy!=null?6:rng.Next(3);
                samples[1]=round==0?(samples[0]+1+rng.Next(2))%3:rng.Next(3,6);
                labels[0]=sampleTags[samples[0]];labels[1]=sampleTags[samples[1]];break;
            case Chapter.Change:header=12+trait;break;
            case Chapter.Match:
                header=15;
                labels[0]=(best==null || round%2==1)?3:5;
                labels[1]=(imported!=null && duels%2==0)?26:4;
                break;
            case Chapter.Fight:
                header=16;SetTrack(1);
                duel=new TideDuel(friend,enemy);index=0;
                Show(nova,false);Show(shock,false);
                break;
            case Chapter.Result:
                SetTrack(0);duels++;
                header=duel.Draw?31:duel.Victory?17:18;
                labels[0]=round>=9 || friend.lift+friend.shell+friend.pulse>=300?8:6;labels[1]=7;
                score=duel.Draw?score:duel.Victory?Min(999,score+1):0;
                Play(duel.Draw?3:duel.Victory?6:7);
                if(!preview && score>peak){
                    var bytes=friend.Pack();best=ReadSnapshot(bytes);peak=score;
                    PlayerPrefs.SetString(Record,Convert.ToBase64String(bytes));
                    PlayerPrefs.SetInt(Record+".score",score);PlayerPrefs.Save();
                    try{File.WriteAllBytes(Path.Combine(Application.persistentDataPath,"best.pt"),bytes);}
                    catch(Exception ex){Debug.LogWarning(ex.Message);}
                }
                break;
            }
            Label(title,header);
            Label(profile,friend.Pattern==6?27:20+friend.Pattern);
            Show(records,next==Chapter.Match || next==Chapter.Result);
            if(records.gameObject.activeSelf){
                for(int j=0;j<2;j++){
                    string digits=(j==0?score:peak).ToString("D3");
                    for(int k=0;k<3;k++){
                        var slot=records.Find("Slot"+j+k);
                        for(int m=0;m<10;m++)Show(slot.GetChild(m),digits[k]-'0'==m);
                    }
                }
            }
            for(int i=0;i<2;i++){
                Show(options[i],offer);
                if(offer){
                    Label(options[i],labels[i]);
                    var gem=options[i].Find("Sample");
                    Show(gem,next==Chapter.Feed);
                    int mask=samples[i]==6?enemy.Organs:samples[i]<3?1<<samples[i]:samples[i]==3?3:samples[i]==4?5:6;
                    for(int j=0;j<3;j++){
                        var jewel=gem.GetChild(j);
                        Show(jewel,(mask&(1<<j))!=0);
                        jewel.localPosition=new V(samples[i]<3?0:(j-1)*.079f,0,0);
                        jewel.localScale=V.one*(samples[i]<3?1:.73f);
                    }
                }
                Show(bars[i],next==Chapter.Fight);
            }
            Debug.Log($"[Crest] {next} / round {round} / streak {score} / peak {peak}");
        }
        public void Choose(int side,float t){
            if(side<0 || side>1 || t<TutorialAt || t-touched<.42f || (Step==Chapter.Shell && side!=0))return;
            switch(Step){
            case Chapter.Shell:
                touched=answered=t;State(Chapter.Hatch,t);source.PlayOneShot(wake);break;
            case Chapter.Feed:
                int a=friend.lift,b=friend.shell,c=friend.pulse;
                friend.Inherit(samples[side],enemy,rng);
                int x=friend.lift-a,y=friend.shell-b,z=friend.pulse-c;
                trait=x>=y && x>=z?0:y>=z?1:2;
                round++;Play(2);State(Chapter.Change,t);break;
            case Chapter.Match:
                int id=labels[side];
                enemy=id==26?imported:id==5?best:id==3?
                    new Genome{seed=315,lift=24,shell=8,pulse=13}:new Genome{seed=849,lift=47,shell=42,pulse=47};
                enemy.Express();State(Chapter.Fight,t);break;
            case Chapter.Result:
                if(side==1)State(Chapter.Fight,t);
                else{
                    if(labels[0]==8)BeginLab();
                    State(Chapter.Feed,t);
                }
                break;
            default:return;
            }
            touched=t;
        }
        static V ToScene(System.Numerics.Vector3 p)=>new V(p.X,p.Y,p.Z);
        V Place(System.Numerics.Vector3 p)=>new V(p.X,eyeY+p.Y,3.28f+p.Z);
        void Swim(int who,Genome gene,V pos,float size,Quaternion rotation,float t){
            var actor=who==0?beast:rival;
            Scale(actor,size);
            actor.localPosition=pos;
            actor.localRotation=rotation;
            float spread=.96f+gene.lift*.006f+.11f*gene.Allele(0);
            (who==0?wingL:finA).localScale=(who==0?wingR:finB).localScale=new V(spread,1,spread);
            mantle[who].localScale=new V(1+gene.shell*.0026f,1+gene.shell*.0026f,1);
            trains[who].localScale=new V(1+gene.pulse*.006f,1,1+gene.pulse*.007f);
            float flap=Sin(t*(3+gene.lift*.04f)+gene.Allele(4)*3)*23;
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
            duel.Advance(dt);
            while(index<duel.events.Count){
                var hit=duel.events[index++];
                if(dt-hit.when<.21f)Play(hit.charged||hit.ram?4:5);
            }
            for(int i=0;i<2;i++){
                var u=duel.units[i];
                float dir=i==0?1:-1;
                V pos=Place(u.pos),forward=ToScene(u.face),speed=ToScene(u.vel);
                float size=(.238f+.037f*u.gene.Allele(3))*(u.hp<=0?1-E(dt-duel.EndTime,.04f,.77f):1);
                float bank=Clamp(V.Dot(speed,V.Cross(forward,V.up))*-14,-42,42)+17*dir*Bell(u.impact,0,.29f);
                var rot=Quaternion.LookRotation(-forward,V.up)*Quaternion.Euler(0,0,bank);
                Swim(i,u.gene,pos,size,rot,t+i);
                float ratio=(float)u.hp/u.maximum;
                // Keep both bars on the near side of diving swimmers. Scale
                // with depth to retain the same apparent width and anchor.
                const float plane=1.12f, scale=plane/2.75f;
                bars[i].localScale=new V(Max(.001f,ratio),1,1)*scale;
                bars[i].localPosition=new V(-dir*(1.35f-ratio*.53f)*scale,eyeY+.39f,plane);
                V nose=pos+forward*(size*1.32f);
                var s=duel.sparks[i];
                Scale(orbs[i],s.life>0 && !duel.Finished?(s.charged?1.48f:.95f):0);
                if(s.life>0){orbs[i].localPosition=Place(s.pos);orbs[i].localRotation=Quaternion.LookRotation(ToScene(s.vel));}
                Scale(guards[i],u.guard>0 && !duel.Finished?.92f+.11f*Cos(21*t):0);
                guards[i].localPosition=nose;guards[i].localRotation=rot*Quaternion.Euler(0,0,87*t);
                Scale(charges[i],u.wind>0 && !duel.Finished?(u.Charged?1.46f:.76f)*(1+.1f*Cos(39*t)):0);
                charges[i].localPosition=nose;charges[i].localRotation=Quaternion.Euler(0,0,240*t);
                bool fast=(u.dash>0 || u.dodge>0) && !duel.Finished;
                Scale(trails[i],fast?.94f:0);
                if(fast && speed.sqrMagnitude>.0001f){
                    trails[i].localPosition=pos;
                    trails[i].localRotation=Quaternion.LookRotation(speed);
                }
            }
            Show(beam,false);Show(shield,false);
            if(index>0){
                var hit=duel.events[index-1];
                float age=dt-hit.when;
                Scale(nova,(hit.charged?.45f:hit.ram?.33f:.18f)*Bell(age,0,.32f));
                Scale(shock,age>0 && age<.39f?age*1.73f:0);
                shock.localPosition=nova.localPosition=Place(hit.point);
            }
            if(duel.Finished && dt-duel.EndTime>1.05f)State(Chapter.Result,t);
        }
        void Readout(bool fight){
            bool showBio=!fight && friend.Organs!=0;
            Show(profile,showBio);
            Show(gauges,showBio);
            title.localPosition=fight?new V(0,eyeY+.52f,1.12f):new V(showBio?-.292f:0,eyeY+.53f,1.94f);
            title.localScale=V.one*(fight?.543f:1.10f);
            if(!showBio)return;
            profile.localPosition=new V(.292f,eyeY+.53f,1.94f);
            profile.localScale=V.one*1.1f;
            for(int k=0;k<3;k++){
                var fill=gauges.GetChild(k*2);
                var rail=gauges.GetChild(k*2+1);
                rail.localPosition=new V((k-1)*.4f-.16f,eyeY+.355f,1.95f);
                rail.localScale=new V(.317f,.026f,.009f);
                fill.localPosition=rail.localPosition-V.forward*.009f;
                fill.localScale=new V(.00317f*Max(1,friend.Trait(k)),.023f,.01f);
            }
        }
        void Voyage(float t){
            Show(world,true);
            float dt=t-entered;
            if(Step==Chapter.Hatch && dt>=1.5f){State(Chapter.Feed,t);dt=0;}
            if(Step==Chapter.Change && dt>=1.45f){State(round>=3?Chapter.Match:Chapter.Feed,t);dt=0;}
            bool fight=Step==Chapter.Fight;
            bool grow=Step==Chapter.Change || Step==Chapter.Hatch;
            Show(lab,!fight);Show(stadium,fight);Show(moon,fight);
            lab.localPosition=stadium.localPosition=new V(0,eyeY,0);
            moon.localPosition=new V(0,eyeY+1.9f,11.4f);
            moon.localRotation=Quaternion.Euler(0,0,t*6);
            // Keep the readout inside the front rim of the dais (z=1.15).
            records.localPosition=new V(0,eyeY-.565f,1.06f);
            records.localRotation=Quaternion.Euler(28,0,0);
            records.localScale=V.one*.87f;
            if(sky)sky.SetColor("_BaseColor",fight?new Color(.46f,.19f,.36f,1):new Color(.54f,.68f,.94f,1));
            Readout(fight);
            for(int i=0;i<2;i++){
                options[i].localPosition=new V(i==0?-.135f:.135f,eyeY-.157f,.576f);
                options[i].localScale=V.one*.43f;
                options[i].localRotation=Quaternion.Euler(12,i==0?-9:9,0);
            }
            Scale(dais,fight?2.08f:.81f);
            dais.localPosition=new V(0,eyeY-(fight?.72f:.47f),fight?3.12f:1.96f);
            dais.localRotation=Quaternion.Euler(90,t*14,0);
            float bloom=grow?Bell(dt,.1f,1.42f):0;
            for(int i=0;i<stars.Length;i++){
                float a=i*2.4f+1.73f*t;
                var r=.26f+.69f*bloom;
                stars[i].localPosition=new V(r*Cos(a),eyeY+r*Sin(a),1.81f+.29f*Cos(3*a));
                Scale(stars[i],.92f*bloom);
            }
            eyes.localScale=V.one;
            tail.localRotation=Quaternion.Euler(0,17*Sin(t*2),0);
            if(fight){Arena(dt,t);return;}
            Show(rival,false);Show(halos[1],false);Show(morphs[1],false);
            for(int i=0;i<2;i++){
                Show(orbs[i],false);Show(guards[i],false);Show(charges[i],false);Show(trails[i],false);
            }
            Show(shock,false);Show(beam,false);Show(shield,false);Show(nova,false);
            float birth=E(t-answered,.48f,1.21f);
            Swim(0,friend,new V(.08f*Sin(t),eyeY+.06f*Sin(t*2),1.96f-.19f*bloom),
                birth*(.177f+.018f*Min(round,5)+.039f*bloom),Quaternion.Euler(7*Sin(t*2),-31+19*Sin(t*.89f),9*Sin(t*1.7f)),t);
        }
    }
}
