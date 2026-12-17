using System;
using System.Collections.Generic;
using V=System.Numerics.Vector3;
using static System.MathF;

namespace Luma
{
    // Arena coordinates in metres relative to the ring centre. Both brains read
    // the same positions, both integrate, then both impacts are resolved.
    public sealed partial class TideDuel : IDisposable
    {
        public const int Hz=60;
        const float Tick=1f/Hz;
        public enum Intent { Hunt, Bank, Evade, Guard, Windup, Rush, Recover }
        public sealed class Swimmer
        {
            public Genome gene;
            public Anatomy anatomy;
            public readonly LifePlan plan;
            // Unspent growth can be spent in the ring. Budget falls as actual
            // memories or trained stats rise; rewinding a grown pet never refunds it.
            public readonly float potential;
            public float shellTumble,resonating;
            public int rebounds;
            // The unhatched shell can hold exactly one impact. An older
            // companion wearing its baby shape cannot regain this defence.
            public int spring,storedHits,spentHits;
            public readonly bool unhatched;
            public int caughtBy=-1,repeats,covers;
            // An independent healthy head can watch the flank while another
            // is committed to an attack. The advantage disappears under strain.
            public float Lookouts {
                get {
                    if(!plan.expressed || anatomy.heads<2)return 0;
                    float v=0;
                    for(int j=0;j<anatomy.heads;j++)if(j!=activeHead)v+=anatomy.Head(j).Output;
                    return v;
                }
            }
            public int activeHead,tiredTicks,partHits;
            public float stamina=100,flap,wingRest,recoverDelay,spent;
            public bool Spend(float cost){
                if(stamina<cost)return false;
                stamina-=cost;spent+=cost;recoverDelay=.24f;return true;
            }
            public bool BeginFlap(){
                if(anatomy.wings==0 || !grounded || wingRest>0 || stamina<29 || !Spend(5))return false;
                flap=.42f;wingRest=3.35f;anatomy.launches++;return true;
            }
            public void Regrow(Anatomy replacement){
                if(!grounded || wind>0 || dash>0 || flap>0)throw new InvalidOperationException("Regrow while resting");
                anatomy=replacement;activeHead=0;
            }
            public bool grounded=true;
            public float Build=>Math.Clamp((gene.shell-gene.lift)*.012f+gene.Allele(23)*1.2f-.6f+gene.width/255f-.5f,-1,1);
            public float Length=>.85f+.3f*gene.length/255-.06f*Build;
            public float Width=>.83f+.32f*gene.width/255+.16f*Build;
            public float Height=>.343f-.058f*Build+plan.stature;
            public float HeadScale=>(.93f+gene.width*.00055f+.11f*Build)*(plan.expressed?plan.faceScale:1);
            public float Mass=>.87f+.0041f*gene.shell+.00081f*gene.width+.13f*Build+.022f*plan.arms+.016f*gene.RelicCount+(gene.Pact(3)?.15f:0)+(gene.anomaly==4?.15f:gene.anomaly==5?-.09f:0);
            public Random brain;
            public int rethink,plans,rangedReady;
            // A learned habit biases only decisions. Cooldowns, cost and contact stay authoritative.
            public float disposition;
            public float Bias=>disposition+gene.Boldness-.24f*Build+((gene.gifts&4)!=0?.16f:0)-((gene.gifts&16)!=0?.13f:0);
            public float Roll()=>(float)brain.NextDouble();
            public float prep,strokeAge,span,force,mute;
            public V shift,stroke;
            public V pos,vel,face,previous,heading,slip;
            public Intent intent;
            public float guard,dodge,dash,wind,rest,attack,defence,impact,flash,energy,orbit;
            public bool crossedBelow,ramming,contact,echo,heavy,direct;
            public int choice,last=-1,impactSkill,counters,drought;
            public readonly int[] ready=new int[8],deck;
            public V origin,end,point,decoy;
            public float beam,chill,fracture,mark,momentum,wake,stagger,advantage,resisted,trail,react,explode;
            public Form kind=>TideArts.Shape(choice);
            public Mark State=>TideArts.Nature(gene) |
                (guard>0?Mark.Guard:0)|(dodge>0?Mark.Slip:0)|(wind>0?Mark.Focus:0)|
                (rest>0?Mark.Recovering:0)|(chill>0?Mark.Slow:0)|(mark>0?Mark.Tagged:0)|
                (fracture>0?Mark.Exposed:0)|(dash>0?Mark.Pursuit:0);
            public readonly int maximum;
            public int hp,shots,evades,blocks,misses,damage,ramCount,sweeps;
            public Habit reading;
            // Story rematches only. Read an actual frontal impact and spend
            // stamina. A stored counter still needs a fresh clean melee hit.
            public int learnedForms,parriesLeft,parries;
            internal bool CatchKnown(Form attack,V from){
                if(parriesLeft==0 || (learnedForms&(1<<(int)attack))==0 ||
                   V.Dot(face,from)<=.1f || !Spend(4))return false;
                parriesLeft--;parries++;resonating=.52f;
                if(spring==0){spring=7;storedHits++;}
                return true;
            }
            public bool Charged=>energy>=.999f || echo;
            public Swimmer(Genome g,int side,int seed=0){
                brain=new Random(unchecked(seed*397 ^ (int)g.seed ^ (side==0?35171:801317)));
                gene=g;plan=new LifePlan(g);deck=TideArts.Learn(g);
                if(g.origin!=0)disposition=g.life.nature(g) switch{
                    0=>-.16f,1=>-.055f,2=>.26f,3=>.13f,4=>-.24f,_=>.18f
                };
                unhatched=g.origin!=0 && !g.Ash && g.Age==0 && g.Mass==0;
                potential=g.origin==0?0:Math.Clamp(1-Max(g.Age/6f,g.Mass/114f),0,.848f);
                maximum=hp=169+(g.hp-92)*2/5+g.lift/5+(int)Round(18*potential)+(g.primary==5?12:g.HasRelic(5)?9:0)+(g.anomaly==4?18:g.anomaly==5?-9:0)+(g.Pact(3)?12:0);
                pos=new V((side==0?-1:1)*1.17f,0,side==0?-.31f:.31f);
                previous=pos;face=Unit(-pos);anatomy=Anatomy.Express(this);
                orbit=g.Allele(4)<.5f?-1:1;
                attack=.3f+.38f*g.Allele(7)+Roll()*.51f;
                if(Roll()<.35f)orbit*=-1;
                if(g.Pact(2))attack+=.21f;
                rangedReady=(int)(Hz*(.37f+1.63f*g.Allele(27)));
                energy=Min(1,.12f+g.pulse*.003f+((g.gifts&8)!=0?.37f:0)+potential*.44f);
                if((g.gifts&16)!=0)guard=.9f;
            }
        }
        public sealed class Spark {
            public V pos,vel;public bool charged,passedUnder;
            public float life,age;public int skill;public Form form=>TideArts.Shape(skill);
        }
        public struct Blow {
            public int side,damage,remaining,skill,counter;
            public bool charged,blocked,ram;
            public float when,impulse;
            public V point;
        }
        public readonly Swimmer[] units;
        public readonly Spark[] sparks={new Spark(),new Spark()};
        public readonly List<Blow> events=new List<Blow>(48);
        public bool Finished {get;private set;}
        public float EndTime {get;private set;}
        public bool Victory {get;private set;}
        public bool Draw {get;private set;}
        public int Frames {get;private set;}
        public int ConcurrentTicks {get;private set;}
        public float Time=>Frames*Tick;
        PhysXArena arena;
        public void Dispose(){arena?.Dispose();arena=null;}
        public TideDuel(Genome a,Genome b,int seed=0,int venue=0){
            climate=venue;
            if(a==null || b==null || a.hp<=0 || b.hp<=0)throw new ArgumentException("Express both opponents");
            units=new[]{new Swimmer(a,0,seed),new Swimmer(b,1,seed)};
        }
        static V Unit(V v)=>v/Max(v.Length(),.0001f);
        static float Clamp(float k,float cap)=>Min(cap,Max(-cap,k));
        public void Advance(float elapsed){
            int frame=(int)Math.Floor((double)elapsed*Hz+.0001);
            while(!Finished && Frames<frame)Step();
        }
        void Step(){
            if(Frames==0)arena=new PhysXArena(units);
            Frames++;
            // Independent timers. No precomputed hits or alternation.
            UpdateTimers(0);UpdateTimers(1);
            Plan(0);Plan(1);
            Move(0);Move(1);
            var a=units[0];var b=units[1];
            if((a.dash>0 || sparks[0].life>0) && (b.dash>0 || sparks[1].life>0))ConcurrentTicks++;
            Aim(0);Aim(1);
            ContactStep();
            Observe(0);Observe(1);
            Resolve(0);Resolve(1);
            if(a.hp<=0 || b.hp<=0 || Frames>=Hz*32){
                Finished=true;EndTime=Time;
                long delta=(long)a.hp*b.maximum-(long)b.hp*a.maximum;
                Victory=delta>0;Draw=delta==0;
                Call(Victory?0:1,Draw?Cue.Draw:a.hp==0 || b.hp==0?Cue.Win:Cue.Points,10);
                Dispose();
            }
        }
        void UpdateTimers(int i){
            var me=units[i];
            me.recoverDelay-=Tick;
            me.wingRest-=Tick*(me.gene.primary==7?1.46f:me.gene.HasRelic(7)?1.32f:1);
            if(me.gene.HasRelic(1) || me.gene.anomaly==1)me.defence-=(me.gene.primary==1?.21f:.14f)*Tick;
            if(me.gene.HasRelic(8) || me.gene.anomaly==3)me.attack-=(me.gene.primary==8?.125f:.08f)*Tick;
            if(me.gene.Pact(1)){
                me.defence+=Tick*.16f;
                if(me.stamina<100)me.stamina=Min(100,me.stamina+Tick*6);
            }
            if(me.gene.Pact(2) && me.hp*2<me.maximum)me.attack-=Tick*.25f;
            if(me.gene.Pact(4))me.defence-=Tick*.22f;
            if(me.gene.Combo==3 && me.rest>0)me.stamina=Min(100,me.stamina+Tick*13);
            me.resonating-=Tick;
            if(me.flap>0){
                me.flap-=Tick;
                if(me.pos.Y>.43f || me.vel.Y>2.9f || !me.Spend((19+me.anatomy.wings*5)*Tick))me.flap=0;
                else if(me.flap>0)me.anatomy.flaps++;
            }
            if(me.stamina<14)me.tiredTicks++;
            if(me.recoverDelay<=0 && me.wind<=0 && me.dodge<=0 && me.dash<=0 && me.guard<=0 && me.grounded)
                me.stamina=Min(100,me.stamina+Tick*((me.stamina<21?23:15)+(me.gene.primary==6?3:me.gene.HasRelic(6)?2:0)+(me.gene.anomaly==5?4:0)-(me.gene.anomaly==3?2:0)));
            me.mute-=Tick;me.attack-=Tick;me.defence-=Tick;me.guard-=Tick;me.impact-=Tick;
            me.dodge-=Tick;me.rest-=Tick;me.flash-=Tick;me.chill-=Tick;me.mark-=Tick;
            me.fracture-=Tick;me.momentum-=Tick;me.wake-=Tick;me.stagger-=Tick;me.advantage-=Tick;me.resisted-=Tick;
            me.trail-=Tick;me.beam-=Tick;me.react-=Tick;me.explode-=Tick;
            if(me.dash>0 && (me.dash-=Tick)<=0){
                if(!me.contact){
                    Miss(me);
                    if(me.crossedBelow)Call(1-i,Cue.FlyBy,8);
                }
                me.rest=.23f;me.orbit*=-1;
            }
            // Track through the loading stroke. Commit before release so a
            // late dodge still works even when the caster is moving too.
            if(me.wind>.225f && me.kind==Form.Ray){
                var target=units[1-i];
                V separation=target.pos-me.pos;
                V relative=target.vel-me.vel;
                me.heading=Unit(separation+relative*(Min(.28f,me.wind)*.78f));
            }
            if(me.wind>0 && (me.wind-=Tick)<=0)Strike(i);
        }
        static void Miss(Swimmer u){u.misses++;u.drought++;u.orbit*=-1;}
        // Rank legal moves. Only use observed patterns. Never read the opponent's
        // future input, hidden choice, random seed or cooldowns.

