using UnityEngine;
using static UnityEngine.Mathf;

namespace Luma {
    public sealed partial class FirstLight {
        sealed partial class FryView {
            // Animate has already restored the resting limbs. The parent positions
            // the fish; solve the short flippers in its final frame, not camera space.
            public void PokePose(float wobble,float look,float anger,float reach,float hug,
                                 Vector3 targetWorld,float side){
                wobble=Clamp(wobble,-1,1);look=Clamp01(look);anger=Clamp01(anger);
                reach=Clamp01(reach);hug=Clamp01(hug);side=side<0?-1:1;
                float jab=reach*(1-hug);
                float rock=wobble*(1-.84f*hug);
                rig.localRotation*=Quaternion.Euler(2.7f*Abs(rock),0,3.8f*rock);
                // Model looks towards -Z. Pitch up to find the player, then tuck
                // the chin as the second hand closes around their fingertip.
                head.localRotation*=Quaternion.Euler(11*look-4*anger-6*hug,
                    -side*(6*look+3*jab),6*rock-side*3*hug);
                float flare=15*anger+8*jab-10*hug;
                finL.localRotation*=Quaternion.Euler(0,0,-flare-9*rock);
                finR.localRotation*=Quaternion.Euler(0,0, flare-9*rock);
                hairL.localRotation*=Quaternion.Euler(6*rock,0,-7*rock);
                hairR.localRotation*=Quaternion.Euler(6*rock,0,-7*rock);
                tail.localRotation*=Quaternion.Euler(7*anger,17*rock+side*12*jab,0);
                if(reach<=0 && hug<=0)return;

                var target=rig.InverseTransformPoint(targetWorld);
                // Keep remote taps and tracking jumps in front of the face, within
                // the fish's reach. Never move the player or the tracked finger.
                target.x=Clamp(target.x,-.29f,.29f);
                target.y=Clamp(target.y,.53f,1.15f);
                target.z=Clamp(target.z,-.55f,-.337f);
                MeetFinger(armL,-1,target,side<0?reach:0,hug);
                MeetFinger(armR, 1,target,side>0?reach:0,hug);
            }

            static void MeetFinger(Transform hand,float sign,Vector3 target,float jab,float hug){
                float amount=Max(jab,hug);
                if(amount<=0)return;
                // Measured distal centres of MeshyFryArmL/R relative to their
                // shoulder pivots. The palms converge on opposite sides of the tip.
                var palm=new Vector3(sign*.281f,-.256f,-.003f);
                float grip=SmoothStep(0,1,hug);
                target.x+=sign*(.044f*grip+.105f*Sin(PI*hug));
                target.y-=.04f*Sin(PI*hug);
                var delta=target-hand.localPosition;
                // First sweep out around the belly, then close. The bounded stretch
                // follows the arm's diagonal axis without thickening its depth.
                float travel=SmoothStep(0,1,amount);
                var arc=Vector3.Lerp(hand.localRotation*palm,delta,travel);
                arc+=new Vector3(sign*.065f,0,-.22f)*Sin(PI*travel);
                var aim=Quaternion.FromToRotation(hand.localRotation*palm,arc);
                hand.localRotation=aim*hand.localRotation;
                float length=Lerp(1,Clamp(delta.magnitude/palm.magnitude,.87f,1.35f),travel);
                hand.localScale=new Vector3(length,length,1);
            }
        }
    }
}
