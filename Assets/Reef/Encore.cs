using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace Luma {
    public sealed partial class FirstLight {
        Transform encore,fanGroup,inkBurst,bleachers;
        float floodAt;
        readonly Transform[] chorusSeats=new Transform[12];
        readonly Transform[] posterStyles=new Transform[3],fanClubs=new Transform[11],wham=new Transform[2];
        float leadIn,beatAt,handUntil,waveStart,handBase,handLast,encoreLean;
        int cheers,spinWay,lastConductor;
        bool handRun;
        void BindEncore(){
            encore=circus.Find("Encore");
            bleachers=encore.Find("Bleachers");
            for(int i=0;i<chorusSeats.Length;i++)chorusSeats[i]=bleachers.Find("Guest"+i);
            for(int j=0;j<posterStyles.Length;j++)posterStyles[j]=encore.Find("Pop"+j);
            for(int j=0;j<fanClubs.Length;j++)fanClubs[j]=encore.Find("Club"+j);
            for(int j=0;j<wham.Length;j++)wham[j]=encore.Find("Wham"+j);
        }
        void NewStage(){
            cheers=0;spinWay=1;encoreLean=0;leadIn=1.08f;beatAt=-5;handUntil=-1;handRun=false;
            foreach(var t in fanClubs)Show(t,false);
            foreach(var t in posterStyles)Show(t,false);
            fanGroup=fanClubs[(int)pupil.plan.frame];
            inkBurst=posterStyles[(int)(pupil.plan.identity%3)];
            floodAt=-1;Show(bleachers,false);
            Show(fanGroup,true);Show(inkBurst,true);Show(encore,false);
        }
        bool CanConduct=>showing && big && castTime>1.1f && !Frozen && Step==Chapter.Hub;
        int CheerLine(){
            if(cheers==0)return castTime>6.5f?-1:80;
            return castTime-beatAt>2.3f?-1:89+(cheers-1)%3;
        }
        void JumpTogether(int side){
            if(!CanConduct || castTime-beatAt<.59f)return;
            friend.life.encores++;cheers++;beatAt=castTime;spinWay=side!=0?side:-spinWay;
            if(cheers==3)floodAt=castTime;
            Signal(cheers%3==0?13:cheers%3==2?16:9,cheers%3==0?.77f:.65f);
        }
        // Require a continuous motion. Hand takeover, a lost frame, and rejoining
        // on the other side do not supply the missing travelling distance.
        void Conduct(bool valid,V tip){
            if(vast || !CanConduct || !valid || tip.z<.18f || tip.z>.99f ||
                Abs(tip.x)>.66f || Abs(tip.y-eyeY+.16f)>.433f){
                handRun=false;return;
            }
            if(!handRun || castTime>handUntil || Abs(handLast-tip.x)>.11f || castTime-waveStart>.75f){
                waveStart=castTime;handBase=tip.x;handRun=true;
            }
            handLast=tip.x;handUntil=castTime+.083f;
            if(Abs(tip.x-handBase)>.173f){
                JumpTogether(tip.x<handBase?-1:1);
                handRun=false;
            }
        }
        float JumpShape(){
            return !big || cheers==0?0:Bell(castTime-beatAt,.074f,.663f)*(cheers%3==0?1.39f:1);
        }
        // The third call brings the entire cast out around the player.
        // Seats stay fixed in world space. Only performers move, never the view.
        void StandingOvation(){
            if(floodAt<0)return;
            Show(bleachers,true);
            float unit=1/circus.localScale.x;
            bleachers.localScale=V.one*unit;
            bleachers.localPosition=-circus.localPosition*unit;
            float elapsed=castTime-floodAt;
            int offset=(int)(pupil.plan.identity%12);
            int stride=(pupil.plan.identity&128)==0?7:5;
            for(int i=0;i<12;i++){
                int rank=i/2;
                int side=i%2==0?1:-1;
                int index=(offset+stride*i)%12;
                var fan=chorusSeats[index];
                float salt=2*PI*pupil.plan.Gene(365+i);
                float age=elapsed-rank*.103f;
                float entrance=SmoothStep(0,1,age/.48f);
                float delay=rank*.052f+(spinWay==side?0:.112f);
                float beat=castTime-beatAt-delay;
                float wave=Bell(beat,0,.71f);
                float bump=Bell(age,0,.66f);
                float sway=Sin(2*castTime+salt);
                float scale=1.43f+.27f*Cos(salt)+.23f*wave;
                float bearing=side*(39+26*rank+1.21f*sway);
                float radius=3.11f+.31f*Sin(salt)-.19f*bump;
                float y=GroundDrop-.12f+.31f*Cos(salt)+.14f*sway;
                y+=.29f*wave+.56f*bump;
                float theta=bearing*Deg2Rad;
                fan.localPosition=new V(radius*Sin(theta),Lerp(.04f,y,entrance),radius*Cos(theta));
                float turn=cheers%3==0?360*SmoothStep(0,1,beat/.69f):0;
                fan.localRotation=Quaternion.Euler(6*Cos(beat*3+salt),bearing+11*sway,spinWay*(turn+wave*21)+sway*14);
                Scale(fan,scale*entrance);
            }
        }
        void StageShow(){
            float t=castTime-leadIn;
            if(t<-.2f){Show(encore,false);return;}
            Show(encore,true);StandingOvation();
            float age=castTime-beatAt;
            bool final=cheers>0 && cheers%3==0;
            float lift=JumpShape();
            float flash=Bell(age,0,.81f), landing=Bell(t,-.17f,.86f);
            float rush=Max(flash,landing);
            float raise=SmoothStep(0,1,(t+.20f)/.44f);
            float slow=Sin(t*1.67f+pupil.plan.Gene(264)*PI);
            // These pieces are behind the star, fixed to the set in metres.
            // Scale from the actual distance, so both a tall and a tiny family fit.
            float s=Clamp(viewDepth/fullSize,1.04f,1.75f);
            float sheet=raise*(.57f+Min(.12f,(s-1)*.35f)+rush*.168f+.016f*slow);
            inkBurst.localPosition=new V(0,-.144f,.055f);
            inkBurst.localScale=V.one*Max(.002f,sheet);
            inkBurst.localRotation=Quaternion.Euler(2,3.1f*slow,6*slow+spinWay*lift*9);
            for(int r=0;r<2;r++){
                float speed=r==0?1.05f:1.27f;
                float u=Clamp01((Min(age,t+.155f)-r*.12f)/speed);
                var notes=wham[r];
                var q=SmoothStep(0,1,u);
                float span=.29f+q*(final?.97f:.69f);
                Scale(notes,Sin(PI*u)*span);
                notes.localRotation=Quaternion.Euler(7*slow,0,(r==0?1:-1)*(q*65+cheers*31));
                notes.localPosition=new V(0,0,-.08f-.24f*q);
            }
            for(int i=0;i<6;i++){
                int row=i/2;
                int side=i%2==0?-1:1;
                float delay=(row*.078f+(side==spinWay?.08f:0));
                float u=SmoothStep(0,1,(t+.135f-delay)/.4f);
                float hop=Bell(age-delay,0,.65f);
                var fan=fanGroup.GetChild(i);
                float jitter=Sin(3.54f*t+i*1.31f);
                float x=.468f+.094f*Cos(row*1.97f)+.035f*jitter;
                float y=-.227f+row*.294f+.022f*Sin(t*2.83f+2*i);
                x+=.061f*hop+Min(.24f,(s-1)*.31f);
                y+=hop*(final?.186f:.119f)+.102f*landing;
                // Fans have no hit boxes. The face and both eyes stay unobstructed.
                float depth=-.086f-.121f*row-.052f*hop;
                fan.localPosition=new V(side*x*u,y*u,depth*u);
                fan.localRotation=Quaternion.Euler(-13*hop,-side*(13+jitter*19),
                    16*jitter+side*(14+17*hop)+360*spinWay*(final?SmoothStep(0,1,(age-delay)/.63f):0));
                Scale(fan,(.432f+.083f*Sin(3*i)+hop*.173f)*u);
            }
        }
    }
}
