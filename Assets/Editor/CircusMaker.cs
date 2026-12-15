using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace Luma {
    public static partial class ReefMaker {
        // Six draw calls for all trails and orbiting oddities combined. No particle
        // package, dynamic geometry, alpha blending or per-frame mesh uploads.
        static void BakeCircus(Transform root){
            var range=root.Find("Wilds");
            if(range.Find("Circus"))Object.DestroyImmediate(range.Find("Circus").gameObject);
            var anchor=Node(range,"Circus");
            var paint=Mat("Glaze");
            var random=new System.Random(1989);
            float Unit()=>(float)random.NextDouble();
            void Spot(Shape m,V p,float s,int row){
                m.Ball(row,p.x,p.y,p.z,s,s,s,0,8);
            }
            // Two offset brass rails, a broken watch with its own planets.
            for(int k=0;k<2;k++){
                var dial=new Shape();
                float radius=k==0?.705f:.783f;
                for(int j=0;j<4;j++){
                    float turn=PI/2*j+.033f;
                    var q=Quaternion.Euler(0,0,turn*Rad2Deg);
                    Band(dial,k==0?7:13,V.zero,q,radius,radius,.0036f,16,.197f);
                    V mark=q*V.right*radius;
                    Nova(dial,k==0?11:7,mark,.047f,turn*Rad2Deg);
                    for(int t=0;t<4;t++){
                        float a=turn+.23f*(t+1);
                        V dot=new V(Cos(a),Sin(a),.027f*t);
                        Spot(dial,dot*(radius+.043f),.011f-.0019f*t,11);
                    }
                }
                dial.Bake(anchor,"Sparks"+k,"StarParade"+k,paint);
            }
            int[] colors={7,6,13,9,11,10};
            for(int k=2;k<5;k++){
                var burst=new Shape();
                for(int j=0;j<23;j++){
                    float a=2*PI*(j+Unit())/23;
                    V radial=new V(Cos(a),Sin(a),Unit()*.49f-.245f);
                    V normal=new V(-Sin(a),Cos(a),0);
                    float r=.7f+Unit()*.63f;
                    V tip=radial*r;
                    int row=colors[random.Next(colors.Length)];
                    if(j%4==0)Nova(burst,row,tip,.025f+Unit()*.051f,Unit()*360);
                    else{
                        V tail=tip-radial*(.061f+Unit()*.22f);
                        Spindle(burst,row,tail,tail+normal*.06f,tip,.013f,.001f,.7f,4,4);
                        Spot(burst,tip,.014f,11);
                    }
                }
                burst.Bake(anchor,"Sparks"+k,"StarParade"+k,paint);
            }
            // A ring of tiny spectators with eyes, an improbable miniature moon train.
            var moons=new Shape();
            for(int i=0;i<7;i++){
                float a=i*PI*2/7;
                V ball=new V(.831f*Cos(a),.831f*Sin(a),.091f*Sin(2*a));
                float s=i%3==0?.059f:.037f;
                Spot(moons,ball,s,colors[i%6]);
                for(int d=-1;d<=1;d+=2){
                    V pupil=ball+new V(d*.31f,.14f,-.893f)*s;
                    Spot(moons,pupil,s*.234f,4);
                    Spot(moons,pupil+new V(-.079f,.06f,-.21f)*s,s*.071f,11);
                }
                if(i%2==0)Band(moons,7,ball,Quaternion.Euler(69,16,33),s*1.57f,s*1.57f,.004f,16);
            }
            moons.Bake(anchor,"Sparks5","StarParade5",paint);
            anchor.gameObject.SetActive(false);
        }
    }
}
