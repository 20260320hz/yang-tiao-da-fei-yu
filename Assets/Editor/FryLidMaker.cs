using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace Luma {
    public static partial class ReefMaker {
        // Project two small lids onto the unmodified Meshy face at bake time.
        // Sample skin and lash colour from the original painted face. No
        // readback, material instantiation, skinning or mesh edits on device.
        static void BakeLids(Transform head){
            if(!head || head.Find("Eyes"))return;
            var source=head.GetComponent<MeshFilter>().sharedMesh;
            if(source.name!="MeshyFryHead")throw new System.InvalidOperationException("Review lid landmarks after a change of sculpt.");
            var points=source.vertices;
            var index=source.triangles;
            var tris=new System.Collections.Generic.List<int>();
            for(int i=0;i<index.Length;i+=3){
                var p=points[index[i]];
                if(p.y>.022f && p.y<.32f && Abs(p.x)<.26f && p.z<-.16f)tris.Add(i);
            }
            float Depth(float x,float y){
                // Avoid the fringe which is in front of the skin.
                float guess=.275f-.91f*x*x+.177f*(y-.19f);
                if(y<.105f)guess+=.009f;
                float depth=0;
                foreach(int i in tris){
                    V a=points[index[i]],b=points[index[i+1]]-a,c=points[index[i+2]]-a;
                    float d=b.x*c.y-b.y*c.x;
                    if(Abs(d)<1e-9f)continue;
                    float u=((x-a.x)*c.y-(y-a.y)*c.x)/d;
                    float v=(b.x*(y-a.y)-b.y*(x-a.x))/d;
                    if(u<-.0001f || v<-.0001f || u+v>1.0001f)continue;
                    float z=-(a.z+b.z*u+c.z*v);
                    if(z<guess+(Abs(x)>.16f?.022f:.018f))depth=Max(depth,z);
                }
                return depth>guess-.022f?depth:guess-.004f;
            }
            var ink=head.GetComponent<MeshRenderer>().sharedMaterial;
            foreach(bool joy in new[]{false,true}){
                string name=joy?"SmileLids":"BlinkLids";
                var prior=head.Find(name);
                if(prior)Object.DestroyImmediate(prior.gameObject);
                var s=new Shape();
                // Follow the eye socket between the fringe and the side locks.
                // Stations descend from brow to cheek in head-local coordinates.
                float[] outer={.153f,.168f,.176f,.186f,.194f,.202f,.205f,.206f,.205f,.2f,.195f,.19f,.184f,.178f,.168f,.157f,.144f};
                float[] inner={.077f,.067f,.059f,.053f,.052f,.052f,.052f,.054f,.056f,.057f,.058f,.059f,.061f,.064f,.068f,.073f,.083f};
                for(int side=-1;side<=1;side+=2){
                    V Point(float x,float y,float dz){
                        x=side*x+(side<0?-.003f:0);
                        return new V(x,y,-Depth(x,y)-dz);
                    }
                    s.Surface(25,16,0,(u,v)=>{
                        if(side<0)u=1-u;
                        int j=RoundToInt(v*16);
                        float y=Lerp(.262f,.108f,v);
                        float x=Lerp(inner[j],outer[j],u);
                        return Point(x,y,.0041f);
                    },(u,v)=>{
                        float x=side<0?1-u:u;
                        float cheek=SmoothStep(0,1,InverseLerp(.78f,1,v))*Sin(PI*x);
                        // Stay below the painted nose highlight across the whole UV ramp.
                        return new Vector2(.319f,.785f+.034f*cheek);
                    });
                    s.Surface(22,2,0,(u,v)=>{
                        if(side<0)u=1-u;
                        float arc=Sin(PI*u);
                        float x=Lerp(.061f,.174f,u);
                        float y=.169f+.004f*u+(joy?.024f:-.013f)*arc+.018f*Pow(u,10);
                        return Point(x,y+(.5f-v)*.014f*Pow(Max(0,arc),.51f),.0075f);
                    },(u,v)=>new Vector2(.27855f,.80811f));
                }
                if(joy){
                    // The original little pout is right under the nose. Keep it
                    // while blinking, lift the corners only for the happy pose.
                    s.Surface(10,6,0,(u,v)=>{
                        float x=Lerp(-.028f,.028f,u),y=Lerp(.096f,.064f,v);
                        return new V(x,y,-Depth(x,y)-.0017f);
                    },(u,v)=>new Vector2(.315f,.787f));
                    s.Surface(18,2,0,(u,v)=>{
                        float x=Lerp(-.021f,.021f,u),arc=Max(0,Sin(PI*u));
                        float y=.088f-.014f*arc+(.5f-v)*.0048f*Sqrt(arc);
                        return new V(x,y,-Depth(x,y)-.0038f);
                    },(u,v)=>new Vector2(.32274f,.78429f));
                }
                cache.Remove("Fry"+name);
                s.Bake(head,name,"Fry"+name,ink).gameObject.SetActive(false);
            }
        }
    }
}