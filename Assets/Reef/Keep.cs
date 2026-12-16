using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace Luma {
    public sealed partial class FirstLight {
        int eraMessage,lastFamily=-1;
        float eraNote,flare;
        void Notice(int line,float duration=3.2f){
            eraMessage=line;eraNote=duration;
        }
        void AnnounceBody(){
            int family=(int)new LifePlan(friend).frame;
            if(family!=lastFamily)Notice(61+family);
            else Notice(challenge==HatchRounds?76:77,2.65f);
            lastFamily=family;flare=1.4f;
        }
        void Keep(int k){
            if(Frozen || Step!=Chapter.Hub || greeting || showing || juggling || roaming || friend==null)return;
            if(k==30 && !completed){
                // Keep the exact stage. Countdown, travelling fruit, and visitors
                // all wait until the owner explicitly asks to grow again.
                completed=true;Notice(friend.Age==0?84:72);
            }else if(k==31 && completed && challenge<HatchRounds){
                friend.keepsake=0;completed=false;Notice(74);
                Decorate(true);
                foreach(var item in oldDecor)if(item)Show(item,false);
            }else if(k==32 && completed && !friend.Ash && friend.VisibleAge>0){
                friend.keepsake=(byte)friend.VisibleAge;Notice(friend.VisibleAge==0?84:73);
            }else if(k==33 && completed && friend.keepsake!=0){
                Notice(friend.Ash?75:72);
                friend.keepsake=0;
            }else if(k==34 && completed && friend.Age==6){
                friend.keepsake=7;Notice(71,4.5f);
            }else return;
            pupil=mannequin=null;exhibit=0;flare=1.4f;displayHeading=180;
            help=false;lastGarden=-1;leadStar=-1;interest=0;copying=false;
            Signal(friend.Ash?16:13,.69f);
            SaveLab(Step);
        }
        void DisplayPet(float dt){
            if(beacon.gameObject.activeSelf || pearls[0].gameObject.activeSelf || visitors.gameObject.activeSelf)Decorate(false);
            if(pupil==null || pupil.gene!=friend)pupil=new TideDuel.Swimmer(friend,0);
            exhibit=MoveTowards(exhibit,1,1.8f*dt);
            petPos=V.MoveTowards(petPos,V.zero,.97f*dt);
            runSpeed=Min(.25f,Abs(DeltaAngle(yawPet,displayHeading))*.003f);
            yawPet=MoveTowardsAngle(yawPet,displayHeading,dt*241);
            PoseCub(pupil,wanderTime,dt);
            cub.localScale*=1+.235f*SmoothStep(0,1,exhibit);
            IdleTrick(wanderTime);
            FollowCub();
            flare=Max(0,flare-dt);
            if(flare>0 || friend.Ash){
                var p=Clamp01(1-flare/1.4f);
                for(int j=0;j<motes.Length;j++){
                    var star=motes[j];
                    float f=friend.Ash?Repeat(j*.618f+wanderTime*.82f,1):p;
                    float r=friend.Ash?.054f+.079f*f:.04f+.35f*f;
                    float a=2*PI*j/motes.Length+wanderTime*(j%2==0?2:-2);
                    star.localPosition=petPos+new V(r*Cos(a),.106f+f*.3f,r*Sin(a));
                    Scale(star,Sin(PI*f)*(friend.Ash?.69f:1.44f));
                }
            }else if(motes[0].gameObject.activeSelf || motes[1].gameObject.activeSelf)
                foreach(var star in motes)Show(star,false);
        }
    }
}
