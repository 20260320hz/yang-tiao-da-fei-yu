using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
namespace Luma
{
    public static partial class ReefMaker
    {
        static void Chambers(Transform world){
            // Combine the fixed architecture of each room into one mesh.
            var lab=new Shape();var arena=new Shape();
            for(int i=0;i<12;i++){
                float a=(i+.5f)*PI/6;
                float x=Sin(a),z=Cos(a);
                if(z>.9f)continue;
                for(int j=0;j<3;j++){
                    float offset=j*.18f-.18f;
                    lab.Arc(j==1?2:7,u=>{
                        float r=5.9f-2.75f*Pow(2*u-1,4);
                        return new V(x*r+z*offset,10*u-4.6f,z*r-x*offset);
                    },j==1?.042f:.125f);
                }
                for(int j=0;j<4;j++){
                    float y=1.63f-.98f*j;
                    var center=Rad(a,5.46f,y);
                    lab.Ball(7,center.x,y,center.z,.22f,.46f,.22f,0,8);
                    lab.Ball(3,center.x-x*.12f,y,center.z-z*.12f,.13f,.35f,.13f,0,7);
                }
                for(int j=0;j<6;j++){
                    float ang=a+j*.052f-.13f;
                    float top=2.1f+1.5f*Sin(ang*14)+Cos(ang*7);
                    float r=9+.64f*j;
                    arena.Surface(6,4,1,(u,v)=>{
                        float w=.42f*(1-Pow(v,5));
                        return Rad(ang,r+v*1.48f,-5+(top+5)*v)+
                            new V(w*Sin(2*PI*u),0,w*Cos(2*PI*u));
                    });
                    var tip=Rad(ang,r+1.48f,top);
                    arena.Ball(4,tip.x,tip.y,tip.z,.047f,.35f,.047f,0,6);
                }
            }
            for(int j=0;j<4;j++){
                float r=4.91f+.17f*j;
                foreach(int sign in new[]{-1,1}){
                    lab.Surface(100,6,j%2==0?7:2,(u,v)=>Rad(u*2*PI,r+.032f*Cos(v*2*PI),sign*(2.38f+.09f*j)+.031f*Sin(v*2*PI)));
                    arena.Surface(112,5,j%2==0?4:14,(u,v)=>Rad(u*2*PI,7+r+.019f*Cos(v*2*PI),
                        sign*(3.2f+.24f*j)+.65f*Cos(u*PI*8)+.024f*Sin(v*2*PI)));
                }
            }
            for(int side=-1;side<2;side+=2){
                for(int j=0;j<2;j++){
                    lab.Arc(j==0?3:2,u=>new V(side*2.4f+.28f*Cos(PI*(j+6*u)),u*4-2,4.65f+.28f*Sin(PI*(j+6*u))),.021f);
                }
                for(int k=0;k<20;k++){
                    float a=PI*.3f*k;
                    lab.Ball(6,side*2.4f+.28f*Cos(a),k*.2f-2,4.65f+.28f*Sin(a),.05f,.05f,.05f,0,6);
                }
            }
            lab.Bake(world,"Atrium");
            arena.Bake(world,"Stadium");
            var moon=new Shape();
            moon.Ball(1,0,0,0,2.66f,2.66f,.38f,0,42);
            for(int j=0;j<5;j++)moon.Ring(j%2==0?9:4,0,0,-.46f,2.69f+j*.106f,2.69f+j*.106f,.024f,0,360,120);
            for(int j=0;j<48;j++){
                float a=PI*j/24;
                moon.Ball(j%4==0?2:9,3.37f*Cos(a),3.37f*Sin(a),-.37f,j%4==0?.25f:.1f,.022f,.024f,7.5f*j,6);
            }
            moon.Bake(world,"Moon");
        }
        public static void RebuildVoyage(){
            var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if(!Application.isBatchMode || scene.path!="Assets/Scenes/FirstLight.unity")throw new System.InvalidOperationException();
            MakeVoyage(Object.FindFirstObjectByType<FirstLight>().transform);
            AddTouchTargets(Object.FindFirstObjectByType<FirstLight>().transform);
        }
        static void MakeVoyage(Transform root)
        {
            var story=root.GetComponent<FirstLight>();
            string[] clips={"Nursery","Current","feed","heart","cast","hit","win","loss"};
            story.music=new AudioClip[clips.Length];
            for(int i=0;i<clips.Length;i++)
                story.music[i]=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Reef/"+clips[i]+".wav");
            var old=root.Find("Voyage");
            if(old)Object.DestroyImmediate(old.gameObject);
            var world=Node(root,"Voyage");
            cache=new Dictionary<string,Mesh>();
            silk=AssetDatabase.LoadAssetAtPath<Material>(Dir+"Silk.mat");
            Chambers(world);
            screen=Mat("LabType");
            Transparent(screen);
            void Text(Transform parent,int n){
                Plate(parent,"Tag"+n,"Tag"+n,.49f,.245f,n%4*512,n/4*256,512,256);
                parent.GetChild(parent.childCount-1).gameObject.SetActive(false);
            }
            var title=Node(world,"Title");
            for(int i=9;i<20;i++)Text(title,i);
            Text(title,31);
            var profile=Node(world,"Profile");
            for(int i=0;i<7;i++)Text(profile,i==6?27:20+i);
            TraitGauges(world);
            var disc=new Shape();
            for(int i=0;i<5;i++){
                float r=1-.055f*i;
                disc.Ring(i%2==0?2:3,0,0,0,r,r,.005f,0,360,96);
            }
            for(int i=0;i<60;i++){
                float a=i*PI/30;
                disc.Ball(i%5==0?2:6,.844f*Cos(a),.844f*Sin(a),0,i%5==0?.035f:.014f,.004f,.005f,i*6,6);
            }
            for(int i=0;i<6;i++){
                float a=i*PI/3;
                disc.Ring(3,.38f*Cos(a),.38f*Sin(a),0,.38f,.38f,.003f);
            }
            disc.Bake(world,"Dais");
            var rival=Object.Instantiate(root.Find("Aster").gameObject,world,false);
            rival.name="Rival";
            var crimson=new Material(root.Find("Aster/Mantle").GetComponent<MeshRenderer>().sharedMaterial);
            crimson.SetColor("_BaseColor",new Color(1,.33f,.55f,1));
            string path=Dir+"Scarlet.mat";
            var oldMat=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!oldMat){AssetDatabase.CreateAsset(crimson,path);oldMat=crimson;}
            else Object.DestroyImmediate(crimson);
            foreach(var r in rival.GetComponentsInChildren<MeshRenderer>(true))r.sharedMaterial=oldMat;
            for(int side=0;side<2;side++){
                SpawnDetails(world,side);
                var opt=Node(world,"Option"+side);
                opt.gameObject.AddComponent<BoxCollider>().size=new V(.516f,.336f,.09f);
                for(int i=0;i<9;i++)Text(opt,i);
                Text(opt,26);Text(opt,19);
                for(int n=28;n<=30;n++)Text(opt,n);
                var bar=new Shape();
                bar.Ball(side==0?3:4,0,0,0,.53f,.023f,.023f);
                bar.Bake(world,"Health"+side);
                var mantle=Node(world,"Halo"+side);
                for(int kind=0;kind<3;kind++){
                    var ornament=new Shape();
                    int color=kind==0?3:kind==1?2:4;
                    ornament.Ring(color,0,0,0,.84f,.84f,.016f);
                    for(int j=0;j<12;j++){
                        float a=PI*j/6;
                        ornament.Ball(color,.88f*Cos(a),.88f*Sin(a),0,kind==2?.22f:.097f,
                            kind==1?.114f:.026f,.028f,j*30+(kind==0?57:0),8);
                    }
                    ornament.Bake(mantle,"Bloom"+kind);
                }
                var token=Node(opt,"Sample",new V(0,.172f,0));
                for(int k=0;k<3;k++){
                    int col=k==0?3:k==1?2:4;
                    var gem=new Shape();
                    gem.Ring(col,0,0,0,.052f,.052f,.0026f);
                    gem.Ball(col,0,0,0,.022f,.042f,.022f,0,7);
                    gem.Bake(token,"Gene"+k);
                }
            }
            var records=Node(world,"Records");
            screen=AssetDatabase.LoadAssetAtPath<Material>(Dir+"Console.mat");
            for(int j=0;j<2;j++){
                float x=j==0?-.29f:.07f;
                Plate(records,"Prefix"+j,"Prefix"+j,.128f,.048f,128*j,2000,128,48);
                records.GetChild(records.childCount-1).localPosition=new V(x,0,0);
                for(int k=0;k<3;k++){
                    var slot=Node(records,"Slot"+j+k,new V(x+.09f+.04f*k,0,0));
                    for(int n=0;n<10;n++){
                        var digit=Node(slot,"Num"+n);
                        digit.gameObject.AddComponent<MeshFilter>().sharedMesh=AssetDatabase.LoadAssetAtPath<Mesh>(Dir+"Num"+n+".asset");
                        digit.gameObject.AddComponent<MeshRenderer>().sharedMaterial=screen;
                    }
                }
            }
            AddResonance(world);
            world.gameObject.SetActive(false);
        }
    }
}
