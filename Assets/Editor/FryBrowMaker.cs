using UnityEditor;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace Luma {
    public static partial class ReefMaker {
        public static void BakeFryBrows(Transform head){
            if(!head || head.Find("Eyes"))return; // The procedural fallback has its own face layout.
            var ink=AssetDatabase.LoadAssetAtPath<Material>(Dir+"Fry.mat");
            int row=ink?6:7;
            if(!ink)ink=AssetDatabase.LoadAssetAtPath<Material>(Dir+"Silk.mat");
            cache??=new System.Collections.Generic.Dictionary<string,Mesh>();
            for(int side=-1;side<=1;side+=2){
                string name=side<0?"BrowL":"BrowR";
                var prior=head.Find(name);
                if(prior)Object.DestroyImmediate(prior.gameObject);
                // MeshyFryHead in head-local metres. The fringe exposes a slightly
                // narrower patch on the left. Keep the ends tucked under the hair.
                bool left=side<0;
                var stroke=new Shape();
                stroke.Surface(20,8,row,(u,v)=>{
                    float angle=2*PI*v;
                    float x=left?Lerp(.074f,.153f,u):Lerp(.059f,.147f,u);
                    float width=Pow(Max(0,Sin(PI*u)),.43f)*(1.22f-.69f*u);
                    float y=Lerp(-.021f,.022f,u)+.006f*Sin(PI*u);
                    // Follow the convex forehead rather than projecting a flat decal.
                    float front=left?.270f-.013f*u-.014f*u*u:.273f-.015f*u-.014f*u*u;
                    return new V(side*x,y+.0115f*width*Cos(angle),-front-.001f+.005f*width*Sin(angle));
                },(u,v)=>new Vector2(.47f+.24f*Cos(2*PI*v),(row+.5f)/16));
                string id="Fry"+name;
                cache.Remove(id);
                var brow=stroke.Bake(head,name,id,ink,new V(0,.274f,0));
                brow.gameObject.SetActive(false);
            }
        }
    }
}
