using System;
using Luma;
using UnityEngine;

// No scene edits, device calls, saves or battle RNG. Run after script compilation.
public static class PersonalityReview {
    static int checks;
    static void Need(bool ok,string message){checks++;if(!ok)throw new InvalidOperationException("PersonalityReview "+message);}
    static Genome Fish(uint seed=127){
        var g=new Genome{seed=seed,origin=((ulong)seed<<32)|0x52f711u};g.Express();return g;
    }
    static bool Near(float a,float b)=>Math.Abs(a-b)<.00002f;
    static bool Same(FryPersonality.Profile a,FryPersonality.Profile b){
        for(int i=0;i<6;i++)if(!Near(a[(FryTrait)i],b[(FryTrait)i]))return false;
        return true;
    }
    static void Advance(FryPersonality.State s,float seconds){
        int ticks=(int)Math.Ceiling(seconds*4);
        for(int i=0;i<ticks;i++)s.Step(seconds/ticks);
    }
    static void Train(FryPersonality.State s,FryExperience e,int count){
        for(int i=0;i<count;i++){Need(s.Observe(e),"training event rejected "+e);Advance(s,32);}
    }
    public static void Run(){int count=Verify();Debug.Log("PersonalityReview PASS "+count+" checks: stable birth, mixed learning, pause, spam, individuality, wire format and bounds");}
    public static int Verify(){
        checks=0;
        StableBirth();LearnDifferentLives();PauseAndSpam();MixedAndBounded();WireAndIsolation();
        return checks;
    }
    static void StableBirth(){
        var found=new bool[4];
        for(uint n=1;n<=64;n++){
            var a=FryPersonality.For(Fish(n));var b=FryPersonality.For(Fish(n));
            Need(Same(a.Traits,b.Traits),"birth rerolled");
            var initial=a.Traits;
            Advance(a,240);
            Need(Same(initial,a.Traits),"idle time changed personality");
            Need(a.DisplayKind==b.DisplayKind,"idle label flickered");
            found[a.DisplayKind]=true;
        }
        for(int i=0;i<4;i++)Need(found[i],"lost legacy caption "+i);
    }
    static void LearnDifferentLives(){
        var cuddly=FryPersonality.For(Fish());var lively=FryPersonality.For(Fish());
        var original=cuddly.Traits;
        Need(cuddly.Observe(FryExperience.Pet),"first pet rejected");
        Need(Same(original,cuddly.Traits),"single callback snapped personality");
        cuddly.Step(.25f);
        Need(cuddly.Traits.Affection-original.Affection<=.00151f,"learning snapped a pose");
        Advance(cuddly,32);
        Train(cuddly,FryExperience.Pet,19);Train(lively,FryExperience.Play,20);
        Need(cuddly.Traits.Affection>lively.Traits.Affection+.15f,"pets did not develop affection");
        Need(lively.Traits.Playfulness>cuddly.Traits.Playfulness+.15f,"play did not develop playfulness");
        Need(cuddly.Weights.Cuddly>lively.Weights.Cuddly+.10f,"same touch has indistinguishable weights");
        Need(lively.Weights.Showoff>cuddly.Weights.Showoff+.10f,"same play has indistinguishable weights");
        var learned=cuddly.Traits;Advance(cuddly,600);
        Need(Same(learned,cuddly.Traits),"settled habits decayed with time");
        Need(Same(cuddly.Innate,lively.Innate),"care overwrote birth gift");
    }
    static void PauseAndSpam(){
        var s=FryPersonality.For(Fish(11));
        Need(s.Observe(FryExperience.Pet),"initial event");
        for(int i=0;i<1000;i++)Need(!s.Observe(FryExperience.Pet),"same-frame spam learned");
        var before=s.Traits;double time=s.ActiveSeconds;
        for(int i=0;i<1000;i++){s.Step(1,true);Need(!s.Observe(FryExperience.Play),"paused event learned");}
        Need(Same(before,s.Traits) && time==s.ActiveSeconds,"pause advanced learning or clock");
        s.Step(0,false);
        Need(!s.Observe(FryExperience.Pet),"pause advanced event cooldown");
        Need(s.Observe(FryExperience.Play),"second distinct event");
        Need(!s.Observe(FryExperience.Feed),"alternating callbacks bypassed shared budget");
        Advance(s,8);
        Need(s.Observe(FryExperience.Pet),"active cooldown failed to recover");
        Need(!s.Observe((FryExperience)99),"invalid event accepted");
        Need(!s.Observe(FryExperience.Rest,float.NaN),"NaN strength accepted");
        Need(!s.Observe(FryExperience.Rest,float.PositiveInfinity),"infinite strength accepted");
        Need(!s.Observe(FryExperience.Rest,-1),"negative strength accepted");
        double now=s.ActiveSeconds;s.Step(float.NaN);s.Step(float.PositiveInfinity);s.Step(-1);
        Need(s.ActiveSeconds==now,"invalid dt advanced clock");
        s.Step(1000);Need(s.ActiveSeconds-now<=1.0001,"wall-clock catch-up learned during absence");
        Need(!FryPersonality.Observe(null,FryExperience.Pet),"null fish learned");
    }
    static void MixedAndBounded(){
        var g=Fish(42);var s=FryPersonality.For(g);var start=s.Traits;
        for(int i=0;i<12;i++){
            Train(s,FryExperience.Pet,1);Train(s,FryExperience.Play,1);Train(s,FryExperience.Explore,1);
        }
        Need(s.Traits.Affection>start.Affection+.10f && s.Traits.Playfulness>start.Playfulness+.10f &&
             s.Traits.Curiosity>start.Curiosity+.10f,"mixed histories became a single exclusive class");
        var w=s.Weights;
        Need(w.Hungry>0 && w.Cuddly>0 && w.Showoff>0 && w.Shy>0,"response lost a mixed dimension");
        Need(Near(w.Hungry+w.Cuddly+w.Showoff+w.Shy,1),"response weights not normalized");
        for(int i=0;i<500;i++)Train(s,(FryExperience)(i%8),1);
        for(int i=0;i<6;i++){
            float value=s.Traits[(FryTrait)i],modifier=s.Modifier((FryTrait)i);
            Need(value>=.1f && value<=.9f && !float.IsNaN(value),"unbounded trait");
            Need(modifier>=.65f && modifier<=1.35f,"unbounded modifier");
        }
        var big=FryPersonality.For(Fish(55));var normal=FryPersonality.For(Fish(55));
        Need(big.Observe(FryExperience.Pet,10000) && normal.Observe(FryExperience.Pet),"strength test setup");
        Advance(big,8);Advance(normal,8);
        Need(Same(big.Traits,normal.Traits),"oversized strength bypassed learning cap");
    }
    static void WireAndIsolation(){
        var g=Fish(19);g.Remember(0,2,2);g.life.pats=7;g.life.encores=3;
        byte[] before=g.Pack();var untouched=FryPersonality.For(Fish(19));
        var s=FryPersonality.For(g);Train(s,FryExperience.Pet,12);
        Need(ReferenceEquals(s,FryPersonality.For(g)),"individual lost its memory");
        byte[] after=g.Pack();
        Need(before.Length==after.Length && after.Length<=2000,"snapshot size changed");
        for(int i=0;i<before.Length;i++)Need(before[i]==after[i],"snapshot bytes changed");
        Need(g.life.pats==7 && g.life.encores==3,"learning mutated Chronicle");
        Need(Genome.TryRead(after,out var clone),"snapshot no longer decodes");
        Need(Same(untouched.Traits,FryPersonality.Read(clone)),"session memory leaked through snapshot");
        Need(!Same(s.Traits,FryPersonality.Read(clone)),"test did not learn");
        var preview=FryPersonality.Read(g);int count=s.Observations;
        for(int i=0;i<1000;i++){FryPersonality.Read(g);FryPersonality.Weights(g);}
        Need(Same(preview,s.Traits) && s.Observations==count,"reading trained the fish");
        FryPersonality.Reset(g);
        Need(Same(FryPersonality.Read(g),untouched.Traits),"new session did not clear history");
        var old=FryPersonality.For(g);g.seed++;
        Need(!ReferenceEquals(old,FryPersonality.For(g)),"reused preview identity kept old history");
    }
}
