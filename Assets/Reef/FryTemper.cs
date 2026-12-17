using UnityEngine;
using static UnityEngine.Mathf;

namespace Luma {
    // Public order also indexes the four nursery captions. Disposition is a
    // reading of this life, not a second stat to save or a combat modifier.
    public static class FryTemper {
        public const int Hungry=0, Cuddly=1, Showoff=2, Shy=3;

        public static int Kind(Genome g){
            if(g==null)return Hungry;
            uint born=LifePlan.Fold(g.seed^(uint)g.origin^LifePlan.Fold((uint)(g.origin>>32)));
            int favourite=(int)(born&3);
            // A single touch or bite shouldn't reroll the baby's personality.
            // Repeated chasing, rescues, aerial play and sheltered growing count.
            int hungry=(int)(born>>2&7),cuddly=(int)(born>>5&7);
            int showoff=(int)(born>>8&7),shy=(int)(born>>11&7);
            int age=g.VisibleAge;
            for(int i=0;i<age;i++){
                int season=g.seasons[i],channel=(season&15)-1;
                if(channel<0)continue;
                int habit=(season&32)!=0?8:6;
                if((season&16)!=0)cuddly+=7;
                switch(channel%3){
                    case 0:showoff+=habit;break;
                    case 1:shy+=habit;break;
                    case 2:hungry+=habit;break;
                }
            }
            // Acknowledging a player is session-only. Never consume battle RNG,
            // mutate the Chronicle, or count hidden stages of a rewound fish.
            cuddly+=6*Min(g.life.pats,6);
            showoff+=7*Min(g.life.encores,5);
            int Score(int kind,int points)=>points+(kind==favourite?15:0);
            int best=Score(Hungry,hungry),result=Hungry;
            void Consider(int kind,int points){
                int value=Score(kind,points);
                if(value>best || value==best && kind==favourite){best=value;result=kind;}
            }
            Consider(Cuddly,cuddly);Consider(Showoff,showoff);Consider(Shy,shy);
            return result;
        }
    }

    public sealed partial class FirstLight {
        sealed partial class FryView {
            // Animate resets these joints first. Leave the root, feet, head and
            // mouth alone: food interception and stroking use live face anchors.
            public void Respond(Genome g,float t,float pace,float joy,bool eating,bool held,bool greeting){
                if(g==null)return;
                float phase=t+((g.seed>>5)&63)*.027f;
                float touch=greeting?Clamp01(joy):0;
                float snack=eating?1:held?.76f:0;
                float interest=Max(snack,greeting?.42f+.58f*touch:Clamp01(joy));
                float rest=1-.58f*Clamp01(pace);
                // Short spontaneous phrases with breathing room in between.
                float idle=Bell(Repeat(phase,4.37f),.15f,2.49f)*rest;
                float play=Max(interest,idle);
                float reach,spread,swap,flap,sway,tailBeat;
                switch(FryTemper.Kind(g)){
                    case FryTemper.Hungry:{
                        // Two scoops, then a pause. Seeing food speeds up the begging.
                        float grab=.5f+.5f*Sin(phase*11.8f);
                        float pair=grab*SmoothStep(0,1,Clamp01(.68f+Sin(5.9f*phase)));
                        reach=play*(15+20*pair)+11*snack;
                        spread=-play*(7+8*grab);
                        swap=6*snack*Sin(13*phase);
                        flap=play*13*pair; sway=0;
                        tailBeat=(7*play+13*snack)*Sin(13*phase);
                        break;
                    }
                    case FryTemper.Cuddly:{
                        // Both arms open for a hug, and slowly fold in after a pat.
                        float rock=Sin(phase*3.35f);
                        reach=play*(12+6*rock)+21*touch;
                        spread=play*(19-5*rock)-29*touch;
                        swap=4*play*rock;
                        flap=play*(7+5*rock);
                        sway=(5*play+7*touch)*rock;
                        tailBeat=14*play*Sin(phase*4.3f);
                        break;
                    }
                    case FryTemper.Showoff:{
                        // Alternating flippers and a one-sided flourish on applause.
                        float beat=Sin(phase*7.9f);
                        reach=7*play;spread=14*play;
                        swap=play*(16*beat+6*touch);
                        flap=9*play; sway=13*play*beat;
                        tailBeat=play*18*Cos(phase*7.9f);
                        break;
                    }
                    default:{
                        // Fold in, peek out with just one fin, then tuck in again.
                        float peek=Bell(Repeat(phase,2.84f),1.34f,2.29f);
                        reach=play*(22-10*peek);
                        spread=-play*(20+8*touch);
                        swap=9*play*peek;
                        flap=-13*play; sway=11*peek*play;
                        tailBeat=play*(3*Sin(phase*3.6f)+5*touch*Sin(phase*17));
                        break;
                    }
                }
                // Allow for the larger food-reaching and petting gestures added later.
                float room=eating || held?.56f:greeting?.72f:1;
                armL.localRotation*=Quaternion.Euler(room*(reach+swap),0,-room*(spread+swap));
                armR.localRotation*=Quaternion.Euler(room*(reach-swap),0, room*(spread-swap));
                finL.localRotation*=Quaternion.Euler(0,0,-flap+sway);
                finR.localRotation*=Quaternion.Euler(0,0, flap+sway);
                tail.localRotation*=Quaternion.Euler(0,tailBeat,.6f*tailBeat);
            }
        }
    }
}
