using System;
using System.Collections.Generic;

namespace Luma
{
    // Delivery and resonance are orthogonal. A new body needs no opponent-specific table.
    public enum Form { Dart, Rush, Fan, Curve, Mine, Seek, Ray, Bloom }
    public enum Tone { Wind, Stone, Flare, Frost, Echo, Shade }
    [Flags] public enum Mark {
        None=0, Nimble=1, Armoured=2, Radiant=4, Guard=8, Slip=16, Focus=32,
        Exposed=64, Slow=128, Tagged=256, Recovering=512, Pursuit=1024
    }
    public static class TideArts
    {
        public const int Basics=48,Count=Basics*64;
        public enum Motion { Advance, Retreat, SlipLeft, SlipRight }
        public enum Rhythm { Quick, Hold, Riposte, Overdrive }
        public enum Finish { Repel, Draw, Silence, Rebound }
        public static Motion Move(int id)=>(Motion)((id/Basics)&3);
        public static Rhythm Cast(int id)=>(Rhythm)((id/(Basics*4))&3);
        public static Finish Effect(int id)=>(Finish)(id/(Basics*16));
        public static int Family(int id)=>id%Basics/6;
        public static float Prep(int id)=>Windup[Family(id)]*tempo[(int)Cast(id)];
        static readonly float[] tempo={.69f,1.4f,1.02f,1.15f};
        public static readonly string[] Motions={"踏进","撤步","左切","右切"};
        public static readonly string[] Rhythms={"快发","蓄势","反击","透支"};
        public static readonly string[] Finishes={"击退","牵引","缄默","回跃"};

        public static readonly string[] Prefix={"岚","岩","曜","霜","镜","蚀"};
        public static readonly string[] Titles={"水弹","裂空","回浪","弦月","潮印","寻星","贯虹","天瀑"};
        public static readonly int[] Mastery={0,0,20,40,55,72,91,101};
        public static readonly float[] Reach={2.65f,1.45f,1.1f,2.45f,1.73f,3.1f,2.82f,2.4f};
        public static readonly float[] Windup={.16f,.24f,.2f,.24f,.16f,.31f,.53f,.65f};
        public static readonly float[] Lockout={1.6f,1.57f,1.72f,3.5f,4.4f,4f,5.5f,6f};
        public static readonly int[] Damage={15,15,16,18,19,18,21,28};
        // One shared recovery across all projectile / beam families prevents ranged cycling.
        static readonly int[] effort={36,16,11,39,41,42,46,50};
        public static int Cost(int id)=>effort[Family(id)];
        public static bool IsMelee(int id)=>Shape(id)==Form.Rush || Shape(id)==Form.Fan;
        // A single matching vulnerability counts once. A defensive tag can offset it.
        static readonly Mark[] weak={
            Mark.Focus|Mark.Recovering, Mark.Guard|Mark.Armoured,
            Mark.Slow|Mark.Exposed, Mark.Nimble|Mark.Pursuit,
            Mark.Slip|Mark.Tagged, Mark.Radiant|Mark.Focus
        };
        static readonly Mark[] resist={
            Mark.Armoured,Mark.Nimble,Mark.Guard,Mark.Radiant,Mark.Focus,Mark.Guard
        };
        public static int Counter(Tone tone,Mark state){
            int i=(int)tone;
            return ((state&weak[i])!=0?1:0)-((state&resist[i])!=0?1:0);
        }
        public static Mark Nature(Genome g)=>(Mark)g.Organs;
        public static int Id(Form f,Tone t,int variant=0)=>(int)f*6+(int)t+variant*Basics;
        public static Form Shape(int id)=>(Form)Family(id);
        public static Tone Element(int id)=>(Tone)(id%6);
        public static string Name(int id)=>Prefix[id%6]+Titles[Family(id)];
        public static int Affinity(Genome g,int n){
            if(n<3)return g.Trait(n);
            int a=n==5?1:0,b=n==3?1:2;
            return Math.Min(g.Trait(a),g.Trait(b))*2;
        }
        public static int Imprint(Genome g,int recipe,Genome donor){
            int stamp=recipe;
            if(recipe==6){
                stamp=donor.Dominant-1;
                for(int k=3;k<6;k++)
                    if(Affinity(donor,k)>Affinity(donor,stamp))stamp=k;
            }
            g.memory|=1<<stamp;
            return stamp;
        }
        // Every encountered resonance stays learned. Base and paired traits
        // also awaken resonances naturally, including for legacy specimens.
        public static int Known(Genome g){
            int mask=g.memory;
            // An untrained egg carries a resonance of its own, derived from
            // its identity. Both sides learn it from the same snapshot.
            if(g.origin!=0 && g.Age==0)mask|=1<<(int)(LifePlan.Fold(g.seed^(uint)g.origin)%6);
            for(int j=0;j<6;j++)if(Affinity(g,j)>=(j<3?16:32))mask|=1<<j;
            return mask==0?1<<(g.Dominant-1):mask;
        }
        public static int Level(Genome g){
            // A round body can always pivot into a short sweep, even on its first outing.
            int n=g.origin!=0?2:1, mass=g.lift+g.shell+g.pulse;
            while(n+1<Mastery.Length && mass>=Mastery[n+1])n++;
            return n;
        }
        public static int[] Learn(Genome g){
            int mask=Known(g);
            var moves=new List<int>(Basics);
            for(int f=0;f<=Level(g);f++)
                for(int t=0;t<6;t++)if((mask&(1<<t))!=0)moves.Add(f*6+t+g.Variant(f)*Basics);
            return moves.ToArray();
        }
    }
}
