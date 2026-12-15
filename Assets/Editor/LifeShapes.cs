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
                    const bool kitten=false;
                    coat.Ball(0,0,.012f,0,.178f,kitten?.151f:.169f,.313f,0,24);
                    coat.Ball(0,0,.017f,.145f,.192f,.182f,.159f,0,19);
                    detail.Ball(5,0,-.024f,.183f,.135f,.146f,.148f,0,17);
                    for(int s=-1;s<=1;s+=2){
                        for(int j=0;j<4;j++){
                            float z=.162f-.09f*j;
                            Spindle(edge,j==0?2:0,P(.127f*s,.091f,z),P(.21f*s,.17f,z-.05f),
                                P((kitten?.199f:.233f)*s,.081f+.028f*j,z-.201f),.047f,.002f,.78f);
                            coat.Ball(1,.166f*s,.007f,z-.057f,.025f,.078f,.031f,s*22,9);
                        }
                        Spindle(detail,5,P(.089f*s,-.023f,.249f),P(.204f*s,-.013f,.211f),P(.239f*s,.082f,.104f),.061f,.001f);
                    }
                    Spindle(edge,0,P(0,.139f,.09f),P(0,.174f,-.146f),P(0,kitten?.184f:.291f,-.338f),.061f,.001f);
                    break;
                }
                case FrameKind.Bloom:{
                    coat.Ball(0,0,-.007f,0,.165f,.166f,.172f,0,23);
                    Spindle(detail,8,P(0,0,0),P(-.026f,.126f,0),P(0,.256f,.06f),.064f,.039f);
                    for(int i=0;i<11;i++){
                        float theta=i*2*PI/11;
                        var delta=P(Cos(theta),Sin(theta),0);
                        var centre=P(0,.248f,-.017f);
                        var tip=centre+.308f*delta;
                        // Silky radial petals, petal veins and a second layer.
                        Leaf(coat,i%2==0?0:2,centre,tip,.084f,.033f,8);
                        Leaf(edge,2,centre+delta*.045f+V.forward*.018f,centre+delta*.259f+V.forward*.029f,.038f,.042f,4);
                        detail.Ball(7,.164f*Cos(theta),.248f+.164f*Sin(theta),.087f,.021f,.021f,.023f,0,8);
                    }
                    for(int d=-1;d<=1;d+=2){
                        Leaf(detail,8,P(0,-.078f,0),P(.349f*d,.086f,-.115f),.123f,.075f,22*d);
                        Leaf(edge,0,P(0,-.106f,0),P(.26f*d,.021f,.27f),.08f,.058f,-34*d);
                    }
                    detail.Ball(5,0,-.024f,.077f,.122f,.121f,.112f,0,17);break;
                }
                case FrameKind.Crescent:{
                    // A ridged fruit swept along an asymmetric crescent, with both ends capped.
                    V Curve(float t)=>P(.83f*(t-.5f),-.014f+1.24f*(t-.48f)*(t-.48f)+.061f*t,-.047f-.067f*Sin(PI*t));
                    coat.Surface(24,32,0,(u,v)=>{
                        var axis=(Curve(v+.001f)-Curve(v-.001f)).normalized;
                        var normal=V.Cross(axis,V.forward);
                        float t=u*2*PI,r=(.041f+.112f*Sin(PI*v))*(1+.033f*Cos(5*t));
                        return Curve(v)+r*(V.forward*Cos(t)+normal*Sin(t));
                    });
                    for(int j=0;j<4;j++){
                        float t=.22f+j*.125f;
                        detail.Ball(15,Curve(t).x,Curve(t).y-.051f,.017f,.008f,.012f,.009f,24,8);
                    }
                    for(int side=-1;side<=1;side+=2){
                        V p=Curve(side<0?0:1);
                        V end=p+P(side*.031f,side<0?.028f:.105f,0);
                        Spindle(edge,0,p-V.up*.018f,p+V.up*.038f,end,.054f,.033f);
                        edge.Ball(0,p.x,p.y,p.z,.041f,.044f,.044f,0,11);
                        detail.Ball(15,end.x,end.y,end.z,.034f,.028f,.042f,0,11);
                        Leaf(edge,0,P(side*.108f,-.023f,-.082f),P(side*.229f,.161f,-.317f),.093f,.044f,31*side);
                    }
                    detail.Ball(5,0,.024f,.035f,.154f,.153f,.095f,0,19);
                    break;
                }
                case FrameKind.Bell:{
                    coat.Ball(0,0,.037f,-.032f,.188f,.143f,.19f,0,22);
                    coat.Surface(40,14,2,(u,v)=>{
                        float t=u*2*PI,b=v*PI*.52f;
                        float r=(.308f+.015f*Cos(9*t)*v)*Sin(b);
                        return P(r*Cos(t),.177f+.252f*Cos(b)-.014f*(1+Cos(t*9))*v*v,.88f*r*Sin(t)-.01f);
                    });
                    for(int i=0;i<12;i++){
                        float t=i*PI/6;
                        float x=Cos(t),z=Sin(t);
                        edge.Ball(0,x*.283f,.163f,z*.244f-.012f,.046f,.041f,.046f,0,9);
                        detail.Ball(11,x*.227f,.351f,z*.206f-.01f,.021f,.019f,.025f,0,8);
                        if(z<=.1f)Spindle(edge,2,P(x*.252f,.164f,z*.22f),P(x*.317f,-.09f,z*.27f),
                            P(x*.24f,-.174f-.046f*Sin(i*2.4f),z*.234f),.022f,.006f);
                    }
                    break;
                }
                case FrameKind.Reef:{
                    coat.Ball(0,0,.001f,0,.263f,.165f,.311f,0,24);
                    coat.Ball(1,0,.071f,-.02f,.258f,.172f,.291f,0,13);
                    for(int i=0;i<7;i++){
                        float t=i*2*PI/7;
                        float x=Cos(t)*.184f,z=Sin(t)*.218f-.039f;
                        edge.Ball(i%2==0?1:0,x,.115f,z,.101f,.067f,.096f,0,7);
                        Spindle(edge,2,P(x,.123f,z),P(x*1.16f,.214f,z-.041f),P(x*1.26f,.243f+.079f*Cos(t*3),z-.083f),.056f,.002f,.85f,5,4);
                        detail.Ball(7,x,.027f,z*1.19f,.038f,.04f,.039f,0,10);
                    }
                    edge.Ball(2,0,.193f,-.089f,.128f,.128f,.141f,0,8);
                    detail.Ball(5,0,-.057f,0,.271f,.094f,.314f,0,20);
                    break;
                }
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
                case FrameKind.Forge:{
                    coat.Ball(1,0,.011f,0,.234f,.176f,.279f,0,10);
                    coat.Ball(0,0,.106f,-.031f,.217f,.123f,.248f,0,9);
                    detail.Ball(4,0,.011f,.139f,.178f,.146f,.181f,0,11);
                    for(int s=-1;s<=1;s+=2){
                        coat.Ball(0,s*.208f,.034f,-.037f,.095f,.119f,.225f,0,9);
                        edge.Ball(2,s*.212f,.024f,.154f,.054f,.061f,.035f,0,10);
                        for(int j=0;j<4;j++){
                            detail.Ball(12,s*.204f,.129f,.076f-.07f*j,.082f,.026f,.021f,0,7);
                            Spindle(edge,0,P(.186f*s,.049f,-.156f),P(.237f*s,.129f,-.229f),
                                P((.225f+.032f*j)*s,.167f,-.315f+.016f*j),.041f,.011f,.63f,6,4);
                        }
                    }
                    break;
                }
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
