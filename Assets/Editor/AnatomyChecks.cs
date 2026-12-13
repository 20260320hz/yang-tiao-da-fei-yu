using UnityEngine;
using Luma;
using System;
using V=System.Numerics.Vector3;
public static class AnatomyChecks {
    static void Assert(bool pass,string why){if(!pass)throw new InvalidOperationException("ArenaCheck "+why);}
    static Genome Pet(int seed,bool heavy=false){
        var g=new Genome{seed=(uint)seed,shell=heavy?100:5,lift=heavy?0:65,pulse=67,width=(byte)(heavy?253:80),fin=118,tail=200,memory=63};
        g.Express();return g;
    }
    public static void PreviewAndVerify(){
        VerifyTouchPaths.Check();
        CaptureOrgans.Run();
        VerifyArena.Run();
    }
    public static void BakeAndVerify(){
        ReefMaker.AddOrgans();
        VerifyTouchPaths.Check();
        VerifyArena.Run();
    }
    internal static TideDuel Fixture(int i){
        int side=i%2;
        var g=Pet(77+i/2);
        var duel=new TideDuel(g,g,i/2);
        var a=duel.units[side];var b=duel.units[1-side];
        int shape=i/2;int legs=new[]{3,4,5,6,7,8,0}[shape%7];
        a.anatomy=new Anatomy(a,legs,1+shape%3,shape%3*2,shape%4,legs>0 && shape%2==1?2:0);
        b.anatomy=new Anatomy(b,5,2,2,3);
        return duel;
    }
    public static void Run(){
        using var d=new TideDuel(Pet(91),Pet(7,true));
        var duo=d.units;
        var peak=new float[2];
        for(int j=0;j<2;j++){
            var u=duo[j];
            u.anatomy=new Anatomy(u,4,1,2,1);
            u.attack=10;u.defence=10;u.guard=.95f;
            Assert(u.BeginFlap(),"Flap refused");
        }
        for(int i=1;i<=120;i++){
            d.Advance(i/60f);
            for(int j=0;j<2;j++)peak[j]=Math.Max(peak[j],duo[j].pos.Y);
        }
        foreach(var u in duo)Debug.Log($"ArenaCheck wing mass={u.anatomy.totalMass:F2} lift={u.anatomy.Lift:F1} spent={u.spent} end={u.pos} grounded={u.grounded}");
        Debug.Log($"ArenaCheck peak light={peak[0]} heavy={peak[1]}");
        Assert(peak[0]>.2f && peak[1]<.13f && duo[0].grounded && duo[1].grounded,"Wing load / landing");
        Assert(!duo[0].Spend(101),"Overdraw");
        duo[0].guard=.32f;
        duo[0].Regrow(new Anatomy(duo[0],5,2,2,3));
        d.Advance(2.5f);
        Assert(duo[0].grounded && duo[0].anatomy.legs==5,"Five feet");
        duo[0].Regrow(new Anatomy(duo[0],6,2,2,3));
        d.Advance(3.25f);
        Debug.Log($"ArenaCheck regrow {duo[0].grounded} sixth {duo[0].anatomy.parts[5].touching} stamina {duo[0].stamina}");
        Assert(duo[0].grounded && duo[0].anatomy.parts[5].touching && duo[0].stamina>99,"Growth and rest");
        Debug.Log("ArenaCheck 4->5->6 replant and stamina recovery");
        int wins=0,deadlines=0,strikes=0,sameStats=0,left=0,escaped=0,calls=0;
        for(int i=0;i<42;i++){
            int side=i%2;
            using var duel=Fixture(i);
            var a=duel.units[side];var b=duel.units[1-side];
            int legs=a.anatomy.legs;
            int air=0;float top=0,min=100,tilt=1;float dist=0;
            while(!duel.Finished){
                var p=a.pos;
                duel.Advance((duel.Frames+1.01f)/60);
                dist+=V.Distance(a.pos,p);
                foreach(var u in duel.units){
                    if(!u.grounded)air++;
                    top=Math.Max(top,u.pos.Y);
                    min=Math.Min(min,u.stamina);tilt=Math.Min(tilt,(u.anatomy.rotation*Vector3.up).y);
                    Assert(float.IsFinite(u.pos.Length()) && u.pos.Length()<3,"Escape "+u.pos);
                }
            }
            if(duel.Victory==(side==0) && !duel.Draw)wins++;
            if(duel.Victory)left++;
            if(duel.EndTime>=32)deadlines++;
            calls+=duel.cueCount;escaped+=duel.confirmedFlyBy;
            Assert(duel.cue==(duel.Draw?TideDuel.Cue.Draw:a.hp==0 || b.hp==0?TideDuel.Cue.Win:TideDuel.Cue.Points),"Wrong result");
            if(!duel.Draw)Assert(duel.speaker==(duel.Victory?0:1),"Wrong winner");
            strikes+=a.partHits+b.partHits;
            if(a.maximum==b.maximum)sameStats++;
            Assert(dist>1 && tilt>.35f && min>=0 && top<1.6f,"Body failed "+i+" tilt "+tilt+" peak "+top+" dist "+dist);
            if(i%6==0)Debug.Log($"ArenaCheck {i} legs {legs} time {duel.Time:F1} dist {dist:F1} hp {a.hp}/{b.hp} air {air}/{duel.Frames*2} peak {top:F2} tilt {tilt:F2} stamina {min:F1} hits {a.partHits+b.partHits} rush {a.ramCount+b.ramCount} wing {a.anatomy.launches+b.anatomy.launches}");
        }
        Debug.Log($"ArenaCheck mixed win {wins}/42 left {left} stat-matched {sameStats} deadlines {deadlines} part hits {strikes} cues {calls} overflights {escaped}");
        Assert(sameStats==42 && strikes>0 && deadlines<4 && wins>0 && wins<42,"Mixed bouts");
    }
}