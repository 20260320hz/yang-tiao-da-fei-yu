using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
namespace Luma {
    public static partial class ReefMaker {
        // Draw in the arena's local space. Sharing the runner root lets the 3D
        // replay retain the exact foot plant, direction and impact on playback.
        static void BroadcastMedal(Transform world,int i){
            string name="Medal"+i;
            if(world.Find(name))return;
            var m=new Shape();int tint=i==0?3:9;
            m.Ball(1,0,0,0,.148f,.144f,.009f,0,32);
            m.Ring(tint,0,0,-.014f,.154f,.154f,.005f,0,360,48);
            for(int j=0;j<8;j++)m.Ring(j%2==0?2:8,0,0,-.012f,.165f,.165f,.002f,j*45+6,j*45+39,8);
            m.Bake(world,name,"LiveCrest"+i).gameObject.SetActive(false);
        }
        static void Telegraphs(Transform rig,int side){
            if(rig.Find("Signs"))return;
            var signs=Node(rig,"Signs");
            int bright=side==0?3:4;
            int deep=side==0?11:9;
            var rush=new Shape();
            for(int i=0;i<2;i++){
                float dir=i==0?1:-1;
                rush.Surface(14,1,deep,(u,v)=>new V(dir*(.16f+.064f*u+.014f*v*Sin(PI*u)),0,u));
                for(int j=0;j<4;j++){
                    float k=.22f+j*.18f;
                    rush.Surface(3,1,j%2==0?bright:2,(u,v)=>new V(dir*(.135f-.127f*u),.001f,k-.064f*(1-u)+v*.019f));
                }
            }
            rush.Bake(signs,"Drive","OmenDrive"+side);
            var sweep=new Shape();
            for(int i=0;i<9;i++){
                float k=(i-4)*.231f;
                sweep.Surface(6,1,i%2==0?bright:deep,(u,v)=>{
                    float a=k+(u-.5f)*.187f;
                    return new V(Sin(a)*(.97f+.029f*v),.001f,Cos(a)*(.97f+.029f*v));
                });
                if((i&1)==0)sweep.Surface(5,1,2,(u,v)=>{
                    float a=k+(v-.5f)*.017f;
                    return new V(Sin(a)*(.76f+.154f*u),0,Cos(a)*(.76f+.154f*u));
                });
            }
            sweep.Bake(signs,"Sweep","OmenSweep"+side);
            var fan=new Shape();
            for(int i=-2;i<=2;i++){
                float k=i*PI/5;
                // Fine facets leave the defender visible through the gaps.
                fan.Surface(6,6,i%2==0?bright:2,(u,v)=>{
                    float t=k+.47f*(u-.5f);
                    float d=.185f+.175f*v+.023f*Sin(u*PI);
                    return new V(Cos(t)*d,Sin(t)*d,.041f-.086f*v);
                });
                fan.Arc(8,t=>new V(.16f*Cos(k-.24f+t*.48f),.16f*Sin(k-.24f+t*.48f),.049f),.004f);
            }
            fan.Bake(signs,"Ward","OmenWard"+side);
            var burst=new Shape();
            for(int n=0;n<27;n++){
                float a=n*2.39996f;float y=.53f+.38f*Sin(17*n);
                var axis=new V(Cos(a),y,Sin(a)).normalized;
                float r=.11f+.27f*Abs(Cos(n*14.6f));
                var upright=V.Cross(Vector3.up,axis);
                float w=.008f+.018f*Abs(Cos(a*4));
                burst.Surface(4,3,n%3==0?2:n%3==1?bright:8,(u,v)=>
                    axis*(r+.164f*v)+w*Sin(v*PI)*(Cos(2*PI*u)*upright+Sin(2*PI*u)*V.Cross(upright,axis)));
            }
            burst.Bake(signs,"Splinters","OmenBits"+side);
            var rill=new Shape();
            for(int n=0;n<15;n++){
                float offset=n*PI*2/15;
                rill.Surface(6,2,n%3==0?bright:2,(u,v)=>{
                    float a=offset+u*.282f;
                    float d=.94f+.036f*Sin(u*PI)*v;
                    return new V(Cos(a)*d,.013f*v,Sin(a)*d);
                });
            }
            rill.Bake(signs,"Rill","OmenRill"+side);
            foreach(Transform tr in signs)tr.gameObject.SetActive(false);
        }
    }
}
