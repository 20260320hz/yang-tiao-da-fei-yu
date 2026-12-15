using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace Luma {
    public static partial class ReefMaker {
        public static void BakePlaymates(){
            var stage=EditorSceneManager.OpenScene("Assets/Scenes/FirstLight.unity");
            cache=new System.Collections.Generic.Dictionary<string,Mesh>();
            var root=Object.FindFirstObjectByType<FirstLight>().transform;
            AddEra(root);
            BindScore(root.GetComponent<FirstLight>());
            AssetDatabase.SaveAssets();
            if(!EditorSceneManager.SaveScene(stage))throw new System.Exception("Cannot save FirstLight");
        }
        static void BakeSun(Transform root){
            var range=root.Find("Wilds");
            foreach(string name in new[]{"PocketSun","FireTrail","ThirdWheel"}){
                if(range.Find(name))Object.DestroyImmediate(range.Find(name).gameObject);
            }
            var paint=Mat("Glaze");
            var star=new Shape();var rays=new Shape();var specs=new Shape();
            star.Ball(7,0,0,0,.069f,.069f,.069f,0,21);
            // One smug face, soft cheeks, a crown of bent, laminated starbursts.
            for(int side=-1;side<=1;side+=2){
                star.Ball(10,side*.043f,-.011f,-.05f,.011f,.0045f,.008f,side*14,9);
                star.Ball(4,side*.023f,.005f,-.064f,.009f,.014f,.0066f,side*9,12);
                star.Ball(11,side*.022f-.002f,.009f,-.070f,.0034f,.0038f,.0033f,0,8);
                specs.Ball(4,side*.024f,.004f,-.074f,.025f,.019f,.004f,-side*4,12);
                specs.Ball(11,side*.024f-.005f,.011f,-.078f,.002f,.009f,.002f,34,6);
            }
            specs.Ball(4,0,.012f,-.073f,.057f,.004f,.004f,0,9);
            star.Arc(15,t=>new V(.019f*t-.0095f,-.014f-.005f*Sin(t*PI),-.067f),.00165f);
            for(int i=0;i<12;i++){
                Quaternion q=Quaternion.Euler(0,0,30*i);
                Spindle(rays,i%2==0?7:6,q*V.up*.058f,q*new V(.025f,.084f,0),
                    q*new V(-.006f,i%2==0?.101f:.089f,0),.015f,.0005f,.63f,6,5);
            }
            var starRoot=star.Bake(range,"PocketSun","HappySun",paint);
            rays.Bake(starRoot,"Corona","HappyCorona",paint);
            specs.Bake(starRoot,"Shades","HappyGlasses",paint);
            var halo=new Shape();
            Band(halo,11,V.zero,Quaternion.Euler(21,32,0),.117f,.117f,.0021f,36,.64f);
            Nova(halo,11,new V(0,.11f,.02f),.018f);
            halo.Bake(starRoot,"Ring","HappyRing",paint);
            starRoot.gameObject.AddComponent<SphereCollider>().radius=.119f;
            var trail=Node(range,"FireTrail");var ember=new Shape();
            Nova(ember,7,V.zero,.034f,19);Nova(ember,11,V.right*.044f,.011f,52);
            for(int i=0;i<8;i++)ember.Bake(trail,"Spark"+i,"HappyDash",paint);
            var friend=Node(range,"ThirdWheel");
            for(int i=0;i<3;i++){
                var mini=star.Bake(friend,"Sun"+i,"HappySun",paint);
                rays.Bake(mini,"Corona","HappyCorona",paint);
                if(i==0)specs.Bake(mini,"Glasses","HappyGlasses",paint);
            }
            trail.gameObject.SetActive(false);starRoot.gameObject.SetActive(false);
            friend.gameObject.SetActive(false);
        }
    }
}
