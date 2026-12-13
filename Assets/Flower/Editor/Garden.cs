using System;
using System.Linq;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using static UnityEngine.Mathf;

namespace Bloom
{
    // Build once in the Editor. The player uses ordinary meshes and URP materials.
    public static class Garden
    {
        const string Dir="Assets/Flower/Art/";
        static readonly Vector3 X=Vector3.right, Y=Vector3.up, Z=Vector3.forward;
        static readonly Vector3 Light=new Vector3(-.48f,.78f,-.48f).normalized;
        static Color C(string hex) { ColorUtility.TryParseHtmlString("#"+hex,out var c); return c; }
        static Color Mix(Color a,Color b,float t)=>Color.Lerp(a,b,t);

        static Material Paint(string name,Func<float,float,Color> paint,int size=256)
        {
            var tex=new Texture2D(size,size,TextureFormat.RGB24,false);
            var px=new Color32[size*size];
            for (int j=0;j<size;j++) for (int i=0;i<size;i++)
                px[i+j*size]=paint(i/(size-1f),j/(size-1f));
            tex.SetPixels32(px); tex.Apply();
            var path=Dir+name+".png";
            File.WriteAllBytes(path,tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
            var imp=(TextureImporter)AssetImporter.GetAtPath(path);
            imp.wrapMode=TextureWrapMode.Clamp;
            imp.textureCompression=TextureImporterCompression.Uncompressed;
            imp.SaveAndReimport();
            var file=Dir+name+".mat";
            var m=AssetDatabase.LoadAssetAtPath<Material>(file);
            if(!m) { m=new Material(Shader.Find("Universal Render Pipeline/Unlit")); AssetDatabase.CreateAsset(m,file); }
            m.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(path));
            m.SetColor("_BaseColor",Color.white);
            m.SetFloat("_Cull",0);
            EditorUtility.SetDirty(m);
            return m;
        }
        static Material Ramp(string name,params string[] colors)
        {
            var a=colors.Select(C).ToArray();
            return Paint(name,(u,v)=>{
                float k=u*(a.Length-1);
                int i=Min((int)k,a.Length-2);
                var c=Mix(a[i],a[i+1],k-i);
                return v<.52f ? Mix(a[0]*.44f,c,.12f+v*1.69f) : Mix(c,a.Last(),(v-.52f)*1.98f);
            });
        }

        sealed class Shape
        {
            readonly List<Vector3> points=new();
            readonly List<Vector2> uv=new();
            readonly List<int> triangles=new();
            public void Surface(int w,int h,Func<float,float,Vector3> pos,Func<float,float,Vector3,Vector2> color)
            {
                int start=points.Count;
                for(int j=0;j<=h;j++) for(int i=0;i<=w;i++)
                {
                    float u=i/(float)w,v=j/(float)h;
                    var a=pos(Min(1,u+.002f),v)-pos(Max(0,u-.002f),v);
                    var b=pos(u,Min(1,v+.002f))-pos(u,Max(0,v-.002f));
                    points.Add(pos(u,v));
                    uv.Add(color(u,v,Vector3.Cross(b,a).normalized));
                    if(i==w || j==h) continue;
                    int p=start+j*(w+1)+i,q=p+w+1;
                    triangles.AddRange(new[]{p,q,p+1,p+1,q,q+1});
                }
            }
            public void Bead(Vector3 p,Vector3 scale,float tone,int n=8)
            {
                Surface(n,n/2+1,(u,v)=>{
                    float a=u*2*PI,b=(v-.5f)*PI;
                    return p+Vector3.Scale(scale,new Vector3(Cos(a)*Cos(b),Sin(b),Sin(a)*Cos(b)));
                },(u,v,norm)=>{
                    float l=Vector3.Dot(norm,Light);
                    return new Vector2(tone,.39f+.30f*l+.21f*Pow(Max(0,l),8));
                });
            }
            public void Tube(Func<float,Vector3> path,Func<float,float> radius,int segments,int sides,float tone)
            {
                Surface(sides,segments,(u,v)=>{
                    var axis=(path(v+.001f)-path(v-.001f)).normalized;
                    var a=Vector3.Cross(axis,Abs(axis.z)>.95f?X:Z).normalized;
                    var b=Vector3.Cross(axis,a);
                    return path(v)+radius(v)*(Cos(u*2*PI)*a+Sin(u*2*PI)*b);
                },(u,v,n)=>new Vector2(tone+.16f*v,.48f-.25f*Vector3.Dot(n,Light)));
            }
            public Mesh Save(string name)
            {
                string path=Dir+name+".asset";
                var m=AssetDatabase.LoadAssetAtPath<Mesh>(path);
                bool fresh=!m;
                if(fresh) m=new Mesh(); else m.Clear();
                m.name=name;
                if(points.Count>65535) m.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
                m.SetVertices(points); m.SetUVs(0,uv); m.SetTriangles(triangles,0);
                m.RecalculateNormals(); m.RecalculateBounds();
                if(fresh) AssetDatabase.CreateAsset(m,path); else EditorUtility.SetDirty(m);
                return m;
            }
        }

