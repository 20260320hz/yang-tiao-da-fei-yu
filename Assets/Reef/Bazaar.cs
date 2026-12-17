using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
namespace Luma {
    public sealed partial class FirstLight {
        Transform booth;
        public const int SlipCount=90;
        readonly Transform[] slips=new Transform[SlipCount];
        int stock;
        float stolen=-30;
        float cosmic,miniature;
        bool vast,pocketSize;
        void BindBooth(Transform desk){
            booth=desk.Find("Booth");
            for(int i=8;i<SlipCount;i++)slips[i]=booth.Find("Slip"+i);
        }
        void ClearBooth(){
            for(int i=8;i<SlipCount;i++)if(slips[i])Show(slips[i],false);
            booth.localPosition=new V(0,eyeY,.96f);
            Show(booth,true);
        }
        Transform Slip(int id,float x,float y,float size){
            var label=slips[id];
            Show(label,true);
            label.localPosition=new V(x,y,0);label.localScale=V.one*size;
            label.localRotation=Quaternion.identity;
            return label;
        }
        bool CanBuy=>friend.Deals<3 && friend.life.tickets>0;
        void Stock(){
            ClearBooth();
            Slip(8,0,.267f,1.1f);
            Slip(12+stock,0,.165f,.88f);
            Slip(18+stock,0,.092f,1);
            Slip(friend.Pact(stock)?29:friend.Deals==3?10:CanBuy?9:11,0,.012f,1);
            Slip(30+Min(4,friend.life.tickets),-.404f,.167f,.49f);
            int n=0;
            for(int j=0;j<6;j++)if(friend.Pact(j)){
                // Standalone labels are shared. The focussed item already appears above.
                if(j!=stock)Slip(12+j,.235f*(n-1),-.081f,.419f);
                else Slip(28,.235f*(n-1),-.081f,.419f);
                n++;
            }
            if(n==0)Slip(27,0,-.081f,.64f);
            if(friend.Combo>0)Slip(23+friend.Combo,0,-.155f,.94f);
        }
        void Trade(int k,float t){
            if(!OwnPet)return;
            if(k==49 && menu==Desk.Journal){
                stock=(int)(LifePlan.Fold(friend.seed+(uint)friend.life.played*431)%6);
                SetMenu(Desk.Trade,t);Stock();return;
            }
            if(menu!=Desk.Trade)return;
            if(k==45){SetMenu(Desk.Journal,t);JournalPage();return;}
            if(k==52)stock=(stock+1)%6;
            else if(k==50 && CanBuy && !friend.Pact(stock)){
                friend.pacts|=(byte)(1<<stock);
                friend.life.tickets--;Signal(13,.63f);
            }else if(k==51 && friend.Pact(stock)){
                friend.pacts&=(byte)~(1<<stock);Signal(8,.43f);
            }else return;
            pupil=mannequin=null;Layout(t);Stock();
            if(Step==Chapter.Hub)SaveLab(Chapter.Hub);
        }
        void StealCard(float time){
            float age=time-stolen;
            if(age<0 || age>=4.5f || Frozen || Step!=Chapter.Result)return;
            // Independent theatre prop. Never move a real control or rewrite the bout.
            ClearBooth();
            float arrive=SmoothStep(0,1,age/.78f);
            float turn=SmoothStep(0,1,(age-1.13f)/.56f);
            float leave=SmoothStep(0,1,(age-3.79f)/.68f);
            float power=arrive*(1-leave);
            int label=duel.Draw?40:Toast?38:36;
            var prop=Slip(label+(turn>.5f?1:0),Lerp(.301f,0,power),
                Lerp(.277f,.105f,power)+.04f*Bell(age,1,1.9f),.95f*(1-leave));
            prop.localRotation=Quaternion.Euler(0,180*(turn>.5f?turn-1:turn),power*11*Sin(age*6));
            cub.localRotation*=Quaternion.Euler(-31*power,34*Sin(age*6)*power,16*power);
            cub.localPosition+=V.up*.128f*Bell(age,.9f,1.82f);
            if(age>2.4f)Slip(45,0,.216f,.84f*(1-leave));
        }
        void Gag(float time){
            if(Frozen || Step!=Chapter.Result || time-stolen<4.5f)return;
            stolen=time;Signal(16,.75f);
        }
        void ResetExtreme(){
            cosmic=miniature=0;vast=pocketSize=false;
        }
        void ChangeSize(bool skyward){
            if(!showing || Frozen || big!=skyward)return;
            if(big)vast=!vast;else pocketSize=!pocketSize;
            Signal(big?13:14,.64f);
        }
    }
}
