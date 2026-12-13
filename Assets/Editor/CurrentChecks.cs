using System;
using System.Collections.Generic;
using System.Numerics;
using System.Reflection;
using Luma;
using V=System.Numerics.Vector3;


public static class CurrentChecks
{
    static void Check(bool ok,string why){if(!ok)throw new Exception(why);}
    static void Snapshots(){
        // A legacy record shares the first 28 bytes, apart from the version pair.
        var checksum=typeof(Genome).GetMethod("Checksum",BindingFlags.NonPublic|BindingFlags.Static);
        void Seal(byte[] buf){
            uint crc=(uint)checksum.Invoke(null,new object[]{buf});
            BitConverter.GetBytes(crc).CopyTo(buf,buf.Length-4);
        }
        var sample=new Genome{seed=302,lift=42,shell=31,pulse=73,memory=63,gifts=31};
        sample.Express();
        byte[] old=new byte[32];
        Array.Copy(sample.Pack(),old,28);old[2]=old[3]=1;Seal(old);
        Check(Genome.TryRead(old,out var v1) && v1.eye==128 && v1.hp==sample.hp && v1.seed==302,"v1 migration");
        Check(!Genome.TryRead(new byte[2049],out _) && !Genome.TryRead(new byte[47],out _),"Size limit");
        foreach(int k in new[]{16,28,29,36,43}){
            var bytes=sample.Pack();bytes[k]=255;Seal(bytes);
            Check(!Genome.TryRead(bytes,out _),"Corrupt payload with valid checksum");
        }
        for(int i=0;i<256;i++){
            byte x=(byte)i, y=(byte)(255-i);
            sample.length=sample.fin=sample.arch=x;
            sample.width=sample.eye=sample.tail=y;
            Check(Genome.TryRead(sample.Pack(),out var g) && g.length==x && g.width==y && g.eye==y &&
                g.tail==y && g.arch==x && g.fin==x && g.gifts==31 && g.memory==63,"Shape migration");
        }
    }
    static string Footwork(){
        var rng=new Random(119);
        int ticks=0,steps=0,evaded=0,guards=0,atRail=0,struck=0;
        float span=0,peak=0;int airborne=0,timeouts=0;
        for(int n=0;n<72;n++){
            var a=new Genome{seed=(uint)rng.Next(),length=(byte)rng.Next(256),width=(byte)rng.Next(256)};
            var b=new Genome{seed=(uint)rng.Next(),length=(byte)rng.Next(256),width=(byte)rng.Next(256)};
            for(int j=0;j<6;j++){
                a.Inherit(n%6,null,rng);b.Inherit(rng.Next(6),null,rng);
            }
            using var d=new TideDuel(a,b);
            var prev=new V[8];bool[] prevLanding={false,false};
            for(int i=0;i<8;i++)prev[i]=d.units[i/4].feet.toe[i%4];
            while(!d.Finished){
                d.Advance((d.Frames+1.01f)/60);
                ticks++;
                for(int k=0;k<2;k++){
                    var u=d.units[k];
                    Check(float.IsFinite(u.pos.LengthSquared()) && u.pos.Y>-.035f && Math.Abs(u.face.Y)<.005f,"Ground or posture "+u.pos+" "+u.face);
                    float rim=new V(u.pos.X,0,u.pos.Z).Length();
                    Check(rim<CurrentPhysics.RingRadius,"Outside ring");
                    if(rim>1.59f)atRail++;
                    peak=Math.Max(peak,u.pos.Y);
                    if(u.pos.Y>.012f)airborne++;
                    int anchors=0;
                    for(int j=0;j<4;j++){
                        var p=u.feet.toe[j];
                        Check(p.Y>=0 && p.Y<Math.Max(.1f,u.pos.Y+.05f),"Toe penetration "+p+" "+u.pos);
                        if(p.Y==0 && prev[4*k+j]==p)anchors++;
                        prev[4*k+j]=p;
                        var home=GroundPaws.Anchor(u.pos,u.face,j,u.Length,u.Width);
                        span=Math.Max(span,V.Distance(home,p));
                    }
                    if(u.pos.Y<=.012f && prevLanding[k])Check(anchors>=2,"Both diagonals moving");
                    prevLanding[k]=u.pos.Y<=.012f;
                }
            }
            if(d.EndTime>=32)timeouts++;
            foreach(var u in d.units){
                steps+=u.feet.Steps;guards+=u.blocks;evaded+=u.evades;struck+=u.ramCount;
            }
        }
        Check(atRail>0 && guards>0 && evaded>0 && struck>0 && peak<.48f && airborne>0 && airborne<ticks/2 && span<.36f,"Ground behaviours "+peak+" "+airborne+" "+span);
        return $"72 duels, {ticks} ticks: support PASS, steps {steps}, evades {evaded}, blocks {guards}, rams {struck}, rail ticks {atRail}, peak {peak:F3}, airborne {airborne}/{ticks*2}, timeouts {timeouts}, max reach {span:F3}";
    }
    static string Mirrored(){
        // Same specimen on both sides against each opponent. A draw counts for half.
        var score=new int[6];
        var rng=new Random(7644);
        var loadouts=new Genome[6];
        int total=0;
        for(int n=0;n<16;n++){
            for(int i=0;i<6;i++){
                var g=new Genome{seed=(uint)rng.Next()};
                for(int j=0;j<6;j++)g.Inherit(i,null,rng);
                loadouts[i]=g;
            }
            for(int i=0;i<6;i++)
                for(int j=0;j<6;j++)if(i!=j){
                    using var d=new TideDuel(loadouts[i],loadouts[j]);
                    d.Advance(32);
                    Check(d.Finished && d.EndTime<=32,"Full growth");
                    int points=d.Draw?1:d.Victory?2:0;
                    score[i]+=points;score[j]+=2-points;
                    total++;
                }
        }
        return total+" mirrored full-growth duels (half-points of 320) "+string.Join(",",score);
    }
    public static string Run(){
        Snapshots();
        string report=Footwork();
        UnityEngine.Debug.Log("ArenaCheck "+report);
        if(Array.IndexOf(Environment.GetCommandLineArgs(),"-fullArena")<0)return "PASS quick";
        report+="\n"+Mirrored();
        UnityEngine.Debug.Log("ArenaCheck "+report);
        Check(TideArts.Nature(new Genome{lift=16})==Mark.Nimble &&
              TideArts.Nature(new Genome{shell=16})==Mark.Armoured &&
              TideArts.Nature(new Genome{pulse=16})==Mark.Radiant,"Organ tags");
        var x=new Genome{seed=99,lift=61,shell=57,pulse=68,memory=63};
        x.Express();
        var y=new Genome{seed=42,lift=32,shell=35,pulse=40};
        y.Express();
        var seen=new HashSet<int>();
        var outcomes=new HashSet<string>();
        int touches=0;
        int[] misses=new int[8];
        var prepare=typeof(TideDuel).GetMethod("Prepare",BindingFlags.Static|BindingFlags.NonPublic);
        for(int v=0;v<64;v++){
            if(v%8==0)UnityEngine.Debug.Log("ArenaCheck variants "+v);
            for(int f=0;f<8;f++)
                for(int s=0;s<3;s++)x.Focus(f,s,(v>>(2*s))&3);
            var bytes=x.Pack();
            Check(bytes.Length<=2000 && Genome.TryRead(bytes,out _),"Budget");
            Genome.TryRead(bytes,out var restored);
            foreach(var id in TideArts.Learn(restored)){
                Check(id/48==v && seen.Add(id),"Recipe encoding");
                bool contact=false;
                string signature="";
                for(int scene=0;scene<3;scene++){
                    using var d=new TideDuel(restored,y);
                    var a=d.units[0];var b=d.units[1];
                    float gap=scene==0?.62f:scene==1?.46f:1.14f;
                    a.pos=new V(-gap,0,0);b.pos=new V(gap,0,scene==2?.57f:0);
                    if(scene==1){b.vel=V.Zero;b.guard=1.6f;}
                    if(scene==2){b.vel=new V(-.6f,0,.52f);a.vel=new V(.25f,0,-.7f);}
                    b.attack=10;b.defence=10;a.energy=scene==1?1:.7f;
                    prepare.Invoke(null,new object[]{a,b,id});
                    int hash=17;
                    for(int i=1;i<=96;i++){
                        d.Advance(i/60f);
                        Check(float.IsFinite(a.pos.LengthSquared()+b.pos.LengthSquared()+d.sparks[0].pos.LengthSquared()),"Non-finite "+id);
                        if(i%4==0)hash=HashCode.Combine(hash,a.pos,b.pos,a.vel,b.vel,b.mute,b.mark,d.sparks[0].pos);
                    }
                    Check(a.shots>0 && a.ready[TideArts.Family(id)]>0,"No release "+id);
                    if(d.events.Exists(e=>e.skill==id && e.side==0))contact=true;
                    signature+=":"+hash+"|"+a.energy+"|"+b.hp+"|"+b.chill+"|"+a.momentum+"|"+b.fracture;
                }
                if(contact)touches++;else misses[TideArts.Family(id)]++;
                outcomes.Add(signature);
            }
        }
        Check(seen.Count==3072,"Combinations");
        Check(outcomes.Count>=2048 && touches==seen.Count,"Effective skill diversity "+touches+" "+outcomes.Count+" misses "+string.Join(",",misses));
        Check(TideArts.Counter(Tone.Stone,Mark.Guard)>0 && TideArts.Counter(Tone.Stone,Mark.Nimble)<0 &&
              TideArts.Counter(Tone.Stone,Mark.Guard|Mark.Nimble)==0,"Modifiers");
        return report+"\nMisses by form "+string.Join(",",misses)+". Physics PASS. Recipes built, restored, released: "+seen.Count+" / contact in any of 3 setups: "+touches+" / observed outcome fingerprints: "+outcomes.Count;
    }
}
