using UnityEngine;
using V=UnityEngine.Vector3;
using static UnityEngine.Mathf;
namespace Luma {
    public sealed partial class FirstLight {
        readonly Transform[] snacks=new Transform[6],venues=new Transform[3];
        static readonly int[] recipes={7,3,2,4,0,6};
        Transform pantry,weather;
        int pickedSnack=-1;
        bool shopping,mixing,orchard;
        int OrchardSlot{get;set;}=2;
        int ingredient=-1,dishLabel;
        float dishTime;
        V ingredientStart;
        float lureSide,lureHeight,reachAmount,launchSize,ingredientSize;
        // An unordered pair has one nickname. Eating order still feeds two real growth records.
        static int DishLabel(int a,int b){
            int i=Min(a,b);
            return 75+i*(11-i)/2+Max(a,b)-i-1;
        }
        int gripId=-1,gripped=-1;
        V pressSite,original,releaseSpeed;
        float releaseClock;
        bool HoldingFood=>shopping && gripped>=0;
        void DropFood(){
            gripId=gripped=-1;
            releaseSpeed=V.zero;
        }
        void TrackFood(V p,V travelled,float dt){
            var snack=snacks[gripped];
            dt=Max(.005f,dt);
            V speed=travelled/dt;
            releaseSpeed=V.Lerp(releaseSpeed,V.ClampMagnitude(speed,3.25f),1-Exp(-25*dt));
            releaseClock=Time.unscaledTime;
            snack.localPosition=p;
            snack.localRotation=Quaternion.Euler(9*releaseSpeed.z,-14*releaseSpeed.x,-17*releaseSpeed.x);
        }
        void Carry(int finger,int target,V point,bool begin,bool cancel,bool end){
            if(!shopping || Frozen || cancel){if(finger==gripId)DropFood();return;}
            if(begin && !HoldingFood && target>=SnackBase && target<SnackBase+6 &&
                (!orchard || target==SnackBase+OrchardSlot) && point.sqrMagnitude>.0001f){
                gripId=finger;gripped=target-SnackBase;
                releaseSpeed=V.zero;
                pressSite=pantry.InverseTransformPoint(point);original=snacks[gripped].localPosition;
            }
            if(gripId!=finger || gripped<0)return;
            if(point.sqrMagnitude>.0001f){
                var p=original+V.ClampMagnitude(pantry.InverseTransformPoint(point)-pressSite,1.18f);
                p.z=Clamp(p.z,orchard?.33f:.48f,2.25f);
                TrackFood(p,p-snacks[gripped].localPosition,Time.unscaledDeltaTime);
            }
            if(end)gripId=gripped=-1;
        }
        const int SnackBase=1300;
        void BindPantry(){
            pantry=wilds.Find("Pantry");
            weather=F("Voyage/Forum/Weather");
            for(int j=0;j<6;j++)snacks[j]=pantry.Find("Snack"+j);
            for(int j=0;j<3;j++)venues[j]=weather.Find("Set"+(j+1));
        }
        void ClearSnacks(){
            if(orchard){Show(finds,false);wandering=-1;}
            lureSide=lureHeight=reachAmount=0;
            ResetOrchardInput();
            shopping=mixing=orchard=false;DropFood();pickedSnack=ingredient=-1;
            if(pantry)Show(pantry,false);
        }
        void Serve(){
            if(!CanTaste || shopping)return;
            ResetOrchardInput();
            shopping=true;mixing=false;DropFood();ingredient=-1;rest=0;Show(finds,false);Show(nuzzle,false);
            Decorate(false);Show(pantry,true);Arrange();
        }
        bool BeginOrchard(){
            if(!CanTaste || shopping)return false;
            InterruptDailyLife();
            orchard=true;OrchardSlot=2;firstThrowAt=wanderTime;
            windAt=wanderTime-2;
            wandering=-1;
            foreach(var item in charms)Show(item,false);
            Serve();
            Voice(FryVoice.Cue.Hungry);
            return true;
        }
        void Arrange(float dt=0){
            // Frame the diner between the columns, even if a chase ended at the edge.
            if(pupil==null || pupil.gene!=friend)pupil=new TideDuel.Swimmer(friend,0);
            // The eyes turn first. Short legs take several more steps to catch
            // up, so quickly swapping hands sends the fry skidding after lunch.
            V bait=HoldingFood?snacks[gripped].localPosition:new V(orchard?.092f:0,.88f,0);
            float baitDirectionX=Clamp(bait.x*2.35f,-1,1);
            float high=Clamp((bait.y-.76f)*2,-1,1);
            lureSide=Lerp(lureSide,baitDirectionX,1-Exp(-17*dt));
            lureHeight=Lerp(lureHeight,high,1-Exp(-13*dt));
            reachAmount=MoveTowards(reachAmount,HoldingFood?1:0,dt*5);
            V goal=new V(.59f*lureSide,0,-.33f)*reachAmount/FieldSize;
            float stride=Min(1,V.Distance(petPos,goal)*9);
            petPos=V.MoveTowards(petPos,goal,dt*Lerp(1.23f,.61f,reachAmount));
            yawPet=MoveTowardsAngle(yawPet,180+5*Sin(2*wanderTime)-24*lureSide,310*dt);
            runSpeed=stride;PoseCub(pupil,wanderTime,dt);Show(nuzzle,false);
            if(cubSockets.display.young){
                float beg=.72f+.28f*Sin(wanderTime*13);
                cubSockets.display.ReachFood(lureSide,lureHeight,reachAmount*beg,0);
            }
            Show(pantry,true);
            for(int j=0;j<6;j++){
                var s=snacks[j];
                if(orchard && j!=OrchardSlot){Show(s,false);continue;}
                Show(s,true);
                if(j==gripped)continue;
                int side=j<3?-1:1;
                float t=wanderTime+2*j;
                s.localPosition=new V((.491f+.011f*Sin(t))*side,GroundDrop+.207f-.38f*(j%3)+.012f*Sin(t),1.69f);
                s.localRotation=Quaternion.Euler(8*Sin(t),side*15+11*Cos(t),11*Sin(t*1.7f));
                s.localScale=V.one*.907f;
                if(j==ingredient){
                    s.localPosition=new V(0,GroundDrop+.043f+.023f*Sin(t*3),1.4f);
                    s.localRotation=Quaternion.Euler(5,28*Sin(t*2),9*Cos(t*3));
                    s.localScale=V.one*.82f;
                }
                if(orchard){
                    s.localPosition=new V(.092f,GroundDrop-.103f+.009f*Sin(t*2.3f),.351f);
                    s.localScale=V.one*(.344f+.017f*Sin(t*4));
                }
                float gust=FoodWind;
                s.localPosition+=new V(gust*(orchard?.052f:.16f),.07f*Abs(gust),.12f*Abs(gust));
                s.localRotation*=Quaternion.Euler(0,0,-40*gust);
            }
            if(!orchard)return;
            Show(finds,true);
            finds.localPosition=snacks[OrchardSlot].localPosition;
            finds.localScale=V.one*(HoldingFood?.34f:.352f+.044f*Sin(4*wanderTime));
            finds.localRotation=Quaternion.identity;
            glint.localRotation=Quaternion.Euler(0,0,(HoldingFood?185:42)*wanderTime);
        }
        int FoodId(Transform hit){
            if(!shopping || Frozen || !hit || !pantry.gameObject.activeInHierarchy || !hit.gameObject.activeInHierarchy)return -1;
            for(int i=0;i<6;i++)if(hit==snacks[i])return SnackBase+i;
            return -1;
        }
        void ThrowSnack(int id){
            int slot=id-SnackBase;
            if(!shopping || !CanTaste || slot<0 || slot>=6 ||
                (orchard && (slot!=OrchardSlot || wanderTime<firstThrowAt)))return;
            if(mixing && challenge==0){
                if(ingredient==slot){ingredient=-1;DropFood();Signal(8,.38f);return;}
                if(ingredient<0){ingredient=slot;DropFood();Signal(13,.51f);return;}
                ingredientStart=snacks[ingredient].localPosition;
                ingredientSize=snacks[ingredient].localScale.x;
            }
            if(Time.unscaledTime-releaseClock>.13f)releaseSpeed=V.zero;
            RememberToss(Min(3.25f,releaseSpeed.magnitude),snacks[slot].localPosition.x);
            shopping=false;gripId=gripped=-1;pickedSnack=slot;
            offered=recipes[slot];approaching=0;
            launchSize=snacks[slot].localScale.x;
            heldStart=snacks[slot].localPosition;homePose=petPos;homeLook=yawPet;homeSpeed=runSpeed;
            for(int j=0;j<6;j++)Show(snacks[j],j==slot || j==ingredient);
            rest=interest=0;copying=false;leadStar=-1;
            Signal(14,.61f);
        }
        void SnackMotion(V mouth,float u,float fly){
            Show(pantry,true);
            var s=snacks[pickedSnack];
            float airtime=4*fly*(1-fly);
            V arc=new V(.123f*releaseSpeed.x,Clamp(.44f+.13f*releaseSpeed.y,.13f,.83f),.11f*releaseSpeed.z);
            V centre=V.Lerp(heldStart,mouth,fly)+arc*airtime;
            s.localRotation=Quaternion.Euler(-180*fly*releaseSpeed.z,270*fly,12+fly*(360+140*releaseSpeed.x));
            float phase=fly*PI*3,orbit=ingredient<0?0:.232f*airtime;
            V curl=new V(orbit*Cos(phase),orbit*Sin(phase),0);
            s.localPosition=centre+curl;
            float size=ingredient<0?.72f:.54f;
            s.localScale=V.one*(Lerp(launchSize,size,Clamp01(2*fly))*BiteScale(s.localPosition,mouth,u));
            if(ingredient<0)return;
            var second=snacks[ingredient];
            second.localPosition=V.Lerp(ingredientStart,mouth,fly)+arc*airtime-curl;
            second.localRotation=Quaternion.Euler(0,-360*fly,-25*Sin(phase));
            second.localScale=V.one*(Lerp(ingredientSize,size,Clamp01(2*fly))*BiteScale(second.localPosition,mouth,u));
        }
        void RestoreTable(){
            ClearSnacks();Decorate(true);
            foreach(var item in oldDecor)if(item)Show(item,false);
            lastGarden=-1;
        }
        void Stadium(float clock){
            int show=duel.climate;
            Show(weather,show!=0);
            if(show==0)return;
            for(int k=0;k<3;k++)Show(venues[k],k==show-1);
            var arch=venues[show-1];
            float wave=TideDuel.Pulse(clock);
            arch.GetChild(0).localPosition=V.up*(.028f+.036f*wave);
            // Venue names yield to the opponent introduction and live calls.
            // Wait for a quiet moment in the same central line of sight.
            if(!duel.Finished && clock-duel.called>=CallDuration && clock>=CallDuration &&
               (clock<3.4f || wave>.36f)){
                ClearBooth();
                Slip(47+show+(clock<3.4f?0:3),0,.171f,.69f);
            }
            for(int k=0;k<16;k++){
                var prop=arch.GetChild(k+1);
                float phase=Repeat(clock*(show==1?.15f:show==2?.34f:.62f)+k*.618f,1);
                float a=k*2*PI/16+(show==2?clock*.71f:clock*.15f);
                float r=2.36f+.28f*Cos(k*11+clock);
                float y=show==1?1.2f+.6f*Sin(2*PI*phase):show==2?phase*2.12f:2.75f*(1-phase);
                prop.localPosition=new V(r*Cos(a),y,r*Sin(a));
                prop.localRotation=Quaternion.Euler(k*11+phase*270,a*Rad2Deg,phase*160);
                float fade=show==1?1:Sin(PI*phase);
                // Keep drifting scenery behind the fighters, not across their faces.
                fade*=SmoothStep(0,1,InverseLerp(-.22f,1.45f,prop.localPosition.z));
                prop.localScale=V.one*fade*(.57f+.16f*wave);
            }
        }
    }
    public sealed partial class TideDuel {
        public readonly int climate;
        public static float Pulse(float t){
            if(t<3.5f)return 0;
            return Sin(PI*Clamp01(Repeat(t-3.5f,4.37f)/1.37f));
        }
    }
}
