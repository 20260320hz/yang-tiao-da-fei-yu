using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using System.Linq;
using System.Collections.Generic;
using System.IO;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace Luma
{
    public static partial class ReefMaker
    {
        static V Rad(float a,float r,float h)=>new V(Sin(a)*r,h,Cos(a)*r);
        static void Sky(Transform root)
        {
            var s=new Shape();
            s.Surface(112,64,0,(u,v)=>{
                float b=(.5f-v)*PI;
                return Rad(2*PI*(u-.31f),43*Cos(b),43*Sin(b));
            },(u,v)=>new Vector2(u,1-v));
            s.Bake(root,"Horizon",mat:Mat("Solstice"),pos:new V(0,1.52f,0));
            var flock=Node(root,"Drifters");
            for(int k=0;k<7;k++){
                var sparks=new Shape();
                for(int i=0;i<72;i++){
                    float a=2*PI*Repeat(i*.618f,1);
                    var p=Rad(a,2+Sin(i*67),2.7f*Cos(3*i));
                    float r=.004f+.011f*Pow(Abs(Sin(23*i)),6);
                    sparks.Ball(i%5==0?2:6,p.x,p.y,p.z,r,r*1.5f,r,25,4);
                }
                sparks.Bake(flock,"Flock"+k,"DustCloud");
            }
        }
        // Read baked vertex samples through regular UVs for the Spatial Adapter.
        static void Guardian(Transform root)
        {
            ImportCast(root,"Aster","Opal");
        }
        static void ImportCast(Transform root,string actor,string palette)
        {
            var fish=Node(root,actor);
            var seed=root.Find("Seed");
            var opal=Mat(palette);
            var texture=(TextureImporter)AssetImporter.GetAtPath("Assets/Reef/"+palette+".png");
            texture.mipmapEnabled=false;
            texture.filterMode=FilterMode.Bilinear;
            texture.SaveAndReimport();
            using var input=new BinaryReader(File.OpenRead("Tools/"+actor+".meshbin"));
            int count=input.ReadInt32();
            for(int i=0;i<count;i++){
                string name=input.ReadString();
                int n=input.ReadInt32(),nt=input.ReadInt32();
                if(n<1||n>65535||nt<3||nt>400000)throw new IOException(name);
                var vertices=new V[n];var normals=new V[n];var uv=new Vector2[n];var indices=new int[nt];
                V ReadV()=>new V(input.ReadSingle(),input.ReadSingle(),input.ReadSingle());
                var pivot=name switch{
                    "Gaze"=>new V(0,.055f,0),
                    "Train"=>new V(0,.17f,2.2f),
                    "RibbonL"=>new V(-.32f,-.115f,-1.095f),
                    "RibbonR"=>new V(.32f,-.115f,-1.095f),
                    "WingL"=>new V(-.34f,0,0),"WingR"=>new V(.34f,0,0),
                    _=>V.zero
                };
                for(int j=0;j<n;j++){
                    vertices[j]=ReadV()-pivot;normals[j]=ReadV();
                    uv[j]=new Vector2(input.ReadSingle(),input.ReadSingle());
                }
                for(int j=0;j<nt;j++)indices[j]=input.ReadInt32();
                string path=Dir+actor+name+".asset";
                var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if(!mesh){mesh=new Mesh();AssetDatabase.CreateAsset(mesh,path);}else mesh.Clear();
                mesh.name=actor+name;
                mesh.vertices=vertices;mesh.normals=normals;mesh.uv=uv;mesh.triangles=indices;
                mesh.RecalculateBounds();EditorUtility.SetDirty(mesh);
                var obj=Node(name=="Pearl"?seed:fish,name,pivot).gameObject;
                obj.AddComponent<MeshFilter>().sharedMesh=mesh;
                var r=obj.AddComponent<MeshRenderer>();r.sharedMaterial=opal;
                r.receiveShadows=false;r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }
        static void Eclipse(Transform root)
        {
            var gate=Node(root,"Rift",new V(3.7f,5.46f,12));
            var core=new Shape();
            core.Ball(7,0,0,0,2.15f,2.15f,.48f,0,32);
            for(int i=0;i<4;i++)core.Ring(i%2==0?4:14,0,0,-.06f,2.13f+.11f*i,2.13f+.11f*i,.03f+.02f*(i%2));
            for(int i=0;i<21;i++){
                float a=i*2*PI/21;
                core.Arc(i%3==0?4:14,u=>{
                    float d=2.24f+u*(1.64f+.93f*Sin(12*a));
                    float b=a+.2f*u+.036f*Sin(26*u+5*a);
                    return new V(d*Cos(b),d*Sin(b),-.09f-.29f*u);
                },.023f);
            }
            core.Bake(gate,"Fault");
            var eye=new Shape();
            eye.Ball(1,0,0,-.55f,.653f,.65f,.124f,0,24);
            eye.Ring(9,0,0,-.66f,.48f,.48f,.05f);
            eye.Ball(9,0,0,-.69f,.114f,.114f,.091f);
            // Radial iris fibres and a split gold rim catch the eye before the attack.
            for(int i=0;i<72;i++){
                float a=i*PI/36;
                float r=.68f+.14f*Sin(7*i)+.14f*Cos(13*i);
                eye.Arc(i%4==0?2:9,t=>{
                    float d=Lerp(.43f,r,t),b=a+t*.28f;
                    return new V(d*Cos(b),d*Sin(b),-.705f+.05f*t);
                },.009f);
            }
            eye.Ring(9,0,0,-.74f,1.08f,1.08f,.026f,-24,86);
            eye.Ring(9,0,0,-.74f,1.08f,1.08f,.026f,156,266);
            eye.Bake(gate,"Eye");
            var lance=new Shape();
            lance.Ball(4,0,0,0,.24f,.24f,3.9f,0,16);
            for(int i=0;i<5;i++){
                float a=2*PI*i/5;
                lance.Arc(i%2==0?9:14,u=>new V(.29f*Cos(11*u+a),.29f*Sin(11*u+a),7.8f*(u-.5f)),.034f);
            }
            lance.Bake(root,"Stream",pos:new V(0,2.72f,7.59f));
            var shield=new Shape();
            for(int i=0;i<3;i++){
                float r=1.98f-.17f*i;shield.Ring(i==1?3:2,0,0,0,r,r,.023f);
            }
            for(int i=0;i<16;i++){
                float a=i*PI/8;
                shield.Ring(3,1.224f*Cos(a),1.224f*Sin(a),0,.596f,.596f,.011f,0,360,20);
                shield.Ball(2,2.12f*Cos(a),2.12f*Sin(a),0,.134f,.039f,.042f,a*Rad2Deg,6);
            }
            shield.Bake(root,"Ward",pos:new V(.16f,1.93f,4.9f));
            var flare=new Shape();
            for(int j=0;j<32;j++){
                float a=j*PI/16;
                float r=1.1f+.12f*Sin(13*j);
                flare.Ball(j%2==0?2:3,r*Cos(a),r*Sin(a),0,.21f,.016f,.015f,a*Rad2Deg,6);
            }
            flare.Ring(8,0,0,0,.88f,.88f,.016f);
            flare.Bake(root,"Front",pos:new V(0,1.9f,3.64f));
            var impact=new Shape();
            impact.Ball(8,0,0,0,.38f,.38f,.34f,0,18);
            for(int i=0;i<36;i++){
                float a=2*PI*i/36;
                float length=.5f+.41f*Cos(13*i);
                impact.Ball(i%3==0?2:8,length*Cos(a),length*Sin(a),0,length,.025f,.03f,a*Rad2Deg,6);
            }
            impact.Bake(root,"Nova",pos:new V(.16f,1.93f,4.73f));
            var debris=Node(root,"Sparks");
            for(int i=0;i<36;i++){
                var mote=new Shape();
                for(int j=0;j<4;j++)mote.Ball(j%2==0?2:3,.022f*Sin(j*7),-.04f*j,.012f*j,.017f-j*.003f,.029f-j*.005f,.014f,0,6);
                mote.Bake(debris,"Ash"+i,"Ember");
            }
        }
        // Can also upgrade the existing FirstLight scene without rebuilding the environment.
        public static void InstallCrest()
        {
            var scene=SceneManager.GetActiveScene();
            if(EditorApplication.isPlaying || scene.isDirty || scene.path!="Assets/Scenes/FirstLight.unity")
                throw new System.Exception("Save FirstLight and exit Play first");
            var story=Object.FindFirstObjectByType<FirstLight>();
            Crest(story.transform);
            story.Bind();story.Seek(0);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
        }
        public static void UpgradeTouchTargets()
        {
            var scene=SceneManager.GetActiveScene();
            if(EditorApplication.isPlaying || scene.isDirty || scene.path!="Assets/Scenes/FirstLight.unity")
                throw new System.Exception("Save FirstLight and exit Play first");
            AddTouchTargets(Object.FindFirstObjectByType<FirstLight>().transform);
            EditorSceneManager.MarkSceneDirty(scene);
        }
        static void AddTouchTargets(Transform root)
        {
            root.Find("Seed").GetComponent<SphereCollider>().radius=.25f;
            var label=root.Find("Dialogue/Line4");
            if(!label.TryGetComponent<BoxCollider>(out var box))box=label.gameObject.AddComponent<BoxCollider>();
            box.size=new V(.93f,.19f,.075f);
            for(int i=0;i<2;i++){
                var b=root.Find("Voyage/Option"+i).GetComponent<BoxCollider>();
                b.size=new V(.55f,.405f,.115f);b.center=new V(0,.04f,0);
            }
            var meter=root.Find("HoldProgress");
            if(!meter){
                var bar=root.Find("Voyage/Health0");
                meter=Object.Instantiate(bar,root,false);meter.name="HoldProgress";
            }
            meter.gameObject.SetActive(false);
        }
        static void Crest(Transform root)
        {
            if(!Object.FindFirstObjectByType<AudioListener>())
                Camera.main.gameObject.AddComponent<AudioListener>();
            if(!root.Find("Keeper"))ImportCast(root,"Keeper","Keeper");
            var hero=root.Find("Keeper");
            foreach(string scarf in new[]{"Scarf0","Scarf1"})
                hero.Find(scarf).localPosition=new V(-.054f,1.51f,-.047f);
            screen=Mat("Whispers");
            Transparent(screen);
            cache=new Dictionary<string,Mesh>();
            var row=root.Find("Dialogue/Line0");
            var stamp=new Shape();
            stamp.Surface(1,1,0,(u,v)=>new V((u-.5f)*1.52f,(.5f-v)*.76f,0),
                (u,v)=>new Vector2(u,1-v*.5f));
            var temp=stamp.Bake(null,"Logo","Line0",screen);
            row.GetComponent<MeshFilter>().sharedMesh=temp.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(temp.gameObject);
            MakeVoyage(root);
            AddTouchTargets(root);
        }
        static void Transparent(Material m)
        {
            m.SetFloat("_Surface",1);
            m.SetFloat("_Blend",0);
            m.SetFloat("_SrcBlend",(int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend",(int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite",0);
            m.SetOverrideTag("RenderType","Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue=3000;
            EditorUtility.SetDirty(m);
        }
        public static void MakePrelude()
        {
            var active=SceneManager.GetActiveScene();
            if(EditorApplication.isPlaying || active.isDirty || (active.path!="Assets/Scenes/Reef.unity" && active.path!="Assets/Scenes/FirstLight.unity")) throw new System.Exception("Save Reef or FirstLight first");
            const string path="Assets/Scenes/FirstLight.unity";
            var scene=EditorSceneManager.OpenScene("Assets/Scenes/Reef.unity");
            if(!EditorSceneManager.SaveScene(scene,path))throw new IOException(path);
            var station=GameObject.Find("Observatory").transform;
            Object.DestroyImmediate(station.gameObject);
            var stage=Node(null,"FirstLight");
            var seed=Node(stage,"Seed");
            seed.gameObject.AddComponent<SphereCollider>().radius=.225f;
            cache=new Dictionary<string,Mesh>();
            silk=AssetDatabase.LoadAssetAtPath<Material>(Dir+"Silk.mat");
            Sky(stage);Guardian(stage);Eclipse(stage);
            var dialogue=Node(stage,"Dialogue");
            screen=Mat("Whispers");
            for(int i=0;i<8;i++){
                Plate(dialogue,"Line"+i,"Line"+i,1.52f,.19f,0,256*i,2048,256);
                dialogue.GetChild(i).gameObject.SetActive(false);
            }
            var source=stage.gameObject.AddComponent<AudioSource>();
            source.playOnAwake=false;source.spatialBlend=0;
            source.clip=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Reef/TideScore.wav");
            var story=stage.gameObject.AddComponent<FirstLight>();
            story.wake=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Reef/wake.wav");
            var cam=Camera.main;cam.transform.position=new V(0,1.52f,0);cam.transform.rotation=Quaternion.identity;
            cam.fieldOfView=68;cam.nearClipPlane=.04f;cam.farClipPlane=100;
            var spatial=scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<ByteDance.PICO.SpatialAdapter.SpatialCamera>(true)).Single();
            var config=AssetDatabase.LoadAssetAtPath<ByteDance.PICO.SpatialAdapter.SpatialCameraConfiguration>(
                "Packages/com.bytedance.pico.spatialadapter/Resources/Default Unconstrained Spatial Camera Configuration.asset");
            if(!config || new SerializedObject(config).FindProperty("mode").enumValueIndex!=1)throw new System.Exception("Full Space missing");
            Undo.RecordObject(spatial,"Use Full Space");
            var so=new SerializedObject(spatial);
            so.FindProperty("OutputConfiguration").objectReferenceValue=config;
            so.ApplyModifiedProperties();
            Undo.RecordObject(spatial.gameObject,"Name Stage");spatial.name="Spatial Camera For Stage Space";
            spatial.transform.root.name="[Building Block] Stage";
            EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(path,true)};
            Crest(stage);
            story.Bind();story.Seek(0);
            AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);
        }
    }
}
