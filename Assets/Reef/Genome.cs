using System;
using System.IO;

namespace Luma
{
    // Published rule 1: traits (lift, shell, pulse) are percentages, not flags.
    [Serializable]
    public sealed class Genome
    {
        public uint seed;
        // P3 adds the egg identity and six habitat memories. No mesh data is sent.
        // Optional P4 tail. Preserve the P3 wire format for untouched eggs.
        public const int EvolvedSize=67;
        public ushort relics;
        public byte primary,anomaly,pacts;
        public bool Pact(int index)=>(pacts&(1<<index))!=0;
        public int Deals {
            get{int n=0;for(int i=pacts;i>0;i>>=1)n+=i&1;return n;}
        }
        public int Combo=>Pact(0) && Pact(1)?1:Pact(2) && Pact(5)?2:Pact(3) && Pact(4)?3:0;
        public bool HasRelic(int id)=>id>=1 && id<=9 && (relics&(1<<(id-1)))!=0;
        public int RelicCount {
            get{int n=0;for(int i=relics;i>0;i>>=1)n+=i&1;return n;}
        }
        [NonSerialized] public readonly Chronicle life=new Chronicle();
        public const int SnapshotSize=63, PreviousSize=48, Limit=2000;
        public ulong origin;
        // 0 current, 1..6 an earlier stage, 7 the voluntary "stardust" form.
        public byte keepsake;
        public bool Ash=>keepsake==7;
        public int VisibleAge=>keepsake==0 || Ash?Age:keepsake-1;
        public readonly byte[] seasons=new byte[6];
        public int Age {
            get{int n=0;while(n<seasons.Length && seasons[n]!=0)n++;return n;}
        }
        public void Remember(int place,int action,int strength){
            if((uint)place>=3 || (uint)action>=3 || (uint)strength>3 || Age>=6)
                throw new ArgumentOutOfRangeException();
            seasons[Age]=(byte)(1+3*place+action+16*strength);
        }
        public static bool Supported(long size)=>size==32 || size==PreviousSize || size==SnapshotSize || size==EvolvedSize;
        public int memory, imprint=-1, gifts;
        // One learned six-bit variant per delivery form, stored plus one (zero=innate).
        public readonly byte[] techniques=new byte[8];
        public int Variant(int f)=>techniques[f]>0?techniques[f]-1:(int)(Allele(120+f)*64)&63;
        public void Focus(int f,int locus,int option){
            if((uint)f>=8 || (uint)locus>=3 || (uint)option>=4)throw new ArgumentOutOfRangeException();
            int shift=locus*2;
            techniques[f]=(byte)(1+((Variant(f)&~(3<<shift))|(option<<shift)));
        }
        public byte length=128,width=128,fin=128,eye=128,tail=128,arch=128;
        public int Mass=>lift+shell+pulse;
        public float Bend=>(arch-128)/128f;
        public float Aspect=>(length-width)/255f;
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
        // Existing 32-byte specimens still express the same base stats. Modular
        // traits, silhouette variation and temperament are reconstructed, not rolled on load.
        public int Trait(int n)=>n==0?lift:n==1?shell:pulse;
        public float Allele(int locus){
            unchecked{
                uint x=seed+(uint)(locus+1)*0x9e3779b9u;
                x=(x^(x>>16))*0x7feb352du;
                x=(x^(x>>15))*0x846ca68bu;
                return ((x^(x>>16))&65535)/65535f;
            }
        }
        public int Organs => (lift>=16?1:0) | (shell>=16?2:0) | (pulse>=16?4:0);
        public bool Has(int mask)=>(Organs&mask)==mask;
        public float Boldness=>.18f+.49f*Allele(1)+.002f*shell-.0013f*pulse;
        public float Agility=>1.18f+.010f*lift-.002f*shell+.14f*Allele(2)+.25f*Aspect;
        public float Range=>1.16f+.012f*pulse+.27f*(1-Boldness);
        public float Radius=>.235f+.00057f*shell+.021f*Allele(3)-.034f*Aspect;
        public int Pattern=>Organs==0 ? Dominant-1 : Organs==1?0:Organs==2?1:Organs==4?2:
            Organs==3?3:Organs==5?4:Organs==6?5:6;

