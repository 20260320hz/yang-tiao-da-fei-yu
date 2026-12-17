using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace Luma {
    public sealed partial class FirstLight {
        const int ResultPet=1190,ResultPrize=1191;
        Transform resultShelf,resultPet,resultPrize,resultFace,resultCue,resultPaw,resultHeart,resultOrbit;
        readonly Transform[] resultGrafts=new Transform[18];
        float petRadius,prizeRadius,cueRadius,faceRadius;
        int displayPrize;
        void BindQuestGifts(){
            resultShelf=F("QuestGifts");
            if(!resultShelf)return; // Older open scenes retain their original controls.
            resultPet=resultShelf.Find("Pet");resultPrize=resultShelf.Find("Prize");
            resultFace=resultPet.Find("Face");resultCue=resultPet.Find("Cue");
            resultPaw=resultCue.Find("Bump");resultHeart=resultCue.Find("Heart");
            resultOrbit=resultPrize.Find("Orbit");
            petRadius=resultPet.GetComponent<SphereCollider>().radius;
            prizeRadius=resultPrize.GetComponent<SphereCollider>().radius;
            cueRadius=resultCue.GetComponent<SphereCollider>().radius;
            faceRadius=resultFace.GetComponent<SphereCollider>().radius;
            for(int n=0;n<resultGrafts.Length;n++)
                resultGrafts[n]=resultPrize.Find("Graft"+(1+n/2)+(n%2==0?"L":"R"));
            displayPrize=-1;Show(resultShelf,false);
        }
        bool GiftStage=>resultShelf && Step==Chapter.Result && IsQuestFight && questSettled &&
            duel!=null && duel.Finished && !Frozen;
        bool GiftsLive=>GiftStage && resultShelf.gameObject.activeInHierarchy;

        void LayoutGifts(float t){
            if(!resultShelf)return;
            bool live=GiftStage && t-greetedAt>=3.06f && t-stolen>4.5f;
            Show(resultShelf,live);
            if(!live)return;
            resultShelf.localPosition=V.up*eyeY;
            resultPet.localPosition=new V(0,.01f,DeskDepth);
            resultPrize.localPosition=new V(-.104f,-.007f,DeskDepth);
            resultPrize.localRotation=Quaternion.LookRotation(resultPrize.localPosition);
            Show(resultPaw,Toast);Show(resultHeart,!Toast);
            resultCue.localRotation=Quaternion.Euler(0,0,-12+9*Sin(t*3.9f));
            // Never award, consume or equip anything during layout. The story's
            // settlement already put the real opponent's piece in the session bag.
            int id=OfferedPrize;
            if(!OwnPet || id==friend.primary || id<1 || id>9 || (prizeBag&(1<<id))==0)id=0;
            if(id!=displayPrize){
                displayPrize=id;
                for(int n=0;n<resultGrafts.Length;n++)Show(resultGrafts[n],n/2+1==id);
            }
            Show(resultPrize,id>0);
            if(id>0)resultOrbit.localRotation=Quaternion.Euler(0,0,37*t);
        }
        void FollowResultFace(){
            if(!GiftsLive)return;
            var model=cubSockets.display;
            var face=model.young?model.FryFace:cub.TransformPoint(new V(0,.44f,0));
            // The far receiver follows the real model for off-axis native rays.
            // The near target stays fixed even when the character bobs or bows.
            resultFace.position=face;
        }
        int ResultProp(Transform hit){
            if(!hit || !GiftsLive || !hit.gameObject.activeInHierarchy)return -1;
            if(hit.IsChildOf(resultPet))return ResultPet;
            return hit.IsChildOf(resultPrize)?ResultPrize:-1;
        }
        int ResultContact(V world,float extra){
            if(!GiftsLive)return -1;
            bool Near(Transform item,float radius)=>(world-item.position).sqrMagnitude<(radius+extra)*(radius+extra);
            if(resultPrize.gameObject.activeSelf && Near(resultPrize,prizeRadius))return ResultPrize;
            return Near(resultPet,petRadius) || Near(resultCue,cueRadius) || Near(resultFace,faceRadius)?ResultPet:-1;
        }
        int ResultAim(Pose viewer){
            if(!GiftsLive)return -1;
            var forward=viewer.rotation*V.forward;
            bool PointsAt(Transform item,float radius){
                var to=item.position-viewer.position;
                float distance=V.Dot(forward,to);
                return distance>0 && (to-distance*forward).sqrMagnitude<=radius*radius;
            }
            if(resultPrize.gameObject.activeSelf && PointsAt(resultPrize,prizeRadius))return ResultPrize;
            return PointsAt(resultPet,petRadius) || PointsAt(resultCue,cueRadius) || PointsAt(resultFace,faceRadius)?ResultPet:-1;
        }
        void ResultAction(int code,float t){
            if(!GiftsLive || t-greetedAt<3.06f || t-stolen<=4.5f)return;
            if(code==ResultPet){
                Acknowledge(t);
            }else if(code==ResultPrize && resultPrize.gameObject.activeSelf && CanFuse &&
                OfferedPrize==displayPrize && (prizeBag&(1<<displayPrize))!=0){
                OpenBook(t); // Only the existing confirmation action may fuse.
            }
        }
    }
}
