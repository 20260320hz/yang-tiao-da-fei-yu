using UnityEngine;
namespace Luma
{
    public sealed partial class TideDuel
    {
        // Rows match the two columns in Tools/Calls.py. Do not predict a miss on launch.
        public enum Cue { Open, Flight, FlyBy, Rush, Block, Counter, Limb, Wing, Heavy, Sweep, Ranged, Rest, Win, Points, Draw, Lead }
        public Cue cue {get;private set;}
        public int speaker {get;private set;}
        public float called {get;private set;}
        public int cueCount {get;private set;}
        public int confirmedFlyBy {get;private set;}
        int importance;
        // The overlay hears the same cue as the simulation. It cannot predict
        // a dodge, change damage, consume RNG or replay a point as a KO.
        public int Headline {get;private set;}
        int quoted;
        int HeadlineFor(int side,Cue moment){
            var star=units[side];
            int regular=16*side+(int)moment;
            int offset=32+16*side;
            if(moment==Cue.Rush && star.plan.expressed && (quoted & (1<<side))==0){
                quoted|=1<<side;
                // Rows 32/48 describe the visible fish, regardless of its latent body plan.
                if(FirstLight.IsFry(star.gene))return offset;
                return star.plan.frame==FrameKind.Bud?regular:offset+(int)star.plan.frame;
            }
            if(moment!=Cue.Win)return regular;
            if(star.hp==star.maximum)return offset+11;
            if(star.hp*9<=star.maximum)return offset+12;
            if(star.anatomy.launches>=2)return offset+13;
            if(star.evades>=3)return offset+14;
            if(star.blocks>=3)return offset+15;
            return regular;
        }
        readonly float[] lastFlight={-10,-10},lastRest={-10,-10};
        readonly int[] announced=new int[2];
        void Call(int side,Cue moment,int priority){
            if(moment==Cue.FlyBy)confirmedFlyBy++;
            // Keep ordinary exchanges quiet. Let the sound and body movement carry them.
            if(moment==Cue.Ranged || moment==Cue.Sweep || moment==Cue.Limb)return;
            float age=Time-called;
            if(priority<8 && cue!=Cue.Open && age<3.65f)return;
            if(priority<10 && ((age<.97f && priority<8 && cue!=Cue.Open) || (priority<=importance && age<1.53f) ||
                (cue==moment && side==speaker && age<2.4f)))return;
            cue=moment;speaker=side;called=Time;importance=priority;cueCount++;
            Headline=HeadlineFor(side,moment);
        }
        void Observe(int side){
            var u=units[side];
            if(u.anatomy.launches!=announced[side] && u.flap>0 && u.pos.Y>.13f && !u.grounded){
                announced[side]=u.anatomy.launches;lastFlight[side]=Time;
                Call(side,Cue.Flight,7);
            }
            if(u.stamina<8 && u.grounded && Time-lastRest[side]>6 && u.guard<=0 && u.wind<=0 && u.dash<=0){
                lastRest[side]=Time;Call(side,Cue.Rest,2);
            }
        }
    }

