using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace Luma {
    public static partial class ReefMaker {
        static Transform fryMaster;
        static Material FryPaint(){
            string[] rows={
                "ea9e9b ffe3d9 fff1e9","182866 3956ab 819be9","162157 4083df 7cd9ff",
                "0d1030 202b5b 424d97","9599c3 e5e7fc ffffff","854f36 ebc384 fff6cd",
                "171426 241831 362342","161f5d 387cd7 84e6ff","ffffff ffffff ffffff",
                "c45774 ffaaac ffd2cc","0d1542 192955 214e86","3c5baa 96c8ff d2f5ff",
                "302048 395998 5575d1","1b214c 303b78 5466b1","4973cf 77a2fc b1c9ff","341735 73374b c35670"
            };
            var img=new Texture2D(256,256,TextureFormat.RGB24,false);
            for(int i=0;i<rows.Length;i++){
                var c=rows[i].Split(' ');
                var a=ColorOf(c[0]);var b=ColorOf(c[1]);var d=ColorOf(c[2]);
                for(int x=0;x<256;x++){
                    float u=x/255f;
                    var ink=u<.55f?Color.Lerp(a,b,u/.55f):Color.Lerp(b,d,(u-.55f)/.45f);
                    for(int j=0;j<16;j++)img.SetPixel(x,i*16+j,ink);
                }
            }
            System.IO.File.WriteAllBytes("Assets/Reef/Fry.png",img.EncodeToPNG());
            Object.DestroyImmediate(img);
            return Mat("Fry");
        }
        public static Transform BakeFry(Transform parent){
            var prior=parent.Find("Fry");
            if(prior)Object.DestroyImmediate(prior.gameObject);
            if(fryMaster && fryMaster.gameObject.scene==parent.gameObject.scene){
                var twin=Object.Instantiate(fryMaster,parent,false);
                twin.name="Fry";twin.localPosition=V.zero;twin.localRotation=Quaternion.identity;twin.localScale=V.one;
                twin.gameObject.SetActive(false);
                return twin;
            }
            var imported=AssetDatabase.LoadAssetAtPath<Material>(FishMat);
            if(imported)return MeshyChild(parent,imported);
            var root=Node(parent,"Fry");
            var mat=FryPaint();
            cache??=new Dictionary<string,Mesh>();
            Transform Part(Shape m,string n,Transform host,V p){
                string key="Fry"+n;
                cache.Remove(key);
                return m.Bake(host,n,key,mat,p);
            }
            // Cubic tapered locks, flukes and sleeves with painted bands of light.
            void Lock(Shape m,int row,V a,V b,V c,V d,float width,float depth,float taper=.63f){
                m.Surface(8,10,row,(u,v)=>{
                    float s=1-v,q=u*PI*2;
                    V center=a*(s*s*s)+b*(3*s*s*v)+c*(3*s*v*v)+d*(v*v*v);
                    V dir=(b-a)*(s*s)+(c-b)*(2*s*v)+(d-c)*(v*v);
                    V axis=new V(-dir.y,dir.x,0).normalized;
                    float r=Pow(Max(0,Sin(PI*v)),taper);
                    return center+r*(axis*width*Cos(q)+V.forward*depth*Sin(q));
                },(u,v)=>new Vector2(Clamp01(.38f+.25f*v-.21f*Sin(2*PI*u)+.11f*Cos(6*PI*u)),(row+.5f)/16));
            }
            const float cy=1.135f;
            var head=new Shape();var eyes=new Shape();var body=new Shape();
            float Face(float x,float y)=>-.288f*Sqrt(Max(.001f,1-x*x/.1024f-y*y/.09f));
            head.Ball(1,0,.043f,.074f,.37f,.323f,.298f,0,26);
            head.Ball(0,0,0,0,.32f,.30f,.288f,0,32);
            head.Arc(15,t=>new V(.025f*(t-.5f),-.219f+.003f*Sin(PI*t),-.204f),.0025f);
            // Lace headdress, braided seam and tiny embroidered pearls.
            for(int j=-7;j<=7;j++){
                float a=j*.195f;
                float x=.359f*Sin(a),y=.048f+.323f*Cos(a);
                head.Ball(4,x,y+.018f,-.052f,.055f,.045f,.036f,-a*Rad2Deg,8);
                head.Ball(5,x,y+.02f,-.088f,.007f,.007f,.005f,0,6);
            }
            Lock(head,1,new V(0,.35f,-.04f),new V(.058f,.478f,-.03f),new V(-.18f,.465f,-.01f),new V(-.162f,.373f,0),.011f,.009f);
            // Separate curved face layers follow the cheek surface even from the side.
            for(int k=-1;k<=1;k+=2){
                float s=k;
                void Patch(Shape m,int row,float x,float y,float w,float h,float z,bool iris=false){
                    m.Surface(w>.04f?20:10,w>.04f?4:2,row,(u,v)=>{
                        float a=u*PI*2;
                        float px=s*x+w*v*Cos(a),py=y+h*v*Sin(a);
                        return new V(px,py+(m==eyes?.112f:0),Face(px,py)-z-.002f*(1-v*v));
                    },(u,v)=>new Vector2(Clamp01((iris?.52f:.6f)-(iris?.46f:.11f)*v*Sin(PI*2*u)),(row+.5f)/16));
                }
                Patch(head,9,.173f,-.183f,.04f,.012f,.003f);
                Patch(eyes,8,.139f,-.111f,.086f,.067f,.005f);
                Patch(eyes,10,.132f,-.112f,.057f,.067f,.009f);
                Patch(eyes,7,.132f,-.115f,.053f,.061f,.012f,true);
                Patch(eyes,10,.132f,-.107f,.013f,.026f,.015f);
                Patch(eyes,11,.132f,-.153f,.029f,.016f,.016f);
                Patch(eyes,8,.132f-s*.019f,-.087f,.011f,.011f,.02f);
                Patch(eyes,8,.132f+s*.022f,-.095f,.005f,.005f,.02f);
                Patch(eyes,8,.155f,-.144f,.006f,.005f,.022f);
                eyes.Arc(6,t=>{
                    float x=s*(.054f+.174f*t),y=-.087f+.045f*Sin(PI*t*.9f);
                    return new V(x,y+.112f,Face(x,y)-.019f);
                },.0095f);
                for(int j=0;j<3;j++){
                    float x=.172f+.016f*j;
                    eyes.Arc(6,t=>new V(s*(x+.014f*t),.065f-.006f*j+.017f*t,Face(x,-.05f)-.017f),.003f);
                }
                head.Arc(12,t=>{
                    float x=s*(.065f+.12f*t),y=.004f+.017f*Sin(PI*t);
                    return new V(x,y,Face(x,y)-.005f);
                },.0038f);
                Lock(head,1,new V(s*.035f,.35f,-.035f),new V(s*.205f,.327f,-.23f),new V(s*.182f,.141f,-.245f),new V(s*.286f,-.086f,-.215f),.097f,.06f);
                Lock(head,1,new V(s*.109f,.338f,.007f),new V(s*.35f,.22f,-.075f),new V(s*.388f,-.182f,-.125f),new V(s*.203f,-.242f,-.165f),.086f,.082f);
                Lock(head,2,new V(s*.302f,-.112f,-.13f),new V(s*.226f,-.28f,-.12f),new V(s*.314f,-.483f,-.17f),new V(s*.36f,-.387f,-.156f),.044f,.04f);
                for(int j=0;j<3;j++)head.Ball(14,s*(.246f+.012f*j),.18f-.016f*j,-.209f,.007f,.014f,.007f,29*s,8);
            }
            Lock(head,1,new V(-.039f,.345f,-.055f),new V(-.056f,.258f,-.315f),new V(-.062f,-.031f,-.315f),new V(.059f,-.11f,-.309f),.107f,.064f);
            Lock(head,1,new V(.03f,.339f,-.073f),new V(.111f,.24f,-.268f),new V(.09f,.013f,-.282f),new V(-.016f,-.106f,-.309f),.068f,.052f);
            for(int i=-2;i<=2;i++)head.Ball(14,i*.021f,.16f-.006f*Abs(i),-.324f+.014f*i,.009f,.017f,.006f,-12,8);
            var skull=Part(head,"Head",root,new V(0,cy,0));
            skull.localScale=V.one*1.12f;
            Part(eyes,"Eyes",skull,new V(0,-.112f,0));
            for(int k=-1;k<=1;k+=2){
                string side=k<0?"L":"R";float s=k;
                var fin=new Shape();var hair=new Shape();var arm=new Shape();var leg=new Shape();
                for(int j=0;j<4;j++){
                    float w=.071f+.054f*j;
                    Lock(fin,11,V.zero,new V(s*w*.3f,-.117f,0),new V(s*w*.77f,-.182f,0),new V(s*w,-.129f+.009f*j,0),.042f,.022f);
                }
                Lock(fin,1,V.zero,new V(.069f*s,-.003f,-.014f),new V(.091f*s,-.129f,-.028f),new V(.245f*s,-.104f,-.02f),.059f,.036f);
                for(int j=-1;j<=1;j+=2)fin.Ball(2,.011f+s*.031f*j,.016f,-.069f,.032f,.052f,.025f,j*15,10);
                fin.Ball(5,0,.011f,-.103f,.018f,.02f,.014f,0,8);
                Part(fin,"Fin"+side,skull,new V(s*.34f,-.017f,-.064f));
                Lock(hair,1,V.zero,new V(s*-.093f,-.251f,.062f),new V(s*.197f,-.567f,.093f),new V(.053f*s,-.775f,.028f),.151f,.155f,.39f);
                Lock(hair,2,new V(s*.016f,-.167f,0),new V(s*.117f,-.374f,-.018f),new V(s*.14f,-.717f,-.064f),new V(s*.271f,-.569f,-.02f),.079f,.059f);
                Lock(hair,1,new V(s*.046f,-.064f,0),new V(s*.033f,-.35f,.046f),new V(s*.35f,-.373f,-.11f),new V(s*.17f,-.547f,-.081f),.025f,.025f);
                Part(hair,"Hair"+side,skull,new V(s*.275f,.022f,.14f));
                Lock(arm,3,new V(-.049f*s,.023f,0),new V(s*.031f,.015f,-.004f),new V(s*.133f,-.121f,-.05f),new V(s*.209f,-.227f,-.109f),.083f,.081f,.31f);
                arm.Ball(0,.201f*s,-.223f,-.105f,.055f,.06f,.052f,0,8);
                arm.Ball(0,.166f*s,-.215f,-.146f,.022f,.034f,.019f,0,8);
                for(int j=0;j<3;j++)
                    arm.Ball(j==0?4:j==1?5:13,(.176f-.012f*j)*s,-.193f+.013f*j,-.088f,.086f,j==1?.008f:.026f,.078f,42*s,16);
                Part(arm,"Arm"+side,root,new V(s*.138f,.721f,0));
                leg.Ball(4,0,-.12f,0,.08f,.184f,.084f,0,8);
                leg.Ball(3,0,-.297f,-.03f,.082f,.063f,.116f,0,12);
                leg.Ball(4,0,-.261f,-.044f,.069f,.031f,.086f,0,8);
                leg.Ball(3,0,-.246f,-.053f,.078f,.013f,.059f,0,8);
                leg.Ball(5,s*.068f,-.253f,-.09f,.013f,.014f,.013f,0,8);
                Part(leg,"Leg"+side,root,new V(s*.095f,.36f,0));
                body.Ball(3,.047f*s,.743f,-.146f,.065f,.061f,.025f,14*s,8);
                body.Ball(4,.103f*s,.642f,-.115f,.02f,.119f,.023f,-10*s,8);
                for(int i=0;i<6;i++)body.Ball(4,s*(.101f+.008f*i),.57f+.032f*i,-.103f,.032f,.025f,.029f);
            }
            body.Ball(0,0,.805f,0,.076f,.084f,.073f,0,8);
            body.Ball(3,0,.643f,0,.171f,.194f,.136f,0,16);
            body.Ball(4,0,.656f,-.087f,.092f,.156f,.063f,0,8);
            body.Ball(5,0,.742f,-.177f,.023f,.027f,.018f,0,8);
            body.Ball(2,0,.742f,-.193f,.016f,.02f,.013f,0,8);
            for(int j=0;j<3;j++)body.Ball(3,0,.605f+.037f*j,-.15f,.007f,.008f,.009f,0,8);
            V Fold(float u,float v,float extra){
                float a=2*PI*u;
                float r=.139f+v*(.227f+.027f*Cos(14*a)*v)+extra;
                return new V(r*Sin(a),.555f-.364f*v+.014f*Cos(14*a)*v,-r*Cos(a)*.89f);
            }
            body.Surface(70,6,3,(u,v)=>Fold(u,v,0));
            body.Surface(70,2,4,(u,v)=>Fold(u,1+v*.133f,-.018f));
            foreach(float h in new[]{.888f,.924f})
                body.Surface(70,1,5,(u,v)=>Fold(u,h+.011f*v,.004f));
            for(int j=0;j<28;j++){
                V p=Fold(j/28f,1.099f,-.017f);
                body.Ball(4,p.x,p.y,p.z,.045f,.035f,.045f,0,8);
                p=Fold(j/28f,.82f,.005f);
                body.Ball(5,p.x,p.y,p.z,.008f,.012f,.008f,45,6);
            }
            body.Ball(4,0,.55f,0,.181f,.029f,.159f,0,16);
            // Sloping bib follows the bell of the dress, with scalloped lace and a whale crest.
            V Apron(float x,float y)=>new V(x,.427f+y,-.242f+y*.56f);
            body.Surface(24,3,4,(u,v)=>Apron(.179f*v*Cos(u*2*PI),.135f*v*Sin(u*2*PI)));
            for(int j=0;j<=18;j++){
                float a=(j-9)*PI/14;
                V p=Apron(.174f*Sin(a),-.129f*Cos(a));
                body.Ball(4,p.x,p.y,p.z,.026f,.022f,.019f,0,8);
            }
            body.Ball(2,-.012f,.392f,-.268f,.068f,.041f,.021f,0,18);
            body.Ball(11,-.021f,.372f,-.284f,.052f,.02f,.013f,0,8);
            body.Ball(6,-.039f,.399f,-.289f,.005f,.005f,.005f,0,8);
            body.Ball(2,.054f,.413f,-.263f,.014f,.041f,.013f,-34,8);
            body.Ball(2,.082f,.442f,-.254f,.023f,.011f,.013f,37,8);
            body.Ball(2,.059f,.446f,-.254f,.021f,.01f,.012f,-47,8);
            for(int j=-1;j<=1;j++)body.Ball(2,-.024f+j*.015f,.453f,-.245f,.005f,.012f,.008f,-32*j,8);
            Part(body,"Dress",root,V.zero);
            var fluke=new Shape();
            Lock(fluke,1,V.zero,new V(.131f,-.076f,.06f),new V(.213f,-.081f,.14f),new V(.32f,.025f,.119f),.075f,.068f);
            for(int i=0;i<2;i++){
                V tip=i==0?new V(.516f,.039f,.13f):new V(.345f,.224f,.118f);
                V p=new V(.271f,-.018f,.122f);
                Lock(fluke,2,p,p+V.up*.071f,tip+V.down*.053f,tip,.059f,.036f);
                fluke.Arc(11,t=>V.Lerp(p,tip,t)+new V(.011f,.004f,-.034f)*Sin(t*PI),.0032f);
            }
            Part(fluke,"Tail",root,new V(.074f,.386f,.176f));
            root.gameObject.SetActive(false);
            fryMaster=root;
            return root;
        }
    }
}
