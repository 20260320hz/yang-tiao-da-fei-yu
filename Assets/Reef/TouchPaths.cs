using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Hands;
using ByteDance.PICO.SpatialAdapter;
using UnityEngine.InputSystem;
using Touch=UnityEngine.InputSystem.EnhancedTouch.Touch;
using Phase=UnityEngine.InputSystem.TouchPhase;
using V=UnityEngine.Vector3;

namespace Luma
{
    public sealed partial class FirstLight
    {
        // Read each stream even during transitions, so a held finger can't pick
        // an option on the next screen. All channels share the same dispatch.
        readonly List<XRHandSubsystem> handSystems=new List<XRHandSubsystem>();
        XRHandSubsystem handSystem;
        float nextProbe;
        Transform hint,meter;
        bool positioned,wasReady,aimArmed;
        int hover=-1;
        float held;
        Chapter inputPage;
        const float HoldSeconds=1.55f;
        struct Finger {
            bool closed,inside,tracked;
            public void Lost(){tracked=false;}
            public int Sample(float separation,int near,int aim,bool releaseZone){
                bool pinch=separation>=0 && separation<(closed?.045f:.026f);
                int action=-1;
                if(tracked){
                    if(!inside && near>=0)action=near;
                    else if(!closed && pinch)action=aim;
                }
                inside=near>=0 || (inside && !releaseZone);
                closed=pinch;
                tracked=true;
                return action;
            }
        }
        Finger leftTip,rightTip;
        void BindControls(){
            hint=F("Dialogue/Line4");meter=F("HoldProgress");
        }
        Pose Head(){
#if UNITY_ANDROID && !UNITY_EDITOR
            var p=new Pose(V.zero,Quaternion.identity);
            SpatialAdapterRuntime.GetHMDPose(ref p);
            return p;
#else
            var cam=Camera.main;
            return cam ? new Pose(cam.transform.position,cam.transform.rotation) :
                new Pose(new V(0,eyeY,0),Quaternion.identity);
#endif
        }
        void AlignStage(){
            var p=Head();
            if(p.position.y>.45f && p.position.y<2.45f)eyeY=p.position.y;
            transform.SetPositionAndRotation(new V(p.position.x,0,p.position.z),
                Quaternion.Euler(0,p.rotation.eulerAngles.y,0));
        }
        void OnApplicationPause(bool paused){
            if(!paused)return;
            leftTip.Lost();rightTip.Lost();wasReady=false;
            ResetHold();
        }
        void ResetHold(){
            hover=-1;held=0;
            if(meter)Show(meter,false);
        }
        bool CanInteract()=>Step==Chapter.Shell || Step==Chapter.Feed ||
            Step==Chapter.Match || Step==Chapter.Result;

