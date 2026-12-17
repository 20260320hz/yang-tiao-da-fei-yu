using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Luma {
    public static partial class ReefMaker {
        static void BakeDuelExpressions(Transform root){
            var source=root.Find("Garden/Cub/Lineage/Fry/Head");
            for(int i=0;i<2;i++){
                var ring=root.Find("Voyage/Forum/Runner"+i+"/Lineage/Fry/Head");
                var inset=root.Find("Voyage/Closeup"+i+"/Bust/Fry/Head");
                foreach(var head in new[]{ring,inset}){
                    if(!head)continue;
                    foreach(string part in new[]{"BlinkLids","SmileLids","BrowL","BrowR"}){
                        var face=source.Find(part);
                        if(!face)continue;
                        var old=head.Find(part);
                        if(old)Object.DestroyImmediate(old.gameObject);
                        var copy=Object.Instantiate(face,head,false);
                        copy.name=part;
                        copy.gameObject.SetActive(false);
                    }
                }
            }
        }
        public static void AddFryStage(){
            var scene=EditorSceneManager.OpenScene("Assets/Scenes/FirstLight.unity");
            cache=new System.Collections.Generic.Dictionary<string,Mesh>();
            var root=Object.FindFirstObjectByType<FirstLight>().transform;
            BakeFry(root);BakeFry(root.Find("Garden/Cub/Lineage"));
            for(int i=0;i<2;i++){
                BakeFry(root.Find("Voyage/Forum/Runner"+i+"/Lineage"));
                BakeFry(root.Find("Voyage/Closeup"+i+"/Bust"));
            }
            BakeIntro(root);
            BakeShellPins(root);
            BakeLids(root.Find("Garden/Cub/Lineage/Fry/Head"));
            BakeFryBrows(root.Find("Garden/Cub/Lineage/Fry/Head"));
            BakeDuelExpressions(root);
            AssetDatabase.SaveAssets();
            if(!EditorSceneManager.SaveScene(scene))throw new System.Exception("Cannot save Fry");
        }
    }
}
