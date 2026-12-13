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
        readonly int[] labels=new int[2], samples=new int[2], vitality=new int[2];
        readonly int[][] sourceWeights={new[]{8,1,1},new[]{1,8,1},new[]{1,1,8}};
        readonly Random rng=new Random();
        Genome friend,enemy,best,imported;
        int round,trait,index,score,peak,duels;
        float entered,clock;
        TideDuel duel;
        const string Record="crest.record";
        void BindVoyage()
        {
            world=F("Voyage");
            title=world.Find("Title");dais=world.Find("Dais");rival=world.Find("Rival");
            finA=rival.Find("WingL");finB=rival.Find("WingR");
            lab=world.Find("Atrium");stadium=world.Find("Stadium");moon=world.Find("Moon");
            records=world.Find("Records");
            for(int i=0;i<2;i++){
                var model=i==0?F("Aster"):rival;
                mantle[i]=model.Find("Mantle");trains[i]=model.Find("Train");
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
                header=round<3?9+round:19;
                samples[0]=rng.Next(3);samples[1]=(samples[0]+1+rng.Next(2))%3;
                labels[0]=samples[0];labels[1]=samples[1];break;
            case Chapter.Change:header=12+trait;break;
            case Chapter.Match:
                header=15;
                labels[0]=(best==null || round%2==1)?3:5;
                labels[1]=(imported!=null && duels%2==0)?26:4;
                break;
            case Chapter.Fight:
                header=16;SetTrack(1);
                duel=new TideDuel(friend,enemy);index=0;
                vitality[0]=friend.hp;vitality[1]=enemy.hp;
                break;
            case Chapter.Result:
                SetTrack(0);duels++;
                header=duel.Victory?17:18;
                labels[0]=round>=9 || friend.lift+friend.shell+friend.pulse>=300?8:6;labels[1]=7;
                score=duel.Victory?Min(999,score+1):0;
                Play(duel.Victory?6:7);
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
                    for(int j=0;j<3;j++)Show(gem.GetChild(j),samples[i]==j);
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
                var weights=sourceWeights[samples[side]];
                friend.Adopt(new[]{a<100?weights[0]:0,b<100?weights[1]:0,c<100?weights[2]:0},rng);
                int x=friend.lift-a,y=friend.shell-b,z=friend.pulse-c;
                trait=x>=y && x>=z?0:y>=z?1:2;
                round++;Play(2);State(Chapter.Change,t);break;
            case Chapter.Match:
                int id=labels[side];
                enemy=id==26?imported:id==5?best:id==3?
                    new Genome{lift=10,shell=12,pulse=15}:new Genome{lift=47,shell=42,pulse=47};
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
        static V Lane(int i,float t,float y){
            float d=i==0?-1:1;
            return new V(d*(1.02f+.15f*Cos(t*2)),y+.26f*Sin(2.6f*t+i*3),2.95f+d*.49f*Sin(1.6f*t));
        }
        void Swim(int who,Genome gene,V pos,float size,float yaw,float bank,float t){
            var actor=who==0?beast:rival;
            Scale(actor,size);
            actor.localPosition=pos;
            actor.localRotation=Quaternion.Euler(7*Sin(t*2),yaw,bank);
            float spread=1+gene.lift*.006f;
            (who==0?wingL:finA).localScale=(who==0?wingR:finB).localScale=new V(spread,1,spread);
            mantle[who].localScale=new V(1+gene.shell*.0026f,1+gene.shell*.0026f,1);
            trains[who].localScale=new V(1+gene.pulse*.006f,1,1+gene.pulse*.009f);
            float flap=Sin(t*(3+gene.lift*.04f))*23;
            (who==0?wingL:finA).localRotation=Quaternion.Euler(0,0,flap);
            (who==0?wingR:finB).localRotation=Quaternion.Euler(0,0,-flap);
            var ring=halos[who];
            if(!ring.GetChild(gene.Dominant-1).gameObject.activeSelf)
                for(int k=0;k<3;k++)Show(ring.GetChild(k),k==gene.Dominant-1);
            Scale(ring,Max(gene.lift,Max(gene.shell,gene.pulse))>0?size*1.83f:0);
            ring.localPosition=pos+new V(0,0,size*.78f);
            ring.localRotation=Quaternion.Euler(10,13*Sin(t),t*46);
        }
        void Arena(float dt,float t){
            var list=duel.events;
            while(index<list.Count && dt>=list[index].when){
                var hit=list[index++];
                vitality[1-hit.side]=hit.remaining;
                Play(hit.charged?4:5);
            }
            var strike=list[Min(index,list.Count-1)];
            float before=strike.when-dt;
            float lunge=E(.61f-before,0,.61f)*(1-E(-before,0,.21f));
            var last=list[Max(0,index-1)];
            float age=dt-last.when;
            float splash=Bell(age,0,.42f);
            V target=Lane(1-last.side,last.when,eyeY);
            for(int i=0;i<2;i++){
                V pos=Lane(i,dt,eyeY);
                float dir=i==0?1:-1;
                float attack=i==strike.side?lunge:0;
                float recoil=last.side!=i?splash:0;
                pos.x+=dir*(attack*.61f-recoil*.27f);
                pos.y+=attack*.21f-recoil*.19f;
                float size=vitality[i]>0?.34f:.34f*(1-E(age,.09f,.72f));
                Swim(i,i==0?friend:enemy,pos,size,-dir*72,dir*(13+attack*48-recoil*36),t+i);
                float ratio=(float)vitality[i]/(i==0?friend.hp:enemy.hp);
                bars[i].localScale=new V(ratio,1,1);
                bars[i].localPosition=new V(-dir*(1.35f-ratio*.53f),eyeY+.73f,2.75f);
            }
            var from=Lane(strike.side,dt,eyeY);
            var diff=Lane(1-strike.side,dt,eyeY)-from;
            float travel=E(.38f-before,0,.38f);
            float width=strike.charged?.48f:.24f;
            Scale(beam,before>0 && before<.38f?1:0);
            beam.localScale=new V(width,width,Max(.001f,diff.magnitude*travel/7.8f));
            beam.localPosition=from+diff*.5f*travel;
            beam.localRotation=Quaternion.LookRotation(diff)*Quaternion.Euler(0,0,540*t);
            Scale(shield,last.blocked?.29f*splash:0);
            Scale(nova,(last.charged?.55f:.31f)*splash);
            shield.localPosition=nova.localPosition=target;
            Scale(shock,age>=0&&age<.42f?age*2.5f:0);
            shock.localPosition=target;
            if(index==list.Count && age>1.05f)State(Chapter.Result,t);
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
            title.localPosition=new V(0,eyeY+(fight?.71f:.46f),1.94f);
            title.localScale=V.one*1.14f;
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
            Show(rival,false);Show(halos[1],false);
            Show(shock,false);Show(beam,false);Show(shield,false);Show(nova,false);
            float birth=E(t-answered,.48f,1.21f);
            Swim(0,friend,new V(.08f*Sin(t),eyeY+.06f*Sin(t*2),1.96f-.19f*bloom),
                birth*(.177f+.018f*Min(round,5)+.039f*bloom),-31+19*Sin(t*.89f),9*Sin(t*1.7f),t);
        }
    }
}
