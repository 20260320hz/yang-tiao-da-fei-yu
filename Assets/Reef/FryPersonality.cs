using System;
using System.Runtime.CompilerServices;

namespace Luma {
    public enum FryTrait { Affection, Playfulness, Curiosity, Confidence, Patience, FoodInterest }
    public enum FryExperience { Pet, Play, Feed, BattleWin, BattleLoss, Explore, Rest, Comfort }

    // Learned inclinations are neither needs (hunger/energy) nor momentary mood.
    // The weak key is the live individual: previews cannot train it, old snapshots
    // stay byte-for-byte compatible, and a new practice fish starts a fresh life.
    public static class FryPersonality {
        static readonly ConditionalWeakTable<Genome,State> lives=new ConditionalWeakTable<Genome,State>();
        static readonly ConditionalWeakTable<Genome,State>.CreateValueCallback create=Create;
        public readonly struct Profile {
            public readonly float Affection,Playfulness,Curiosity,Confidence,Patience,FoodInterest;
            public Profile(float affection,float playfulness,float curiosity,float confidence,float patience,float foodInterest){
                Affection=affection;Playfulness=playfulness;Curiosity=curiosity;
                Confidence=confidence;Patience=patience;FoodInterest=foodInterest;
            }
            public float this[FryTrait trait] {
                get {
                    switch(trait){
                        case FryTrait.Affection:return Affection;
                        case FryTrait.Playfulness:return Playfulness;
                        case FryTrait.Curiosity:return Curiosity;
                        case FryTrait.Confidence:return Confidence;
                        case FryTrait.Patience:return Patience;
                        case FryTrait.FoodInterest:return FoodInterest;
                        default:throw new ArgumentOutOfRangeException(nameof(trait));
                    }
                }
            }
        }
        public readonly struct ResponseWeights {
            public readonly float Hungry,Cuddly,Showoff,Shy;
            public ResponseWeights(Profile p){
                float h=Power(p.FoodInterest+.12f*p.Playfulness);
                float c=Power(p.Affection+.12f*p.Patience);
                float s=Power(.61f*p.Playfulness+.39f*p.Confidence+.12f*p.Curiosity);
                float q=Power(.72f*(1-p.Confidence)+.28f*p.Patience+.12f*(1-p.Affection));
                float total=h+c+s+q;
                Hungry=h/total;Cuddly=c/total;Showoff=s/total;Shy=q/total;
            }
            static float Power(float x){float square=x*x;return square*square;}
            public float this[int kind]=>kind==0?Hungry:kind==1?Cuddly:kind==2?Showoff:Shy;
        }
        static readonly Profile neutral=new Profile(.5f,.5f,.5f,.5f,.5f,.5f);
        public static State For(Genome g){
            if(g==null)throw new ArgumentNullException(nameof(g));
            var state=lives.GetValue(g,create);
            // SeedPreview can reuse a Genome object; identity changes start over.
            if(!state.Matches(g)){lives.Remove(g);state=lives.GetValue(g,create);}
            return state;
        }
        static State Create(Genome g)=>new State(g);
        public static Profile Read(Genome g)=>g==null?neutral:For(g).Traits;
        public static ResponseWeights Weights(Genome g)=>new ResponseWeights(Read(g));
        public static bool Observe(Genome g,FryExperience experience,float strength=1)=>g!=null && For(g).Observe(experience,strength);
        public static void Step(Genome g,float dt,bool paused=false){if(g!=null)For(g).Step(dt,paused);}
        public static void Reset(Genome g){if(g!=null)lives.Remove(g);}
        static bool Finite(float n)=>!float.IsNaN(n) && !float.IsInfinity(n);
        static float Clamp(float n,float low,float high)=>n<low?low:n>high?high:n;

