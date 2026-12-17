using UnityEditor;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace Luma {
    public static partial class ReefMaker {
        // The portal itself receives spatial hits. Its rotating trim, the two
        // blades and the dialogue strips never compete with the hit target.
        static void BakeTrial(Transform root){
            var old=root.Find("ReefTrial");
            if(old)Object.DestroyImmediate(old.gameObject);
            var group=Node(root,"ReefTrial");
            var snack=Object.Instantiate(root.Find("Wilds/Pantry/Snack2"),group,false);
            snack.name="Seconds";
            snack.gameObject.SetActive(false);
            var paint=AssetDatabase.LoadAssetAtPath<Material>(Dir+"Silk.mat");
            var plate=new Shape();
            plate.Ball(7,0,0,0,.060f,.060f,.009f,0,32);
            plate.Ring(2,0,0,-.001f,.059f,.059f,.0023f);
            plate.Ring(11,0,0,-.005f,.054f,.054f,.0009f);
            var portal=plate.Bake(group,"Portal","FryTrialPlate",paint);
            portal.gameObject.AddComponent<SphereCollider>().radius=.078f;
            var fins=new Shape();
            for(int j=0;j<2;j++){
                // Blade space in millimetres. The spreading rays form a
                // fish fin along the outer edge of each curved blade.
                int side=j==0?-1:1, shade=j==0?11:2;
                V P(float x,float y,float z=0)=>new V(side*(.736f*x+.677f*y),
                    .736f*y-.677f*x,-14-j*5+z)*.001f;
                for(int i=0;i<3;i++){
                    float h=54-9*i,w=7+5*i;
                    fins.Surface(8,12,shade,(u,v)=>{
                        float belly=Sin(PI*v);
                        float centre=w*(v*v-.53f*belly);
                        return P(centre+(7-i*1.6f)*belly*Cos(u*2*PI),
                            -14+(h+14)*v,1.65f*belly*Sin(u*2*PI)+i*.95f);
                    });
                    fins.Arc(i==0?8:6,t=>P(w*(t*t-.53f*Sin(PI*t)),-14+(h+14)*t,
                        -1.62f*Sin(PI*t)+i*.95f),i==0?.00082f:.00055f);
                }
                fins.Arc(2,t=>P(0,-40+t*26),.0034f);
                fins.Arc(shade,t=>P(-13+26*t,-12-5*Sin(PI*t),-2),.0029f);
                var pommel=P(0,-41);
                fins.Ball(shade,pommel.x,pommel.y,pommel.z,.0056f,.0056f,.004f);
            }
            Nova(fins,8,new V(0,0,-.025f),.011f);
            fins.Bake(portal,"Fins","FryTrialFins",paint);
            var halo=new Shape();
            for(int i=0;i<4;i++){
                int color=i%2==0?2:11;
                halo.Ring(color,0,0,-.002f,.067f,.067f,.00145f,90*i+9,90*i+81,15);
                float a=i*PI*.5f;
                Nova(halo,color,new V(.067f*Cos(a),.067f*Sin(a),-.004f),.0087f,90*i-90);
                halo.Ball(8,.067f*Cos(a+.7854f),.067f*Sin(a+.7854f),-.003f,.002f,.002f,.002f,0,7);
            }
            halo.Bake(portal,"Orbit","FryTrialOrbit",paint);
            portal.gameObject.SetActive(false);
            var atlas=Mat("FryTrial");
            Transparent(atlas);
            for(int i=0;i<16;i++){
                var text=new Shape();
                text.Surface(1,1,0,(u,v)=>new V((u-.5f)*.52f,(.5f-v)*.065f,0),
                    (u,v)=>new Vector2(u,1-(128*i+2+124*v)/2048));
                text.Bake(group,"Line"+i,"FryTrialLine"+i,atlas).gameObject.SetActive(false);
            }
            group.gameObject.SetActive(false);
        }
    }
}
