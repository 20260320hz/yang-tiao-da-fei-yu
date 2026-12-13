using UnityEngine;
using UnityEditor;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace Luma
{
    public static partial class ReefMaker
    {
        // Bake once per silhouette. The two swimmers share immutable meshes.
        static void SpawnDetails(Transform world,int side){
            int accent=side==0?3:4;
            var bio=Node(world,"Morph"+side);
            var fins=new Shape();var shell=new Shape();var pulse=new Shape();
            for(int k=-1;k<=1;k+=2){
                for(int j=0;j<5;j++){
                    float u=j*.2f;
                    V Sail(float t,float w){
                        return new V(k*(.23f+(.76f-u*.2f)*Sin(t*PI*.61f)),
                            .1f+(.8f-u*.43f)*Sin(1.73f*t)+.16f*Sin(PI*w)*Sin(PI*t),
                            -.6f+u+.85f*t*t+.37f*Sin(PI*t)*w);
                    }
                    fins.Surface(14,5,j%2==0?accent:6,Sail);
                    fins.Arc(2,t=>Sail(t,0),.013f);
                    fins.Ball(8,k*(.23f+(.76f-u*.2f)*Sin(PI*.61f)),.1f+(.8f-u*.43f)*Sin(1.73f),.25f+u,.036f,.036f,.036f,0,6);
                }
                for(int j=0;j<6;j++){
                    float a=j*.27f;
                    float w=.48f-.11f*Abs(a-.47f);
                    shell.Ball(j%2==0?2:10,k*w,.194f-.065f*a,-.63f+a,.16f,.21f,.232f,k*36,9);
                    shell.Ball(accent,k*(w+.093f),.29f-.065f*a,-.64f+a,.047f,.061f,.145f,k*35,8);
                }
                for(int j=0;j<3;j++){
                    float h=j;
                    V Frond(float t){
                        float a=t*3.93f+h*.85f;
                        return new V(k*(.17f+(.52f+.2f*h)*Sin(t*1.9f)),.12f+.42f*t*Cos(a),.36f+t*(2.29f+.27f*h)+.13f*Sin(a));
                    }
                    pulse.Arc(j%2==0?accent:2,Frond,.022f);
                    for(int n=0;n<5;n++){
                        var v=Frond(.48f+.13f*n);
                        pulse.Ball(n==4?2:accent,v.x,v.y,v.z,.04f+.009f*n,.052f,.119f,14,7);
                    }
                }
            }
            for(int i=0;i<6;i++){
                float h=.63f-.037f*i;
                shell.Surface(6,4,i%2==0?2:6,(u,v)=>new V((1-v)*.119f*Cos(2*PI*u),.24f+h*v,
                    -.7f+i*.33f+v*v*.24f+.141f*(1-v)*Sin(2*PI*u)));
            }
            fins.Bake(bio,"Sail","Sail"+side);shell.Bake(bio,"Cuirass","Cuirass"+side);pulse.Bake(bio,"Fronds","Fronds"+side);
            var charge=new Shape();
            charge.Ball(8,0,0,0,.068f,.068f,.108f);
            for(int i=0;i<3;i++){
                float a=i*2*PI/3;
                charge.Arc(accent,t=>new V(.064f*Cos(a+t*6),.064f*Sin(a+t*6),-.71f*t),.017f);
            }
            charge.Bake(world,"Spark"+side);
            var guard=new Shape();
            guard.Ring(accent,0,0,0,.38f,.38f,.016f);
            for(int i=0;i<6;i++){
                float a=i*PI/3;
                guard.Ring(2,.18f*Cos(a),.18f*Sin(a),0,.178f,.178f,.01f,0,360,18);
            }
            guard.Bake(world,"Guard"+side);
            var wake=new Shape();
            for(int i=-1;i<=1;i++){
                float j=i;
                wake.Arc(accent,t=>new V(.086f*j*(1+t),.04f*Sin(4*t+j),-t),.013f);
            }
            wake.Bake(world,"Trail"+side);
            var marker=new Shape();
            marker.Ring(accent,0,0,0,.15f,.15f,.016f,0,360,20);
            for(int i=0;i<6;i++){
                float a=i*PI/3;
                marker.Ball(2,.19f*Cos(a),.19f*Sin(a),0,.021f,.022f,.02f,0,6);
            }
            marker.Bake(world,"BuildUp"+side);
        }
        static void TraitGauges(Transform world){
            var strips=Node(world,"Traits");
            for(int i=0;i<3;i++){
                var line=new Shape();int c=i==0?3:i==1?2:4;
                line.Ball(c,.5f,0,0,.5f,.5f,.5f,0,12);
                line.Bake(strips,"Level"+i);
                var frame=new Shape();
                frame.Ball(7,.5f,0,0,.51f,.7f,.5f);
                frame.Ball(c,-.056f,0,0,.031f,1.07f,1.07f,0,6);
                for(int j=1;j<10;j++)frame.Ball(6,j*.1f,.83f,0,.003f,.15f,.16f,0,5);
                frame.Bake(strips,"Rail"+i);
            }
        }
    }
}
