using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace Luma {
    public sealed partial class FirstLight {
        // The hatchling shares appearance, never identity. An explicit graft or
        // mutation takes precedence. Old saves are interpreted without migration.
        static bool IsFry(Genome g)=>g!=null && g.origin!=0 && !g.Ash && g.VisibleAge<=1 &&
            g.primary==0 && g.anomaly==0;
        sealed class FryView {
            public readonly Transform rig;
            readonly Transform head,eyes,tail,finL,finR,hairL,hairR,armL,armR,legL,legR;
            public FryView(Transform root){
                rig=root;
                head=root.Find("Head");eyes=head.Find("Eyes");
                tail=root.Find("Tail");
                finL=head.Find("FinL");finR=head.Find("FinR");
                hairL=head.Find("HairL");hairR=head.Find("HairR");
                armL=root.Find("ArmL");armR=root.Find("ArmR");
                legL=root.Find("LegL");legR=root.Find("LegR");
            }
            public void Animate(float t,float pace,float smile,float attack,float recoil,int meal){
                var bounce=Sin(3.7f*t);
                float swim=Sin(4.6f*t),step=Sin(12*t)*pace;
                float blink=SmoothStep(0,1,Clamp01(Abs(Repeat(t+.43f,3.28f)-.1f)*13));
                if(!eyes){
                    // Meshy paints the eyes on the face. Keep the neck and shoulder cuts covered.
                    head.localRotation=Quaternion.Euler(2*bounce+5*attack-6*recoil,4*swim,smile*7+2*Sin(2.41f*t));
                    float flap=5*swim+10*smile;
                    finL.localRotation=Quaternion.Euler(0,0,flap);
                    finR.localRotation=Quaternion.Euler(0,0,-flap);
                    hairL.localRotation=hairR.localRotation=Quaternion.Euler(5*swim,0,3*bounce);
                    float lift=4*bounce+30*smile+21*attack;
                    armL.localRotation=Quaternion.Euler(19*step+34*attack,0,-lift);
                    armR.localRotation=Quaternion.Euler(-19*step+34*attack,0,lift);
                    legL.localRotation=Quaternion.Euler(-25*step,0,0);
                    legR.localRotation=Quaternion.Euler(25*step,0,0);
                    tail.localRotation=Quaternion.Euler(3*bounce,10*swim,6*swim);
                    int trait=meal>0?(meal-1)%3:-1;
                    tail.localScale=V.one*(trait==2?1.34f:1);
                    hairL.localScale=hairR.localScale=new V(1,trait==1?1.4f:1,1);
                    finL.localScale=finR.localScale=new V(trait==0?1.39f:1,1,1);
                    return;
                }
                eyes.localScale=new V(1,Lerp(.12f,1,blink*(1-smile*.53f)),1);
                head.localRotation=Quaternion.Euler(4+2*bounce+11*attack-14*recoil,
                    swim*5,smile*12+3*Sin(2.41f*t));
                eyes.localPosition=new V(0,-.112f,-.031f*(1-eyes.localScale.y));
                float fin=12*swim+24*smile;
                finL.localRotation=Quaternion.Euler(0,0,fin);
                finR.localRotation=Quaternion.Euler(0,0,-fin);
                float trail=5*Sin(t*3.23f+.3f)+8*pace;
                hairL.localRotation=Quaternion.Euler(trail,0,trail*.68f);
                hairR.localRotation=Quaternion.Euler(trail,0,-trail*.68f);
                float wave=12*bounce+52*smile+44*attack;
                armL.localRotation=Quaternion.Euler(24*step-48*attack,0,-wave);
                armR.localRotation=Quaternion.Euler(-24*step-48*attack,0,wave);
                legL.localRotation=Quaternion.Euler(-28*step,0,0);
                legR.localRotation=Quaternion.Euler(28*step,0,0);
                tail.localRotation=Quaternion.Euler(8*bounce,17*swim,9*swim);
                // The first mouthful changes one feature, not the whole species.
                int choice=meal>0?(meal-1)%3:-1;
                tail.localScale=V.one*(choice==2?1.44f:1);
                hairL.localScale=hairR.localScale=V.one*(choice==1?1.14f:1);
                finL.localScale=finR.localScale=V.one*(choice==0?1.46f:1);
            }
        }
        FryView welcome;
        void RevealFry(float t){
            float age=t-answered;
            float reveal=E(age,.48f,.84f);
            var model=welcome.rig;
            Show(model,true);
            Scale(model,.46f*reveal);
            model.localPosition=new V(0,eyeY-.395f+.048f*Sin(PI*reveal),1.22f);
            model.localRotation=Quaternion.Euler(0,42*(1-reveal),0);
            welcome.Animate(age,0,Bell(age,.92f,1.72f),0,0,0);
        }
        sealed partial class LifeRig {
            FryView fry;
            public bool young;
            public void PoseFry(TideDuel.Swimmer u,float t,float load,float guard,float push,bool nursery,float speed){
                var g=u.gene;
                float pulse=Sin(t*4.25f);
                var rig=fry.rig;
                var facing=Quaternion.LookRotation(ToScene(u.face),V.up);
                var feet=ToScene(u.pos);
                float stretch=1+.018f*pulse-guard*.12f+push*.054f;
                float size=(nursery?.70f:.57f)*(g.VisibleAge==0?1:1.09f);
                rig.localScale=new V(1,stretch,1)*size;
                rig.localPosition=feet;
                rig.localRotation=facing*Quaternion.Euler(7*load-6*push,180,2*speed*Sin(t*11));
                fry.Animate(t,speed,Sin(PI*delight),load,push,g.VisibleAge==0?0:g.seasons[0]&15);
                // The original node remains the camera/replay pivot, with no visible mesh.
                bodies[(int)u.plan.frame].localPosition=feet+V.up*(size*.76f);
            }
        }
    }
}
