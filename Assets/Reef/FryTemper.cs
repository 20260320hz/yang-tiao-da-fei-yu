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
            // This renderer also appears on menus, in replays and during feeding.
            // Only the free nursery actor gets to improvise. Use the habitat clock,
            // so pausing, previewing a turntable or replaying never advances a cue.
            FirstLight nursery;
            Genome performer;
            float previousTime,quietFor,lookBlend,lookSide,lookHeight;
            int actNumber,actKind,actSide;
            float actLength;
            bool sniffing;

            void PlanAct(Genome g){
                uint pick=LifePlan.Fold(g.seed^(uint)g.origin^((uint)actNumber*0x9e3779b9u));
                // Alternate a personal mannerism, an invitation, and a small
                // discovery. Individual fish differ in timing and handedness.
                int slot=actNumber++%4;
                int choice=slot==0?FryTemper.Kind(g):slot==1?4:5+(int)(pick>>1&1);
                actKind=slot>=2 && choice==actKind?(choice==5?6:5):choice;
                actSide=(pick&1)==0?-1:1;
                actLength=1.68f+(pick>>2&63)*.012f+(actKind==6?.51f:0);
                quietFor=-(actNumber==1?.45f:1.05f+(pick>>9&127)*.014f);
            }

            void FreeExpression(Genome g,float pace){
                if(!nursery)nursery=rig.GetComponentInParent<FirstLight>(true);
                var home=nursery;
                if(!home || home.Step!=Chapter.Hub || home.Frozen || home.friend!=g ||
                   home.completed || home.showing || home.juggling || home.shopping ||
                   home.calling || home.hatchAge>=0 || home.prank.live || home.habitat.visitor!=0){
                    previousTime=-1;lookBlend=0;return;
                }
                float now=home.wanderTime;
                float dt=Clamp(now-previousTime,0,.1f);
                if(performer!=g || now<previousTime){
                    performer=g;actNumber=0;lookBlend=0;sniffing=false;PlanAct(g);
                }else if(previousTime<0 || now-previousTime>.24f){
                    lookBlend=0;quietFor=-.48f;
                }
                previousTime=now;

                // Run, spot the actual star, reach on the correct side. The
                // two little gulps only happen after a confirmed garden catch.
                bool caught=!home.roaming && home.nextMeal>.48f;
                bool seek=!home.roaming && (home.leadStar>=0 || home.interest>.85f);
                bool sniff=home.roaming && home.sniff>0;
                float gulp=caught?1.12f-home.nextMeal:0;
                float chew=Bell(gulp,.01f,.26f)+.63f*Bell(gulp,.28f,.61f);
                float alert=sniff || (seek && !caught)?1:0;
                lookBlend=MoveTowards(lookBlend,alert,dt*6);
                if(sniff && !sniffing)lookSide=0;
                sniffing=sniff;
                if(alert>0){
                    var target=home.leadStar>=0?home.food[home.leadStar]:home.lightPos;
                    Vector3 delta=target-home.petPos;
                    float side=sniff?0:Clamp(delta.x*4,-1,1);
                    float lift=sniff?-.78f:Clamp((delta.y-.19f)*5,-1,1);
                    lookSide=Lerp(lookSide,side,1-Exp(-14*dt));
                    lookHeight=Lerp(lookHeight,lift,1-Exp(-12*dt));
                }
                // Blend out rather than snapping a waving arm down when the
                // player points at a star in the middle of a performance.
                if(seek || caught || sniff){
                    if(quietFor<=0 || lookBlend>.99f || gulp>.12f)quietFor=-.45f;
                }else quietFor+=dt;
                if(quietFor>actLength)PlanAct(g);

                float x=Clamp01(quietFor/actLength);
                float pose=E(x,0,.22f)*(1-E(x,.73f,1));
                float first=Bell(x,.13f,.41f),second=Bell(x,.46f,.70f);
                float sideSign=actSide;
                float pitch=0,yaw=0,tilt=0,forward=0,spread=0,oneArm=0,ears=0;
                if(pose>0)switch(actKind){
                    case FryTemper.Hungry: // Pat the belly twice, look up for more.
                        pitch=-9*first-6*second+11*Bell(x,.63f,.98f);
                        forward=32*pose+19*first+14*second;
                        spread=-11*pose;ears=13*(first+second);
                        break;
                    case FryTemper.Cuddly: // Ask for a hug and wait for the player.
                        tilt=12*pose;pitch=8*pose;forward=21*pose;spread=32*pose;
                        ears=11*first+5*second;
                        break;
                    case FryTemper.Showoff: // A flourish, a held pose, then a bow.
                        oneArm=69*pose;spread=14*pose;tilt=-11*pose;
                        pitch=8*first-14*Bell(x,.66f,.97f);ears=11*pose;
                        break;
                    case FryTemper.Shy: // Turn away and steal a glance back.
                        yaw=17*pose-32*second;tilt=8*second;
                        pitch=-10*pose+12*second;forward=38*pose;
                        spread=-12*pose;ears=-12*pose+19*second;
                        break;
                    case 4: // Two distinct waves, one long and one quick.
                        oneArm=60*pose+22*first+16*second;
                        pitch=6*pose;tilt=7*pose;ears=12*second;
                        break;
                    case 5: // Something moved in the grass. Check both sides.
                        yaw=-18*first+22*Bell(x,.42f,.89f);
                        pitch=-10*pose;tilt=6*second;ears=12*first-8*second;
                        break;
                    case 6: // Stretch, hold, release with a tiny head dip.
                        spread=50*pose;forward=16*pose;
                        pitch=11*pose-12*Bell(x,.74f,1);ears=-8*pose;
                        break;
                }
                // Keep locomotion and contact points where the simulation put
                // them. Dampen the base idle loop during the quiet beats.
                float free=1-Max(lookBlend,chew);
                float room=(1-.48f*Clamp01(pace))*free;
                float watch=lookBlend;
                float reach=home.roaming?0:watch;
                head.localRotation=Quaternion.Slerp(Quaternion.identity,head.localRotation,.34f+.48f*pace)*
                    Quaternion.Euler(pitch*room+11*watch*lookHeight-9*chew,
                        sideSign*yaw*room-14*watch*lookSide,sideSign*tilt*room-5*chew);
                float raised=forward*room+26*reach+21*chew;
                float open=spread*room+6*reach;
                float wave=oneArm*room;
                armL.localRotation*=Quaternion.Euler(raised-12*reach*lookSide,0,-open-(actSide<0?wave:0));
                armR.localRotation*=Quaternion.Euler(raised+12*reach*lookSide,0, open+(actSide>0?wave:0));
                float flare=ears*free+14*chew+7*watch;
                finL.localRotation*=Quaternion.Euler(0,0,-flare);
                finR.localRotation*=Quaternion.Euler(0,0,flare);
                tail.localRotation*=Quaternion.Euler(0,sideSign*(15*first-10*second)*free+15*chew,0);
            }

            public void Respond(Genome g,float t,float pace,float joy,bool eating,bool held,bool greeting){
                if(g==null)return;
                if(!eating && !held && !greeting){FreeExpression(g,pace);return;}
                previousTime=-1;
                float phase=t+((g.seed>>5)&63)*.027f;
                float touch=greeting?Clamp01(joy):0;
                float snack=eating?1:held?.76f:0;
                float play=Max(snack,greeting?.42f+.58f*touch:Clamp01(joy));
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
