using UnityEngine;
using V=UnityEngine.Vector3;
using static UnityEngine.Mathf;
namespace Luma {
    public static partial class ReefMaker {
        static void Pantry(Transform root){
            var mat=Mat("Glaze");
            var wild=root.Find("Wilds");
            if(wild.Find("Pantry"))Object.DestroyImmediate(wild.Find("Pantry").gameObject);
            var tray=Node(wild,"Pantry");
            for(int i=0;i<6;i++){
                var m=new Shape();
                void Pod(int c,float x,float y,float w,float h,float z=0,float d=.041f,float tilt=0){
                    m.Ball(c,x,y,z,w,h,d,tilt,12);
                }
                switch(i){
                    case 0: // Tiny piano keyboard
                        Pod(4,0,0,.209f,.097f);
                        for(int k=-3;k<=3;k++){
                            Pod(k==0?6:11,.042f*k,0,.021f,.064f,-.037f,.016f);
                            if(k!=3 && k!=-1 && k!=1)Pod(4,.042f*k+.021f,.027f,.011f,.035f,-.057f,.01f);
                        }
                        break;
                    case 1:
                        Pod(10,0,-.01f,.087f,.143f,0,.081f);
                        Pod(11,0,.105f,.081f,.017f,0,.075f);
                        m.Arc(13,t=>new V(.021f+.077f*t*t,.09f+.117f*t,0),.012f);
                        Nova(m,7,new V(0,0,-.085f),.058f,24);
                        for(int k=0;k<4;k++)Pod(13,-.028f*k,.107f+.025f*k,.013f,.014f);
                        break;
                    case 2:
                        Spindle(m,7,new V(-.156f,.107f,0),new V(-.094f,-.214f,0),new V(.152f,.081f,0),.036f,.024f,1.14f,12,15);
                        m.Arc(7,t=>new V(-.139f+.28f*t,-.049f+.46f*(t-.5f)*(t-.5f),0),.04f);
                        Pod(4,-.154f,.107f,.023f,.021f);Pod(8,.155f,.083f,.021f,.033f,0,.016f,-24);break;
                    case 3:
                        Pod(8,0,.04f,.057f,.123f);Pod(10,0,-.103f,.099f,.059f,0,.081f);
                        Pod(15,0,-.066f,.11f,.02f,0,.085f);
                        for(int side=-1;side<=1;side+=2){
                            Pod(8,side*.066f,.047f,.039f,.079f,0,.039f,-48*side);
                            for(int k=0;k<3;k++)Pod(11,side*.04f,k*.046f,.008f,.017f,-.045f,.008f,side*17);
                        }
                        Nova(m,6,new V(.02f,.153f,0),.05f,25);break;
                    case 4:
                        Pod(4,0,-.14f,.123f,.023f);
                        m.Arc(9,t=>new V(.047f*Sin(PI*t),-.139f+.23f*t,0),.016f);
                        Pod(7,-.036f,.076f,.093f,.052f,0,.075f,26);
                        Pod(11,-.068f,.044f,.046f,.042f,-.034f);
                        for(int k=0;k<3;k++)Nova(m,7,new V(-.115f+.033f*k,-.048f+.048f*k,0),.018f,12);
                        break;
                    case 5:
                        Pod(10,0,0,.148f,.076f);Pod(11,0,-.047f,.163f,.036f);
                        Pod(10,.077f,.052f,.069f,.081f);
                        for(int k=0;k<3;k++)Pod(11,-.063f+.04f*k,.043f+.02f*k,.012f,.028f,-.059f,.014f,18);
                        for(int j=0;j<2;j++)Leaf(m,7,new V(.118f,.005f,0),new V(.209f,.069f+.061f*j,0),.027f,.013f,12);break;
                }
                var item=m.Bake(tray,"Snack"+i,"PantryItem"+i,mat);
                item.gameObject.AddComponent<SphereCollider>().radius=.21f;
            }
            tray.gameObject.SetActive(false);
            var stage=root.Find("Voyage/Forum");
            if(stage.Find("Weather"))Object.DestroyImmediate(stage.Find("Weather").gameObject);
            var feature=Node(stage,"Weather");
            for(int kind=1;kind<=3;kind++){
                var arch=Node(feature,"Set"+kind);
                int col=kind==1?9:kind==2?13:7;
                var band=new Shape();band.Ring(col,0,0,0,2.04f,2.04f,.018f,0,360,56);
                band.Bake(arch,"Boundary","PantryRing"+kind,mat).localRotation=Quaternion.Euler(90,0,0);
                var s=new Shape();
                if(kind==1){
                    s.Ball(11,0,0,0,.163f,.161f,.162f);
                    for(int u=0;u<4;u++)s.Ball(9,.084f*Cos(u*2),.093f*Sin(2*u),-.125f,.035f,.034f,.023f);
                }else if(kind==2){
                    s.Ring(13,0,0,0,.085f,.085f,.011f,0,360,12);
                    s.Ball(11,-.038f,.047f,0,.023f,.017f,.015f);
                }else Charm(s,2);
                for(int n=0;n<16;n++)s.Bake(arch,"Visitor"+n,"PantryStorm"+kind,mat);
                arch.gameObject.SetActive(false);
            }
            feature.gameObject.SetActive(false);
        }
    }
}
