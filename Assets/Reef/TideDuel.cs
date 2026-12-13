using System;
using System.Collections.Generic;

namespace Luma
{
    // Discrete-event duel. Playback never changes the combat result.
    public sealed class TideDuel
    {
        public struct Blow {
            public int side, damage, remaining;
            public bool charged, blocked;
            public float when;
        }
        public readonly List<Blow> events=new List<Blow>();
        public bool Victory => events[events.Count-1].side==0;
        public TideDuel(Genome a,Genome b){
            Genome[] g={a,b};
            int[] hp={a.hp,b.hp},count={0,0};
            double[] turn={100d/a.speed,100d/b.speed};
            float hit=.98f;
            while(hp[0]>0 && hp[1]>0){
                int s=turn[0]<=turn[1]?0:1;
                int other=1-s;
                bool charge=++count[s]%3==0;
                bool guard=g[other].shell>=20 && count[s]%3==1;
                int damage=g[s].power+(charge?13+g[s].pulse/6:0);
                if(guard)damage=Math.Max(3,damage-6-g[other].shell/9);
                hp[other]=Math.Max(0,hp[other]-damage);
                events.Add(new Blow{side=s,remaining=hp[other],damage=damage,charged=charge,blocked=guard,when=hit});
                turn[s]+=100d/g[s].speed;
                hit+=charge?1.13f:.83f;
            }
        }
    }
}
