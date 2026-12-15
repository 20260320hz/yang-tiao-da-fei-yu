using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using Luma;

public static class RosterReview {
    delegate Genome Rival(int slot,int rank,bool ranked,Genome us);
    static void Expect(bool ok,string reason){if(!ok)throw new InvalidOperationException("Roster "+reason);}
    public static void Run(){
        Expect(Application.isBatchMode,"Batch only");
        var pick=(Rival)Delegate.CreateDelegate(typeof(Rival),typeof(FirstLight).GetMethod("MakeChallenger",
            BindingFlags.Static|BindingFlags.NonPublic));
        var args=Environment.GetCommandLineArgs();
        bool series=Array.IndexOf(args,"-rivalTour")>=0;
        int loops=series?4608:736;
        var opening=new int[11];var variety=new int[11];
        Directory.CreateDirectory("Logs/League");
        var path="Logs/League/guests"+(series?"-full":"")+".csv";
        using var book=new StreamWriter(path);
        book.WriteLine("row,seat,step,body,rival,won,time,contacts,melee,dry");
        int matches=0,success=0,stalled=0;
        for(int i=0;i<loops;i++){
            int show=i%8;
            var g=LifeReview.Specimen(52304+i,(i/8)%9,Math.Min(6,show),i%7==0);
            if(show==7)g.keepsake=7;
            var shape=new LifePlan(g).frame;
            var original=g.Pack();
            int reserved=1<<(int)shape;
            for(int k=1;k<=7;k++){
                var other=pick(k,2,false,g);
                var merged=other.Pack();
                Expect(merged.Length==63 && merged.SequenceEqual(pick(k,2,false,g).Pack()),"Browsing rerolled opponent");
                Expect(Genome.TryRead(merged,out var copy) && merged.SequenceEqual(copy.Pack()),"Unreplayable rival");
                var alt=new LifePlan(other).frame;
                Expect((reserved & (1<<(int)alt))==0,$"Duplicate body {alt}: {i}/{k}");
                reserved|=1<<(int)alt;
                variety[(int)alt]++;
                if(k==1)opening[(int)alt]++;
                // A ranked fixture is independent of the player's identity and appearance.
                if(i<144)Expect(pick(k,i%12,true,g).Pack().SequenceEqual(pick(k,i%12,true,null).Pack()),"Rank leak");
                if(!series || i>=384 || k!=1)continue;
                for(int seat=0;seat<2;seat++){
                    using var duel=new TideDuel(seat==0?g:other,seat==0?other:g,34607+i);
                    duel.Advance(33);
                    Expect(duel.Finished && duel.events.Count>0,"Missing contacts");
                    int wins=duel.Draw?0:duel.Victory==(seat==0)?1:-1;
                    matches++;if(wins==1)success++;
                    if(duel.EndTime>31.98f)stalled++;
                    float gap=0,widest=0;
                    foreach(var hit in duel.events){
                        widest=Math.Max(widest,hit.when-gap);gap=hit.when;
                    }
                    book.WriteLine(FormattableString.Invariant($"{i},{seat},{show},{shape},{alt},{wins},{duel.EndTime:F3},{duel.events.Count},{duel.events.Count(e=>TideArts.IsMelee(e.skill))},{Math.Max(widest,duel.EndTime-gap):F3}"));
                }
            }
            if((i+1)%48==0 && series && i<384){book.Flush();Debug.Log($"Roster tour {i+1} wins={success}/{matches}");}
            Expect(original.SequenceEqual(g.Pack()),"Browsing altered the player");
        }
        Expect(opening.Min()>0 && variety.Min()>0,"Excluded a shape");
        Debug.Log($"RangeTest Roster PASS samples={loops} rivals={loops*7} first={string.Join(",",opening)} fights={matches} wins={success} timeouts={stalled}");
    }
}
