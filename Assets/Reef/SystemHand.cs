using UnityEngine;
using UnityEngine.XR.Hands;
using SpatialInputSupport=ByteDance.PICO.SpatialAdapter.SpatialInputSupport;
using Touch=UnityEngine.InputSystem.EnhancedTouch.Touch;
using V=UnityEngine.Vector3;

namespace Luma {
    public sealed partial class FirstLight {
        // Only opt out of our own gesture recognisers. Never intercept OS events,
        // enable new devices, or require joint tracking for a spatial UI click.
        // The Home icon is confirmed by closing thumb and index. Keep that
        // edge and release with the hand that presented the palm.
        struct PalmGate {
            public bool reserved,located,pinched,pressing;
            public int sampleFrame;
            float until;
            public V tip;
            public bool Read(bool palm,float gap,V point,float now){
                sampleFrame=Time.frameCount;
                if(palm){reserved=true;until=now+.38f;}
                else if(reserved && now>=until && (gap<0 || gap>=.045f))reserved=false;
                located=gap>=0 && float.IsFinite(point.sqrMagnitude);
                pressing=false;
                pinched=located && gap<(pinched?.045f:.026f);
                if(located)tip=point;
                return reserved;
            }
        }
        PalmGate leftPalm,rightPalm;
        bool PalmBusy=>leftPalm.reserved || rightPalm.reserved;
        int PointerHand(V device){
            // Use the input device, never the distant ray hit. Discard stale
            // joints and ambiguous matches when the hands cross.
            if(device.sqrMagnitude>=.00001f && float.IsFinite(device.sqrMagnitude)){
                float a=leftPalm.located?V.Distance(device,leftPalm.tip):float.PositiveInfinity;
                float b=rightPalm.located?V.Distance(device,rightPalm.tip):float.PositiveInfinity;
                if(a<.15f && a+.018f<b)return 1;
                if(b<.15f && b+.018f<a)return 2;
            }
            // Native clicks with no joints are valid. Only need affirmative
            // evidence from the other hand while Home is being presented.
            if(PalmBusy){
                if(!leftPalm.reserved && (leftPalm.pinched || leftPalm.pressing))return 1;
                if(!rightPalm.reserved && (rightPalm.pinched || rightPalm.pressing))return 2;
            }
            return 0;
        }
        bool AcceptPointer(int id,bool begin,V device){
            // A missing device position on release must not change hands.
            // A rejected begin never acquires the capture, even if the palm
            // has closed or the app has regained focus by the next sample.
            if(tap.active ? !tap.Owns(id) : !begin)return false;
            int owner=tap.active?tap.hand:0;
            if(owner==0)owner=PointerHand(device);
            if(owner==0 ? PalmBusy : owner==1 ? leftPalm.reserved : rightPalm.reserved)return false;
            tap.hand=owner;
            return true;
        }
        // Joint input runs before Spatial(). Exempt only a native sample
        // positively located on the opposite, system-reserved palm. A native
        // game press, missing position or uncertain owner keeps priority.
        bool OtherSystemPointer(int hand,V device,bool begin){
            if(tap.active || !leftPalm.located || !rightPalm.located ||
               leftPalm.reserved==rightPalm.reserved)return false;
            // During the left hand's orchard pass the right joints may still
            // be from the preceding frame. Don't guess on a brand new press.
            if(begin && leftPalm.sampleFrame!=rightPalm.sampleFrame)return false;
            int systemHand=leftPalm.reserved?1:2;
            return hand==3-systemHand && PointerHand(device)==systemHand;
        }
        // SpatialAdapter 6.3.0 (Android and Standalone) allocates two
        // inputStates and indexes [touchId - 1] without checking bounds.
        // EnhancedTouch can also contain unrelated touchscreen contacts.
        static bool SpatialId(int id)=>id==1 || id==2;
        static bool HasSpatialTouch(){
            foreach(var touch in Touch.activeTouches)if(SpatialId(touch.touchId))return true;
            return false;
        }
        bool NativeBlocksJoint(int hand){
            foreach(var touch in Touch.activeTouches){
                if(!SpatialId(touch.touchId))continue;
                if(!PalmBusy || hand==0)return true;
                var state=SpatialInputSupport.GetInputState(touch);
                if(!OtherSystemPointer(hand,state.devicePosition,touch.phase==UnityEngine.InputSystem.TouchPhase.Began))return true;
            }
            return false;
        }
        static bool ReserveForSystem(XRHand hand)=>ReserveForSystem(hand,default);
        static bool ReserveForSystem(XRHand hand,Pose viewer){
            if(hand.handedness!=Handedness.Left && hand.handedness!=Handedness.Right)return false;
            bool right=hand.handedness==Handedness.Right;
#if ENABLE_VR || UNITY_GAMECORE
            // Some XR Hands providers publish explicit menu flags. PICO Spatial's
            // PicoAimHand reports only AimComputed, which is NOT a system gesture.
            var aim=right?MetaAimHand.right:MetaAimHand.left;
            if(aim!=null && aim.added && aim.aimFlags!=null &&
                ((MetaAimFlags)aim.aimFlags.ReadValue()&(MetaAimFlags.SystemGesture|MetaAimFlags.MenuPressed))!=0)
                return true;
#endif
            if(!hand.isTracked)return false;
            bool Read(XRHandJointID joint,out V p){
                bool ok=hand.GetJoint(joint).TryGetPose(out var pose);
                p=pose.position;
                return ok && float.IsFinite(p.sqrMagnitude);
            }
            if(!Read(XRHandJointID.Wrist,out var wrist) ||
               !Read(XRHandJointID.IndexProximal,out var indexBase) ||
               !Read(XRHandJointID.LittleProximal,out var littleBase) ||
               !Read(XRHandJointID.IndexTip,out var index))return false;
            // The outer fingertip is easily occluded by a thumb during Home.
            // Missing is distinct from curled. Only infer an open hand when
            // three long fingers are visible and all visible ones agree.
            V Tip(XRHandJointID joint)=>Read(joint,out var p)?p:new V(float.NaN,0,0);
            return SystemHandShape(right,viewer,wrist,indexBase,littleBase,
                Tip(XRHandJointID.ThumbTip),index,Tip(XRHandJointID.MiddleTip),
                Tip(XRHandJointID.RingTip),Tip(XRHandJointID.LittleTip));
        }

