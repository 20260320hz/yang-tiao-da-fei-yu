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
            public bool CanSample(float gap){
                if(gap>=0 && float.IsFinite(gap))return true;
                // Missing thumb data is not an open hand. Reacquire both
                // pinch and contact as baselines before accepting a new edge.
                Lost();
                return false;
            }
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
            hint=F("Dialogue/Line4");meter=F("HoldProgress");BindSchool();
        }
#if UNITY_ANDROID && !UNITY_EDITOR
        int poseFrame=-1,printedPose=-1;
        Pose frameHead;
#endif
        Pose Head(){
            var p=TrackingPose();
            return GroundPose(p,out _)?p:lastPose;
        }
        // Renderers can reuse the last pose. Clicks and dwell need a fresh one.
        Pose TrackingPose(){
#if UNITY_ANDROID && !UNITY_EDITOR
            if(poseFrame!=Time.frameCount){
                poseFrame=Time.frameCount;
                Pose p=default;
                int status=SpatialAdapterRuntime.GetHMDPose(ref p);
                bool valid=GroundPose(p,out _);
                frameHead=p;
                if(printedPose<0 || printedPose<3 && valid && Time.unscaledTime>2+printedPose*5){
                    // Coarse startup diagnostics only, no raw tracking stream.
                    Debug.Log($"[Reach] HMD code={status} valid={valid} eye={p.position.y:F2} stage={transform.position.y:F2} phase={Step}");
                    printedPose++;
                }
            }
            return frameHead;
#else
            var cam=Camera.main;
            return cam ? new Pose(cam.transform.position,cam.transform.rotation) :
                new Pose(new V(0,eyeY,0),Quaternion.identity);
#endif
        }
        bool AlignStage(){
            var p=TrackingPose();
            if(!GroundPose(p,out _))return false;
            PlaceStage(p);
            positioned=true;
            return true;
        }
        bool focusLost,appPaused,systemHold;
        float holdTime;
        bool Suspended=>focusLost || appPaused;
        void OnApplicationFocus(bool focused){
            bool previous=Suspended;
            focusLost=!focused;
            SystemTransition(previous,Time.time);
        }
        void OnApplicationPause(bool paused){
            bool previous=Suspended;
            appPaused=paused;
            SystemTransition(previous,Time.time);
        }
        // Focus and pause may arrive in either order. Resume only when both
        // have cleared. Ignore time spent at Home while watching the opening.
        void SystemTransition(bool previous,float now){
            CompanionPause();
            if(previous==Suspended)return;
            if(!Suspended){
                if(systemHold){
                    start=now-holdTime;
                    if(source)source.UnPause();
                    systemHold=false;
                }
                return;
            }
            HideSchool();
            if(begun && !preview && !Frozen && (Step==Chapter.Fight || Step==Chapter.Hub)){
                if(Step==Chapter.Hub)SaveLab(Step);
                SetMenu(Desk.Pause,now-start);
            }else if(begun && !preview && !Frozen){
                holdTime=now-start;
                systemHold=true;
                if(source)source.Pause();
            }
            leftTip.Lost();rightTip.Lost();tap=default;pair=default;wasReady=false;
            leftPalm=rightPalm=default;
            ResetOrchardInput();sliderId=-1;leftSalute=rightSalute=default;
            ResetHold();
        }
        void ResetHold(){
            hover=-1;held=0;
            if(meter)Show(meter,false);
        }
        bool filmInput;
        bool CanInteract()=>!Frozen && !filmInput && (Step==Chapter.Shell || buttons>0);

        int Pick(Transform target){
            if(!target)return -1;
            for(int j=0;j<keys.Length;j++)
                if(keys[j].gameObject.activeSelf && target==keys[j])return j+KeyBase;
            if(!CanInteract())return -1;
            if(Step==Chapter.Shell)
                return target.IsChildOf(seed) || target.IsChildOf(hint)?0:-1;
            for(int i=0;i<buttons;i++)
                if(options[i].gameObject.activeInHierarchy && target.IsChildOf(options[i]))return i;
            return -1;
        }
        // All distances here are metres in the same scene space as GetHMDPose.
        int Contact(V tip,float extra){
            int key=KeyAt(tip,extra);
            if(key<0 && GiftsLive)key=ResultContact(tip,extra);
            if(key<0 && SecondsVisible && (seconds.position-tip).sqrMagnitude<(.043f+extra)*(.043f+extra))return SecondsTarget;
            if(key<0 && TrialVisible && (portal.position-tip).sqrMagnitude<(TrialReach+extra)*(TrialReach+extra))return TrialTarget;
            if(key>=0 || !CanInteract())return key;
            if(Step==Chapter.Shell){
                float r=.25f*seed.lossyScale.x+.022f+extra;
                if((tip-seed.position).sqrMagnitude<r*r)return 0;
                return InPad(hint,tip,.158f,.037f,.038f,extra)?0:-1;
            }
            for(int i=0;i<buttons;i++)
                if(InPad(options[i],tip,WideRow?.052f:.073f,WideRow?.044f:.061f,.043f,extra))return i;
            return -1;
        }
        static bool InPad(Transform pad,V tip,float x,float y,float z,float extra){
            V p=Quaternion.Inverse(pad.rotation)*(tip-pad.position);
            return Mathf.Abs(p.x)<x+extra && Mathf.Abs(p.y)<y+extra && Mathf.Abs(p.z)<z+extra;
        }
        int Aim(Pose head,bool pinch){
            int key=pinch?KeyAim(head):-1;
            if(key<0 && pinch && GiftsLive)key=ResultAim(head);
            if(key<0 && pinch && SecondsVisible && V.Angle(head.rotation*V.forward,seconds.position-head.position)<6.4f)return SecondsTarget;
            if(key<0 && pinch && TrialVisible && V.Angle(head.rotation*V.forward,portal.position-head.position)<7.4f)return TrialTarget;
            if(key>=0 || !CanInteract())return key;
            V direction=head.rotation*V.forward;
            if(Step==Chapter.Shell){
                if(pinch && V.Angle(direction,seed.position-head.position)<33)return 0;
                return V.Angle(direction,hint.position-head.position)<(pinch?18f:6f)?0:-1;
            }
            float best=pinch?10f:6.2f;
            int result=-1;
            for(int i=0;i<buttons;i++){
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
        // A stationary pair of hands is not motion. The moving index keeps the
        // guide until it goes quiet. Touch and pinch edges still work on either hand.
        struct GuidePair {
            struct Tip {
                V origin;
                bool seen;
                public bool Moved(bool on,V p){
                    bool moved=on && seen && (p-origin).sqrMagnitude>.000625f;
                    if(!seen || moved)origin=p;
                    seen=on;
                    return moved;
                }
            }
            Tip left,right;
            int owner;
            float until;
            public int Select(bool a,V l,bool b,V r,float now){
                bool m=left.Moved(a,l),n=right.Moved(b,r);
                if(owner==1 && !a || owner==2 && !b){owner=0;until=0;}
                if(owner==0)owner=m || (a && !b)?1:b?2:0;
                if(owner==1 && m || owner==2 && n)until=now+.32f;
                else if(now>=until && (m || n)){owner=m?1:2;until=now+.32f;}
                return owner;
            }
        }
        GuidePair pair;
        bool touchBack;
        float lastBack=-10;
        bool Debounced(int choice,bool physicalBack,float now){
            // A fresh entry into the real Back collider can undo a different
            // action immediately. One press can never unwind two menus.
            return now-(physicalBack && choice==KeyBase?lastBack:lastKey)<.44f;
        }
        int Hand(XRHand hand,ref Finger finger,ref OrchardTrace trace,int side,int aim,out bool guiding,out V p){
            guiding=false;p=default;
            ref var gate=ref (side==LeftGrip?ref leftPalm:ref rightPalm);
            if(!hand.isTracked || !hand.GetJoint(XRHandJointID.IndexTip).TryGetPose(out var tip)){
                gate.Read(false,-1,default,Time.unscaledTime);
                OrchardInput(ref trace,side,false,default,-1,aim,Time.unscaledTime);
                finger.Lost();return -1;
            }
            float gap=hand.GetJoint(XRHandJointID.ThumbTip).TryGetPose(out var thumb)
                ? V.Distance(thumb.position,tip.position):-1;
            bool reserved=gate.Read(ReserveForSystem(hand,lastPose),gap,tip.position,Time.unscaledTime);
            if(!finger.CanSample(reserved?-1:gap)){
                trace=default;
                if(FingerHolding && gripId==side)DropFood();
                return -1;
            }
            int near=Contact(tip.position,0);
            gate.pressing=near>=0;
            if(near<0){
                p=transform.InverseTransformPoint(tip.position);
                guiding=menu==Desk.Replay?OnReplayRail(p):
                    !Frozen && Step==Chapter.Hub && p.z>.17f && p.z<1.3f && Mathf.Abs(p.x)<.57f;
            }
            bool carrying=FingerHolding && gripId==side;
            OrchardInput(ref trace,side,carrying || near<0,tip.position,gap,aim,Time.unscaledTime);
            int action=finger.Sample(gap,near,aim,Contact(tip.position,.038f)<0);
            if(carrying || (FingerHolding && gripId==side))return -1;
            if(near==KeyBase && action==KeyBase)touchBack=true;
            return action;
        }
        int Hands(int aim){
            if(handSystem==null || !handSystem.running){
                leftTip.Lost();rightTip.Lost();pair=default;
                leftPalm=rightPalm=default;
                if(FingerHolding)DropFood();
                leftOrchard=rightOrchard=default;
                if(Time.unscaledTime<nextProbe)return -1;
                nextProbe=Time.unscaledTime+1;
                SubsystemManager.GetSubsystems(handSystems);
                handSystem=null;
                foreach(var candidate in handSystems)
                    if(candidate.running){handSystem=candidate;break;}
                if(handSystem==null)return -1;
            }
            int l=Hand(handSystem.leftHand,ref leftTip,ref leftOrchard,LeftGrip,aim,out var a,out var lp);
            int r=Hand(handSystem.rightHand,ref rightTip,ref rightOrchard,RightGrip,aim,out var b,out var rp);
            int owner=pair.Select(a,lp,b,rp,Time.unscaledTime);
            if(juggling)HandBall(a,lp,b,rp);
            if(showing){
                if(lastConductor!=owner)handRun=false;
                lastConductor=owner;
                Lift(owner!=0,owner==1?lp:rp);
            }
            if(greeting){ChangePokeOwner(owner);PetByHand(owner!=0,owner==1?lp:rp);}
            if(owner!=0 && l<0 && r<0 && !HasSpatialTouch()){
                V p=owner==1?lp:rp;
                if(menu==Desk.Replay)Scrub(p);
                else GuideLight(p.x*1.15f,(p.y-eyeY+.38f)*.98f);
            }
            return r>=0?r:l;
        }
        // Target capture can precede the latest point. Track one gesture to
        // release, letting a newer point on the other card correct the pick.
        struct PendingTap {
            public bool active,pinch,skipPet;
            public int hand;
            int id,selection;
            public bool Owns(int pointer)=>active && pointer==id;
            public int Sample(int pointer,bool begin,bool cancel,bool end,int target,int point){
                if(begin && !active){active=true;id=pointer;selection=-1;}
                if(!active || id!=pointer)return -1;
                if(cancel){active=false;return -1;}
                if(point>=0)selection=point;
                else if(selection<0 || (selection>=PetTarget && target>=0 && target<PetTarget))selection=target;
                if(!end)return -1;
                active=false;
                return selection;
            }
        }
        // A hand can leave the pet and land on a nearby button within one
        // tracked pinch. Commit world taps on release along with the UI, so a
        // stale start target cannot hide buttons before their point arrives.
        const int PetTarget=1024,BallTarget=1100,HandledWorld=-2;
        int WorldTarget(Transform hit){
            if(GiftsLive)return ResultProp(hit);
            if(!hit || Frozen || Step!=Chapter.Hub || !hit.gameObject.activeInHierarchy)return -1;
            if(IsSeconds(hit))return SecondsTarget;
            if(IsPortal(hit))return TrialTarget;
            if(shopping)return FoodId(hit);
            if(hit==pocket && juggling)return BallTarget;
            int treasure=FindAt(hit);if(treasure>=0)return treasure;
            if(hit==nuzzle)return PetTarget;
            for(int i=0;i<fruit.Length;i++)if(hit==fruit[i])return PetTarget+1+i;
            return -1;
        }
        int ReleaseWorld(int selection){
            if(selection<PetTarget)return selection;
            if(selection==ResultPet || selection==ResultPrize)ResultAction(selection,trialClock);
            else if(selection==SecondsTarget)OfferSeconds();
            else if(selection==TrialTarget)EnterTrial();
            else if(selection>=SnackBase)ThrowSnack(selection);
            else if(selection>=CharmTarget)Offer(selection);
            else if(selection==BallTarget)Redirect(pocket);
            else if(selection==PetTarget)Greet(nuzzle);
            else if(selection<PetTarget+1+fruit.Length)CallStar(fruit[selection-PetTarget-1]);
            return HandledWorld;
        }
        PendingTap tap;
        static bool NativePinch(InteractionType kind)=>
            kind==InteractionType.IndirectPinch || kind==InteractionType.Pinch;
        // Commit only the OS-confirmed release. The release sample can have
        // neither the original interaction kind nor the original target.
        int SpatialTap(int id,bool begin,bool cancel,bool end,int target,int point,
                       InteractionType kind,double duration,bool uncertainPalm){
            if(begin && !tap.active){
                tap.pinch=NativePinch(kind);
                tap.skipPet=uncertainPalm || PhysicalReply;
            }else if(tap.Owns(id))tap.skipPet|=uncertainPalm || PhysicalReply;
            int chosen=tap.Sample(id,begin,cancel,end,target,point);
            if(chosen==PetTarget){
                if(tap.skipPet)return HandledWorld;
                if(tap.pinch && duration>=0 && duration<=.45){
                    RemoteGreeting();
                    return HandledWorld;
                }
            }
            return chosen>=0?ReleaseWorld(chosen):-1;
        }
        // Slide either size card horizontally. A short press still steps once.
        int sliderId=-1;
        float sliderX;
        bool dragged;
        int Spatial(int aim){
            // Only a physical entry into Back (never the head-ray fallback)
            // can override a pending world hit. Its later SDK up has no capture.
            if(touchBack){
                touchBack=false;
                tap=default;sliderId=-1;
                if(HoldingFood && !FingerHolding)DropFood();
                return KeyBase;
            }
            if(!HasSpatialTouch()){
                if(HoldingFood && !FingerHolding)DropFood();
                tap=default;sliderId=-1;return -1;
            }
            if(tap.active){
                bool present=false;
                foreach(var touch in Touch.activeTouches)if(tap.Owns(touch.touchId)){present=true;break;}
                if(!present){
                    tap=default;sliderId=-1;
                    if(HoldingFood && !FingerHolding)DropFood();
                }
            }
            foreach(var touch in Touch.activeTouches){
                if(!SpatialId(touch.touchId))continue;
                var s=SpatialInputSupport.GetInputState(touch);
                bool begin=touch.phase==Phase.Began;
                if(!AcceptPointer(touch.touchId,begin,s.devicePosition)){
                    if(tap.Owns(touch.touchId))tap=default;
                    if(sliderId==touch.touchId)sliderId=-1;
                    if(HoldingFood && gripId==touch.touchId)DropFood();
                    continue;
                }
                bool cancel=s.phase==Phase.Canceled || touch.phase==Phase.Canceled;
                bool end=touch.phase==Phase.Ended || s.phase==Phase.Ended;
                var hitObject=s.targetObject?s.targetObject.transform:null;
                int target=Pick(hitObject);
                if(target<0)target=WorldTarget(hitObject);
                int point=s.currentPosition.sqrMagnitude>.0001f?Contact(s.currentPosition,.014f):-1;
                if(shopping){
                    if(FingerHolding)continue;
                    if(begin && point<0 && s.currentPosition.sqrMagnitude>.0001f){
                        int food=ReachFood(s.currentPosition,false);
                        if(food>=0)target=SnackBase+food;
                    }
                    Carry(touch.touchId,target,s.currentPosition,begin,cancel,end);
                }
                if(menu==Desk.Replay && point<0 && !cancel)Scrub(transform.InverseTransformPoint(s.currentPosition));
                if(!Frozen && !shopping && Step==Chapter.Hub && point<0 && target<0 && !cancel && s.currentPosition.sqrMagnitude>.001f){
                    var p=garden.InverseTransformPoint(s.currentPosition);
                    GuideLight(p.x,p.y);
                }
                // A ray-only pinch may acquire the shell on down. Just like
                // an explicit egg hit, it commits only on the matching up.
                if(Step==Chapter.Shell && !Frozen && begin && aim==0 && NativePinch(s.type) && !s.targetObject &&
                   target<0 && point<0)target=0;
                if(Step==Chapter.Sculpt){
                    int hit=point>=0?point:target;
                    bool valid=s.currentPosition.sqrMagnitude>.0001f;
                    float x=transform.InverseTransformPoint(s.currentPosition).x;
                    if(begin && !tap.active && valid && (hit==0 || hit==1)){
                        sliderId=touch.touchId;sliderX=x;dragged=false;
                    }
                    if(sliderId==touch.touchId){
                        if(valid && !cancel && Mathf.Abs(x-sliderX)>(dragged?.003f:.012f)){
                            int amount=Mathf.Clamp(Mathf.RoundToInt((x-sliderX)*840),-48,48);
                            Sculpt(amount,false);sliderX=x;dragged=true;
                        }
                        if(end || cancel){
                            sliderId=-1;
                            if(dragged){
                                tap=default;SaveLab(Step);Play(2);return -1;
                            }
                        }
                    }
                }
                int chosen=SpatialTap(touch.touchId,begin,cancel,end,target,point,s.type,
                    touch.time-touch.startTime,false);
#if DEVELOPMENT_BUILD
                if(begin || end || cancel)Debug.Log($"[Crest] {Step} {touch.phase} target {target} point {point} selection {chosen}");
#endif
                if(chosen!=-1)return chosen;
            }
            return -1;
        }
        int Desktop(){
#if UNITY_EDITOR
            var kb=Keyboard.current;
            if(kb!=null){
                if(kb.escapeKey.wasPressedThisFrame)return KeyBase;
                if(kb.pKey.wasPressedThisFrame && keys[1].gameObject.activeSelf)return KeyBase+1;
                if(kb.tKey.wasPressedThisFrame && keys[23].gameObject.activeSelf)return KeyBase+23;
                if(kb.tKey.wasPressedThisFrame && keys[10].gameObject.activeSelf)return KeyBase+10;
                if(kb.spaceKey.wasPressedThisFrame && keys[2].gameObject.activeSelf)return KeyBase+2;
                if(kb.spaceKey.wasPressedThisFrame || kb.digit1Key.wasPressedThisFrame)return 0;
                if(kb.digit2Key.wasPressedThisFrame && buttons>=2)return 1;
                if(kb.digit3Key.wasPressedThisFrame && buttons==3)return 2;
                if(Step==Chapter.Course){
                    if(kb.leftArrowKey.wasPressedThisFrame)return 0;
                    if(kb.rightArrowKey.wasPressedThisFrame)return 1;
                    if(kb.upArrowKey.wasPressedThisFrame)return 2;
                }
            }
            if(Mouse.current!=null && Step==Chapter.Hub && !Frozen && Mouse.current.leftButton.isPressed){
                Ray ray=Camera.main.ScreenPointToRay(Mouse.current.position.ReadValue());
                var plane=new Plane(transform.forward,garden.position);
                if(plane.Raycast(ray,out float d)){
                    V p=garden.InverseTransformPoint(ray.GetPoint(d));GuideLight(p.x,p.y);
                }
            }
            if(Mouse.current!=null && Mouse.current.leftButton.wasPressedThisFrame &&
                Physics.Raycast(Camera.main.ScreenPointToRay(Mouse.current.position.ReadValue()),out var hit))
            {
                int gift=ResultProp(hit.transform);
                if(gift>=0)return gift;
                if(IsSeconds(hit.transform))return SecondsTarget;
                if(IsPortal(hit.transform))return TrialTarget;
                int food=FoodId(hit.transform);
                if(food>=0){ThrowSnack(food);return HandledWorld;}
                if(Offer(FindAt(hit.transform)) || Redirect(hit.transform) || Greet(hit.transform) || CallStar(hit.transform)>=0)return -1;
                return Pick(hit.transform);
            }
#endif
            return -1;
        }
        bool BlockGaze(bool fresh){
            if(fresh && !PalmBusy)return false;
            ResetHold();aimArmed=false;
            return true;
        }
        void ReadControls(float t){
            if(Suspended)return;
            var head=TrackingPose();
            bool fresh=GroundPose(head,out _);
            int aim=!fresh || t<TutorialAt?-1:Aim(head,false);
            if(!wasReady || Step!=inputPage){
                ResetHold();aimArmed=aim<0;inputPage=Step;wasReady=true;
                leftTip.Lost();rightTip.Lost();tap=default;pair=default;
                ResetOrchardInput();
            }
            int pointer=fresh?Aim(head,true):-1;
            if(Frozen && HoldingFood)ResetOrchardInput();
            touchBack=false;
            int direct=Hands(pointer);
            bool blockGaze=BlockGaze(fresh);
            if(!blockGaze && Step==Chapter.Hub && !Frozen && Time.unscaledTime-lastHand>.55f && pointer<0 && !HasSpatialTouch()){
                var gaze=transform.InverseTransformDirection(head.rotation*V.forward);
                if(gaze.z>.65f)GuideLight(gaze.x/gaze.z*1.34f,.34f+gaze.y/gaze.z*1.35f,false);
            }
            bool physicalBack=touchBack;
            int native=Spatial(pointer);
            int press=Desktop();
            if(tap.active || native==HandledWorld){ResetHold();return;}
            int dwell=blockGaze || Frozen || (Step==Chapter.Result && IsQuestFight) || Step==Chapter.Sculpt || Step==Chapter.Tune || Step==Chapter.Confirm ?-1:Hold(aim,Time.unscaledDeltaTime);
            int choice=native>=0?native:direct>=0?direct:press>=0?press:dwell;
            if(choice<0 || Debounced(choice,physicalBack,Time.unscaledTime))return;
            if(choice==ResultPet || choice==ResultPrize){ResultAction(choice,t);return;}
            if(choice==SecondsTarget){OfferSeconds();return;}
            if(choice==TrialTarget){EnterTrial();return;}
            if(choice>=KeyBase){
                int k=choice-KeyBase;
                if(k>=keys.Length || !keys[k].gameObject.activeSelf && k!=0)return;
                if(k==0)lastBack=Time.unscaledTime;
                lastKey=Time.unscaledTime;Key(k,t);tap=default;ResetHold();aimArmed=false;return;
            }
            if(Frozen || t<TutorialAt || t-touched<.42f)return;
            string kind=native>=0?"spatial":direct>=0?"hand":press>=0?"desktop":"head";
            Debug.Log($"[Crest] {Step} input {kind} side {choice}");
            Choose(choice,t);
            ResetHold();aimArmed=false;
        }
    }
}