        static Transform Node(string name,Transform parent,Mesh mesh=null,Material mat=null)
        {
            var go=new GameObject(name);
            go.transform.SetParent(parent,false);
            if(mesh) {go.AddComponent<MeshFilter>().sharedMesh=mesh; go.AddComponent<MeshRenderer>().sharedMaterial=mat;}
            return go.transform;
        }
        static Mesh Petal(int ring,int variant,Quaternion rotation)
        {
            var shape=new Shape();
            float len=new[]{.266f,.207f,.151f}[ring]*(1+.035f*Sin(variant*4.1f));
            float width=new[]{.087f,.074f,.053f}[ring];
            float skew=.08f*Sin(variant*1.7f);
            shape.Surface(42,36,(u,t)=>{
                float x=u*2-1, side=Abs(x), wave=Sin(PI*t);
                float envelope=Pow(Max(.0003f,wave),.48f)*(.42f+.92f*t);
                float r=len*(.05f+.95f*t);
                float curl=(.081f+.012f*ring)*wave*side*side;
                float y=.03f*t+.21f*t*t-.17f*Pow(t,5)+curl
                    +.012f*Sin(2*PI*x+variant)*wave*(.3f+t)
                    +.007f*Sin(x*13+variant)*wave+.012f*wave*skew*x*14;
                y+=.028f*Pow(t,3)*Sin(variant*3+t*5);
                return new Vector3(width*(x*envelope+skew*t*t),len*y,r);
            },(u,t,n)=>{
                float x=Abs(2*u-1);
                float d=Vector3.Dot(rotation*n,Light);
                float veins=.036f*Pow(Max(0,Cos(57*x+Sin(7*t+variant))),6)*Sin(PI*t);
                float tone=.16f+.63f*t+.08f*x+.04f*Sin(6*u+t*2+variant)-.007f*ring;
                float shade=.365f+.275f*d+.14f*t-.12f*x*x+.13f*Pow(x,16)
                    -.19f*Pow(1-t,3)+veins+.09f*Pow(t,12);
                return new Vector2(tone,shade);
            });
            return shape.Save("Petal"+ring+"-"+variant);
        }

