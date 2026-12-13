using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace Luma {
    public static partial class ReefMaker {
        static void Mantle(Transform rig,int side){
            var anatomy=rig.Find("Anatomy");
            if(anatomy.Find("Carapace"))return;
            var plates=new Shape();int tint=side==0?3:9;
            for(int j=0;j<4;j++){
                float z=.123f-.098f*j;
                float w=.228f-.017f*j;
                float h=.231f-.019f*j;
                for(int k=0;k<3;k++){
                    int c=k==0?0:k==1?tint:2;
                    float bias=k*.003f;
                    plates.Surface(17,5,c,(u,v)=>{
                        float a=PI*(.5f+1.16f*(u-.5f));
                        float r=1-.15f*v+.05f*Sin(v*PI);
                        float d=k==0?v:k==1?v*.70f:.84f+v*.06f;
                        return new V((w*r+bias)*Cos(a),.047f+(h*r+bias)*Sin(a),z-d*.121f-.06f*Sin(a));
                    });
                }
                plates.Ball(2,0,.062f+h,z-.09f,.018f,.014f,.051f,0,8);
            }
            plates.Bake(anatomy,"Carapace","ScaleArmor"+side);
            var tail=new Shape();
            for(int i=0;i<5;i++){
                float a=(i-2)*.47f;
                tail.Arc(i%2==0?tint:2,v=>new V(Sin(a)*v*.209f,Sin(v*PI)*.027f,-Cos(a)*v*.225f),.008f);
                tail.Ball(i%2==0?8:2,Sin(a)*.209f,0,-Cos(a)*.225f,.016f,.017f,.037f,0,7);
            }
            tail.Bake(anatomy,"PulseFan","PulseFan"+side);
        }
        static void PoolPlants(Transform garden){
            if(garden.Find("TideLily"))return;
            var gem=new Shape();
            for(int j=0;j<11;j++){
                float t=PI*(j+.4f)/11;float w=.05f+.017f*Cos(j*9);
                V center=new V(.444f*Cos(t),.005f,.336f*Sin(t));
                for(int k=0;k<8;k++){
                    float a=k*PI/4+t;
                    V lateral=new V(Cos(a),0,Sin(a));
                    V side=new V(-Sin(a),0,Cos(a));
                    gem.Surface(4,6,k%2==0?3:11,(u,v)=>center+w*(lateral*v+
                        V.up*(.87f*v*v+.18f*Sin(u*PI))+.287f*side*Sin(PI*v)*(2*u-1)));
                }
                gem.Ball(2,center.x,.026f,center.z,.014f,.031f,.014f,0,7);
            }
            gem.Bake(garden,"TideLily");
            var pattern=new Shape();
            for(int j=1;j<=6;j++){
                float r=.065f*j;
                for(int k=0;k<5;k++){
                    float a=1.2566f*k+.215f*j;
                    pattern.Arc(j%2==0?3:11,v=>new V(r*Cos(a+v),.002f,.78f*r*Sin(a+v)),.00096f);
                }
            }
            pattern.Bake(garden,"PoolVeins");
        }
        static void StarTargets(Transform garden){
            // The exposed hit area includes the moving halo. Bake it for PICO Spatial.
            for(int j=0;j<5;j++){
                var star=garden.Find("Fruit"+j);
                if(!star.TryGetComponent<BoxCollider>(out var pad))pad=star.gameObject.AddComponent<BoxCollider>();
                pad.size=new V(.132f,.128f,.08f);
            }
        }
        static void BakeGarden(Transform world){
            var root=world.parent;
            for(int i=0;i<2;i++)Mantle(world.Find("Forum/Runner"+i),i);
            if(root.Find("TideDesk")){
                Mantle(root.Find("Garden/Cub"),0);
                PoolPlants(root.Find("Garden"));StarTargets(root.Find("Garden"));AddVisitors(root);
                return;
            }
            var desk=Node(root,"TideDesk");
            var saved=screen;screen=Mat("Garden");Transparent(screen);
            for(int i=0;i<24;i++){
                Plate(desk,"Key"+i,"TideKey"+i,.147f,.037f,512*(i%4),128*(i/4),512,128);
                var key=desk.GetChild(i);
                key.gameObject.AddComponent<BoxCollider>().size=new V(.148f,.046f,.024f);
                key.gameObject.SetActive(false);
            }
            var notes=Node(desk,"Notes");
            for(int i=0;i<20;i++){
                Plate(notes,"Tag"+i,"TideNote"+i,.736f,.092f,1024*(i%2),768+128*(i/2),1024,128);
                notes.GetChild(i).gameObject.SetActive(false);
            }
            notes.gameObject.SetActive(false);
            screen=saved;
            var garden=Node(root,"Garden");
            var pet=Object.Instantiate(world.Find("Forum/Runner0"),garden,false);
            pet.name="Cub";
            var baseMesh=new Shape();
            // Curved nested lip, gold scale markings and a pool of deep ink.
            baseMesh.Ball(0,0,-.057f,0,.508f,.054f,.397f,0,48);
            baseMesh.Ball(1,0,-.031f,0,.498f,.031f,.386f,0,48);
            for(int i=0;i<5;i++){
                float radius=.49f-i*.015f;
                int n=i;
                baseMesh.Arc(i==0?2:i==1?8:3,u=>new V(Cos(2*PI*u)*radius,-.019f+n*.004f,.78f*Sin(2*PI*u)*radius),i==0?.008f:.0019f);
            }
            for(int i=0;i<64;i++){
                float a=i*PI/32;
                baseMesh.Ball(i%4==0?2:8,.464f*Cos(a),-.004f,.362f*Sin(a),.0034f,.004f,.0034f,0,5);
            }
            baseMesh.Bake(garden,"MoonPool");
            var reeds=new Shape();
            for(int i=0;i<48;i++){
                float a=PI*(i+.25f)/48;
                float x=Cos(a)*.475f,z=.36f*Sin(a);
                float h=.05f+.154f*Pow(Abs(Cos(a)),3)*(.5f+.5f*Sin(i*17));
                float lean=.048f*Cos(i*31);
                reeds.Arc(i%3==0?3:11,v=>new V(x+lean*v*v,h*v-.01f,z+.032f*v),.0022f);
                reeds.Ball(i%5==0?2:8,x+lean,h-.01f,z+.032f,.004f,.012f,.004f,0,5);
            }
            reeds.Bake(garden,"LuminousReeds");
            var fruit=new Shape();
            fruit.Ball(2,0,0,0,.019f,.024f,.019f,0,12);
            fruit.Ball(8,0,.005f,-.011f,.012f,.015f,.012f);
            for(int n=0;n<3;n++)fruit.Ring(n==0?8:2,0,0,0,.032f,.032f,.0017f,n*120,n*120+87,12);
            for(int j=0;j<5;j++)fruit.Bake(garden,"Fruit"+j,"HoneyStar");
            var mote=new Shape();
            mote.Ball(8,0,0,0,.0045f,.0045f,.0045f,0,6);
            mote.Ball(3,-.01f,0,0,.009f,.0018f,.002f,0,5);
            for(int j=0;j<20;j++)mote.Bake(garden,"Drift"+j,"SeedDust");
            var cursor=new Shape();
            cursor.Ball(8,0,0,0,.009f,.009f,.009f);
            cursor.Ring(3,0,0,0,.024f,.024f,.002f);
            cursor.Ring(8,0,0,0,.033f,.033f,.0014f,5,108,18);
            cursor.Bake(garden,"Beacon");
            var shell=new Shape();
            for(int i=0;i<6;i++){
                float a=i*60;
                shell.Ring(i%2==0?8:2,0,0,0,1,1,.012f,a,a+49,18);
            }
            shell.Bake(garden,"MoltingHalo");
            for(int i=0;i<6;i++){
                var light=new Shape();light.Ball(2,0,0,0,.011f,.009f,.011f,0,9);
                light.Bake(garden,"Pearl"+i,"CyclePearl");
            }
            PoolPlants(garden);StarTargets(garden);AddVisitors(root);garden.gameObject.SetActive(false);
        }
    }
}