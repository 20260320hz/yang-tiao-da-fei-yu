using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace Luma {
    public sealed partial class FirstLight {
        // Use the actual animals in RangeStep. Their normal paths, including altitude and
        // flapping, are recomputed every tick. No extra renderers, colliders or save fields.
        enum Prank { Airlift, Faint, Sneeze, Giant, Orbit, Choir }
        sealed class Mischief {
            public Habitat home;
            public Prank card;
            public float wait,elapsed,rescue=-1,wind,windDir=1,side=1;
            public float pendingSpeed=-1,pendingSide,patSide,rescueYaw;
            public int stage,pats,seen,last=-1,learned;
            public bool live,hadSound;
        }
        readonly Mischief prank=new Mischief();

        void MeetHousehold(){
            var s=prank;
            if(s.home==habitat)return;
            s.home=habitat;s.stage=challenge;s.pats=friend.life.pats;
            s.live=false;s.seen=s.learned=0;s.last=-1;s.wind=s.patSide=0;
            s.pendingSpeed=-1;s.wait=challenge==0?16:6;
        }

        // A thrown snack influences growth only when the bite lands.
        // Rescue comes from intentional contact with the companion.
        void RememberToss(float speed,float side){
            if(Step!=Chapter.Hub || Frozen || friend==null)return;
            MeetHousehold();
            var s=prank;
            float sign=side<0?-1:1;
            if(speed<3.5f){
                s.pendingSpeed=Max(0,speed);s.pendingSide=sign;
                return;
            }
            s.wind=1;s.windDir=sign;
            if(!s.live || s.elapsed<.25f || s.elapsed>3.13f || s.rescue>=0)return;
            s.rescue=s.elapsed;
            s.rescueYaw=DeltaAngle(0,720*E(s.elapsed,.73f,3.69f));
            joy=1;Signal(16,.63f);
            Imprint(4,0,.65f);
        }

        // Modest tie-breakers for the next ordinary molt. Never create a bite, advance
        // the clock, award a rescue or replace a recipe. One credit per action per age.
        void Imprint(int mask,int habit,float weight){
            if(completed || challenge>=HatchRounds || (prank.learned&mask)!=0)return;
            prank.learned|=mask;
            if(habit==0)habitat.sky+=weight;
            else if(habit==1)habitat.ground+=weight;
            else habitat.chase+=weight;
        }

        bool PrankStage=>Step==Chapter.Hub && !DailyLifeActive && !Frozen && !showing && !tasting &&
            !shopping && !juggling && !roaming && !greeting && !help &&
            habitat.visitor==0 && visitorLine<0 && !completed;

        // Deliberate left-right-left teasing while holding the same snack.
        // Ignore centre jitter, menu time, cancelled grips and one-handed pushes.
        int baitDirection,baitTurns,baitSlot=-1;
        float baitTime;
        bool pirouette;
        void TrackTease(float dt){
            if(HoldingFood){
                if(gripped!=baitSlot || baitTime<=0){
                    baitSlot=gripped;baitTurns=baitDirection=0;
                    baitTime=2.4f;
                }
                baitTime-=dt;
                int side=lureSide<-.39f?-1:lureSide>.39f?1:0;
                if(side!=0 && side!=baitDirection){
                    if(baitDirection!=0 && ++baitTurns==2)Signal(15,.48f);
                    baitDirection=side;
                }
                pirouette=false;
            }else{
                if(baitSlot>=0)pirouette=tasting && pickedSnack==baitSlot && baitTurns>=2 && baitTime>0;
                if(!tasting)pirouette=false;
                baitSlot=-1;
            }
        }
        void SpinCatch(){
            if(!pirouette || !tasting || !cubSockets.display.young)return;
            float phase=SmoothStep(0,1,InverseLerp(.04f,.765f,approaching));
            float hop=Sin(PI*phase);
            cub.localRotation*=Quaternion.Euler(0,360*phase*baitDirection,hop*12*baitDirection);
            cub.localPosition+=V.up*(.075f*hop);
            cubSockets.display.ReactFry(0,-4*hop,hop);
        }
        void DirectSurprise(float dt){
            if(Step!=Chapter.Hub || Frozen || friend==null)return;
            MeetHousehold();
            TrackTease(dt);
            var s=prank;
            if(s.stage!=challenge){
                s.stage=challenge;s.learned=0;
                s.live=false;
                // Let the shell finish bursting before the animals rush into view.
                s.wait=challenge<=2?1.48f:3.56f;
            }
            if(s.pendingSpeed>=0 && !shopping && !tasting){
                if(hatchAge>=0 && (challenge>0 || habitat.trinket!=0)){
                    s.side=s.pendingSide;
                    Imprint(1,s.pendingSpeed>1.12f?0:s.pendingSpeed>.28f?2:1,.55f);
                }
                s.pendingSpeed=-1;
            }
            if(friend.life.pats>s.pats){
                s.pats=friend.life.pats;
                s.patSide=Clamp(s.patSide*.72f+lean,-2,2);
                Imprint(2,1,.47f);
            }
            s.wind=Max(0,s.wind-dt*.88f);
            if(!PrankStage){
                if(s.live){s.live=false;s.wait=Min(9,s.wait);}
                // A player may call her over before the first prank. Give
                // them time to play again when she returns. Otherwise the
                // portal flashes for a frame, then a rescue steals the tap.
                if(greeting && s.wait<8f)s.wait=8f;
            }else if(!s.live){
                s.wait-=dt;
                if(s.wait<=0 && hatchAge<0 && !tap.active && leadStar<0 && jump<=0)StartPrank();
            }
            if(s.live){
                s.elapsed+=dt;
                if(s.elapsed>=4.6f || s.rescue>=0 && s.elapsed-s.rescue>1.38f)s.live=false;
                else if(!s.hadSound && s.elapsed>2.54f && s.rescue<0){
                    s.hadSound=true;
                    Voice(FryVoice.Cue.Startled);
                    Signal(s.card==Prank.Faint?16:s.card==Prank.Giant?12:10,.55f);
                }
            }
            if(s.wind>0 && !showing)ScatterVisitors();
            if(s.live)StageVisitors();
        }

        void StartPrank(){
            var s=prank;
            if(s.seen==63)s.seen=0;
            uint key=LifePlan.Fold(friend.seed^(uint)(challenge*811+biome*701+s.pats*23+
                       friend.life.nature(friend)*113+s.seen*7));
            int id=(int)(key%6);
            for(int i=0;i<6 && ((s.seen&(1<<id))!=0 || id==s.last);i++)id=(id+1)%6;
            s.seen|=1<<id;s.card=(Prank)id;s.last=id;
            s.elapsed=0;s.rescue=-1;s.live=true;s.hadSound=false;
            s.wait=27+(key>>9)%19;
            rest=0;
            Signal(id==0?11:14,.51f);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            Debug.Log($"[Wild] {s.card} stage={challenge} habitat={biome}");
#endif
        }

        // The wind front reaches each animal at a slightly different moment.
        void ScatterVisitors(){
            int count=biome==1?shoals.Length:wildlife.Length;
            for(int j=0;j<count+(biome==0?hares.Length:0);j++){
                bool rabbit=j>=count;
                var body=biome==1?shoals[j]:rabbit?hares[j-count]:wildlife[j].body;
                if(!body.gameObject.activeSelf)continue;
                float t=Clamp01((1-prank.wind)*1.24f-.036f*j);
                float arc=4*t*(1-t),speed=prank.windDir*(.89f+.17f*(j%3));
                float y=rabbit?.44f:biome==1?.24f:.62f;
                body.localPosition+=new V(speed,y,.25f)*arc;
                body.localRotation*=Quaternion.Euler(-15*arc,0,29*speed*arc);
            }
        }

        float PrankFade=>prank.rescue<0?1:1-E(prank.elapsed-prank.rescue,0,.49f);
        static float LiftCurve(float t)=>E(t,1,2.47f)*(1-E(t,2.58f,3.42f));
        static float KickCurve(float t){
            float p=InverseLerp(2.54f,3.47f,t);
            return 4*p*(1-p);
        }

        void StageVisitors(){
            var s=prank;
            float t=s.elapsed;
            float free=s.rescue<0?0:Clamp01((t-s.rescue)/1.35f);
            float flight=4*free*(1-free);
            float lead=E(t,.02f,1.06f);
            float rise=LiftCurve(t);
            float outwards=s.card==Prank.Sneeze?KickCurve(t):0;
            var centre=petPos*FieldSize+V.forward*FieldDistance;
            bool giants=s.card==Prank.Giant;
            int count=giants?1:biome==1?3:5;
            // Start off to the sides of the stage. Never interpolate from behind the
            // player through their face. Return each actor to RangeStep at zero scale.
            for(int j=0;j<count;j++){
                bool bunny=biome==0 && (giants || s.card==Prank.Faint && j<2);
                var guest=biome==1?shoals[j]:bunny?hares[j]:wildlife[j].body;
                float dir=(j%2==0?1:-1)*s.side;
                float angle=(2*PI*j)/count+(s.card==Prank.Orbit?4.7f:1.1f)*t;
                float x=.65f*Cos(angle),y=.86f+.17f*Sin(6*t+j),z=.38f+.34f*Sin(angle);
                float size=bunny?.84f:biome==1?.58f:1.02f;
                switch(s.card){
                    case Prank.Airlift:
                        x*=.69f;y+=rise*.81f;break;
                    case Prank.Faint:
                        x=dir*(.57f+.13f*j);y=bunny?.105f*Abs(Sin(t*8)):.42f+.23f*Cos(t*3+j);
                        z=.01f+.13f*j;break;
                    case Prank.Sneeze:
                        x*=1+3*outwards;y+=outwards*1.42f;z+=outwards*1.8f;break;
                    case Prank.Giant:
                        x=.27f*dir;y=bunny?0:1.18f;z=1.52f;
                        size*=1+(bunny?5.7f:biome==1?3.8f:7)*rise;break;
                    case Prank.Orbit:
                        y=.7f+rise*.43f+.54f*Sin(angle);z=.27f+.67f*Sin(angle);break;
                    case Prank.Choir:
                        x=(j-(count-1)*.5f)*.49f;y=.88f+.41f*Max(0,Sin(t*7-j*1.71f));break;
                }
                float exit=E(t,3.31f,4.57f);
                float fly=1-lead+exit;
                x+=dir*3.17f*fly+prank.windDir*flight*1.93f;
                y+=flight*.95f+(bunny?0:.96f*fly);z+=fly*2.27f+flight*1.43f;
                float fade=E(t,0,.38f)*(1-E(t,4,4.57f))*(1-E(free,.54f,1));
                Scale(guest,size*fade);
                guest.localPosition=centre+new V(x,y,z);
                guest.localRotation=Quaternion.Euler(13*Sin(t*5+j),180+Atan2(x,Max(.41f,z))*Rad2Deg,
                    14*Cos(angle)+62*dir*(flight+outwards));
            }
        }

        // Apply after the procedural gait, before the touch target follows the face.
        // No displacement is written to the simulation or carried into the next frame.
        void ReactSurprise(){
            if(DailyLifeActive)return;
            var s=prank;
            if(Step!=Chapter.Hub || Frozen || showing || juggling || roaming || tasting || greeting || completed)return;
            float roll=0,leanBack=0,lift=0,stretch=1,yaw=0;
            if(s.live && PrankStage){
                float t=s.elapsed;
                float rise=LiftCurve(t),kick=KickCurve(t);
                switch(s.card){
                    case Prank.Airlift:
                        lift=rise*.81f;roll=rise*Sin(14*t)*23;stretch+=.16f*rise;break;
                    case Prank.Faint:
                        float lie=E(t,.8f,1.24f)*(1-E(t,2.54f,2.84f));
                        roll=lie*81;lift=.153f*lie+.49f*kick;stretch-=.23f*lie;break;
                    case Prank.Sneeze:
                        float inhale=E(t,.8f,2.47f)*(1-E(t,2.47f,2.72f));
                        stretch+=.39f*inhale-.26f*kick;leanBack=32*inhale-39*kick;lift=.31f*kick;break;
                    case Prank.Giant:
                        stretch-=.51f*rise;roll=6*Sin(26*t)*rise;leanBack=17*rise;break;
                    case Prank.Orbit:
                        yaw=s.rescue>=0?s.rescueYaw:720*E(t,.73f,3.69f);lift=rise*.51f;roll=rise*18;break;
                    case Prank.Choir:
                        lift=.37f*Max(0,Sin(t*7))*rise;roll=rise*22*Sin(t*7);break;
                }
                float release=PrankFade;
                lift*=release;roll*=release;leanBack*=release;stretch=Lerp(1,stretch,release);
                yaw*=release;
                if(s.rescue>=0){
                    float land=InverseLerp(.38f,1.22f,t-s.rescue);
                    lift+=.48f*4*land*(1-land);yaw+=360*E(land,0,1);
                }
            }else if(s.wind>0){
                float wave=Sin(PI*s.wind);
                roll=-s.side*prank.windDir*21*wave;lift=.28f*wave;stretch-=.16f*wave;
            }else if(s.patSide!=0 && interest<=0 && !shopping){
                roll=s.side*4.2f*s.patSide*Max(0,Sin(wanderTime*2));
            }else return;
            cub.localPosition+=V.up*(lift/FieldSize);
            cub.localRotation*=Quaternion.Euler(leanBack,yaw,s.side*roll);
            float width=1/Sqrt(stretch);
            cub.localScale=V.Scale(cub.localScale,new V(width,stretch,width));
        }
    }
}