        // Pure, paired and opponent-derived samples all pass through the same sampler.
        public static readonly int[][] Recipes={
            new[]{9,1,1},new[]{1,9,1},new[]{1,1,9},
            new[]{6,6,1},new[]{6,1,6},new[]{1,6,6}
        };
        public void Inherit(int recipe,Genome donor,Random random){
            if(recipe<0 || recipe>6 || (recipe==6 && donor==null))throw new ArgumentException("sample");
            int[] w=recipe<6?Recipes[recipe]:new[]{donor.lift+1,donor.shell+1,donor.pulse+1};
            Adopt(w,random);
            imprint=TideArts.Imprint(this,recipe,donor);
        }
        public void Adopt(int[] weights, Random random)
        {
            if(weights==null || weights.Length!=3 || Array.Exists(weights,x=>x<0 || x>1000))
                throw new ArgumentException("weights");
            int[] genes={lift,shell,pulse};
            if(Array.TrueForAll(genes,g=>g==100))return;
            int Draw(int except){
                int total=0;
                var chances=new int[3];
                for(int i=0;i<3;i++){
                    if(i==except || genes[i]>=100)continue;
                    // A nearly saturated channel cedes part of its weight to new growth.
                    chances[i]=Math.Max(1,weights[i]*Math.Min(35,100-genes[i]));
                    total+=chances[i];
                }
                if(total==0)return -1;
                int roll=random.Next(total);
                for(int i=0;i<3;i++)if((roll-=chances[i])<0)return i;
                return -1;
            }
            int main=Draw(-1), minor=Draw(main);
            bool pair=minor>=0 && weights[minor]>=3 && weights[minor]*3>=weights[main];
            int share=minor<0?0:pair?random.Next(12,18):random.Next(3,8);
            int budget=random.Next(33,39);
            int Add(int locus,int value){
                if(locus<0)return value;
                int gain=Math.Min(value,100-genes[locus]);genes[locus]+=gain;
                return value-gain;
            }
            int overflow=Add(main,budget-share)+Add(minor,share);
            while(overflow>0){
                int next=Draw(-1);
                if(next<0)break;
                overflow=Add(next,overflow);
            }
            lift=genes[0];shell=genes[1];pulse=genes[2];Express();
        }
        static uint Checksum(byte[] b)
        {
            uint crc=uint.MaxValue;
            for(int i=0;i<b.Length-4;i++) {
                crc ^= b[i];
                for(int j=0;j<8;j++) crc = (crc>>1) ^ ((crc&1)!=0 ? 0xedb88320u : 0);
            }
            return ~crc;
        }
        public byte[] Pack()
        {
            bool evolved=pacts!=0 || relics!=0 || primary!=0 || anomaly!=0;
            int size=evolved?EvolvedSize:SnapshotSize;
            byte protocol=(byte)(evolved?4:3);
            using var ms = new MemoryStream(new byte[size]);
            using var w = new BinaryWriter(ms);
            w.Write((byte)80); w.Write((byte)84); w.Write(protocol); w.Write(protocol);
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
            if((memory&~63)!=0 || (gifts&~63)!=0)throw new InvalidDataException("Unexpected trait");
            w.Write((byte)memory);w.Write((byte)gifts);
            w.Write(length);w.Write(width);w.Write(fin);w.Write(eye);w.Write(tail);w.Write(arch);
            w.Write(techniques);
            w.Write(origin);w.Write(seasons);w.Write(keepsake);
            if(evolved){if(relics>511 || pacts>63 || Deals>3)throw new InvalidDataException("Unknown trade");
                w.Write((ushort)(relics|(pacts<<9)));w.Write(primary);w.Write(anomaly);}
            ms.Position=size-4;
            w.Write(Checksum(ms.ToArray()));
            var b=ms.ToArray();
            if(!TryRead(b,out _)) throw new InvalidDataException("Invalid Reef specimen");
            return b;
        }
        public static bool TryRead(byte[] b,out Genome specimen)
        {
            specimen=null;
            if(b==null || b.Length>Limit || !Supported(b.Length))return false;
            int version=b.Length==32?1:b.Length==PreviousSize?2:b.Length==SnapshotSize?3:4;
            if(b[0]!=80 || b[1]!=84 || b[2]!=version || b[3]!=version)return false;
            using var r=new BinaryReader(new MemoryStream(b));
            r.BaseStream.Position=b.Length-4;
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
            if(version>=2){
                if(b[28]>63 || b[29]>63)return false;
                g.memory=b[28];g.gifts=b[29];
                g.length=b[30];g.width=b[31];g.fin=b[32];g.eye=b[33];g.tail=b[34];g.arch=b[35];
                for(int n=0;n<8;n++){if(b[n+36]>64)return false;g.techniques[n]=b[n+36];}
                int vitality=g.hp,strength=g.power,pace=g.speed,mode=g.skill,visual=g.style,tint=g.color;
                g.Express();
                if(vitality!=g.hp || strength!=g.power || pace!=g.speed || mode!=g.skill || visual!=g.style || tint!=g.color)return false;
            }
            if(version>=3){
                r.BaseStream.Position=44;
                g.origin=r.ReadUInt64();
                bool ended=false;
                for(int n=0;n<g.seasons.Length;n++){
                    byte mark=r.ReadByte();
                    if(mark==0){ended=true;continue;}
                    if(ended || mark>=64 || (mark&15)<1 || (mark&15)>9)return false;
                    g.seasons[n]=mark;
                }
                g.keepsake=r.ReadByte();
                if(g.keepsake>7 || (g.Ash?g.Age<6:g.keepsake>g.Age))return false;
            }
            if(version==4){
                int flags=r.ReadUInt16();g.relics=(ushort)(flags&511);g.pacts=(byte)(flags>>9);g.primary=r.ReadByte();g.anomaly=r.ReadByte();
                if(g.origin==0 || g.pacts>63 || g.Deals>3 || g.anomaly>5 ||
                    (g.relics==0 ? g.primary!=0 || (g.anomaly==0 && g.pacts==0) : !g.HasRelic(g.primary)))return false;
            }
            specimen=g;
            return true;
        }
    }
}