        static bool SystemHandShape(bool right,Pose viewer,V wrist,V indexBase,V littleBase,
                                    V thumb,V index,V middle,V ring,V little){
            // Preserve the existing thumb/index pinch, including its release margin.
            if((thumb-index).sqrMagnitude<.045f*.045f)return false;
            V knuckles=(indexBase+littleBase)*.5f;
            V along=knuckles-wrist;
            float length=along.magnitude,width=(indexBase-littleBase).magnitude;
            if(!(length>.035f && length<.155f && width>.025f && width<.13f))return false;
            along/=length;
            // Measure extension relative to each knuckle, not a fixed world axis.
            // A pointing index by itself, a fist, and a curved grip stay playable.
            float i=V.Dot(index-indexBase,along),l=V.Dot(little-littleBase,along);
            float m=V.Dot(middle-V.Lerp(indexBase,littleBase,.33f),along);
            float r=V.Dot(ring-V.Lerp(indexBase,littleBase,.67f),along);
            bool hasM=float.IsFinite(m),hasR=float.IsFinite(r),hasL=float.IsFinite(l);
            if(!float.IsFinite(i) || (hasM?1:0)+(hasR?1:0)+(hasL?1:0)<2)return false;
            if(i<length*.39f || hasM && m<length*.42f || hasR && r<length*.36f || hasL && l<length*.21f)return false;
            if(i>length*.58f && (!hasM || m>length*.62f) && (!hasR || r>length*.53f) && (!hasL || l>length*.37f))return true;
            // A relaxed palm directed at the wearer also belongs to the system.
            // The opposite cross-product order accounts for the mirrored hand.
            if(Quaternion.Dot(viewer.rotation,viewer.rotation)<.94f)return false;
            V normal=V.Cross(littleBase-wrist,indexBase-wrist)*(right?1:-1);
            return V.Dot(normal.normalized,(viewer.position-knuckles).normalized)>.62f;
        }
    }
}
