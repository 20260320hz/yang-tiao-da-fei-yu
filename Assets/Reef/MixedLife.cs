using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using Actor=Luma.TideDuel.Swimmer;

namespace Luma {
    public sealed partial class FirstLight {
        sealed partial class LifeRig {
            readonly Transform[] extra=new Transform[18];
            void BindGrafts(){
                for(int j=0;j<extra.Length;j++)extra[j]=root.Find("Graft"+(1+j/2)+(j%2==0?"L":"R"));
            }
            void DressGrafts(LifePlan k){
                for(int j=0;j<extra.Length;j++)Show(extra[j],1+j/2==k.graft);
            }
            // Follow the moving spine, brace and previous impact in the same
            // units as the rest of the skeleton. These two display meshes do not
            // create fake contacts, another health bar or bonus attacks.
            void MoveGrafts(Actor actor,Transform body,float t,float load,float cover,float push){
                var k=actor.plan;
                int source=k.graft;
                if(source==0)return;
                bool wide=k.frame==FrameKind.Ray || k.frame==FrameKind.Chorus || k.frame==FrameKind.Sunbird;
                bool high=k.frame==FrameKind.Crescent || k.frame==FrameKind.Reef || k.frame==FrameKind.Bell;
                float height=high?.11f:wide?.135f:.056f;
                float width=k.frame==FrameKind.Crescent?.069f:wide?.239f:
                    k.frame==FrameKind.Forge || k.frame==FrameKind.Reef?.202f:.141f;
                float wave=2.34f+.91f*k.Gene(224);
                float lag=k.Gene(225)*2*PI;
                float size=Lerp(.77f,1.064f,k.Gene(226))*(wide?.86f:1);
                for(int j=0;j<2;j++){
                    var part=extra[(source-1)*2+j];
                    float sign=j==0?-1:1;
                    float s=Sin(t*wave+lag+.61f*j);
                    float sway=s*(source==6 || source==7?17:6);
                    float cock=(source==1 || source==5?12:source==2 || source==9?-17:3);
                    float flex=load*.072f-.055f*push-.033f*cover;
                    var at=new V(sign*(width+.015f*s),height+.013f*s,-.094f-flex);
                    part.localPosition=body.localPosition+body.localRotation*V.Scale(at,body.localScale);
                    part.localRotation=body.localRotation*Quaternion.Euler(-7*cover+6*s,
                        -sign*(9+load*8+cover*25-22*push),sign*(cock+sway+load*17-14*push));
                    part.localScale=V.one*(size*(1+.039f*s+.081f*load+.074f*cover));
                }
            }
        }
    }
}
