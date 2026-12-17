using UnityEditor;
using UnityEngine;
using System.IO;
using V=UnityEngine.Vector3;

namespace Luma {
    public static partial class ReefMaker {
        const string FishMat=Dir+"MeshyFry.mat";
        static string[] FishParts={"Dress","Head","FinL","FinR","HairL","HairR","ArmL","ArmR","LegL","LegR","Tail"};
        static string FishMesh(string name)=>Dir+"MeshyFry"+name+".asset";
        public static void ImportFish(){
            using(var file=new BinaryReader(File.OpenRead("Logs/FryMeshy/rig.bin"))){
                int count=file.ReadInt32();
                if(count!=FishParts.Length)throw new InvalidDataException();
                V ReadV()=>new V(file.ReadSingle(),file.ReadSingle(),file.ReadSingle());
                for(int i=0;i<count;i++){
                    string part=file.ReadString();
                    string path=FishMesh(part);
                    var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
                    if(!mesh){mesh=new Mesh();AssetDatabase.CreateAsset(mesh,path);}
                    mesh.Clear();mesh.name="MeshyFry"+part;
                    var pivot=ReadV();
                    var pts=new V[file.ReadInt32()];
                    var indices=new int[file.ReadInt32()];
                    var uv=new Vector2[pts.Length];
                    for(int j=0;j<pts.Length;j++){
                        pts[j]=ReadV();uv[j]=new Vector2(file.ReadSingle(),file.ReadSingle());
                    }
                    for(int j=0;j<indices.Length;j++)indices[j]=file.ReadInt32();
                    mesh.vertices=pts;mesh.uv=uv;mesh.triangles=indices;
                    mesh.RecalculateNormals();mesh.RecalculateBounds();
                    EditorUtility.SetDirty(mesh);
                    var importer=AssetImporter.GetAtPath(path);
                    importer.userData=JsonUtility.ToJson(pivot);
                    AssetDatabase.WriteImportSettingsIfDirty(path);
                }
            }
            Mat("MeshyFry");
            AssetDatabase.SaveAssets();
            AddFryStage();
            Portrait();
            ArrivalReview.Suite();
        }
        public static void Portrait(){
            var scene=UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/FirstLight.unity");
            var subject=Object.FindFirstObjectByType<FirstLight>().transform.Find("Fry");
            var figure=Object.Instantiate(subject);
            figure.position=new V(0,0,0);
            figure.gameObject.SetActive(true);
            var camera=new GameObject("Studio").AddComponent<Camera>();
            camera.orthographic=true;camera.orthographicSize=.925f;camera.clearFlags=CameraClearFlags.SolidColor;
            camera.backgroundColor=new Color(.927f,.945f,.99f);
            camera.nearClipPlane=.1f;camera.farClipPlane=6;
            camera.transform.position=new V(0,.809f,-3);
            camera.cullingMask=1<<29;
            foreach(var t in figure.GetComponentsInChildren<Transform>())t.gameObject.layer=29;
            var output=RenderTexture.GetTemporary(1536,2048,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,4);
            var old=RenderTexture.active;
            var frame=new Texture2D(1536,2048,TextureFormat.RGB24,false);
            camera.targetTexture=output;
            Directory.CreateDirectory("Builds/Models");
            try{
                var foot=figure.Find("LegL").GetComponent<Renderer>().bounds.min.y;
                var hem=figure.Find("Dress").GetComponent<Renderer>().bounds.min.y;
                float ratio=(hem-foot)/(figure.Find("Head").GetComponent<Renderer>().bounds.max.y-foot);
                if(Mathf.Abs(foot)>.01f || ratio<.08f || ratio>.125f)throw new InvalidDataException("Proportions "+foot+" / "+ratio);
                Debug.Log("Fry studio PASS foot="+foot+" leg ratio="+ratio);
                foreach(int angle in new[]{0,35,90,180}){
                    figure.rotation=Quaternion.Euler(0,angle,0);
                    camera.Render();RenderTexture.active=output;
                    frame.ReadPixels(new Rect(0,0,1536,2048),0,0,false);
                    File.WriteAllBytes("Builds/Models/Fry"+angle+".png",frame.EncodeToPNG());
                }
            }finally{
                camera.targetTexture=null;RenderTexture.active=old;RenderTexture.ReleaseTemporary(output);
                Object.DestroyImmediate(frame);Object.DestroyImmediate(figure.gameObject);Object.DestroyImmediate(camera.gameObject);
            }
        }
        static Transform MeshyChild(Transform parent,Material mat){
            var root=Node(parent,"Fry");
            foreach(var part in FishParts){
                string path=FishMesh(part);
                var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if(!mesh)throw new FileNotFoundException(path);
                var pivot=JsonUtility.FromJson<V>(AssetImporter.GetAtPath(path).userData);
                var host=part.StartsWith("Fin")||part.StartsWith("Hair")?root.Find("Head"):root;
                var t=Node(host,part,host==root?pivot:pivot-host.localPosition);
                t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
                var r=t.gameObject.AddComponent<MeshRenderer>();
                r.sharedMaterial=mat;r.receiveShadows=false;
                r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            root.gameObject.SetActive(false);
            fryMaster=root;
            return root;
        }
    }
}
