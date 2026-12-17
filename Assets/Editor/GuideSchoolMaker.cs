using UnityEditor;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace Luma {
    public static partial class ReefMaker {
        static void BakeSchool(Transform root){
            var old=root.Find("GuideSchool");
            if(old)Object.DestroyImmediate(old.gameObject);
            var school=Node(root,"GuideSchool");
            var silkPaint=AssetDatabase.LoadAssetAtPath<Material>(Dir+"Silk.mat");
            var fish=new Shape();var fan=new Shape();
            // A turquoise back, ivory belly and brass lateral line. Match the
            // gold of the egg rather than any of the clickable food colours.
            V Round(float a,float v){
                float angle=PI*v, r=Sin(angle)*(.82f-.27f*Cos(angle));
                return new V(.034f*Cos(a)*r,.048f*Sin(a)*r,-.077f*Cos(angle));
            }
            void Stripe(float a,float b,int tone,int n){
                fish.Surface(n,14,tone,(u,v)=>Round(PI*Lerp(a,b,u),v),
                    (u,v)=>new Vector2(.22f+.55f*v+.12f*Sin(PI*u),(tone+.5f)/16f));
            }
            Stripe(-.085f,.03f,2,1);
            Stripe(.03f,.97f,3,8);
            Stripe(.97f,1.085f,2,1);
            Stripe(1.085f,1.915f,8,6);
            for(int k=-1;k<=1;k+=2){
                fish.Ball(0,k*.028f,.009f,.039f,.008f,.013f,.013f,0,10);
                fish.Ball(8,k*.034f,.013f,.043f,.003f,.004f,.004f,0,6);
                fish.Ball(2,k*.034f,-.006f,-.011f,.018f,.006f,.031f,-k*27,9);
                for(int i=0;i<3;i++){
                    var p=Round(k<0?PI-.4f:.4f,.5f-.075f*i);
                    fish.Ball(8,p.x,p.y,p.z,.003f,.003f,.004f,0,6);
                }
                var rot=Quaternion.Euler(k*39,0,0);
                fan.Surface(10,7,2,(u,v)=>rot*new V(.007f*Sin(v*PI)*Cos(2*u*PI),
                    .015f*Sin(v*PI)*Sin(2*u*PI),-.067f*Cos(.5f*PI*v)));
            }
            fish.Ball(2,0,.036f,-.012f,.007f,.017f,.031f,0,9);
            for(int j=0;j<3;j++){
                var pilot=fish.Bake(school,"Pilot"+j,"ReefGuideFish",silkPaint);
                fan.Bake(pilot,"Tail","ReefGuideTail",silkPaint,new V(0,0,-.058f));
            }
            school.gameObject.SetActive(false);
        }
    }
}
