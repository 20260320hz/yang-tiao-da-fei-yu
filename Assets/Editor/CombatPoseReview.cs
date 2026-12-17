using System;
using System.IO;
using System.Reflection;
using Luma;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;
using V=UnityEngine.Vector3;
using N=System.Numerics.Vector3;

// Offline contact sheet. Samples the real FryView, without starting a match or saving the scene.
public static class CombatPoseReview {
    public static void Run(){
        if(!Application.isBatchMode)throw new InvalidOperationException("Batch only");
        EditorSceneManager.OpenScene("Assets/Scenes/FirstLight.unity");
        var actor=Object.Instantiate(Object.FindFirstObjectByType<FirstLight>().transform.Find("Fry"));
        actor.gameObject.SetActive(true);
        foreach(var part in actor.GetComponentsInChildren<Transform>(true))part.gameObject.layer=29;
        var type=typeof(FirstLight).GetNestedType("FryView",BindingFlags.NonPublic);
        var view=Activator.CreateInstance(type,new object[]{actor});
        var g=new Genome{seed=302,lift=42,shell=31,pulse=73};
        g.Express();
        const int size=512;
        var cam=new GameObject("Combat studio").AddComponent<Camera>();
        cam.orthographic=true;cam.orthographicSize=1.03f;cam.cullingMask=1<<29;
        cam.transform.position=new V(-2.23f,1.17f,-3.34f);cam.transform.LookAt(V.up*.82f);
        cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.86f,.92f,.99f);
        var previous=RenderTexture.active;
        var rt=RenderTexture.GetTemporary(size,size,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,2);
        var atlas=new Texture2D(size*4,size*3,TextureFormat.RGB24,false);
        int frame=0;
        V Palm(string arm,float sign)=>actor.Find(arm).TransformPoint(new V(sign*.281f,-.256f,-.003f));
        void Shot(string label,Form form,Action<TideDuel.Swimmer> set){
            var u=new TideDuel.Swimmer(g,0){face=-N.UnitZ,choice=TideArts.Id(form,Tone.Wind),shots=1};
            set(u);
            float load=u.wind>0?1-u.wind/u.prep:0,guard=Mathf.Clamp01(u.guard*8);
            float push=Mathf.Clamp01(u.force*.018f),speed=Mathf.Clamp01(u.vel.Length()*.44f);
            actor.SetPositionAndRotation(V.zero,Quaternion.Euler(7*load-6*push,0,2*speed*Mathf.Sin(11)));
            actor.localScale=new V(1,1-.12f*guard+.054f*push,1);
            type.GetMethod("Animate").Invoke(view,new object[]{1f,speed,0f,load,push,0});
            type.GetMethod("Combat").Invoke(view,new object[]{u,1f,load,guard,push,speed});
            float low=10;
            foreach(string name in new[]{"LegL","LegR"}){
                var leg=actor.Find(name);
                foreach(var p in leg.GetComponent<MeshFilter>().sharedMesh.vertices)
                    low=Mathf.Min(low,leg.TransformPoint(p).y);
            }
            var l=Palm("ArmL",-1);var r=Palm("ArmR",1);
            if(!(Mathf.Abs(low)<.02f && V.Dot(actor.forward,V.forward)>.79f && actor.position.x==0 && actor.position.z==0))
                throw new Exception("CombatPoseReview "+label+" floor "+low);
            if(label=="heavy" && !(l.z<-.41f && l.z<r.z-.3f) || label=="block" && !(l.z<-.29f && r.z<-.29f))
                throw new Exception("CombatPoseReview "+label+" palms "+l+" / "+r);
            cam.Render();RenderTexture.active=rt;
            atlas.ReadPixels(new Rect(0,0,size,size),frame%4*size,(2-frame/4)*size,false);
            Debug.Log($"CombatPoseReview {frame++} {label} floor={low:F4} L={l} R={r}");
        }
        try{
            cam.targetTexture=rt;
            Shot("wind",Form.Rush,u=>{u.shots=0;u.wind=.09f;u.prep=.24f;});
            Shot("drive",Form.Rush,u=>{u.dash=.23f;u.vel=-N.UnitZ*4;u.force=72;});
            Shot("stop",Form.Rush,u=>{u.contact=true;u.rest=.155f;});
            Shot("miss",Form.Rush,u=>u.rest=.115f);
            Shot("block",Form.Fan,u=>{u.guard=.12f;u.impact=.31f;});
            Shot("riposte",Form.Fan,u=>{u.choice=TideArts.Id(Form.Fan,Tone.Wind,8);u.flash=.2f;});
            Shot("hook",Form.Fan,u=>u.flash=.12f);
            Shot("heavy",Form.Fan,u=>{u.heavy=true;u.flash=.17f;});
            Shot("left",Form.Dart,u=>{u.dodge=.19f;u.slip=-N.UnitX;});
            Shot("right",Form.Dart,u=>{u.dodge=.19f;u.slip=N.UnitX;});
            Shot("hit",Form.Dart,u=>u.impact=.305f);
            Shot("cast",Form.Ray,u=>u.flash=.21f);
            atlas.Apply(false);
            File.WriteAllBytes("Logs/CombatPoses.jpg",atlas.EncodeToJPG(95));
            Debug.Log("CombatPoseReview PASS");
        }finally{
            cam.targetTexture=null;RenderTexture.active=previous;RenderTexture.ReleaseTemporary(rt);
            Object.DestroyImmediate(atlas);Object.DestroyImmediate(cam.gameObject);Object.DestroyImmediate(actor.gameObject);
        }
    }
}
