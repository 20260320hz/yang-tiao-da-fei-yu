using System;
using System.IO;
using System.Reflection;
using UnityEditor.SceneManagement;
using UnityEngine;
using Luma;
using V=UnityEngine.Vector3;
using Object=UnityEngine.Object;

public static class GuideSchoolReview {
    const BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
    const string Scene="Assets/Scenes/FirstLight.unity";
    static void Check(bool ok,string what){
        if(!ok)throw new InvalidOperationException("GuideSchool: "+what);
    }
    public static void BakeAndCheck(){
        ReefMaker.AddFirstSteps();
        Run();
        DeskPoseReview.Run();
        FryFirstPlay.Run();
    }
    public static void Run(){
        Check(Application.isBatchMode,"batch only");
        Directory.CreateDirectory("Logs/GuideSchool");
        EditorSceneManager.OpenScene(Scene);
        var game=Object.FindFirstObjectByType<FirstLight>();
        var root=game.transform;
        var camera=Camera.main;
        var original=RenderTexture.active;
        var previous=camera.targetTexture;
        var rt=RenderTexture.GetTemporary(960,720,24);
        var image=new Texture2D(960,720,TextureFormat.RGB24,false);
        var mat=root.Find("Horizon").GetComponent<MeshRenderer>();
        var sky=Object.Instantiate(mat.sharedMaterial);
        try{
            game.preview=true;game.Bind();game.SeedPreview(8000);
            var type=typeof(FirstLight);
            object Act(string name,params object[] args)=>type.GetMethod(name,Flags).Invoke(game,args);
            type.GetField("sky",Flags).SetValue(game,sky);mat.sharedMaterial=sky;
            var view=new Pose(new V(.51f,1.08f,-.07f),Quaternion.Euler(0,36,0));
            camera.targetTexture=rt;camera.fieldOfView=66;camera.nearClipPlane=.03f;
            camera.transform.SetPositionAndRotation(view.position,view.rotation);
            Act("BeginArrival");Act("PlaceStage",view);
            const float t=FirstLight.TutorialAt+.5f;
            Act("FrameStage",view,t,.02f);game.Seek(t);Act("GuideFrame",t);
            var school=root.Find("GuideSchool");
            var pilot=school.Find("Pilot0");
            var pause=root.Find("TideDesk/Key1");
            Check(!school.gameObject.activeSelf && school.GetComponentsInChildren<Collider>(true).Length==0,"idle/collider");
            var home=root.localToWorldMatrix;
            var key=pause.localToWorldMatrix;
            void Look(float yaw,float pitch,int frames){
                var pose=new Pose(view.position,view.rotation*Quaternion.Euler(pitch,yaw,0));
                camera.transform.SetPositionAndRotation(pose.position,pose.rotation);
                for(int i=0;i<frames;i++)Act("FrameStage",pose,t,1f/72);
                Check(root.localToWorldMatrix==home && pause.localToWorldMatrix==key,"moved a button");
            }
            void Snap(string name){
                camera.Render();RenderTexture.active=rt;
                image.ReadPixels(new Rect(0,0,960,720),0,0,false);
                File.WriteAllBytes("Logs/GuideSchool/"+name+".jpg",image.EncodeToJPG(93));
            }
            Look(0,58,183);Check(!school.gameObject.activeSelf,"nod");
            foreach(int side in new[]{-1,1}){
                Look(side*91,0,95);Check(!school.gameObject.activeSelf,"short glance");
                Look(side*91,0,78);Check(pilot.gameObject.activeInHierarchy,"no lead");
                var local=pilot.localPosition;
                Snap(side<0?"Left":"Right");
                Look(side*91,0,21);
                Check(Mathf.Abs(pilot.localPosition.x)<Mathf.Abs(local.x) && pilot.localPosition.z>local.z,"wrong way");
                Look(0,0,1);Check(!school.gameObject.activeSelf,"did not leave");
            }
            Look(179,0,167);Check(school.gameObject.activeSelf,"rear");
            Act("OnApplicationFocus",false);Check(!school.gameObject.activeSelf,"OS overlap");
            Act("OnApplicationFocus",true);Look(0,0,5);Snap("Found");
            Look(-111.6f,0,1);Snap("Join");
            Look(-111.6f,-39,1);Snap("Clouds");
            Look(-111.6f,39,1);Snap("Below");
            Look(0,0,1);
            Act("Key",1,t);
            key=pause.localToWorldMatrix;
            var resume=root.Find("TideDesk/Key3");var place=resume.localToWorldMatrix;
            Look(-155,0,195);Check(school.gameObject.activeSelf && place==resume.localToWorldMatrix,"pause");
            Snap("Pause");Look(0,0,1);
            Check(!school.gameObject.activeSelf && (int)Act("Contact",resume.position,0f)==13,"resume contact");
            Debug.Log("GuideSchool PASS short glance, nod, left/right, rear, OS focus, pause and no moving keys");
        }finally{
            RenderTexture.active=original;camera.targetTexture=previous;
            RenderTexture.ReleaseTemporary(rt);Object.DestroyImmediate(image);Object.DestroyImmediate(sky);
            EditorSceneManager.OpenScene(Scene);
        }
    }
}