        int Pick(Transform target){
            if(!target)return -1;
            if(Step==Chapter.Shell)
                return target.IsChildOf(seed) || target.IsChildOf(hint)?0:-1;
            for(int i=0;i<2;i++)
                if(options[i].gameObject.activeInHierarchy && target.IsChildOf(options[i]))return i;
            return -1;
        }
        // All distances here are metres in the same scene space as GetHMDPose.
        int Contact(V tip,float extra){
            if(Step==Chapter.Shell){
                float r=.25f*seed.lossyScale.x+.022f+extra;
                if((tip-seed.position).sqrMagnitude<r*r)return 0;
                return InPad(hint,tip,.158f,.037f,.038f,extra)?0:-1;
            }
            for(int i=0;i<2;i++)
                if(InPad(options[i],tip,.118f,.099f,.048f,extra))return i;
            return -1;
        }
        static bool InPad(Transform pad,V tip,float x,float y,float z,float extra){
            V p=Quaternion.Inverse(pad.rotation)*(tip-pad.position);
            return Mathf.Abs(p.x)<x+extra && Mathf.Abs(p.y)<y+extra && Mathf.Abs(p.z)<z+extra;
        }
        int Aim(Pose head,bool pinch){
            V direction=head.rotation*V.forward;
            if(Step==Chapter.Shell){
                if(pinch && V.Angle(direction,seed.position-head.position)<33)return 0;
                return V.Angle(direction,hint.position-head.position)<(pinch?18f:6f)?0:-1;
            }
            float best=pinch?10f:6.2f;
            int result=-1;
            for(int i=0;i<2;i++){
                float d=V.Angle(direction,options[i].position-head.position);
                if(d<best){result=i;best=d;}
            }
            return result;
        }
        int Hold(int aim,float dt){
            if(aim<0){ResetHold();aimArmed=true;return -1;}
            if(!aimArmed)return -1;
            if(aim!=hover){ResetHold();hover=aim;}
            held+=Mathf.Min(dt,.08f);
            var pad=Step==Chapter.Shell?hint:options[aim];
            float progress=Mathf.Clamp01(held/HoldSeconds);
            float span=Step==Chapter.Shell?.25f:.18f;
            Show(meter,true);
            meter.rotation=pad.rotation;
            meter.position=pad.position+pad.rotation*new V((progress-1)*span*.5f,
                Step==Chapter.Shell?-.037f:-.067f,-.012f);
            meter.localScale=new V(span*progress/1.06f,.155f,.15f);
            return held>=HoldSeconds?aim:-1;
        }
        int Hand(XRHand hand,ref Finger finger,int aim){
            if(!hand.isTracked || !hand.GetJoint(XRHandJointID.IndexTip).TryGetPose(out var tip)){
                finger.Lost();return -1;
            }
            int near=Contact(tip.position,0);
            float gap=hand.GetJoint(XRHandJointID.ThumbTip).TryGetPose(out var thumb)
                ? V.Distance(thumb.position,tip.position):-1;
            return finger.Sample(gap,near,aim,Contact(tip.position,.038f)<0);
        }
        int Hands(int aim){
            if(handSystem==null || !handSystem.running){
                if(Time.unscaledTime<nextProbe)return -1;
                nextProbe=Time.unscaledTime+1;
                SubsystemManager.GetSubsystems(handSystems);
                handSystem=null;
                foreach(var candidate in handSystems)
                    if(candidate.running){handSystem=candidate;break;}
                if(handSystem==null)return -1;
            }
            int l=Hand(handSystem.leftHand,ref leftTip,aim);
            int r=Hand(handSystem.rightHand,ref rightTip,aim);
            return r>=0?r:l;
        }
        // When the platform supplies the target one update late, allow that
        // same action to finish. No untargeted desktop or cancelled events.
        int Spatial(int aim){
            foreach(var touch in Touch.activeTouches){
                var s=SpatialInputSupport.GetInputState(touch);
                if(s.phase==Phase.Canceled || touch.phase==Phase.Canceled)continue;
                if(touch.time-touch.startTime>.28)continue;
                if(s.phase==Phase.None && touch.phase!=Phase.Began)continue;
                int choice=Pick(s.targetObject?s.targetObject.transform:null);
                if(choice<0 && s.currentPosition.sqrMagnitude>.0001f)
                    choice=Contact(s.currentPosition,.014f);
                if(choice>=0)return choice;
                // Some runtimes expose a pinch without a resolved scene target.
                // Only the single, explicitly faced tutorial target is unambiguous.
                if(Step==Chapter.Shell && aim==0 && !s.targetObject && s.phase==Phase.Began)return 0;
            }
            return -1;
        }
        int Desktop(){
#if UNITY_EDITOR
            var kb=Keyboard.current;
            if(kb!=null){
                if(kb.spaceKey.wasPressedThisFrame || kb.digit1Key.wasPressedThisFrame)return 0;
                if(kb.digit2Key.wasPressedThisFrame && Step!=Chapter.Shell)return 1;
            }
            if(Mouse.current!=null && Mouse.current.leftButton.wasPressedThisFrame &&
                Physics.Raycast(Camera.main.ScreenPointToRay(Mouse.current.position.ReadValue()),out var hit))
                return Pick(hit.transform);
#endif
            return -1;
        }
        void ReadControls(float t){
            if(t<TutorialAt || !CanInteract()){
                if(wasReady){ResetHold();wasReady=false;leftTip.Lost();rightTip.Lost();}
                return;
            }
            var head=Head();
            int aim=Aim(head,false);
            if(!wasReady || Step!=inputPage){
                ResetHold();aimArmed=aim<0;inputPage=Step;wasReady=true;
                leftTip.Lost();rightTip.Lost();
            }
            int pointer=Aim(head,true);
            int direct=Hands(pointer);
            int native=Spatial(pointer);
            int press=Desktop();
            int dwell=Hold(aim,Time.unscaledDeltaTime);
            int choice=native>=0?native:direct>=0?direct:press>=0?press:dwell;
            if(choice<0 || t-touched<.42f)return;
            string kind=native>=0?"spatial":direct>=0?"hand":press>=0?"desktop":"head";
            Debug.Log($"[Crest] {Step} input {kind} side {choice}");
            Choose(choice,t);
            ResetHold();aimArmed=false;
        }
    }
}
