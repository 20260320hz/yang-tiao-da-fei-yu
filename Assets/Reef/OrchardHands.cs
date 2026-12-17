using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace Luma {
    public sealed partial class FirstLight {
        // Samples stay in the stage's coordinate system, even after recentering.
        // A tracking discontinuity or a menu must never count as a throw.
        struct OrchardTrace {
            public V start,previous;
            public float since,at,still;
            public bool valid,pinched;
        }
        OrchardTrace leftOrchard,rightOrchard;
        const int LeftGrip=-10,RightGrip=-11;
        bool FingerHolding=>HoldingFood && (gripId==LeftGrip || gripId==RightGrip);
        float windAt=-10,windSide,firstThrowAt;
        float FoodWind{
            get{
                float u=Clamp01((wanderTime-windAt)/.68f);
                return windSide*Sin(PI*u)*Cos(PI*u*1.62f);
            }
        }
        void ResetOrchardInput(){
            leftOrchard=rightOrchard=default;
            if(HoldingFood)DropFood();
        }
        void WaveFood(float direction){
            if(Step!=Chapter.Hub || Frozen || juggling || greeting || showing || tasting ||
               roaming || wanderTime-windAt<.85f || HoldingFood || tap.active)return;
            windSide=Sign(direction);windAt=wanderTime;
            // A rescue always wins. Never bring the snack across a pet or
            // a lure that the player has already asked the fry to chase.
            bool summon=!shopping && CanTaste && !prank.live && leadStar<0 && !wantsGreeting;
            if(orchard && shopping){
                OrchardSlot=(OrchardSlot+snacks.Length+(int)windSide)%snacks.Length;
                Arrange();
            }
            RememberToss(3.5f,windSide);
            if(summon && BeginOrchard()){
                // The same hand can still be moving through the spawn point.
                // Require the next deliberate gesture to feed or change items.
                windAt=wanderTime;windSide=0;
                firstThrowAt=wanderTime+.35f;
                mealAt=lastGarden;
            }
            Signal(11,.28f);
        }
        int ReachFood(V world,bool allowRemote){
            int found=-1;
            float best=.157f;
            for(int j=0;j<snacks.Length;j++){
                var food=snacks[j];
                if(!food.gameObject.activeInHierarchy)continue;
                float d=V.Distance(world,food.position);
                if(d<best){best=d;found=j;}
            }
            if(found>=0 || !allowRemote)return found;
            // A pinch along the head ray attracts a distant object even if
            // the platform did not emit a Spatial input event for that hand.
            Pose h=Head();
            best=orchard?13:7;
            for(int j=0;j<snacks.Length;j++){
                var food=snacks[j];
                if(!food.gameObject.activeInHierarchy)continue;
                float angle=V.Angle(h.rotation*V.forward,food.position-h.position);
                if(angle<best){best=angle;found=j;}
            }
            return found;
        }
        void OrchardInput(ref OrchardTrace trace,int side,bool tracked,V world,float gap,int aim,float now){
            bool owner=HoldingFood && gripId==side;
            if(!tracked || !(gap>=0) || !float.IsFinite(world.sqrMagnitude) ||
                Frozen || Step!=Chapter.Hub || juggling || greeting || showing || tasting || roaming ||
                (orchard && wanderTime<firstThrowAt) ||
                (!owner && (HoldingFood || tap.active || UnityEngine.InputSystem.EnhancedTouch.Touch.activeTouches.Count>0))){
                trace=default;
                if(owner)DropFood();
                return;
            }
            V p=pantry.InverseTransformPoint(world);
            bool closed=gap>=0 && gap<(trace.pinched?.045f:.026f);
            float dt=now-trace.at;
            if(!trace.valid || dt>.115f || (p-trace.previous).sqrMagnitude>.039f || p.z<.1f || p.z>1.32f){
                trace=new OrchardTrace{valid=p.z>=.1f && p.z<=1.32f,start=p,previous=p,since=now,at=now,still=now,pinched=closed};
                if(owner)DropFood();
                return;
            }
            V previous=trace.previous;
            bool pinch=closed && !trace.pinched;
            trace.previous=p;trace.at=now;trace.pinched=closed;
            if(owner){
                var item=snacks[gripped];
                V dest=p+new V(0,.032f,.035f);
                dest.z=Max(.33f,dest.z);
                // Magnetic pickup can move the prop a metre on its own. Only
                // hand travel should decide throw energy and the learned habit.
                TrackFood(V.Lerp(item.localPosition,dest,1-Exp(-23*dt)),p-previous,dt);
                item.localScale=V.Lerp(item.localScale,V.one*.49f,1-Exp(-23*dt));
                if(!closed){
                    int id=gripped;
                    gripId=gripped=-1;
                    ThrowSnack(SnackBase+id);
                    trace=default;
                }
                return;
            }
            if(pinch && shopping){
                int id=ReachFood(world,aim<0);
                if(id>=0){
                    gripId=side;gripped=id;releaseSpeed=V.zero;
                    Signal(8,.35f);
                }
            }
            if(closed || gap<.045f){
                trace.since=now;trace.start=p;return;
            }
            V travel=p-trace.start;
            float elapsed=now-trace.since;
            if(elapsed>=.045f && elapsed<=.29f && Abs(travel.x)>.17f &&
                Abs(travel.x)>1.45f*Max(Abs(travel.y),Abs(travel.z))){
                WaveFood(travel.x);
                trace.since=now;trace.start=p;return;
            }
            if(orchard && shopping && wanderTime-windAt>.34f){
                // Crossing the front face while moving forward is an intentional
                // push. Hovering or brushing the side only moves the highlight.
                V offset=p-snacks[OrchardSlot].localPosition;
                if(offset.sqrMagnitude<.013f && p.z>previous.z &&
                   offset.z>=-.04f && offset.z-(p.z-previous.z)<-.04f &&
                   travel.z>.048f && travel.z>Abs(travel.x) && travel.z>elapsed*.42f){
                    releaseSpeed=V.ClampMagnitude(travel/Max(.015f,elapsed),3.25f);
                    releaseClock=Time.unscaledTime;
                    ThrowSnack(SnackBase+OrchardSlot);
                    trace=default;return;
                }
            }
            // XR hands may publish once for several display frames. Duplicate
            // samples do not end a sweep. Drift the baseline only for old motion.
            if((p-previous).sqrMagnitude>.000001f)trace.still=now;
            if(now-trace.still>.09f){
                trace.since=now;trace.start=p;
            }else if(elapsed>.24f){
                trace.since=now-.24f;
                trace.start=V.Lerp(trace.start,p,1-Exp(-dt/.24f));
            }
        }
    }
}