    public sealed partial class FirstLight
    {
        Transform dispatch;
        int dispatchId=-2;
        readonly Transform[] portraits=new Transform[2],medals=new Transform[2],fishBodies=new Transform[2];
        readonly Transform[][] features=new Transform[2][];
        void BindDispatch(){
            dispatch=world.Find("Dispatch");
            for(int i=0;i<2;i++){
                medals[i]=world.Find("Medal"+i);
                var panel=portraits[i]=world.Find("Closeup"+i);
                var source=runners[i];var parts=features[i]=new Transform[panel.childCount-1];
                fishBodies[i]=source.Find("Lineage/Fry");
                for(int j=0;j<parts.Length;j++){
                    var name=panel.GetChild(j).name;
                    parts[j]=source.Find(name)??source.Find("Anatomy/"+name);
                }
            }
        }
        const float CallDuration=1.82f;
        float occludedAt=-1,portraitStart=-5,portraitRail;
        int farSide=-1,occludedSide=-1;
        void ClearCutaway(){
            occludedAt=-1;portraitStart=-5;farSide=occludedSide=-1;portraitRail=0;
        }
        // The same close-up meshes as commentary, activated by sustained
        // overlap from this player's eyes. Do not turn the player's camera.
        static float Silhouette(TideDuel.Swimmer u){
            if(!u.plan.expressed)return .30f;
            if(IsFry(u.gene))return u.gene.VisibleAge==0?.30f:.335f;
            float radius=u.plan.frame switch{
                FrameKind.Bud=>.23f, FrameKind.Ember=>.25f, FrameKind.Bloom=>.451f,
                FrameKind.Bell=>.421f, FrameKind.Chorus=>.465f, FrameKind.Reef=>.427f,
                FrameKind.Forge=>.36f, FrameKind.Crescent=>.33f, _=>.31f
            };
            return u.plan.frame==FrameKind.Bud?radius:radius*Mathf.Clamp(u.Width*u.plan.bodyScale,.85f,1.32f);
        }
        static int HiddenActor(Vector3 a,Vector3 b,float ra,float rb){
            float first=a.magnitude,second=b.magnitude;
            if(first<.05f || second<.05f || Mathf.Abs(first-second)<.235f)return -1;
            int back=first>second?0:1;
            float aperture=back==0?rb/second+.24f*ra/first:ra/first+.24f*rb/second;
            // Even a compact egg at the far end can obscure a lunge.
            // Cover a 5.4-degree cone plus a small approach margin.
            float arc=Mathf.Clamp(aperture,.103f,.33f);
            return Vector3.Dot(a,b)>first*second*Mathf.Cos(arc)?back:-1;
        }
        // The old coat pivot follows the invisible collision skeleton. The imported
        // fish instead stands at its feet and measures 1.62 local units in height.
        Vector3 PortraitCentre(int side){
            var body=fishBodies[side];
            if(!body || !sockets[side].display.young)return features[side][0].localPosition;
            return body.localPosition+body.localRotation*(Vector3.up*(.81f*body.localScale.y));
        }
        void ObserveOverlap(){
            var eye=Head().position;
            Vector3 one=runners[0].TransformPoint(PortraitCentre(0))-eye;
            Vector3 two=runners[1].TransformPoint(PortraitCentre(1))-eye;
            int back=HiddenActor(one,two,Silhouette(duel.units[0]),Silhouette(duel.units[1]));
            if(back<0){occludedAt=-1;return;}
            if(occludedAt<0 || back!=occludedSide){occludedSide=back;occludedAt=duel.Time;}
            if(duel.Time-occludedAt<.035f)return;
            if(farSide==back && duel.Time-portraitStart<1.11f){
                // Keep the inset fully legible while the collision continues.
                portraitStart=Mathf.Max(portraitStart,duel.Time-.81f);
                return;
            }
            farSide=back;portraitStart=duel.Time-.078f;
        }
        void ReadDispatch(){
            int side=duel.speaker;
            var cue=duel.cue;
            float age=duel.Time-duel.called;
            bool final=duel.Finished;
            int id=duel.Headline;
            bool introduction=IsQuestFight && trialLine>=0 && trialStage && trialStage.gameObject.activeSelf;
            Row(dispatch,final || !introduction && age<CallDuration &&
                !(IsQuestFight && cue==TideDuel.Cue.Open)?id:-1,ref dispatchId);
            // Stable spectator plane. The player's head/camera is never repositioned.
            dispatch.localPosition=new Vector3(0,eyeY+.217f,1.22f);
            dispatch.localRotation=Quaternion.identity;
            dispatch.localScale=Vector3.one*(final?1.1f:.97f);
            bool focus=!final && age<1.46f && (cue==TideDuel.Cue.FlyBy || cue==TideDuel.Cue.Lead ||
                cue==TideDuel.Cue.Counter || cue==TideDuel.Cue.Heavy);
            if(!final)ObserveOverlap();
            float insetAge=duel.Time-portraitStart;
            if(!final && farSide>=0 && insetAge<1.14f && (!focus || occludedAt>=0)){
                focus=true;side=farSide;
                age=insetAge*(1.46f/1.14f);
            }
            for(int i=0;i<2;i++){
                Show(medals[i],focus && side==i);Show(portraits[i],focus && side==i);
            }
            if(!focus){portraitRail=0;return;}
            // Choose the free side once on entry. Keep it fixed even if the
            // fighters cross or the user leans over to look at a close-up.
            if(portraitRail==0){
                var mid=duel.units[0].pos.X+duel.units[1].pos.X;
                portraitRail=Mathf.Abs(mid)<.12f?(side==0?-1:1):mid<0?1:-1;
            }
            float sign=portraitRail;
            var panel=portraits[side];
            var centre=PortraitCentre(side);
            bool fish=fishBodies[side] && sockets[side].display.young;
            var facing=Quaternion.LookRotation(ToScene(duel.units[side].face),Vector3.up);
            var local=Quaternion.Inverse(facing);
            var offset=new Vector3(sign*.684f,-.048f,1.25f);
            panel.localPosition=Vector3.up*eyeY+offset;
            var medal=medals[side];Vector3 away=offset.normalized;
            var screen=Quaternion.LookRotation(away,Vector3.up);
            medal.localPosition=panel.localPosition+away*(fish?.158f:.114f);
            medal.localRotation=screen*Quaternion.Euler(0,0,age*33);
            // A block has only 125 ms of follow-through. Bring the pose up while the arms are raised.
            panel.localScale=Vector3.one*(.304f*Mathf.SmoothStep(0,1,Mathf.Min(age/.065f,(1.46f-age)/.19f)));
            medal.localScale=Vector3.one*panel.localScale.x*2.76f;
            var featured=duel.units[side];
            panel.localRotation=fish?screen*Quaternion.Euler(2,180+sign*(8+age*6),0):
                Quaternion.Euler(6,180+sign*(featured.plan.expressed?15+age*8:50+age*9),0);
            var bust=panel.GetChild(features[side].Length);
            sockets[side].display.Portrait(bust,featured,local,centre);
            if(featured.plan.expressed){
                // Uniform per age, leaving the actual squash and stretch visible on impact.
                float size=fish?(featured.gene.VisibleAge==0?.895f:.82f):featured.anatomy.heads==3?.65f:featured.plan.frame==FrameKind.Bloom?.58f:
                    featured.plan.frame==FrameKind.Crescent || featured.plan.frame==FrameKind.Reef?.63f:.83f;
                bust.localScale=Vector3.one*size;
                bust.localPosition=Vector3.down*(fish?0:featured.plan.frame==FrameKind.Bloom?.107f:featured.plan.frame==FrameKind.Crescent?.198f:.055f);
            }
            for(int j=0;j<features[side].Length;j++){
                var source=features[side][j];var target=panel.GetChild(j);
                Show(target,source.gameObject.activeSelf);
                if(!source.gameObject.activeSelf)continue;
                target.localPosition=local*(source.localPosition-centre);
                target.localRotation=local*source.localRotation;
                target.localScale=source.localScale;
            }
        }
    }
}
