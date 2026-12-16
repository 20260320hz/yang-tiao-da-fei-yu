using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace Luma {
    public sealed partial class FirstLight {
        // Show friendliness even if the two bodies have exactly the same colour.
        // Teal star always points to the owner's companion. Units, not the
        // camera, own the markers, so the orbiting replay works from all sides.
        sealed class Cheers {
            public readonly Transform root,badge,orbit;
            public readonly Transform[] ink=new Transform[5],emblems=new Transform[11];
            public Cheers(Transform actor){
                root=actor.Find("Signs/Stagecraft");
                badge=root.Find("Badge");orbit=root.Find("Orbit");
                for(int i=0;i<ink.Length;i++)ink[i]=root.Find("Echo"+i);
                for(int i=0;i<emblems.Length;i++)emblems[i]=root.Find("Motif"+i);
            }
            public int kind;
            public float when,amplitude;
            public V point;
            public void Reset(LifePlan plan){
                kind=(int)plan.frame;when=-10;
                foreach(var trail in ink)Show(trail,false);
                foreach(var symbol in emblems)Show(symbol,false);
            }
        }
        readonly Cheers[] supporters=new Cheers[2];
        readonly Transform[] stands=new Transform[6],showers=new Transform[3];
        float cheerAt;
        int hero;
        void BindFestival(){
            for(int j=0;j<2;j++)supporters[j]=new Cheers(runners[j]);
            var gallery=forum.Find("Audience");
            for(int j=0;j<stands.Length;j++)stands[j]=gallery.Find("Choir"+j);
            for(int j=0;j<showers.Length;j++)showers[j]=gallery.Find("Festival"+j);
        }
        void FreshCrowd(){
            cheerAt=-5;hero=0;
            for(int i=0;i<2;i++)supporters[i].Reset(duel.units[i].plan);
        }
        void CheersHit(TideDuel.Blow hit){
            if(!hit.blocked && hit.damage>=13 || hit.charged || duel.Finished){
                cheerAt=hit.when;
                hero=hit.blocked?1-hit.side:hit.side;
            }
            if(hit.blocked || !hit.ram && !hit.charged && hit.remaining>0 && hit.damage<20)return;
            var fan=supporters[hit.side];
            if(!hit.charged && hit.remaining>0 && hit.when-fan.when<2.16f)return;
            fan.when=hit.when;
            fan.amplitude=hit.remaining<=0?1.94f:hit.charged?1.49f:1;
            fan.point=ToScene(hit.point)+V.up*Chest;
        }
        void Crowd(float now){
            float age=now-cheerAt;
            for(int j=0;j<stands.Length;j++){
                float lag=.045f*j;
                float cheer=Max(0,Sin((age-lag)*14))*Bell(age,lag,lag+1.22f);
                float hop=cheer*(hero==j%2?.29f:.153f);
                var row=stands[j];
                row.localPosition=V.up*(hop+.022f*Max(0,Sin(now*6.8f+j)));
                row.localRotation=Quaternion.Euler(0,Sin(j*1.31f+now*3)*(.38f+.49f*cheer),0);
            }
            for(int j=0;j<showers.Length;j++){
                float t=now-duel.EndTime-.075f*j;
                var wave=showers[j];
                Show(wave,duel.Finished && t>=0);
                if(!wave.gameObject.activeSelf)continue;
                wave.localRotation=Quaternion.Euler(0,120*j+t*13,0);
                wave.localPosition=V.up*(.133f+3.22f*t-3.81f*t*t);
                float r=1.94f+1.21f*SmoothStep(0,1,t);
                wave.localScale=new V(r,1+1.64f*t,r);
            }
        }
        void Flair(int index,TideDuel.Swimmer model,float t){
            var fan=supporters[index];
            var p=ToScene(model.pos);
            var face=ToScene(model.face);face.y=0;
            if(face.sqrMagnitude<.01f)face=V.forward;
            var q=Quaternion.LookRotation(face,V.up);
            var lead=ToScene(model.heading);lead.y=0;
            if(lead.sqrMagnitude<.001f)lead=face;
            var attack=Quaternion.LookRotation(lead,V.up);
            var mark=fan.orbit;
            Show(mark,model.hp>0);
            mark.localPosition=new V(p.x,.017f,p.z);
            mark.localRotation=Quaternion.Euler(0,(index==0?1:-1)*t*38,0);
            float reserve=Clamp01(model.resonating/.53f);
            mark.localScale=V.one*(.94f*model.Width+.11f*Clamp01(model.guard*4)+.04f*Sin(t*4)+.43f*Sin(PI*reserve));
            if(reserve>0)mark.localPosition+=V.up*(.55f*reserve);
            if(model.spring>0){
                mark.localPosition+=V.up*(.084f+.034f*Sin(12*t));
                mark.localScale*=1.14f+.073f*Sin(12*t);
            }
            var icon=fan.badge;
            Show(icon,model.hp>0 && !duel.Finished && index==0);
            if(icon.gameObject.activeSelf){
                float high=model.plan.frame switch{
                    FrameKind.Chorus=>1.12f,FrameKind.Bloom=>1.057f,FrameKind.Crescent=>1.05f,
                    FrameKind.Reef=>1.19f,FrameKind.Bell=>1.06f, FrameKind.Bud=>.746f,_=>.914f
                };
                icon.localPosition=p+V.up*(high+.038f*Sin(t*4));
                var view=icon.position-Head().position;
                if(view.sqrMagnitude>.001f)icon.rotation=Quaternion.LookRotation(view)*Quaternion.Euler(0,0,t*26);
                icon.localScale=V.one*(.85f+.09f*Sin(t*7));
            }
            float after=t-signs[index].at;
            bool cast=after>=0 && after<.34f && !signs[index].last.blocked;
            bool stride=model.dash>0 || model.dodge>0;
            for(int j=0;j<fan.ink.Length;j++){
                var echo=fan.ink[j];
                float tick=after-j*.023f;
                bool displayed=cast?tick>=0 && tick<.218f:stride && j<3 && !duel.Finished;
                Show(echo,displayed);
                if(!displayed)continue;
                float side=(j%2==0?1:-1);
                if(cast){
                    float phase=Clamp01(tick/.218f);
                    V pos=ToScene(signs[index].last.point)+V.up*Chest;
                    var angle=attack*Quaternion.Euler(-11,j*74,31+19*j);
                    echo.localPosition=pos+angle*V.right*(.13f+phase*.54f);
                    echo.localScale=V.one*Sin(PI*phase)*.91f;
                    echo.localRotation=angle;
                }else{
                    echo.localPosition=p+V.up*(.27f+.055f*j)+q*new V(.19f*side,0,-.41f-.08f*j);
                    echo.localRotation=q*Quaternion.Euler(0,90,0);
                    echo.localScale=new V(1.14f,.66f,.6f);
                }
            }
            var crest=fan.emblems[fan.kind];
            float pulse=t-fan.when;
            float fraction=Clamp01(pulse/.563f);
            Show(crest,pulse>=0 && fraction<1);
            if(!crest.gameObject.activeSelf)return;
            float radius=fan.amplitude*(.42f+.73f*Sin(fraction*PI*.58f));
            crest.localPosition=fan.point+V.up*(.055f+.33f*Sin(PI*fraction));
            crest.localRotation=Quaternion.Euler(29+fraction*41,(index==0?1:-1)*19,(index==0?1:-1)*69*fraction);
            crest.localScale=V.one*radius*SmoothStep(0,1,Clamp01(fraction*10))*SmoothStep(0,1,Clamp01((1-fraction)*5));
        }
    }
}
