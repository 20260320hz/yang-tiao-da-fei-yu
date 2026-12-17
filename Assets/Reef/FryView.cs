using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace Luma {
    public sealed partial class FirstLight {
        // Keep the companion recognisable after the second meal. The giant
        // reveal and deliberate mutations can still expose the full body plan.
        internal static bool IsFry(Genome g)=>g!=null && g.origin!=0 && !g.Ash && g.anomaly==0;
        sealed partial class FryView {
            public readonly Transform rig;
            readonly Transform blinkLids,smileLids;
            public void Expression(bool blink,bool smile){
                if(!blinkLids || !smileLids)return;
                Show(blinkLids,blink && !smile);
                Show(smileLids,smile);
            }
            readonly Transform head,eyes,tail,finL,finR,hairL,hairR,armL,armR,legL,legR;
            public FryView(Transform root){
                rig=root;
                head=root.Find("Head");eyes=head.Find("Eyes");
                blinkLids=head.Find("BlinkLids");smileLids=head.Find("SmileLids");
                pin=head.Find("ShellPin");
                tail=root.Find("Tail");
                finL=head.Find("FinL");finR=head.Find("FinR");
                hairL=head.Find("HairL");hairR=head.Find("HairR");
                armL=root.Find("ArmL");armR=root.Find("ArmR");
                legL=root.Find("LegL");legR=root.Find("LegR");
            }
            public V FacePoint=>head.TransformPoint(new V(0,.239f,-.317f));
            public V LipPoint=>head.TransformPoint(new V(0,.125f,-.292f));
            public void React(float tilt,float nod,float wave){
                head.localRotation*=Quaternion.Euler(nod,0,tilt);
                float up=Clamp01(wave);
                armL.localRotation*=Quaternion.Euler(16*up,0,-26*up);
                armR.localRotation*=Quaternion.Euler(16*up,0,26*up);
                finL.localRotation*=Quaternion.Euler(0,0,-11*up);
                finR.localRotation*=Quaternion.Euler(0,0,11*up);
            }
            public void Watch(float yaw,float pitch){
                head.localRotation*=Quaternion.Euler(pitch,yaw,-.14f*yaw);
            }
            public void Reach(float side,float lift,float eager,float chew){
                // Model faces -Z. A positive yaw therefore looks to screen left.
                head.localRotation*=Quaternion.Euler(11*lift-7*chew,-18*side,3*side);
                float left=eager*(1-Max(0,side)),right=eager*(1+Min(0,side));
                armL.localRotation*=Quaternion.Euler(39*left,0,-28*left);
                armR.localRotation*=Quaternion.Euler(39*right,0,28*right);
                finL.localRotation*=Quaternion.Euler(0,0,-14*chew);
                finR.localRotation*=Quaternion.Euler(0,0,14*chew);
                rig.localScale=V.Scale(rig.localScale,new V(1+.073f*chew,1-.059f*chew,1+.08f*chew));
            }
            public void Accents(LifePlan plan,System.Action<Transform,Color> tint){
                float stage=Clamp01((plan.age-1)*.34f);
                Color hue=Color.Lerp(Color.white,plan.light,.78f*stage);
                Color accent=Color.Lerp(Color.white,plan.trim,.69f*stage);
                tint(finL,hue);tint(finR,hue);tint(tail,accent);
                tint(hairL,accent);tint(hairR,accent);
            }
            public void Growth(V growth,float fanWidth){
                finL.localScale=finR.localScale=V.Scale(finL.localScale,new V(growth.x,1+.3f*(growth.x-1),1));
                hairL.localScale=hairR.localScale=V.Scale(hairL.localScale,new V(1,growth.y,1));
                tail.localScale=V.Scale(tail.localScale,new V(growth.z,fanWidth*(1+.35f*(growth.z-1)),1));
            }
            public void Animate(float t,float pace,float smile,float attack,float recoil,int meal){
                armL.localScale=armR.localScale=V.one;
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
            // Apply once at the end of a pose. Toggling a face mesh off and on
            // within the frame sends redundant changes to the Spatial renderer.
            public void Expression(float time,bool smile=false,bool flinch=false,bool replying=false){
                if(!young)return;
                if(!replying)fry.PokeBrow(0);
                float beat=Repeat(time+.67f,9.73f);
                bool blink=beat<.091f || Abs(beat-3.58f)<.053f || Abs(beat-6.01f)<.048f;
                fry.Expression(flinch || !replying && blink,smile);
            }
            public void Temper(Genome g,float t,float pace,float joy,bool eating,bool held,bool greeting){
                fry.Respond(g,t,pace,joy,eating,held,greeting);
            }
            public V FryFace=>fry.FacePoint;
            public V FryMouth=>fry.LipPoint;
            public void WatchFry(float yaw,float pitch){
                if(young)fry.Watch(yaw,pitch);
            }
            public void ReactFry(float tilt,float nod,float wave){
                if(young)fry.React(tilt,nod,wave);
            }
            public void ReachFood(float side,float lift,float eager,float chew){
                if(young)fry.Reach(Clamp(side,-1,1),Clamp(lift,-1,1),Clamp01(eager),Clamp01(chew));
            }
            int crown,charm;
            V growth;
            float plump,fanWidth,unfurl;
            bool sail;
            void DressFish(LifePlan k){
                // Recompute from the visible history, never the hidden future of
                // a rewound fish. The first bite remains visible on every path.
                crown=k.age>=2?(int)k.frame:0;
                charm=k.graft==crown?k.secondaryGraft:k.graft;
                if(k.secondaryGraft!=0 && k.graft!=crown){
                    crown=k.graft;charm=k.secondaryGraft;
                }
                if(crown==0){crown=charm;charm=0;}
                if(crown==charm)charm=0;
                var g=fitted.gene;
                // Keep flight legible even when the selected trophy changes.
                sail=(k.age>=2 || g.HasRelic(6) || g.HasRelic(7)) && fitted.anatomy.wings>0;
                for(int i=0;i<extra.Length;i++){
                    int id=1+i/2;
                    Show(extra[i],id==crown || id==charm || id==6 && sail);
                }
                growth=V.one;
                for(int i=1;i<k.age;i++){
                    int kind=((g.seasons[i]&15)-1)%3;
                    growth[kind]+=.066f+.012f*(g.seasons[i]>>4);
                }
                plump=1+Max(0,k.age-1)*(.021f+.016f*k.Gene(260))+.18f*(growth.y-1);
                float age=Clamp01((k.age-1)*.28f);
                growth.x+=age*k.Gene(262)*.23f;
                growth.y+=age*k.Gene(263)*.21f;
                growth.z+=age*k.Gene(264)*.27f+(g.HasRelic(4)?.37f:0);
                fanWidth=1+age*(k.Gene(265)-.5f)*.6f;
                fry.Accents(k,Tint);
                fry.FitPin(g,Tint);
            }
            void FishPair(int id,bool low,Transform rig,float t,float load,float guard,float speed){
                if(id==0)return;
                bool wings=id==6;
                bool mitts=id==2 || id==9;
                if(wings)low=false;
                float phase=t*(wings?5.6f+speed*4:3.2f)+fitted.plan.Gene(261)*6.28f;
                float size=(low?.59f:wings?(fitted.anatomy.wings>=4?1.25f:.96f):mitts?.66f:.78f)*(.88f+.03f*fitted.plan.age);
                if(wings)size*=1+.23f*Clamp01(fitted.flap*6);
                for(int side=0;side<2;side++){
                    float sign=side==0?-1:1;
                    float sway=Sin(phase+side*.31f);
                    var part=extra[(id-1)*2+1-side];
                    float y=mitts?.476f:low?.44f:wings?.68f:1.153f;
                    var anchor=new V(sign*(mitts?.245f:low?.355f:wings?.281f:.337f),y+.017f*sway,mitts?-.086f:low?-.06f:wings?.16f:.055f);
                    part.localPosition=rig.localPosition+rig.localRotation*V.Scale(anchor,rig.localScale);
                    float attack=Clamp01(fitted.flash/.22f);
                    if(mitts)part.localPosition+=rig.localRotation*new V(-sign*guard*.17f,.16f*guard,-.17f*attack);
                    float flap=wings?23+Clamp01(fitted.flap*6)*24:6;
                    part.localRotation=rig.localRotation*Quaternion.Euler(5*sway,180+sign*(wings?16:8),sign*((mitts?-17:low?-26:13)+sway*flap+16*load-20*guard));
                    part.localScale=rig.localScale*(size*(1+.07f*load+.06f*guard)*unfurl);
                }
            }
            public void PoseFry(TideDuel.Swimmer u,float t,float load,float guard,float push,bool nursery,float speed,float progress){
                var g=u.gene;
                float pulse=Sin(t*4.25f);
                var rig=fry.rig;
                var facing=Quaternion.LookRotation(ToScene(u.face),V.up);
                var feet=ToScene(u.pos);
                float stretch=1+.018f*pulse-guard*.12f+push*.054f;
                float size=(nursery?.70f:.57f)*(g.VisibleAge==0?1:1.09f);
                float width=Lerp(Max(1,plump-.06f),plump,progress);
                unfurl=Lerp(.27f,1,progress)+.14f*Sin(PI*progress);
                rig.localScale=new V(width,stretch,1+(width-1)*.56f)*size;
                rig.localPosition=feet;
                rig.localRotation=facing*Quaternion.Euler(7*load-6*push,180,2*speed*Sin(t*11));
                fry.Animate(t,speed,Sin(PI*delight),load,push,g.VisibleAge==0?0:g.seasons[0]&15);
                fry.Growth(V.Lerp(V.one,growth,.68f+.32f*progress),Lerp(1,fanWidth,progress));
                fry.SwingPin(t,progress,speed);
                if(!nursery)fry.Combat(u,t,load,guard,push,speed);
                FishPair(crown,false,rig,t,load,guard,speed);
                FishPair(charm,true,rig,t,load,guard,speed);
                if(sail && crown!=6 && charm!=6)FishPair(6,false,rig,t,load,guard,speed);
                // The original node remains the camera/replay pivot, with no visible mesh.
                bodies[(int)u.plan.frame].localPosition=feet+V.up*(size*.76f);
            }
        }
    }
}
