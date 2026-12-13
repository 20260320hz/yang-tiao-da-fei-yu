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
            public V pos,vel,face,previous,heading,slip;
            public Intent intent;
            public float guard,dodge,dash,wind,rest,attack,defence,impact,flash,energy,orbit;
            public bool ramming,contact,echo;
            public readonly int maximum;
            public int hp,shots,evades,blocks,misses,damage,ramCount;
            public bool Charged=>energy>=.999f || echo;
            public Swimmer(Genome g,int side){
                gene=g;maximum=hp=132+(g.hp-92)/2;
                pos=new V((side==0?-1:1)*1.17f,side==0?-.08f:.12f,side==0?-.31f:.31f);
                previous=pos;face=Unit(-pos);
                orbit=g.Allele(4)<.5f?-1:1;
                attack=.44f+.46f*g.Allele(7);
                energy=.12f+g.pulse*.003f;
            }
        }
        public sealed class Spark {
            public V pos,vel;public bool charged;
            public float life;
        }
        public struct Blow {
            public int side,damage,remaining;
            public bool charged,blocked,ram;
            public float when;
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
            Plan(0);Plan(1);
            Move(0);Move(1);
            var a=units[0];var b=units[1];
            if((a.dash>0 || sparks[0].life>0) && (b.dash>0 || sparks[1].life>0))ConcurrentTicks++;
            Resolve(0);Resolve(1);
            V gap=b.pos-a.pos;
            float push=(a.gene.Radius+b.gene.Radius-gap.Length())*.5f;
            if(push>0){
                V normal=gap.LengthSquared()<.00001f?V.UnitX:Unit(gap);
                a.pos-=push*normal;b.pos+=push*normal;
            }
            if(a.hp<=0 || b.hp<=0 || Frames>=Hz*32){
                Finished=true;EndTime=Time;
                long delta=(long)a.hp*b.maximum-(long)b.hp*a.maximum;
                Victory=delta>0;Draw=delta==0;
            }
        }
        void Plan(int i){
            var me=units[i];var other=units[1-i];var g=me.gene;
            V dir=other.pos-me.pos;
            float dist=dir.Length();
            V toward=Unit(dir);
            me.attack-=Tick;me.defence-=Tick;me.guard-=Tick;me.impact-=Tick;
            me.dodge-=Tick;me.rest-=Tick;me.flash-=Tick;
            if(me.dash>0 && (me.dash-=Tick)<=0){
                if(!me.contact)me.misses++;
                me.rest=.27f;me.orbit*=-1;
            }
            if(me.wind>0 && (me.wind-=Tick)<=0){
                Strike(i);return;
            }
            if(me.dash>0 || me.wind>0 || me.dodge>0 || me.guard>0 || me.rest>0)return;
            var shot=sparks[1-i];
            V delta=me.pos-shot.pos;
            float eta=V.Dot(delta,shot.vel)/Max(.001f,shot.vel.LengthSquared());
            bool threat=shot.life>0 && eta>0 && eta<.16f+g.lift*.0014f &&
                (delta-shot.vel*eta).LengthSquared()<.23f;
            bool rush=other.dash>0 && dist<1.37f && V.Dot(other.heading,-toward)>.56f;
            if((threat || rush) && me.defence<=0){
                bool brace=g.Has(2) && (rush || g.shell>=g.lift || me.pos.Y>.52f);
                if(brace){
                    me.guard=.44f;me.defence=Max(1.3f,3.16f-g.shell*.006f);
                    me.intent=Intent.Guard;
                }else{
                    V lateral=Unit(V.Cross(toward,V.UnitY));
                    me.slip=Unit(lateral*me.orbit+V.UnitY*(me.pos.Y>0?-.94f:.94f));
                    me.dodge=.22f;me.defence=Max(1.58f,3.6f-.019f*g.lift);
                    me.evades++;me.intent=Intent.Evade;
                    if(g.Has(5))me.energy=Min(1,me.energy+.24f);
                }
                return;
            }
            float reach=1.08f+g.Boldness*.94f+(g.Has(3)?.3f:0);
            if(me.attack<=0 && sparks[i].life<=0 && dist<3.48f){
                me.ramming=dist<reach && !me.Charged && (g.shell>=g.pulse || dist<.96f || me.shots%3==2);
                me.wind=me.Charged?.49f:me.ramming?.19f:.14f;
                me.intent=Intent.Windup;
            }else me.intent=dist>g.Range?Intent.Hunt:Intent.Bank;
        }
        void Strike(int i){
            var a=units[i];var b=units[1-i];var g=a.gene;
            a.shots++;a.flash=.19f;
            V diff=b.pos-a.pos;
            float speed=3.65f+g.pulse*.011f+(a.Charged?.8f:0);
            float lead=Min(.57f,diff.Length()/speed)*(.54f+g.Allele(5)*.33f);
            a.heading=Unit(diff+b.vel*lead);
            a.attack=Max(.71f,1.37f-g.lift*.0069f+.08f*Sin(3*a.shots+g.Allele(2)));
            if(a.ramming){
                a.contact=false;a.dash=.33f;a.intent=Intent.Rush;
            }else{
                var s=sparks[i];s.pos=a.pos;s.vel=a.heading*speed;
                s.charged=a.Charged;s.life=1.04f;
                a.rest=.2f;a.intent=Intent.Recover;
                if(s.charged){a.energy=0;a.echo=false;}
            }
            a.energy=Min(1,a.energy+.30f+g.pulse*.00135f);
        }
        void Move(int i){
            var me=units[i];var target=units[1-i];var g=me.gene;
            V dif=target.pos-me.pos;
            V face=Unit(dif);
            float speed=g.Agility;
            float phase=Time*(1.87f+.6f*g.Allele(8))+i*3.14f;
            float radius=g.Range*(Time>19?.66f:1);
            V desired=face*Clamp((dif.Length()-radius)*1.36f,1.28f);
            desired+=Unit(V.Cross(face,V.UnitY))*me.orbit*(.56f+.24f*Sin(phase));
            desired.Y+=.86f*Sin(phase)+.37f*Cos(phase*.47f)-me.pos.Y*1.5f;
            desired-=new V(me.pos.X*.23f,0,me.pos.Z*.63f);
            desired*=speed;
            if(me.dash>0)desired=me.heading*(5.38f+g.lift*.014f);
            else if(me.dodge>0)desired=me.slip*(3.44f+g.lift*.018f);
            else if(me.guard>0 || me.wind>0)desired*=.09f;
            else if(me.rest>0){desired-=face*.71f;me.intent=Intent.Recover;}
            me.previous=me.pos;
            me.vel=V.Lerp(me.vel,desired,me.dash>0 || me.dodge>0?.58f:.115f);
            me.pos+=me.vel*Tick;
            me.pos=new V(Clamp(me.pos.X,1.61f),Clamp(me.pos.Y,.62f),Clamp(me.pos.Z,1.04f));
            me.face=Unit(V.Lerp(me.face,me.dash>0?me.heading:face,.19f));
        }
        public static bool Swept(V start,V end,float radius){
            V step=end-start;
            float u=Max(0,Min(1,-V.Dot(start,step)/Max(.0000001f,step.LengthSquared())));
            return (start+u*step).LengthSquared()<=radius*radius;
        }
        void Resolve(int i){
            var a=units[i];var b=units[1-i];var s=sparks[i];
            if(a.dash>0 && !a.contact && Swept(a.previous-b.previous,a.pos-b.pos,a.gene.Radius+b.gene.Radius+.07f)){
                a.contact=true;
                Hit(i,true,false);
            }
            if(s.life<=0)return;
            V prev=s.pos;
            if(s.charged){
                var turn=Unit(b.pos-s.pos)*s.vel.Length();
                s.vel=V.Lerp(s.vel,turn,a.gene.Has(5)?.097f:.049f);
            }
            s.pos+=s.vel*Tick;s.life-=Tick;
            float radius=b.gene.Radius+(s.charged?.184f:.092f)+(b.guard>0?.14f:0);
            if(Swept(prev-b.previous,s.pos-b.pos,radius)){
                s.life=0;Hit(i,false,s.charged);
            }else if(s.life<=0 || Abs(s.pos.X)>2.22f || Abs(s.pos.Z)>1.65f || Abs(s.pos.Y)>1.28f){
                s.life=0;a.misses++;
            }
        }
        void Hit(int i,bool ram,bool charged){
            var a=units[i];var b=units[1-i];bool block=b.guard>0;
            int amount=ram?13+a.gene.shell/10+(a.gene.Has(3)?3:0):10+a.gene.pulse/8;
            if(charged)amount+=13+a.gene.pulse/9;
            if(Time>19)amount=amount*3/2;
            if(block){
                b.blocks++;amount=Math.Max(2,amount*(charged?70:48)/100);
                if(b.gene.Has(6))b.echo=true;
                b.energy=Min(1,b.energy+.17f);
            }
            if(ram)a.ramCount++;
            if(!ram && a.gene.pulse>=35 && b.gene.shell>=30)amount++;
            amount=Math.Min(b.hp,amount);
            b.hp-=amount;a.damage+=amount;b.impact=.29f;
            V impulse=Unit(b.pos-a.pos)*(block?.45f:ram?3.95f:2.46f);
            b.vel+=impulse;
            if(ram){a.vel-=impulse;a.dash=0;a.rest=.28f;}
            events.Add(new Blow{side=i,remaining=b.hp,damage=amount,charged=charged,blocked=block,
                ram=ram,when=Time,point=b.pos});
        }
    }
}
