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
        void TrackFood(V p){
            var snack=snacks[gripped];
            float dt=Max(.005f,Time.unscaledDeltaTime);
            V speed=(p-snack.localPosition)/dt;
            releaseSpeed=V.Lerp(releaseSpeed,V.ClampMagnitude(speed,3.25f),1-Exp(-25*dt));
            releaseClock=Time.unscaledTime;
            snack.localPosition=p;
            snack.localRotation=Quaternion.Euler(9*releaseSpeed.z,-14*releaseSpeed.x,-17*releaseSpeed.x);
        }
        void Carry(int finger,int target,V point,bool begin,bool cancel,bool end){
            if(!shopping || Frozen || cancel){if(finger==gripId)DropFood();return;}
            if(begin && !HoldingFood && target>=SnackBase && target<SnackBase+6 && point.sqrMagnitude>.0001f){
                gripId=finger;gripped=target-SnackBase;
                releaseSpeed=V.zero;
                pressSite=pantry.InverseTransformPoint(point);original=snacks[gripped].localPosition;
            }
            if(gripId!=finger || gripped<0)return;
            if(point.sqrMagnitude>.0001f){
                var p=original+V.ClampMagnitude(pantry.InverseTransformPoint(point)-pressSite,1.18f);
                p.z=Clamp(p.z,orchard?.33f:.48f,2.25f);
                TrackFood(p);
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
            shopping=mixing=orchard=false;DropFood();pickedSnack=ingredient=-1;
            if(pantry)Show(pantry,false);
        }
        void Serve(){
            if(!CanTaste || shopping)return;
            shopping=true;mixing=false;DropFood();ingredient=-1;rest=0;Show(finds,false);Show(nuzzle,false);
            Decorate(false);Show(pantry,true);Arrange();
        }
        bool BeginOrchard(){
            if(!CanTaste || shopping)return false;
            orchard=true;OrchardSlot=2;
            windAt=wanderTime-2;
            wandering=-1;
            foreach(var item in charms)Show(item,false);
            Serve();
            return true;
        }
        void Arrange(float dt=0){
            // Frame the diner between the columns, even if a chase ended at the edge.
            if(pupil==null || pupil.gene!=friend)pupil=new TideDuel.Swimmer(friend,0);
            float stride=Min(1,petPos.magnitude*6);
            petPos=V.MoveTowards(petPos,V.zero,1.23f*dt);
            float follow=HoldingFood?snacks[gripped].localPosition.x:orchard?.14f:0;
            yawPet=MoveTowardsAngle(yawPet,180+9*Sin(2*wanderTime)-35*follow,475*dt);
            runSpeed=stride;PoseCub(pupil,wanderTime,dt);Show(nuzzle,false);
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
                    s.localPosition=new V(.14f,GroundDrop-.147f+.013f*Sin(t*2.3f),.51f);
                    s.localScale=V.one*(.49f+.025f*Sin(t*4));
                }
                float gust=FoodWind;
                s.localPosition+=new V(gust*(orchard?.085f:.16f),.07f*Abs(gust),.12f*Abs(gust));
                s.localRotation*=Quaternion.Euler(0,0,-40*gust);
            }
            if(!orchard)return;
            Show(finds,true);
            finds.localPosition=snacks[OrchardSlot].localPosition;
            finds.localScale=V.one*(HoldingFood?.44f:.51f+.044f*Sin(4*wanderTime));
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
            if(!shopping || !CanTaste || slot<0 || slot>=6 || (orchard && slot!=OrchardSlot))return;
            if(mixing && challenge==0){
                if(ingredient==slot){ingredient=-1;DropFood();Signal(8,.38f);return;}
                if(ingredient<0){ingredient=slot;DropFood();Signal(13,.51f);return;}
                ingredientStart=snacks[ingredient].localPosition;
            }
            if(Time.unscaledTime-releaseClock>.13f)releaseSpeed=V.zero;
            RememberToss(Min(3.25f,releaseSpeed.magnitude),snacks[slot].localPosition.x);
            shopping=false;gripId=gripped=-1;pickedSnack=slot;
            offered=recipes[slot];approaching=0;
            heldStart=snacks[slot].localPosition;homePose=petPos;homeLook=yawPet;homeSpeed=runSpeed;
            for(int j=0;j<6;j++)Show(snacks[j],j==slot || j==ingredient);
            rest=interest=0;copying=false;leadStar=-1;
            Signal(14,.61f);
        }
        void SnackMotion(){
            if(pickedSnack<0)return;
            Show(finds,false);Show(pantry,true);
            var s=snacks[pickedSnack];
            s.localPosition=finds.localPosition;s.localRotation=finds.localRotation;
            s.localScale=finds.localScale;
            float u=Clamp01(approaching/1.08f);
            if(orchard || releaseSpeed.sqrMagnitude>.0144f){
                // Guided catch. The arm controls the arc and spin. Even a slow
                // release clears the player and lands on the chasing creature.
                V mouth=petPos*FieldSize+new V(0,.405f,FieldDistance-.175f);
                float airtime=4*u*(1-u);
                V arc=new V(.123f*releaseSpeed.x,Clamp(.48f+.13f*releaseSpeed.y,.13f,.86f),.13f*releaseSpeed.z);
                s.localPosition=V.Lerp(heldStart,mouth,u)+arc*airtime;
                s.localRotation=Quaternion.Euler(-180*u*releaseSpeed.z,270*u,12+u*(360+140*releaseSpeed.x));
                s.localScale*=Lerp(orchard?.49f:.91f,1,SmoothStep(0,1,u*2));
            }
            if(ingredient<0)return;
            var second=snacks[ingredient];
            float phase=u*PI*3,orbit=.265f*Sin(PI*u);
            V curl=new V(orbit*Cos(phase),orbit*Sin(phase),0);
            var centre=s.localPosition;
            s.localPosition+=curl;
            second.localPosition=centre-curl+(ingredientStart-heldStart)*(1-SmoothStep(0,1,u));
            second.localRotation=Quaternion.Euler(0,-360*u,-25*Sin(phase));
            second.localScale=s.localScale*=.75f;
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
            if(!duel.Finished && (clock<3.15f || wave>.36f)){
                ClearBooth();
                Slip(47+show+(clock<3.15f?0:3),0,.448f,.92f);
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
                if(prop.localPosition.z<-.4f)fade*=.27f;
                prop.localScale=V.one*fade*(.83f+.24f*wave);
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
