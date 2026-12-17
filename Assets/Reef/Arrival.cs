using UnityEngine;
using UnityEngine.XR.Hands;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace Luma {
    public sealed partial class FirstLight {
        // One fixed anchor for the habitat, desk and hit volumes. Never use
        // head pitch as a target: looking down must not lower a button.
        bool sampled,arrival;
        Pose lastPose;
        bool compactHub,toolsOpen;
        float stableFor,waited;
        static bool GroundPose(Pose p,out V forward){
            forward=p.rotation*V.forward;
            forward.y=0;
            float norm=Quaternion.Dot(p.rotation,p.rotation);
            return norm>.94f && norm<1.06f && forward.sqrMagnitude>.042f &&
                p.position.sqrMagnitude<1000000 && Abs(p.position.y)<10;
        }
        void PlaceStage(Pose p){
            if(!GroundPose(p,out var flat))return;
            // Frozen pages keep their original local heights until closed.
            if(!Frozen && p.position.y>.45f && p.position.y<2.45f)eyeY=p.position.y;
            // Floor-relative and eye-relative tracking origins must put controls at the same eye offset.
            transform.SetPositionAndRotation(new V(p.position.x,p.position.y-eyeY,p.position.z),Quaternion.LookRotation(flat));
            lastPose=p;
            HideSchool();SeatDesk(p);
            ResetOrchardInput();
            tap=default;wasReady=false;ResetHold();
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
        void SeatDesk(Pose p){
            // Both are direct children of the stage. The same pose controls
            // rendering, the native spatial ray and the fingertip tests.
            if(deskRoot)deskRoot.SetLocalPositionAndRotation(V.zero,Quaternion.identity);
            if(trialStage)trialStage.SetLocalPositionAndRotation(V.zero,Quaternion.identity);
        }
        void FrameStage(Pose p,float t,float dt){
            LeadBack(p,t,dt);
            if(!GroundPose(p,out _))return;
            lastPose=p;
            if(!positioned && t>=7.55f && !Frozen && !Suspended){
                positioned=true;
                PlaceStage(p);
            }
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
        void PlaceCard(int i,int sign){
            var frame=deskRoot?deskRoot:transform;
            float factor=DeskDepth/(WideRow?.618f:.576f);
            var offset=new V(sign*(WideRow?.213f:.135f)*factor,(HasReplay?-.157f:-.107f)*factor,DeskDepth);
            options[i].localScale=V.one*((WideRow?.356f:.43f)*factor);
            options[i].SetPositionAndRotation(frame.TransformPoint(V.up*eyeY+offset),
                frame.rotation*Quaternion.LookRotation(offset));
        }
        void GuideFrame(float t){
            // Voyage lays out its cards in stage space on every play frame.
            // Apply the same desk pose after layout, before any input queries.
            if(!Frozen && deskRoot && buttons>0 && world.gameObject.activeSelf){
                for(int i=0;i<buttons;i++){
                    int sign=i==2?0:i==0?-1:1;
                    PlaceCard(i,sign);
                }
            }
            if(!coach || Frozen){HideCoach();return;}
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
                    if(!hand.isTracked || ReserveForSystem(hand,lastPose) || !hand.GetJoint(XRHandJointID.IndexTip).TryGetPose(out var tip))return;
                    var d=transform.InverseTransformPoint(tip.position)-seed.localPosition;
                    if(d.magnitude>=distance)return;
                    distance=d.magnitude;near=d;
                }
                if(handSystem!=null && handSystem.running){Lean(handSystem.leftHand);Lean(handSystem.rightHand);}
                float response=Clamp01((.38f-distance)*4);
                handEcho=Lerp(handEcho,response,1-Exp(-Time.unscaledDeltaTime*12));
                seed.localRotation*=Quaternion.Euler(handEcho*10,0,-near.x*handEcho*102);
                seed.localScale*=1+.048f*handEcho*Sin(14*t);
                if(since>2.4f && response<.15f){
                    // Follow the breathing shell without rotating the target away.
                    // Keep the halo just above its front surface (radius ~.20).
                    var spot=seed.localPosition+new V(.078f,.045f,-.208f)*seed.localScale.x;
                    GloveAt(spot,since-2.4f,.82f);
                }
                if(since>7.8f)Tip(0,.117f);
                return;
            }
            if(shopping && orchard){
                float age=t-mealAt;
                Tip(HoldingFood?2:age<2.5f?1:age<7?9:age<10?3:4);
                if(age>1.8f && !HoldingFood && !tap.active)
                    GloveAt(transform.InverseTransformPoint(snacks[OrchardSlot].position)+new V(.008f,0,-.046f),age-1.8f,.84f);
            }else if(tasting){
                // Give the catch and first look their own beat, clear of text.
                if(!FirstCatch || approaching<.73f)Tip(approaching<.91f?2:5);
            }
            else if(QuietLesson(t)){
                if(firstBite<0)firstBite=t;
                float age=t-firstBite;
                if(firstReply>=0 && age<.73f)return;
                if(age<1.6f)Tip(5);
                else if(prank.rescue>=0 && age<5.8f)Tip(8);
                else if(age<5.8f && prank.live){
                    Tip(6);
                    GloveAt(transform.InverseTransformPoint(nuzzle.position),age-1.6f,.78f);
                }else Tip(7);
            }else{teachingMeal=false;HideCoach();}
        }
    }
}
