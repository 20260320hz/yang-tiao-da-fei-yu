using System;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using ByteDance.PICO.SpatialAdapter;
using Touch=UnityEngine.InputSystem.EnhancedTouch.Touch;
using Phase=UnityEngine.InputSystem.TouchPhase;
using static UnityEngine.Mathf;

namespace Luma
{
    public sealed class ReefGame:MonoBehaviour
    {
        public enum Act { Prologue, Egg, Grow, Change, Choose, Fight, Result }
        public Act Stage {get; private set;}
        public AudioClip[] sounds;
        AudioSource speaker;
        readonly System.Random rng = new System.Random();
        static readonly int[][] sources={new[]{8,1,1},new[]{1,8,1},new[]{1,1,8}};
        static readonly string[] traits={"Lift","Shell","Pulse"};
        Genome us, them, best;
        int left,right,round,lastTrait,bestScore,score,streak;
        float since,clock,ourHp,theirHp,nextUs,nextThem,castAt,swingA,swingB,flash,guard;
        bool used,hard,won;
        Transform egg,friend,rival,wall,header,cardA,cardB,stats,sky,dock,meters,boom,orb;
        Transform[] dust,slots;

        string record;
        void Awake()
        {
            speaker=GetComponent<AudioSource>();
            egg=F("Seed");friend=F("Mira");rival=F("Echo");wall=F("Barrier");
            header=F("Header");cardA=F("Left");cardB=F("Right");stats=F("Score");
            sky=F("Dial");dock=F("Dock");meters=F("Vitals");boom=F("Ripples");orb=F("Core");
            dust=Children(F("Stars"));slots=Children(F("Sequence"));
            record=Path.Combine(Application.persistentDataPath,"reef-best.pt");
            Load();
            NewCycle();
        }
        Transform F(string s)=>transform.Find(s);
        static Transform[] Children(Transform t) {
            var v=new Transform[t.childCount];
            for(int i=0;i<v.Length;i++) v[i]=t.GetChild(i);
            return v;
        }
        void Load()
        {
            bestScore=PlayerPrefs.GetInt("reef.score",0);
            try {
                string b=PlayerPrefs.GetString("reef.snapshot","");
                if(!Genome.TryRead(Convert.FromBase64String(b),out best))bestScore=0;
                string path=Path.Combine(Application.persistentDataPath,"challenger.pt");
                if(File.Exists(path) && Genome.Supported(new FileInfo(path).Length) && Genome.TryRead(File.ReadAllBytes(path),out var custom))
                    imported=custom;
            } catch(Exception e){Debug.LogWarning(e.Message);}
        }
        Genome imported;
        void SaveBest()
        {
            if(score<=bestScore)return;
            var bytes=us.Pack();
            if(!Genome.TryRead(bytes,out best))return;
            bestScore=score;
            PlayerPrefs.SetInt("reef.score",score);
            PlayerPrefs.SetString("reef.snapshot",Convert.ToBase64String(bytes));
            PlayerPrefs.Save();
            try{File.WriteAllBytes(record,bytes);}catch(IOException ex){Debug.LogWarning(ex.Message);}
        }
        void OnEnable()=>EnhancedTouchSupport.Enable();
        void OnDisable()=>EnhancedTouchSupport.Disable();
        void Sound(int id){if(speaker && id<sounds.Length)speaker.PlayOneShot(sounds[id],.7f);}
        static void Show(Transform obj,bool on){ if(obj.gameObject.activeSelf!=on)obj.gameObject.SetActive(on); }
        static void Select(Transform group,int id)
        {
            for(int i=0;i<group.childCount;i++)Show(group.GetChild(i),id==i);
        }
        static void Size(Transform obj,float scale)=>obj.localScale=Vector3.one*Max(.0001f,scale);
        void Header(int n)=>Select(header,n);
        void Cards(int a,int b)
        {
            Select(cardA,a);Select(cardB,b);
            Show(cardA,a>=0);Show(cardB,b>=0);
        }
        void Number(string name,int number)
        {
            for(int i=3;i>=0;i--){
                var t=stats.Find(name+i);
                Select(t,number%10);number/=10;
            }
        }
        void State(Act next)
        {
            Stage=next;since=Time.time;
            Debug.Log("[Reef] "+next+" round="+round+" score="+score);
        }
        void NewCycle()
        {
            us=new Genome{seed=(uint)rng.Next()};us.Express();
            round=0;score=0;streak=0;
            Show(egg,true);Show(friend,false);Show(rival,false);Show(meters,false);
            Show(wall,true);Show(boom,false);Show(stats,false);Show(orb,false);
            foreach(var t in slots)Show(t,false);
            Cards(-1,-1);Header(15);
            State(Act.Prologue);Sound(6);
        }
        void Options()
        {
            left=rng.Next(3);right=(left+1+rng.Next(2))%3;
            Header(round+1);Cards(left,right);State(Act.Grow);
        }
        void RenderPet(Transform pet,Genome g)
        {
            Select(pet.Find("Skin"),g.color);
            Show(pet.Find("Armor"),g.shell>0);
            Show(pet.Find("Crown"),g.pulse>0);
            Show(pet.Find("Wings"),g.lift>0);
            Size(pet.Find("Wings"),.76f+g.lift*.006f);
            Size(pet.Find("Crown"),.87f+g.pulse*.003f);
            pet.Find("Tail").localScale=new Vector3(1,.8f+.08f*(g.seed%6),1);
            pet.Find("Feelers").localEulerAngles=new Vector3(0,0,(int)(g.seed%21)-10);
        }
        void Grow(int choice)
        {
            int[] previous={us.lift,us.shell,us.pulse};
            us.Adopt(sources[choice],rng);
            lastTrait=us.lift-previous[0]>10 ? 0 : us.shell-previous[1]>10 ? 1 : 2;
            var slot=slots[round++];Show(slot,true);Select(slot,lastTrait);
            Debug.Log("[Reef] inherited "+traits[lastTrait]+" "+us.lift+"/"+us.shell+"/"+us.pulse);
            RenderPet(friend,us);
            Header(9+lastTrait);Cards(-1,-1);
            State(Act.Change);Sound(1);Burst(Vector3.zero);
        }
        void Opponents()
        {
            Header(4);Cards(3,imported!=null?17:best!=null?5:4);
            Show(meters,false);Show(rival,false);Show(stats,false);
            State(Act.Choose);
        }
        void Duel(bool second)
        {
            hard=second;
            them=second?(imported??best):null;
            if(them==null) {
                them=new Genome{seed=55,lift=second?30:12,shell=second?44:10,pulse=second?36:15};
                them.Express();
                if(!second)them.color=1;
            }
            them=ReadBack(them);
            ourHp=us.hp;theirHp=them.hp;
            used=false;nextUs=2.1f;nextThem=3.6f;castAt=-100;guard=0;
            swingA=swingB=-100;clock=0;
            Show(rival,true);RenderPet(rival,them);Show(meters,true);
            Show(stats,false);
            foreach(var t in slots)Show(t,false);
            int ability=us.skill==0?8:us.skill==1?6:7;
            Cards(ability,ability);Header(5);
            State(Act.Fight);Sound(3);
        }
        static Genome ReadBack(Genome g)
        {
            if(!Genome.TryRead(g.Pack(),out var copy))throw new InvalidDataException();
            return copy;
        }
        void Cast()
        {
            if(used)return;
            used=true;castAt=clock;
            bool counter=nextThem-clock<=1.45f;
            float mult=counter?1.85f:1;
            if(us.skill==1)guard=them.power*mult;
            theirHp-=us.power*mult*(us.skill==1?.9f:1.65f);
            if(us.skill==0)nextUs=clock+.15f;
            swingA=clock;
            Header(us.skill==1?13:14);Cards(11,11);
            Sound(3);Burst(new Vector3(.18f,.03f,-.04f));
            Debug.Log("[Reef] skill counter="+counter);
        }
        void EndBattle()
        {
            won=theirHp<=0;
            streak=won?streak+1:0;
            score=won?Mathf.Min(9999,500+(hard?250:0)+RoundToInt(ourHp/us.hp*200)+streak*10):0;
            if(won)SaveBest();
            Show(rival,false);Show(meters,false);Show(orb,false);
            Show(stats,true);Number("Run",score);Number("Peak",bestScore);
            Header(won?7:8);Cards(9,10);
            State(Act.Result);Sound(won?4:5);Burst(Vector3.zero);
        }
        void Battle(float dt)
        {
            clock+=dt;
            if(clock>=nextUs && theirHp>0){
                swingA=clock;theirHp-=us.power;
                nextUs=clock+4.8f*100/us.speed;Sound(2);
            }
            if(clock>=nextThem && theirHp>0){
                swingB=clock;
                ourHp-=Max(0,them.power-guard);guard=Max(0,guard-them.power);
                nextThem=clock+5.1f*100/them.speed;Sound(2);
            }
            var a=meters.GetChild(0);var b=meters.GetChild(1);
            a.localScale=new Vector3(Max(.001f,ourHp/us.hp),1,1);
            b.localScale=new Vector3(Max(.001f,theirHp/them.hp),1,1);
            if(ourHp<=0 || theirHp<=0){EndBattle();return;}
            bool danger=nextThem-clock<=1.45f;
            if(!used && danger!=orb.gameObject.activeSelf){
                Show(orb,danger);Header(danger?6:5);
            }
            if(used && clock-castAt>1.6f && castAt>=0){Show(orb,false);Header(12);castAt=-100;}
            orb.localPosition=new Vector3(.15f,.18f,-.08f);
            Size(orb,1+.22f*Sin(Time.time*14));
        }
        public void Choose(int key)
        {
            if(Time.time-since<.18f)return;
            if(Stage==Act.Egg){
                Show(egg,false);Show(friend,true);RenderPet(friend,us);Sound(0);Burst(Vector3.zero);
                Options();return;
            }
            if(key<0)return;
            switch(Stage){
                case Act.Grow:Grow(key==0?left:right);break;
                case Act.Choose:Duel(key==1);break;
                case Act.Fight:Cast();break;
                case Act.Result:if(key==0)Opponents();else NewCycle();break;
            }
        }
        void Target(GameObject target)
        {
            if(!target || !target.transform.IsChildOf(transform))return;
            Transform t=target.transform;
            int key=t.IsChildOf(cardA)?0:t.IsChildOf(cardB)?1:-1;
            if(Stage==Act.Egg && !t.IsChildOf(egg))return;
            Choose(key);
        }
        void InputFrame()
        {
            foreach(var touch in Touch.activeTouches){
                var iv=SpatialInputSupport.GetInputState(touch);
                if(iv.phase==Phase.Began && (iv.type==InteractionType.Pinch || iv.type==InteractionType.IndirectPinch || iv.type==InteractionType.Touch)){
                    Target(iv.targetObject);return;
                }
            }
#if UNITY_EDITOR
            var m=Mouse.current;
            if(m!=null && m.leftButton.wasPressedThisFrame && Camera.main &&
                Physics.Raycast(Camera.main.ScreenPointToRay(m.position.ReadValue()),out var hit))Target(hit.collider.gameObject);
            var k=Keyboard.current;
            if(k!=null){
                if(k.digit1Key.wasPressedThisFrame)Choose(0);
                if(k.digit2Key.wasPressedThisFrame)Choose(1);
                if(k.spaceKey.wasPressedThisFrame)Choose(Stage==Act.Fight?0:-1);
            }
#endif
        }
        void Burst(Vector3 v){flash=Time.time;boom.localPosition=v;Show(boom,true);}
        void FloatPet(Transform pet,float x,float y,float size,float t,float angle)
        {
            pet.localPosition=new Vector3(x,y+.013f*Sin(t*2.6f),-.018f);
            Size(pet,size);
            pet.localRotation=Quaternion.Euler(4*Cos(t*1.9f),angle+8*Sin(t*1.12f),4*Sin(t*1.8f));
            pet.Find("Tail").localRotation=Quaternion.Euler(9*Sin(3*t),0,11*Sin(t*2.7f));
            pet.Find("Eyes").localScale=new Vector3(1,1-.94f*Pow(Max(0,Cos(t*1.45f)),180),1);
            pet.Find("Crown").localRotation=Quaternion.Euler(0,t*45,0);
            pet.Find("FinL").localRotation=Quaternion.Euler(0,0,17*Sin(t*4));
            pet.Find("FinR").localRotation=Quaternion.Euler(0,0,-17*Sin(t*4));
        }
        void Update()
        {
            InputFrame();
            float time=Time.time, age=time-since;
            if(Stage==Act.Prologue){
                float k=SmoothStep(0,1,age/2.45f);
                Size(wall,1.1f*(1-k));
                Size(egg,.05f+k);
                if(age>=2.45f){Show(wall,false);State(Act.Egg);Header(0);Sound(6);}
            }
            if(Stage==Act.Egg || Stage==Act.Prologue){
                egg.localPosition=new Vector3(0,.028f+.012f*Sin(time*2),-.03f);
                egg.localRotation=Quaternion.Euler(0,Sin(time*1.2f)*19,Sin(time*1.6f)*5);
                if(Stage==Act.Egg)Size(egg,1+.04f*Sin(time*3.3f));
            }
            if(Stage==Act.Change && age>1.65f){if(round==3)Opponents();else Options();}
            if(Stage==Act.Fight)Battle(Time.deltaTime);
            if(Stage==Act.Fight){
                float da=Sin(PI*Clamp01((clock-swingA)/.65f)),db=Sin(PI*Clamp01((clock-swingB)/.65f));
                FloatPet(friend,-.19f+.16f*da,.018f+.04f*da,.72f,time,-39);
                FloatPet(rival,.19f-.16f*db,.018f+.04f*db,.72f,time+1,39);
            }else if(friend.gameObject.activeSelf){
                float k=Stage==Act.Change?1+.13f*Sin(PI*Clamp01(age/1.65f)):1;
                FloatPet(friend,0,Stage==Act.Result?.06f:.04f,k,time,0);
            }
            sky.localRotation=Quaternion.Euler(0,0,time*4);
            if(boom.gameObject.activeSelf){float u=(time-flash)/.53f;Size(boom,u);if(u>=1)Show(boom,false);}
            for(int i=0;i<dust.Length;i++){
                float a=i*2.4f+time*(.2f+.01f*i);
                dust[i].localPosition=new Vector3(.333f*Cos(a),.03f+.213f*Sin(a),.04f*Sin(a*3));
                Size(dust[i],.7f+.5f*Sin(time*3+i));
            }
        }
    }
}
