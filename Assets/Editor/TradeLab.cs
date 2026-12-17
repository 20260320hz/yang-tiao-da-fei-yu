using System;
using System.IO;
using UnityEngine;
using Luma;

// Matched crossover. Each form faces a different rival, twice with the same seed,
// once on either side. Only the focal animal changes. Do not count these as players.
public static class TradeLab {
    static readonly string[] tests={
        "none","float","motor","night","heart","phase","last",
        "spin","overtime","nap","eyes","turbo","committee","plant","ghost",
        "flower","paw","peel","bell","tree","ray","wing","screen","glove",
        "collection","triple"
    };
    static void Setup(Genome g,int code,int block){
        g.relics=0;g.primary=g.anomaly=g.pacts=0;
        if(code>=1 && code<=6)g.pacts=(byte)(1<<(code-1));
        if(code>=7 && code<=9)g.pacts=(byte)(code==7?3:code==8?36:24);
        if(code>=10 && code<=14)g.anomaly=(byte)(code-9);
        if(code>=15 && code<=23 && !Chronicle.Fuse(g,code-14))throw new Exception("no graft");
        if(code==24){
            for(int k=0;k<9;k++)Chronicle.Fuse(g,1+(k+block)%9);
        }
        if(code==25)g.pacts=(byte)(block%3==0?11:block%3==1?38:25);
    }
    public static void Run(){
        if(!Application.isBatchMode)throw new Exception("Batch only");
        var args=Environment.GetCommandLineArgs();
        int Num(string n,int d){int i=Array.IndexOf(args,n);return i<0?d:int.Parse(args[i+1]);}
        int first=Num("-cohort",0),count=Num("-blocks",22);
        Directory.CreateDirectory("Logs/League");
        using var table=new StreamWriter($"Logs/League/trades{first}.csv");
        table.WriteLine("block,home,away,side,arena,test,score,duration,events,melee,evade,guard,flight,hp,sync");
        int fights=0;
        for(int b=first;b<first+count;b++){
            for(int h=0;h<11;h++){
                int away=(h+1+b%10)%11,seed=6182+b*517+h*49;
                Genome a=CarnivalLeague.Member(h,17+b),r=CarnivalLeague.Member(away,61+b);
                int venue=(h+b/2)%4;
                for(int swap=0;swap<2;swap++)for(int k=0;k<tests.Length;k++){
                    Setup(a,k,b+h);
                    using var duel=new TideDuel(swap==0?a:r,swap==0?r:a,seed,venue);
                    duel.Advance(33);
                    var u=duel.units[swap];
                    if(!duel.Finished || duel.events.Count<1 || !float.IsFinite(u.pos.Length()))throw new Exception("unstable "+fights);
                    double score=duel.Draw?.5:(duel.Victory==(swap==0)?1:0);
                    int melee=0;
                    foreach(var e in duel.events)if(TideArts.IsMelee(e.skill))melee++;
                    table.WriteLine(FormattableString.Invariant($"{b},{h},{away},{swap},{venue},{tests[k]},{score},{duel.EndTime:F3},{duel.events.Count},{melee},{u.evades},{u.blocks},{u.anatomy.launches},{u.hp},{duel.ConcurrentTicks}"));
                    fights++;
                }
                table.Flush();
            }
            Debug.Log($"League crossover {b} games={fights}");
        }
        Debug.Log($"League crossover PASS games={fights}");
    }
}