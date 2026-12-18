using UnityEngine;
using UnityEngine.XR.Hands;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace Luma {
    public sealed partial class FirstLight {
        Transform warm,palmPrint;
        readonly Transform[] ribbons=new Transform[3],gifts=new Transform[6];
        const float ComfortTitleAt=2.16f;
        float greetedAt=-20,comfortedAt;
        int afterMatchLine;
        // A deliberate sweep across the character's projected forehead lets a
        // seated player offer comfort without reaching all the way to the podium.
        struct SaluteTrace {
            int samples;
            float startTime,lastTime;
            V origin,last;
            public bool Stroke(V point,float now){
                // Reject discontinuous tracking, pointing forward at a control
                // and a hand that simply drops through the interaction volume.
                if(samples==0 || now-startTime>.72f || now-lastTime>.115f ||
                   now<lastTime || (point-last).sqrMagnitude>.065f*.065f){
                    samples=1;origin=last=point;startTime=lastTime=now;return false;
                }
                last=point;lastTime=now;samples++;
                var path=point-origin;
                if(Abs(path.y)>.046f || Abs(path.z)>.065f){samples=0;return false;}
                if(samples<4 || now-startTime<.085f || Abs(path.x)<.078f)return false;
                samples=0;
                return true;
            }
        }
        SaluteTrace leftSalute,rightSalute;
        // A distant stroke needs a pointing finger. An open wave or a
        // partly lost hand can cross the same wide volume without petting.
        static bool PointingForBrow(V wrist,V index,V middle,V thumb)=>
            (thumb-index).sqrMagnitude>=.045f*.045f &&
            (index-wrist).sqrMagnitude>(middle-wrist).sqrMagnitude*1.34f;
        bool BrushBrow(XRHand hand,ref SaluteTrace trace,float now){
            if((hand.handedness==Handedness.Left?leftPalm:rightPalm).reserved || ReserveForSystem(hand,lastPose)){
                trace=default;return false;
            }
            if(hand.isTracked && hand.GetJoint(XRHandJointID.IndexTip).TryGetPose(out var tip)){
                V p=transform.InverseTransformPoint(tip.position);
                if(!hand.GetJoint(XRHandJointID.ThumbTip).TryGetPose(out var thumb) ||
                   !hand.GetJoint(XRHandJointID.Wrist).TryGetPose(out var wrist) ||
                   !hand.GetJoint(XRHandJointID.MiddleTip).TryGetPose(out var middle) ||
                   !PointingForBrow(wrist.position,tip.position,middle.position,thumb.position)){
                    trace=default;return false;
                }
                if(Abs(p.x)<.15f && p.y>eyeY-.045f && p.y<eyeY+.142f &&
                   p.z>.29f && p.z<.84f && Contact(tip.position,.018f)<0)
                    return trace.Stroke(p,now);
            }
            trace=default;
            return false;
        }
        bool Toast=>duel.Victory && !duel.Draw;
        void BindWarm(){
            warm=F("Garden").Find("Homecoming");palmPrint=warm.Find("Bump");
            for(int k=0;k<6;k++)gifts[k]=warm.Find("Heart"+k);
            for(int k=0;k<3;k++)ribbons[k]=warm.Find("Glitter"+k);
        }
        void ResetWarm(){
            greetedAt=stolen=-20;afterMatchLine=-1;
            leftSalute=rightSalute=default;
            if(warm)Show(warm,false);
        }
        bool ChargedReply(float time)=>heartReady && IsQuestFight && questSettled && !Toast &&
            trialLines[15] && time-greetedAt>=ComfortTitleAt;
        int VictoryNote(float time)=>ChargedReply(time)?-1:time-greetedAt<3.03f?afterMatchLine:scoutingNote;
        void Acknowledge(float time){
            if(Frozen || Step!=Chapter.Result || duel==null || !duel.Finished ||
               time-stolen<=4.5f || time-greetedAt<3.06f)return;
            greetedAt=time;
            RememberCare(FryExperience.Comfort);
            Voice(Toast?FryVoice.Cue.Happy:FryVoice.Cue.Comfort);
            if(IsQuestFight && questSettled && !Toast && !heartReady){
                heartReady=true;comfortedAt=time;
            }
            if(resultShelf)Show(resultShelf,false);
            int count=(int)(LifePlan.Fold(friend.seed+(uint)(duels+duel.events.Count))%3);
            afterMatchLine=duel.Draw?98:Toast?92+count:95+count;
            Signal(Toast?16:15,.76f);
        }
        // Come together without moving the spectator. The character bows after
        // a loss. A near touch or a distant eye-hand press lets them lean in.
        void Homecoming(float time){
            var model=cubSockets.display;
            if(model.young && !GiftStage && !preview && !Frozen && wasReady && time-entered>.35f && time-stolen>4.5f &&
               UnityEngine.InputSystem.EnhancedTouch.Touch.activeTouches.Count==0 &&
               time-greetedAt>3.06f && !tap.active && handSystem!=null && handSystem.running){
                if(BrushBrow(handSystem.leftHand,ref leftSalute,time) ||
                   BrushBrow(handSystem.rightHand,ref rightSalute,time))Acknowledge(time);
            }else leftSalute=rightSalute=default;
            float beat=time-greetedAt;
            bool touching=beat>=0 && beat<3.06f;
            float closer=touching?E(beat,.07f,.81f)*(1-E(beat,2.13f,3.04f)):0;
            float joy=Bell(beat,.35f,1.73f);
            float bound=Bell(beat,0,.81f)+Bell(beat,2.13f,3.04f);
            // The first hug changes the resting pose. Another hug can replay
            // the cuddle without dropping back to the initial dejected pose.
            float since=time-comfortedAt;
            float courage=heartReady && IsQuestFight && questSettled && !Toast
                ?E(since,1.59f,2.78f)*(1-closer):0;
            float happy=Toast?1:.74f*courage;
            float nod=touching?Sin((beat-.63f)*7)*joy:0;
            float breathe=Sin(time*2.56f);
            float bounce=Toast?.021f*(1+breathe):.004f*breathe;
            float reach=Lerp(1.68f,.754f,closer);
            float size=model.young?.48f:mannequin.plan.frame switch{
                FrameKind.Bud=>.718f,FrameKind.Ember=>.59f,FrameKind.Bell=>.537f,
                FrameKind.Chorus=>.521f,FrameKind.Crescent=>.528f,FrameKind.Reef=>.51f,_=>.566f
            };
            float intimacy=model.young?1.05f:mannequin.plan.frame switch{
                FrameKind.Bud=>1.7f,FrameKind.Crescent=>1.31f,FrameKind.Chorus=>1.28f,
                FrameKind.Reef=>1.33f,FrameKind.Ember=>1.4f,_=>1.46f
            };
            float pulse=Lerp(1,intimacy,closer)+.018f*breathe;
            float stretch=1+.063f*bound+.047f*nod;
            float playful=happy*3.8f*Sin(time*3.46f);
            float mood=Lerp(7,-3,happy)*(1-closer);
            cub.localScale=new V(1,stretch,1)*(size*pulse*reach/1.68f);
            float down=eyeY-.245f*reach/1.68f+closer*.014f;
            cub.localPosition=new V(-.071f*bound+.026f*closer,down+bounce*(1-closer)+.068f*bound+.015f*nod,reach)-garden.localPosition;
            cub.localRotation=Quaternion.Euler(mood+7*nod,3*Sin(time),playful+closer*(Toast?9:-14)+4*nod);
            float smile=E(beat,.64f,.93f)*(1-E(beat,1.57f,1.94f));
            smile=Max(smile,courage*Bell(since,2.96f,3.67f));
            for(int j=0;j<mannequin.anatomy.heads;j++){
                var tilt=Quaternion.Euler(-mood-6*nod,0,Sin(time*2+j)*5+closer*6);
                var eye=cubSockets.eyes[j];
                cubSockets.faces[j].localRotation*=tilt;
                eye.localRotation*=tilt;
                var gaze=eye.localScale;gaze.y*=Lerp(1,.19f,smile);eye.localScale=gaze;
            }
            cubSockets.display.Face(mannequin);
            if(model.young){
                // A win gets an eager double high-five. After a loss the little
                // fish lifts her head, nestles in, then waves before going back.
                float cheer=Bell(beat,.07f,.85f)+Bell(beat,.85f,1.63f);
                float hug=E(beat,.51f,1.03f)*(1-E(beat,1.69f,2.21f));
                float bye=Bell(beat,2.05f,2.79f);
                float lift=Toast?cheer:Max(.63f*hug+.8f*bye,courage*(.37f+.07f*breathe));
                float glance=Toast?4*cheer:-6*(1-closer)+6*hug+10*courage;
                model.ReactFry(Toast?-6*cheer:7*hug,glance,lift);
                cubSockets.display.Expression(time,smile>.64f);
                if(touching){
                    V face=transform.InverseTransformPoint(model.FryFace);
                    // Keep the cheek in the clear space above the fixed replay card.
                    var target=new V(-.024f*lift,eyeY+(GiftStage?.009f:-.055f)+.016f*nod,.637f-.021f*hug);
                    cub.position+=transform.TransformVector((target-face)*closer);
                }
            }
            FollowResultFace();
            Show(warm,touching);
            if(!touching)return;
            warm.localPosition=new V(0,eyeY,0)-garden.localPosition;
            // A bright paw-print answers the tap even on forms without paws.
            float clap=Bell(beat,.16f,1.69f);
            float stamp=E(beat,.16f,.78f);
            var startPrint=GiftStage?new V(.048f,.001f,DeskDepth):new V(-.278f,-.018f,.56f);
            palmPrint.localPosition=V.Lerp(startPrint,new V(GiftStage?.16f:-.16f,.035f,.62f),stamp);
            palmPrint.localRotation=Quaternion.Euler(0,-14,-28+stamp*34);
            Scale(palmPrint,Toast?clap*(1+.23f*Sin(stamp*PI)):0);
            for(int i=0;i<6;i++){
                var heart=gifts[i];
                float p=Clamp01((beat-.08f-i*.218f)/1.36f);
                float wide=i%2==0?-1:1;
                float h=Sin(PI*p);
                float d=1.05f-.41f*h;
                heart.localPosition=new V(wide*d*(.245f+.105f*h+.043f*Sin(i+beat*5)),d*(.39f*p-.087f+.029f*Sin(p*PI)),d);
                heart.localRotation=Quaternion.Euler(0,wide*26,wide*(31-58*p));
                Scale(heart,h*(i%3==0?1.17f:.72f));
            }
            for(int i=0;i<3;i++){
                float p=Clamp01((beat-.28f-i*.14f)/1.82f);
                var rays=ribbons[i];
                rays.localPosition=new V(0,.026f,1.19f+.072f*i);
                rays.localRotation=Quaternion.Euler(i*7,0,p*(i==1?68:-37));
                Scale(rays,Sin(PI*p)*(1+.31f*p));
            }
        }
    }
}
