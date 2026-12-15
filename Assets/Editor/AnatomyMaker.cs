using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
namespace Luma
{
    public static partial class ReefMaker
    {
        // Pre-export every visual socket: the Spatial renderer receives transforms and visibility only.
        public static void AddOrgans(){
            var scene=EditorSceneManager.OpenScene("Assets/Scenes/FirstLight.unity");
            cache=new System.Collections.Generic.Dictionary<string,Mesh>();
            silk=AssetDatabase.LoadAssetAtPath<Material>(Dir+"Silk.mat");
            var world=Object.FindFirstObjectByType<FirstLight>().transform.Find("Voyage");
            for(int side=0;side<2;side++){
                var rig=world.Find("Forum/Runner"+side);
                if(!rig.Find("Anatomy"))Sockets(rig,side);
            }
            BakeBroadcast(world);BakeGarden(world);AddRange(world.parent);AddLife(world.parent);
            AssetDatabase.SaveAssets();
            if(!EditorSceneManager.SaveScene(scene))throw new System.Exception("Scene save failed");
        }
        static void BakeBroadcast(Transform world){
            if(world.Find("Dispatch"))return;
            var saved=screen;
            screen=Mat("Calls");Transparent(screen);
            var ticker=Node(world,"Dispatch");
            for(int id=0;id<32;id++){
                Plate(ticker,"Tag"+id,"Dispatch"+id,.586f,.07325f,(id/16)*1024,(id%16)*128,1024,128);
                ticker.GetChild(id).gameObject.SetActive(false);
            }
            ticker.gameObject.SetActive(false);screen=saved;
            // Reuse the exported head/torso meshes for a world-space close-up without a second camera.
            for(int side=0;side<2;side++){
                var source=world.Find("Forum/Runner"+side);
                var portrait=Node(world,"Closeup"+side);
                void Feature(string path){
                    var original=source.Find(path);
                    var copy=Object.Instantiate(original,portrait,false);
                    copy.name=original.name;
                }
                Feature("Coat");Feature("Mask");Feature("Iris");
                for(int j=1;j<Anatomy.MaxHeads;j++){Feature("Anatomy/Mask"+j);Feature("Anatomy/Iris"+j);}
                for(int j=0;j<Anatomy.MaxWings;j++)Feature("Anatomy/Wing"+j);
                portrait.gameObject.SetActive(false);
            }
        }
        static void Sockets(Transform rig,int id){
            var node=Node(rig,"Anatomy");
            int fur=id==0?11:4,edge=id==0?3:9,dark=id==0?0:1;
            void Copy(string source,Transform parent,string label){
                var t=Object.Instantiate(rig.Find(source),parent,false);t.name=label;
            }
            for(int i=4;i<Anatomy.MaxSupports;i++)Copy("Leg0",node,"Leg"+i);
            for(int j=1;j<Anatomy.MaxHeads;j++){
                Copy("Mask",node,"Mask"+j);Copy("Iris",node,"Iris"+j);
            }
            var link=new Shape();
            link.Ball(dark,0,.5f,0,.081f,.59f,.081f,0,10);
            link.Ball(fur,0,.41f,0,.093f,.34f,.093f,0,12);
            link.Ball(2,0,.53f,0,.094f,.049f,.094f,0,10);
            for(int j=0;j<Anatomy.MaxHeads+Anatomy.MaxTails;j++)
                link.Bake(node,"Joint"+j,"AxialLink"+id);
            var hull=new Shape();
            hull.Ball(dark,0,0,0,.157f,.085f,.13f);
            hull.Ball(fur,0,.067f,-.016f,.167f,.071f,.119f);
            hull.Ball(2,0,.097f,-.036f,.141f,.052f,.061f);
            for(int j=0;j<3;j++)hull.Bake(node,"Belly"+j,"Belly"+id);
            var wheel=new Shape();
            wheel.Ring(dark,0,0,0,.061f,.061f,.024f,0,360,20);
            wheel.Ring(2,0,0,.015f,.046f,.046f,.006f,0,360,18);
            wheel.Ball(edge,0,0,0,.026f,.026f,.027f);
            for(int k=0;k<5;k++){
                float rad=k*PI*.4f;
                wheel.Ball(fur,.038f*Cos(rad),.038f*Sin(rad),0,.033f,.009f,.015f,rad*Rad2Deg,8);
            }
            for(int j=0;j<Anatomy.MaxSupports;j++)wheel.Bake(node,"Wheel"+j,"Roller"+id);
            // A folded fan of swept primary feathers. Mesh is mirrored by reversing the surface parameter.
            for(int side=0;side<2;side++){
                var wing=new Shape();float sign=side==0?-1:1;
                for(int n=0;n<9;n++){
                    float d=n/8f;
                    V start=new V(sign*(.025f+.13f*d),.025f,-.115f*d);
                    V mid=new V(sign*(.39f-.23f*d),.17f-.1f*d,-.01f-.35f*d);
                    V tip=new V(sign*(.545f-.39f*d),.24f-.22f*d,-.108f-.42f*d);
                    V Feather(float u,float v){
                        float angle=sign*u*PI*2;
                        V line=V.LerpUnclamped(V.LerpUnclamped(start,mid,v),V.LerpUnclamped(mid,tip,v),v);
                        float w=Max(.001f,(1-v*v)*(.06f+.015f*Sin(v*PI)));
                        return line+w*(new V(d*sign,0,1-d)*Cos(angle)+V.up*.38f*Sin(angle));
                    }
                    wing.Surface(7,7,n%3==0?edge:fur,Feather);
                    wing.Surface(7,2,n%2==0?2:6,(u,v)=>Feather(u,.77f+.23f*v)+V.up*.001f);
                }
                wing.Arc(2,t=>new V(sign*.41f*t,.035f+.135f*t,-.048f*t),.018f);
                wing.Ball(2,sign*.098f,.052f,0,.058f,.051f,.048f);
                wing.Ball(edge,sign*.098f,.071f,.025f,.044f,.037f,.033f);
                for(int j=side;j<Anatomy.MaxWings;j+=2)wing.Bake(node,"Wing"+j,"FlightFan"+id+side);
            }
            var stamina=new Shape();var bed=new Shape();
            stamina.Ball(2,0,0,0,.53f,.009f,.009f,0,16);
            bed.Ball(0,0,0,0,.535f,.014f,.004f,0,16);
            bed.Bake(node,"Capacity","BreathBed");
            stamina.Bake(node,"Stamina","Breath");
        }
    }
}
