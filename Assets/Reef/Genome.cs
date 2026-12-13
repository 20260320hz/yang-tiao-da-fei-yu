using System;
using System.IO;

namespace Luma
{
    // Published rule 1: traits (lift, shell, pulse) are percentages, not flags.
    [Serializable]
    public sealed class Genome
    {
        public uint seed;
        public int lift, shell, pulse, hp, power, speed, skill, style, color;
        public int Dominant => shell > lift && shell >= pulse ? 2 : pulse > lift ? 3 : 1;
        public void Express()
        {
            hp = 92 + shell;
            power = 14 + pulse / 5;
            speed = 100 + lift;
            skill = shell >= pulse && shell > 0 ? 1 : pulse > 0 ? 2 : 0;
            style = Dominant == 2 ? 1 : Dominant == 3 ? 2 : 0;
            color = Dominant == 2 ? 1 : Dominant == 3 ? 0 : 2;
        }
        // Same sampler for every source. A favoured trait, plus one small mutation.
        public void Adopt(int[] weights, Random random)
        {
            int[] genes = {lift,shell,pulse};
            int roll = random.Next(weights[0]+weights[1]+weights[2]);
            int chosen = roll < weights[0] ? 0 : roll < weights[0]+weights[1] ? 1 : 2;
            genes[chosen] += 25 + random.Next(9);
            genes[random.Next(3)] += 4;
            lift=Math.Min(100,genes[0]); shell=Math.Min(100,genes[1]); pulse=Math.Min(100,genes[2]);
            Express();
        }
        static uint Checksum(byte[] b)
        {
            uint crc=uint.MaxValue;
            for(int i=0;i<28;i++) {
                crc ^= b[i];
                for(int j=0;j<8;j++) crc = (crc>>1) ^ ((crc&1)!=0 ? 0xedb88320u : 0);
            }
            return ~crc;
        }
        public byte[] Pack()
        {
            using var ms = new MemoryStream(new byte[32]);
            using var w = new BinaryWriter(ms);
            w.Write((byte)80); w.Write((byte)84); w.Write((byte)1); w.Write((byte)1);
            w.Write(seed);
            int id=0;
            checked {
                foreach(int v in new[]{lift,shell,pulse}) {
                    id++;
                    if(v!=0) { w.Write((byte)id); w.Write((byte)v); }
                }
                ms.Position=16;
                w.Write((ushort)hp); w.Write((ushort)power); w.Write((ushort)speed);
                w.Write((byte)1); w.Write((byte)(shell>0?1:0)); w.Write((byte)(pulse>0?1:0));
                w.Write((byte)skill); w.Write((byte)style); w.Write((byte)color);
            }
            w.Write(Checksum(ms.ToArray()));
            var b=ms.ToArray();
            if(!TryRead(b,out _)) throw new InvalidDataException("Invalid Reef specimen");
            return b;
        }
        public static bool TryRead(byte[] b,out Genome specimen)
        {
            specimen=null;
            if(b==null || b.Length!=32 || b[0]!=80 || b[1]!=84 || b[2]!=1 || b[3]!=1) return false;
            using var r=new BinaryReader(new MemoryStream(b));
            r.BaseStream.Position=28;
            if(r.ReadUInt32()!=Checksum(b)) return false;
            r.BaseStream.Position=4;
            var g=new Genome { seed=r.ReadUInt32() };
            int last=0; var v=new int[4];
            for(int i=8;i<16;i+=2) {
                int code=b[i], strength=b[i+1];
                if(code==0 && strength==0){last=4;continue;}
                if(code<=last || code>3 || strength==0 || strength>100) return false;
                v[code]=strength;last=code;
            }
            g.lift=v[1];g.shell=v[2];g.pulse=v[3];
            r.BaseStream.Position=16;
            g.hp=r.ReadUInt16();g.power=r.ReadUInt16();g.speed=r.ReadUInt16();
            g.skill=b[25];g.style=b[26];g.color=b[27];
            if(g.hp<1 || g.hp>10000 || g.power>1000 || g.speed<1 || g.speed>1000 ||
                b[22]!=1 || b[23]>1 || b[24]>1 || g.skill>2 || g.style>2 || g.color>2 ||
                (g.shell==0 && (b[23]!=0 || g.skill==1)) ||
                (g.pulse==0 && (b[24]!=0 || g.skill==2))) return false;
            // v1 art derives gear from expressed traits. Reject noncanonical gear.
            if((b[23]==1)!=(g.shell>0) || (b[24]==1)!=(g.pulse>0)) return false;
            specimen=g;
            return true;
        }
    }
}
