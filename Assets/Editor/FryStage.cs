using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Luma {
    public static partial class ReefMaker {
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
            AssetDatabase.SaveAssets();
            if(!EditorSceneManager.SaveScene(scene))throw new System.Exception("Cannot save Fry");
        }
    }
}
