using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace Luma {
    public sealed partial class FirstLight {
        // Move an existing character in metres, never rescale the garden, arena or viewer.
        bool showing,big,following,raising;
        float reveal,castTime,ascent,releaseX,upFrom,trackTime,tinySize,fullSize,viewDepth;
        float horizonDepth=32;
        float homeHeading,homePace,normalMetre,normalDepth;
        readonly System.Collections.Generic.List<MeshFilter> starMeshes=new System.Collections.Generic.List<MeshFilter>(96);
        V homeFeet,heldFeet,launchAt,trackedFinger;
        Transform circus;
        readonly Transform[] flares=new Transform[6];
        void BindCircus(){
            circus=wilds.Find("Circus");BindEncore();
            for(int j=0;j<flares.Length;j++)flares[j]=circus.Find("Sparks"+j);
        }
        // Coordinates are relative to the viewer's floor. This is also the fallback
        // for gaze-only play and devices which momentarily lose a fingertip.
        V ByMe=>new V(0,GroundDrop-.172f-.43f*tinySize,.577f);
        int TitanHint=>big?CheerLine():following?86:79;
        void Peek(){
            if(Frozen || juggling || showing || greeting || roaming || Step!=Chapter.Hub || friend==null)return;
            if(pupil==null || pupil.gene!=friend)pupil=new TideDuel.Swimmer(friend,0);
            homeFeet=petPos;homeHeading=yawPet;homePace=runSpeed;
            reveal=ascent=trackTime=releaseX=0;castTime=2;
            ResetExtreme();showing=true;big=following=raising=false;
            tinySize=.102f+pupil.plan.Gene(118)*.066f;
            float variation=pupil.plan.Gene(119);
            fullSize=3.24f+3.48f*variation;
            viewDepth=3.85f+1.91f*variation;
            // Give high faces room to lean over the viewer. Scale their physical
            // metre and the landing distance together, never the viewer's camera.
            float fit=pupil.plan.frame switch{
                FrameKind.Chorus=>.71f,FrameKind.Sunbird=>.75f,FrameKind.Bell=>.76f,
                FrameKind.Reef=>.79f,FrameKind.Bloom=>.79f,FrameKind.Crescent=>.864f,
                FrameKind.Ray=>.801f,_=>.94f
            };
            fullSize=Max(3.07f,fullSize*fit);
            viewDepth+=.87f*(1-fit)+.39f;
            // Keep the first full leap readable even in the narrow preview camera.
            // Back the tallest sets off a little. Do not rotate a player's head.
            viewDepth+=pupil.plan.frame switch{
                FrameKind.Bell=>.93f,FrameKind.Crescent=>.47f,FrameKind.Ember=>.65f,
                FrameKind.Forge=>.34f,FrameKind.Reef=>.39f,FrameKind.Prowler=>.24f,
                _=>0
            };
            normalMetre=fullSize;normalDepth=viewDepth;
            heldFeet=launchAt=ByMe;
            help=false;rest=0;
            Decorate(false);Signal(14,.58f);
        }
        void Stow(){
            if(!showing)return;
            showing=big=following=raising=false;
            Show(circus,false);Show(encore,false);
            petPos=homeFeet;yawPet=homeHeading;runSpeed=homePace;
            lastGarden=-1;rest=0;
        }
        // Project active meshes into the upright character frame once per toss.
        // This covers a tall mutation or a raised paw without taking control of
        // the viewer. It needs no readable vertex buffer on the headset.
        void FitStar(){
            fullSize=normalMetre;viewDepth=normalDepth;
            if(!cub || cub.lossyScale.x<.01f)return;
            cub.GetComponentsInChildren(false,starMeshes);
            Matrix4x4 root=cub.worldToLocalMatrix;
            float rise=0;
            // The Sunbird fully extends the tips of both wings after takeoff.
            float stroke=pupil.plan.frame==FrameKind.Sunbird?.124f:0;
            // Secondary fins can swing a further 17 degrees during the finale.
            bool fins=pupil.plan.graft==6 || pupil.plan.graft==7 || pupil.plan.secondaryGraft==6 || pupil.plan.secondaryGraft==7;
            if(fins)stroke+=.109f;
            foreach(var item in starMeshes){
                var mesh=item.sharedMesh;
                if(!mesh)continue;
                var bounds=mesh.bounds;
                var matrix=root*item.transform.localToWorldMatrix;
                for(int j=0;j<8;j++){
                    var p=matrix.MultiplyPoint3x4(bounds.center+V.Scale(bounds.extents,
                        new V((j&1)==0?-1:1,(j&2)==0?-1:1,(j&4)==0?-1:1)));
                    // Lean, feet leaving the ground, and a 34-degree vertical half angle.
                    float x=Abs(p.x);
                    float tip=p.y+.145f+stroke+Min(.308f*x,.55f*x*x/Max(.01f,p.y));
                    rise=Max(rise,tip/.626f-p.z+.113f*x);
                }
            }
            starMeshes.Clear();
            if(rise<.4f || !float.IsFinite(rise))return;
            float head=(GroundDrop-(biome==1?.23f:.01f))/.626f;
            // Preserve the actual 19 m scale. Tall crowns and orbiting pieces need more sky.
            horizonDepth=Max(22f,19f*rise-head);
            float limit=fins?7.47f:6.78f;
            fullSize=Clamp((limit+head)/rise,3.07f,normalMetre);
            viewDepth=Max(normalDepth,rise*fullSize-head);
        }
        void Toss(){
            if(!showing || Frozen || reveal<.9f || castTime<1.18f)return;
            if(vast || cosmic>.001f || pocketSize || miniature>.001f){vast=pocketSize=false;return;}
            castTime=trackTime=0;big=!big;
            if(big){
                NewStage();FitStar();launchAt=heldFeet;
                releaseX=Clamp(heldFeet.x*2.4f,-.56f,.56f);
            }else heldFeet=ByMe;
            following=raising=false;
            Signal(big?13:15,.69f);
        }
        void Lift(bool valid,V tip){
            if(big){Conduct(valid,tip);return;}
            if(!showing || Frozen || reveal<.88f || ascent>.001f)return;
            if(!valid || tip.z<.26f || tip.z>.91f || Abs(tip.x)>.46f ||
                tip.y<eyeY-.58f || tip.y>eyeY+.27f){
                raising=false;return;
            }
            // A deliberate rise after catching is enough. A stationary hand and
            // a restored tracking sample at an unrelated location cannot launch it.
            if(following && trackTime>0 && (tip-trackedFinger).sqrMagnitude<.0100f){
                if(!raising || tip.y<upFrom){upFrom=tip.y;raising=true;}
                if(tip.y-upFrom>.161f){Toss();return;}
            }else raising=false;
            trackTime=.17f;following=true;trackedFinger=tip;
        }
        void TitanFrame(float dt){
            reveal=MoveTowards(reveal,1,dt*1.34f);
            castTime+=dt;trackTime-=dt;
            if(trackTime<=0)following=raising=false;
            float u=SmoothStep(0,1,reveal);
            float p=ascent=MoveTowards(ascent,big?1:0,dt*(big?.969f:1.11f));
            float travel=SmoothStep(0,1,p);
            float giant=SmoothStep(0,1,Clamp01((p-.29f)/.71f));
            float bounce=big && castTime>1.03f?
                Sin((castTime-1.03f)*14)*Exp(-Max(0,castTime-1.03f)*4.5f):0;
            // Keep a micro companion out of the camera's near plane, even if a hand
            // rests against the headset. A hand is optional for the entire interaction.
            V hand=following?new V(Clamp(trackedFinger.x,-.33f,.33f),
                Clamp(trackedFinger.y-eyeY+GroundDrop+.035f,.855f,1.22f),Clamp(trackedFinger.z,.445f,.716f)):ByMe;
            heldFeet=V.Lerp(heldFeet,hand,1-Exp(-dt*(following?16:5)));
            V origin=homeFeet*FieldSize+V.forward*FieldDistance;
            V tiny=big?launchAt:heldFeet;
            tiny.y+=.012f*Sin(5*wanderTime);
            V worldFeet=new V(releaseX+.066f*Sin(wanderTime*1.91f),biome==1?.23f:.01f,viewDepth);
            V feet=V.Lerp(origin,V.Lerp(tiny,worldFeet,travel),u);
            feet.y+=.29f*Sin(PI*u)+(big?.86f:.43f)*Sin(PI*travel)+giant*.08f*Max(0,bounce);
            cosmic=MoveTowards(cosmic,vast?1:0,dt*.57f);
            miniature=MoveTowards(miniature,pocketSize?1:0,dt*1.6f);
            float horizon=SmoothStep(0,1,cosmic);
            float metre=Lerp(tinySize,fullSize,giant);
            metre=Lerp(metre,.028f,SmoothStep(0,1,miniature));
            metre=Lerp(metre,19f,horizon);
            feet.z=Lerp(feet.z,horizonDepth,horizon);
            if(!following)feet.y+=miniature*.12f;
            float hop=JumpShape();
            encoreLean=MoveTowards(encoreLean,big && handRun && castTime<=handUntil?Clamp(handLast*1.9f,-1,1):0,dt*3.8f);
            feet.y+=hop*metre*.072f;
            feet.x+=metre*.037f*encoreLean;
            yawPet=LerpAngle(homeHeading,180-encoreLean*22+Sin(wanderTime*1.37f)*(big?11:6),u);
            runSpeed=.28f*(Sin(PI*u)+Sin(PI*p));
            petPos=(feet-V.forward*FieldDistance)/FieldSize;
            PoseCub(pupil,wanderTime,dt);
            cub.localPosition=petPos;
            float raw=cub.localScale.x;
            float roll=SmoothStep(0,1,p)*360*(releaseX<0?1:-1);
            cub.localScale=new V(1-.08f*bounce,1+.16f*bounce+.041f*hop,1)*
                           Lerp(raw,metre/FieldSize,u);
            // Faces trump posture. Even a very tall pet leans to peer down at you.
            int count=pupil.anatomy.heads;
            for(int i=0;i<count;i++){
                var tilt=Quaternion.Euler(Lerp(-7,13,giant)*u,0,5*Sin(2*wanderTime+i));
                cubSockets.faces[i].localRotation*=tilt;
                cubSockets.eyes[i].localRotation*=tilt;
            }
            cubSockets.display.Face(pupil);
            cub.localRotation=Quaternion.Euler(3.7f*Sin(2*wanderTime),0,roll+3.1f*Sin(1.94f*wanderTime)-hop*spinWay*14-encoreLean*4);
            FollowCub();
            var shade=cub.GetChild(4);
            Show(shade,biome!=1 && giant>.87f && !Frozen);
            if(nuzzle.localScale.x<.253f)nuzzle.localScale=V.one*.253f;
            // The background carousel has depth and a clear centre. No full-screen flash.
            Show(circus,big && p>.4f && cosmic<.23f);
            if(!circus.gameObject.activeSelf)return;
            OrbitBurst(feet+V.forward*(.38f*metre)+V.up*(.52f*metre),metre,castTime-.53f,pupil.plan);
            StageShow();
        }
        void OrbitBurst(V center,float size,float elapsed,LifePlan plan){
            circus.localPosition=center;
            circus.localScale=V.one*size;
            float salt=plan.Gene(120);
            for(int i=0;i<flares.Length;i++){
                float t=elapsed-.087f*i;
                bool arc=i<2,cling=i==5;
                float f=Clamp01(t/(arc?1.12f:1.36f));
                var cloud=flares[i];
                Show(cloud,t>0 && (f<1 || arc || cling));
                if(!cloud.gameObject.activeSelf)continue;
                float span=arc || cling?1-Pow(1-f,3):Sin(f*PI/2);
                float spread=arc?.85f+.06f*i:cling?.956f:1+f*.44f;
                float factor=span*spread;
                float w=(i%2==0?1:-1)*(arc?13:31);
                cloud.localRotation=Quaternion.Euler(arc?15*Sin(t):0,arc?22*Cos(salt*3+t):0,w*t+salt*105);
                cloud.localScale=new V(1,1,1)*(factor+.03f*Sin(t*3+i)*span);
                cloud.localPosition=new V(0,0,arc?0:cling?-.15f:-f*.31f);
            }
        }
    }
}
