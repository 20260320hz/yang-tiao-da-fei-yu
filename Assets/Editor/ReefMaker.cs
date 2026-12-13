using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using Object=UnityEngine.Object;

namespace Luma
{
    public static partial class ReefMaker
    {
        const string Dir="Assets/Reef/Art/";
        static Material silk,screen;
        static readonly string[] shades={
            "092445 18415d 226580", "0c0928 292047 543671", "9d4c10 ffc250 fff6b1",
            "0f6f83 48efd5 dbffff","813059 ff7198 ffd8b3","332b8b a892ff fce5ff",
            "33628e 96dffb ffffff","101231 0a1430 164982","ffffff ffffff ffffff",
            "9c3944 f78c60 ffe29b","123055 416695 a4cbe8","184877 229be6 72ffff",
            "0d2649 113354 1c4768","072136 0b2343 09152b","5e4583 b563ee ffc4ff",
            "0a455f 13aeac 8dffdf"
        };
        static Color ColorOf(string s){ColorUtility.TryParseHtmlString("#"+s,out var c);return c;}
        static Material Mat(string name)
        {
            string path="Assets/Reef/"+name+".png";
            AssetDatabase.ImportAsset(path);
            var imp=(TextureImporter)AssetImporter.GetAtPath(path);
            imp.wrapMode=TextureWrapMode.Clamp;imp.mipmapEnabled=true;
            imp.textureCompression=TextureImporterCompression.Uncompressed;imp.SaveAndReimport();
            var m=AssetDatabase.LoadAssetAtPath<Material>(Dir+name+".mat");
            if(!m){m=new Material(Shader.Find("Universal Render Pipeline/Unlit"));AssetDatabase.CreateAsset(m,Dir+name+".mat");}
            m.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(path));
            m.SetColor("_BaseColor",Color.white);m.SetFloat("_Cull",0);EditorUtility.SetDirty(m);return m;
        }
        static void Paint()
        {
            var tex=new Texture2D(256,256,TextureFormat.RGB24,false);
            for(int i=0;i<16;i++){
                var c=shades[i].Split(' ').Select(ColorOf).ToArray();
                for(int x=0;x<256;x++)for(int y=0;y<16;y++){
                    float t=x/255f;
                    tex.SetPixel(x,i*16+y,t<.65f?Color.Lerp(c[0],c[1],t/.65f):Color.Lerp(c[1],c[2],(t-.65f)/.35f));
                }
            }
            File.WriteAllBytes("Assets/Reef/Silk.png",tex.EncodeToPNG());Object.DestroyImmediate(tex);
            silk=Mat("Silk");screen=Mat("Console");
        }
        static Transform Node(Transform parent,string name, V pos=default){
            var t=new GameObject(name).transform;t.SetParent(parent,false);t.localPosition=pos;return t;
        }
        static Dictionary<string,Mesh> cache;
        sealed class Shape
        {
            readonly List<V> pts=new();readonly List<Vector2> uv=new();readonly List<int> tri=new();
            public void Surface(int n,int m,int col,Func<float,float,V> f,Func<float,float,Vector2> coords=null){
                int offset=pts.Count;
                for(int j=0;j<=m;j++)for(int i=0;i<=n;i++){
                    float u=i/(float)n,v=j/(float)m;
                    pts.Add(f(u,v));
                    if(coords!=null)uv.Add(coords(u,v));
                    else{
                        var a=f(u+.001f,v)-f(u-.001f,v);
                        var b=f(u,v+.001f)-f(u,v-.001f);
                        V normal=V.Cross(a,b).normalized;
                        if(normal.sqrMagnitude<.6f)normal=V.Cross(a*10000,b*10000).normalized;
                        float light=V.Dot(normal,new V(-.42f,.7f,-.55f));
                        uv.Add(new Vector2(Clamp(.48f+.45f*light+.08f*Sin(v*PI),.02f,.98f),(col+.5f)/16f));
                    }
                    if(i<n && j<m){
                        int p=offset+j*(n+1)+i,q=p+n+1;
                        tri.AddRange(new[]{p,p+1,q,p+1,q+1,q});
                    }
                }
            }
            public void Ball(int col,float x,float y,float z,float w,float h,float d,float angle=0,int n=12){
                var rot=Quaternion.Euler(0,0,angle);
                Surface(n,n/2+1,col,(u,v)=>{
                    float a=2*PI*u,b=(.5f-v)*3.14f;
                    return new V(x,y,z)+rot*new V(w*Cos(a)*Cos(b),h*Sin(b),d*Sin(a)*Cos(b));
                });
            }
            public void Ring(int col,float x,float y,float z,float w,float h,float r,float start=0,float end=360,int n=48){
                Surface(n,6,col,(u,v)=>{
                    float a=(start+(end-start)*u)*Deg2Rad,b=v*PI*2;
                    return new V(x+(w+r*Cos(b))*Cos(a),y+(h+r*Cos(b))*Sin(a),z+r*Sin(b));
                });
            }
            public void Arc(int col,Func<float,V> path,float radius){
                Surface(14,6,col,(u,v)=>{
                    var line=(path(u+.001f)-path(u-.001f)).normalized;
                    var side=V.Cross(line,V.forward).normalized;
                    return path(u)+radius*(Cos(2*PI*v)*side+Sin(2*PI*v)*V.forward);
                });
            }
            public Transform Bake(Transform parent,string name,string id=null,Material mat=null,V pos=default){
                id??=name;
                if(!cache.TryGetValue(id,out Mesh mesh)){
                    string path=Dir+id+".asset";
                    mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
                    if(!mesh){mesh=new Mesh();AssetDatabase.CreateAsset(mesh,path);}else mesh.Clear();
                    mesh.name=id;mesh.SetVertices(pts);mesh.SetUVs(0,uv);mesh.SetTriangles(tri,0);
                    mesh.RecalculateNormals();mesh.RecalculateBounds();EditorUtility.SetDirty(mesh);cache[id]=mesh;
                }
                var t=Node(parent,name,pos);t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
                var r=t.gameObject.AddComponent<MeshRenderer>();r.sharedMaterial=mat ? mat : silk;r.receiveShadows=false;
                r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                return t;
            }
        }
        static void Pet(Transform root)
        {
            var skin=Node(root,"Skin");
            for(int i=0;i<3;i++){
                int c=new[]{4,9,3}[i];var s=new Shape();
                s.Ball(c,0,.012f,0,.138f,.118f,.101f,0,32);
                s.Ball(6,0,-.065f,.004f,.086f,.084f,.066f,0,20);
                s.Ball(6,0,-.026f,-.062f,.105f,.064f,.038f,0,24);
                for(int k=-1;k<=1;k+=2){
                    s.Ball(c,k*.099f,.093f,.019f,.046f,.088f,.035f,-k*38,18);
                    s.Ball(5,k*.108f,.098f,-.008f,.023f,.059f,.014f,-k*38,14);
                    s.Ball(c,k*.044f,-.13f,-.014f,.035f,.029f,.045f,-k*18);
                    for(int j=0;j<3;j++)s.Ball(8,k*(.055f+j*.014f),.071f-j*.006f,-.073f,.004f,.004f,.004f,0,8);
                }
                s.Bake(skin,"Hue"+i);
            }
            var eyes=new Shape();var cheeks=new Shape();
            for(int k=-1;k<=1;k+=2){
                float x=.055f*k;
                eyes.Ball(7,x,0,-.092f,.028f,.035f,.018f,0,20);
                eyes.Ball(11,x,.001f,-.103f,.021f,.026f,.009f,0,18);
                eyes.Ball(7,x,.005f,-.109f,.018f,.022f,.007f);
                eyes.Ball(8,x-.008f,.016f,-.116f,.0075f,.0075f,.004f);
                eyes.Ball(8,x+.007f,-.01f,-.116f,.003f,.003f,.003f);
                cheeks.Ball(4,k*.085f,-.024f,-.086f,.018f,.009f,.006f);
            }
            eyes.Bake(root,"Eyes",pos:new V(0,.012f,0));
            cheeks.Arc(7,t=>new V(.034f*(t-.5f),-.022f-.009f*Sin(t*PI),-.104f),.0028f);
            cheeks.Ball(2,0,.067f,-.091f,.013f,.019f,.005f,0,8);
            cheeks.Ball(2,0,-.098f,-.062f,.016f,.02f,.009f);
            cheeks.Bake(root,"Smile");
            var wings=new Shape();var armor=new Shape();var feel=new Shape();
            for(int k=-1;k<=1;k+=2){
                var fin=new Shape();
                fin.Ball(5,k*.037f,-.018f,0,.062f,.024f,.041f,-k*33,16);
                fin.Bake(root,k<0?"FinL":"FinR",pos:new V(k*.082f,-.06f,0));
                for(int j=0;j<3;j++){
                    wings.Ball(j==1?11:3,k*(.155f-j*.004f),.023f-.037f*j,.04f,.077f-j*.009f,.023f,.024f,k*(34-j*24),14);
                    armor.Ball(j==1?9:2,k*(.117f+.008f*j),.051f-j*.042f,-.028f,.029f,.033f,.042f,k*23,8);
                }
                feel.Arc(2,t=>new V(k*(.029f+.032f*t*t),.102f+.084f*t,-.018f),.004f);
                feel.Ball(2,k*.061f,.186f,-.018f,.011f,.014f,.011f);
            }
            wings.Bake(root,"Wings");armor.Bake(root,"Armor");feel.Bake(root,"Feelers");
            var crown=new Shape();
            for(int i=0;i<9;i++){
                float a=i*PI*2/9;
                crown.Ball(i%3==0?2:4,.104f*Sin(a),.145f,.1f*Cos(a),.01f,.021f,.01f,0,6);
            }
            crown.Bake(root,"Crown");
            var tail=new Shape();
            for(int j=-2;j<=2;j++){
                int k=j;tail.Arc(j%2==0?3:5,t=>new V(k*(.015f+.014f*t)+.012f*Sin(6*t+k),-.012f-t*(.088f-.012f*Abs(k)),.041f),.0065f);
            }
            tail.Bake(root,"Tail",pos:new V(0,-.106f,0));
        }
        static void Plate(Transform p,string name,string id,float w,float h,int x,int y,int width,int height)
        {
            var s=new Shape();
            s.Surface(1,1,0,(u,v)=>new V((u-.5f)*w,(.5f-v)*h,0),
                (u,v)=>new Vector2((x+2+(width-4)*u)/2048,1-(y+2+(height-4)*v)/2048));
            s.Bake(p,name,id,screen);
        }
        static void Panel(Transform root)
        {
            var h=Node(root,"Header",new V(0,.385f,-.085f));
            for(int i=0;i<16;i++)Plate(h,"Title"+i,"Title"+i,.86f,.126f,i%2*1024,i/2*150,1024,150);
            for(int j=0;j<2;j++){
                var card=Node(root,j==0?"Left":"Right",new V((j*2-1)*.218f,-.346f,-.105f));
                for(int i=0;i<20;i++)Plate(card,"Card"+i,"Card"+i,.413f,.13f,i%4*512,1200+i/4*160,512,160);
                card.gameObject.AddComponent<BoxCollider>().size=new V(.414f,.15f,.035f);
            }
            var stats=Node(root,"Score",new V(0,-.183f,-.123f));
            for(int j=0;j<2;j++){
                float x=j==0?-.326f:.062f;
                Plate(stats,"Prefix"+j,"Prefix"+j,.132f,.057f,128*j,2000,128,48);
                stats.GetChild(stats.childCount-1).localPosition=new V(x,0,0);
                for(int k=0;k<4;k++){
                    var digit=Node(stats,(j==0?"Run":"Peak")+k,new V(x+.088f+.044f*k,0,0));
                    for(int i=0;i<10;i++)Plate(digit,"Num"+i,"Num"+i,.044f,.057f,128*(i+4)+46,2000,36,48);
                }
            }
            var bars=Node(root,"Vitals",new V(0,.244f,-.156f));
            for(int i=0;i<2;i++){
                int k=2*i-1;var s=new Shape();s.Ball(i==0?3:4,-k*.143f,0,0,.143f,.012f,.01f);
                s.Bake(bars,"Life"+i,pos:new V(.365f*k,0,0));
            }
            var seq=Node(root,"Sequence",new V(0,-.207f,-.14f));
            for(int i=0;i<3;i++){
                var slot=Node(seq,"Codon"+i,new V((i-1)*.107f,0,0));
                for(int j=0;j<3;j++){
                    var s=new Shape();int c=new[]{3,2,4}[j];
                    for(int k=0;k<5;k++)s.Ball(c,(k-2)*.015f,0,0,.005f,.012f+.015f*Abs(Sin((j+1)*k*1.1f)),.006f,0,6);
                    s.Bake(slot,"Strand"+j);
                }
            }
        }
        static void Lab(Transform root)
        {
            var hub=new Shape();
            hub.Ball(13,0,.026f,.24f,.398f,.303f,.053f,0,54);
            hub.Ball(12,0,.024f,.203f,.327f,.267f,.033f,0,44);
            hub.Ball(0,0,.018f,.183f,.238f,.215f,.031f,0,36);
            hub.Ring(10,0,.026f,.208f,.405f,.302f,.012f);
            for(int i=0;i<6;i++)hub.Ring(i%3==0?2:3,0,.026f,.19f,.39f,.29f,.004f,i*60+3,i*60+56,17);
            for(int i=0;i<64;i++){
                float a=i*PI/32;
                hub.Ball(i%4==0?2:10,.365f*Cos(a),.026f+.269f*Sin(a),.166f,i%4==0?.012f:.006f,.002f,.002f,a*Rad2Deg,6);
            }
            hub.Bake(root,"Porthole");
            var dial=new Shape();
            for(int j=0;j<3;j++){
                dial.Ring(15,0,0,0,.209f,.209f,.002f,j*120+5,j*120+95,25);
                float a=j*2*PI/3;
                dial.Ball(2,Cos(a)*.209f,Sin(a)*.209f,0,.008f,.008f,.008f,0,8);
            }
            dial.Bake(root,"Dial",pos:new V(0,.029f,.138f));
            var baseplate=new Shape();
            baseplate.Ball(7,0,-.242f,0,.33f,.046f,.168f,0,32);
            baseplate.Ring(2,0,-.238f,-.035f,.32f,.029f,.005f);
            baseplate.Ring(3,0,-.21f,-.056f,.246f,.021f,.005f);
            baseplate.Bake(root,"Dock");
            var seed=Node(root,"Seed");
            seed.gameObject.AddComponent<SphereCollider>().radius=.17f;
            var gem=new Shape();
            gem.Ball(15,0,0,0,.123f,.154f,.115f,0,28);
            gem.Ball(3,0,.006f,-.036f,.109f,.132f,.095f,0,28);
            gem.Ball(6,0,.018f,-.078f,.069f,.088f,.06f,0,22);
            gem.Ball(2,0,.018f,-.115f,.042f,.061f,.035f,0,16);
            for(int k=-1;k<=1;k+=2){
                gem.Ring(2,0,0,-.05f,.158f,.187f,.005f,k==1?0:180,k==1?132:312,28);
                gem.Ball(2,0,k*.194f,-.05f,.016f,.023f,.012f,0,6);
                for(int j=0;j<4;j++)gem.Ball(11,k*(.094f-j*.019f),-.068f-.019f*j,-.079f,.018f,.057f,.012f,k*(24+j*9));
            }
            gem.Bake(seed,"Pearl");
            var ward=new Shape();
            for(int j=0;j<7;j++)ward.Ring(j%2==0?4:2,0,0,0,.3f-j*.027f,.265f-j*.025f,.006f,40*j,40*j+250,30);
            ward.Bake(root,"Barrier",pos:new V(0,.03f,-.112f));
            var flash=new Shape();
            for(int j=0;j<16;j++){
                float a=j*PI/8;flash.Ball(j%2==0?2:3,.27f*Cos(a),.218f*Sin(a),-.1f,.027f,.006f,.006f,a*Rad2Deg,6);
            }
            flash.Bake(root,"Ripples");
            var attack=new Shape();attack.Ball(4,0,0,0,.04f,.04f,.04f,0,10);attack.Ring(2,0,0,0,.056f,.056f,.004f);
            attack.Bake(root,"Core");
            var stars=Node(root,"Stars");
            for(int j=0;j<14;j++){var s=new Shape();s.Ball(j%2==1?2:3,0,0,0,.005f,.009f,.005f,0,6);s.Bake(stars,"Star"+j,"Dust"+(j%2));}
        }
        [MenuItem("Tools/Luma/Generate Reef")]
        public static void Build()
        {
            if(EditorApplication.isPlaying || SceneManager.GetActiveScene().isDirty)throw new Exception("Stop play and save first");
            const string path="Assets/Scenes/Reef.unity";
            string source=File.Exists(path)?path:"Assets/Scenes/FlowerDemo.unity";
            var scene=EditorSceneManager.OpenScene(source);
            if(source!=path && !EditorSceneManager.SaveScene(scene,path))throw new IOException(path);
            foreach(var obj in scene.GetRootGameObjects())
                if(obj.name=="Bloom" || obj.name=="Observatory" || obj.name.StartsWith("Twilight"))Object.DestroyImmediate(obj);
            cache=new Dictionary<string,Mesh>();Directory.CreateDirectory(Dir);
            AssetDatabase.Refresh();Paint();
            var root=Node(null,"Observatory");
            var sound=root.gameObject.AddComponent<AudioSource>();sound.playOnAwake=false;sound.spatialBlend=0;
            var controller=root.gameObject.AddComponent<ReefGame>();
            controller.sounds=new[]{"wake","feed","hit","cast","win","loss","heart"}.Select(n=>AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Reef/"+n+".wav")).ToArray();
            Lab(root);Pet(Node(root,"Mira"));Pet(Node(root,"Echo"));Panel(root);
            var cam=Camera.main;
            cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.012f,.03f,.075f,1);
            cam.transform.position=new V(0,0,-1.65f);cam.fieldOfView=34;
            foreach(string n in new[]{"Mira","Echo","Barrier","Core","Ripples","Left","Right","Vitals","Sequence","Score"})
                root.Find(n).gameObject.SetActive(false);
            root.Find("Sequence").gameObject.SetActive(true);
            foreach(Transform t in root.Find("Sequence"))t.gameObject.SetActive(false);
            foreach(Transform t in root.Find("Header"))t.gameObject.SetActive(t.GetSiblingIndex()==0);
            EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(path,true)};
            AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);
            if(!EditorSceneManager.SaveScene(scene))throw new IOException(path);
            if(SceneView.lastActiveSceneView)SceneView.lastActiveSceneView.LookAtDirect(V.zero,Quaternion.identity,.58f);
        }
    }
}
