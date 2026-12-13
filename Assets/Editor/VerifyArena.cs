using System;
using UnityEngine;
using Luma;
using V=System.Numerics.Vector3;
public static class VerifyArena {
    static void Check(bool ok,string msg){if(!ok)throw new InvalidOperationException("ArenaCheck "+msg);}
    public static void Run(){
        Check(Application.isBatchMode,"Batch only");
        var a=new Genome{seed=7,width=226,shell=81};
        var b=new Genome{seed=91,width=50,lift=80};
        a.Express();b.Express();
        using var duel=new TideDuel(a,b);
        var u=duel.units;
        u[0].pos=new V(-1,.86f,0);u[1].pos=new V(1,0,0);
        using(var arena=new PhysXArena(u,true)){
            for(int i=0;i<120;i++){
                for(int side=0;side<2;side++)arena.Steer(side,u[side],V.Zero,0,V.Zero,0);
                arena.Advance(u,1f/60);
            }
            Check(u[0].pos.X>-.99f && u[0].pos.Y<.45f && u[1].grounded,"Landing and slope");
            Debug.Log($"ArenaCheck slope {u[0].pos} ground {u[1].pos}");
        }
        u[0].pos=new V(-.88f,0,0);u[1].pos=new V(.28f,0,.18f);
        u[0].face=V.UnitX;u[1].face=-V.UnitX;
        u[0].vel=V.UnitX*5.5f;u[1].vel=V.Zero;
        using(var arena=new PhysXArena(u)){
            bool grazed=false;
            for(int i=0;i<70;i++){
                for(int side=0;side<2;side++)arena.Steer(side,u[side],V.Zero,0,V.Zero,0);
                arena.Advance(u,1f/60);
                if(arena.Impulse>.1f && Math.Abs(u[1].vel.Z)>.25f)grazed=true;
                if(arena.Impulse>.1f)Debug.Log($"ArenaCheck hit {arena.Impulse} n={arena.Normal} at {arena.Contact} speed {u[1].vel}");
            }
            Check(grazed,"Off-centre contact");
            arena.Push(1,V.UnitX*18);
            for(int k=0;k<50;k++){
                for(int side=0;side<2;side++)arena.Steer(side,u[side],V.Zero,0,V.Zero,0);
                arena.Advance(u,1f/60);
                Check(u[1].pos.Length()<CurrentPhysics.RingRadius,"Wall tunnelling");
            }
            Debug.Log($"ArenaCheck wall {u[1].pos}");
        }
        int same=0;
        for(int i=0;i<32;i++){
            using var d=new TideDuel(a,a,i);
            int[] first={0,0};
            for(int tick=1;tick<181;tick++){
                d.Advance(tick/60f);
                for(int side=0;side<2;side++)
                    if(first[side]==0 && d.units[side].wind>0)first[side]=tick;
            }
            Check(first[0]>0 && first[1]>0,"No first move");
            if(first[0]==first[1])same++;
        }
        Debug.Log($"ArenaCheck same genome same windup tick {same}/32");
        Check(same<8,"Mirror");
        AnatomyChecks.Run();
        Debug.Log("ArenaCheck "+CurrentChecks.Run());
    }
}
