using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace Luma {
    public sealed partial class FirstLight {
        // A successful block cuts the guard timer short, but sets the same .32 s
        // impact timer as a clean hit. Follow the actual contact on both rigs.
        struct ClashRead {
            public bool blocked,landed;
            public float brace,compression,parried;
            public ClashRead(float t,Signs incoming,Signs outgoing){
                float age=t-incoming.at;
                blocked=incoming.last.blocked && age>=0 && age<.33f;
                brace=blocked?1-E(age,.094f,.236f):0;
                compression=blocked?Bell(age,-.012f,.145f):0;
                float since=t-outgoing.at;
                landed=outgoing.last.damage>0 && !outgoing.last.blocked &&
                    (outgoing.last.charged || outgoing.last.ram) && since>=.105f && since<.41f;
                parried=outgoing.last.blocked && since>=0 && since<.238f && TideArts.IsMelee(outgoing.last.skill)
                    ?E(since,.012f,.09f)*(1-E(since,.11f,.238f)):0;
            }
        }
        sealed partial class LifeRig {
            ClashRead clash;
            public void ReadClash(float t,Signs incoming,Signs outgoing){
                clash=new ClashRead(t,incoming,outgoing);
                if(fry!=null)fry.clash=clash;
            }
        }
        sealed partial class FryView {
            public ClashRead clash;
            // PoseFry and Animate restore the baseline before each sample, including
            // slow motion and replays. No visual state advances the simulation.
            public void Combat(TideDuel.Swimmer u,float t,float load,float guard,float push,float speed){
                bool body=u.kind==Form.Rush,fan=u.kind==Form.Fan;
                bool counter=TideArts.Cast(u.choice)==TideArts.Rhythm.Riposte;
                // Strike increments shots on release. Keep the winding arm through impact.
                int number=u.shots+(u.wind>0?1:0);
                float side=((number+(int)(u.gene.seed&1))&1)==0?1:-1;
                float shield=Max(Clamp01(guard),clash.brace),hit=clash.blocked?0:Clamp01(u.impact/.32f);
                float catchHit=clash.blocked?clash.compression:shield*hit;
                float recoil=hit*hit*(1-shield);
                float rebound=Sin((1-hit)*PI*2)*hit*(1-shield);
                float free=(1-shield)*(1-recoil);
                // The palm starts sweeping forward in the final third of the
                // wind-up. Strike resolves immediately, with no animation delay.
                float release=SmoothStep(0,1,(load-.64f)/.36f);
                float loadUp=SmoothStep(0,1,load/.64f)*(1-release)*free;
                float dodge=SmoothStep(0,1,u.dodge/.123f)*free;
                float bounce=clash.parried*free*(1-dodge);
                // Readable even in the inset. A hit takes precedence over
                // celebrating a trade. Do not advance an independent animation clock.
                bool flinch=hit>.58f || catchHit>.68f;
                bool proud=clash.landed && hit<=0 && shield<.1f && u.hp>0 && u.wind<=0;
                Expression(flinch,proud);
                float focus=Max(shield, Max(loadUp,bounce));
                PokeBrow(flinch || proud || focus<.13f?0:SmoothStep(.35f,1,focus));
                float bank=Clamp(u.face.X*u.vel.Z-u.face.Z*u.vel.X,-1,1);
                float slip=u.face.X*u.slip.Z-u.face.Z*u.slip.X;
                float lean=dodge*(Abs(slip)>.12f?Sign(slip):bank);
                float flap=Clamp01(u.flap*6)*Sin(24*t);

                // The last .31s after real contact and .23s after a miss use separate
                // recoveries. Carry the shoulder into contact, then rock onto the heels.
                float stop=body && u.dash<=0?Clamp01(u.rest/(u.contact?.31f:.23f)):0;
                float brake=Sin(PI*stop)*free;
                bool heavy=u.wind>0?u.Charged:u.heavy;
                float drive=body?free*(u.dash>0?1:Max(release,SmoothStep(0,1,(stop-.64f)/.36f))):0;
                float burst=Max(release,SmoothStep(0,1,u.flash/(heavy?.115f:.167f)))*free;
                float swing=fan?burst:0,cast=body || fan?0:burst;
                float hook=fan && !counter && !heavy?Sin(PI*Clamp01(1-u.flash/.22f))*free:0;
                float power=heavy?swing:0;
                float spring=counter?Max(swing,drive):0;
                float thrust=Max(drive,swing);
                float stagger=Clamp01(u.stagger*8);
                float shake=Sin(29*t)*loadUp;
                float squash=.115f*loadUp+.139f*brake+.085f*dodge+.092f*catchHit+.068f*stagger;
                rig.localScale=V.Scale(rig.localScale,new V(1+.72f*squash+.06f*cast,
                    1-squash+.073f*power+.046f*rebound,1+.53f*squash+.09f*drive));
                float pitch=5*loadUp-7*release-6*shield-(11+4*push)*drive-6*swing+11*recoil+4*cast+(u.contact?10:-7)*brake
                    +9*catchHit+14*bounce-5*dodge;
                float twist=side*(-13*loadUp+11*swing+6*power+5*drive+6*hook-19*bounce)+7*lean;
                float roll=-11*lean-2*bank*speed+side*(5*rebound-4*drive+5*brake);
                rig.localRotation*=Quaternion.Euler(Clamp(pitch,-15,14),Clamp(twist,-19,19),Clamp(roll,-13,13));

                // The painted face keeps sight of the opponent. Fins and hair trail
                // the change of direction, while the tail snaps back after a miss.
                head.localRotation*=Quaternion.Euler(6*drive-6*shield+5*recoil-6*cast-5*brake,
                    -.64f*twist+side*5*rebound,-.55f*roll+side*(7*recoil+2*shake));
                float spread=18*loadUp+25*swing-25*shield+18*flap-19*drive+21*brake+23*bounce;
                finL.localRotation*=Quaternion.Euler(0,-14*recoil,-spread-12*lean);
                finR.localRotation*=Quaternion.Euler(0,14*recoil,spread-12*lean);
                var flick=Quaternion.Euler(11*loadUp-18*thrust+23*brake+14*rebound,0,8*lean+5*shake);
                hairL.localRotation*=flick;hairR.localRotation*=flick;
                tail.localRotation*=Quaternion.Euler(14*shield-18*thrust+22*brake,
                    -2*twist+side*16*rebound,12*shake+16*flap-18*lean);

                // Aim the diagonal Meshy flippers by the measured tip. The off hand
                // covers the cheek on a counter, but opens to balance an ordinary hook.
                void Arm(Transform hand,float sign){
                    bool lead=sign==side;
                    var palm=new V(sign*.281f,-.256f,-.003f);
                    var aim=hand.localRotation*palm;
                    var duck=sign*lean>0?new V(sign*.23f,-.29f,.08f):new V(-sign*.045f,.16f,-.36f);
                    aim=V.Lerp(aim,lead?new V(sign*.376f,.025f,.035f):new V(-sign*.09f,.09f,-.36f),loadUp);
                    aim=V.Lerp(aim,new V(-sign*.134f,-.035f,-.363f),cast);
                    aim=V.Lerp(aim,new V(sign*.32f,-.14f,u.contact?-.14f:.17f),brake);
                    aim=V.Lerp(aim,lead?new V(-sign*.09f,.02f,-.38f):new V(sign*.17f,-.05f,.34f),drive);
                    var guardTip=new V(-sign*(.113f+.061f*catchHit),.15f-.09f*catchHit,-.355f);
                    var punch=new V(sign*(.078f-.24f*hook-.14f*spring),.048f+.14f*power,-.39f);
                    var balance=counter?guardTip:new V(sign*.33f,-.18f,.042f);
                    aim=V.Lerp(aim,lead?punch:balance,swing);
                    // A stopped fist snaps up and out while the other covers the jaw.
                    aim=V.Lerp(aim,lead?new V(sign*.30f,.205f,-.086f):guardTip,bounce);
                    aim=V.Lerp(aim,duck,dodge);
                    aim=V.Lerp(aim,guardTip,shield);
                    aim=V.Lerp(aim,new V(sign*.31f,lead?.23f:.09f,.095f),recoil);
                    hand.localRotation=Quaternion.FromToRotation(hand.localRotation*palm,aim)*hand.localRotation;
                    float reach=1+(lead?(.12f*drive+.15f*swing+.17f*power+.09f*spring):0)+.08f*shield+.22f*cast;
                    reach=Lerp(reach,.94f,Max(catchHit,bounce));
                    hand.localScale=new V(reach,reach,1);
                }
                Arm(armL,-1);Arm(armR,1);
                float plant=10*loadUp+13*shield+14*brake;
                float kick=side*(17*thrust-14*brake+11*recoil)+9*flap;
                legL.localRotation*=Quaternion.Euler(kick,0,-plant+14*lean);
                legR.localRotation*=Quaternion.Euler(-kick,0,plant+14*lean);
                if(!eyes && u.grounded){
                    // Resolve only the visual soles against the rig's floor. The ring
                    // root, physical body and horizontal hit position never move.
                    var up=V.Scale(Quaternion.Inverse(rig.localRotation)*V.up,rig.localScale);
                    float Sole(Transform foot,float sign){
                        var n=Quaternion.Inverse(foot.localRotation)*up;
                        return V.Dot(up,foot.localPosition)-.281f*n.y-.011f*sign*n.x-.031f*n.z
                            -.052f*Abs(n.x)-.064f*Abs(n.z);
                    }
                    rig.localPosition-=V.up*Min(Sole(legL,-1),Sole(legR,1));
                }
            }
        }
    }
}
