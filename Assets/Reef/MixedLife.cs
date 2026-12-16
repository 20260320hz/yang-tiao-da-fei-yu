using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using Actor=Luma.TideDuel.Swimmer;

namespace Luma {
    public sealed partial class FirstLight {
        sealed partial class LifeRig {
            readonly Transform[] extra=new Transform[18],orbiters=new Transform[5];
            void BindGrafts(){
                for(int j=0;j<orbiters.Length;j++)orbiters[j]=root.Find("Orbiter"+(j+1));
                for(int j=0;j<extra.Length;j++)extra[j]=root.Find("Graft"+(1+j/2)+(j%2==0?"L":"R"));
            }
            void DressGrafts(LifePlan k){
                for(int j=0;j<extra.Length;j++)Show(extra[j],1+j/2==k.graft || 1+j/2==k.secondaryGraft);
                for(int j=0;j<orbiters.Length;j++)Show(orbiters[j],k.anomaly==j+1);
            }
            // Follow the moving spine, brace and previous impact in the same
            // units as the rest of the skeleton. These two display meshes do not
            // create fake contacts, another health bar or bonus attacks.
            void MoveGrafts(Actor actor,Transform body,float t,float load,float cover,float push){
                var k=actor.plan;
                if(k.anomaly>0){
                    var orbit=orbiters[k.anomaly-1];
                    float ring=t*(k.anomaly==2?153:53);
                    orbit.localPosition=body.localPosition+new V(0,.11f+.035f*Sin(4*t),0);
                    orbit.localRotation=Quaternion.Euler(14*Sin(t),ring,12*Sin(t*1.73f));
                    orbit.localScale=V.one*(.89f+.13f*load+.027f*Sin(8*t));
                }
                MovePair(k,body,t,load,cover,push,k.graft,false);
                MovePair(k,body,t,load,cover,push,k.secondaryGraft,true);
            }
            void MovePair(LifePlan k,Transform body,float t,float load,float cover,float push,int source,bool lower){
                if(source==0)return;
                bool wide=k.frame==FrameKind.Ray || k.frame==FrameKind.Chorus || k.frame==FrameKind.Sunbird;
                bool high=k.frame==FrameKind.Crescent || k.frame==FrameKind.Reef || k.frame==FrameKind.Bell;
                float height=high?.11f:wide?.135f:.056f;
                float width=k.frame==FrameKind.Crescent?.069f:wide?.239f:
                    k.frame==FrameKind.Forge || k.frame==FrameKind.Reef?.202f:.141f;
                if(lower){height-=.192f;width+=.044f;}
                float wave=2.34f+.91f*k.Gene(224);
                float lag=k.Gene(225)*2*PI+(lower?PI:0);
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
                    part.localScale=V.one*((lower?.81f:1)*size*(1+.039f*s+.081f*load+.074f*cover));
                }
            }
        }
    }
}
