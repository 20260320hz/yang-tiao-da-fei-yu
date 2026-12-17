using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace Luma {
    public sealed partial class FirstLight {
        const int TrialTarget=1188;
        Transform trialStage,portal,orbit;
        readonly Transform[] trialLines=new Transform[14];
        int trialLine=-1;
        float trialClock;
        void BindTrial(){
            trialStage=F("ReefTrial");
            if(!trialStage)return;
            portal=trialStage.Find("Portal");
            orbit=portal.Find("Orbit");
            for(int i=0;i<trialLines.Length;i++)trialLines[i]=trialStage.Find("Line"+i);
            Show(trialStage,false);
        }
        bool TrialVisible=>portal && portal.gameObject.activeInHierarchy;
        bool IsPortal(Transform hit)=>TrialVisible && hit && (hit==portal || hit.IsChildOf(portal));
        void EnterTrial(){
            if(!TrialVisible || Frozen || Step!=Chapter.Hub || tap.active || HoldingFood)return;
            if(!StartQuest(trialClock))return;
            tap=default;ResetHold();ResetOrchardInput();aimArmed=false;
            lastKey=Time.unscaledTime;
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
            bool duel=!Frozen && IsQuestFight && (Step==Chapter.Result || Step==Chapter.Fight && t-entered<2.4f);
            int line=mood?10+FryTemper.Kind(friend):invite || duel?cue:-1;
            if(line!=trialLine){
                if(trialLine>=0)Show(trialLines[trialLine],false);
                trialLine=line;
                if(line>=0)Show(trialLines[line],true);
            }
            Show(portal,invite);
            Show(trialStage,line>=0);
            if(line<0)return;
            if(invite){
                // The collider stays under the visible disc. Only the sparks rotate.
                portal.localPosition=new V(-.298f,eyeY-.143f+.009f*Sin(t*2.35f),.548f);
                portal.localRotation=Quaternion.LookRotation(portal.localPosition-V.up*eyeY);
                if(orbit)orbit.localRotation=Quaternion.Euler(0,0,t*32);
            }
            var label=trialLines[line];
            V at=invite?new V(-.386f,-.035f,.72f):
                mood?new V(0,.135f,.812f):new V(0,Step==Chapter.Result?.33f:.385f,1.38f);
            label.localPosition=at+V.up*eyeY;
            label.localRotation=Quaternion.LookRotation(at);
            label.localScale=V.one*(invite?.68f:mood?.72f:1.12f);
        }
    }
}
