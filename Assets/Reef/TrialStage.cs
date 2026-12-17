using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace Luma {
    public sealed partial class FirstLight {
        const int TrialTarget=1188,SecondsTarget=1189;
        const float TrialScale=DeskDepth/.548f,TrialReach=.078f*TrialScale;
        Transform trialStage,portal,orbit,seconds;
        readonly Transform[] trialLines=new Transform[16];
        int trialLine=-1;
        float trialClock;
        void BindTrial(){
            trialStage=F("ReefTrial");
            if(!trialStage)return;
            seconds=trialStage.Find("Seconds");
            portal=trialStage.Find("Portal");
            orbit=portal.Find("Orbit");
            for(int i=0;i<trialLines.Length;i++)trialLines[i]=trialStage.Find("Line"+i);
            Show(trialStage,false);
        }
        bool TrialVisible=>portal && portal.gameObject.activeInHierarchy;
        bool IsPortal(Transform hit)=>TrialVisible && hit && (hit==portal || hit.IsChildOf(portal));
        bool SecondsVisible=>seconds && seconds.gameObject.activeInHierarchy && !shopping && CanTaste;
        bool IsSeconds(Transform hit)=>SecondsVisible && hit && hit.IsChildOf(seconds);
        void OfferSeconds(){
            if(!SecondsVisible || tap.active || HoldingFood || !BeginOrchard())return;
            // Returning from the first tray does not discard the hatchling.
            // Re-enter the lesson with the same genome, without NewEgg.
            if(challenge==0){firstBite=-1;teachingMeal=true;}
            mealAt=trialClock;
            firstThrowAt=wanderTime+.35f;
            lastKey=Time.unscaledTime;ResetHold();aimArmed=false;
            Layout(trialClock);
        }
        void EnterTrial(){
            if(!TrialVisible || Frozen || Step!=Chapter.Hub || tap.active || HoldingFood)return;
            if(!StartQuest(trialClock))return;
            tap=default;ResetHold();ResetOrchardInput();aimArmed=false;
            lastKey=Time.unscaledTime;
        }
        int RematchLine(){
            if((learnedForms&(1<<(int)Form.Rush))!=0)return 7;
            if((learnedForms&(1<<(int)Form.Fan))!=0)return 8;
            return 6;
        }
        void TrialFrame(float t){
            if(!trialStage)return;
            trialClock=t;
            bool field=!Frozen && compactHub && Step==Chapter.Hub && friend!=null;
            bool quiet=field && !toolsOpen && !roaming && !juggling && !showing && !tasting &&
                !shopping && !greeting && !help && !prank.live && visitorLine<0 && habitat.visitor==0;
            int cue=Frozen?-1:QuestCue;
            bool invite=quiet && challenge>0 && cue>=0 && !QuietLesson(t);
            bool mood=field && greeting && pokePhase==0 && approach>.86f && !depart && IsFry(friend);
            bool banner=!Frozen && IsQuestFight && (Step==Chapter.Result || Step==Chapter.Fight && t-entered<1.64f);
            if(banner && Step==Chapter.Result && resultShelf)
                banner=GiftsLive && (!Toast || resultPrize.gameObject.activeInHierarchy);
            int line=mood?10+FryTemper.Kind(friend):invite || banner?cue:-1;
            // The invitation at home keeps the opponent's name. In the ring
            // let her call out the actual form she can catch on the rematch.
            if(banner && (cue>=6 || Step==Chapter.Fight && learnedForms!=0))
                line=RematchLine();
            // On a repeat clear the final part may already be worn. Celebrate
            // the win without offering another copy or directing a tap at air.
            if(cue==5 && GiftsLive && friend.primary==OfferedPrize && trialLines[9])line=9;
            if(!Frozen && IsQuestFight && Step==Chapter.Result && !Toast && questSettled){
                // Once comforted the next rematch starts charged, even if
                // the player first goes home. Do not cover the close hug.
                if(ChargedReply(t))line=15;
                else if(GiftsLive && t-entered>=1.74f)line=14;
                if(line>=14 && !trialLines[line])line=cue;
            }
            if(line!=trialLine){
                if(trialLine>=0)Show(trialLines[trialLine],false);
                trialLine=line;
                if(line>=0)Show(trialLines[line],true);
            }
            Show(portal,invite);
            bool again=seconds && quiet && CanTaste && !QuietLesson(t);
            if(seconds)Show(seconds,again);
            Show(trialStage,line>=0 || again);
            if(again){
                seconds.localPosition=new V(.103f,eyeY-.127f,.347f);
                seconds.localScale=V.one*.32f;
                seconds.localRotation=Quaternion.Euler(5,14*Sin(t*1.8f),7*Sin(t*2.1f));
            }
            if(line<0)return;
            if(invite){
                // The collider stays under the visible disc. Only the sparks rotate.
                var offset=new V(-.224f,-.079f+.005f*Sin(t*2.35f),.548f)*TrialScale;
                portal.localPosition=V.up*eyeY+offset;
                portal.localRotation=Quaternion.LookRotation(offset);
                portal.localScale=V.one*TrialScale;
                if(orbit){
                    // Pulse inwards in two beats. Even the outer stars stay
                    // inside the original hit area. Leave the disc untouched.
                    float phase=Repeat(t-entered,1.43f);
                    float beat=heartReady && questRetries>0
                        ?Bell(phase,.08f,.31f)+.64f*Bell(phase,.34f,.59f):0;
                    orbit.localScale=V.one*(1-.087f*beat);
                    orbit.localRotation=Quaternion.Euler(0,0,t*32);
                }
            }
            var label=trialLines[line];
            V at=invite?new V(-.292f,.024f,.72f):
                mood?new V(0,.135f,.812f):new V(0,Step==Chapter.Result?.33f:.246f,1.38f);
            label.localPosition=at+V.up*eyeY;
            label.localRotation=Quaternion.LookRotation(at);
            label.localScale=V.one*(invite?.55f:mood?.72f:1.12f);
        }
    }
}
