using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace Luma {
    public static partial class ReefMaker {
        static void BuildTorso(FrameKind frame,Shape coat,Shape edge,Shape detail){
            V P(float x,float y,float z)=>new V(x,y,z);
            switch(frame){
                case FrameKind.Bud:{
                    coat.Surface(32,19,2,(u,v)=>{
                        float t=u*2*PI,b=(.5f-v)*PI;
                        float r=.233f*Cos(b)*(1-.19f*Sin(b));
                        return P(Cos(t)*r,.29f*Sin(b),Sin(t)*r);
                    });
                    for(int j=0;j<19;j++){
                        float t=2.39996f*j,y=(j%6-2)*.069f;
                        float rad=.233f*Sqrt(1-y*y/.0841f)*(1-.19f*y/.29f);
                        if(Cos(t)>.5f && y<.122f)continue;
                        edge.Ball(j%2==0?0:2,Sin(t)*rad,y,Cos(t)*rad,.029f,.038f,.024f,t*Rad2Deg,11);
                    }
                    for(int j=0;j<16;j++){
                        V Crack(int i){
                            float t=i*PI/8,y=i%2==0?.13f:.168f;
                            float r=.237f*Sqrt(1-y*y/.0841f)*(1-.19f*y/.29f);
                            return P(Sin(t)*r,y,Cos(t)*r);
                        }
                        var a=Crack(j);var b=Crack(j+1);
                        Spindle(detail,7,a,(a+b)*.5f+P(0,.006f,0),b,.008f,.008f,1,7,4);
                    }
                    break;
                }
                case FrameKind.Ember:{
                    // A small porcelain vessel. The ash is a second, freely swirling crown.
                    coat.Surface(28,15,1,(u,v)=>{
                        float a=2*PI*u,r=.103f+.103f*Sin(PI*Pow(v,.72f));
                        return P(Cos(a)*r,.06f-.311f*v,r*Sin(a));
                    });
                    detail.Ball(4,0,.053f,0,.109f,.027f,.109f,0,15);
                    for(int j=0;j<3;j++)detail.Surface(24,7,7,(u,v)=>{
                        float a=2*PI*u,r=(j==0?.121f:j==1?.213f:.109f)+.009f*Cos(2*PI*v);
                        return P(r*Cos(a),.054f-.152f*j+.009f*Sin(2*PI*v),r*Sin(a));
                    });
                    for(int i=0;i<21;i++){
                        float a=i*2.39996f;
                        float y=.057f+.34f*i/21;
                        float r=.054f+.093f*i/21;
                        float size=.026f+.017f*Sin(i*7.14f);
                        edge.Ball(i%2==0?0:2,r*Sin(a),y,r*Cos(a)-.062f,size,1.37f*size,size,22,8);
                    }
                    for(int k=0;k<3;k++)edge.Ball(2,0,.085f+.054f*k,-.031f,.076f-.012f*k,.076f,.064f,0,13);
                    detail.Surface(28,7,7,(u,v)=>{
                        float a=2*PI*u,r=.143f+.008f*Cos(2*PI*v);
                        return P(r*Cos(a),.389f+.009f*Sin(2*PI*v)+.052f*Sin(a),r*Sin(a));
                    });
                    break;
                }
                case FrameKind.Prowler:{
                    coat.Ball(0,0,.012f,0,.178f,.169f,.313f,0,24);
                    coat.Ball(0,0,.017f,.145f,.192f,.182f,.159f,0,19);
                    detail.Ball(5,0,-.024f,.183f,.135f,.146f,.148f,0,17);
                    for(int s=-1;s<=1;s+=2){
                        for(int j=0;j<4;j++){
                            float z=.162f-.09f*j;
                            Spindle(edge,j==0?2:0,P(.127f*s,.091f,z),P(.21f*s,.17f,z-.05f),
                                P(.233f*s,.081f+.028f*j,z-.201f),.047f,.002f,.78f);
                            coat.Ball(1,.166f*s,.007f,z-.057f,.025f,.078f,.031f,s*22,9);
                        }
                        Spindle(detail,5,P(.089f*s,-.023f,.249f),P(.204f*s,-.013f,.211f),P(.239f*s,.082f,.104f),.061f,.001f);
                    }
                    Spindle(edge,0,P(0,.139f,.09f),P(0,.174f,-.146f),P(0,.291f,-.338f),.061f,.001f);
                    break;
                }
                case FrameKind.Bloom:Eclipse(coat,edge,detail);break;
                case FrameKind.Crescent:Slipper(coat,edge,detail);break;
                case FrameKind.Bell:Saucer(coat,edge,detail);break;
                case FrameKind.Reef:Planet(coat,edge,detail);break;
                case FrameKind.Ray:{
                    coat.Ball(0,0,0,.036f,.216f,.101f,.361f,0,21);
                    detail.Ball(5,0,-.047f,0,.197f,.081f,.281f,0,20);
                    for(int s=-1;s<=1;s+=2){
                        coat.Surface(14,12,0,(u,v)=>{
                            float t=2*PI*u;
                            return P(s*(.069f+.461f*v),.084f*v*v+.066f*(1-v)*Sin(t),-.203f*v+.31f*(1-v)*Cos(t));
                        });
                        Spindle(edge,2,P(s*.079f,.037f,.244f),P(s*.351f,.076f,.057f),P(s*.534f,.088f,-.203f),.041f,.004f,.48f);
                        for(int j=0;j<5;j++)detail.Ball(11,s*(.14f+.047f*j),.062f,.059f-.044f*j,.023f-.002f*j,.018f,.023f,0,8);
                    }
                    break;
                }
                case FrameKind.Sunbird:{
                    coat.Ball(0,0,.011f,.035f,.153f,.202f,.29f,0,24);
                    detail.Ball(5,0,.032f,.138f,.134f,.193f,.191f,0,18);
                    for(int j=-3;j<=3;j++){
                        float x=j*.098f;
                        Spindle(edge,j%2==0?0:2,P(0,.016f,-.09f),P(.6f*x,.156f,-.319f),
                            P(x,.225f-.045f*Abs(j),-.591f+.062f*Abs(j)),.064f,.002f,.62f);
                        Spindle(coat,0,P(x*.21f,.091f,.062f),P(x*.33f,.226f,-.168f),P(x*.49f,.234f,-.314f),.037f,.001f);
                    }
                    break;
                }
                case FrameKind.Forge:Arcade(coat,edge,detail);break;
                case FrameKind.Chorus:{
                    coat.Ball(0,0,.031f,0,.229f,.206f,.31f,0,22);
                    detail.Ball(5,0,.002f,.157f,.187f,.18f,.186f,0,16);
                    for(int i=0;i<6;i++){
                        float y=.135f-.019f*i,z=.118f-.083f*i;
                        Spindle(edge,0,P(0,y,z),P(0,y+.187f,z-.067f),P(0,y+.237f,z-.186f),.087f-.005f*i,.001f,.67f);
                        for(int s=-1;s<=1;s+=2){
                            Spindle(coat,0,P(.116f*s,y,z),P(.196f*s,y+.095f,z-.076f),
                                P(.249f*s,y+.129f,z-.155f),.056f,.003f,.76f);
                        }
                    }
                    break;
                }
            }
        }
        static void BornMark(Shape mesh,int code){
            for(int s=-1;s<=1;s+=2){
                float x=s*.091f;
                if(code==0)mesh.Ball(2,x,.061f,.085f,.022f,.018f,.018f,0,9);
                if(code==1 || code==2){
                    for(int j=0;j<code+1;j++)
                        mesh.Ball(0,x-s*.021f*j,.063f+.019f*j,.091f,.011f,.017f,.014f,35*s,9);
                }
                if(code==3)Spindle(mesh,3,new V(x,.036f,.085f),new V(x*.84f,.081f,.104f),new V(x*.62f,.106f,.08f),.017f,.003f);
                if(code==4)mesh.Ball(0,.025f*s,.09f,.099f,.012f,.026f,.011f,s*42,10);
            }
            mesh.Ball(3,0,.085f,.101f,.015f,.023f,.012f,0,10);
        }
    }
}
