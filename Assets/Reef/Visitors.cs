using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
namespace Luma {
    public sealed partial class FirstLight {
        // Cues 1–4 are stage visitors. Only the small quest state is local-save data.
        // Permanent outcomes use the same trait fields as the battle snapshot.
        Transform visitors,drifter,port,starboard,pennant,spark,cage,moonGate,thread,signalTrack,sand;
        readonly Transform[] torches=new Transform[3],lit=new Transform[3];
        int visitorLine=-1;
        float parting;
        bool releasing;
        V departure;
        static readonly int[] visitorTrait={0,1,2,8,16};
        void BindVisitors(){
            visitors=garden.Find("Visitors");
            drifter=visitors.Find("Drifter");port=drifter.Find("Wing0");starboard=drifter.Find("Wing1");
            pennant=drifter.Find("Pennant");cage=visitors.Find("Warning");spark=visitors.Find("Spark");
            moonGate=visitors.Find("Halo");thread=visitors.Find("Current");
            signalTrack=visitors.Find("Track");sand=visitors.Find("Sand");
            for(int j=0;j<3;j++){
                torches[j]=visitors.Find("Flower"+j);lit[j]=torches[j].Find("Lit");
            }
        }
        static float LanternX(int j)=>(j-1)*.305f;
        static float Route(float s,float direction)=>direction*(.342f-.684f*SmoothStep(0,1,InverseLerp(1.85f,10.9f,s)));
        static float VisitLength(int kind)=>kind==2?9.8f:13.5f;
        void ResetVisitors(){
            visitorLine=-1;parting=0;releasing=false;
            Show(visitors,false);
        }
        void BeginVisit(int kind){
            var h=habitat;
            h.lastVisitor=kind;h.visitor=kind;h.visitClock=h.followed=0;h.progress=0;
            h.companionSide=friend.Allele(407+h.arrivals)<.5f?-1:1;
            h.arrivals++;
            h.targetX=petPos.x;h.sidestep=0;h.marks=0;h.stimulus=false;help=false;
            h.nextVisit=h.work+30+7*friend.Allele(507+h.arrivals);
            visitorLine=20+(kind-1)*2;
            Signal(kind==2?12:kind==3?13:11,kind==2?.46f:.60f);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            Debug.Log($"[Tide] guest {kind} phase {challenge} visit {h.arrivals}");
#endif
        }
        void FinishVisit(bool achieved){
            var h=habitat;
            int k=h.visitor;
            if(k==0)return;
            visitorLine=achieved?27+k:31+k;
            parting=3.75f;h.visitor=0;
            if(achieved){
                int mask=visitorTrait[k];
                if((friend.gifts&mask)!=0)visitorLine=35+k;
                friend.gifts|=mask;
                h.rescues++;
                if(k==1)friend.lift=Min(100,friend.lift+3);
                if(k==2)friend.tail=(byte)Min(255,friend.tail+8);
                if(k==3)friend.pulse=Min(100,friend.pulse+3);
                if(k==4)friend.shell=Min(100,friend.shell+3);
                friend.Express();pupil=null;mannequin=null;
                Stats(friend);echoTime=1.52f;
                Signal(13,.66f);
            }
            releasing=k==1 || k==4;
            if(releasing){
                departure=drifter.localPosition;
                Show(thread,false);Show(moonGate,false);Show(sand,false);Show(signalTrack,false);
            }
            Show(visitors,releasing);
            SaveLab(Chapter.Hub);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            Debug.Log($"[Tide] resolved {k} earned {achieved} rescues {h.rescues}");
#endif
        }
        void Wingbeat(float s){
            float beat=Sin(4.38f*s)*33;
            port.localRotation=Quaternion.Euler(0,0,beat);
            starboard.localRotation=Quaternion.Euler(0,0,-beat);
            pennant.localRotation=Quaternion.Euler(10*Cos(s*4),23*Sin(3*s),0);
        }
        // The second visit uses vertical movement as well as horizontal movement.
        // Keep the same four rewards. A repeated rescue never stacks new passives.
        static bool Encore(Habitat h)=>h.arrivals>4;
        void FeedVisitor(int mode){
            var h=habitat;
            if(h.visitor!=4 || h.visitClock<1.25f)return;
            if(!Encore(h)){h.progress++;return;}
            if(mode<2)h.marks|=1<<mode;
            h.progress=h.marks==3?2:h.marks==0?0:1;
        }
        void VisitorStep(float dt){
            var h=habitat;
            parting-=dt;
            if(h.visitor==0){
                if(parting<=0)visitorLine=-1;
                if(releasing && parting>1.41f){
                    float fly=1-InverseLerp(1.41f,3.75f,parting);
                    var arch=new V(-h.companionSide*2.15f,1.2f+Sin(fly*PI)*.44f,2.4f);
                    drifter.localPosition=departure+fly*fly*arch;
                    drifter.localRotation=Quaternion.Slerp(Quaternion.Euler(9,180,0),
                        Quaternion.Euler(-22,-33*h.companionSide,22),SmoothStep(0,1,fly*2));
                    Wingbeat(3.75f-parting);
                    drifter.localScale=V.one*(.438f+.51f*Sin(fly*PI))*(1-Pow(fly,4f));
                    return;
                }
                releasing=false;
                Show(visitors,false);
                if(completed || challenge==0 || h.work<Max(3.2f,h.nextVisit) ||
                    Stages[challenge]-h.work<9 || interest<=0 && practiceWindow<=0)return;
                // Walk a shuffled four-encounter deck. Never redraw the previous visitor.
                int kind=1+(int)((friend.seed+(uint)h.arrivals*3u)%4u);
                if(kind==h.lastVisitor)kind=kind%4+1;
                BeginVisit(kind);
            }
            Show(visitors,true);
            int k=h.visitor;
            bool encore=Encore(h);
            h.visitClock+=dt;
            float s=h.visitClock,limit=VisitLength(k),d=h.companionSide;
            bool guiding=leadStar>=0 || interest>0;
            if(guiding && !copying && s>.25f)h.stimulus=true;
            bool done=false,closing=s>=limit;
            Show(drifter,k==1 || k==4);Show(moonGate,k==1 || k==4);
            Show(cage,k==2);Show(spark,k==2);Show(thread,k!=2);
            for(int i=0;i<3;i++)Show(torches[i],k==3);
            Show(signalTrack,true);Show(sand,true);
            signalTrack.localPosition=new V(0,.445f,.081f);
            float remaining=Clamp01(1-s/limit);
            sand.localPosition=signalTrack.localPosition+new V(-.17f*(1-remaining),0,-.01f);
            sand.localScale=new V(remaining,1,1);
            // The large animal sweeps through the far side of the habitat, then
            // comes close enough to follow, without ever moving the head camera.
            if(k==1 || k==4){
                float opening=SmoothStep(0,1,s/2.45f);
                float x=k==1?(encore?.106f*Sin(1.49f*s):Route(s,d)):d*.28f*Cos(s*.84f);
                float bank=.038f*Sin(s*2.24f);
                V p=new V(x*.81f,.326f+bank*.54f,-.099f);
                float approach=1-opening;
                drifter.localPosition=p+new V(d*1.41f,.086f,1.92f)*approach;
                drifter.localScale=V.one*(.438f+1.24f*approach)*(k==1?1:.91f);
                drifter.localRotation=Quaternion.Euler(14-11*Cos(1.7f*s),180+d*(18-22*Sin(s*.87f)),11*Sin(1.9f*s));
                Wingbeat(s);
                moonGate.localPosition=new V(x,encore && k==1?.294f:.115f,.119f);
                moonGate.localScale=V.one*(k==1?.79f:.42f);
                moonGate.localRotation=Quaternion.Euler(0,0,s*66);
                if(k==1){
                    if(s>1.7f && Abs(petPos.x-x)<.152f && h.stimulus){
                        if(encore && petPos.y>.153f)h.progress=2;
                        else h.followed+=dt;
                    }
                    if(!encore)h.progress=Min(2,(int)(h.followed/1.7f));
                }
                done=h.progress>=2;
                V start=drifter.localPosition;
                V end=petPos+V.up*.122f;
                for(int i=0;i<thread.childCount;i++){
                    float f=Repeat(i/16f+s*.68f,1);
                    var dot=thread.GetChild(i);
                    dot.localPosition=V.Lerp(start,end,f)+new V(.022f*Sin(i*2+s*5),.086f*Sin(PI*f),.013f);
                    Scale(dot,Sin(PI*f)*(h.progress>0?1.3f:.72f));
                }
            }else if(k==2){
                // Two telegraphed landings. Escape laterally or vault the ring.
                float beat=Repeat(s,4.9f);
                if(encore)h.targetX=(s<4.9f?d:-d)*.171f;
                else if(beat<1.25f)h.targetX=petPos.x;
                V p=new V(h.targetX,.012f,.025f);
                cage.localPosition=p;
                cage.localRotation=Quaternion.Euler(0,s*153,0);
                float fall=SmoothStep(0,1,InverseLerp(2.94f,4.05f,beat));
                spark.localPosition=p+V.up*(.34f-.31f*fall);
                spark.localRotation=Quaternion.Euler(0,s*210,0);
                Scale(spark,1-SmoothStep(0,1,InverseLerp(4.16f,4.82f,beat)));
                cage.localScale=new V(1,.33f+.67f*fall,1);
                int bit=s<4.9f?1:2;
                if(beat>=4.04f && (h.marks&bit)==0){
                    h.marks|=bit;
                    bool clear=encore?petPos.x*Sign(h.targetX)<-.056f:
                        Abs(petPos.x-h.targetX)>.178f || petPos.y>.118f;
                    if(clear)h.progress++;
                    Signal(12,.42f);
                }
                done=h.progress>=2;
            }else{
                for(int j=0;j<3;j++){
                    float x=LanternX(j);
                    bool high=encore && j==1;
                    torches[j].localPosition=new V(x,high?.251f:.002f,-.112f);
                    bool reach=high?petPos.y>.125f:petPos.y<.094f;
                    if(h.stimulus && s>1 && Abs(x-petPos.x)<(high?.122f:.097f) && reach && (h.marks&(1<<j))==0){
                        h.marks|=1<<j;h.progress++;
                        Signal(10,.52f);
                    }
                    bool active=(h.marks&(1<<j))!=0;
                    Show(lit[j],active);
                    Scale(torches[j],(active?1.16f:.85f)+.095f*Sin(3*s+j));
                }
                for(int i=0;i<thread.childCount;i++){
                    float f=Repeat(i/16f+s*.28f,1);
                    var dot=thread.GetChild(i);
                    dot.localPosition=new V(LanternX(i%3)+.036f*Sin(19*f),f*.31f,-.118f);
                    Scale(dot,Sin(PI*f));
                }
                done=h.progress==3;
            }
            visitorLine=encore?12+k:20+2*(k-1)+(h.progress>0?1:0);
            if(done || closing)FinishVisit(done && h.stimulus);
        }
    }
}
