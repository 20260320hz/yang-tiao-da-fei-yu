using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace Luma {
    public static partial class ReefMaker {
        static void Band(Shape m,int row,V center,Quaternion turn,float x,float y,float size,int n=32,
                         float extent=1,float phase=0){
            m.Surface(n,6,row,(u,v)=>{
                float a=PI*2*(u*extent+phase),b=PI*2*v;
                return center+turn*new V((x+size*Cos(b))*Cos(a),(y+size*Cos(b))*Sin(a),size*Sin(b));
            });
        }
        static void Nova(Shape mesh,int row,V p,float size,float turn=0){
            var q=Quaternion.Euler(0,0,turn);
            for(int k=0;k<4;k++){
                V radial=q*Quaternion.Euler(0,0,k*90)*V.up;
                float d=k%2==0?size:size*.62f;
                Spindle(mesh,row,p,p+radial*d*.26f,p+radial*d,d*.26f,.0002f,.55f,6,3);
            }
        }
        static void Cushion(Shape shape,int c,V point,V r,float power=.28f,int facets=24){
            float Round(float f)=>Sign(f)*Pow(Abs(f),power);
            shape.Surface(facets,14,c,(u,v)=>{
                float a=2*PI*u,b=(.5f-v)*PI;
                float h=Round(Cos(b));
                return point+new V(r.x*h*Round(Cos(a)),r.y*Round(Sin(b)),r.z*h*Round(Sin(a)));
            });
        }
        static void Eclipse(Shape flower,Shape seeds,Shape sun){
            // An eclipsed flower. It tracks the player with a single animated golden pupil.
            V center=new V(0,.167f,0);
            for(int j=0;j<16;j++){
                float t=2*PI*j/16;
                V ray=new V(Sin(t),Cos(t),0);
                V side=new V(ray.y,-ray.x,0);
                float length=j%2==0?.462f:.374f;
                var end=center+ray*length+side*.077f-V.forward*.082f;
                Leaf(flower,j%2==0?0:2,center+ray*.125f,end,.064f,.016f,j%2==0?22:-17);
                Spindle(seeds,3,center+ray*.151f,center+ray*.282f+V.forward*.064f,end+V.forward*.025f,.018f,.0001f,.66f,7,5);
                sun.Ball(7,ray.x*.23f,.167f+ray.y*.23f,.052f,.014f,.014f,.014f,0,7);
            }
            sun.Ball(4,0,.167f,.037f,.217f,.217f,.116f,0,23);
            Band(sun,7,center+V.forward*.077f,Quaternion.identity,.208f,.208f,.013f,40);
            Band(sun,11,center+V.forward*.112f,Quaternion.identity,.179f,.179f,.004f,40);
            Spindle(sun,8,new V(0,-.13f,-.077f),new V(.083f,.031f,-.047f),center,.09f,.071f);
            for(int s=-1;s<=1;s+=2){
                Leaf(sun,8,new V(0,-.112f,-.073f),new V(s*.35f,-.026f,.003f),.088f,.04f,27*s);
                Spindle(flower,1,new V(0,-.098f,-.029f),new V(s*.27f,-.134f,.011f),new V(s*.34f,-.024f,.001f),.036f,.001f);
            }
        }
        static void Slipper(Shape peel,Shape shoes,Shape core){
            // Entire body is a bent, split piece of fruit. The little shoes follow
            // two of the actual support contacts, the third is the heel of the peel.
            V Arc(float t)=>new V(.064f*Sin(t*PI*1.21f)-.104f*t*t,.78f*t-.109f,-.07f*t*t);
            peel.Surface(24,24,0,(u,v)=>{
                var tangent=(Arc(v+.001f)-Arc(v-.001f)).normalized;
                var right=V.Cross(tangent,V.forward);
                float a=u*2*PI,r=(.064f+.077f*Pow(Max(0,Sin(PI*v)),.66f))*(1+.044f*Cos(5*a));
                return Arc(v)+r*(V.forward*Cos(a)+right*Sin(a));
            });
            V p=Arc(1);
            Spindle(shoes,1,p-V.up*.043f,p+new V(-.036f,.06f,-.016f),p+new V(-.066f,.137f,-.021f),.063f,.037f);
            core.Ball(15,p.x-.065f,p.y+.134f,p.z-.02f,.049f,.038f,.045f,0,12);
            core.Ball(15,0,-.103f,0,.075f,.038f,.075f,0,11);
            for(int j=0;j<5;j++){
                float a=2*PI*j/5+.54f;
                var axis=new V(Cos(a),0,Sin(a));
                V start=Arc(.235f)+axis*.072f;
                V bend=start+axis*.174f+V.up*.207f;
                V end=start+axis*.336f+V.down*(.198f+.038f*Sin(a*4));
                Spindle(peel,j%2==0?0:2,start,bend,end,.104f,.004f,.33f,11,11);
                Spindle(core,5,start+V.up*.021f,bend+V.up*.036f,end+V.up*.006f,.074f,.002f,.22f,9,9);
                core.Ball(15,end.x,end.y,end.z,.013f,.017f,.012f,0,8);
            }
            for(int j=0;j<6;j++){
                V spot=Arc(.23f+.091f*j);
                core.Ball(15,spot.x-.083f,spot.y,spot.z+.099f,.005f,.010f,.008f,-12,7);
            }
            // Absurdly self-assured dark glasses and a tooth.
            for(int s=-1;s<=1;s+=2){
                V centre=new V(.011f+s*.078f,.388f,.102f);
                Cushion(core,4,centre,new V(.066f,.051f,.022f),.42f,15);
                Spindle(core,13,centre+new V(-.037f,-.019f,.022f),centre+V.forward*.025f,centre+new V(.014f,.032f,.024f),.007f,.005f);
            }
            core.Ball(4,.014f,.399f,.113f,.16f,.008f,.012f,0,11);
            core.Ball(4,.035f,.292f,.13f,.048f,.018f,.009f,13,13);
            core.Ball(11,.059f,.292f,.139f,.013f,.016f,.006f,12,10);
        }
        static void Saucer(Shape bell,Shape plumes,Shape stars){
            var flat=Quaternion.Euler(90,0,0);
            bell.Surface(42,16,0,(u,v)=>{
                float a=2*PI*u,b=v*PI*.59f;
                float r=.312f*Sin(b)*(1+.034f*Cos(12*a));
                return new V(Cos(a)*r,.135f+.298f*Cos(b)-.023f*v*Sin(6*a),Sin(a)*r);
            });
            stars.Ball(4,0,.064f,0,.293f,.083f,.29f,0,22);
            stars.Ball(13,0,.024f,.004f,.207f,.058f,.214f,0,20);
            Band(plumes,3,new V(0,.08f,0),flat,.304f,.304f,.023f);
            Band(plumes,0,new V(0,.036f,0),flat,.275f,.275f,.013f);
            for(int j=0;j<16;j++){
                float a=2*PI*j/16;
                stars.Ball(11,.302f*Sin(a),.067f,.302f*Cos(a),.021f,.016f,.021f,0,9);
                if(j%2==0)Nova(stars,11,new V(.246f*Sin(a),.311f,.246f*Cos(a)),.039f,j*24);
            }
            // Face is literally a pair of tiny windows in the flying saucer.
            for(int s=-1;s<=1;s+=2){
                stars.Ball(4,s*.083f,.191f,.295f,.039f,.069f,.031f,0,12);
                stars.Ball(11,s*.083f,.213f,.315f,.013f,.023f,.016f,0,10);
            }
        }
        static void Planet(Shape rock,Shape leaves,Shape island){
            V P(float x,float y,float z)=>new V(x,y,z);
            rock.Ball(1,0,.024f,0,.343f,.268f,.333f,0,14);
            island.Ball(8,0,.193f,-.012f,.342f,.084f,.333f,0,18);
            island.Ball(13,0,.247f,-.023f,.147f,.024f,.155f,0,20);
            for(int j=0;j<12;j++){
                float a=2*PI*j/12;
                float x=Cos(a),z=Sin(a);
                rock.Ball(j%2==0?0:1,.251f*x,.043f,.251f*z,.117f,.135f+.045f*Cos(a*7),.127f,j*27,7);
                float h=.15f+.123f*Sin(j*8);
                V p=P(.209f*x,.216f,.209f*z);
                if(z>.27f)continue;
                Spindle(island,15,p,p+V.up*h*.71f,p+V.up*h,.024f,.019f,1,6,4);
                leaves.Ball(j%3==0?2:0,p.x,p.y+h,p.z,.107f,.117f,.112f,0,10);
                if(j%3==0)leaves.Ball(3,p.x-.062f,p.y+h+.034f,p.z,.092f,.122f,.091f,0,9);
            }
            for(int s=-1;s<=1;s+=2){
                island.Ball(4,s*.104f,.09f,.353f,.044f,.041f,.032f,0,12);
                island.Ball(7,s*.104f,.088f,.377f,.031f,.023f,.014f,0,12);
                island.Ball(4,s*.104f,.088f,.389f,.011f,.023f,.008f,0,10);
                Spindle(island,8,P(.051f*s,.144f,.327f),P(.15f*s,.121f,.39f),P(.243f*s,.185f,.271f),.05f,.012f);
            }
            Spindle(island,13,P(.144f,.237f,.085f),P(.234f,.291f,.347f),P(.244f,-.154f,.323f),.057f,.029f,.67f);
            Spindle(island,11,P(.141f,.25f,.085f),P(.232f,.3f,.361f),P(.22f,-.138f,.337f),.017f,.006f,.49f);
        }
        static void Arcade(Shape metal,Shape rim,Shape ink){
            Cushion(metal,0,new V(0,.077f,-.024f),new V(.277f,.218f,.233f),.31f,28);
            Cushion(rim,2,new V(0,.081f,.166f),new V(.254f,.194f,.085f),.32f,28);
            Cushion(ink,4,new V(0,.098f,.227f),new V(.228f,.148f,.051f),.37f,28);
            for(int s=-1;s<=1;s+=2){
                V start=new V(s*.058f,.244f,-.071f);
                V end=new V(s*.231f,.498f,-.16f);
                Spindle(ink,12,start,start+V.up*.1f,end,.016f,.008f);
                rim.Ball(2,end.x,end.y,end.z,.032f,.032f,.032f,0,11);
                ink.Ball(4,s*.253f,.043f,0,.055f,.126f,.131f,0,13);
                ink.Ball(12,s*.273f,.043f,0,.061f,.116f,.109f,0,13);
            }
            for(int j=0;j<6;j++)ink.Ball(j==5?10:13,.054f*j-.125f,-.084f,.247f,.016f,.012f,.016f,0,8);
            for(int j=0;j<5;j++)ink.Ball(4,0,.174f-j*.039f,-.252f,.169f,.009f,.014f,0,9);
        }
    }
}
