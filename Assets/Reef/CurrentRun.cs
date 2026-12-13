using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace Luma
{
    public sealed partial class FirstLight
    {
        // Three reachable lanes, selected by either hand, head dwell, or 1/3/2.
        // A miss never blocks the story. Every successful pass feeds this body.
        const int Gates=18;
        const float Period=3.9f;
        public const float RunLength=Gates*Period;
        Transform run;
        readonly Transform[] gates=new Transform[3],pips=new Transform[Gates],misses=new Transform[Gates];
        Transform courseTime;
        readonly int[] lanes=new int[Gates],obstacles=new int[Gates];
        int lane,judged,good;
        float driftX,driftV,lastDrift;
        void BindCourse(){
            run=world.Find("Run");
            for(int i=0;i<3;i++)gates[i]=run.Find("Gate"+i);
            courseTime=run.Find("CourseTime");
            for(int i=0;i<Gates;i++){
                pips[i]=run.Find("Pip"+i);
                misses[i]=run.Find("Miss"+i);
            }
        }
        void BeginCourse(float t){
            lastDrift=t;driftX=driftV=0;lane=judged=good=0;
            var random=new System.Random(unchecked((int)friend.seed+challenge*851));
            for(int j=0;j<Gates;j++){
                Show(pips[j],false);Show(misses[j],false);
                int k=random.Next(3)-1;
                lanes[j]=j>1 && k==lanes[j-1] && k==lanes[j-2]?(k+2)%3-1:k;
                obstacles[j]=encounter==1?1:encounter==0?2:encounter==2?0:
                    encounter==3?2:encounter==4?(j%3==1?0:1):encounter==5?2:random.Next(3);
            }
        }
        void Steer(int side,float t){
            lane=side==2?0:side==0?-1:1;
            Play(3);
        }
        float GateX(int n,float phase){
            float x=lanes[n]*.89f;
            if(encounter==2)x+=.21f*Sin(phase*PI*2);
            if(encounter==3 || encounter==4 && obstacles[n]==1)
                x=Lerp(-x,x,E(phase,.04f,.26f));
            return x;
        }
        void SwimCourse(float t,float dt){
            run.localPosition=new V(0,eyeY+.02f,2.08f);
            float step=Min(.08f,Max(0,t-lastDrift));lastDrift=t;
            float force=(lane*.89f-driftX)*37-10*driftV;
            driftV+=step*Clamp(force,-12,12)*(.6f+.24f*friend.Agility+.0015f*friend.fin);
            driftX=Clamp(driftX+step*driftV,-1.08f,1.08f);
            int beat=Min(Gates-1,(int)(dt/Period));
            float phase=Clamp01((dt-beat*Period)/Period);
            while(judged<Gates && dt>=(judged+.85f)*Period){
                bool hit=Abs(driftX-GateX(judged,.85f))<.405f-.064f*friend.Aspect;
                bool success=obstacles[judged]==1?!hit:hit;
                Show(success?pips[judged]:misses[judged],true);
                if(success)good++;
                if(!preview)Play(success?2:3);
                judged++;
            }
            if(dt>=RunLength){
                int bonus=Min(9,good/2);
                if(encounter==1 || encounter==6)friend.shell=Min(100,friend.shell+bonus);
                else if(encounter==2 || encounter==3)friend.lift=Min(100,friend.lift+bonus);
                else friend.pulse=Min(100,friend.pulse+bonus);
                friend.Express();
                challenge++;State(Chapter.Debrief,t);
                return;
            }
            courseTime.localPosition=new V((dt/Period-9)*.062f,.272f,-.031f);
            int type=obstacles[beat];
            bool hidden=encounter==5 && phase>.43f && phase<.74f;
            for(int k=0;k<3;k++)Show(gates[k],type==k && !hidden);
            var gate=gates[type];
            gate.localPosition=new V(GateX(beat,phase),.02f,5.4f*(.85f-phase));
            gate.localRotation=Quaternion.Euler(0,0,t*53);
            gate.localScale=V.one*(1-E(phase,.86f,1));
            var rot=Quaternion.Euler(7*Sin(t*3),Clamp(-driftV*22,-65,65)+180,Clamp(-driftV*29,-49,49));
            Swim(0,friend,new V(driftX,eyeY+.02f+.08f*Sin(t*3),2.08f),.136f,rot,t);
        }
    }
}
