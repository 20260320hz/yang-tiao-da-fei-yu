using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace Luma {
    public sealed partial class FirstLight {
        Transform journal,inscriptions;
        readonly Transform[] wordsInBook=new Transform[85];
        readonly Transform[,] counters=new Transform[9,10];
        bool OwnPet=>friend!=null && friend.origin!=0 && !teaching && waiting==null;
        int OfferedPrize=>Step==Chapter.Hub?StoredPrize:
            Step==Chapter.Result && duel!=null && duel.Finished && Toast && enemy!=null?Chronicle.Prize(enemy):0;
        bool CanFuse=>OwnPet && OfferedPrize>0 && friend.primary!=OfferedPrize;
        void BindJournal(Transform desk){
            journal=desk.Find("Journal");inscriptions=journal.Find("Words");
            for(int j=8;j<85;j++)wordsInBook[j]=inscriptions.Find("Word"+j);
            for(int i=0;i<9;i++)for(int n=0;n<10;n++)counters[i,n]=journal.Find("Digit"+i+"_"+n);
        }
        void JournalPage(){
            Show(journal,true);
            journal.localPosition=new V(0,eyeY,.96f);
            for(int i=8;i<85;i++)if(wordsInBook[i])Show(wordsInBook[i],false);
            for(int k=0;k<9;k++)for(int j=0;j<10;j++)Show(counters[k,j],false);
            void Line(int id,float y,float scale=1,float x=0){
                var t=wordsInBook[id];Show(t,true);t.localPosition=new V(x,y,0);
                t.localScale=V.one*scale;
            }
            var life=friend.life;
            int titleId=life.title(friend);
            Line(8+titleId,.246f,1.19f);
            Line(22+titleId,.156f);
            Line(36+FryTemper.Kind(friend),.076f);
            Line(42+friend.anomaly,-.004f);
            Line(58+friend.primary,-.084f);
            Line(CanFuse?48+OfferedPrize:Step==Chapter.Result && Toast?70:
                life.fuel==0 && friend.anomaly==0?69:friend.primary==0?48:71,-.164f);
            Line(68,-.245f);
            void Tally(int column,int value){
                float x=(column-1)*.184f;
                value=Min(value,999);
                for(int j=0;j<3;j++){
                    var digit=counters[column*3+j,value%10];Show(digit,true);
                    digit.localPosition=new V(x+.062f-.033f*j,-.245f,-.013f);
                    digit.localScale=new V(.72f,1.14f,1);value/=10;
                }
            }
            Tally(0,life.wins);Tally(1,life.losses);Tally(2,life.draws);
        }
        void OpenBook(float t){
            if(Frozen || !OwnPet || (Step!=Chapter.Hub && Step!=Chapter.Result))return;
            SetMenu(Desk.Journal,t);JournalPage();
        }
        void ApplyDiscovery(bool fuse,float t){
            if(menu!=Desk.Journal || !OwnPet)return;
            if(fuse){
                if(!CanFuse)return;
                int id=OfferedPrize;
                if(!Chronicle.Fuse(friend,id))return;
                prizeBag&=~(1<<id);
            }else if(!friend.life.Roll(friend))return;
            SetMenu(Desk.Play,t);
            if(Step==Chapter.Result)GoHome(t);
            pupil=mannequin=null;lastGarden=-1;rest=0;
            exhibit=0;flare=1.4f;echoTime=1.52f;
            PopMolt();Signal(13,.75f);SaveLab(Chapter.Hub);
        }
        void IdleTrick(float t){
            // Let the player turn the creature in peace before it acts on its own.
            if(exhibit<.98f || flare>0 || interest>0 || Abs(DeltaAngle(yawPet,displayHeading))>6)return;
            float p=Repeat(t+friend.Allele(304)*4,4.6f);
            float w=Bell(p,0,1.63f),q=Sin(p*PI*3)*w;
            float yaw=0,tilt=0,bob=0,lean=0;
            switch(friend.life.nature(friend)){
                case 0:yaw=54*w;tilt=q*13;lean=.038f*w;break;
                case 1:bob=.033f*Abs(q);tilt=19*q;lean=-.095f*w;break;
                case 2:bob=.023f*Abs(q);yaw=19*q;tilt=-8*w;break;
                case 3:yaw=360*SmoothStep(0,1,p/1.63f);bob=.093f*w;break;
                case 4:tilt=7*w;yaw=22*q;break;
                case 5:lean=-.082f*Bell(p,.22f,.87f);bob=.051f*Bell(p,.18f,.77f);tilt=12*q;break;
            }
            cub.localPosition+=new V(0,bob,lean);
            cub.localRotation*=Quaternion.Euler(0,yaw,tilt);
            if(friend.life.nature(friend)==4)cub.localScale=V.Scale(cub.localScale,new V(1+.17f*w,1-.25f*w,1));
        }
    }
}