        static Vector3 Stem(float t)=>new Vector3(-.043f*Sin(2*PI*t)+.018f*(1-t),-.36f+.495f*t,.019f*Sin(PI*t));
        static Mesh Botanical()
        {
            Shape s=new Shape();
            s.Tube(Stem,t=>.005f+.005f*t+.003f*Pow(t,12),44,12,.32f);
            s.Bead(Stem(0),Vector3.one*.005f,.37f);
            void Leaf(float attach,float len,float width,float rise,float sign,float depth)
            {
                Vector3 Pos(float u,float t)
                {
                    float x=2*u-1, arc=Sin(t*PI);
                    float w=width*Pow(Max(.00001f,arc),.85f)*(1.16f-.39f*t);
                    return Stem(attach)+new Vector3(sign*(t*len-.02f*x*arc),rise*t+arc*.046f,depth*t-.039f*arc)
                        +new Vector3(0,w*x*(.61f+.29f*t),w*(x*(.73f-.8f*t)+.4f*x*x-.15f*Abs(x)));
                }
                s.Surface(54,74,Pos,(u,t,n)=>{
                    float side=Abs(2*u-1);
                    return new Vector2(.33f+.24f*t+.1f*(1-side),.43f-.22f*sign*Vector3.Dot(n,Light)
                        +.09f*Sin(PI*t)+.16f*Pow(side,9)-.15f*(u<.5f?1:0)
                        +.13f*Pow(Max(0,Cos((t-.32f*side*side-.055f*side)*PI*17)),5)*(1-side));
                });
                s.Tube(t=>Pos(.5f,t)-Z*.001f,t=>.0017f*(1-t)+.0002f,26,5,.65f);

            }
            Leaf(.24f,.219f,.063f,.123f,-1,-.071f);
            Leaf(.38f,.240f,.067f,.067f,1,.025f);
            Leaf(.11f,.136f,.035f,.042f,1,-.072f);
            return s.Save("StemAndLeaves");
        }
        static Mesh Center()
        {
            var s=new Shape();
            s.Bead(Y*.022f,new Vector3(.053f,.038f,.053f),.39f,24);
            for(int i=0;i<115;i++)
            {
                float r=Sqrt(i/115f), angle=2.3999632f*i;
                Vector3 dir=new Vector3(Cos(angle),0,Sin(angle));
                Vector3 a=Y*.029f+dir*(r*.038f);
                Vector3 b=Y*(.070f+.011f*r*r+.006f*Sin(6*r)+.004f*Cos(31*i))+dir*(r*.066f);
                s.Tube(t=>Vector3.LerpUnclamped(a,b,t)+Y*.008f*Sin(PI*t),t=>.0012f,5,5,.32f);
                s.Bead(b,new Vector3(.0055f,.0065f,.0055f),.72f+.14f*Sin(i*3.71f));
            }
            return s.Save("GoldenHeart");
        }

        static void Backdrop()
        {
            var dark=C("051322"); var halo=C("266461"); var glow=C("fbca76");
            var mat=Paint("Twilight",(u,v)=>{
                float x=(u-.5f)*3.8f,y=(v-.5f)*3.8f;
                float r=2.5f*(x+.08f)*(x+.08f)+3.3f*(y-.08f)*(y-.08f);
                float h=Exp(-r);
                Color c=Mix(dark,halo,h*.62f);
                c+=C("153238")*Exp(-10*((x+.43f)*(x+.43f)+(y-.42f)*(y-.42f)));
                for(int j=0;j<4;j++)
                {
                    float scale=5+j*3;
                    float a=(x+.72f)*scale,b=(y+.92f)*scale;
                    float hash=Sin(Floor(a)*41+71*Floor(b)+j*115)*281.43f;
                    if(Abs(hash)<272) continue;
                    float dx=Repeat(a,1)-.5f-.23f*Sin(hash),dy=Repeat(b,1)-.5f-.23f*Cos(hash);
                    float d=(dx*dx+dy*dy)*(j==0?56:160);
                    c+=glow*(Exp(-d)*(.035f+.029f*j)+.023f*Exp(-d*.30f));
                }
                return c;
            },1024);
            var s=new Shape();
            s.Surface(1,1,(u,v)=>new Vector3(5*(u-.5f),5*(v-.5f),.8f),(u,v,n)=>new Vector2(u,v));
            var bg=Node("Twilight • Editor preview only",null,s.Save("PreviewPlane"),mat);
            bg.gameObject.tag="EditorOnly";
        }

