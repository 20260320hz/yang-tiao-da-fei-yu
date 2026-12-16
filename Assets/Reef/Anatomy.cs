using System;
using UnityEngine;
using V=UnityEngine.Vector3;
using Pet=Luma.TideDuel.Swimmer;
namespace Luma
{
    // Parts are expressed from the existing genome. Only the inputs survive a bout.
    public enum Organ { Paw, Roller, Segment, Head, Wing, Tail }
    public sealed class Anatomy
    {
        public const int MaxSupports=8, MaxHeads=3, MaxWings=4, MaxTails=3;
        public sealed class Part {
            public Organ kind;
            public int index,parent;
            public V seat,position;
            public float scale,radius,mass,phase,strain;
            public bool touching;
            public bool Support=>kind==Organ.Paw || kind==Organ.Roller || kind==Organ.Segment;
            public float Output=>Mathf.Lerp(1,.32f,Mathf.Clamp01(strain));
        }
        public readonly Part[] parts;
        public readonly int supports,heads,wings,tails,legs;
        public readonly float totalMass;
        public int HeadStart=>supports;
        public int WingStart=>supports+heads;
        public int TailStart=>WingStart+wings;
        public int loaded,steps,flaps,launches;
        public bool flapping;
        public float beat,phase,roll,bank,bob,altitude;
        public Quaternion rotation;
        public Part Head(int j)=>parts[HeadStart+j];
        public float Lift {
            get {
                float force=0;
                for(int i=WingStart;i<TailStart;i++){
                    var w=parts[i];
                    force+=8.1f*w.scale*w.scale*w.Output;
                }
                return force;
            }
        }
        public float SupportPower {
            get {
                float sum=0;
                for(int i=0;i<supports;i++)sum+=parts[i].Output;
                return sum/supports;
            }
        }
        public static Anatomy Express(Pet u){
            var g=u.gene;
            int legs=g.Allele(56)<.11f?0:Mathf.Clamp(3+(int)(g.Allele(57)*3.85f)+g.shell/48,3,8);
            int heads=1+(g.Allele(58)+g.pulse*.008f>.94f?1:0)+(g.pulse>66 && g.Allele(60)>.52f?1:0);
            int wings=g.fin+g.lift>300?4:g.fin+g.lift>170 || g.Allele(61)>.81f?2:0;
            int tails=Mathf.Clamp((g.tail+56)/85,0,3);
            int wheels=legs>0 && g.Allele(62)+g.shell*.005f>.84f?2:0;
            u.plan.Structure(ref legs,ref heads,ref wings,ref tails,ref wheels);
            if(g.HasRelic(6) || g.HasRelic(7))wings=Mathf.Max(2,wings);
            if(g.HasRelic(4))tails=Mathf.Max(tails,2);
            return new Anatomy(u,legs,heads,wings,tails,wheels);
        }
        public Anatomy(Pet u,int legs,int heads,int wings,int tails,int wheels=0){
            if((legs!=0 && legs<3) || legs>MaxSupports || heads<1 || heads>MaxHeads ||
               wings<0 || wings>MaxWings || tails<0 || tails>MaxTails || wheels<0 || wheels>legs)
                throw new ArgumentOutOfRangeException("Invalid body plan");
            this.legs=legs;supports=legs==0?3:legs;
            this.heads=heads;this.wings=wings;this.tails=tails;
            parts=new Part[supports+heads+wings+tails];
            float mass=u.Mass;
            void Add(int slot,Organ kind,int id,V seat,float size,float radius,float weight,float phase=0,int parent=-1){
                var p=new Part{kind=kind,index=id,parent=parent,seat=seat,scale=size,radius=radius,mass=weight,phase=phase};
                parts[slot]=p;mass+=p.mass;
            }
            for(int j=0;j<supports;j++){
                float side=(j%2==0?-1:1);
                int count=(supports+(j%2==0?1:0))/2;
                float z=count==1?0:1-2f*(j/2)/(count-1);
                if(u.plan.frame==FrameKind.Crescent)z=j==2?-.44f:.18f;
                float x=side*(.173f+.048f*(1-z*z))*u.Width;
                if(u.plan.frame==FrameKind.Crescent)x=(j==2?0:.092f*side);
                float phase=Mathf.Repeat((j/2)*.5f+(j%2)*.5f,1);
                if(legs==0)Add(j,Organ.Segment,j,new V(0,.083f,(1-j)*.193f*u.Length),1,.084f,.062f,j/3f);
                else if(j<wheels)Add(j,Organ.Roller,j,new V(x,.083f,.188f*z*u.Length),1,.084f,.065f,phase);
                else Add(j,Organ.Paw,j,new V(x,.049f,.188f*z*u.Length),1,.051f,.045f,phase);
            }
            for(int j=0;j<heads;j++){
                float x=j-(heads-1)*.5f;
                float size=u.HeadScale*(heads==1?1:heads==2?.81f:.66f);
                var seat=new V(x*.373f*size,u.Height+.109f+(heads>1?.096f:0)-.108f*Mathf.Abs(x),.272f*u.Length-.052f*Mathf.Abs(x));
                if(u.plan.expressed){
                    switch(u.plan.frame){
                        case FrameKind.Bud:seat=new V(0,u.Height-.019f,.143f);break;
                        case FrameKind.Ember:seat=new V(0,u.Height+.182f,.025f);break;
                        case FrameKind.Crescent:seat=new V(0,u.Height+.32f,.039f);break;
                        case FrameKind.Bloom:seat=new V(0,u.Height+.245f,.058f);break;
                        case FrameKind.Bell:seat=new V(0,u.Height+.041f,.107f);break;
                        case FrameKind.Ray:seat.y-=.055f;break;
                        case FrameKind.Chorus:seat.x*=1.38f;seat.y+=.056f;break;
                    }
                }
                Add(HeadStart+j,Organ.Head,j,seat,size,.148f*size,.092f*size);
            }
            for(int j=0;j<wings;j++){
                float size=(.8f+u.gene.fin*.00155f)*(j>=2?.74f:1);
                Add(WingStart+j,Organ.Wing,j,new V((j%2==0?-1:1)*(.14f+.205f*size),u.Height+.166f,j<2?-.018f:-.193f),size,.064f*size,.043f*size,j<2?0:.12f);
            }
            for(int j=0;j<tails;j++){
                float size=1-j*.17f;
                Add(TailStart+j,Organ.Tail,j,new V(0,j==0?u.Height:.014f,j==0?-.324f*u.Length:-.183f*size),size,.069f*size,.056f*size,0,j==0?-1:TailStart+j-1);
            }
            totalMass=mass;
            var forward=new V(u.face.X,0,u.face.Z);
            rotation=Quaternion.LookRotation(forward);
            var root=new V(u.pos.X,u.pos.Y,u.pos.Z);
            foreach(var p in parts)p.position=(p.parent<0?root:parts[p.parent].position)+rotation*p.seat;
        }
    }
}
