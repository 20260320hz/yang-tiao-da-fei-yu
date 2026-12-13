using System;
using V=System.Numerics.Vector3;
using static System.MathF;

namespace Luma
{
    // Arena dimensions and gait timing only. PhysXArena owns all contacts.
    public static class CurrentPhysics
    {
        public const float RingRadius=1.94f;
        public static V Limit(V v,float cap)=>cap<=0?V.Zero:v*(cap/Max(cap,v.Length()));
        public static float Stroke(float elapsed,float span){
            if(elapsed<0 || elapsed>=span || span<=0)return 0;
            // Smooth force envelope with unit integral, sampled at tick centres.
            float x=elapsed/span;
            return 6*x*(1-x)/span;
        }
    }

    // One pair of paws supports weight while the opposite diagonal steps.
    // Anchors are world positions, independent of the render frame rate.
    public sealed class GroundPaws {
        public readonly V[] toe=new V[4];
        readonly V[] launch=new V[4];
        int pair;
        float phase,duration;
        bool started;
        public float Bob {get;private set;}
        public int Steps {get;private set;}
        public bool Swing(int i)=>duration>0 && ((i==0 || i==3)?0:1)==pair;
        public static V Anchor(V center,V f,int i,float length,float width){
            f.Y=0; // Project tiny solver tilts onto the support plane for planted toes.
            V right=V.Cross(V.UnitY,f);
            return center+f*((i<2?.178f:-.178f)*length)+right*((i%2==0?-1:1)*.127f*width);
        }
        public void Tick(V p,V f,V vel,float length,float width,float dt){
            // During a hop the paw positions follow the body. Replant on landing.
            if(p.Y>.012f){
                for(int i=0;i<4;i++)toe[i]=Anchor(p,f,i,length,width)+V.UnitY*.036f;
                phase=duration=Bob=0;started=false;return;
            }
            p.Y=0;vel.Y=0;
            float error=0;
            for(int i=0;i<4;i++){
                var home=Anchor(p,f,i,length,width);
                if(!started)toe[i]=home;
                error=Max(error,V.Distance(home,toe[i]));
            }
            started=true;
            float speed=vel.Length();
            if(duration<=0 && (speed>.16f || error>.088f)){
                pair=1-pair;phase=0;
                duration=Min(.158f,Max(.033f,.185f/(.7f+speed)));
                for(int i=0;i<4;i++)launch[i]=toe[i];
            }
            if(duration<=0){Bob=0;return;}
            // Shorten a stride under sudden recoil or a sharp turn.
            duration=Min(duration,.182f/(.68f+speed));
            if(error>.188f)duration=dt;
            else if(error>.143f)duration=Min(duration,.036f);
            phase=Min(1,phase+dt/duration);
            float s=phase*phase*(3-2*phase);
            Bob=4*phase*(1-phase);
            for(int i=0;i<4;i++){
                if(!Swing(i))continue;
                V home=Anchor(p,f,i,length,width);
                V plant=home+CurrentPhysics.Limit(vel*duration*.41f,.085f);
                toe[i]=V.Lerp(launch[i],plant,s)+V.UnitY*(Bob*(.044f+Min(.052f,speed*.014f)));
            }
            if(phase>=1){duration=0;Steps++;}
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