        public static void Build()
        {
            var scene=SceneManager.GetActiveScene();
            if(scene.path!="Assets/Scenes/FlowerDemo.unity" || scene.isDirty || EditorApplication.isPlaying)
                throw new InvalidOperationException("Open clean FlowerDemo scene in Edit mode first.");
            var camera=Camera.main;
            if (!camera || !scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Component>(true))
                .Any(x=>x && x.GetType().Name=="SpatialCamera")) throw new InvalidOperationException("Missing camera");
            Directory.CreateDirectory(Dir);
            AssetDatabase.Refresh();
            foreach(var g in scene.GetRootGameObjects())
                if(g.name=="Bloom" || g.name=="Twilight • Editor preview only") Undo.DestroyObjectImmediate(g);
            var rose=Ramp("Rose","641039","b41c50","ed3f78","ff78a0","ffafbf","ffdde0","fff5e4");
            var green=Ramp("Jade","032a34","034c47","048060","26b580","77d692","d0ee94","fff8bb");
            var gold=Ramp("Amber","892602","d86505","ffac11","ffe451","fff8ae","fffde2");
            var root=Node("Bloom",null);
            Undo.RegisterCreatedObjectUndo(root.gameObject,"Create flower");
            var bloom=root.gameObject.AddComponent<FlowerBloom>();
            Node("Botanical",root,Botanical(),green);
            var head=Node("Corolla",root);
            head.localPosition=Stem(1);
            head.localRotation=Quaternion.Euler(-49,-6,-9);
            bloom.head=head;
            var petals=new List<Transform>();
            for(int layer=0;layer<3;layer++)
            {
                int count=10-layer;
                for(int i=0;i<count;i++)
                {
                    float dir=360f*i/count+layer*19+2*Sin(i*8.2f);
                    var q=Quaternion.Euler(0,dir,0)*Quaternion.Euler(9-14*layer+1.8f*Sin(i*4.6f),0,2*Sin(i*7.5f)+13);
                    var p=Node("Petal "+layer+"."+i,head,Petal(layer,i,head.localRotation*q),rose);
                    p.localRotation=q;
                    p.localPosition=Y*(layer*.012f);
                    petals.Add(p);
                }
            }
            bloom.petals=petals.ToArray();
            bloom.heart=Node("Sunlit stamens",head,Center(),gold);
            var dust=Node("Pollen",root);
            var seed=new Shape(); seed.Bead(Vector3.zero,Vector3.one*.0019f,.84f);
            var grain=seed.Save("Pollen");
            bloom.pollen=new Transform[26];
            for(int i=0;i<bloom.pollen.Length;i++)
            {
                var p=Node("Mote "+i,dust,grain,gold);
                p.localPosition=new Vector3(.32f*Sin(i*2.4f),-.016f+.246f*Sin(i*3.47f),.22f*Cos(i*4.7f));
                bloom.pollen[i]=p;
            }
            EnableDrag(bloom);
            Backdrop();
            Undo.RecordObject(camera,"Frame bloom");
            camera.fieldOfView=32;
            camera.transform.position=new Vector3(0,-.01f,-1.5f);
            EditorUtility.SetDirty(camera);
            EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(scene.path,true)};
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            if(!EditorSceneManager.SaveScene(scene)) throw new IOException(scene.path);
            if(SceneView.lastActiveSceneView) SceneView.lastActiveSceneView.LookAtDirect(Vector3.zero,Quaternion.identity,.49f);
            EditorApplication.ExecuteMenuItem("Tools/Flower/Check Android Project");
        }

        public static void EnableDrag(FlowerBloom bloom)
        {
            var stem = bloom.transform.Find("Botanical").gameObject;
            if (!bloom.head.TryGetComponent<SphereCollider>(out _))
                Undo.AddComponent<SphereCollider>(bloom.head.gameObject).radius = .267f;
            if (!stem.TryGetComponent<BoxCollider>(out _))
            {
                var leaves = Undo.AddComponent<BoxCollider>(stem);
                leaves.center = new Vector3(-.014f, -.196f, -.026f);
                leaves.size = new Vector3(.51f, .166f, .15f);
            }
            if (!stem.TryGetComponent<CapsuleCollider>(out _))
            {
                var stalk = Undo.AddComponent<CapsuleCollider>(stem);
                stalk.direction = 1;
                stalk.center = new Vector3(0, -.112f, .01f);
                stalk.radius = .055f;
                stalk.height = .51f;
            }
            if (!bloom.TryGetComponent<FlowerDrag>(out _))
                Undo.AddComponent<FlowerDrag>(bloom.gameObject);
        }
    }
}
