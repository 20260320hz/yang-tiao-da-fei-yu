using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace Luma {
    public sealed partial class FirstLight {
        // Losing sight of the desk is different from asking to move it.
        // The shoal swims a world arc sampled at departure, never a HUD
        // that chases the player's gaze. No camera, collider or input binding.
        Transform guideSchool;
        readonly Transform[] pilots=new Transform[3],pilotTails=new Transform[3];
        float turnedAway,schoolTime,schoolStart;
        int lastTurn;
        void BindSchool(){
            guideSchool=F("GuideSchool");
            if(!guideSchool)return;
            for(int i=0;i<pilots.Length;i++){
                pilots[i]=guideSchool.Find("Pilot"+i);
                pilotTails[i]=pilots[i].Find("Tail");
            }
            HideSchool();
        }
        void HideSchool(){
            turnedAway=schoolTime=0;
            if(guideSchool)Show(guideSchool,false);
        }
        void LeadBack(Pose head,float t,float dt){
            if(!guideSchool)return;
            bool idle=Frozen?menu==Desk.Pause:
                Step==Chapter.Shell && t>=TutorialAt ||
                Step==Chapter.Hub && shopping && orchard && !HoldingFood;
            if(!idle || Suspended || !GroundPose(head,out var forward)){
                HideSchool();return;
            }
            var local=transform.InverseTransformDirection(forward);
            float yaw=Atan2(local.x,local.z)*Rad2Deg;
            float away=Abs(yaw);
            if(away<39){HideSchool();return;}
            dt=Clamp(dt,0,.05f);
            if(schoolTime<=0){
                if(away<67 || PalmBusy){turnedAway=0;return;}
                turnedAway+=dt;
                if(turnedAway<1.8f)return;
                // Keep the prior turn side near 180 degrees to avoid flipping.
                if(away<168 || lastTurn==0)lastTurn=yaw>0?1:-1;
                schoolStart=Min(191,away+13);
                Show(guideSchool,true);
                turnedAway=0;
            }
            schoolTime+=dt;
            float duration=1.27f+schoolStart/92f;
            for(int j=0;j<pilots.Length;j++){
                float u=Clamp01((schoolTime-j*.184f)/duration);
                float beat=schoolTime*11-j;
                float arc=lastTurn*Lerp(schoolStart,18,u);
                float radius=1.12f+j*.063f;
                var fish=pilots[j];
                fish.localPosition=SweepPoint(arc*Deg2Rad,radius,eyeY-.031f+
                    (j==1?.046f:j==2?-.059f:0)+.021f*Sin(beat*.48f));
                fish.localRotation=Quaternion.Euler(7*Cos(beat*.48f),arc-90*lastTurn+9*Sin(beat),-8*lastTurn);
                pilotTails[j].localRotation=Quaternion.Euler(0,23*Sin(beat-1.2f),0);
                Scale(fish,(j==0?1:.63f)*E(u,0,.115f)*(1-E(u,.84f,1)));
            }
            if(schoolTime>=duration+.4f){
                HideSchool();
                turnedAway=-2;
            }
        }
    }
}
