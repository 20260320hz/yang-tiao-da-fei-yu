using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using V=UnityEngine.Vector3;

namespace Luma {
    public static partial class ReefMaker {
        public static void AddFirstSteps(){
            var scene=EditorSceneManager.OpenScene("Assets/Scenes/FirstLight.unity");
            cache=new System.Collections.Generic.Dictionary<string,Mesh>();
            BakeCoach(Object.FindFirstObjectByType<FirstLight>().transform);
            AssetDatabase.SaveAssets();
            if(!EditorSceneManager.SaveScene(scene))throw new System.Exception("Could not save coaching rig");
        }
        static void BakeCoach(Transform root){
            BakeTrial(root);BakeIntro(root);
            // Six effects from the retired prologue are always hidden by
            // FirstLight. Keep the transforms used by old reference checks.
            // Never strip the identically named shields under the arena.
            foreach(string path in new[]{"Keeper","Rift","Stream","Ward","Front","Nova"}){
                var retired=root.Find(path);
                if(!retired)continue;
                retired.gameObject.SetActive(false);
                foreach(var item in retired.GetComponentsInChildren<MeshRenderer>(true))
                    Object.DestroyImmediate(item);
                foreach(var item in retired.GetComponentsInChildren<MeshFilter>(true))
                    Object.DestroyImmediate(item);
            }
            BakeShellPins(root);
            BakeQuestGifts(root);
            BakeCourier(root);
            BakeSchool(root);
            BakeLids(root.Find("Fry/Head"));
            BakeLids(root.Find("Garden/Cub/Lineage/Fry/Head"));
            BakeFryBrows(root.Find("Garden/Cub/Lineage/Fry/Head"));
            BakeDuelExpressions(root);
            if(root.Find("FirstSteps"))Object.DestroyImmediate(root.Find("FirstSteps").gameObject);
            var coach=Node(root,"FirstSteps");
            var atlas=Mat("FirstSteps");Transparent(atlas);
            for(int i=0;i<10;i++){
                var line=new Shape();
                line.Surface(1,1,0,(u,v)=>new V((u-.5f)*.68f,(.5f-v)*.085f,0),
                    (u,v)=>new Vector2(u,1-(128*i+3+122*v)/2048));
                line.Bake(coach,"Cue"+i,"FirstTip"+i,atlas).gameObject.SetActive(false);
            }
            var desk=root.Find("TideDesk");
            if(desk.Find("Key63"))Object.DestroyImmediate(desk.Find("Key63").gameObject);
            var tool=new Shape();
            tool.Surface(1,1,0,(u,v)=>new V((u-.5f)*.148f,(.5f-v)*.037f,0),
                (u,v)=>new Vector2(.5f*u,1-(1280+128*v)/2048));
            var toggle=tool.Bake(desk,"Key63","FirstTools",atlas);
            toggle.gameObject.AddComponent<BoxCollider>().size=new V(.151f,.057f,.025f);
            toggle.gameObject.SetActive(false);
            // Small, three-dimensional teaching pointer. The fingertip is its pivot.
            var hand=new Shape();
            hand.Ball(3,.013f,-.073f,0,.033f,.036f,.015f,0,20);
            hand.Ball(7,.013f,-.099f,0,.028f,.011f,.017f);
            hand.Ball(2,.013f,-.095f,-.006f,.029f,.004f,.013f);
            hand.Ball(3,0,-.033f,0,.009f,.033f,.009f,0,16);
            hand.Ball(8,0,-.011f,-.005f,.006f,.009f,.006f);
            for(int i=0;i<3;i++)
                hand.Ball(3,.015f+i*.012f,-.051f+i*.004f,.005f,.008f,.017f,.012f,-3-i*4);
            hand.Ball(3,-.017f,-.064f,0,.009f,.025f,.011f,43);
            var ring=new Shape();ring.Ring(2,0,0,0,.034f,.034f,.0026f);
            var silkMat=AssetDatabase.LoadAssetAtPath<Material>(Dir+"Silk.mat");
            hand.Bake(coach,"Glove","FirstPointer",silkMat).gameObject.SetActive(false);
            ring.Bake(coach,"Halo","FirstCircle",silkMat).gameObject.SetActive(false);
            coach.gameObject.SetActive(false);
        }
    }
}
