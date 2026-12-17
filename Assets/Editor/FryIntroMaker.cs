using UnityEditor;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace Luma {
    public static partial class ReefMaker {
        // Bake the set once. Only the cutaway fin, a few shoals and the two
        // foam crests move at runtime. Share all of the original lagoon meshes.
        public static void BakeIntro(Transform root){
            // Shared Meshy fluke, no extra collision target. Baking twice must not
            // leave an old tail protruding through the shell.
            var seed=root.Find("Seed");
            var oldTip=seed.Find("PeekTail");
            if(oldTip)Object.DestroyImmediate(oldTip.gameObject);
            var tail=root.Find("Fry/Tail");
            if(tail){
                var tip=Object.Instantiate(tail,seed,false);
                tip.name="PeekTail";
                tip.localPosition=V.zero;
                tip.gameObject.SetActive(false);
            }
            var old=root.Find("FirstSplash");
            if(old)Object.DestroyImmediate(old.gameObject);
            var intro=Node(root,"FirstSplash");
            var floor=Node(intro,"Bed");
            var sea=root.Find("Wilds/Biome1");
            Transform Copy(string name,Transform host){
                var child=Object.Instantiate(sea.Find(name),host,false);
                child.name=name;child.gameObject.SetActive(true);
                child.localPosition=V.zero;child.localRotation=Quaternion.identity;child.localScale=V.one;
                return child;
            }
            Copy("BlueWater",intro);
            foreach(var name in new[]{"Sand","Coral","Outcrops"})Copy(name,floor);
            for(int i=0;i<3;i++)Copy("Shoal"+i,intro);
            for(int i=0;i<7;i++)Copy("Bubbles"+i,intro);
            cache??=new System.Collections.Generic.Dictionary<string,Mesh>();
            var paint=AssetDatabase.LoadAssetAtPath<Material>(Dir+"Silk.mat");
            var tiny=new Shape();
            // Nearby shells, starfish and sea grass sell the second shot's scale.
            for(int s=-1;s<=1;s+=2){
                float x=s*(s>0?.305f:.413f),z=s>0?.78f:.89f;
                float y=-.755f;
                for(int j=0;j<5;j++){
                    float a=j*PI*.4f+.61f;
                    tiny.Surface(10,8,s>0?9:2,(u,v)=>{
                        float r=.116f*v;
                        float w=(1-v)*.052f;
                        return new V(x,y,z)+Rad(a,r,0)+Rad(a+PI*.5f,w*Cos(u*PI*2),w*.54f*Sin(u*PI*2));
                    });
                    tiny.Ball(8,x+.071f*Sin(a),y+.015f,z+.071f*Cos(a),.004f,.004f,.004f,0,6);
                }
                for(int j=0;j<13;j++){
                    var p=new V(s*(.39f+j*.052f),-.825f,.7f+Repeat(j*.373f,1));
                    float span=.2f+.29f*Abs(Sin(j*7));
                    tiny.Surface(4,9,15,(u,v)=>p+new V((u-.5f)*.072f*Sin(PI*v)+.059f*Sin(v*4+j),v*span,v*.055f));
                    tiny.Ball(j%2==0?3:2,p.x,p.y+.03f,p.z,.034f,.03f,.053f,0,8);
                }
            }
            tiny.Bake(floor,"Tidepool","FryTidepool",paint);
            var fin=new Shape();
            // Two curved, ribbed flukes and a dark trailing edge. The shot
            // grows the silhouette instead of moving a mesh into the eyes.
            for(int side=-1;side<=1;side+=2){
                V Point(float h,float w,float depth){
                    float arc=Sin(PI*h);
                    return new V(side*(.11f+.91f*h+.44f*arc*w),
                        -.43f+1.51f*h+.11f*arc-.37f*arc*w,
                        .19f*h*h+.035f*arc*Sin(22*w)+depth);
                }
                fin.Surface(40,36,11,(u,v)=>Point(v,Cos(u*PI*2),.13f*Sin(v*PI)*Sin(u*PI*2)),
                    (u,v)=>new Vector2(.20f+.48f*v+.1f*Sin(17*Cos(u*PI*2))-.13f*Sin(u*PI*2),11.5f/16));
                for(int i=-4;i<=4;i++){
                    float w=i*.24f;
                    fin.Arc(Abs(i)==4?7:i%2==0?3:6,v=>Point(v,w,-.14f*Sin(v*PI)*Sqrt(1-w*w)),Abs(i)==4?.019f:.006f);
                }
            }
            fin.Surface(32,24,11,(u,v)=>{
                float a=u*PI*2,b=(.5f-v)*PI;
                return new V(.31f*Cos(a)*Cos(b),-.48f+.56f*Sin(b),.07f+.13f*Sin(a)*Cos(b));
            },(u,v)=>new Vector2(.18f+.42f*v+.14f*Cos(4*PI*u),11.5f/16));
            fin.Bake(intro,"Whack","FryWhack",paint);
            var foam=new Shape();
            for(int j=0;j<44;j++){
                float a=j*2.39996f,r=.66f+.64f*Repeat(.527f*j,1),z=.09f*Sin(j*7);
                float h=.025f+.16f*Repeat(.373f*j,1);
                foam.Ball(j%4==0?8:3,r*Cos(a),r*Sin(a),z,h,.017f,.024f,a*Rad2Deg,8);
                foam.Ball(6,(r+h+.059f)*Cos(a),(r+h+.059f)*Sin(a),z,.024f,.021f,.026f,0,6);
                if(j%3==0)foam.Ring(3,r*Cos(a),r*Sin(a),z,.072f,.072f,.006f,0,360,14);
            }
            for(int i=0;i<2;i++)foam.Bake(intro,"Spray"+i,"FryFoam",paint);
            intro.gameObject.SetActive(false);
        }
    }
}
