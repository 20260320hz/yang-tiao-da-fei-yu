using System;
using UnityEngine;
using Luma;
using V=System.Numerics.Vector3;
public static class VerifyArena {
    static void Check(bool ok,string msg){if(!ok)throw new InvalidOperationException("ArenaCheck "+msg);}
    static void CheckRematch(Genome a,Genome b){
        using var duel=new TideDuel(a,b);
        duel.Advance(.05f);
        var me=duel.units[0];var other=duel.units[1];
        me.pos=-V.UnitX;other.pos=V.UnitX;
        me.face=-V.UnitX;other.face=-V.UnitX;
        me.guard=other.guard=0;me.stamina=40;
        me.learnedForms=1<<(int)Form.Fan;me.parriesLeft=2;
        // Feed contacts to the resolver in isolation. Full PhysX battles run separately.
        var hit=typeof(TideDuel).GetMethod("Hit",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
        void Strike(int attacker,Form form)=>hit.Invoke(duel,new object[]{attacker,TideArts.Id(form,Tone.Wind),false,.1f,V.Zero});
        Strike(1,Form.Fan);
        Check(me.parries==0 && me.spring==0,"back contact cannot be caught");
        me.face=V.UnitX;
        Strike(1,Form.Dart);
        Check(me.parries==0 && me.stamina==40,"unlearned attack");
        me.stamina=3;Strike(1,Form.Fan);
        Check(me.parries==0 && me.spring==0,"no free guard");
        me.stamina=12;Strike(1,Form.Fan);
        Check(me.parries==1 && me.stamina==8 && me.spring>0 && duel.events[^1].blocked,"learned frontal block");
        int reserve=me.spring;
        Strike(1,Form.Fan);
        Check(me.parries==2 && me.spring==reserve && me.storedHits==1,"stacked counter");
        Strike(1,Form.Fan);
        Check(!duel.events[^1].blocked && me.stamina==4,"parry budget");
        Strike(0,Form.Dart);other.guard=.15f;Strike(0,Form.Fan);
        Check(me.spring==reserve && me.spentHits==0,"misspent counter");
        other.guard=0;Strike(0,Form.Fan);
        Check(me.spring==0 && me.spentHits==1,"clean melee counter");
        Debug.Log("ArenaCheck rematch: facing, skill family, stamina, charges and melee release");
    }
    public static void Run(){
        Check(Application.isBatchMode,"Batch only");
        var a=new Genome{seed=7,width=226,shell=81};
        var b=new Genome{seed=91,width=50,lift=80};
        a.Express();b.Express();CheckRematch(a,b);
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
