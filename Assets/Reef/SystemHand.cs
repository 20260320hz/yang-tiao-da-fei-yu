using UnityEngine;
using UnityEngine.XR.Hands;
using V=UnityEngine.Vector3;

namespace Luma {
    public sealed partial class FirstLight {
        // Only opt out of our own gesture recognisers. Never intercept OS events,
        // enable new devices, or require joint tracking for a spatial UI click.
        // The Home icon is confirmed by closing thumb and index. Keep that
        // edge and release with the hand that presented the palm.
        struct PalmGate {
            public bool reserved;
            float until;
            public V tip;
            public bool Read(bool palm,float gap,V point,float now){
                if(palm){reserved=true;until=now+.38f;}
                else if(reserved && now>=until && (gap<0 || gap>=.045f))reserved=false;
                if(gap>=0)tip=point;
                return reserved;
            }
        }
        PalmGate leftPalm,rightPalm;
        bool PalmBusy=>leftPalm.reserved || rightPalm.reserved;
        bool SystemPointer(V device){
            if(!PalmBusy || device.sqrMagnitude<.00001f)return false;
            float a=(device-leftPalm.tip).sqrMagnitude,b=(device-rightPalm.tip).sqrMagnitude;
            return Mathf.Min(a,b)<.15f*.15f && (a<b?leftPalm.reserved:rightPalm.reserved);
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
            return Read(XRHandJointID.Wrist,out var wrist) &&
                Read(XRHandJointID.IndexProximal,out var indexBase) &&
                Read(XRHandJointID.LittleProximal,out var littleBase) &&
                Read(XRHandJointID.ThumbTip,out var thumb) &&
                Read(XRHandJointID.IndexTip,out var index) &&
                Read(XRHandJointID.MiddleTip,out var middle) &&
                Read(XRHandJointID.RingTip,out var ring) &&
                Read(XRHandJointID.LittleTip,out var little) &&
                SystemHandShape(right,viewer,wrist,indexBase,littleBase,thumb,index,middle,ring,little);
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
            if(i<length*.39f || m<length*.42f || r<length*.36f || l<length*.21f)return false;
            if(i>length*.58f && m>length*.62f && r>length*.53f && l>length*.37f)return true;
            // A relaxed palm directed at the wearer also belongs to the system.
            // The opposite cross-product order accounts for the mirrored hand.
            if(Quaternion.Dot(viewer.rotation,viewer.rotation)<.94f)return false;
            V normal=V.Cross(littleBase-wrist,indexBase-wrist)*(right?1:-1);
            return V.Dot(normal.normalized,(viewer.position-knuckles).normalized)>.62f;
        }
    }
}
