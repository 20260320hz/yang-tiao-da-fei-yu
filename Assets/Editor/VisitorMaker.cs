using UnityEditor;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
namespace Luma {
    public static partial class ReefMaker {
        static void Miniature(Transform arena){
            if(arena.Find("ReplayStand"))return;
            float r=CurrentPhysics.RingRadius*1.02f;
            var stand=Node(arena,"ReplayStand");
            var sand=new Shape();
            sand.Surface(96,1,0,(u,v)=>new V(r*v*Cos(u*PI*2),0,r*v*Sin(u*PI*2)),
                (u,v)=>new Vector2(.5f+.431f*v*Cos(u*PI*2),.5f+.431f*v*Sin(u*PI*2)));
            var material=arena.Find("SunDisk").GetComponent<MeshRenderer>().sharedMaterial;
            sand.Bake(stand,"Sand","ReplaySand",material);
            var side=new Shape();
            void Ring(float a,float b,float h,float y,int tint){
                side.Surface(96,1,tint,(u,v)=>new V(Cos(u*PI*2)*Lerp(a,b,v),Lerp(h,y,v),Sin(u*PI*2)*Lerp(a,b,v)));
            }
            Ring(r,r+.048f,0,-.041f,2);
            Ring(r+.048f,r-.036f,-.041f,-.174f,0);
            Ring(r-.036f,r-.074f,-.174f,-.208f,3);
            Ring(r-.074f,0,-.208f,-.233f,1);
            for(int i=0;i<48;i++){
                float a=i*PI/24,d=r+.026f;
                side.Ball(i%4==0?8:2,d*Cos(a),-.093f,d*Sin(a),.021f,i%4==0?.052f:.024f,.021f,0,6);
            }
            side.Bake(stand,"Lip","ReplayLip");
            stand.gameObject.SetActive(false);
        }
        static void AddVisitors(Transform root){
            BindScore(root.GetComponent<FirstLight>());
            Miniature(root.Find("Voyage/Forum"));
            for(int side=0;side<2;side++){
                Telegraphs(root.Find("Voyage/Forum/Runner"+side),side);
                BroadcastMedal(root.Find("Voyage"),side);
            }
            var garden=root.Find("Garden");
            var desk=root.Find("TideDesk/Notes");
            if(!desk.Find("Tag20")){
                var saved=screen;screen=Mat("Arrival");Transparent(screen);
                for(int i=0;i<32;i++){
                    Plate(desk,"Tag"+(i+20),"ArrivalNote"+i,.736f,.092f,1024*(i%2),128*(i/2),1024,128);
                    desk.GetChild(i+20).gameObject.SetActive(false);
                }
                screen=saved;
            }
            if(garden.Find("Visitors"))return;
            var visit=Node(garden,"Visitors");
            var current=Node(visit,"Current");
            var ray=Node(visit,"Drifter");
            var core=new Shape();
            // Pearl belly, indigo back, curled horn tips and gilded lateral line.
            core.Ball(6,0,0,.016f,.152f,.084f,.32f,0,24);
            core.Ball(1,0,.019f,.008f,.159f,.093f,.309f,0,26);
            core.Ball(3,0,.063f,.002f,.112f,.059f,.228f,0,16);
            for(int k=0;k<2;k++){
                float s=k==0?1:-1;
                core.Arc(2,t=>new V(s*(.142f+.05f*Sin(t*PI*1.52f)),.002f+.053f*t,.118f+.27f*t),.011f);
                core.Ball(0,s*.102f,.018f,.213f,.035f,.037f,.046f,0,12);
                core.Ball(2,s*.112f,.025f,.234f,.027f,.029f,.031f,0);
                core.Ball(1,s*.114f,.024f,.252f,.015f,.022f,.018f);
                core.Ball(8,s*.124f,.032f,.262f,.008f,.008f,.009f);
                core.Arc(2,t=>new V(s*.16f*Sin(t*PI),.006f+.012f*Sin(PI*4*t),.298f-.586f*t),.007f);
                for(int j=0;j<7;j++){
                    float a=.42f+j*.31f;
                    core.Ball(j%2==0?2:8,s*.106f*Sin(a),.083f+.016f*Sin(a),Cos(a)*.21f,.008f,.009f,.012f,0,6);
                }
                var fin=new Shape();
                V Wing(float u,float v){
                    float f=Pow(Max(0,1-u),.65f);
                    return new V(s*(.079f+.63f*u),.04f+.08f*Sin(u*PI)-.065f*u+.034f*Sin(PI*v)*f,
                        .214f-.383f*u-.103f*u*u-.445f*f*v+.017f*Sin(18*u)*v);
                }
                for(int n=0;n<4;n++){
                    float a=n==0?0:n==1?.047f:n==2?.37f:.936f;
                    float b=n==0?.047f:n==1?.37f:n==2?.936f:1;
                    fin.Surface(20,6,n==0?2:n==1?3:n==2?0:6,(u,v)=>Wing(u,Lerp(a,b,v)));
                }
                for(int j=0;j<8;j++){
                    float a=.035f+.116f*j;
                    fin.Arc(j%2==0?2:11,t=>Wing(a+.118f*t,t)+V.up*.003f,.0038f);
                    fin.Ball(8,.0f+s*(.09f+.63f*a),.052f+.08f*Sin(PI*a)-.065f*a,.153f-.38f*a-.103f*a*a,.008f,.014f,.014f,0,6);
                }
                fin.Bake(ray,"Wing"+k,"CrescentWing"+k);
            }
            core.Bake(ray,"Hull","CrescentHull");
            var ribbon=new Shape();
            for(int i=-1;i<=1;i++){
                int sign=i;
                ribbon.Arc(i==0?2:3,t=>new V(.076f*sign*t,.072f*Sin(t*6),-.68f*t),.006f);
                ribbon.Ball(2,.076f*i,-.021f,-.68f,.015f,.015f,.04f);
            }
            ribbon.Bake(ray,"Pennant","MantaPennant",pos:new V(0,0,-.226f));
            var alarm=new Shape();
            for(int k=0;k<12;k++){
                int i=k;
                alarm.Surface(6,3,k%2==0?4:9,(u,v)=>{
                    var a=(i+u*.94f)*PI/6;
                    float d=.137f+.04f*v;
                    return new V(Cos(a)*d,.004f+.014f*v,Sin(a)*d);
                });
                alarm.Arc(9,t=>new V(.163f*Cos(i*PI/6),.003f+t*.21f,.163f*Sin(i*PI/6)),.0019f);
            }
            alarm.Bake(visit,"Warning","SparkCage");
            var orb=new Shape();
            for(int j=0;j<4;j++){
                int i=j;
                orb.Arc(j%2==0?9:4,t=>new V(.054f*Cos(i*PI/2+7*t),-.128f*t,.054f*Sin(i*PI/2+7*t)),.003f);
            }
            orb.Ball(9,0,.0f,0,.058f,.05f,.058f,0,14);
            orb.Ball(2,0,.017f,0,.04f,.045f,.04f);
            orb.Ring(8,0,0,0,.065f,.065f,.002f,210,427);
            orb.Bake(visit,"Spark","SparkBell");
            var bud=new Shape();
            for(int j=0;j<8;j++){
                float angle=j*PI/4;
                bud.Surface(4,6,j%2==0?14:5,(u,v)=>{
                    float a=angle+(u-.5f)*.88f*Sin(PI*v);
                    return new V(Cos(a)*v*.077f,.071f*v*v+.014f*Sin(PI*u),Sin(a)*v*.077f);
                });
            }
            bud.Ball(2,0,.036f,0,.02f,.043f,.02f);
            var bloom=new Shape();
            bloom.Ball(8,0,.062f,0,.019f,.026f,.019f);
            for(int j=0;j<3;j++)bloom.Ring(3,0,.065f,0,.055f,.054f,.002f,j*120,j*120+95,8);
            for(int j=0;j<3;j++){
                var flower=bud.Bake(visit,"Flower"+j,"TorchFlower");
                bloom.Bake(flower,"Lit","TorchCrown");
            }
            var moon=new Shape();
            for(int j=0;j<8;j++)moon.Ring(j%2==0?2:6,0,0,0,.154f,.154f,.0035f,j*45,j*45+38,9);
            moon.Bake(visit,"Halo","LunarGate");
            var star=new Shape();
            star.Ball(2,0,0,0,.007f,.007f,.022f,0,7);
            star.Ball(8,0,0,.014f,.004f,.005f,.014f,0,6);
            for(int i=0;i<16;i++)star.Bake(current,"Wake"+i,"LuminousWake");
            var minute=new Shape();minute.Ball(0,0,0,0,.17f,.004f,.006f,0,12);
            minute.Bake(visit,"Track","SignalTrack");
            var elapsed=new Shape();elapsed.Ball(2,0,0,0,.17f,.004f,.006f,0,12);
            elapsed.Bake(visit,"Sand","SignalTime");
            visit.gameObject.SetActive(false);
        }
    }
}
