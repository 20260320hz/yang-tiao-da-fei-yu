using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace Luma {
    public static partial class ReefMaker {
        static void EyeShape(Shape m,int kind){
            for(int s=-1;s<=1;s+=2){
                float x=.059f*s;
                if(kind==1){
                    m.Ball(4,x,0,.128f,.02f,.026f,.013f,0,13);
                    m.Ball(11,x+.006f,.01f,.141f,.006f,.007f,.003f,0,9);
                }else if(kind==2 || kind==5){
                    float tilt=s*(kind==2?18:29);
                    m.Ball(4,x,0,.124f,.038f,.026f,.013f,tilt,14);
                    m.Ball(kind==2?13:7,x,-.004f,.134f,.028f,.021f,.009f,tilt,12);
                    m.Ball(4,x,0,.142f,kind==2?.015f:.008f,.022f,.004f,tilt*.5f,11);
                    m.Ball(11,x+.006f,.009f,.146f,.007f,.007f,.004f,0,8);
                    Spindle(m,4,new V(s*.081f,.011f,.123f),new V(s*.092f,.018f,.119f),
                        new V(s*.111f,.033f,.112f),.011f,.001f,.68f,8,5);
                }else if(kind==3){
                    m.Ball(13,x,.002f,.131f,.041f,.014f,.009f,s*13,11);
                    m.Ball(11,x,.002f,.138f,.029f,.007f,.004f,s*13,9);
                }else{
                    // A soft closed crescent with a tiny glint at the outer corner.
                    Spindle(m,4,new V(.029f*s,-.007f,.138f),new V(.061f*s,.039f,.137f),
                        new V(.091f*s,-.009f,.126f),.009f,.008f,.76f,8,9);
                    m.Ball(11,.098f*s,.004f,.122f,.006f,.006f,.004f,0,7);
                }
            }
        }
        static void MakeHead(MaskKind kind,Shape shell,Shape detail){
            bool machine=kind==MaskKind.Visor;
            float r=kind==MaskKind.Seed?.147f:kind==MaskKind.Drake?.163f:.156f;
            shell.Ball(0,0,.008f,-.007f,r,.14f,.141f,0,machine?12:23);
            detail.Ball(machine?4:5,0,-.026f,.043f,r*.92f,machine?.103f:.106f,.092f,0,machine?12:18);
            if(kind==MaskKind.Cub || kind==MaskKind.Drake){
                for(int s=-1;s<=1;s+=2){
                    float d=kind==MaskKind.Cub?1:1.37f;
                    Spindle(shell,0,new V(s*.077f,-.006f,.023f),new V(s*.151f,-.031f,.015f),
                        new V(s*.191f*d,.011f,-.064f),.065f,.002f,.69f,11,7);
                    detail.Ball(5,s*.029f,-.048f,.119f,.044f,.034f,.044f,0,14);
                }
                detail.Ball(4,0,-.032f,.155f,.026f,.018f,.016f,0,12);
            }
            if(kind==MaskKind.Beak){
                Spindle(detail,7,new V(0,-.044f,.087f),new V(0,-.029f,.168f),
                    new V(0,-.067f,.201f),.045f,.002f,.72f,10,7);
            }
            if(kind==MaskKind.Sprite){
                for(int s=-1;s<=1;s+=2){
                    Leaf(shell,2,new V(.087f*s,0,0),new V(.209f*s,-.055f,-.028f),.042f,.041f);
                    detail.Ball(11,s*.114f,.037f,.079f,.011f,.012f,.012f,0,7);
                }
            }
            if(machine){
                for(int s=-1;s<=1;s+=2){
                    detail.Ball(12,s*.141f,0,-.027f,.032f,.068f,.069f,0,10);
                    detail.Ball(13,s*.164f,0,-.027f,.013f,.049f,.045f,0,10);
                }
            }
            for(int s=-1;s<=1;s+=2){
                detail.Ball(machine?13:6,s*.097f,-.036f,.115f,.022f,.011f,.008f,s*13,10);
                float lip=kind==MaskKind.Cub || kind==MaskKind.Drake?.154f:.137f;
                if(kind!=MaskKind.Beak)Spindle(detail,machine?13:4,new V(0,-.060f,lip),new V(s*.011f,-.062f,lip+.001f),
                    new V(s*.024f,-.051f,lip-.002f),.0048f,.003f,.71f,8,6);
                Spindle(shell,1,new V(s*.032f,.052f,.118f),new V(s*.059f,.065f,.114f),
                    new V(s*.087f,.055f,.095f),.007f,.004f,1,8,6);
            }
        }
        static void Crown(CrestKind kind,Shape shape){
            for(int s=-1;s<=1;s+=2){
                V P(float x,float y,float z)=>new V(x*s,y,z);
                switch(kind){
                    case CrestKind.Ears:
                        Spindle(shape,0,P(.086f,.076f,-.017f),P(.136f,.167f,0),P(.141f,.246f,-.036f),.069f,.002f,.65f,13,11);
                        Spindle(shape,3,P(.089f,.104f,.024f),P(.132f,.164f,.041f),P(.14f,.222f,-.001f),.035f,.002f,.43f);
                        break;
                    case CrestKind.Fronds:
                        Leaf(shape,0,P(0,.109f,0),P(.139f,s>0?.213f:.17f,.06f),.052f,.024f,s*19);
                        Spindle(shape,2,P(.005f,.115f,.029f),P(.051f,.168f,.079f),P(.136f,s>0?.22f:.17f,.077f),.009f,.001f);
                        break;
                    case CrestKind.Fins:
                        for(int k=0;k<3;k++)Leaf(shape,k==1?0:2,P(.085f,.041f,-.048f),
                            P(.261f-.04f*k,.135f-.077f*k,-.134f),.05f,.027f,k*12);
                        break;
                    case CrestKind.Horn:
                        Spindle(shape,0,P(.086f,.081f,-.046f),P(.16f,.151f,-.099f),P(.153f,.254f,-.17f),.052f,.002f,1,9,9);
                        Spindle(shape,2,P(.114f,.058f,-.012f),P(.201f,.081f,-.12f),P(.214f,.088f,-.192f),.04f,.002f,.76f);
                        break;
                    case CrestKind.Beacon:
                        Spindle(shape,1,P(.089f,.083f,-.037f),P(.141f,.148f,-.055f),P(.161f,.209f,-.057f),.026f,.013f,1,8,4);
                        shape.Ball(3,s*.161f,.213f,-.057f,.029f,.03f,.03f,0,11);
                        break;
                    case CrestKind.Feather:
                        for(int j=0;j<3;j++)
                            Spindle(shape,j==0?3:0,P(.036f,.092f,-.044f),P(.066f,.213f-.022f*j,-.135f),
                                P(.038f+.059f*j,.238f-.045f*j,-.29f),.043f,.001f,.8f);
                        break;
                    case CrestKind.Antlers:
                        Spindle(shape,0,P(.098f,.059f,-.073f),P(.189f,.167f,-.123f),P(.156f,.218f,-.092f),.034f,.009f);
                        Spindle(shape,2,P(.126f,.094f,-.084f),P(.197f,.125f,-.078f),P(.214f,.181f,-.086f),.019f,.007f);
                        break;
                }
            }
        }
        static void Foot(Shape shape,LimbKind kind){
            switch(kind){
                case LimbKind.Paw:
                    shape.Ball(1,0,.056f,.012f,.071f,.063f,.091f,0,12);
                    for(int j=-1;j<=1;j++)shape.Ball(2,j*.035f,.026f,.074f-.013f*Abs(j),.027f,.026f,.041f,0,10);
                    break;
                case LimbKind.Root:
                    shape.Ball(0,0,.048f,0,.056f,.042f,.057f,0,12);
                    for(int j=-1;j<=1;j++)Spindle(shape,2,new V(0,.047f,0),new V(j*.071f,.018f,.026f),
                        new V(.071f*j,.012f,.127f-.043f*Abs(j)),.027f,.005f,.69f,8,6);
                    break;
                case LimbKind.Paddle:
                    shape.Ball(0,0,.03f,.026f,.079f,.029f,.119f,0,11);
                    for(int j=-1;j<=1;j++)
                        Spindle(shape,2,new V(0,.046f,-.009f),new V(.026f*j,.052f,.068f),new V(.059f*j,.017f,.161f-.041f*Abs(j)),.019f,.004f,.85f,7,6);
                    break;
                case LimbKind.Servo:
                    shape.Ball(1,0,.034f,0,.082f,.037f,.126f,0,8);
                    shape.Ball(0,0,.072f,.024f,.079f,.037f,.083f,0,8);
                    shape.Ball(3,0,.062f,.102f,.047f,.012f,.018f,0,8);
                    break;
            }
        }
    }
}
