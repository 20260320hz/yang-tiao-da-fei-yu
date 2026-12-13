using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
namespace Luma {
    public sealed partial class FirstLight {
        // These cues describe intent and already confirmed contacts only. Combat
        // resolution stays entirely in the existing fixed-step simulation.
        sealed class Signs {
            public readonly Transform drive,sweep,ward,shards,rill;
            public float at=-2;
            public TideDuel.Blow last;
            public Signs(Transform root){
                drive=root.Find("Drive");sweep=root.Find("Sweep");ward=root.Find("Ward");
                shards=root.Find("Splinters");rill=root.Find("Rill");
            }
        }
        readonly Signs[] signs=new Signs[2];
        void ShowIntent(int who,TideDuel.Swimmer u,float clock){
            var fx=signs[who];
            V p=ToScene(u.pos);
            V flat=ToScene(u.heading);flat.y=0;
            bool wind=u.wind>0 && u.prep>0 && flat.sqrMagnitude>.0001f && !duel.Finished;
            bool rush=wind && u.kind==Form.Rush,fan=wind && u.kind==Form.Fan;
            Show(fx.drive,rush);Show(fx.sweep,fan);
            if(rush || fan){
                float t=Clamp01(1-u.wind/u.prep);
                V dir=flat.normalized;
                var mark=rush?fx.drive:fx.sweep;
                mark.localPosition=new V(p.x,.015f,p.z);
                mark.localRotation=Quaternion.LookRotation(dir,V.up);
                float dot=V.Dot(dir,mark.localPosition);
                float limit=Max(.01f,-dot+Sqrt(Max(0,dot*dot+3.72f-p.x*p.x-p.z*p.z)));
                float length=Min(limit,rush?1.41f:Min(1.12f,StrokeRecipe.For(u.choice).reach));
                float fraction=.68f+.32f*t;
                float radius=length*fraction;
                mark.localScale=new V(rush?.79f+.2f*Sin(PI*t):radius,1,radius);
            }
            bool guarding=u.guard>0 && u.hp>0 && !duel.Finished;
            Show(fx.ward,guarding);
            if(guarding){
                V dir=ToScene(u.face);
                fx.ward.localPosition=p+dir*.46f+V.up*u.Height;
                fx.ward.localRotation=Quaternion.LookRotation(dir,V.up)*Quaternion.Euler(0,0,clock*106);
                fx.ward.localScale=V.one*(.76f+.18f*Sin(clock*17))*Min(1,u.guard*9);
            }
            var hit=fx.last;
            float age=clock-fx.at;
            bool strike=age>=0 && age<.36f && (hit.ram || hit.charged || hit.blocked);
            Show(fx.shards,strike);Show(fx.rill,strike && !hit.blocked);
            if(!strike)return;
            float t1=age/.36f;
            float reach=(hit.charged?1.58f:hit.blocked?.85f:1.28f)*(1-Pow(1-t1,3));
            var contact=ToScene(hit.point)+V.up*Chest;
            fx.shards.localPosition=contact+V.up*(.36f*t1-.48f*t1*t1);
            fx.shards.localRotation=Quaternion.Euler(0,(who*2-1)*81*t1,0);
            fx.shards.localScale=V.one*Max(.001f,reach*Clamp01(5*(1-t1)));
            fx.rill.localPosition=new V(contact.x,.025f,contact.z);
            fx.rill.localRotation=Quaternion.Euler(0,17*t1,0);
            fx.rill.localScale=V.one*(.086f+reach*.64f)*Clamp01(10*(1-t1));
        }
    }
}
