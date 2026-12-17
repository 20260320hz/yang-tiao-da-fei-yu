using System;
using System.IO;
using UnityEngine;
using UnityEditor.SceneManagement;
using Luma;
using Object=UnityEngine.Object;
using V=UnityEngine.Vector3;

// Close-up turntable of the actual scene mesh. The camera here belongs to
// this isolated batch review only. Never rotate the player's headset view.
public static class FryFaceReview {
    public static void Run(){
        ReefMaker.AddFirstSteps();
        Check();
    }
    public static void Check(){
        if(!Application.isBatchMode)throw new InvalidOperationException("Batch only");
        Directory.CreateDirectory("Logs/Face");
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/FirstLight.unity");
        var root=Object.FindFirstObjectByType<FirstLight>().transform;
        var head=root.Find("Garden/Cub/Lineage/Fry/Head");
        var model=Object.Instantiate(head);
        var cam=Camera.main;
        root.gameObject.SetActive(false);
        model.gameObject.SetActive(true);
        model.SetPositionAndRotation(V.zero,Quaternion.identity);model.localScale=V.one;
        var blink=model.Find("BlinkLids");var smile=model.Find("SmileLids");
        var mat=model.GetComponent<MeshRenderer>().sharedMaterial;
        foreach(var lid in new[]{blink,smile}){
            if(!lid || lid.gameObject.activeSelf || lid.GetComponent<Collider>() ||
               lid.GetComponent<MeshFilter>().sharedMesh.vertexCount>1500 ||
               lid.GetComponent<MeshRenderer>().sharedMaterial!=mat)
                throw new InvalidOperationException("Invalid eyelid");
        }
        var old=RenderTexture.active;
        var rt=RenderTexture.GetTemporary(720,540,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,4);
        var frame=new Texture2D(720,540,TextureFormat.RGB24,false);
        try{
            cam.targetTexture=rt;cam.fieldOfView=27;cam.nearClipPlane=.03f;
            cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.65f,.83f,.92f);
            var focus=new V(0,.21f,-.20f);
            foreach(int angle in new[]{0,42,-42,65,-65}){
                cam.transform.position=focus+Quaternion.Euler(angle*.19f,angle,0)*V.back*.97f;
                cam.transform.LookAt(focus);
                foreach(string mode in new[]{"Open","Blink","Smile"}){
                    blink.gameObject.SetActive(mode=="Blink");
                    smile.gameObject.SetActive(mode=="Smile");
                    cam.Render();RenderTexture.active=rt;
                    frame.ReadPixels(new Rect(0,0,720,540),0,0,false);
                    File.WriteAllBytes($"Logs/Face/{mode}{angle}.jpg",frame.EncodeToJPG(96));
                }
            }
        }finally{
            cam.targetTexture=null;RenderTexture.active=old;RenderTexture.ReleaseTemporary(rt);
            Object.DestroyImmediate(frame);Object.DestroyImmediate(model);
            EditorSceneManager.OpenScene(scene.path);
        }
        Debug.Log("FryFaceReview PASS 15 views, original material and no extra collider");
    }
}