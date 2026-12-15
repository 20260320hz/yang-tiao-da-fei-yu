using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace Luma
{
    public static partial class ReefMaker
    {
        // Single static draw per building layer. Architecture wraps behind the player.
        static void Forum(Transform world){
            var stage=Node(world,"Forum");
            Material stone=Mat("CourtStone"),sand=Mat("SunCourt"),shade=Mat("PawShade");
            Transparent(shade);
            var ground=new Shape();
            float extent=CurrentPhysics.RingRadius/.846f;
            ground.Surface(1,1,0,(u,v)=>new V((2*u-1)*extent,0,(2*v-1)*extent),(u,v)=>new Vector2(u,v));
            ground.Bake(stage,"SunDisk",mat:sand);
            var s=new Shape();
            void Sheet(int c,int n,System.Func<float,float,V> f,float dark,float light){
                s.Surface(n,1,c,f,(u,v)=>new Vector2(Lerp(dark,light,v), (c+.5f)/16f));
            }
            void Band(float r,float y,float r2,float y2,int c,float low=.24f,float high=.74f){
                Sheet(c,96,(u,v)=>Rad(2*PI*u,Lerp(r,r2,v),Lerp(y,y2,v)),low,high);
            }
            Band(2.184f,-.014f,6.7f,-.014f,0);
            Band(2.184f,-.01f,2.20f,.06f,1);
            Band(2.20f,.06f,2.22f,.075f,2);
            Band(2.22f,.075f,2.36f,.075f,9);
            Band(2.36f,.075f,2.36f,0,0);
            for(int j=0;j<7;j++){
                float r=3.92f+.297f*j,y=.154f*j;
                Band(r,y-.02f,r,y+.157f,7,.12f,.57f);
                Band(r,y+.157f,r+.297f,y+.157f,1,.64f,.24f);
                Band(r-.006f,y+.14f,r-.006f,y+.159f,5);
            }
            Band(5.996f,1.04f,6.13f,1.285f,0);Band(5.99f,1.16f,5.99f,1.19f,2);
            Band(5.926f,1.24f,6.35f,1.28f,6);
            for(int j=0;j<32;j++){
                float a=j*PI/16;
                int cloth=j%4<2?3:4;
                Sheet(j%2==0?9:0,1,(u,v)=>Rad(a+u*PI/16,2.36f+1.55f*v,.001f),.18f,.6f);
                Sheet(2,1,(u,v)=>Rad(a+.006f*u,2.36f+1.56f*v,.003f),.31f,.79f);
                Sheet(2,1,(u,v)=>Rad(a+.009f*u,2.2f+v*.16f,.076f),.43f,.81f);
                if(j%2==1)continue;
                float h=1.74f+.38f*Cos(a*4);
                var stand=Rad(a,4.02f,0);
                s.Surface(7,1,2,(u,v)=>stand+Rad(2*PI*u,.021f,h*v));
                s.Ball(2,stand.x,h,stand.z,.05f,.13f,.05f,0,7);
                V Fabric(float u,float v)=>Rad(a+.14f*u,4.02f+.13f*Sin(u*7+v),h-.11f-.67f*v-.23f*u-.17f*v*Sin(PI*u));
                s.Surface(10,3,cloth,Fabric,(u,v)=>new Vector2(.58f+.29f*Sin(9*u+v), (cloth+.5f)/16));
                Sheet(2,10,(u,v)=>Fabric(u,.875f+.037f*v)*.998f,.47f,.95f);
                Sheet(2,6,(u,v)=>Fabric(.49f+(u-.5f)*.34f*Sin(PI*v),.13f+v*.56f)*.997f,.54f,.98f);
            }
            s.Bake(stage,"Terraces",mat:stone);
            for(int tier=0;tier<2;tier++){
                s=new Shape();
                float y=1.285f+1.92f*tier,r=6.23f+.23f*tier;
                int bays=tier==0?24:32;
                float half=PI/bays;
                float spring=tier==0?.94f:.80f;
                float cap=tier==0?1.84f:1.56f;
                for(int j=0;j<bays;j++){
                    float a=2*half*j,ang=a-half;
                    float sun=.51f+.22f*Sin(ang+.6f);
                    float width=half*.75f;
                    Sheet(5,1,(u,v)=>Rad(ang+(u-.5f)*(half-width)*2,r,y+v*cap),.22f,sun+.17f);
                    s.Surface(10,1,6,(u,v)=>Rad(ang,r-.065f,y+v*(spring+.04f))+Rad(u*PI*2,.116f,0),
                        (u,v)=>new Vector2(.47f+.25f*Cos(u*PI*2)+.12f*v,(6.5f)/16));
                    for(int k=0;k<2;k++){
                        float h=y+k*spring;
                        s.Surface(8,1,k==0?1:2,(u,v)=>Rad(ang,r-.065f,h+v*.106f)+Rad(u*PI*2,.17f,0));
                    }
                    V Arch(float u,float offset,float depth){
                        float q=PI*u;
                        return Rad(a+Cos(q)*(width+offset/r),r+depth,y+spring+Sin(q)*(width*r+offset));
                    }
                    Sheet(5,12,(u,v)=>V.Lerp(Arch(u,0,0),Rad(a+Cos(u*PI)*width,r,y+cap),v),.36f,sun+.15f);
                    Sheet(0,12,(u,v)=>Arch(u,0,v*.52f),.42f,.06f);
                    for(int k=0;k<9;k++){
                        int segment=k;
                        Sheet(k==4?2:6,2,(u,v)=>Arch((segment+.96f*u)/9, .11f*v,-.025f),sun-.15f,sun+.2f);
                    }
                    foreach(int sign in new[]{1,-1})
                        Sheet(0,1,(u,v)=>Rad(a+sign*width,r+u*.52f,y+spring*v),.11f,.41f);
                    if(tier==0 && j%6==0){
                        var lamp=Rad(ang,r-.31f,y+spring);
                        s.Ball(2,lamp.x,lamp.y,lamp.z,.17f,.14f,.17f);
                        s.Ball(8,lamp.x,lamp.y+.21f,lamp.z,.086f,.27f,.086f);
                    }
                }
                Band(r-.22f,y+cap-.065f,r-.22f,y+cap+.077f,1);
                Band(r-.22f,y+cap,r-.23f,y+cap+.046f,2);
                Band(r-.22f,y+cap+.079f,r+.82f,y+cap+.079f,6);
                s.Bake(stage,"Arcade"+tier,mat:stone);
            }
            s=new Shape();var rng=new System.Random(391);
            for(int j=0;j<860;j++){
                float a=(float)rng.NextDouble()*2*PI;
                int row=j%6;
                var p=Rad(a,4.07f+.297f*row,.24f+row*.154f+.065f*(float)rng.NextDouble());
                int color=j%12==0?8:j%7==0?2:j%3==0?1:7;
                Sheet(color,2,(u,v)=>p+Rad(a+PI*.5f,.13f*(u-.5f)*(1-.53f*v),v*.108f-.028f),.06f,.74f);
                Sheet(j%9==0?2:0,2,(u,v)=>p+Rad(a+PI*.5f,.064f*(u-.5f),v*.058f+.082f-.023f*Abs(2*u-1)),.1f,.81f);
            }
            s.Bake(stage,"Gallery",mat:stone);
            s=new Shape();
            // Silk canopies and brass chains hang above the upper walkway.
            for(int k=0;k<16;k++){
                float az=k*PI/8;
                int cloth=k%4<2?3:4;
                V Swag(float u,float v)=>Rad(az+u*PI/8,6.08f-.27f*Sin(u*PI),
                    3.276f-(.36f+.21f*v)*Sin(u*PI)-v*.106f);
                s.Surface(16,3,cloth,Swag,(u,v)=>new Vector2(.48f+.23f*Sin(11*u*PI+v), (cloth+.5f)/16));
                Sheet(2,16,(u,v)=>Swag(u,.955f+v*.072f)*.999f,.51f,.93f);
                var gem=Swag(.5f,1);
                s.Ball(2,gem.x,gem.y-.066f,gem.z,.053f,.119f,.053f,0,7);
            }
            s.Bake(stage,"Bunting",mat:stone);
            for(int i=0;i<2;i++)Runner(stage,i,shade,stone);
            BakeBroadcast(world);BakeGarden(world);AddRange(world.parent);AddLife(world.parent);AddFestival(stage);
        }
        static void Runner(Transform parent,int id,Material shade,Material stone){
            var rig=Node(parent,"Runner"+id);
            int fur=id==0?11:4,edge=id==0?3:9,dark=id==0?0:1;
            // Tapered animated tufts, whiskers and horns with a stable cross-section.
            void Tuft(Shape mesh,int c,V start,V mid,V tip,float baseWidth,float depth){
                mesh.Surface(8,8,c,(u,v)=>{
                    V root=V.LerpUnclamped(start,mid,v),end=V.LerpUnclamped(mid,tip,v);
                    V tangent=(end-root).normalized,x=V.Cross(tangent,V.up).normalized;
                    if(x.sqrMagnitude<.2f)x=V.right;
                    V normal=V.Cross(x,tangent);
                    return V.LerpUnclamped(root,end,v)+(.82f+.3f*Sin(v*PI))*(1-v*v)*
                        (x*(baseWidth*Cos(2*PI*u))+normal*(depth*Sin(2*PI*u)));
                });
            }
            var body=new Shape();
            body.Ball(dark,0,.01f,0,.142f,.151f,.288f,0,24);
            body.Ball(fur,0,.025f,-.17f,.148f,.137f,.166f,0,18);
            body.Ball(fur,0,.053f,.134f,.168f,.174f,.174f,0,20);
            body.Ball(6,0,-.014f,.182f,.119f,.136f,.138f,0,17);
            for(int j=0;j<5;j++){
                float z=.133f-.063f*j;
                Tuft(body,j%2==0?edge:fur,new V(0,.15f,z),new V(0,.255f-.018f*j,z-.073f),new V(0,.275f-.018f*j,z-.216f),.047f,.032f);
            }
            foreach(int k in new[]{-1,1}){
                for(int j=0;j<4;j++){
                    float y=.12f-j*.052f;
                    Tuft(body,j==0?2:j%2==0?edge:dark,new V(.122f*k,y,.18f),
                        new V(.214f*k,y+.025f,.01f),new V(.174f*k,y+.061f,-.155f+.023f*j),.034f,.043f);
                }
                body.Ball(2,.169f*k,.065f,.125f,.026f,.062f,.062f);
                body.Ball(edge,.185f*k,.065f,.125f,.022f,.046f,.046f);
            }
            body.Bake(rig,"Coat","Coat"+id);
            var head=new Shape();
            head.Ball(fur,0,0,0,.155f,.148f,.151f,0,20);
            head.Ball(6,0,-.061f,.082f,.128f,.083f,.117f,0,16);
            head.Ball(dark,0,-.041f,.182f,.046f,.029f,.031f);
            head.Ball(2,0,.084f,.117f,.031f,.048f,.022f);
            head.Ball(edge,0,.084f,.133f,.018f,.033f,.011f);
            var eyes=new Shape();
            foreach(int k in new[]{-1,1}){
                Tuft(head,dark,new V(.083f*k,.08f,-.011f),new V(.154f*k,.176f,-.068f),new V(.158f*k,.242f,-.145f),.062f,.048f);
                Tuft(head,edge,new V(.093f*k,.114f,.021f),new V(.152f*k,.184f,-.026f),new V(.157f*k,.224f,-.115f),.036f,.019f);
                Tuft(head,2,new V(.055f*k,.117f,.026f),new V(.066f*k,.195f,-.025f),new V(.074f*k,.242f,-.171f),.028f,.026f);
                Tuft(head,6,new V(.113f*k,-.041f,.063f),new V(.201f*k,-.031f,-.012f),new V(.24f*k,.019f,-.114f),.032f,.048f);
                Tuft(head,2,new V(.051f*k,.027f,.15f),new V(.13f*k,.071f,.108f),new V(.17f*k,.049f,.014f),.016f,.019f);
                eyes.Ball(7,.097f*k,.002f,.108f,.052f,.047f,.041f,k*23,15);
                eyes.Ball(edge,.11f*k,.003f,.131f,.035f,.034f,.026f,k*23);
                eyes.Ball(7,.117f*k,.005f,.142f,.019f,.025f,.019f);
                eyes.Ball(8,.128f*k,.019f,.151f,.009f,.01f,.009f,0,8);
            }
            head.Bake(rig,"Mask","Mask"+id);
            eyes.Bake(rig,"Iris","Iris"+id);
            var brush=new Shape();
            Tuft(brush,fur,V.zero,new V(0,.04f,-.32f),new V(0,.314f,-.487f),.076f,.082f);
            for(int k=-1;k<=1;k++)Tuft(brush,k==0?2:edge,new V(.031f*k,.025f,0),new V(.11f*k,.113f,-.294f),
                new V(.065f*k,.356f-.068f*Abs(k),-.49f),.03f,.029f);
            brush.Bake(rig,"Brush","Brush"+id);
            var shadow=new Shape();
            shadow.Surface(1,1,0,(u,v)=>new V(2*u-1,0,2*v-1),(u,v)=>new Vector2(u,v));
            shadow.Bake(rig,"Shade","SoftContact",shade);
            var dust=new Shape();
            for(int j=0;j<13;j++){
                float theta=j*2.4f;
                float h=.015f+.049f*Abs(Sin(j*1.7f));
                dust.Ball(j%3==0?6:2,.11f*Sin(theta),h,.13f*Cos(theta),.011f,.014f,.012f,0,5);
            }
            dust.Bake(rig,"Dust","CourtDust",stone);
            var upper=new Shape();var lower=new Shape();var paw=new Shape();
            upper.Ball(fur,0,.38f,0,.083f,.69f,.093f,0,12);
            upper.Ball(dark,0,.76f,0,.067f,.45f,.069f,0,11);
            lower.Ball(dark,0,.44f,0,.053f,.71f,.05f,0,12);
            lower.Ball(2,0,.63f,0,.059f,.17f,.056f);
            lower.Ball(edge,0,.77f,0,.055f,.135f,.053f);
            paw.Ball(dark,0,.046f,.016f,.075f,.046f,.092f);
            for(int n=-1;n<=1;n++)paw.Ball(6,.038f*n,.028f,.077f-.02f*Abs(n),.029f,.028f,.047f);
            for(int j=0;j<4;j++){
                var limb=Node(rig,"Leg"+j);
                upper.Bake(limb,"Thigh","Thigh"+id);
                lower.Bake(limb,"Shin","Shin"+id);
                paw.Bake(limb,"Paw","Paw"+id);
                shadow.Bake(limb,"Print","SoftContact",shade);
            }
            Sockets(rig,id);
        }
    }
}
