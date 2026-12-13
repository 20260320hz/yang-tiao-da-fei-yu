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
            public void Put(Transform tr){
                Show(tr,visible);
                if(visible){tr.SetLocalPositionAndRotation(p,r);tr.localScale=s;}
            }
        }
        Transform[] historyNodes;
        FrameNode[] recent,highlight;
        int bestFrameCount,headFrame,historyCount,highlightTitle=17,bestWeight,candidate,pendingTitle;
        float nextFrame,until,replayTime,replayYaw;
        bool[] beforeReplay,arenaVisibility;
        float scrubHold;
        void ResetReplay(){
            if(historyNodes==null){
                var group=new List<Transform>();
                for(int i=0;i<2;i++)group.AddRange(runners[i].GetComponentsInChildren<Transform>(true));
                historyNodes=group.ToArray();
                recent=new FrameNode[FramesToKeep*group.Count];highlight=new FrameNode[recent.Length];
                beforeReplay=new bool[world.childCount];arenaVisibility=new bool[forum.childCount];
            }
            headFrame=historyCount=bestFrameCount=bestWeight=candidate=0;
            nextFrame=0;
        }
        void TrackReplay(float dt){
            if(dt<nextFrame)return;
            nextFrame=dt+.044f;
            int n=historyNodes.Length;
            for(int j=0;j<n;j++)recent[headFrame*n+j].Take(historyNodes[j]);
            headFrame=(headFrame+1)%FramesToKeep;
            historyCount=Min(FramesToKeep,historyCount+1);
            if(duel.Time-duel.called<.09f){
                int weight=duel.cue==TideDuel.Cue.FlyBy?7:duel.cue==TideDuel.Cue.Lead?6:
                    duel.cue==TideDuel.Cue.Rush?5:duel.cue==TideDuel.Cue.Block?4:duel.cue==TideDuel.Cue.Heavy?3:0;
                if(weight>bestWeight && weight>candidate){
                    candidate=weight;until=dt+.52f;
                    pendingTitle=weight==7?15:weight==6?16:weight==5?13:weight==4?14:17;
                }
            }
            if((candidate>0 && (dt>=until || duel.Finished)) || (duel.Finished && bestFrameCount==0)){
                bestWeight=candidate;highlightTitle=candidate>0?pendingTitle:17;candidate=0;
                bestFrameCount=historyCount;
                for(int k=0;k<historyCount;k++)
                    System.Array.Copy(recent,((headFrame+FramesToKeep-historyCount+k)%FramesToKeep)*n,highlight,k*n,n);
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
                Show(part,part.name=="SunDisk" || part==runners[0] || part==runners[1]);
            }
            Show(beast,false);replayTime=replayYaw=scrubHold=0;
            SetMenu(Desk.Replay,t);DrawReplay(0);
        }
        void DrawReplay(float dt){
            scrubHold-=dt;
            if(scrubHold<=0)replayTime=Repeat(replayTime+dt,bestFrameCount*.104f+.32f);
            int k=Min(bestFrameCount-1,(int)(replayTime/.104f));
            forum.localPosition=new V(0,eyeY-.439f,2.27f);
            forum.localScale=V.one*.53f;
            forum.localRotation=Quaternion.Euler(0,replayYaw,0);
            for(int j=0;j<historyNodes.Length;j++)highlight[k*historyNodes.Length+j].Put(historyNodes[j]);
            for(int i=0;i<2;i++){Show(sockets[i].bed,false);Show(sockets[i].bar,false);}
        }
        void Scrub(V p){
            if(Abs(p.x)>.29f || p.z<.2f || p.z>.78f || Abs(p.y-eyeY+.104f)>.051f)return;
            replayTime=InverseLerp(-.26f,.26f,p.x)*(bestFrameCount-1)*.104f;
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