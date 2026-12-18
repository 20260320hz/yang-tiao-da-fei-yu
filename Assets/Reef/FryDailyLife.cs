using System;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace Luma {
    // A bounded, interruptible intention. No save fields, food rewards, combat RNG,
    // wall clock, input bindings, or per-frame personality learning belong here.
    public sealed class FryDailyLife {
        public enum Activity { Explore, Play, Chase, Rest }
        public enum Phase { Quiet, Notice, Approach, Engage, Share, Return }
        [Flags] public enum Beat { None=0, Started=1, Engaged=2, Shared=4, Finished=8, Interrupted=16 }
        public Activity Action { get; private set; }
        public Phase Stage { get; private set; }
        public Beat Events { get; private set; }
        public bool Active=>Stage!=Phase.Quiet;
        public float Elapsed { get; private set; }
        public float PhaseTime { get; private set; }
        public float Progress=>Clamp01(PhaseTime/Duration(Stage));
        public int Sequence { get; private set; }
        public int Completions { get; private set; }
        public int Side { get; private set; }=1;
        uint seed;
        int last=-1;
        float quiet,engage=1.8f,share=2,clock,pendingInvite;
        readonly float[] lastStarted=new float[4];
        // Session-only needs are independent of learned personality. They select
        // what to do now, while personality changes how strongly a need attracts.
        public float Energy { get; private set; }
        public float Hunger { get; private set; }
        public float PlayNeed { get; private set; }
        public float CuriosityNeed { get; private set; }
        public float SocialNeed { get; private set; }
        public float Satisfaction { get; private set; }
        public int Responses { get; private set; }

        public void Reset(uint identity){
            seed=identity;Stage=Phase.Quiet;Events=Beat.None;Elapsed=PhaseTime=0;
            Sequence=Completions=Responses=0;last=-1;clock=pendingInvite=0;
            Energy=.72f;Hunger=.22f;PlayNeed=.47f;CuriosityNeed=.54f;SocialNeed=.38f;Satisfaction=.5f;
            for(int i=0;i<lastStarted.Length;i++)lastStarted[i]=-1000;
            quiet=6.8f+(LifePlan.Fold(seed)&31)*.055f;
        }
        public void Interrupt(){
            if(Active && Action==Activity.Play && Stage==Phase.Share)pendingInvite=1.8f;
            Events=Active?Beat.Interrupted:Beat.None;
            Stage=Phase.Quiet;PhaseTime=Elapsed=0;quiet=Max(quiet,7.5f);
        }
        public bool RespondToPlayer(){
            bool invited=Active && Action==Activity.Play && Stage==Phase.Share;
            if(!invited && pendingInvite<=0)return false;
            pendingInvite=0;Responses++;
            PlayNeed=Max(0,PlayNeed-.34f);SocialNeed=Max(0,SocialNeed-.46f);
            Satisfaction=Min(1,Satisfaction+.28f);
            // Finish the invitation as a real response, never an automatic win.
            if(Active){Stage=Phase.Quiet;PhaseTime=Elapsed=0;quiet=8.5f;Events=Beat.Interrupted;}
            return true;
        }
        public void DiscardInvitation()=>pendingInvite=0;
        public void Fed()=>Hunger=Max(0,Hunger-.42f);
        float Duration(Phase phase){
            switch(phase){
                case Phase.Notice:return 1.1f;
                case Phase.Approach:return 2.1f;
                case Phase.Engage:return engage;
                case Phase.Share:return share;
                case Phase.Return:return 1.8f;
                default:return 1;
            }
        }
        public void Step(float dt,bool allowed,bool paused,float curiosity,float affection,float playfulness,float patience){
            Events=Beat.None;
            // Pausing cannot finish, interrupt, start or learn from an activity.
            if(paused || float.IsNaN(dt) || float.IsInfinity(dt) || dt<=0)return;
            dt=Min(dt,.1f);
            clock+=dt;pendingInvite=Max(0,pendingInvite-dt);
            Energy=Max(0,Energy-dt*.0015f);
            Hunger=Min(1,Hunger+dt*.0017f);
            PlayNeed=Min(1,PlayNeed+dt*.0025f);
            CuriosityNeed=Min(1,CuriosityNeed+dt*.0021f);
            SocialNeed=Min(1,SocialNeed+dt*(.0018f+.0006f*Hunger));
            Satisfaction=MoveTowards(Satisfaction,.5f,dt*.001f);
            if(!allowed){
                if(Active)Interrupt();
                else quiet=Max(quiet,4.5f);
                return;
            }
            if(!Active){
                quiet-=dt;
                if(quiet>0)return;
                Choose(curiosity,affection,playfulness,patience);
                Stage=Phase.Notice;PhaseTime=Elapsed=0;Events=Beat.Started;
                return;
            }
            Elapsed+=dt;PhaseTime+=dt;
            if(PhaseTime<Duration(Stage))return;
            PhaseTime=0;
            if(Stage==Phase.Return){
                Stage=Phase.Quiet;Completions++;Events=Beat.Finished;
                SatisfyNeed();
                quiet=10.5f+(LifePlan.Fold(seed+(uint)Sequence*7919u)&63)*.095f;
            }else{
                Stage=(Phase)((int)Stage+1);
                if(Stage==Phase.Engage)Events=Beat.Engaged;
                if(Stage==Phase.Share)Events=Beat.Shared;
            }
        }
        void Choose(float curiosity,float affection,float playful,float patience){
            uint key=LifePlan.Fold(seed+(uint)(Sequence+1)*0x9e3779b9u);
            float Weight(int i){
                switch(i){
                    case 0:return (.12f+CuriosityNeed*(.45f+1.55f*Clamp01(curiosity)))*(.42f+.58f*Energy);
                    case 1:return (.10f+PlayNeed*(.40f+1.1f*Clamp01(playful))+
                        SocialNeed*(.15f+.8f*Clamp01(affection)))*(.35f+.65f*Energy);
                    case 2:return (.08f+PlayNeed*.7f+CuriosityNeed*.55f)*
                        (.35f+1.05f*Clamp01(playful))*(.1f+.9f*Energy);
                    default:return .10f+(1-Energy)*(1.35f+.65f*Clamp01(patience));
                }
            }
            // Select once at a decision boundary. Recent behaviour loses appeal,
            // but there is no fixed four-card loop or per-frame random reroll.
            float best=-1;int chosen=0;
            for(int i=0;i<4;i++){
                float freshness=Lerp(.28f,1,Clamp01((clock-lastStarted[i])/55f));
                if(i==last)freshness*=.72f;
                uint noise=LifePlan.Fold(key+(uint)i*3571u);
                float score=Weight(i)*freshness*(.9f+(noise&255)/1275f);
                if(score<=best)continue;best=score;chosen=i;
            }
            last=chosen;lastStarted[chosen]=clock;Action=(Activity)chosen;
            Side=((key>>18)&1)==0?-1:1;Sequence++;
            engage=Action==Activity.Rest?3.8f:Action==Activity.Chase?2.4f:1.8f;
            share=Action==Activity.Play?3.2f:2;
        }
        void SatisfyNeed(){
            switch(Action){
                case Activity.Explore:CuriosityNeed=Max(0,CuriosityNeed-.44f);Energy=Max(0,Energy-.11f);break;
                case Activity.Play:PlayNeed=Max(0,PlayNeed-.43f);SocialNeed=Max(0,SocialNeed-.08f);Energy=Max(0,Energy-.18f);break;
                case Activity.Chase:PlayNeed=Max(0,PlayNeed-.32f);CuriosityNeed=Max(0,CuriosityNeed-.22f);Energy=Max(0,Energy-.24f);break;
                case Activity.Rest:Energy=Min(1,Energy+.44f);break;
            }
            Satisfaction=Min(1,Satisfaction+.07f);
        }
    }

    public sealed partial class FirstLight {
        readonly FryDailyLife dailyLife=new FryDailyLife();
        Genome dailyOwner;
        Habitat dailyHabitat;
        int dailyBiome=-1;
        V dailyHome,dailyGoal,dailyPhaseOrigin,dailyLook;
        FryDailyLife.Phase dailyPreviousPhase;
        Transform dailyAnimal;
        V dailyAnimalBase,dailyAnimalSize;
        Quaternion dailyAnimalRotation;
        bool dailyOwnsMote,dailyGroundAnimal;

        bool DailyLifeActive=>dailyLife.Active && dailyOwner==friend && dailyHabitat==habitat;

        void ResetDailyLife(){
            ReleaseDailyProps();dailyOwner=friend;dailyHabitat=habitat;dailyBiome=biome;
            dailyLife.Reset(friend==null?0:friend.seed^(uint)friend.origin);
            dailyPreviousPhase=FryDailyLife.Phase.Quiet;
        }
        // Call before a player-owned action captures petPos. The normal action
        // inherits the current reachable position; no snap back to the old home.
        void InterruptDailyLife(){
            dailyLife.Interrupt();dailyLife.DiscardInvitation();ReleaseDailyProps();
        }
        void RespondDailyLife(){
            dailyLife.RespondToPlayer();InterruptDailyLife();
        }
        void ReleaseDailyProps(){
            if(dailyOwnsMote && motes[0])Show(motes[0],false);
            dailyOwnsMote=dailyGroundAnimal=false;dailyAnimal=null;
        }
        bool DailyLifeAllowed=>Step==Chapter.Hub && !Frozen && friend!=null && IsFry(friend) &&
            !teaching && !teachingMeal && challenge>0 && !friend.Ash && !toolsOpen && !help &&
            !shopping && !tasting && !HoldingFood && !juggling && !showing && !greeting && !roaming &&
            hatchAge<0 && habitat.visitor==0 && visitorLine<0 && !prank.live && crossing<=0 &&
            !tap.active && leadStar<0 && interest<=0 && practiceWindow<=0 && trail<0 &&
            jump<=0 && afterGlow<=0 && nextMeal<=0 && echoTime<=0;

        // Invoke once, immediately after ambient RangeStep/VisitHome/DirectSurprise.
        // A true result replaces ordinary idle locomotion for this frame only.
        bool DailyLifeFrame(float dt){
            if(dailyOwner!=friend || dailyHabitat!=habitat)ResetDailyLife();
            if(dailyBiome!=biome){InterruptDailyLife();dailyBiome=biome;}
            if(Frozen || Suspended)return false;
            var traits=FryPersonality.Read(friend);
            dailyLife.Step(dt,DailyLifeAllowed,false,traits.Curiosity,traits.Affection,traits.Playfulness,traits.Patience);
            if((dailyLife.Events&FryDailyLife.Beat.Interrupted)!=0){ReleaseDailyProps();return false;}
            if((dailyLife.Events&FryDailyLife.Beat.Finished)!=0){
                petPos=dailyHome;runSpeed=0;ReleaseDailyProps();
                FryPersonality.Observe(friend,dailyLife.Action==FryDailyLife.Activity.Rest?FryExperience.Rest:
                    dailyLife.Action==FryDailyLife.Activity.Play?FryExperience.Play:FryExperience.Explore);
                return false;
            }
            if(!DailyLifeActive)return false;
            rest=0;
            if((dailyLife.Events&FryDailyLife.Beat.Started)!=0)BeginDailyLife();
            if(dailyPreviousPhase!=dailyLife.Stage){
                dailyPreviousPhase=dailyLife.Stage;dailyPhaseOrigin=petPos;
            }
            DailyLifeCue(dailyLife.Events);
            MoveDailyLife(dt);
            return true;
        }
        void BeginDailyLife(){
            dailyHome=petPos;dailyPreviousPhase=FryDailyLife.Phase.Quiet;
            dailyGoal=new V(Clamp(petPos.x+dailyLife.Side*.25f,-.40f,.40f),0,.10f);
            if(dailyLife.Action==FryDailyLife.Activity.Rest)dailyGoal.z=.15f;
            if(dailyLife.Action==FryDailyLife.Activity.Chase){
                float best=float.MaxValue;
                V here=petPos*FieldSize+V.forward*FieldDistance;
                void Consider(Transform animal){
                    if(!animal || !animal.gameObject.activeInHierarchy || animal.localPosition.z<1.1f)return;
                    float d=(animal.localPosition-here).sqrMagnitude;
                    if(d>=best)return;best=d;dailyAnimal=animal;
                }
                if(biome==1){foreach(var fish in shoals)Consider(fish);}
                else foreach(var animal in wildlife)if(animal!=null)Consider(animal.body);
                if(biome==0)foreach(var hare in hares)Consider(hare);
                if(dailyAnimal){
                    V p=(dailyAnimal.localPosition-V.forward*FieldDistance)/FieldSize;
                    dailyGoal.x=Clamp(p.x,-.40f,.40f);dailyGoal.z=Clamp(p.z,-.08f,.15f);
                    dailyAnimalSize=dailyAnimal.localScale;
                    dailyGroundAnimal=Array.IndexOf(hares,dailyAnimal)>=0;
                }
            }
            Decorate(false);HideFinds();
            if(dailyLife.Action!=FryDailyLife.Activity.Rest && !dailyAnimal){
                dailyOwnsMote=true;Show(motes[0],true);
            }
        }
        void DailyLifeCue(FryDailyLife.Beat beat){
            if((beat&FryDailyLife.Beat.Started)!=0)
                Voice(dailyLife.Action==FryDailyLife.Activity.Rest?FryVoice.Cue.Sleepy:FryVoice.Cue.Curious);
            else if((beat&FryDailyLife.Beat.Engaged)!=0 && dailyLife.Action!=FryDailyLife.Activity.Rest)
                Voice(dailyLife.Action==FryDailyLife.Activity.Explore?FryVoice.Cue.Think:FryVoice.Cue.Curious);
            else if((beat&FryDailyLife.Beat.Shared)!=0)
                Voice(!completed && dailyLife.Hunger>.65f?FryVoice.Cue.Hungry:dailyLife.Action==FryDailyLife.Activity.Play?FryVoice.Cue.Invite:
                    dailyLife.Action==FryDailyLife.Activity.Rest?FryVoice.Cue.Sleepy:FryVoice.Cue.Think);
        }
        void MoveDailyLife(float dt){
            var state=dailyLife.Stage;var action=dailyLife.Action;
            float u=SmoothStep(0,1,dailyLife.Progress),age=dailyLife.PhaseTime;
            float side=dailyLife.Side;
            V before=petPos,goal=petPos;
            if(state==FryDailyLife.Phase.Approach)goal=V.Lerp(dailyPhaseOrigin,dailyGoal,u);
            else if(state==FryDailyLife.Phase.Engage && action==FryDailyLife.Activity.Chase){
                float chase=SmoothStep(0,1,age/.4f);
                goal=dailyGoal+new V(side*.065f*Sin(age*3.8f),0,.045f*Sin(age*2.1f))*chase;
            }else if(state==FryDailyLife.Phase.Return)goal=V.Lerp(dailyPhaseOrigin,dailyHome,u);
            petPos=new V(Clamp(goal.x,-.46f,.46f),Max(0,goal.y),Clamp(goal.z,-.18f,.22f));
            // The existing pose owns feet and gait; held looks have zero pace.
            runSpeed=dt>0?Min(.46f,(petPos-before).magnitude/dt):0;
            bool share=state==FryDailyLife.Phase.Share || state==FryDailyLife.Phase.Return;
            dailyLook=share?new V(0,.24f,-1.18f):dailyGoal+new V(side*.08f,dailyGroundAnimal?.04f:.23f,0);
            if(state==FryDailyLife.Phase.Engage && action==FryDailyLife.Activity.Chase)
                dailyLook=petPos+new V(side*.11f,dailyGroundAnimal?.04f:.25f,.045f);
            if(action==FryDailyLife.Activity.Rest && !share)dailyLook=petPos+new V(0,-.04f,-.2f);
            V delta=dailyLook-petPos;
            float targetYaw=Atan2(delta.x,delta.z)*Rad2Deg;
            yawPet=MoveTowardsAngle(yawPet,targetYaw,dt*154);
            if(pupil==null || pupil.gene!=friend)pupil=new TideDuel.Swimmer(friend,0);
            PoseCub(pupil,wanderTime,dt);
            if(completed){
                exhibit=MoveTowards(exhibit,1,1.8f*dt);
                cub.localScale*=1+.235f*SmoothStep(0,1,exhibit);
            }
            float lift=Atan2(delta.y-.15f,Max(.1f,new Vector2(delta.x,delta.z).magnitude))*Rad2Deg;
            float headYaw=Clamp(DeltaAngle(yawPet,targetYaw),-25,25);
            cubSockets.display.WatchFry(headYaw,Clamp(lift,-17,14));
            float reach=state==FryDailyLife.Phase.Engage?Sin(PI*dailyLife.Progress):0;
            if(action==FryDailyLife.Activity.Rest){
                float settle=state==FryDailyLife.Phase.Engage?E(age,0,.65f):
                    state==FryDailyLife.Phase.Share?1-u:0;
                cubSockets.display.ReactFry(7*settle,12*settle,0);
                cubSockets.display.Expression(wanderTime,false,settle>.7f);
            }else{
                float invite=action==FryDailyLife.Activity.Play && state==FryDailyLife.Phase.Share?
                    1-E(age,2.5f,3.2f):0;
                cubSockets.display.ReactFry(side*6*reach,-5*reach,invite*.72f);
                cubSockets.display.ReachFood(side,0,.48f*reach,0);
                if(share)cubSockets.display.Expression(wanderTime,true);
            }
            RenderDailyProp();
            // Head pose changes must precede the real face contact target.
            FollowCub();
        }
        void RenderDailyProp(){
            var state=dailyLife.Stage;float age=dailyLife.PhaseTime;
            float blend=state==FryDailyLife.Phase.Notice?SmoothStep(0,1,dailyLife.Progress):
                state==FryDailyLife.Phase.Return?1-SmoothStep(0,1,dailyLife.Progress):1;
            V prop=dailyGoal+new V(dailyLife.Side*.10f,.20f,0);
            if(state==FryDailyLife.Phase.Engage){
                float bounce=Sin(PI*Clamp01(age/1.6f));
                prop=petPos+new V(dailyLife.Side*(.10f+.07f*bounce),.20f+.10f*bounce,.035f);
                if(dailyLife.Action==FryDailyLife.Activity.Chase)
                    prop=petPos+new V(dailyLife.Side*.13f,.20f+.04f*Sin(age*5),.045f);
            }
            if(dailyAnimal){
                // RangeStep rewrites this actor before every call. Blend back to
                // that live path on departure instead of teleporting or respawning.
                dailyAnimalBase=dailyAnimal.localPosition;dailyAnimalRotation=dailyAnimal.localRotation;
                V naturalSize=dailyAnimal.gameObject.activeSelf?dailyAnimal.localScale:V.zero;
                V stage=prop*FieldSize+V.forward*FieldDistance;
                if(dailyGroundAnimal)stage.y=state==FryDailyLife.Phase.Engage?
                    .12f*Max(0,Sin(age*8)):0;
                dailyAnimal.localPosition=V.Lerp(dailyAnimalBase,stage,blend);
                dailyAnimal.localRotation=Quaternion.Slerp(dailyAnimalRotation,
                    Quaternion.Euler(0,dailyLife.Side*90,12*Sin(wanderTime*4)),blend);
                dailyAnimal.localScale=V.Lerp(naturalSize,dailyAnimalSize,blend);
                Show(dailyAnimal,dailyAnimal.localScale.sqrMagnitude>.000001f);
            }else if(dailyOwnsMote){
                var toy=motes[0];Show(toy,blend>.001f);toy.localPosition=prop;
                toy.localRotation=Quaternion.Euler(0,wanderTime*71,wanderTime*37);
                Scale(toy,blend*(1.55f+.12f*Sin(wanderTime*5)));
            }
        }
    }
}
