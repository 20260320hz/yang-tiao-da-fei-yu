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
        int[] releases=new int[8],hits=new int[8];
        int closeWins=0, total=0, landed=0;
        int ticks=0,steps=0,evaded=0,guards=0,atRail=0,struck=0;
        float span=0,peak=0;int airborne=0,timeouts=0;
        for(int n=0;n<72;n++){
            var a=new Genome{seed=(uint)rng.Next(),length=(byte)rng.Next(256),width=(byte)rng.Next(256)};
            var b=new Genome{seed=(uint)rng.Next(),length=(byte)rng.Next(256),width=(byte)rng.Next(256)};
            for(int j=0;j<6;j++){
                a.Inherit(n%6,null,rng);b.Inherit(rng.Next(6),null,rng);
            }
            using var d=new TideDuel(a,b);
            int melee=0,casts=0;
            int[] previousShots={0,0};
            while(!d.Finished){
                d.Advance((d.Frames+1.01f)/60);
                ticks++;
                for(int k=0;k<2;k++){
                    var u=d.units[k];
                    if(u.shots>previousShots[k]){
                        releases[TideArts.Family(u.last)]++;casts++;
                        if(TideArts.Shape(u.last)==Form.Rush || TideArts.Shape(u.last)==Form.Fan)melee++;
                        previousShots[k]=u.shots;
                    }
                    Check(u.stamina>=0 && u.stamina<=100,"Stamina out of bounds");
                    var aBody=u.anatomy;
                    Check(float.IsFinite(u.pos.LengthSquared()) && u.pos.Y>-.14f && Math.Abs(u.face.Y)<.005f,"Ground or posture "+u.pos+" "+u.face);
                    float rim=new V(u.pos.X,0,u.pos.Z).Length();
                    Check(rim<CurrentPhysics.RingRadius,"Outside ring");
                    if(rim>1.59f)atRail++;
                    peak=Math.Max(peak,u.pos.Y);
                    if(aBody.loaded==0)airborne++;
                    foreach(var part in aBody.parts){
                        Check(float.IsFinite(part.position.sqrMagnitude) && part.position.y>-.04f,"Part penetration "+part.kind+" "+part.position);
                        if(!part.Support)continue;
                        var p=part.position;
                        span=Math.Max(span,V.Distance(u.pos,new V(p.x,p.y,p.z)));
                    }
                }
            }
            if(melee*2>casts)closeWins++;
            total+=casts;
            foreach(var hit in d.events){hits[TideArts.Family(hit.skill)]++;landed++;}
            if(d.EndTime>=32)timeouts++;
            foreach(var u in d.units){
                steps+=u.anatomy.steps;guards+=u.blocks;evaded+=u.evades;struck+=u.ramCount;
            }
        }
        int close=releases[1]+releases[2], impacts=hits[1]+hits[2];
        UnityEngine.Debug.Log($"ArenaCheck mix melee {close}/{total}, landed {impacts}/{landed}, majority {closeWins}/72, casts [{string.Join(",",releases)}], hits [{string.Join(",",hits)}]");
        Check(close*3>=total*2 && impacts*2>landed && closeWins>=54 && total>close && timeouts<4,"Melee balance");
        Check(atRail>0 && guards>0 && evaded>0 && struck>0 && peak<1.6f && airborne>0 && airborne<ticks && span<.65f,"Ground behaviours "+peak+" "+airborne+" "+span);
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
        int touches=0,closeOnly=0;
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
                // A retreat during windup can put a charge out of reach. Include a close brace and an approaching target.
                bool rush=StrokeRecipe.For(id).channel==Channel.Body;
                for(int scene=0;scene<(rush?5:3);scene++){
                    using var d=new TideDuel(restored,y);
                    var a=d.units[0];var b=d.units[1];
                    float gap=scene==0?.62f:scene==1?.46f:scene==3?.37f:scene==4?.59f:1.14f;
                    a.pos=new V(-gap,0,0);b.pos=new V(gap,0,scene==2?.57f:0);
                    if(scene==1 || scene==3){b.vel=V.Zero;b.guard=1.6f;}
                    if(scene==2){b.vel=new V(-.6f,0,.52f);a.vel=new V(.25f,0,-.7f);}
                    if(scene==4){b.vel=new V(-1.55f,0,0);a.vel=new V(1.25f,0,0);}
                    b.attack=10;b.defence=10;a.energy=scene==1?1:.7f;
                    prepare.Invoke(null,new object[]{a,b,id});
                    int hash=17;
                    for(int i=1;i<=96;i++){
                        d.Advance(i/60f);
                        Check(float.IsFinite(a.pos.LengthSquared()+b.pos.LengthSquared()+d.sparks[0].pos.LengthSquared()),"Non-finite "+id);
                        if(i%4==0)hash=HashCode.Combine(hash,a.pos,b.pos,a.vel,b.vel,b.mute,b.mark,d.sparks[0].pos);
                    }
                    Check(a.shots>0 && a.ready[TideArts.Family(id)]>0,"No release "+id);
                    if(d.events.Exists(e=>e.skill==id && e.side==0)){
                        if(scene>=3 && !contact)closeOnly++;
                        contact=true;
                    }
                    signature+=":"+hash+"|"+a.energy+"|"+b.hp+"|"+b.chill+"|"+a.momentum+"|"+b.fracture;
                }
                if(contact)touches++;else {misses[TideArts.Family(id)]++;UnityEngine.Debug.Log($"ArenaCheck no contact {id} {TideArts.Cast(id)}");}
                outcomes.Add(signature);
            }
        }
        Check(seen.Count==3072,"Combinations");
        Check(outcomes.Count>=2048 && touches==seen.Count,"Effective skill diversity "+touches+" "+outcomes.Count+" misses "+string.Join(",",misses));
        Check(TideArts.Counter(Tone.Stone,Mark.Guard)>0 && TideArts.Counter(Tone.Stone,Mark.Nimble)<0 &&
              TideArts.Counter(Tone.Stone,Mark.Guard|Mark.Nimble)==0,"Modifiers");
        return report+"\nMisses by form "+string.Join(",",misses)+". Physics PASS. Recipes built, restored, released: "+seen.Count+" / contact (3 setups, 5 for charges): "+touches+" / only in added setups: "+closeOnly+" / observed outcome fingerprints: "+outcomes.Count;
    }
}
