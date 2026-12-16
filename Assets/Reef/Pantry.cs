using UnityEngine;
using V=UnityEngine.Vector3;
using static UnityEngine.Mathf;
namespace Luma {
    public sealed partial class FirstLight {
        readonly Transform[] snacks=new Transform[6],venues=new Transform[3];
        static readonly int[] recipes={7,3,2,4,0,6};
        Transform pantry,weather;
        int pickedSnack=-1;
        bool shopping;
        int gripId=-1,gripped=-1;
        V pressSite,original;
        void Carry(int finger,int target,V point,bool begin,bool cancel,bool end){
            if(!shopping || Frozen || cancel){gripId=gripped=-1;return;}
            if(begin && gripId<0 && target>=SnackBase && target<SnackBase+6 && point.sqrMagnitude>.0001f){
                gripId=finger;gripped=target-SnackBase;
                pressSite=pantry.InverseTransformPoint(point);original=snacks[gripped].localPosition;
            }
            if(gripId!=finger || gripped<0)return;
            if(point.sqrMagnitude>.0001f){
                var p=original+V.ClampMagnitude(pantry.InverseTransformPoint(point)-pressSite,.81f);
                p.z=Clamp(p.z,.71f,2.25f);
                snacks[gripped].localPosition=p;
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
            shopping=false;gripId=gripped=pickedSnack=-1;
            if(pantry)Show(pantry,false);
        }
        void Serve(){
            if(!CanTaste || shopping)return;
            shopping=true;gripId=gripped=-1;rest=0;Show(finds,false);Show(nuzzle,false);
            Decorate(false);Show(pantry,true);Arrange();
        }
        void Arrange(){
            Show(pantry,true);Show(nuzzle,false);
            for(int j=0;j<6;j++){
                var s=snacks[j];Show(s,true);
                if(tap.active)continue;
                gripId=gripped=-1;
                int side=j<3?-1:1;
                float t=wanderTime+2*j;
                s.localPosition=new V((.438f+.037f*Sin(t))*side,GroundDrop+.395f-.414f*(j%3)+.024f*Sin(t),1.69f);
                s.localRotation=Quaternion.Euler(8*Sin(t),side*15+11*Cos(t),11*Sin(t*1.7f));
                s.localScale=V.one*.907f;
            }
        }
        int FoodId(Transform hit){
            if(!shopping || Frozen || !pantry.gameObject.activeInHierarchy)return -1;
            for(int i=0;i<6;i++)if(hit==snacks[i])return SnackBase+i;
            return -1;
        }
        void ThrowSnack(int id){
            int slot=id-SnackBase;
            if(!shopping || !CanTaste || slot<0 || slot>=6)return;
            shopping=false;gripId=gripped=-1;pickedSnack=slot;
            offered=recipes[slot];approaching=0;
            heldStart=snacks[slot].localPosition;homePose=petPos;homeLook=yawPet;homeSpeed=runSpeed;
            for(int j=0;j<6;j++)Show(snacks[j],j==slot);
            rest=interest=0;copying=false;leadStar=-1;
            Signal(14,.61f);
        }
        void SnackMotion(){
            if(pickedSnack<0)return;
            Show(finds,false);Show(pantry,true);
            var s=snacks[pickedSnack];
            s.localPosition=finds.localPosition;s.localRotation=finds.localRotation;
            s.localScale=finds.localScale;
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
