using UnityEngine;
using static UnityEngine.Mathf;

namespace Luma {
    public sealed partial class FirstLight {
        sealed partial class FryView {
            // Called after Animate, which restores the resting joints every frame.
            // Keep the feet at the physics origin. Only the silhouette follows the impulse.
            public void Combat(TideDuel.Swimmer u,float t,float load,float guard,float push,float speed){
                float hit=Clamp01(u.impact/.32f);
                float shield=Clamp01(guard);
                float recoil=hit*hit*(1-.73f*shield);
                float charge=SmoothStep(0,1,Clamp01(load))*(1-shield);
                float blow=Max(Clamp01(u.flash/.22f),Max(Clamp01(u.dash*7),push));
                blow*=1-shield;
                float wing=Clamp01(u.flap*6);
                float sidestep=Clamp01(u.dodge*7);
                float side=((u.shots+(int)(u.gene.seed&1))&1)==0?1:-1;
                float jab=blow*(u.heavy?1:.8f);
                float sweep=u.kind==Form.Fan?jab:0;
                float ram=u.kind==Form.Rush?jab:0;
                float spit=Max(0,jab-sweep-ram);
                float shiver=Sin(28*t)*charge;
                float flinch=Sin((1-hit)*PI*2)*hit;
                float bank=Clamp(u.face.X*u.vel.Z-u.face.Z*u.vel.X,-1,1);

                // Crouch and puff up, then uncurl on release. Stagger tilts away from
                // the strike. Avoid translating the body across the actual contact.
                float puff=.095f*shield+.12f*charge+.05f*spit-.074f*ram;
                rig.localScale=Vector3.Scale(rig.localScale,
                    new Vector3(1+puff,1-.11f*charge+.066f*ram+.052f*flinch,1+.47f*puff));
                rig.localRotation*=Quaternion.Euler(-4*shield-5*ram+5*recoil,
                    side*(14*sweep-6*charge),-bank*(3*speed+7*sidestep)+side*4*flinch);

                // The face is painted onto the imported mesh. Small nods keep the seam
                // covered while fins and hands do most of the expressive movement.
                head.localRotation*=Quaternion.Euler(-6*shield+7*recoil-4*spit,
                    side*(7*flinch-6*charge+8*sweep),side*(8*recoil+2*shiver));
                float spread=18*charge+24*jab-22*shield+16*wing*Sin(24*t);
                finL.localRotation*=Quaternion.Euler(0,-11*recoil,-spread-9*flinch);
                finR.localRotation*=Quaternion.Euler(0,11*recoil,spread-9*flinch);
                var flick=Quaternion.Euler(10*charge-16*jab+17*flinch,0,6*shiver);
                hairL.localRotation*=flick;hairR.localRotation*=flick;
                tail.localRotation*=Quaternion.Euler(12*shield-14*jab,side*(21*sweep+12*flinch),
                    12*shiver+14*wing*Sin(21*t));

                // Fold both fists forward to guard. Alternate the striking arm for
                // sweeps, tuck the pair for a ram and fling them out when hit.
                float cover=shield*(1-.26f*hit);
                float reach=78*cover+49*ram-29*charge-33*recoil;
                float open=33*cover-23*recoil-15*spit-17*wing;
                float swing=side*(35*sweep+12*spit);
                armL.localRotation*=Quaternion.Euler(reach+swing,-13*cover,open-27*sweep);
                armR.localRotation*=Quaternion.Euler(reach-swing,13*cover,-open+27*sweep);
                float plant=8*charge+12*shield;
                float kick=side*(17*jab+13*recoil)+9*wing*Sin(18*t);
                legL.localRotation*=Quaternion.Euler(kick,0,-plant);
                legR.localRotation*=Quaternion.Euler(-kick,0,plant);
            }
        }
    }
}
