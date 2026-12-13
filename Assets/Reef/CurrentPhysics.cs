using System;
using V=System.Numerics.Vector3;
using static System.MathF;

namespace Luma
{
    // SI units in arena space. Integrate linear momentum, angular impulse and
    // contacts without relying on the spatial renderer's collision callbacks.
    public static class CurrentPhysics
    {
        public struct Body {
            public V position,velocity,spin;
            public float radius,mass;
            public float InverseInertia=>2.5f/(mass*radius*radius);
            public void Impulse(V force,V arm){
                velocity+=force/mass;
                spin+=V.Cross(arm,force)*InverseInertia;
            }
        }
        public struct Contact {
            public bool touched;
            public V normal,point;
            public float closing,impulse,time;
        }
        static V Dir(V v)=>v/Max(.00001f,v.Length());
        public static V Limit(V v,float cap)=>cap<=0?V.Zero:v*(cap/Max(cap,v.Length()));
        public static float Stroke(float elapsed,float span){
            if(elapsed<0 || elapsed>=span || span<=0)return 0;
            // Smooth force envelope with unit integral, sampled at tick centres.
            float x=elapsed/span;
            return 6*x*(1-x)/span;
        }
        public static void Drive(ref Body body,V force,V arm,float drag,float dt){
            body.Impulse(force*dt,arm);
            body.velocity/=1+drag*dt;
            body.spin/=1+dt*5.1f;
        }
        public static void Fly(ref Body body,V forward,V targetSpeed,float lift,float drive,V stroke,float drag,float dt){
            // Dynamic lift includes hovering. A limited thrust budget yields
            // altitude loss in a turn when the creature is heavy or exhausted.
            V gravity=-V.UnitY*(9.81f*body.mass);
            V delta=targetSpeed-body.velocity;
            float up=Min(lift,Max(0,body.mass*(9.81f+delta.Y*7.3f)));
            V push=Limit(new V(delta.X,0,delta.Z)*body.mass*6.3f,drive);
            Drive(ref body,gravity+V.UnitY*up+push,V.Zero,drag,dt);
            body.Impulse(stroke*dt,-forward*body.radius*.55f);
        }
        public static void Drop(ref V pos,ref V vel,V acceleration,float drag,float dt){
            // Closed-form linear drag and uniform acceleration.
            if(drag<.0001f){pos+=vel*dt+acceleration*(dt*dt*.5f);vel+=acceleration*dt;return;}
            V terminal=acceleration/drag;
            float decay=Exp(-drag*dt);
            pos+=terminal*dt+(vel-terminal)*((1-decay)/drag);
            vel=terminal+(vel-terminal)*decay;
        }
        public static Contact Advance(ref Body a,ref Body b,float dt,float restitution=.54f){
            var d=b.position-a.position;
            var v=b.velocity-a.velocity;
            float r=a.radius+b.radius,c=d.LengthSquared()-r*r;
            float q=V.Dot(d,v), vv=v.LengthSquared(),disc=q*q-vv*c;
            float t=c<=0?0: q<0 && vv>1e-9f && disc>=0 ? c/(-q+Sqrt(disc)) : float.PositiveInfinity;
            if(t>dt){
                a.position+=a.velocity*dt;b.position+=b.velocity*dt;
                return default;
            }
            a.position+=a.velocity*t;b.position+=b.velocity*t;
            V normal=Dir(b.position-a.position);
            if(normal.LengthSquared()<.5f)normal=vv>.0001f?-Dir(v):V.UnitX;
            float ia=1/a.mass,ib=1/b.mass,sum=ia+ib;
            float correction=Max(0,r-V.Distance(a.position,b.position))/sum;
            a.position-=normal*ia*correction;b.position+=normal*ib*correction;
            var ra=normal*a.radius;var rb=-normal*b.radius;
            V relative=v+V.Cross(b.spin,rb)-V.Cross(a.spin,ra);
            float closing=Max(0,-V.Dot(v,normal));
            float j=(1+restitution)*closing/sum;
            var tangent=relative-normal*V.Dot(relative,normal);
            float rotational=a.radius*a.radius*a.InverseInertia+b.radius*b.radius*b.InverseInertia;
            V impulse=normal*j-Limit(tangent/(sum+rotational),Max(1e-9f,.31f*j));
            a.Impulse(-impulse,ra);b.Impulse(impulse,rb);
            var contact=new Contact{touched=true,normal=normal,closing=closing,impulse=j,
                time=t,point=a.position+ra};
            a.position+=a.velocity*(dt-t);b.position+=b.velocity*(dt-t);
            return contact;
        }
        static void Wall(ref float pos,ref float vel,float extent){
            if(Abs(pos)<=extent)return;
            if(pos*vel>0)vel*=-.42f;
            pos=Min(extent,Max(-extent,pos));
        }
        public static void Contain(ref Body body){
            Wall(ref body.position.X,ref body.velocity.X,1.59f);
            Wall(ref body.position.Y,ref body.velocity.Y,.63f);
            Wall(ref body.position.Z,ref body.velocity.Z,.86f);
        }
    }

    // A skill combines a finite impulse, hit channel, steering and an on-hit tone.
    // Numbers are body-relative, so adding a variant needs no timeline clip.
    public enum Channel { Body, Ball, Arc, Line }
    public readonly struct StrokeRecipe
    {
        public readonly Channel channel;
        public readonly float impulse,span,reach,radius,speed,turn,delay,side,brake,life,gravity,drag;
        public StrokeRecipe(Channel ch,float impulse,float span,float reach,float radius=0,float speed=0,
            float turn=0,float delay=0,float side=0,float brake=0,float life=1.16f,float gravity=0,float drag=.08f){
            channel=ch;this.impulse=impulse;this.span=span;this.reach=reach;this.radius=radius;
            this.speed=speed;this.turn=turn;this.delay=delay;this.side=side;this.brake=brake;this.life=life;this.gravity=gravity;this.drag=drag;
        }
        static readonly StrokeRecipe[] forms={
            new StrokeRecipe(Channel.Ball,-.44f,.12f,2.65f,.113f,6.95f,gravity:9.81f,drag:.24f),
            new StrokeRecipe(Channel.Body,9.25f,.18f,1.45f,life:.40f),
            new StrokeRecipe(Channel.Arc,-1.48f,.17f,1.45f,.08f,life:.26f),
            new StrokeRecipe(Channel.Ball,-.74f,.12f,2.45f,.112f,3.95f,8.2f,.19f,2.5f),
            new StrokeRecipe(Channel.Ball,-.35f,.12f,1.73f,.54f,5.5f,delay:.32f,brake:.22f,life:1.48f),
            new StrokeRecipe(Channel.Ball,-.75f,.1f,3.1f,.119f,3.8f,6.8f),
            new StrokeRecipe(Channel.Line,-1.45f,.16f,3.9f,.11f,life:.17f),
            new StrokeRecipe(Channel.Ball,-2.16f,.2f,2.4f,.31f,3.6f,4.8f)
        };
        public static StrokeRecipe For(int id)=>forms[TideArts.Family(id)];
    }
}
