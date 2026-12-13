using System;
using static System.MathF;

namespace Luma
{
    // Arena dimensions and gait timing only. PhysXArena owns all contacts.
    public static class CurrentPhysics
    {
        public const float RingRadius=1.94f;
        public static float Stroke(float elapsed,float span){
            if(elapsed<0 || elapsed>=span || span<=0)return 0;
            // Smooth force envelope with unit integral, sampled at tick centres.
            float x=elapsed/span;
            return 6*x*(1-x)/span;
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
