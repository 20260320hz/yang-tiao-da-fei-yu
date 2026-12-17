using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using Random=System.Random;

namespace Luma {
    public static partial class ReefMaker {
        public static void BakeRange(){
            var scene=EditorSceneManager.OpenScene("Assets/Scenes/FirstLight.unity");
            cache=new System.Collections.Generic.Dictionary<string,Mesh>();
            silk=AssetDatabase.LoadAssetAtPath<Material>(Dir+"Silk.mat");
            var root=Object.FindFirstObjectByType<FirstLight>().transform;
            if(root.Find("Wilds"))Object.DestroyImmediate(root.Find("Wilds").gameObject);
            var desk=root.Find("TideDesk");
            for(int i=24;i<30;i++)if(desk.Find("Key"+i))Object.DestroyImmediate(desk.Find("Key"+i).gameObject);
            var notes=desk.Find("Notes");
            for(int i=52;i<89;i++)if(notes.Find("Tag"+i))Object.DestroyImmediate(notes.Find("Tag"+i).gameObject);
            BindScore(root.GetComponent<FirstLight>());
            AddRange(root);
            AssetDatabase.SaveAssets();
            if(!EditorSceneManager.SaveScene(scene))throw new System.Exception("Cannot save FirstLight");
        }
        static Material RangeColors(){
            string[] rows={
                "20505b 85c68b d6e889","142f42 226858 82bd69","365166 729392 c0d9ad","274e63 498c8a b3d3ac",
                "516888 9ab1be ded9c6","25374a 765545 d89b54","a24861 f78b8d ffe0bc","783558 ec7862 ffb26b",
                "2a7796 56b8c1 b5f4cb","123462 16749e 3bc2ca","467ca7 8acada fff9db","674f68 c4a675 fff3b2",
                "415c82 a1bad4 fff5ee","766098 b7a7d9 ffd8d9","38284b 825aa8 eba1c6","ac7643 ffcb69 fffae5"};
            var tex=new Texture2D(256,256,TextureFormat.RGB24,false);
            for(int j=0;j<16;j++){
                var c=System.Array.ConvertAll(rows[j].Split(' '),ColorOf);
                for(int x=0;x<256;x++){
                    float f=x/255f;
                    for(int y=0;y<16;y++)tex.SetPixel(x,16*j+y,f<.5f?Color.Lerp(c[0],c[1],2*f):Color.Lerp(c[1],c[2],2*f-1));
                }
            }
            File.WriteAllBytes("Assets/Reef/Glen.png",tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            return Mat("Glen");
        }
        static void AddRange(Transform root){
            if(root.Find("Wilds"))return;
            Material paint=RangeColors(),labels=Mat("Wild");
            Transparent(labels);
            var desk=root.Find("TideDesk");
            for(int i=0;i<7;i++){
                var m=new Shape();bool line=i==6;
                m.Surface(1,1,0,(u,v)=>new V((u-.5f)*(line?.736f:.147f),(.5f-v)*(line?.092f:.037f),0),
                    (u,v)=>new Vector2(((line?0:i%2*512)+1+(line?1022:510)*u)/1024,1-((line?384:i/2*128)+1+126*v)/512));
                var key=m.Bake(line?desk.Find("Notes"):desk,line?"Tag52":"Key"+(24+i),"WildLabel"+i,labels);
                if(!line)key.gameObject.AddComponent<BoxCollider>().size=new V(.151f,.057f,.025f);
                key.gameObject.SetActive(false);
            }
            var range=Node(root,"Wilds");
            BakeGreeting(root,range,paint);AddEra(root);
            var bunny=new Shape();
            bunny.Ball(11,0,.13f,-.052f,.115f,.127f,.168f,0,10);
            bunny.Ball(11,0,.193f,.106f,.119f,.113f,.122f,0,10);
            bunny.Ball(12,0,.15f,-.211f,.065f,.069f,.066f,0,7);
            bunny.Ball(7,0,.18f,.228f,.021f,.014f,.013f,0,6);
            for(int d=-1;d<=1;d+=2){
                bunny.Ball(11,.068f*d,.352f,.068f,.046f,.155f,.036f,-d*14,9);
                bunny.Ball(6,.068f*d,.355f,.091f,.024f,.123f,.021f,-d*14,8);
                bunny.Ball(14,.061f*d,.206f,.204f,.016f,.019f,.016f,0,7);
                bunny.Ball(11,.074f*d,.045f,.091f,.04f,.042f,.079f,0,7);
            }
            for(int n=0;n<3;n++)bunny.Bake(range,"Hare"+n,"RangeHare",paint);
            for(int i=0;i<3;i++)Biome(range,i,paint);
            for(int j=0;j<7;j++){
                var animal=Node(range,"Sprite"+j);
                for(int k=0;k<3;k++){
                    var shape=new Shape();
                    if(k==0){
                        shape.Ball(5,0,0,0,.045f,.044f,.126f,0,8);
                        shape.Ball(15,0,.006f,.074f,.049f,.048f,.069f,0,8);
                        for(int d=-1;d<=1;d+=2)shape.Ball(14,d*.034f,.022f,.11f,.011f,.013f,.013f,0,6);
                    }else{
                        int side=k==1?-1:1;
                        shape.Ball(7,side*.09f,0,.023f,.116f,.014f,.066f,0,8);
                        shape.Ball(15,side*.058f,0,-.061f,.078f,.011f,.054f,0,8);
                        for(int b=0;b<3;b++)shape.Ball(11,side*(.109f+.021f*b),.012f,.05f-b*.031f,.019f,.004f,.009f,0,6);
                    }
                    shape.Bake(animal,"Fin"+k,"SunSkipper"+k,paint);
                }
            }
            range.gameObject.SetActive(false);
        }
        // Refresh shared outdoor meshes without rebuilding the interactive garden.
        public static void BakeValley(){
            cache=new System.Collections.Generic.Dictionary<string,Mesh>();
            var mount=new GameObject("Range preview");
            try{
                var paint=Mat("Glen");
                Biome(mount.transform,0,paint);Biome(mount.transform,2,paint);
                AssetDatabase.SaveAssets();
            }finally{Object.DestroyImmediate(mount);}
        }
        static void Biome(Transform root,int kind,Material paint){
            var field=Node(root,"Biome"+kind);
            var rng=new Random(1709+kind);
            float R(float lo,float hi)=>Lerp(lo,hi,(float)rng.NextDouble());
            if(kind==1){Seabed(field,paint);return;}
            bool cloud=kind==2;
            Vector2 U(int color,float light)=>new Vector2(Clamp(light,.01f,.99f),(color+.5f)/16);
            var land=new Shape();
            // Continuous sky dome with an off-centre sun and bright horizon.
            var sky=new Shape();
            sky.Surface(120,48,0,(u,v)=>{
                float b=(v-.5f)*PI;
                return Rad(2*PI*u,37*Cos(b),37*Sin(b));
            },(u,v)=>{
                float y=Sin((v-.5f)*PI);
                float glow=Pow(Max(0,Cos(u*2*PI+.87f)),6);
                float ramp=.88f-.71f*Pow(Abs(y),.66f)+.18f*glow;
                return U(cloud?13:10,ramp);
            });
            var sun=Rad(-.87f,24,10);
            sky.Ball(15,sun.x,sun.y,sun.z,1.48f,1.48f,1.48f,0,24);
            sky.Bake(field,"Sky","RangeSky"+kind,paint);
            float Edge(float a)=>5.15f+.55f*Sin(3*a)+.45f*Cos(6*a);
            land.Surface(144,10,0,(u,v)=>{
                float a=u*PI*2;
                return Rad(a,v*Edge(a),-.012f-.33f*Pow(v,10));
            },(u,v)=>U(cloud?13:0,.66f-.33f*v+.09f*Sin(PI*8*u)*v+.064f*Sin(PI*20*u)*Sin(17*v)));
            land.Surface(144,3,0,(u,v)=>Rad(u*PI*2,Edge(u*PI*2)*(1-v*.58f),-.33f-v*4.6f),
                (u,v)=>U(cloud?14:1,.64f-v*.6f));
            if(!cloud)land.Surface(128,8,0,(u,v)=>Rad(u*PI*2,3+v*29,-.245f), (u,v)=>U(8,.87f-v*.68f));
            if(!cloud){
                for(int k=0;k<3;k++){
                    float dist=11+7*k;
                    float phase=R(0,6);
                    land.Surface(192,9,0,(u,v)=>{
                        float a=2*PI*u;
                        float wave=.5f+.22f*Sin(5*a+phase)+.14f*Sin(13*a)+.12f*Sin(21*a+phase)+.064f*Sin(47*a);
                        float valley=SmoothStep(0,1,InverseLerp(.13f,.61f,Abs(DeltaAngle(0,a*Rad2Deg))*Deg2Rad));
                        float h=(.12f+wave)*(2.1f+3.86f*k)*Lerp(.32f,1,valley);
                        return Rad(a,dist+1.4f*Sin(6*a)+v*2.7f+.51f*Sin(a*16),-1+v*h);
                    },(u,v)=>U(k+2,.18f+.53f*v+.16f*Sin(2*PI*19*u+phase+v*.72f)+.081f*Sin(PI*82*u)));
                }
            }
            land.Bake(field,"Landscape","RangeLand"+kind,paint);
            var accents=new Shape();
            void Cloud(V p,float w){
                for(int j=0;j<6;j++){
                    var at=p+w*new V(R(-1,1),R(-.14f,.2f),R(-.66f,.66f));
                    accents.Ball(12,at.x,at.y,at.z,w*R(.52f,1.26f),w*R(.22f,.6f),w*.66f,0,8);
                }
            }
            for(int j=0;j<(cloud?21:8);j++){
                float a=j*2.39996f;
                if(!cloud && Cos(a)>.86f)a+=.87f;
                Cloud(Rad(a,cloud?R(8,19):R(20,27),cloud?R(-4,-1.7f):R(6,10)),R(1.6f,3.6f));
            }
            for(int i=0;i<(cloud?10:43);i++){
                float a=i*2.39996f+.6f;float dist=R(7.1f,12.5f);
                if(Cos(a)>.93f)a=Sign(Sin(a))*.51f;
                var p=Rad(a,dist,cloud?R(.1f,4):-.12f);float h=R(.72f,2.08f);
                if(cloud){
                    accents.Ball(14,p.x,p.y-.53f,p.z,.97f,.65f,.92f,0,10);
                    accents.Ball(0,p.x,p.y-.058f,p.z,1.06f,.32f,1,0,10);
                    p.y+=.16f;
                }else accents.Ball(1,p.x,-.46f,p.z,2,.71f,1.12f,0,9);
                accents.Ball(5,p.x,p.y+h*.43f,p.z,.052f,h*.56f,.061f,0,7);
                if(i%4==0 || cloud){
                    for(int b=0;b<5;b++)accents.Ball(6,p.x+R(-.32f,.32f)*h,p.y+R(.8f,1.18f)*h,p.z+R(-.28f,.28f)*h,h*.34f,h*.31f,h*.37f,0,8);
                }else{
                    for(int b=0;b<4;b++)accents.Surface(12,3,1,(u,v)=>p+Rad(2*PI*u,h*(.318f-.047f*b)*(1-v)*(1+.095f*Cos(12*PI*u)),h*(.29f+.19f*b+.51f*v+.053f*Sin(10*PI*u)*(1-v))),
                        (u,v)=>U(1,.21f+.154f*v+.067f*b+.17f*Cos(PI*2*u+1.51f)));
                }
            }
            if(!cloud){
                for(int j=0;j<130;j++){
                    float a=j*2.39996f,h=R(.49f,1.65f);
                    var p=Rad(a,R(8.4f,10.9f),-.32f);
                    accents.Surface(7,2,1,(u,v)=>p+Rad(2*PI*u,(1-v)*.31f*h,v*h),
                        (u,v)=>U(1,.19f+.38f*v+.1f*Sin(2*PI*u)));
                }
                for(int j=0;j<70;j++){
                    float a=PI*2*j/70;
                    var p=Rad(a,Edge(a),-.17f);
                    accents.Ball(2,p.x,p.y,p.z,R(.12f,.38f),R(.14f,.28f),.292f,0,6);
                }
            }
            for(int k=0;k<132;k++){
                float a=R(0,PI*2);float dist=R(1.24f,4.3f);
                if(Abs(Sin(a))<.42f && Cos(a)>.2f)continue;
                var p=Rad(a,dist,-.03f);
                for(int j=0;j<3;j++)accents.Ball(1,p.x+.049f*j,p.y+.056f,p.z,.018f,R(.07f,.17f),.024f,R(-38,38),5);
                accents.Ball(k%3==0?7:15,p.x,.122f,p.z,.04f,.028f,.044f,0,5);
            }
            if(cloud)for(int j=0;j<6;j++){
                var p=Rad(j*1.09f+.36f,13,R(1,6));
                accents.Ball(7,p.x,p.y,p.z,.77f,.94f,.77f,0,14);
                accents.Ball(15,p.x,p.y-.23f,p.z,.756f,.21f,.756f,0,14);
                accents.Ball(5,p.x,p.y-1.21f,p.z,.195f,.17f,.18f,0,7);
                for(int d=-1;d<=1;d+=2)accents.Ball(11,p.x+.14f*d,p.y-.95f,p.z,.015f,.26f,.015f,0,5);
            }
            accents.Bake(field,"Grove","RangeGrove"+kind,paint);
            if(!cloud){
                var ripples=new Shape();
                for(int i=0;i<686;i++){
                    float a=R(0,2*PI),dist=R(5.5f,11),half=R(.04f,.42f);
                    ripples.Surface(3,1,0,(u,v)=>Rad(a+(u-.5f)*half/dist,dist+.047f*v,-.228f),
                        (u,v)=>U(i%4==0?10:8,.55f+.35f*Sin(PI*u)));
                }
                ripples.Bake(field,"Ripples","RangeRipples"+kind,paint);
            }
        }
    }
}
