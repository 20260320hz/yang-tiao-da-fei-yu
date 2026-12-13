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
        readonly Transform[] portraits=new Transform[2];
        readonly Transform[][] features=new Transform[2][];
        void BindDispatch(){
            dispatch=world.Find("Dispatch");
            for(int i=0;i<2;i++){
                var panel=portraits[i]=world.Find("Closeup"+i);
                var source=runners[i];var parts=features[i]=new Transform[panel.childCount];
                for(int j=0;j<parts.Length;j++){
                    var name=panel.GetChild(j).name;
                    parts[j]=source.Find(name)??source.Find("Anatomy/"+name);
                }
            }
        }
        void ReadDispatch(){
            int side=duel.speaker;
            var cue=duel.cue;
            float age=duel.Time-duel.called;
            bool final=duel.Finished;
            int id=16*side+(int)cue;
            Row(dispatch,final || age<1.82f?id:-1,ref dispatchId);
            // Stable spectator plane. The player's head/camera is never repositioned.
            float sign=side==0?-1:1;
            bool intro=cue==TideDuel.Cue.Open;
            dispatch.localPosition=new Vector3(final || intro?0:sign*.745f,eyeY+(final?.207f:intro?.216f:-.225f),1.22f);
            dispatch.localRotation=Quaternion.Euler(0,final || intro?0:sign*23,0);
            dispatch.localScale=Vector3.one*(final?1.19f:1);
            bool focus=!final && age<1.46f && (cue==TideDuel.Cue.Flight || cue==TideDuel.Cue.FlyBy ||
                cue==TideDuel.Cue.Block || cue==TideDuel.Cue.Rush || cue==TideDuel.Cue.Lead);
            for(int i=0;i<2;i++)Show(portraits[i],focus && side==i);
            if(!focus)return;
            var panel=portraits[side];var coat=features[side][0];
            var facing=Quaternion.LookRotation(ToScene(duel.units[side].face),Vector3.up);
            var local=Quaternion.Inverse(facing);
            panel.localPosition=new Vector3(sign*.734f,eyeY-.014f,1.25f);
            panel.localScale=Vector3.one*(.363f*Mathf.SmoothStep(0,1,Mathf.Min(age/.14f,(1.46f-age)/.16f)));
            panel.localRotation=Quaternion.Euler(6,180+sign*(50+age*9),0);
            for(int j=0;j<features[side].Length;j++){
                var source=features[side][j];var target=panel.GetChild(j);
                Show(target,source.gameObject.activeSelf);
                if(!source.gameObject.activeSelf)continue;
                target.localPosition=local*(source.localPosition-coat.localPosition);
                target.localRotation=local*source.localRotation;
                target.localScale=source.localScale;
            }
        }
    }
}
