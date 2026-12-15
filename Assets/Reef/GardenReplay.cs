using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
namespace Luma {
    public sealed partial class FirstLight {
        // Short rolling pose buffer. Only record animated bodies, never touch the simulation on replay.
        const int FramesToKeep=48;
        struct FrameNode {
            public V p,s;public Quaternion r;public bool visible;
            public void Take(Transform tr){
                visible=tr.gameObject.activeSelf;
                if(visible){p=tr.localPosition;r=tr.localRotation;s=tr.localScale;}
            }
            public void Put(Transform tr,in FrameNode next,float fraction){
                bool enabled=fraction<.5f?visible:next.visible;
                Show(tr,enabled);
                if(!enabled)return;
                if(!visible){tr.SetLocalPositionAndRotation(next.p,next.r);tr.localScale=next.s;return;}
                if(!next.visible){tr.SetLocalPositionAndRotation(p,r);tr.localScale=s;return;}
                tr.SetLocalPositionAndRotation(V.LerpUnclamped(p,next.p,fraction),Quaternion.SlerpUnclamped(r,next.r,fraction));
                tr.localScale=V.LerpUnclamped(s,next.s,fraction);
            }
        }
        Transform[] historyNodes;
        FrameNode[] recent,highlight;
        int bestFrameCount,headFrame,historyCount,highlightTitle=17,bestWeight,candidate,pendingTitle;
        float nextFrame,until,replayTime,replayYaw,orbitGoal;
        int portCoat,starboardCoat,viewpoint;
        float cutAt;
        const float ReplayRate=.48f;
        readonly float[] stamps=new float[FramesToKeep],momentTimes=new float[FramesToKeep];
        bool[] beforeReplay,arenaVisibility;
        float scrubHold;
        void ResetReplay(){
            // Determine the visible kit after the first pose of each bout. Spare
            // body plans never animate during a fight and need no rolling buffer.
            historyNodes=null;
            headFrame=historyCount=bestFrameCount=bestWeight=candidate=0;
            nextFrame=cutAt=0;
        }
        void BindReplay(){
            var list=new List<Transform>(384);
            for(int i=0;i<2;i++){
                var rig=runners[i];
                var p=duel.units[i].plan;
                var kit=rig.Find("Lineage");
                var centre=p.expressed?kit.GetChild((int)p.frame):rig.GetChild(0);
                foreach(var node in rig.GetComponentsInChildren<Transform>(true)){
                    if(node==kit || node.IsChildOf(kit)){
                        if(!node.gameObject.activeInHierarchy)continue;
                    }else if(p.expressed && node!=rig && !node.gameObject.activeSelf &&
                             (node==rig.GetChild(0) || node==rig.GetChild(1) || node==rig.GetChild(2) || node==rig.GetChild(3)))continue;
                    list.Add(node);
                }
                int anchor=list.IndexOf(centre);
                if(anchor<0){list.Add(centre);anchor=list.Count-1;}
                if(i==0)portCoat=anchor;else starboardCoat=anchor;
            }
            historyNodes=list.ToArray();
            int needed=FramesToKeep*list.Count;
            if(recent==null || recent.Length<needed){
                recent=new FrameNode[needed];highlight=new FrameNode[needed];
            }
            beforeReplay??=new bool[world.childCount];arenaVisibility??=new bool[forum.childCount];
        }
        void TrackReplay(float dt){
            if(dt<nextFrame || (duel.Finished && bestFrameCount>0 && candidate==0))return;
            if(historyNodes==null)BindReplay();
            stamps[headFrame]=dt;
            nextFrame=dt+.044f;
            int n=historyNodes.Length;
            for(int j=0;j<n;j++)recent[headFrame*n+j].Take(historyNodes[j]);
            headFrame=(headFrame+1)%FramesToKeep;
            historyCount=Min(FramesToKeep,historyCount+1);
            if(duel.Time-duel.called<.09f){
                int weight=duel.cue==TideDuel.Cue.FlyBy?7:duel.cue==TideDuel.Cue.Lead?6:
                    duel.cue==TideDuel.Cue.Rush?5:duel.cue==TideDuel.Cue.Block?4:duel.cue==TideDuel.Cue.Heavy?3:0;
                if(weight>bestWeight && weight>candidate){
                    candidate=weight;until=dt+.52f;cutAt=dt;
                    pendingTitle=weight==7?40+duel.speaker:weight==6?44+duel.speaker:
                        weight==5?46+duel.speaker:weight==4?42+duel.speaker:17;
                }
            }
            if((candidate>0 && (dt>=until || duel.Finished)) || (duel.Finished && bestFrameCount==0)){
                bestWeight=candidate;highlightTitle=candidate>0?pendingTitle:17;candidate=0;
                bestFrameCount=historyCount;
                int first=(headFrame+FramesToKeep-historyCount)%FramesToKeep;
                cutAt=Max(0,cutAt-stamps[first]);
                for(int k=0;k<historyCount;k++){
                    int from=(first+k)%FramesToKeep;
                    momentTimes[k]=stamps[from]-stamps[first];
                    System.Array.Copy(recent,from*n,highlight,k*n,n);
                }
            }
        }
        void OpenReplay(float t){
            if(Step!=Chapter.Result || bestFrameCount<2)return;
            for(int i=0;i<world.childCount;i++){
                var obj=world.GetChild(i);
                beforeReplay[i]=obj.gameObject.activeSelf;Show(obj,obj==forum);
            }
            // Shrink to an open tabletop. Leave the opaque stands and flag poles outside the miniature.
            for(int i=0;i<forum.childCount;i++){
                var part=forum.GetChild(i);
                arenaVisibility[i]=part.gameObject.activeSelf;
                Show(part,part.name=="ReplayStand" || part==runners[0] || part==runners[1]);
            }
            Show(beast,false);replayTime=scrubHold=0;viewpoint=0;
            // Start broadside at the actual turn of the fight, regardless of side.
            int k=bestFrameCount-1;
            if(bestWeight>0)while(k>0 && momentTimes[k]>cutAt)k--;
            int start=k*historyNodes.Length;
            var off=highlight[start+starboardCoat].p-highlight[start+portCoat].p;
            float broadside=Atan2(off.z,off.x)*Rad2Deg;
            V centre=.5f*(highlight[start+starboardCoat].p+highlight[start+portCoat].p);
            if((Quaternion.Euler(0,broadside,0)*centre).z>0)broadside+=180;
            orbitGoal=replayYaw=broadside;
            SetMenu(Desk.Replay,t);DrawReplay(0);
        }
        void OrbitPlayback(){
            // Four stable three-quarter and reverse views. Never finish edge-on.
            orbitGoal+=viewpoint==0?36:viewpoint==1?120:viewpoint==2?49:155;
            viewpoint=(viewpoint+1)%4;
        }
        void DrawReplay(float dt){
            scrubHold-=dt;
            int last=bestFrameCount-1;
            if(last<1)return;
            if(scrubHold<=0)replayTime=Repeat(replayTime+dt*ReplayRate,momentTimes[last]+.21f);
            replayYaw=MoveTowards(replayYaw,orbitGoal,dt*139f);
            int k=0;
            while(k<last-1 && replayTime>momentTimes[k+1])k++;
            float phase=InverseLerp(momentTimes[k],momentTimes[k+1],replayTime);
            forum.localPosition=new V(0,eyeY-.439f,2.27f);
            forum.localScale=V.one*.53f;
            forum.localRotation=Quaternion.Euler(0,replayYaw,0);
            for(int j=0;j<historyNodes.Length;j++)highlight[k*historyNodes.Length+j].Put(historyNodes[j],highlight[(k+1)*historyNodes.Length+j],phase);
            for(int i=0;i<2;i++){Show(sockets[i].bed,false);Show(sockets[i].bar,false);}
        }
        bool OnReplayRail(V p)=>Abs(p.x)<=.29f && p.z>=.2f && p.z<=.78f && Abs(p.y-eyeY+.104f)<=.051f;
        void Scrub(V p){
            if(!OnReplayRail(p))return;
            replayTime=InverseLerp(-.26f,.26f,p.x)*momentTimes[bestFrameCount-1];
            scrubHold=.41f;
        }
        void CloseReplay(float t){
            for(int i=0;i<world.childCount;i++)Show(world.GetChild(i),beforeReplay[i]);
            for(int j=0;j<forum.childCount;j++)Show(forum.GetChild(j),arenaVisibility[j]);
            forum.localScale=V.one;forum.localRotation=Quaternion.identity;
            for(int i=0;i<2;i++){Show(sockets[i].bed,true);Show(sockets[i].bar,true);}
            SetMenu(Desk.Play,t);
        }
    }
}