        public sealed class State {
            readonly uint seed;
            readonly ulong origin;
            readonly float[] innate=new float[6],learned=new float[6],visible=new float[6];
            readonly double[] lastEvent=new double[8];
            double activeSeconds;
            float credit=2;
            bool paused;
            int kind;
            public int Observations {get;private set;}
            public double ActiveSeconds=>activeSeconds;
            public int DisplayKind=>kind;
            public bool Paused=>paused;
            public Profile Traits=>new Profile(Value(0),Value(1),Value(2),Value(3),Value(4),Value(5));
            public Profile Innate=>new Profile(innate[0],innate[1],innate[2],innate[3],innate[4],innate[5]);
            public ResponseWeights Weights=>new ResponseWeights(Traits);
            internal bool Matches(Genome g)=>g.seed==seed && g.origin==origin;
            internal State(Genome g){
                seed=g.seed;origin=g.origin;
                uint born=LifePlan.Fold(seed^(uint)origin^LifePlan.Fold((uint)(origin>>32)));
                for(int i=0;i<innate.Length;i++){
                    uint gene=LifePlan.Fold(born^unchecked((uint)(i+1)*0x9e3779b9u));
                    innate[i]=.43f+.08f*((gene&65535)/65535f-.5f);
                }
                // A small, stable gift at birth. Learned traits remain independent;
                // there is no exclusive class or new random roll on each response.
                switch(born&3){
                    case 0:innate[5]+=.20f;break;
                    case 1:innate[0]+=.20f;break;
                    case 2:innate[1]+=.14f;innate[3]+=.10f;break;
                    case 3:innate[3]-=.18f;innate[4]+=.10f;break;
                }
                for(int i=0;i<lastEvent.Length;i++)lastEvent[i]=-1000000;
                SelectKind(false);
            }
            float Value(int i)=>Clamp(innate[i]+visible[i],.10f,.90f);
            public float Modifier(FryTrait trait)=>.65f+.70f*Traits[trait];
            // One owner calls this once per active simulation frame, including
            // Step(0,true) when paused. Ignore wall-clock catch-up after a hitch.
            public void Step(float dt,bool paused=false){
                this.paused=paused;
                if(paused || !Finite(dt) || dt<=0)return;
                dt=Clamp(dt,0,1);
                activeSeconds+=dt;credit=Math.Min(3,credit+dt/8f);
                for(int i=0;i<visible.Length;i++){
                    float distance=learned[i]-visible[i];
                    visible[i]+=Clamp(distance,-.006f*dt,.006f*dt);
                }
                SelectKind(true);
            }
            void SelectKind(bool hysteresis){
                var weights=Weights;
                int best=0;
                for(int i=1;i<4;i++)if(weights[i]>weights[best])best=i;
                if(!hysteresis || weights[best]>weights[kind]+.045f)kind=best;
            }
            // Call only after a real completed event, never from rendering or
            // inferred transient needs. Same-kind cooldown plus a shared budget
            // prevents a held finger or alternating callbacks from farming traits.
            public bool Observe(FryExperience experience,float strength=1){
                int e=(int)experience;
                if(paused || (uint)e>=lastEvent.Length || !Finite(strength) || strength<=0)return false;
                double cooldown=experience==FryExperience.Explore || experience==FryExperience.Rest?30:8;
                if(activeSeconds-lastEvent[e]<cooldown || credit<1)return false;
                float amount=Clamp(strength,0,1);
                lastEvent[e]=activeSeconds;credit-=1;Observations++;
                switch(experience){
                    case FryExperience.Pet:
                        Learn(0,.018f,amount);Learn(4,.007f,amount);Learn(3,.004f,amount);break;
                    case FryExperience.Play:
                        Learn(1,.018f,amount);Learn(2,.008f,amount);Learn(3,.005f,amount);Learn(4,-.003f,amount);break;
                    case FryExperience.Feed:
                        Learn(5,.016f,amount);Learn(0,.004f,amount);Learn(4,.003f,amount);break;
                    case FryExperience.BattleWin:
                        Learn(3,.016f,amount);Learn(1,.004f,amount);break;
                    case FryExperience.BattleLoss:
                        Learn(3,-.008f,amount);Learn(4,.006f,amount);break;
                    case FryExperience.Explore:
                        Learn(2,.018f,amount);Learn(3,.008f,amount);Learn(1,.004f,amount);break;
                    case FryExperience.Rest:
                        Learn(4,.016f,amount);Learn(1,-.002f,amount);break;
                    case FryExperience.Comfort:
                        Learn(0,.016f,amount);Learn(3,.008f,amount);Learn(4,.008f,amount);break;
                }
                return true;
            }
            void Learn(int trait,float delta,float strength){
                // A habit gradually saturates; another kind of care can still
                // redirect it. Never decay personality merely because time passed.
                float room=1-(delta>=0?Math.Max(0,learned[trait]):Math.Max(0,-learned[trait]))/.38f;
                learned[trait]=Clamp(learned[trait]+delta*strength*room,-.38f,.38f);
            }
        }
    }
}
