using System;
using UnityEngine;

namespace Luma {
    // Session memories belong to the individual, never the opponent or a replay.
    public sealed class Chronicle {
        public int wins,losses,draws,pats,streak,encores,clutches,lastRoll,rolls,flight,guard,turnarounds;
        public int tickets=2;
        public int played=>wins+losses+draws;
        public int fuel=>Math.Max(0,1+played-rolls);
        public int nature(Genome g){
            if(pats>=3+losses)return 1;
            if(streak>=2)return 2;
            if(encores>=3 || wins>=3)return 3;
            if(guard>4 && guard>flight)return 4;
            if(played>0 && wins>=losses)return 5;
            return (int)(LifePlan.Fold(g.seed^167u)%6);
        }
        public int title(Genome g){
            if(streak>=3)return 0;
            if(streak>=2)return 4;
            if(streak==1)return 6;
            if(clutches>0)return 1;
            if(wins>0 && g.Age==0)return 2;
            if(g.Ash)return 3;
            if(g.RelicCount>=3)return 5;
            if(g.anomaly>0)return 7;
            if(turnarounds>0)return 8;
            if(pats>=3)return 9;
            if(encores>=3)return 10;
            if(draws>0 && wins==0)return 11;
            return wins>0?12:13;
        }
        public void Finish(TideDuel d,Genome g){
            var a=d.units[0];
            tickets++;guard+=a.blocks;flight+=a.anatomy.launches;
            if(d.Draw){draws++;streak=0;}
            else if(d.Victory){
                if(streak>0)turnarounds++;
                if(a.hp*9<=a.maximum)clutches++;
                wins++;streak=0;
            }else{losses++;streak++;}
        }
        public bool Roll(Genome g){
            if(g.origin==0)return false;
            if(g.anomaly>0){g.anomaly=0;return true;}
            if(fuel<=0)return false;
            uint key=LifePlan.Fold((uint)(g.origin^(g.origin>>32))^g.seed^
                (uint)(rolls*733+g.relics*881+played*29+g.Age*53+pats*7));
            int variant=1+(int)(key%5);
            if(lastRoll==variant)variant=1+(variant+(int)(key>>12)%4)%5;
            g.anomaly=(byte)variant;lastRoll=variant;rolls++;return true;
        }
        public static int Prize(Genome g){
            var p=new LifePlan(g);
            if(p.frame==FrameKind.Bud || p.frame==FrameKind.Ember)
                return g.Dominant==2?5:g.Dominant==3?9:7;
            return (int)p.frame;
        }
        public static bool Fuse(Genome g,int id){
            if(g.origin==0 || id<1 || id>9 || g.primary==id)return false;
            g.relics|=(ushort)(1<<(id-1));g.primary=(byte)id;return true;
        }
    }
}
