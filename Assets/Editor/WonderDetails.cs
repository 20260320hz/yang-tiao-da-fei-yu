using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace Luma {
    public static partial class ReefMaker {
        static void Relics(Transform frame,FrameKind kind,Material paint){
            void Add(Shape mesh,int index){
                mesh.Bake(frame,"Motion"+index,"GeneOddity"+(int)kind+"_"+index,paint);
            }
            var rim=new Shape();var sparks=new Shape();
            var flat=Quaternion.Euler(90,0,0);
            switch(kind){
                case FrameKind.Bloom:{
                    // A spinning, broken halo. Each growth has its own orbital rate.
                    var eye=new Shape();
                    eye.Ball(7,0,0,0,.123f,.106f,.028f,0,18);
                    eye.Ball(4,0,0,.019f,.076f,.086f,.018f,0,15);
                    eye.Ball(13,0,0,.035f,.021f,.077f,.007f,0,11);
                    Nova(eye,11,new V(.039f,.037f,.038f),.033f,27);
                    for(int s=-1;s<=1;s+=2){
                        Band(rim,7,V.zero,Quaternion.identity,.35f,.35f,.008f,31,.335f,s*.25f);
                        Nova(rim,11,new V(s*.342f,.036f,0),.048f,18);
                    }
                    Add(eye,0);Add(rim,1);break;
                }
                case FrameKind.Crescent:{
                    for(int j=0;j<3;j++)Nova(sparks,7,new V(.035f*j,.055f*j,0),.044f-.009f*j,11*j);
                    Add(sparks,0);break;
                }
                case FrameKind.Bell:{
                    Band(rim,13,V.zero,flat,.418f,.384f,.005f,44);
                    for(int i=0;i<7;i++){
                        V v=new V(.418f*Sin(i*PI*2/7),0,.384f*Cos(i*PI*2/7));
                        rim.Ball(i%2==0?7:11,v.x,0,v.z,i==0?.063f:.016f,i==0?.063f:.016f,i==0?.063f:.016f,0,11);
                    }
                    for(int n=0;n<13;n++){
                        float a=2*PI*n/13;
                        sparks.Ball(13,.226f*Sin(a),-.02f*(n%5),.224f*Cos(a),.013f,.026f,.012f,0,8);
                    }
                    Add(rim,0);Add(sparks,1);break;
                }
                case FrameKind.Reef:{
                    for(int j=0;j<3;j++){
                        float a=j*PI*.6667f;
                        var pos=new V(Sin(a)*.356f,0,Cos(a)*.356f);
                        for(int k=-1;k<=1;k++)
                            rim.Ball(11,pos.x+k*.052f,.01f*k,pos.z,.096f,.035f+(k==0?.036f:0),.072f,0,10);
                    }
                    // A tiny sun and its satellites.
                    sparks.Ball(7,0,0,0,.069f,.069f,.069f,0,15);
                    for(int i=0;i<7;i++){
                        float a=2*PI*i/7;
                        Nova(sparks,7,new V(.097f*Sin(a),.097f*Cos(a),0),.022f,21);
                    }
                    Add(rim,0);Add(sparks,1);break;
                }
                case FrameKind.Forge:{
                    string[][] icons={
                        new[]{"0000000000000","0100000000010","0010000000100","0100010100010","0000001000000"},
                        new[]{"0110000000110","1111000001111","0110000000110","0000000000000","0000111110000"},
                        new[]{"0101000001010","1111100011111","1111100011111","0111000001110","0010000000100"},
                        new[]{"1000000000001","0100000000010","0011000001100","0111000001110","0000011100000"}
                    };
                    for(int j=0;j<icons.Length;j++){
                        var m=new Shape();
                        for(int y=0;y<5;y++)for(int x=0;x<13;x++)if(icons[j][y][x]=='1')
                            m.Ball(j==2?10:j==3?7:13,.028f*(x-6),.093f-.032f*(y-2),.283f,.018f,.019f,.006f,0,7);
                        Add(m,j);
                    }
                    break;
                }
                case FrameKind.Chorus:{
                    Band(rim,7,V.zero,Quaternion.identity,.478f,.478f,.014f,42);
                    for(int i=0;i<12;i++){
                        float a=PI*i/6;
                        V p=new V(.475f*Sin(a),.475f*Cos(a),0);
                        Nova(rim,i%2==0?11:7,p,i%2==0?.077f:.036f,-a*Rad2Deg);
                    }
                    for(int k=0;k<3;k++)Band(sparks,7,new V(0,.019f*k,0),flat,.142f+.016f*k,.143f+.016f*k,.004f,22);
                    Add(rim,0);Add(sparks,1);break;
                }
                case FrameKind.Ember:{
                    for(int i=0;i<4;i++){
                        var spirit=new Shape();
                        spirit.Ball(i==3?11:13,0,.017f,0,.064f,.067f,.052f,0,12);
                        Spindle(spirit,11,V.zero,new V(.015f,-.064f,0),new V(-.034f,-.087f,0),.049f,.002f);
                        for(int s=-1;s<=1;s+=2)spirit.Ball(4,.024f*s,.015f,.051f,.008f,.02f,.005f,0,8);
                        Add(spirit,i);
                    }
                    break;
                }
                case FrameKind.Prowler:{
                    // Stray ink. The moving brush stroke follows the shoulders.
                    for(int s=-1;s<=1;s+=2){
                        for(int j=0;j<3;j++)
                            Spindle(rim,j%2==0?4:7,new V(s*.121f,.077f,.011f),new V(s*(.23f+j*.061f),.35f-j*.061f,-.142f),
                                new V(s*(.144f+j*.081f),.343f-j*.034f,-.354f-j*.068f),.037f-.007f*j,.002f,.44f);
                    }
                    Add(rim,0);break;
                }
                case FrameKind.Ray:{
                    for(int j=0;j<2;j++){
                        float s=j==0?1:-1;
                        var ribbon=new Shape();
                        ribbon.Surface(34,8,0,(u,v)=>{
                            float a=PI*2*u,b=v*PI*2+.5f*a;
                            float w=Cos(b)*.113f;
                            return new V(s*(.27f+(.217f+w)*Cos(a)),(.186f+w)*Sin(a),.133f*Sin(b));
                        });
                        Add(ribbon,j);
                    }
                    break;
                }
                case FrameKind.Sunbird:{
                    for(int j=0;j<12;j++){
                        float a=j*PI/6;
                        var dir=new V(Sin(a),Cos(a),0);
                        var cross=new V(dir.y,-dir.x,0);
                        Spindle(rim,j%2==0?7:10,dir*.19f,dir*.29f+cross*.09f,dir*.442f+cross*.055f,.037f,.002f,.4f);
                    }
                    Band(sparks,7,V.zero,Quaternion.identity,.251f,.251f,.009f);
                    Add(rim,0);Add(sparks,1);break;
                }
            }
        }
        static void Tentacle(Shape t){
            // The local Y axis maps to the distance from the bell to the grounded tip.
            t.Surface(9,16,2,(u,v)=>{
                float a=PI*2*u,r=.011f+.028f*(1-v);
                return new V(.05f*Sin(2*PI*v)+r*Cos(a),v,.035f*Sin(PI*v)+r*Sin(a));
            });
            t.Ball(3,0,.986f,0,.029f,.033f,.028f,0,8);
        }
        static void Sneaker(Shape shoe){
            Cushion(shoe,11,new V(0,.024f,.032f),new V(.083f,.022f,.149f),.44f,16);
            Cushion(shoe,10,new V(0,.072f,.031f),new V(.079f,.056f,.138f),.53f,18);
            Cushion(shoe,10,new V(0,.114f,-.038f),new V(.071f,.058f,.078f),.54f,15);
            for(int i=0;i<3;i++)shoe.Ball(11,0,.127f-i*.008f,.039f+i*.026f,.047f,.009f,.01f,0,8);
            shoe.Ball(5,0,.071f,.146f,.068f,.039f,.037f,0,11);
        }
    }
}
