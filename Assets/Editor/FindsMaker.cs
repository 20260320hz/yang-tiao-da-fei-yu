using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace Luma {
    public static partial class ReefMaker {
        // Idle treasures each cost a pre-baked mesh and a turning, open sight ring.
        static void BakeFinds(Transform root){
            var range=root.Find("Wilds");
            Transform Reset(string name){
                var old=range.Find(name);if(old)Object.DestroyImmediate(old.gameObject);
                return Node(range,name);
            }
            var paint=Mat("Glaze");
            var finds=Reset("Strays");
            var glint=new Shape();
            for(int j=0;j<3;j++){
                var q=Quaternion.Euler(0,0,120*j);
                Band(glint,j==0?11:7,V.zero,q,.212f,.215f,.0042f,14,.246f,.04f);
                Nova(glint,j==1?7:11,q*V.right*.214f,j==0?.044f:.026f);
            }
            glint.Bake(finds,"Glint","WildFindHalo",paint);
            for(int id=0;id<9;id++){
                var shape=new Shape();Charm(shape,id);
                var toy=shape.Bake(finds,"Trinket"+id,"WildFind"+id,paint);
                toy.gameObject.AddComponent<SphereCollider>().radius=.218f;
            }
            finds.gameObject.SetActive(false);
            var hatching=Reset("Hatching");
            for(int i=0;i<4;i++){
                var pieces=new Shape();
                for(int j=0;j<13;j++){
                    float a=(j*.618f+i*.15f)*2*PI;
                    float r=.42f+.47f*Abs(Sin(i*2.5f+j*1.33f));
                    var p=Rad(a,r,.047f*Sin(5*a));
                    V up=Quaternion.Euler(j*17,j*13,54+j*32)*V.up;
                    if(i==0 || i==2){
                        Nova(pieces,i==0?7:11,p,.079f,j*13);
                    }else{
                        int row=i==1?(j%2==0?5:6):(j%2==0?13:9);
                        Spindle(pieces,row,p-up*.104f,p+V.right*.106f,p+up*.104f,.041f,.002f,.63f,5,5);
                    }
                }
                pieces.Bake(hatching,"Shard"+i,"WildFindPop"+i,paint);
            }
            hatching.gameObject.SetActive(false);
        }
        static void Charm(Shape m,int n){
            void Dot(int row,float x,float y,float z,float w,float h,float d,float roll=0,int sides=12){
                m.Ball(row,x,y,z,w,h,d,roll,sides);
            }
            void Eyes(float x,float y,float z,float space,float s){
                for(int j=-1;j<=1;j+=2){
                    Dot(4,x+j*space,y,z,s,s*1.34f,s*.67f);
                    Dot(11,x+j*space-.12f*s,y+.42f*s,z-.65f*s,s*.34f,s*.34f,s*.31f);
                }
            }
            switch(n){
            case 0:
                for(int j=0;j<11;j++){
                    var q=Quaternion.Euler(0,0,360f/11*j);
                    Spindle(m,j%2==0?6:10,q*V.right*.051f,q*new V(.159f,.059f,0),q*V.right*.174f,.043f,.001f,.48f,7,5);
                }
                Dot(4,0,0,-.02f,.1f,.097f,.045f);
                Band(m,7,new V(0,0,-.037f),Quaternion.identity,.096f,.096f,.01f);
                Dot(7,0,0,-.069f,.049f,.049f,.012f);
                Dot(4,0,0,-.08f,.016f,.048f,.006f);
                Nova(m,11,new V(.021f,.028f,-.084f),.014f);break;
            case 1:
                for(int s=-1;s<=1;s+=2){
                    Dot(9,s*.063f,.055f,.005f,.043f,.098f,.045f,-s*34);
                    Dot(6,s*.071f,.076f,-.019f,.025f,.05f,.027f,-s*34);
                    Dot(5,s*.04f,-.047f,-.078f,.049f,.033f,.025f);
                }
                Dot(9,0,-.004f,0,.132f,.112f,.083f,0,18);
                Eyes(0,.005f,-.079f,.049f,.02f);
                Dot(10,0,-.03f,-.096f,.019f,.011f,.011f);
                Nova(m,7,new V(0,.047f,-.078f),.025f);
                Band(m,7,new V(0,-.111f,0),Quaternion.Euler(90,0,0),.095f,.064f,.008f,18);
                Dot(7,0,-.128f,-.074f,.033f,.032f,.03f);break;
            case 2:
                Spindle(m,7,new V(-.098f,-.121f,0),new V(.098f,-.045f,0),new V(.072f,.159f,0),.065f,.029f,.86f,12,14);
                Dot(8,.071f,.158f,0,.027f,.018f,.032f);
                Dot(15,.079f,.174f,0,.013f,.011f,.016f);
                for(int s=-1;s<=1;s+=2){
                    Dot(4,.037f+s*.029f,.035f,-.054f,.03f,.025f,.01f,-11);
                    Dot(11,.033f+s*.029f,.04f,-.064f,.003f,.015f,.002f,29);
                    Spindle(m,5,new V(.01f,-.034f,0),new V(.148f*s,.024f,0),new V(.128f*s,-.081f,0),.023f,.002f,.77f,8,7);
                }
                Dot(4,.035f,.05f,-.056f,.069f,.007f,.005f,-11);
                Dot(4,.019f,-.006f,-.05f,.024f,.007f,.008f,5);break;
            case 3:
                Dot(13,0,.029f,0,.104f,.111f,.103f,0,18);
                Dot(9,0,-.025f,0,.169f,.044f,.169f);
                Band(m,7,new V(0,-.024f,0),Quaternion.Euler(90,0,0),.17f,.17f,.008f);
                for(int i=0;i<12;i++){
                    var p=Rad(i*PI/6,.151f,-.006f);
                    Dot(11,p.x,p.y,p.z,.013f,.013f,.013f);
                }
                Eyes(0,.051f,-.096f,.04f,.018f);
                for(int j=-1;j<=1;j++)
                    Spindle(m,6,new V(j*.059f,-.048f,0),new V(j*.059f+.061f,-.107f,0),new V(j*.059f,-.158f,0),.017f,.005f);
                break;
            case 4:
                Dot(13,0,-.019f,0,.125f,.126f,.125f,0,21);
                Dot(8,0,.041f,0,.127f,.062f,.131f);
                for(int j=-1;j<=1;j++){
                    Dot(15,j*.054f,.125f,0,.011f,.053f,.012f);
                    Dot(j<0?8:6,j*.054f,.141f,0,.058f,.051f,.058f);
                }
                Band(m,7,V.zero,Quaternion.Euler(60,0,-24),.185f,.185f,.005f);
                Eyes(0,-.025f,-.119f,.043f,.019f);break;
            case 5:
                for(int s=-1;s<=1;s+=2){
                    Spindle(m,9,V.zero,new V(.103f*s,-.031f,0),new V(.175f*s,.103f,0),.077f,.008f,.53f,9);
                    Spindle(m,13,V.zero,new V(.057f*s,-.094f,0),new V(s*.13f,-.104f,0),.027f,.004f);
                }
                Dot(13,0,.013f,0,.077f,.096f,.062f);
                Eyes(0,.018f,-.058f,.031f,.016f);
                Nova(m,5,new V(0,-.056f,-.064f),.029f);break;
            case 6:
                Dot(7,0,-.018f,0,.112f,.121f,.082f);
                for(int s=-1;s<=1;s+=2){
                    Spindle(m,10,new V(s*.074f,0,0),new V(.138f*s,.026f,0),new V(.16f*s,.116f,0),.038f,.002f,.62f);
                }
                Spindle(m,7,V.up*.062f,new V(-.057f,.142f,0),new V(.033f,.181f,0),.043f,.002f,.71f);
                Dot(10,0,-.027f,-.084f,.034f,.02f,.018f);
                Eyes(0,.016f,-.08f,.045f,.017f);break;
            case 7:
                Cushion(m,7,V.zero,new V(.144f,.104f,.08f));
                Cushion(m,4,new V(0,0,-.081f),new V(.12f,.079f,.01f));
                for(int s=-1;s<=1;s+=2){
                    Dot(12,s*.055f,.122f,0,.006f,.056f,.006f,-39*s);
                    Dot(13,s*.091f,.161f,0,.014f,.014f,.014f);
                    for(int i=0;i<3;i++)Dot(13,s*.052f,(i-1)*.017f+.006f,-.094f,.009f,.01f,.008f);
                }
                for(int j=-1;j<=1;j++)Dot(6,j*.015f,-.042f+.005f*Abs(j),-.094f,.01f,.01f,.01f);
                break;
            default:
                for(int j=-1;j<=1;j++){
                    V at=new V(j*.103f,.045f-Abs(j)*.09f,0);
                    for(int s=-1;s<=1;s+=2)Dot(7,at.x+s*.035f,at.y+.058f,0,.019f,.052f,.021f,-s*34);
                    Dot(j==0?9:10,at.x,at.y,0,.075f,.081f,.074f);
                    Eyes(at.x,at.y,-.067f,.031f,.012f);
                }
                break;
            }
        }
    }
}
