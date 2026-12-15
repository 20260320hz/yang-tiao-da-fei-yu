using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace Luma {
    public sealed partial class FirstLight {
        sealed partial class LifeRig {
            public float delight;
            // Each silhouette gets a readable, different physical response to a beat,
            // a stroke or a near miss. No camera motion and no extra rigid bodies.
            void Wonder(Transform node,LifePlan k,float t,float thrust,float guard,float recoil){
                if(node.childCount<4)return;
                float f=k.spring*t,ack=Sin(PI*Clamp01(delight));
                float m=Max(thrust,Max(recoil,ack));
                var first=node.GetChild(3);
                var second=node.childCount>4?node.GetChild(4):null;
                switch(k.frame){
                case FrameKind.Bloom:{
                    float blink=Clamp01(Abs(Repeat(f,4.1f)-.22f)*7);
                    first.localPosition=new V(.032f*Sin(f*1.48f),.17f+.012f*Cos(f*2),.158f);
                    first.localScale=new V(1+m*.34f,(.11f+.89f*blink)*(1-.81f*ack),1);
                    second.localPosition=new V(0,.178f,.024f);
                    second.localRotation=Quaternion.Euler(0,9*Sin(f*2),f*55+m*86);
                    second.localScale=V.one*(.83f+.19f*k.molt+.18f*m);
                    node.GetChild(1).localRotation=Quaternion.identity;
                    break;
                }
                case FrameKind.Crescent:{
                    // The shades catch a glint as the peel moonwalks.
                    float flash=Max(m,Pow(Max(0,Sin(f*3.46f)),5));
                    first.localPosition=new V(.131f,.439f,.163f);
                    first.localScale=V.one*(.04f+flash);
                    node.localRotation*=Quaternion.Euler(0,7*Sin(f*5),7*Sin(f*6)+19*ack);
                    break;
                }
                case FrameKind.Bell:
                    first.localPosition=new V(0,.218f,0);
                    first.localRotation=Quaternion.Euler(25*Sin(.93f*f),f*61,22);
                    first.localScale=V.one*(.94f+.24f*m);
                    second.localPosition=new V(0,.016f,0);
                    second.localRotation=Quaternion.Euler(0,-129*f,0);
                    node.localScale=V.Scale(node.localScale,new V(1+.085f*Sin(f*4),1-.072f*Sin(f*4),1+.083f*Sin(f*4)));
                    break;
                case FrameKind.Reef:
                    first.localPosition=new V(0,.405f+.037f*Cos(f),0);
                    first.localRotation=Quaternion.Euler(6,f*34,0);
                    second.localPosition=new V(.272f*Sin(f*.87f),.61f+.083f*Cos(f)+.102f*m,.105f);
                    second.localRotation=Quaternion.Euler(0,0,-f*65);
                    break;
                case FrameKind.Forge:{
                    int mode=delight>.05f?2:thrust>.05f || recoil>.1f?3:guard>.2f || Sin(f*3)>.69f?0:1;
                    for(int j=0;j<4;j++)Show(node.GetChild(j+3),j==mode);
                    node.localRotation*=Quaternion.Euler(3*Sin(f*7),0,4*Sin(f*3.4f)+8*ack);
                    break;
                }
                case FrameKind.Chorus:
                    first.localPosition=new V(0,.092f,-.219f);
                    first.localRotation=Quaternion.Euler(0,0,f*26);
                    first.localScale=V.one*(.93f+.17f*m);
                    second.localPosition=new V(0,.504f+.039f*Sin(f*2),.29f);
                    second.localRotation=Quaternion.Euler(0,0,Sin(f*2)*12);
                    break;
                case FrameKind.Ember:
                    for(int j=0;j<4;j++){
                        var ghost=node.GetChild(3+j);
                        float theta=j*PI*.5f+f*1.96f,orbit=.174f+.044f*Sin(f+j)+.223f*m;
                        ghost.localPosition=new V(orbit*Sin(theta),.215f+.112f*Sin(2*theta+f)+m*.132f,orbit*Cos(theta));
                        ghost.localRotation=Quaternion.Euler(-9,11*Sin(f+j),16*Sin(theta));
                        ghost.localScale=V.one*(.62f+.42f*Cos(theta)+.49f*m);
                    }
                    break;
                case FrameKind.Prowler:
                    first.localRotation=Quaternion.Euler(8*Sin(f*6)+m*19,0,7*Cos(f*2));
                    first.localScale=V.one*(.75f+.24f*k.molt+.17f*m);
                    break;
                case FrameKind.Ray:
                    for(int j=0;j<2;j++){
                        var loop=node.GetChild(j+3);
                        loop.localScale=V.one*(.74f+.22f*k.molt);
                        loop.localRotation=Quaternion.Euler(32*Sin(3.4f*f)+j*180,0,0);
                    }
                    break;
                case FrameKind.Sunbird:
                    first.localPosition=second.localPosition=new V(0,.107f,-.239f);
                    first.localRotation=Quaternion.Euler(0,0,36*f+m*42);
                    first.localScale=V.one*(.69f+.31f*k.molt+.26f*m);
                    break;
                }
            }
        }
    }
}
