using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace Luma {
    public static partial class ReefMaker {
        static void BakeMixedLabels(Transform root){
            var notes=root.Find("TideDesk/Notes");
            var mat=Mat("Mixed");Transparent(mat);
            for(int i=0;i<11;i++){
                string id="Tag"+(99+i);
                if(notes.Find(id))Object.DestroyImmediate(notes.Find(id).gameObject);
                var card=new Shape();
                card.Surface(1,1,0,(u,v)=>new V((u-.5f)*.736f,(.5f-v)*.092f,0),
                    (u,v)=>new Vector2((2+1020*u)/1024,1-(i*128+2+124*v)/2048));
                var node=card.Bake(notes,id,"MixedWord"+i,mat);
                node.gameObject.SetActive(false);
            }
        }
        // Build each mirrored part once. Three animated bodies and two close-up
        // displays instance the same meshes, never baking a mesh per combination.
        static void PutGrafts(Transform kit,Material enamel){
            for(int source=1;source<=9;source++)for(int side=-1;side<=1;side+=2){
                string key="Graft"+source+(side<0?"L":"R");
                GraftArt(source,side,true).Bake(kit,key,"Mixed"+key,enamel).gameObject.SetActive(false);
            }
        }
        // Worn versions need a connecting arm. A prize on a plinth does not.
        static Shape GraftArt(int source,int side,bool worn){
                var m=new Shape();
                var p=new V(side*.32f,.12f,.07f);
                V Offset(float x,float y,float z)=>p+new V(x*side,y,z);
                void Orb(int row,float x,float y,float z,float w,float h,float d,float tilt=0,int sides=8){
                    var a=Offset(x,y,z);
                    m.Ball(row,a.x,a.y,a.z,w,h,d,tilt*side,sides);
                }
                void Arm(int row,V end,float width=.04f){
                    if(!worn)return;
                    Spindle(m,row,new V(-.084f*side,-.041f,0),new V(side*.154f,-.059f,-.094f),end,width,width*.58f,.87f,7,9);
                }
                switch(source){
                case 1:
                    Arm(8,p);
                    Leaf(m,8,Offset(-.11f,-.125f,-.043f),Offset(.062f,-.116f,0),.053f,.032f,side*19);
                    for(int j=0;j<9;j++){
                        float a=j*2*PI/9;
                        Orb(j%2==0?7:6,.078f*Cos(a),.078f*Sin(a),0,.062f,.029f,.03f,a*Rad2Deg);
                    }
                    Orb(4,0,0,.021f,.084f,.088f,.042f,0,14);
                    Orb(7,0,0,.055f,.042f,.052f,.012f);
                    Orb(4,0,0,.064f,.014f,.044f,.008f);
                    Orb(11,-.023f,.022f,.075f,.013f,.013f,.007f);break;
                case 2:
                    Arm(9,p,.067f);
                    Orb(5,0,0,0,.117f,.116f,.068f,0,16);
                    for(int j=-1;j<=1;j++){
                        Orb(5,j*.066f,.095f-Abs(j)*.019f,.009f,.052f,.068f,.054f,-j*14);
                        Orb(6,j*.066f,.103f-Abs(j)*.019f,.06f,.029f,.036f,.012f,-j*14);
                    }
                    Orb(6,0,-.022f,.065f,.066f,.054f,.015f,0,12);
                    for(int j=-1;j<=1;j+=2)Orb(6,j*.057f,-.041f,.057f,.031f,.033f,.012f);
                    break;
                case 3:
                    Arm(8,Offset(-.162f,-.103f,-.058f));
                    for(int j=0;j<2;j++){
                        var a=Offset(-.198f,-.093f,-j*.077f);
                        var b=Offset(.18f-.096f*j,-.151f,-.067f-j*.063f);
                        var end=Offset(.084f-.114f*j,.239f-.037f*j,-.089f*j);
                        Spindle(m,7,a,b,end,.096f-j*.022f,.022f,.85f,12,14);
                        Spindle(m,8,end,end+V.up*.012f,end+V.up*.052f+V.right*(.021f*side),.026f,.016f,1,6,4);
                        m.Ball(15,end.x+.021f*side,end.y+.054f,end.z,.021f,.015f,.018f,0,6);
                    }
                    break;
                case 4:
                    Arm(13,p);
                    Orb(9,0,.048f,0,.125f,.115f,.111f,0,14);
                    Orb(13,0,.026f,0,.16f,.048f,.151f,0,12);
                    Band(m,11,p+V.up*.014f,Quaternion.Euler(90,0,0),.146f,.146f,.009f,16);
                    for(int j=-1;j<=1;j++){
                        var end=Offset(.089f*j,-.218f+Abs(j)*.056f,0);
                        Spindle(m,j==0?6:13,Offset(.054f*j,.021f,.012f),Offset(.084f*j+.081f,-.096f,-.032f),end,.023f,.004f,.76f,6,7);
                        m.Ball(11,end.x,end.y,end.z,.015f,.019f,.015f,0,6);
                    }
                    break;
                case 5:
                    Arm(15,Offset(0,-.067f,0),.058f);
                    Orb(15,0,-.026f,0,.145f,.061f,.11f);
                    Orb(8,0,.006f,0,.155f,.053f,.128f);
                    for(int j=0;j<2;j++){
                        float x=j==0?.055f:-.053f,y=j==0?.211f:.133f;
                        Orb(15,x,.078f,0,.022f,.095f,.02f);
                        Orb(j==0?8:6,x,y,0,.099f,.104f,.097f,0,10);
                        Orb(j==0?13:7,x+.023f,y+.042f,.015f,.067f,.067f,.059f);
                    }
                    Orb(5,.109f,.05f,.037f,.039f,.042f,.03f);break;
                case 6:
                    for(int j=0;j<3;j++){
                        var tip=Offset(.283f-j*.085f,.182f-j*.154f,-.076f*j);
                        Leaf(m,j==0?13:j==1?9:6,new V(-side*.04f,0,0),tip,.127f-j*.019f,.1f,38*side);
                        Spindle(m,7,V.zero,Offset(.006f,-.112f,-.026f*j),tip,.018f,.006f,1,6,6);
                        m.Ball(11,tip.x,tip.y,tip.z,.022f,.024f,.022f,0,6);
                    }
                    Nova(m,11,p,.048f,21*side);break;
                case 7:
                    Arm(10,p);
                    Orb(7,0,0,0,.106f,.102f,.092f,0,14);
                    for(int j=0;j<10;j++){
                        var axis=Quaternion.Euler(0,0,j*36)*V.up;
                        Spindle(m,j%2==0?10:7,p+axis*.083f,p+axis*.146f+V.Cross(axis,V.forward)*.041f,
                            p+axis*(j%2==0?.213f:.169f),.041f,.002f,.59f,6,5);
                    }
                    Nova(m,11,Offset(0,0,.098f),.056f,-17*side);break;
                case 8:
                    Arm(4,p);
                    Cushion(m,side==1?10:13,p,new V(.136f,.092f,.076f),.35f,12);
                    Cushion(m,4,Offset(0,0,.066f),new V(.113f,.073f,.018f),.37f,12);
                    for(int j=-1;j<=1;j+=2){
                        Orb(4,j*.041f,.118f,0,.006f,.045f,.007f,-j*38);
                        Orb(7,j*.071f,.151f,0,.015f,.015f,.015f,0,6);
                        Orb(11,j*.042f,.015f,.084f,.012f,.028f,.009f,side==1?0:j*52);
                    }
                    Orb(6,0,-.032f,.083f,.024f,side==1?.011f:.023f,.01f);break;
                default:
                    Arm(9,p,.071f);
                    Orb(10,0,0,.02f,.113f,.111f,.086f,0,12);
                    for(int j=0;j<4;j++)Orb(10,(j-1.5f)*.055f,.063f,.067f,.035f,.064f,.041f,-4*j);
                    Orb(6,-.08f,-.025f,.074f,.043f,.079f,.044f,-32);
                    Band(m,7,Offset(-.027f,-.076f,0),Quaternion.Euler(90,0,side*18),.104f,.093f,.015f,16);
                    Nova(m,7,Offset(0,-.016f,.116f),.038f,0);break;
                }
                return m;
        }
    }
}
