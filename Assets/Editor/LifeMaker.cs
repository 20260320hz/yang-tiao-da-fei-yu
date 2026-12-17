using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace Luma {
    // Author once. The headset only assembles and poses these shared meshes.
    public static partial class ReefMaker {
        public static void BakeLife(){
            var scene=EditorSceneManager.OpenScene("Assets/Scenes/FirstLight.unity");
            cache=new System.Collections.Generic.Dictionary<string,Mesh>();
            var root=Object.FindFirstObjectByType<FirstLight>().transform;
            AddLife(root);AddEra(root);
            AssetDatabase.SaveAssets();
            if(!EditorSceneManager.SaveScene(scene))throw new System.Exception("Cannot save FirstLight");
        }
        static Material Enamel(){
            // Rows 0..3 are tinted with body, accent and highlight swatches at runtime.
            string[] rows={
                "343664 b7c9ef fffffa","181639 566586 a1b8cb","926f94 edd8ef ffffef","59677d eceffa ffffff",
                "030416 10132f 345880","7c7991 ffeacb fffff4","582944 d77a87 ffb9a5","69321f e8933d fff1aa",
                "002e38 238f70 d3f669","262043 6861ab e1e9ff","341743 b64560 ff8f77","c3edfc fffdf7 ffffff",
                "39394c 8c9db7 f0f7ff","11223a 15879e 75ffeb","150e2d 423052 835474","322034 744020 ad6d53"};
            var tex=new Texture2D(256,256,TextureFormat.RGB24,false);
            for(int n=0;n<16;n++){
                var c=System.Array.ConvertAll(rows[n].Split(' '),ColorOf);
                for(int x=0;x<256;x++){
                    float v=x/255f;
                    Color paint=v<.49f?Color.Lerp(c[0],c[1],v/.49f):Color.Lerp(c[1],c[2],(v-.49f)/.51f);
                    for(int y=0;y<16;y++)tex.SetPixel(x,16*n+y,paint);
                }
            }
            File.WriteAllBytes("Assets/Reef/Glaze.png",tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            return Mat("Glaze");
        }
        static void AddLife(Transform root){
            Material glaze=Enamel();
            var garden=root.Find("Garden/Cub");
            var home=root.Find("Voyage/Forum");
            foreach(var rig in new[]{garden,home.Find("Runner0"),home.Find("Runner1")}){
                var old=rig.Find("Lineage");
                if(old)Object.DestroyImmediate(old.gameObject);
            }
            Transform kit=Node(garden,"Lineage");
            void Put(Transform target,Shape mesh,string slot,string unique){
                mesh.Bake(target,slot,"Gene"+unique,glaze);
            }
            for(int i=0;i<11;i++){
                var body=new Shape();var trim=new Shape();var fixedColor=new Shape();
                BuildTorso((FrameKind)i,body,trim,fixedColor);
                var rootPart=Node(kit,"Body"+i);
                Put(rootPart,body,"Main","Coat"+i);
                Put(rootPart,trim,"Accent","Edge"+i);
                Put(rootPart,fixedColor,"Detail","Detail"+i);
                Relics(rootPart,(FrameKind)i,glaze);
            }
            for(int i=0;i<5;i++){
                var marks=new Shape();BornMark(marks,i);
                Put(kit,marks,"Mark"+i,"Mark"+i);
            }
            for(int h=0;h<3;h++){
                var head=Node(kit,"Head"+h);
                for(int i=0;i<6;i++){
                    var main=new Shape();var ink=new Shape();
                    MakeHead((MaskKind)i,main,ink);
                    var face=Node(head,"Face"+i);
                    Put(face,main,"Main","Mask"+i);
                    Put(face,ink,"Detail","Mouth"+i);
                }
                for(int i=0;i<7;i++){
                    var ornament=new Shape();Crown((CrestKind)i,ornament);
                    Put(head,ornament,"Crest"+i,"Crest"+i);
                }
                var eyes=new Shape();
                for(int s=-1;s<=1;s+=2){
                    // Recessed, glossy eyes and two catch lights. Centre at y=0 for blink scaling.
                    eyes.Ball(4,s*.059f,0,.123f,.033f,.042f,.016f,-s*8,16);
                    eyes.Ball(13,s*.059f,-.017f,.136f,.019f,.016f,.005f,-s*8,11);
                    eyes.Ball(4,s*.059f,.002f,.137f,.017f,.026f,.005f,0,12);
                    eyes.Ball(11,s*.059f+.009f,.014f,.143f,.0105f,.012f,.004f,0,9);
                    eyes.Ball(11,s*.059f-.008f,-.009f,.143f,.004f,.004f,.003f,0,7);
                }
                Put(head,eyes,"Eyes","Iris");
                for(int j=1;j<6;j++){
                    var expression=new Shape();EyeShape(expression,j);
                    Put(head,expression,"Eyes"+j,"Iris"+j);
                }
            }
            for(int n=0;n<8;n++){
                var leg=Node(kit,"Foot"+n);
                var shin=new Shape();
                Spindle(shin,0,V.zero,new V(.004f,.46f,0),V.up,.049f,.033f,.94f,10,5);
                Put(leg,shin,"Stem","Stem");
                var knee=new Shape();
                Spindle(knee,1,V.zero,V.up*.48f,V.up,.062f,.044f,.96f,10,5);
                Put(leg,knee,"Joint","Bend");
                for(int style=0;style<4;style++){
                    var paw=new Shape();Foot(paw,(LimbKind)style);
                    Put(leg,paw,"Toe"+style,"Toe"+style);
                }
                var tentacle=new Shape();Tentacle(tentacle);Put(leg,tentacle,"Tentacle","Wisp");
                var shoe=new Shape();Sneaker(shoe);Put(leg,shoe,"Shoe","Shoe");
            }
            for(int n=0;n<6;n++){
                var arm=Node(kit,"Arm"+n);
                float s=n%2==0?-1:1;
                var sleeve=new Shape();var fist=new Shape();
                Spindle(sleeve,1,V.zero,new V(.03f*s,.12f,-.058f),new V(.028f*s,.241f,0),.061f,.04f,.92f,12,7);
                sleeve.Ball(0,s*.018f,.218f,0,.06f,.067f,.06f,0,11);
                fist.Ball(0,0,.015f,.104f,.064f,.056f,.122f,0,14);
                fist.Ball(2,0,.026f,.196f,.072f,.066f,.069f,0,14);
                for(int j=-1;j<=1;j++)
                    Spindle(fist,3,new V(.032f*j,.034f,.222f),new V(.06f*j,.071f,.28f),
                        new V(.057f*j,.017f,.317f-.023f*Abs(j)),.025f,.005f,.83f,8,6);
                Put(arm,sleeve,"Upper","Sleeve"+(n%2));Put(arm,fist,"Hand","Hand");
            }
            for(int i=0;i<4;i++){
                var fin=Node(kit,"Fin"+i);
                var feather=new Shape();var highlight=new Shape();
                float s=i%2==0?-1:1;
                for(int j=0;j<7;j++){
                    float phase=j/6f;
                    var stem=new V(.037f*s,0,-.09f*phase);
                    var joint=new V(.34f*s,.106f,-.248f*phase);
                    var end=new V(s*(.58f-.29f*phase),.16f-.14f*phase,-.015f-.47f*phase);
                    Spindle(feather,j%2==0?0:2,stem,joint,end,.064f,.001f,.42f,9,7);
                    if(j%2==0)Spindle(highlight,3,stem,joint*.76f+V.up*.038f,end*.72f+V.up*.016f,.033f,.002f,.69f,8,7);
                }
                Put(fin,feather,"Main","Fan"+(i%2));
                Put(fin,highlight,"Accent","Vein"+(i%2));
            }
            var point=new Shape();
            Spindle(point,0,V.zero,new V(0,.02f,-.14f),new V(0,.104f,-.33f),.085f,.006f,.68f,14,10);
            for(int s=-1;s<=1;s+=2)Spindle(point,2,V.zero,new V(.061f*s,.067f,-.12f),new V(.119f*s,.045f,-.245f),.048f,.003f,.55f);
            Put(kit,point,"Brush","Brush");
            var lig=new Shape();
            Spindle(lig,1,V.zero,V.up*.5f,V.up,.078f,.052f,1,10,5);
            for(int j=0;j<6;j++)Put(kit,lig,"Link"+j,"Spine");
            PutGrafts(kit,glaze);AddSatellites(kit,glaze);BakeFry(kit);BakeFry(root);
            kit.gameObject.SetActive(false);
            for(int j=0;j<2;j++){
                Object.Instantiate(kit,home.Find("Runner"+j),false).name="Lineage";
                var stage=root.Find("Voyage/Closeup"+j);
                if(stage.Find("Bust"))Object.DestroyImmediate(stage.Find("Bust").gameObject);
                var bust=Node(stage,"Bust");
                foreach(Transform piece in kit){
                    if(piece.name!="Fry" && !piece.name.StartsWith("Head") && !piece.name.StartsWith("Body") && !piece.name.StartsWith("Mark") && !piece.name.StartsWith("Graft") && !piece.name.StartsWith("Orbiter"))continue;
                    Object.Instantiate(piece,bust,false).name=piece.name;
                }
                bust.gameObject.SetActive(false);
            }
        }
        // Quadratic centreline with an elliptical, tapered and slightly flared cross section.
        static void Spindle(Shape m,int row,V a,V b,V c,float r,float tip,float flat=1,int sides=11,int cuts=9){
            V direction=(c-a).normalized;
            V refAxis=Abs(direction.y)>.85f?V.forward:V.up;
            m.Surface(sides,cuts,row,(u,v)=>{
                var l=V.LerpUnclamped(a,b,v);var h=V.LerpUnclamped(b,c,v);
                var tang=(h-l).normalized;
                var axis=V.Cross(refAxis,tang).normalized;
                var normal=V.Cross(tang,axis);
                float width=LerpUnclamped(r,tip,v)*(.88f+.4f*Sin(v*PI));
                return V.LerpUnclamped(l,h,v)+width*(axis*Cos(2*PI*u)+flat*normal*Sin(2*PI*u));
            });
        }
        static void Leaf(Shape m,int row,V centre,V tip,float breadth,float curl,float tilt=0){
            V axis=(tip-centre).normalized;
            V outwards=Abs(axis.z)>.84f?V.up:V.forward;
            V cross=V.Cross(axis,outwards).normalized;
            cross=Quaternion.AngleAxis(tilt,axis)*cross;
            V ridge=V.Cross(cross,axis);
            m.Surface(10,10,row,(u,v)=>{
                float w=Sin(v*PI);
                float a=2*PI*u;
                return V.LerpUnclamped(centre,tip,v)+cross*(breadth*w*Cos(a))+
                    ridge*(w*(curl+.014f*Sin(a)-.018f*Abs(Cos(a)))+v*v*curl*.35f);
            });
        }
    }
}
