using UnityEngine;
using System;
using Luma;
using Habit=Luma.TideDuel.Habit;
using V=System.Numerics.Vector3;

// Paired controls use the same random seed in both bouts. The only difference
// is the prior read. A different result is never a requirement for one fight.
public static class VerifyRivals {
    static void Check(bool pass,string msg){if(!pass)throw new Exception("RivalCheck "+msg);}
    static Genome Make(int i){
        var r=new System.Random(i+386);
        var g=new Genome{seed=(uint)r.Next(),lift=r.Next(64),shell=r.Next(64),pulse=r.Next(52),
            width=(byte)r.Next(50,212),tail=(byte)r.Next(75,222),fin=(byte)r.Next(70,221)};
        g.Express();return g;
    }
    public static void Run(){
        Check(Application.isBatchMode,"Batch only");
        int[] seen=new int[5];
        int altered=0,tested=0,wins=0,timed=0,shots=0,hits=0,outcome=0;
        bool marathon=Array.Exists(Environment.GetCommandLineArgs(),s=>s=="-longRivals");
        int pairs=marathon?480:48;
        for(int i=1;i<=pairs;i++){
            var a=Make(2*i);var b=Make(2*i+1);
            using var initial=new TideDuel(a,b,59+i);
            initial.Advance(33);
            var us=TideDuel.Observed(initial.units[0]);
            var them=TideDuel.Observed(initial.units[1]);
            seen[(int)us]++;seen[(int)them]++;
            using var naive=new TideDuel(a,b,606+i);
            using var repeat=new TideDuel(a,b,606+i);
            Check(naive.units[0].reading==Habit.Unknown && naive.units[1].reading==Habit.Unknown,"Memory leaked");
            repeat.units[0].reading=them;repeat.units[1].reading=us;
            for(int side=0;side<2;side++){
                var x=naive.units[side];var y=repeat.units[side];
                Check(x.hp==y.hp && x.stamina==y.stamina && x.energy==y.energy,"Reading altered raw attributes");
            }
            naive.Advance(1.33f);repeat.Advance(1.33f);
            if(us!=Habit.Unknown || them!=Habit.Unknown){
                tested++;
                if(V.Distance(repeat.units[0].pos,naive.units[0].pos)>.005f ||
                    V.Distance(repeat.units[1].pos,naive.units[1].pos)>.005f)altered++;
            }
            naive.Advance(33);repeat.Advance(33);
            if(repeat.Victory)wins++;
            if(repeat.Victory!=naive.Victory)outcome++;
            Check(repeat.Finished && !float.IsNaN(repeat.units[0].pos.Length()) && !float.IsNaN(repeat.units[1].pos.Length()),"Invalid finish");
            if(repeat.EndTime>=31.99f)timed++;
            foreach(var ev in repeat.events){
                hits++;
                if(!TideArts.IsMelee(ev.skill))shots++;
            }
            if(i%48==0)Debug.Log($"RivalCheck pairs={i} adapted={altered}/{tested} differentWinner={outcome} wins={wins} timeouts={timed} rangedHits={shots}/{hits} reads={string.Join(",",seen)}");
        }
        Check(altered>tested*.63f && hits>0 && shots<hits*.31f && timed<pairs*.1f,"Check openings or melee balance");
        if(marathon)for(int j=1;j<=4;j++)Check(seen[j]>0,"Missing opponent behaviour "+j);
        Debug.Log("RivalCheck PASS");
    }
}
