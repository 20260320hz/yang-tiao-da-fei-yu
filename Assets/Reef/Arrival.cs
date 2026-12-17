using UnityEngine;
using UnityEngine.XR.Hands;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace Luma {
    public sealed partial class FirstLight {
        // Never parent the scene to the viewer. Acquire one horizontal anchor,
        // then refine only in the dark cut before the title, or at explicit recall.
        bool sampled,resumeStage,rescue,arrival;
        Pose lastPose,rescuePose;
        bool compactHub,toolsOpen;
        float stableFor,waited,awayFor;
        static bool GroundPose(Pose p,out V forward){
            forward=p.rotation*V.forward;
            forward.y=0;
            float norm=Quaternion.Dot(p.rotation,p.rotation);
            return norm>.94f && norm<1.06f && forward.sqrMagnitude>.042f &&
                p.position.sqrMagnitude<1000000 && Abs(p.position.y)<10;
        }
        void PlaceStage(Pose p){
            if(!GroundPose(p,out var flat))return;
            if(p.position.y>.45f && p.position.y<2.45f)eyeY=p.position.y;
            // Floor-relative and eye-relative tracking origins must put controls at the same eye offset.
            transform.SetPositionAndRotation(new V(p.position.x,p.position.y-eyeY,p.position.z),Quaternion.LookRotation(flat));
            postureTime=0;ResetOrchardInput();
            rescue=false;awayFor=0;tap=default;wasReady=false;ResetHold();
        }
        bool OpeningReady(Pose p,float dt){
            dt=Clamp(dt,0,.05f);waited+=dt;
            bool valid=GroundPose(p,out var flat);
            if(!valid){
                sampled=false;stableFor=0;
                return waited>=2;
            }
            if(!sampled || Quaternion.Angle(p.rotation,lastPose.rotation)>2.7f ||
                (p.position-lastPose.position).sqrMagnitude>.000625f)stableFor=0;
            else stableFor+=dt;
            lastPose=p;sampled=true;
            // Some runtimes report identity until tracking is usable.
            if(waited<1.5f && (stableFor<.17f || p.position.sqrMagnitude<.00001f))return false;
            PlaceStage(p);
            return true;
        }
        void FrameStage(Pose p,float t,float dt){
            if(!GroundPose(p,out var f))return;
            if(resumeStage || (!positioned && t>=7.55f && !Frozen)){
                resumeStage=false;positioned=t>=7.55f;
                PlaceStage(p);
            }
            bool idleHub=Step==Chapter.Hub && !tasting && !greeting && !showing && !juggling && !roaming;
            if(!Frozen && positioned && (Step==Chapter.Shell || idleHub) && !HoldingFood && !tap.active)
                CheckPosture(p.position.y-transform.position.y,dt);
            // Only the small pause control follows when the action is out of view.
            // Pressing it brings the pause menu and playfield back in front.
            if(Frozen){awayFor=0;rescue=false;return;}
            var centre=transform.TransformPoint(new V(0,eyeY,.65f))-p.position;
            centre.y=0;
            float off=V.Angle(f,centre);
            V localHead=transform.InverseTransformPoint(p.position);
            bool displaced=localHead.x*localHead.x+localHead.z*localHead.z>.34f;
            if(off<32 && !displaced){awayFor=0;rescue=false;}
            else if((off>54 || displaced) && !tap.active && !HoldingFood)awayFor+=Min(dt,.1f);
            else if(!rescue)awayFor=0;
            if(awayFor>.58f && (!rescue || (p.position-rescuePose.position).sqrMagnitude>.12f || V.Angle(f,V.ProjectOnPlane(rescuePose.rotation*V.forward,V.up))>49)){
                rescuePose=p;rescue=true;
            }
            lastPose=p;
        }
        void RescueButton(){
            if(!rescue || Frozen || !keys[1].gameObject.activeSelf)return;
            var face=Quaternion.LookRotation(V.ProjectOnPlane(rescuePose.rotation*V.forward,V.up));
            var at=rescuePose.position+face*new V(.196f,-.115f,.57f);
            keys[1].SetPositionAndRotation(at,Quaternion.LookRotation(at-rescuePose.position));
        }

        Transform coach,glove,halo;
        readonly Transform[] cues=new Transform[10];
        float firstBite,mealAt,handEcho;
        bool teachingMeal;
        void BeginArrival(){
            arrival=true;compactHub=true;toolsOpen=false;
            coach=F("FirstSteps");
            if(!coach)return;
            glove=coach.Find("Glove");halo=coach.Find("Halo");
            for(int i=0;i<cues.Length;i++)cues[i]=coach.Find("Cue"+i);
            HideCoach();
        }
        void FirstMeal(float t){
            arrival=false;
            NewEgg(t);
            firstBite=-1;mealAt=t;
            teachingMeal=BeginOrchard();
            Layout(t);
        }
        bool QuietLesson(float t)=>teachingMeal && !toolsOpen && !greeting && !juggling && !showing &&
            !roaming && !completed && visitorLine<0 && challenge==1 && (firstBite<0 || t-firstBite<7.5f);
        void HideCoach(){
            if(coach)Show(coach,false);
        }
        void GloveAt(V spot,float t,float amount,bool waving=false){
            if(amount<=0)return;
            float u=Repeat(t,2.35f)/2.35f;
            float pulse=SmoothStep(0,1,Clamp01((u-.11f)*2.2f))*(1-SmoothStep(0,1,Clamp01((u-.72f)*4)));
            V delta=waving?new V(.14f*Sin(t*5),.03f*Cos(t*5),0):new V(.087f,-.05f,-.045f)*(1-pulse);
            glove.localPosition=spot+delta;
            glove.localRotation=Quaternion.Euler(12,0,waving?24*Sin(5*t):32-12*pulse);
            Scale(glove,amount*(.79f+.12f*pulse)*SmoothStep(0,1,Clamp01(Min(u,1-u)*8)));
            if(!waving && u>.49f && u<.9f){
                halo.localPosition=spot;
                Scale(halo,(.45f+(u-.49f)*1.85f)*amount);
            }
        }
        void Tip(int index,float height=.115f,float depth=.86f){
            var cue=cues[index];Show(cue,true);
            cue.localPosition=new V(0,eyeY+height,depth);
            cue.localRotation=Quaternion.Euler(-Atan2(height,depth)*Rad2Deg,0,0);
        }
        void GuideFrame(float t){
            RescueButton();
            if(!coach || Frozen || rescue){HideCoach();return;}
            bool shell=Step==Chapter.Shell && t>=TutorialAt;
            if(!shell && !orchard && !(teachingMeal && Step==Chapter.Hub)){
                if(Step!=Chapter.Hub)teachingMeal=false;
                HideCoach();return;
            }
            Show(coach,true);Show(glove,false);Show(halo,false);
            foreach(var cue in cues)Show(cue,false);
            if(shell){
                float since=t-TutorialAt;
                V near=V.zero;float distance=.38f;
                void Lean(XRHand hand){
                    if(!hand.isTracked || !hand.GetJoint(XRHandJointID.IndexTip).TryGetPose(out var tip))return;
                    var d=transform.InverseTransformPoint(tip.position)-seed.localPosition;
                    if(d.magnitude>=distance)return;
                    distance=d.magnitude;near=d;
                }
                if(handSystem!=null && handSystem.running){Lean(handSystem.leftHand);Lean(handSystem.rightHand);}
                float response=Clamp01((.38f-distance)*4);
                handEcho=Lerp(handEcho,response,1-Exp(-Time.unscaledDeltaTime*12));
                seed.localRotation*=Quaternion.Euler(handEcho*10,0,-near.x*handEcho*102);
                seed.localScale*=1+.048f*handEcho*Sin(14*t);
                if(since>2.4f && response<.15f)GloveAt(seed.localPosition+new V(.082f,.031f,-.102f),since-2.4f,.82f);
                if(since>7.8f)Tip(0,.117f);
                return;
            }
            if(shopping && orchard){
                float age=t-mealAt;
                Tip(HoldingFood?2:age<2.5f?1:age<7?9:age<10?3:4);
                if(age>1.8f && !HoldingFood && !tap.active)
                    GloveAt(transform.InverseTransformPoint(snacks[OrchardSlot].position)+new V(.008f,0,-.046f),age-1.8f,.84f);
            }else if(tasting){Tip(approaching<.91f?2:5);}
            else if(QuietLesson(t)){
                if(firstBite<0)firstBite=t;
                float age=t-firstBite;
                if(age<1.6f)Tip(5);
                else if(prank.rescue>=0 && age<5.8f)Tip(8);
                else if(age<5.8f && prank.live){
                    Tip(6);
                    GloveAt(new V(0,eyeY+.017f,.73f),age-1.6f,.89f,true);
                }else Tip(7);
            }else{teachingMeal=false;HideCoach();}
        }
    }
}
