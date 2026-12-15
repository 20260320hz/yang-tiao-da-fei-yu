using System;
using System.IO;
using System.Linq;
using UnityEngine;
using Luma;

public static class BodyLeague {
    public static void Run(){
        var args=Environment.GetCommandLineArgs();
        bool deep=Array.IndexOf(args,"-deep")>=0,all=Array.IndexOf(args,"-everyAge")>=0;
        Directory.CreateDirectory("Logs/League");
        using var file=new StreamWriter("Logs/League/body-"+(all?"age":"egg")+(Array.IndexOf(args,"-evenVitals")>=0?"-level":"")+".csv");
        file.WriteLine("age,family,opponent,won,end,hp,shots,touches,rushHits,rushDamage,fanHits,guard,evade,ground,air,strafe,tilt,dash,attacked,rest,think,speed,head,legs,hitTaken,dealt,spent,opening,dry,ready,stuck");
        for(int step=0;step<=(all?6:0);step++){
            int n=deep?20:5;
            for(int v=0;v<n;v++)for(int other=1;other<11;other++){
                var left=step==0?CarnivalLeague.Member(0,v):LifeReview.Specimen(5717+v*191+other*13,(v+other)%9,step,v%2==1);
                var right=CarnivalLeague.Member(other,v);
                for(int side=0;side<2;side++){
                    using var d=new TideDuel(side==0?left:right,side==0?right:left,413+other*17+v*108);
                    var a=d.units[side];
                    int ground=0,run=0,tilt=0,dash=0,rest=0,wind=0,wait=0,stuck=0;
                    float speed=0;
                    for(int tick=1;tick<=1920 && !d.Finished;tick++){
                        d.Advance(tick/60f);
                        if(a.grounded)ground++;
                        speed+=a.vel.Length();
                        if(a.vel.Length()>1.3f)run++;
                        if(Vector3.Dot(a.anatomy.rotation*Vector3.up,Vector3.up)<.78f)tilt++;
                        if(a.dash>0)dash++;
                        if(a.wind>0)wind++;
                        if(a.rest>0)rest++;
                        if(a.attack<=0)wait++;
                        if(!a.grounded && a.pos.Y<.067f)stuck++;
                    }
                    if(!d.Finished)throw new Exception("No result");
                    var results=d.events.Where(e=>e.side==side).ToArray();
                    int win=d.Draw?0:(d.Victory==(side==0)?1:-1);
                    file.WriteLine(FormattableString.Invariant($"{step},{a.plan.frame},{d.units[1-side].plan.frame},{win},{d.EndTime:F2},{a.hp},{a.shots},{results.Length},{results.Count(e=>e.ram)},{results.Where(e=>e.ram).Sum(e=>e.damage)},{results.Count(e=>TideArts.Shape(e.skill)==Form.Fan)},{a.blocks},{a.evades},{ground/(float)d.Frames:F3},{a.anatomy.launches},{run},{tilt},{dash},{wind},{rest},{a.plans},{speed/d.Frames:F2},{a.anatomy.heads},{a.anatomy.legs},{a.maximum-a.hp},{a.damage},{a.spent:F1},{(results.Length==0?-1:results[0].when):F2},{a.drought},{wait},{stuck}"));
                }
            }
            file.Flush();Debug.Log($"Body age {step} checks={20*n}");
        }
        Debug.Log("Body PASS");
    }
}
