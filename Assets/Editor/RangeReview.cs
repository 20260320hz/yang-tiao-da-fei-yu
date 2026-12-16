using System;
using System.IO;
using System.Reflection;
using UnityEditor.SceneManagement;
using UnityEngine;
using Luma;
using Object=UnityEngine.Object;

public static class RangeReview {
    const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
    static void Check(bool ok,string error){if(!ok)throw new InvalidOperationException(error);}
    public static void Remake(){ReefMaker.BakeRange();Run();}
    public static void Run(){
        if(!Application.isBatchMode)throw new Exception("Batch only");
        const string path="Assets/Scenes/FirstLight.unity";
        EditorSceneManager.OpenScene(path);
        var c=Object.FindFirstObjectByType<FirstLight>();c.preview=true;c.Bind();c.SeedPreview(737);
        var type=c.GetType();
        object Read(string key)=>type.GetField(key,flags).GetValue(c);
        object Act(string key,params object[] a)=>type.GetMethod(key,flags).Invoke(c,a);
        var dome=c.transform.Find("Horizon").GetComponent<MeshRenderer>();
        var sky=Object.Instantiate(dome.sharedMaterial);dome.sharedMaterial=sky;type.GetField("sky",flags).SetValue(c,sky);
        var cam=Camera.main;var rot=cam.transform.rotation;
        var rt=RenderTexture.GetTemporary(1280,800,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,2);
        var old=RenderTexture.active;cam.targetTexture=rt;
        var tex=new Texture2D(1280,800,TextureFormat.RGB24,false);
        float time=15.2f;
        void Step(float dt=1f/24){time+=dt;c.Seek(time);}
        void Click(int n){
            var b=c.transform.Find("TideDesk/Key"+n);
            Check(b.gameObject.activeInHierarchy && (int)Act("Pick",b)==10+n && (int)Act("Contact",b.position,0f)==10+n,"Key "+n);
            Act("Key",n,time);Step();
        }
        const string dest="Logs/OpenHabitat/";
        Directory.CreateDirectory(dest);
        bool movie=Array.IndexOf(Environment.GetCommandLineArgs(),"-tour")>=0;
        int frames=0;
        void Snap(string name){
            cam.Render();RenderTexture.active=rt;
            tex.ReadPixels(new Rect(0,0,1280,800),0,0,false);
            File.WriteAllBytes(dest+name+".jpg",tex.EncodeToJPG(92));
        }
        void Render(){if(movie)Snap($"take-{frames++:D4}");}
        try{
            c.Seek(time);c.Choose(0,time);Step(2);c.Choose(1,time);Step(.58f);
            var garden=c.transform.Find("Garden");
            var pet=garden.Find("Cub");
            var wilds=c.transform.Find("Wilds");
            bool Active(Transform t)=>t.gameObject.activeInHierarchy;
            Check(Active(wilds) && !Active(garden.Find("MoonPool")) && !Active(c.transform.Find("Voyage/Atrium")),"Enclosure still visible");
            for(int i=0;i<85;i++){
                if(i==9)Act("CallStar",garden.Find("Fruit2"));
                Step();Render();
            }
            Snap("meadow");
            Click(27);
            float min=99,max=0,low=99,high=0;
            int mask=0;
            var dna=Convert.ToBase64String(((Genome)Read("friend")).Pack());
            for(int i=0;i<656;i++){
                if(i==210 || i==430 || i==643)Click(24+(int)Read("biome"));
                if(i==315){
                    Click(1);var where=pet.position;var bird=wilds.Find("Sprite1").position;
                    Step(6);Check(pet.position==where && wilds.Find("Sprite1").position==bird,"Pause drift");
                    time-=6;Click(3);
                }
                Step();
                int selected=(int)Read("biome");
                for(int k=0;k<3;k++)Check(Active(wilds.Find("Biome"+k))==(selected==k),"Map mismatch");
                var pos=c.transform.InverseTransformPoint(pet.position);
                float r=new Vector2(pos.x,pos.z).magnitude;
                min=Mathf.Min(min,r);max=Mathf.Max(max,r);low=Mathf.Min(low,pos.y);high=Mathf.Max(high,pos.y);
                mask|=1<<((pos.x>0?1:0)+(pos.z>0?2:0));
                var sight=pet.position+Vector3.up*.42f-cam.transform.position;
                var heading=Quaternion.LookRotation(sight);
                cam.transform.rotation=Quaternion.Slerp(cam.transform.rotation,heading,.19f);
                if(i==95 || i==272 || i==516 || i==589)Snap("run"+i);
                Render();
            }
            Check(mask==15 && min>1.5f && max-min>.69f && high-low>1.1f,"Range insufficient");
            Check(dna==Convert.ToBase64String(((Genome)Read("friend")).Pack()),"Exploration changed growth");
            Click(28);
            for(int j=0;j<88;j++){
                Step();cam.transform.rotation=Quaternion.Slerp(cam.transform.rotation,rot,.11f);Render();
            }
            Snap("recall");
            Check(!(bool)Read("roaming") && Active(garden.Find("Beacon")),"Did not return");
            Click(24);Snap("sea");
            var sea=wilds.Find("Biome1");Check(Active(sea.Find("Coral")) && !sea.Find("Ripples"),"Not submerged");
            var fish=sea.Find("Shoal0");var air=sea.Find("Bubbles0");
            var x=fish.position;var y=air.position;
            for(int j=0;j<10;j++)Step();
            Check(x!=fish.position && air.position!=y,"Still water");
            cam.transform.rotation=Quaternion.Euler(-55,0,0);Snap("up");
            cam.transform.rotation=Quaternion.Euler(32,128,0);Snap("bed");
            cam.transform.rotation=rot;
            Click(25);Snap("sky");
            void Settle(){for(int j=0;j<64;j++)Step();}
            Click(27);Settle();Click(30);Settle();
            Check(!(bool)Read("roaming") && (bool)Read("completed"),"Keep from a trip");
            Click(27);Settle();Click(35);Settle();
            Check(!(bool)Read("roaming") && (bool)Read("showing"),"Reveal from a trip");
            Click(36);Click(27);Settle();Click(37);Settle();
            Check(!(bool)Read("roaming") && Read("gameBall")!=null && Active(wilds.Find("PocketSun")),"Sun from a trip");
            Click(36);Click(27);Settle();Click(31);Settle();
            Check(!(bool)Read("roaming") && !(bool)Read("completed"),"Continue from a trip");
            Click(27);Click(10);
            Check(c.Step==FirstLight.Chapter.Fight && !Active(wilds),"Biome leaked to battle");
            Click(0);Click(9);Step();
            Check(c.Step==FirstLight.Chapter.Hub && Active(wilds) && Active(wilds.Find("Biome2")),"Lost sky");
            Debug.Log($"RangeTest PASS quadrants={mask} radius={min:F2}..{max:F2} height={high-low:F2} frames={frames}");
        }finally{
            cam.transform.rotation=rot;cam.targetTexture=null;RenderTexture.active=old;
            RenderTexture.ReleaseTemporary(rt);Object.DestroyImmediate(tex);Object.DestroyImmediate(sky);
            EditorSceneManager.OpenScene(path);
        }
    }
}
