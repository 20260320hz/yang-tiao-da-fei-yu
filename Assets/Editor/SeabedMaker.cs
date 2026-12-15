using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using Random=System.Random;

namespace Luma {
    public static partial class ReefMaker {
        // Both the refracted light and sand are baked. No render textures,
        // post effects or transparent full-screen layers on the headset.
        static Material MarineLight(){
            const int N=512;
            var tex=new Texture2D(N,N*2,TextureFormat.RGB24,false);
            var abyss=ColorOf("052455");var sea=ColorOf("07659b");var lagoon=ColorOf("18c4cd");
            var noon=ColorOf("e0fff6");var sand=ColorOf("8ed9c4");
            var random=new Random(62);
            var points=new Vector2[34,34];
            for(int i=0;i<34;i++)for(int j=0;j<34;j++)
                points[i,j]=new Vector2(i+(float)random.NextDouble(),j+(float)random.NextDouble());
            for(int y=0;y<N;y++)for(int x=0;x<N;x++){
                float u=(x+.5f)/N,v=(y+.5f)/N;
                float a=u*PI*2,height=(v-.5f)*PI;
                float radial=Cos(height);
                float sx=radial*Sin(a),sz=radial*Cos(a);
                float Cells(float X,float Z){
                    Vector2 p=new Vector2(17+X*14+.32f*Sin(Z*17+Sin(X*8)),17+14*Z+.29f*Sin(14*X+Z*6));
                    float first=4,second=4;
                    for(int i=(int)p.x-1;i<=(int)p.x+1;i++)
                        for(int j=(int)p.y-1;j<=(int)p.y+1;j++){
                            float d=(p-points[i,j]).sqrMagnitude;
                            if(d<first){second=first;first=d;}
                            else if(d<second)second=d;
                        }
                    return Exp(-17*(second-first));
                }
                float h=Sin(height);
                float rays=Pow(.5f+.5f*Cos(47*a+1.8f*Sin(13*a)+2*h),6)*.38f+
                    Pow(.5f+.5f*Cos(23*a+3*Sin(9*a)+.6f*h),4)*.52f;
                float hot=Pow(Max(0,.84f*h+.46f*sz-.29f*sx),18);
                Color blue=Color.Lerp(abyss,sea,InverseLerp(-.23f,.25f,h));
                blue=Color.Lerp(blue,lagoon,InverseLerp(.14f,.84f,h));
                blue=Color.Lerp(blue,noon,.49f*hot+.3f*Cells(sx,sz)*SmoothStep(0,1,InverseLerp(.35f,.9f,h))+
                    .17f*rays*Clamp01((h+.16f)*3)*radial);
                tex.SetPixel(x,y+N,blue);
                float dx=u*2-1,dz=v*2-1,r=Sqrt(dx*dx+dz*dz);
                float ripple=.5f+.5f*Sin(158*dz+1.28f*Sin(45*dx)+Sin(88*dz+22*dx));
                Color bed=Color.Lerp(sand,noon,.13f*ripple+.42f*Cells(dx,dz));
                bed=Color.Lerp(bed,sea,Min(1,r*1.51f));
                tex.SetPixel(x,y,Color.Lerp(bed,ColorOf("065187"),InverseLerp(.38f,.90f,r)));
            }
            File.WriteAllBytes("Assets/Reef/Lagoon.png",tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            return Mat("Lagoon");
        }
        static void Seabed(Transform field,Material paint){
            var rng=new Random(9113);
            float R(float a,float b)=>Lerp(a,b,(float)rng.NextDouble());
            var water=MarineLight();
            var bowl=new Shape();
            bowl.Surface(128,52,0,(u,v)=>Rad(2*PI*u,22*Cos((v-.5f)*PI),1.2f+22*Sin((v-.5f)*PI)),
                (u,v)=>new Vector2(u,.506f+v*.49f));
            bowl.Bake(field,"BlueWater","RangeSky1",water);
            var sand=new Shape();
            sand.Surface(144,32,0,(u,v)=>{
                float a=u*PI*2;
                return Rad(a,17*v,-.81f+.23f*Sin(a*6+v*7)*Sin(v*PI)+v*v*1.68f);
            },(u,v)=>new Vector2(.5f+.498f*v*Sin(2*PI*u),.25f+.243f*v*Cos(2*PI*u)));
            sand.Bake(field,"Sand","RangeLand1",water);
            var stone=new Shape();var reef=new Shape();
            for(int i=0;i<64;i++){
                float a=i*2.39996f;
                float r=R(7.2f,15);
                float h=R(.51f,3.5f)*(1-.46f*Cos(3*a));
                V p=Rad(a,r,-.4f);
                float yaw=R(-.36f,.36f);
                stone.Surface(15,8,9,(u,v)=>{
                    float a=PI*2*u,b=(.5f-v)*PI;
                    return p+Rad(a,1.75f*Cos(b)*(1+.12f*Sin(5*a)+.07f*Cos(b*16)),h*Sin(b))+V.right*(yaw*h*Sin(b));
                },(u,v)=>new Vector2(.12f+.33f*(1-v)+.11f*Cos(2*PI*u+2)+.035f*Cos(20*v),9.5f/16));
                for(int j=0;j<4;j++){
                    float k=j*1.64f;
                    V b=p+Rad(k,1.25f,.37f);
                    float height=R(.72f,2.64f);
                    stone.Surface(2,8,8,(u,v)=>b+V.up*(height*v)+V.right*(.21f*Sin(v*6+k)+.22f*(u-.5f)*Sin(v*PI)));
                }
            }
            stone.Bake(field,"Outcrops","RangeGrove1",paint);
            for(int i=0;i<44;i++){
                float a=i*2.39996f+.12f;
                float r=R(4.72f,7.8f);
                if(Cos(a)>.968f)r+=1.65f;
                V p=Rad(a,r,-.51f);
                float size=R(.45f,1.32f);
                reef.Ball(9,p.x,p.y-.23f,p.z,.73f,.32f,.65f,0,8);
                for(int j=0;j<5;j++){
                    int c=i%3==0?6:i%3==1?7:14;
                    V b=p+Rad(a+1.27f*j,.17f,.05f);
                    V arm=Rad(a+1.27f*j,.35f,R(.48f,1))*size;
                    void Branch(V start,V delta,float thickness){
                        reef.Surface(5,4,c,(u,v)=>start+delta*v+Rad(u*PI*2,thickness*(1-.4f*v),0)+V.right*(.045f*Sin(7*v)));
                    }
                    Branch(b,arm,.061f);
                    for(int d=-1;d<=1;d+=2)
                        Branch(b+arm*(d<0?.36f:.57f),new V(d*.19f,.31f,.08f)*size,.038f);
                    V bud=b+arm;
                    reef.Ball(15,bud.x,bud.y,bud.z,.039f,.054f,.039f,0,5);
                }
            }
            reef.Bake(field,"Coral","RangeCoral",paint);
            var school=new Shape();
            for(int j=0;j<6;j++){
                V p=new V(R(-.5f,.5f),R(-.29f,.29f),R(-.66f,.66f));
                int c=j%2==0?15:7;
                school.Ball(c,p.x,p.y,p.z,.056f,.103f,.171f,0,9);
                school.Ball(12,p.x,p.y,p.z,.061f,.107f,.027f,0,7);
                for(int side=-1;side<=1;side+=2){
                    school.Ball(c,p.x,p.y+side*.053f,p.z-.175f,.02f,.079f,.057f,0,7);
                    school.Ball(14,p.x+side*.038f,p.y+.031f,p.z+.102f,.016f,.018f,.017f,0,6);
                }
            }
            for(int i=0;i<5;i++)school.Bake(field,"Shoal"+i,"RangeShoal",paint);
            var air=new Shape();
            for(int i=0;i<7;i++){
                float x=R(-.08f,.08f),z=R(-.08f,.08f),y=R(0,.38f),r=R(.009f,.035f);
                air.Ring(10,x,y,z,r,r,.0017f,0,360,10);
                air.Ball(12,x-.5f*r,y+.47f*r,z,.23f*r,.24f*r,.23f*r,0,6);
            }
            for(int i=0;i<14;i++)air.Bake(field,"Bubbles"+i,"RangeBubbles",paint);
        }
    }
}
