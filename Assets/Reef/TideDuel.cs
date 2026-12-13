using System;
using System.Collections.Generic;
using V=System.Numerics.Vector3;
using static System.MathF;

namespace Luma
{
    // Arena coordinates in metres relative to the ring centre. Both brains read
    // the same positions, both integrate, then both impacts are resolved.
    public sealed class TideDuel
    {
        public const int Hz=60;
        const float Tick=1f/Hz;
        public enum Intent { Hunt, Bank, Evade, Guard, Windup, Rush, Recover }
        public sealed class Swimmer
        {
            public Genome gene;
            public CurrentPhysics.Body body;
            public float prep,strokeAge,span,force,mute;
            public V shift,stroke;
            public V pos,vel,face,previous,heading,slip;
            public Intent intent;
            public float guard,dodge,dash,wind,rest,attack,defence,impact,flash,energy,orbit;
            public bool ramming,contact,echo,heavy,direct;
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
            public int hp,shots,evades,blocks,misses,damage,ramCount;
            public bool Charged=>energy>=.999f || echo;
            public Swimmer(Genome g,int side){
                body=new CurrentPhysics.Body{mass=.87f+.0041f*g.shell+.00081f*g.width,radius=g.Radius};
                gene=g;deck=TideArts.Learn(g);maximum=hp=169+(g.hp-92)*3/5+g.lift/12;
                pos=new V((side==0?-1:1)*1.17f,side==0?-.08f:.12f,side==0?-.31f:.31f);
                previous=pos;face=Unit(-pos);
                orbit=g.Allele(4)<.5f?-1:1;
                attack=.44f+.46f*g.Allele(7);
                energy=.12f+g.pulse*.003f+((g.gifts&8)!=0?.37f:0);
                if((g.gifts&16)!=0)guard=.9f;
            }
        }
        public sealed class Spark {
            public V pos,vel;public bool charged;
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
        public TideDuel(Genome a,Genome b){
            if(a==null || b==null || a.hp<=0 || b.hp<=0)throw new ArgumentException("Express both opponents");
            units=new[]{new Swimmer(a,0),new Swimmer(b,1)};
        }
        static V Unit(V v)=>v/Max(v.Length(),.0001f);
        static float Clamp(float k,float cap)=>Min(cap,Max(-cap,k));
        public void Advance(float elapsed){
            int frame=(int)Math.Floor((double)elapsed*Hz+.0001);
            while(!Finished && Frames<frame)Step();
        }
        void Step(){
            Frames++;
            // Independent timers. No precomputed hits or alternation.
            UpdateTimers(0);UpdateTimers(1);
            Plan(0);Plan(1);
            Move(0);Move(1);
            var a=units[0];var b=units[1];
            if((a.dash>0 || sparks[0].life>0) && (b.dash>0 || sparks[1].life>0))ConcurrentTicks++;
            ContactStep();
            Resolve(0);Resolve(1);
            if(a.hp<=0 || b.hp<=0 || Frames>=Hz*32){
                Finished=true;EndTime=Time;
                long delta=(long)a.hp*b.maximum-(long)b.hp*a.maximum;
                Victory=delta>0;Draw=delta==0;
            }
        }
        void UpdateTimers(int i){
            var me=units[i];
            me.mute-=Tick;me.attack-=Tick;me.defence-=Tick;me.guard-=Tick;me.impact-=Tick;
            me.dodge-=Tick;me.rest-=Tick;me.flash-=Tick;me.chill-=Tick;me.mark-=Tick;
            me.fracture-=Tick;me.momentum-=Tick;me.wake-=Tick;me.stagger-=Tick;me.advantage-=Tick;me.resisted-=Tick;
            me.trail-=Tick;me.beam-=Tick;me.react-=Tick;me.explode-=Tick;
            if(me.dash>0 && (me.dash-=Tick)<=0){
                if(!me.contact)Miss(me);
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
        // Rank legal moves. Memory is local to this bout, never read the opponent's
        // future input, hidden choice, random seed or cooldowns.
        static int PickMove(Swimmer a,Swimmer b,float dist,int frame){
            float best=float.NegativeInfinity;
            int choice=-1;
            var profile=b.State;
            bool fleeing=V.Dot(b.vel,Unit(b.pos-a.pos))>.32f;
            bool close=dist<1.32f;
            foreach(int id in a.deck){
                int k=TideArts.Family(id);
                if(a.ready[k]>frame || (k==7 && !a.Charged))continue;
                var form=(Form)k;
                if((form==Form.Rush && dist>2.15f) || (form==Form.Fan && dist>1.52f))continue;
                if(form==Form.Mine && (close || fleeing || dist>2.85f))continue;
                Tone tone=(Tone)(id%6);
                float score=2.6f-Abs(dist-TideArts.Reach[k])*.81f+
                    TideArts.Counter(tone,profile)*1.14f+
                    Min(1,TideArts.Affinity(a.gene,id%6)*.008f)+.26f*a.gene.Allele(30+id);
                if(TideArts.Family(a.last)==k && a.last>=0)score-=1.15f;
                if(a.last>=0 && a.last%6==id%6)score-=.39f;
                switch(form){
                    case Form.Rush: score+=a.gene.Boldness+(b.wind>0?.58f:0);break;
                    case Form.Fan: score+=(b.dash>0 || a.hp*2<a.maximum)?1.35f:.53f;break;
                    case Form.Seek:score+=a.drought*.98f+Min(1,b.evades*.26f)+(fleeing?.48f:0);break;
                    case Form.Ray:score+=b.guard>0 || b.wind>0 || b.chill>0?1.12f:-.14f;break;
                    case Form.Curve:score+=b.blocks*.18f+(fleeing?.65f:.1f);break;
                    case Form.Mine:score+=Min(1.2f,b.ramCount*.4f)+(b.dash>0?.8f:.28f);break;
                    case Form.Bloom:score+=2.8f;break;
                    case Form.Dart:score+=b.hp<16?1.7f:.04f;break;
                }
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
                if(score>best){best=score;choice=id;}
            }
            return choice;
        }
        void Plan(int i){
            var me=units[i];var other=units[1-i];var g=me.gene;
            if(me.stagger>0 || me.dash>0 || me.wind>0 || me.dodge>0 || me.guard>0 || me.rest>0)return;
            V dir=other.pos-me.pos;
            float dist=dir.Length();
            V toward=Unit(dir);
            var shot=sparks[1-i];
            V delta=me.pos-shot.pos;
            float eta=V.Dot(delta,shot.vel)/Max(.001f,shot.vel.LengthSquared());
            bool threat=shot.life>0 && (shot.form==Form.Mine ? delta.LengthSquared()<.64f :
                eta>0 && eta<.18f+g.lift*.0012f && (delta-shot.vel*eta).LengthSquared()<.26f);
            bool rush=other.dash>0 && dist<1.65f && V.Dot(other.heading,-toward)>.52f;
            bool line=other.wind>0 && other.kind==Form.Ray && other.wind<.244f &&
                V.Dot(other.heading,-toward)>.88f;
            if((threat || rush || line) && me.defence<=0 && me.react<=0){
                me.react=.067f+g.Allele(14)*.069f;
                bool brace=g.Has(2) && !line && (rush || g.shell>=g.lift || me.chill>0 || me.pos.Y>.48f);
                if(brace){
                    me.guard=.47f;me.defence=Max(1.42f,3.2f-g.shell*.008f);
                    me.intent=Intent.Guard;
                }else{
                    V lateral=Unit(V.Cross(toward,V.UnitY));
                    if(V.Dot(me.pos,lateral*me.orbit)>.62f)me.orbit*=-1;
                    me.slip=Unit(lateral*me.orbit+V.UnitY*(me.pos.Y>0?-.92f:.92f));
                    me.dodge=.23f;me.defence=Max(1.7f,3.58f-.018f*g.lift);
                    me.evades++;me.intent=Intent.Evade;
                    if(g.Has(5) || (g.gifts&2)!=0)me.energy=Min(1,me.energy+.24f);
                    if((g.gifts&1)!=0 || g.lift>=65){me.wake=.55f;me.decoy=me.pos;}
                }
                return;
            }
            if(me.mute<=0 && me.attack<=0 && sparks[i].life<=0 && dist<3.7f){
                int choice=PickMove(me,other,dist,Frames);
                if(choice>=0){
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
                case TideArts.Motion.Rise:return V.UnitY;
                case TideArts.Motion.Dive:return -V.UnitY;
                case TideArts.Motion.SlipLeft:return Lateral(dir);
                default:return -Lateral(dir);
            }
        }
        static void Prepare(Swimmer me,Swimmer other,int choice){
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
            a.ready[k]=Frames+(int)(TideArts.Lockout[k]*Hz);
            a.heavy=a.Charged;
            if(a.heavy){a.energy=0;a.echo=false;}
            a.energy=Min(1,a.energy+.235f+g.pulse*.0011f);
            V diff=b.pos-a.pos;
            float power=style==TideArts.Rhythm.Overdrive?1.24f:style==TideArts.Rhythm.Hold?1.13f:
                style==TideArts.Rhythm.Quick?.92f:1;
            if(a.chill>0)power*=.85f;
            float speed=(spec.speed+g.pulse*.007f+(a.heavy?.5f:0))*power;
            float lead=Min(.65f,diff.Length()/Max(5,speed));
            if(spec.channel!=Channel.Line){
                var delta=diff+(b.vel-a.vel*.64f)*lead*(.59f+g.Allele(5)*.29f);
                delta.Y+=spec.gravity*lead*lead*.5f;
                a.heading=Unit(delta);
            }
            a.attack=Max(.72f,1.37f-g.lift*.0048f+.065f*Sin(3*a.shots+g.Allele(2)));
            a.rest=style==TideArts.Rhythm.Quick?.105f:style==TideArts.Rhythm.Hold?.34f:.20f;
            a.intent=Intent.Recover;
            a.stroke=(a.heading*spec.impulse+a.shift*.37f)*power;
            a.strokeAge=0;a.span=spec.span;
            a.origin=a.pos+a.heading*(g.Radius*.88f);
            if(spec.channel==Channel.Body){
                a.contact=false;a.dash=spec.life;a.intent=Intent.Rush;
                a.rest=0;a.trail=spec.life+.1f;
            }else if(spec.channel==Channel.Line || spec.channel==Channel.Arc){
                a.beam=spec.life;
                a.end=a.origin+a.heading*spec.reach;
                a.direct=true;
            }else{
                var s=sparks[i];
                s.pos=a.origin;s.vel=a.heading*speed+a.vel+Lateral(a.heading)*spec.side*a.orbit;
                s.skill=id;s.age=0;s.charged=a.heavy;s.life=spec.life;
                if(spec.brake>0)s.vel=Unit(diff)*Min(speed,diff.Length()*2.85f)+a.vel*.32f;
            }
        }
        void Move(int i){
            var me=units[i];var target=units[1-i];var g=me.gene;
            V dif=target.pos-me.pos;
            V face=Unit(dif);
            float speed=g.Agility*(me.chill>0?.65f:1)*(me.momentum>0?1.33f:1);
            float phase=Time*(1.87f+.6f*g.Allele(8))+i*3.14f;
            float radius=g.Range*(Time>21?.68f:1);
            if(me.hp*3<me.maximum && me.attack>.24f)radius+=.9f;
            if(target.wind>0 && target.kind==Form.Fan)radius+=1.05f;
            if(target.rest>0 && me.attack<=.24f)radius*=.64f;
            if(me.drought>1)radius*=.74f;
            V desired=face*Clamp((dif.Length()-radius)*1.36f,1.28f);
            desired+=Unit(V.Cross(face,V.UnitY))*me.orbit*(.55f+.33f*Sin(phase));
            desired.X+=.58f*(i==0?-1:1)*Cos(phase*.67f);
            if(Abs(dif.X)<.91f && me.dash<=0)
                desired.X+=(me.pos.X>=target.pos.X?1:-1)*.91f;
            desired.Y+=.86f*Sin(phase)+.37f*Cos(phase*.47f)-me.pos.Y*1.5f;
            desired-=new V(me.pos.X*.23f,0,me.pos.Z*.63f);
            desired*=speed;
            if(me.dodge>0)desired=me.slip*(4.73f+g.lift*.017f);
            else if(me.guard>0 && me.wind<=0)desired*=.09f;
            else if(me.wind>0){
                // Load the tail and bank toward the selected launch side.
                desired=me.shift*1.64f-face*(me.ramming?.71f:.31f);
            }else if(me.rest>0){desired-=face*.71f;me.intent=Intent.Recover;}
            me.previous=me.pos;
            me.body.position=me.pos;me.body.velocity=me.vel;
            bool free=me.stagger>0 || me.dash>0;
            float thrust=me.strokeAge<me.span?CurrentPhysics.Stroke(me.strokeAge+Tick*.5f,me.span):0;
            me.strokeAge+=Tick;
            float lift=15.9f+g.lift*.054f+g.fin*.008f;
            float drive=14.3f+g.lift*.055f;
            if(me.dodge>0){lift+=10;drive+=12;}
            if(free){
                // Inertial flight after takeoff; fins still support weight.
                desired=me.vel;
                drive=0;
            }
            float drag=(me.dash>0?.83f:.45f)+.14f*(1-g.Aspect);
            V aim=Unit(V.Lerp(me.face,me.dash>0?me.heading:face,.16f));
            CurrentPhysics.Fly(ref me.body,aim,desired,lift,drive,me.stroke*thrust,drag,Tick);
            me.force=thrust*me.stroke.Length();
            me.face=Unit(aim+V.Cross(me.body.spin,aim)*Tick);
        }
        void ContactStep(){
            var a=units[0];var b=units[1];
            var touch=CurrentPhysics.Advance(ref a.body,ref b.body,Tick,a.guard>0||b.guard>0?.73f:.48f);
            for(int j=0;j<2;j++){
                var u=units[j];CurrentPhysics.Contain(ref u.body);
                u.pos=u.body.position;u.vel=u.body.velocity;
            }
            if(!touch.touched || touch.closing<.42f)return;
            for(int j=0;j<2;j++){
                var u=units[j];var n=touch.normal*(j==0?1:-1);
                if(u.dash<=0 || u.contact || V.Dot(u.heading,n)<.08f)continue;
                u.contact=true;u.dash=0;u.strokeAge=u.span;u.rest=.31f;u.orbit*=-1;
                Hit(j,u.last,u.heavy,touch.impulse,touch.point);
            }
        }
        public static bool Swept(V start,V end,float radius){
            V step=end-start;
            float u=Max(0,Min(1,-V.Dot(start,step)/Max(.0000001f,step.LengthSquared())));
            return (start+u*step).LengthSquared()<=radius*radius;
        }
        void Resolve(int i){
            var a=units[i];var b=units[1-i];var s=sparks[i];
            if(a.direct){
                a.direct=false;
                var pulse=StrokeRecipe.For(a.last);
                bool line=pulse.channel==Channel.Line;
                if(line?Swept(a.origin-b.pos,a.end-b.pos,b.gene.Radius+pulse.radius):
                    (b.pos-a.origin).Length()<pulse.reach+b.gene.Radius && V.Dot(a.heading,Unit(b.pos-a.origin))>-.24f)
                    Hit(i,a.last,a.heavy);
                else Miss(a);
            }
            if(s.life<=0)return;
            V prev=s.pos;s.age+=Tick;
            var spec=StrokeRecipe.For(s.skill);
            if(spec.brake>0 && s.age>spec.brake)s.vel=V.Zero;
            else if(spec.turn>0 && s.age>=spec.delay){
                V target=b.wake>0?b.decoy:b.pos;
                s.vel=V.Lerp(s.vel,Unit(target-s.pos)*Max(3.7f,s.vel.Length()),spec.turn*Tick*((a.gene.gifts&4)!=0?1.34f:1f));
            }
            CurrentPhysics.Drop(ref s.pos,ref s.vel,-V.UnitY*spec.gravity,spec.drag,Tick);
            s.life-=Tick;
            float radius=b.gene.Radius+spec.radius+(s.charged?.052f:0)+(b.guard>0?.13f:0);
            if((spec.brake<=0 || s.age>spec.delay) && Swept(prev-b.previous,s.pos-b.pos,radius)){
                s.life=0;Hit(i,s.skill,s.charged);
            }else if(s.life<=0 || Abs(s.pos.X)>2.5f || Abs(s.pos.Z)>1.85f || Abs(s.pos.Y)>1.46f){
                s.life=0;Miss(a);
            }
        }
        void Hit(int i,int id,bool charged,float impulse=0,V contact=default){
            var a=units[i];var b=units[1-i];
            Form form=TideArts.Shape(id);Tone tone=TideArts.Element(id);
            bool block=b.guard>0,ram=form==Form.Rush;
            int counter=TideArts.Counter(tone,b.State);
            int amount=ram?Math.Clamp((int)MathF.Round(impulse*3.6f),2,31):
                TideArts.Damage[TideArts.Family(id)]+a.gene.pulse/15;
            amount+=Math.Max(0,a.gene.lift-26)/24;
            amount+=Math.Max(0,Math.Max(a.gene.lift,Math.Max(a.gene.pulse,a.gene.shell))-45)/12;
            if(TideArts.Cast(id)==TideArts.Rhythm.Quick)amount=Math.Max(1,amount-2);
            if(TideArts.Cast(id)==TideArts.Rhythm.Hold)amount+=3;
            if(charged)amount+=8+a.gene.pulse/14;
            if(Time>22)amount=amount*3/2;
            if(b.mark>0 && tone!=Tone.Echo){amount+=4;b.mark=0;}
            if(b.fracture>0)amount+=3;
            if(block){
                b.blocks++;amount=Math.Max(2,amount*(tone==Tone.Stone || form==Form.Ray?87:charged?66:42)/100);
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
            if(ram)a.ramCount++;
            a.drought=0;
            amount=Math.Min(b.hp,amount);
            b.hp-=amount;a.damage+=amount;b.impact=.32f;
            bool strong=charged || ram || form==Form.Fan || form==Form.Ray;
            float push=block?.36f:strong?5.5f:2.9f;
            V away=Unit(b.pos-a.pos+V.UnitY*(b.pos.Y>0?-.2f:.2f));
            if(!ram)b.vel+=away*(push/b.body.mass);
            if(strong && !block)b.stagger=.13f;
            switch(TideArts.Effect(id)){
                case TideArts.Finish.Repel:b.vel+=away*(1.8f/b.body.mass);break;
                case TideArts.Finish.Draw:b.vel-=away*(4.7f/b.body.mass);break;
                case TideArts.Finish.Silence:b.mute=Max(b.mute,.54f);break;
                case TideArts.Finish.Rebound:a.vel-=away*(3.9f/a.body.mass);a.orbit*=-1;break;
            }
            a.explode=strong?.52f:.31f;a.point=ram?contact:b.pos;a.impactSkill=id;
            events.Add(new Blow{side=i,remaining=b.hp,damage=amount,charged=charged,blocked=block,
                ram=ram,when=Time,point=a.point,impulse=impulse,skill=id,counter=counter});
        }
    }
}