        static int PickMove(Swimmer a,Swimmer b,float dist,int frame){
            float best=float.NegativeInfinity;
            int choice=-1;
            var profile=b.State;
            bool fleeing=V.Dot(b.vel,Unit(b.pos-a.pos))>.32f;
            bool close=dist<1.32f;
            foreach(int id in a.deck){
                int k=TideArts.Family(id);
                if((!a.grounded && k==1) || a.stamina<TideArts.Cost(id) || a.ready[k]>frame || (k==7 && !a.Charged))continue;
                var form=(Form)k;
                if(form==Form.Rush && (dist>1.64f || b.pos.Y>.32f) || form==Form.Fan && dist>1.28f)continue;
                if(!TideArts.IsMelee(id)){
                    if(frame<a.rangedReady || dist<1.12f)continue;
                    // Keep a defence reserve except for a potential finishing blow.
                    if(a.stamina<TideArts.Cost(id)+6 && b.hp>28)continue;
                }
                if(form==Form.Mine && (close || fleeing || dist>2.85f))continue;
                Tone tone=(Tone)(id%6);
                float score=2.6f-Abs(dist-TideArts.Reach[k])*.81f+
                    TideArts.Counter(tone,profile)*1.14f+
                    Min(1,TideArts.Affinity(a.gene,id%6)*.008f)+.26f*a.gene.Allele(30+id);
                score+=HabitScore(a,form,tone,dist,frame);
                if(TideArts.Family(a.last)==k && a.last>=0)score-=1.15f;
                if(a.last>=0 && a.last%6==id%6)score-=.39f;
                switch(form){
                    case Form.Rush: score+=1.18f+a.Bias+.18f*(a.anatomy.SupportPower-1)+(b.wind>0?.58f:0);break;
                    case Form.Fan: score+=1.48f;score+=(b.dash>0 || a.hp*2<a.maximum)?1.35f:.53f;break;
                    case Form.Seek:score+=a.drought*.98f+Min(1,b.evades*.26f)+(fleeing?.48f:0);break;
                    case Form.Ray:score+=b.guard>0 || b.wind>0 || b.chill>0?1.12f:-.14f;break;
                    case Form.Curve:score+=b.blocks*.18f+(fleeing?.65f:.1f);break;
                    case Form.Mine:score+=Min(1.2f,b.ramCount*.4f)+(b.dash>0?.8f:.28f);break;
                    case Form.Bloom:score+=2.8f;break;
                    case Form.Dart:score+=b.hp<16?1.7f:.04f;break;
                }
                if(!TideArts.IsMelee(id) && (dist>1.48f || b.dash>0 || !a.grounded))
                    score+=1.3f-.63f*a.Bias;
                if(tone==Tone.Stone)score+=Min(.75f,b.blocks*.16f);
                if(tone==Tone.Frost && b.chill>0)score-=.9f;
                if(tone==Tone.Echo && b.mark>0)score-=.7f;
                if(tone==Tone.Flare && b.mark>0)score+=.65f;
                if(tone==Tone.Shade && b.Charged)score+=.6f;
                switch(TideArts.Cast(id)){
                    case TideArts.Rhythm.Riposte: if(b.wind>0)score+=.73f;break;
                    case TideArts.Rhythm.Quick: if(b.hp<25 || a.hp<25)score+=.61f;break;
                    case TideArts.Rhythm.Hold: if(b.rest>0)score+=.43f;break;
                    case TideArts.Rhythm.Overdrive: if(b.guard>0)score-=.61f;break;
                }
                if(TideArts.Effect(id)==TideArts.Finish.Draw && a.gene.Boldness>.5f && dist>1.8f)score+=.32f;
                score+=a.Roll()*.4f;
                if(score>best){best=score;choice=id;}
            }
            return choice;
        }
        void Plan(int i){
            var me=units[i];var other=units[1-i];var g=me.gene;
            if(Frames<me.rethink)return;
            me.rethink=Frames+3+(int)(me.Roll()*6+2*(1-g.Allele(14)))-Math.Min(2,(int)Round(me.Lookouts));
            me.plans++;
            if((!me.grounded && me.flap<=0) || me.stagger>0 || me.dash>0 || me.wind>0 || me.dodge>0 || me.guard>0 || me.rest>0)return;
            V dir=other.pos-me.pos;
            float dist=dir.Length();
            V toward=Unit(dir);
            var shot=sparks[1-i];
            V delta=me.pos-shot.pos;
            V relative=shot.vel-me.vel;
            float eta=V.Dot(delta,relative)/Max(.001f,relative.LengthSquared());
            V near=delta-relative*eta;
            if(shot.life>0)near.Y+=StrokeRecipe.For(shot.skill).gravity*eta*eta*.5f;
            bool threat=shot.life>0 && (shot.form==Form.Mine ? delta.LengthSquared()<.64f :
                eta>0 && eta<.22f+g.lift*.0005f && near.LengthSquared()<.26f);
            bool rush=other.dash>0 && dist<1.87f && V.Dot(other.heading,-toward)>.52f;
            bool sweeping=other.wind>0 && other.kind==Form.Fan;
            bool sweep=sweeping && other.wind<.19f+.019f*me.Lookouts && dist<1.22f;
            // React to a repeated visible tell, not to a move which hasn't started.
            if(me.plan.expressed && me.repeats>=2 && !rush && other.wind>0 && other.wind<.207f &&
                other.kind==Form.Rush && me.caughtBy==(int)Form.Rush && dist<1.64f && me.Roll()<.54f){
                rush=true;me.repeats=0;me.covers++;
            }
            bool line=other.wind>0 && other.kind==Form.Ray && other.wind<.244f &&
                V.Dot(other.heading,-toward)>.88f;
            // A light build can exploit a visible wind-up; a loaded body keeps its footing.
            if(me.grounded && me.defence<=0 && me.stamina>38 && me.wingRest<=0 &&
               other.wind>.09f && other.wind<.29f && other.kind==Form.Rush && dist<1.95f &&
               me.anatomy.Lift>me.anatomy.totalMass*11.2f && me.Roll()<((g.gifts&1)!=0?.86f:.68f) && me.BeginFlap()){
                if(me.gene.Pact(4))me.Spend(Min(4,me.stamina));
                me.defence=1.3f;me.intent=Intent.Evade;me.evades++;
                return;
            }
            if(me.grounded && (threat || rush || line || sweep) && me.stamina>=8 && me.defence<=0 && me.react<=0){
                me.react=.067f+g.Allele(14)*.069f;
                V across=Lateral(toward);
                bool boxed=Min((me.pos+across*.72f).Length(),(me.pos-across*.72f).Length())>
                    CurrentPhysics.RingRadius-g.Radius-.03f;
                bool armoured=(g.gifts&16)!=0 && me.Roll()<.73f || g.Has(2) && g.shell>g.lift*.78f || me.Roll()<.23f+.2f*me.Build;
                bool brace=boxed || me.chill>0 || (!line && (armoured && me.blocks<=me.evades+1 ||
                    rush && dist<1.12f || me.evades>me.blocks+1));
                if(brace || me.stamina<13){
                    me.Spend(8);
                    me.guard=.36f+.16f*me.Roll();me.defence=Max(1.42f,3.2f-g.shell*.008f-.18f*me.Lookouts);
                    me.intent=Intent.Guard;
                }else{
                    me.Spend(13);
                    V lateral=across;
                    if(V.Dot(me.pos,lateral*me.orbit)>.62f)me.orbit*=-1;
                    me.slip=Unit(lateral*me.orbit-me.pos*.26f);
                    me.dodge=.18f+.085f*me.Roll();
                    if(g.Pact(0) && me.grounded && me.anatomy.wings==0 && me.Spend(3))
                        arena.Push(i,V.UnitY*1.41f*me.Mass);
                    else if(me.anatomy.Lift>me.anatomy.totalMass*8.5f && (rush || line || threat))me.BeginFlap();
                    else if(rush && me.Build<.32f && me.Roll()<.65f)
                        arena.Push(i,(me.slip*2.7f+V.UnitY*1.58f)*me.Mass);
                    me.defence=Max(1.62f,2.74f-.009f*g.lift-.13f*me.Lookouts);
                    me.evades++;me.intent=Intent.Evade;
                    if(g.Has(5) || (g.gifts&2)!=0)me.energy=Min(1,me.energy+.24f);
                    if((g.gifts&1)!=0 || g.lift>=65){me.wake=.55f;me.decoy=me.pos;}
                }
                return;
            }
            if(me.mute<=0 && me.attack<=0 && sparks[i].life<=0 && dist<3.7f && V.Dot(me.face,toward)>.62f){
                int choice=PickMove(me,other,dist,Frames);
                if(choice>=0){
                    if(me.stamina>TideArts.Cost(choice)+23 && me.anatomy.Lift>me.anatomy.totalMass*10 && dist>1.25f &&
                       StrokeRecipe.For(choice).channel==Channel.Ball && me.Roll()<.77f)me.BeginFlap();
                    Prepare(me,other,choice);
                    return;
                }
            }
            me.intent=dist>g.Range?Intent.Hunt:Intent.Bank;
        }
        static V Lateral(V dir){
            var n=V.Cross(dir,V.UnitY);
            return n.LengthSquared()>.001f?Unit(n):V.UnitX;
        }
        static V Motion(int id,V dir){
            switch(TideArts.Move(id)){
                case TideArts.Motion.Advance:return dir;
                case TideArts.Motion.Retreat:return -dir;
                case TideArts.Motion.SlipLeft:return Lateral(dir);
                default:return -Lateral(dir);
            }
        }
        static void Prepare(Swimmer me,Swimmer other,int choice){
            if(!me.Spend(TideArts.Cost(choice)))return;
            me.activeHead=me.shots%me.anatomy.heads;
            for(int n=1;n<me.anatomy.heads;n++){
                int candidate=(me.shots+n)%me.anatomy.heads;
                if(me.anatomy.Head(candidate).Output>me.anatomy.Head(me.activeHead).Output)me.activeHead=candidate;
            }
            me.choice=choice;me.ramming=StrokeRecipe.For(choice).channel==Channel.Body;
            me.wind=me.prep=TideArts.Prep(choice);me.intent=Intent.Windup;
            V dir=other.pos-me.pos;
            me.heading=Unit(dir+other.vel*(me.kind==Form.Ray?.31f:.12f));
            me.shift=Motion(choice,me.heading);
            switch(TideArts.Cast(choice)){
                case TideArts.Rhythm.Riposte:me.guard=Max(me.guard,me.wind*.81f);break;
                case TideArts.Rhythm.Overdrive:me.fracture=Max(me.fracture,me.wind+1.1f);break;
            }
        }
        void Strike(int i){
            var a=units[i];var b=units[1-i];var g=a.gene;
            int id=a.choice,k=TideArts.Family(id);
            var spec=StrokeRecipe.For(id);
            var style=TideArts.Cast(id);
            a.last=id;a.shots++;a.flash=.22f;
            if(a.kind==Form.Fan)a.sweeps++;
            if(!TideArts.IsMelee(id))a.rangedReady=Frames+(int)(Hz*(4.1f+1.35f*g.Boldness));
            a.ready[k]=Frames+(int)(TideArts.Lockout[k]*Hz);
            a.heavy=a.Charged;
            if(a.heavy){a.energy=0;a.echo=false;}
            a.energy=Min(1,a.energy+.235f+g.pulse*.0011f);
            var head=a.anatomy.Head(a.activeHead);
            V muzzle=new V(head.position.x,head.position.y-.343f,head.position.z);
            V diff=b.pos-(spec.channel==Channel.Body?a.pos:muzzle);
            float power=style==TideArts.Rhythm.Overdrive?1.24f:style==TideArts.Rhythm.Hold?1.13f:
                style==TideArts.Rhythm.Quick?.92f:1;
            if(a.chill>0)power*=.85f;
            power*=.76f+.24f*head.Output;
            float speed=(spec.speed+g.pulse*.007f+(a.heavy?.5f:0))*power;
            float lead=Min(.65f,diff.Length()/Max(5,speed));
            if(spec.channel!=Channel.Line){
                var delta=spec.channel==Channel.Body?diff+b.vel*Min(.32f,.06f+diff.Length()*.155f):
                    diff+(b.vel-a.vel*.64f)*lead*(.59f+g.Allele(5)*.29f);
                delta.Y+=spec.gravity*lead*lead*.5f;
                a.heading=Unit(delta);
            }
            a.attack=Max(.72f,1.18f-g.lift*.0039f+.38f*a.Roll()-.12f*a.potential-.048f*a.Lookouts);
            a.rest=style==TideArts.Rhythm.Quick?.105f:style==TideArts.Rhythm.Hold?.34f:.20f;
            a.intent=Intent.Recover;
            a.stroke=(a.heading*spec.impulse+a.shift*.37f)*power;
            a.stroke.Y=0;
            a.strokeAge=0;a.span=spec.span;
            a.origin=muzzle+a.heading*.078f;
            if(spec.channel==Channel.Body){
                // Inside paw plants to stop lateral momentum during the push.
                var flank=Lateral(a.heading);
                a.stroke-=flank*V.Dot(a.vel,flank)*a.Mass*.88f;
                // Cancel part of the backward plant before the forward drive.
                a.stroke+=a.heading*Max(0,-V.Dot(a.vel,a.heading))*.8f*a.Mass;
                a.crossedBelow=false;a.contact=false;a.dash=spec.life;a.intent=Intent.Rush;
                a.rest=0;a.trail=spec.life+.1f;
            }else if(spec.channel==Channel.Line || spec.channel==Channel.Arc){
                a.beam=spec.life;
                a.end=a.origin+a.heading*spec.reach;
                a.direct=true;
            }else{
                var s=sparks[i];
                s.pos=a.origin;s.vel=a.heading*speed+a.vel+Lateral(a.heading)*spec.side*a.orbit;
                s.skill=id;s.passedUnder=false;s.age=0;s.charged=a.heavy;s.life=spec.life;
                if(spec.brake>0)s.vel=Unit(diff)*Min(speed,diff.Length()*2.85f)+a.vel*.32f;
                arena.Launch(i,s,spec);
            }
        }
        void Move(int i){
            var me=units[i];var target=units[1-i];var g=me.gene;
            V dif=target.pos-me.pos;dif.Y=0;
            V face=Unit(dif);
            // Keep space for the next move. The rail changes tactical choices,
            // but never teleports a creature or changes the camera.
            float speed=g.Agility*(me.chill>0?.62f:1)*(me.momentum>0?1.27f:1);
            V lateral=Lateral(face);
            float reach=.84f-.16f*me.Bias+.055f*(me.anatomy.heads-1);
            if(Frames>=me.rangedReady && me.stamina>=48 && me.attack<.54f && me.Bias<.56f)reach+=.94f;
            if(me.hp*3<me.maximum && me.attack>.22f)reach+=.65f;
            if(target.wind>0 && target.kind==Form.Fan)reach+=.76f;
            if(target.rest>0 && me.attack<=.25f)reach*=.61f;
            if(me.drought>1)reach*=.77f;
            float dist=dif.Length();
            float startBias=Max(0,1-Frames/(9f*Hz));
            if(me.reading==Habit.Charge)reach+=.24f*startBias;
            if(me.reading==Habit.Slip)reach-=.12f*startBias;
            if(me.reading==Habit.Sweep)reach+=.28f*startBias;
            float gap=dist-reach;
            float circle=(Abs(gap)<.23f && me.attack>.5f)?.12f:.65f;
            if(me.reading==Habit.Charge)circle+=.36f*startBias;
            if(me.reading==Habit.Brace)circle+=.27f*startBias;
            var desired=face*Clamp(gap*1.68f,1.5f)+lateral*me.orbit*circle;
            float edge=me.pos.Length();
            if(edge>1.18f){
                if(V.Dot(lateral*me.orbit,me.pos)>.36f)me.orbit*=-1;
                desired-=me.pos*(edge-1.18f)*1.52f;
            }
            if(me.stamina<11)desired=-face*.58f-me.pos*.38f;
            desired*=speed;
            if(me.dodge>0)desired=me.slip*(3.85f+g.lift*.009f);
            else if(me.guard>0)desired=V.Zero;
            else if(me.wind>0)desired=me.shift*(me.ramming?1.23f:1.58f)-face*(me.ramming?.43f:.18f);
            else if(me.rest>0){desired=-face*.45f;me.intent=Intent.Recover;}
            if(me.wind<=0 && me.guard<=0 && me.dodge<=0 && me.dash<=0 && desired.Length()>1.85f){
                if(me.stamina<32 || me.attack<.48f || !me.Spend(3.8f*Tick))desired=Unit(desired)*1.38f;
            }
            me.previous=me.pos;

            float thrust=CurrentPhysics.Stroke(me.strokeAge+Tick*.5f,me.span);
            me.strokeAge+=Tick;
            float grip=1.62f+.004f*g.lift+.0017f*g.fin;
            if(me.dodge>0)grip+=1.45f;
            if(me.guard>0)grip+=1.76f;
            if(me.stagger>0 || me.dash>0){desired=V.Zero;grip=me.dash>0?.38f:.9f;}

            me.force=thrust*me.stroke.Length();
            V turn=me.dash>0?me.heading:face;
            var side=V.Cross(V.UnitY,me.face);
            float yaw=Atan2(V.Dot(side,turn),V.Dot(me.face,turn));
            if(g.HasRelic(3) || g.anomaly==2)desired*=g.primary==3?1.17f:1.12f;
            if(g.anomaly==1 || g.anomaly==4)desired*=.93f;
            arena.Steer(i,me,desired,grip,me.stroke*thrust,Clamp(yaw*12,me.dash>0?3.2f:10.3f));
        }
        void ContactStep(){
            arena.Weather(climate,Time,units);
            arena.Advance(units,Tick);
            for(int j=0;j<2;j++){
                var u=units[j];
                if(!u.plan.expressed || u.plan.frame!=FrameKind.Bud)continue;
                if(u.dash>0 || u.resonating>0){
                    // Angular travel of a rolling shell, measured from the simulated root.
                    float d=V.Dot(u.pos-u.previous,u.face);
                    u.shellTumble=MathF.IEEERemainder(u.shellTumble+d*255,360);
                }else u.shellTumble-=Clamp(u.shellTumble,Tick*514);
            }
            for(int j=0;j<2;j++){
                var attacker=units[j];var defender=units[1-j];
                if(attacker.dash<=0 || defender.grounded || defender.pos.Y<.18f || Time-lastFlight[1-j]>=1.1f)continue;
                V up=V.UnitY*defender.pos.Y;
                // Compare a swept chest path to the defender's pose at ground level.
                if(arena.Reaches(1-j,attacker.previous+up,attacker.pos+up,.149f*attacker.Width))
                    attacker.crossedBelow=true;
            }
            if(arena.Impulse<.18f)return;
            for(int j=0;j<2;j++){
                var u=units[j];var n=arena.Normal*(j==0?1:-1);
                if(u.dash<=0 || u.contact || V.Dot(u.heading,n)<.08f)continue;
                u.contact=true;u.dash=0;u.strokeAge=u.span;u.rest=.31f;u.orbit*=-1;
                Hit(j,u.last,u.heavy,arena.Impulse,arena.Contact);
            }
        }
        void Aim(int i){
            var s=sparks[i];
            if(s.life<=0)return;
            var a=units[i];var b=units[1-i];
            s.age+=Tick;
            var spec=StrokeRecipe.For(s.skill);
            if(spec.brake>0 && s.age>spec.brake)arena.Aim(i,V.Zero);
            else if(spec.turn>0 && s.age>=spec.delay){
                V target=b.wake>0?b.decoy:b.pos;
                arena.Aim(i,V.Lerp(s.vel,Unit(target-s.pos)*Max(3.7f,s.vel.Length()),spec.turn*Tick*((a.gene.gifts&4)!=0?1.34f:1f)));
            }
        }
        void Resolve(int i){
            var a=units[i];var b=units[1-i];var s=sparks[i];
            if(a.direct){
                a.direct=false;
                var pulse=StrokeRecipe.For(a.last);
                bool line=pulse.channel==Channel.Line;
                bool hit=line?arena.Reaches(1-i,a.origin,a.end,pulse.radius):
                    arena.Reaches(1-i,a.origin,a.origin,pulse.reach) && V.Dot(a.heading,Unit(b.pos-a.origin))>-.24f;
                if(hit)Hit(i,a.last,a.heavy);
                else Miss(a);
            }
            if(s.life<=0)return;
            V prev=s.pos;
            var spec=StrokeRecipe.For(s.skill);
            bool wall=arena.ReadShot(i,s,Min(.1f,spec.radius));
            s.life-=Tick;
            float radius=spec.radius+(s.charged?.052f:0)+(b.guard>0?.13f:0);
            if((spec.brake<=0 || s.age>spec.delay) && arena.Reaches(1-i,prev,s.pos,radius)){
                s.life=0;Hit(i,s.skill,s.charged);
            }else{
                if(spec.brake<=0 && b.pos.Y>.15f && Time-lastFlight[1-i]<1.1f && !b.grounded){
                    // Would the same sweep have touched this pose at ground height?
                    V up=V.UnitY*b.pos.Y;
                    if(arena.Reaches(1-i,prev+up,s.pos+up,radius))s.passedUnder=true;
                }
                if(s.life<=0 || wall){
                    s.life=0;Miss(a);
                    if(s.passedUnder)Call(1-i,Cue.FlyBy,8);
                }
            }
            if(s.life<=0)arena.Stop(i);
        }
        void Hit(int i,int id,bool charged,float impulse=0,V contact=default){
            var a=units[i];var b=units[1-i];
            Form form=TideArts.Shape(id);Tone tone=TideArts.Element(id);
            var from=Unit(a.pos-b.pos);
            bool block=b.guard>0 && V.Dot(b.face,from)>.1f,ram=form==Form.Rush;
            bool learned=!block && b.CatchKnown(form,from);
            block|=learned;
            int counter=TideArts.Counter(tone,b.State);
            int amount=ram?Math.Clamp((int)MathF.Round(impulse*4.2f),4,36):
                TideArts.Damage[TideArts.Family(id)]+a.gene.pulse/17;
            amount+=Math.Max(0,a.gene.lift-26)/24;
            // Stored light is only released on a genuine melee contact.
            if(TideArts.IsMelee(id))amount+=(int)Round(a.potential*(ram?6:4));
            amount+=Math.Max(0,Math.Max(a.gene.lift,Math.Max(a.gene.pulse,a.gene.shell))-45)/12;
            if(TideArts.Cast(id)==TideArts.Rhythm.Quick)amount=Math.Max(1,amount-2);
            if(TideArts.Cast(id)==TideArts.Rhythm.Hold)amount+=3;
            if(charged)amount+=8+a.gene.pulse/14;
            if(Time>22)amount=amount*3/2;
            if(b.mark>0 && tone!=Tone.Echo){amount+=4;b.mark=0;}
            if(b.fracture>0)amount+=3;
            if(block){
                b.blocks++;
                // Catch a strike with a planted guard, then exploit recovery.
                if(b.wind<=0){
                    b.guard=Min(b.guard,.125f);b.attack=Min(b.attack,.21f);
                    b.energy=Min(1,b.energy+.07f);
                }
                amount=Math.Max(2,amount*(learned?31:tone==Tone.Stone || form==Form.Ray?87:charged?66:42)/100);
                if(b.gene.Has(6))b.echo=true;
                b.energy=Min(1,b.energy+.17f);
            }
            amount=Math.Max(1,(amount*(100+counter*15)+50)/100);
            a.resisted=counter<0?.81f:0;
            a.advantage=counter>0?.81f:0;
            if(counter>0)a.counters++;
            switch(tone){
                case Tone.Wind:a.momentum=1.25f;break;
                case Tone.Stone:b.fracture=2.4f;break;
                case Tone.Flare:amount+=b.chill>0?5:2;break;
                case Tone.Frost:b.chill=1.52f;break;
                case Tone.Echo:b.mark=2.85f;break;
                case Tone.Shade:
                    float steal=Min(.095f,b.energy);b.energy-=steal;a.energy=Min(1,a.energy+steal);break;
            }
            // A spring must reach the other actor in melee. No damage is
            // reflected on receipt, on a miss, or through projectiles.
            if(a.spring>0 && TideArts.IsMelee(id) && !block){
                amount+=a.spring;
                a.spring=0;a.spentHits++;a.resonating=.52f;
            }
            // Gift resonance is a counter to trained traits. Ordinary
            // contacts only load the small spring on a successful guard.
            bool gifted=a.gene.gifts!=0;
            if(b.unhatched && b.spring==0 && (block || (gifted && amount>=13))){
                int strain=!gifted?0:a.gene.Mass>=70?2:1;
                b.spring=block?2+strain*2:2+strain;
                b.storedHits++;
                amount=Math.Max(1,amount-strain);
            }
            if(!block && ram && a.gene.HasRelic(9))amount+=a.gene.primary==9?5:3;
            if(!block && !ram && form==Form.Fan && a.gene.HasRelic(2))amount+=a.gene.primary==2?5:3;
            if(block && b.gene.HasRelic(4))amount=Math.Max(1,amount-(b.gene.primary==4?3:2));
            if(a.gene.Pact(5) && a.hp*3<a.maximum && !block && TideArts.IsMelee(id) && a.Spend(4))
                amount+=a.gene.Combo==2?8:5;
            if(ram)a.ramCount++;
            a.drought=0;
            amount=Math.Min(b.hp,amount);
            bool behind=(long)a.hp*b.maximum<(long)b.hp*a.maximum;
            b.hp-=amount;a.damage+=amount;b.impact=.32f;
            b.repeats=b.caughtBy==(int)form && !block?b.repeats+1:1;
            b.caughtBy=(int)form;
            if(b.potential>0 && b.hp>0 && (block || amount>=13)){
                b.energy=Min(1,b.energy+b.potential*(block?.32f:.184f));
                b.resonating=.528f;
            }
            bool strong=charged || ram || form==Form.Fan || form==Form.Ray;
            float push=block?.36f:strong?5.5f:2.9f;
            V away=Unit(b.pos-a.pos);
            away.Y=0;
            var part=ram?arena.contactParts[1-i]:arena.Struck;
            if(part!=null){
                b.partHits++;
                if(ram)part.strain=Min(1,part.strain+.68f);
                if(part.Support && !block)b.stagger=Max(b.stagger,.16f);
            }
            if(b.hp>0){
                if(block)Call(1-i,Cue.Block,5);
                else if(behind && (long)a.hp*b.maximum>(long)b.hp*a.maximum)Call(i,Cue.Lead,6);
                else if(ram)Call(i,Cue.Rush,5);
                else if(part!=null && part.kind==Organ.Wing)Call(i,Cue.Wing,5);
                else if(part!=null && part.Support)Call(i,Cue.Limb,4);
                else if(b.rest>0)Call(i,Cue.Counter,3);
                else if(charged)Call(i,Cue.Heavy,4);
                else Call(i,form==Form.Fan?Cue.Sweep:Cue.Ranged,2);
            }
            if(!ram)arena.Jolted(1-i,part,away*push);
            // Roll off a real contact in a compact shell. No second free hit:
            // the next pass still needs stamina, a decision and a fresh collision.
            if(ram && a.plan.expressed && a.plan.frame==FrameKind.Bud && a.grounded &&
                a.stamina>=11 && a.Spend(3)){
                float recoil=Min(3.25f,1.48f+.38f*impulse);
                arena.Push(i,(-away*recoil+V.UnitY*1.37f)*a.Mass);
                a.rebounds++;a.resonating=.42f;
            }
            if(strong && !block && b.grounded && (ram || charged))
                arena.Push(1-i,V.UnitY*1.54f);
            if(strong && !block)b.stagger=Max(b.stagger,.13f);
            switch(TideArts.Effect(id)){
                case TideArts.Finish.Repel:arena.Push(1-i,away*(block?.34f:1.8f));break;
                case TideArts.Finish.Draw:arena.Push(1-i,-away*(block?.73f:4.7f));break;
                case TideArts.Finish.Silence:b.mute=Max(b.mute,.54f);break;
                case TideArts.Finish.Rebound:arena.Push(i,-away*3.9f);a.orbit*=-1;break;
            }
            a.explode=strong?.52f:.31f;
            a.point=ram?contact:part==null?b.pos:new V(part.position.x,part.position.y-.343f,part.position.z);a.impactSkill=id;
            events.Add(new Blow{side=i,remaining=b.hp,damage=amount,charged=charged,blocked=block,
                ram=ram,when=Time,point=a.point,impulse=impulse,skill=id,counter=counter});
        }
    }
}
