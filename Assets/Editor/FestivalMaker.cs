using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace Luma {
    public static partial class ReefMaker {
        public static void BakeFestival(){
            var stage=EditorSceneManager.OpenScene("Assets/Scenes/FirstLight.unity");
            cache=new System.Collections.Generic.Dictionary<string,Mesh>();
            var story=Object.FindFirstObjectByType<FirstLight>();
            AddFestival(story.transform.Find("Voyage/Forum"));
            BindScore(story);
            AssetDatabase.SaveAssets();
            if(!EditorSceneManager.SaveScene(stage))throw new System.Exception("Cannot save FirstLight");
        }
        static void AddFestival(Transform stage){
            var desk=stage.parent.Find("Dispatch");
            var saved=screen;
            screen=Mat("Chants");Transparent(screen);
            for(int k=0;k<32;k++){
                string tag="Tag"+(32+k);
                if(desk.Find(tag))Object.DestroyImmediate(desk.Find(tag).gameObject);
                Plate(desk,tag,"Chants"+k,.586f,.07325f,(k/16)*1024,(k%16)*128,1024,128);
                desk.Find(tag).gameObject.SetActive(false);
            }
            screen=saved;
            var enamel=Mat("Glaze");
            Transform Fresh(Transform group,string name){
                var old=group.Find(name);if(old)Object.DestroyImmediate(old.gameObject);
                return Node(group,name);
            }
            var audience=Fresh(stage,"Audience");
            // Seat groups share a single cheering motion. A full ring costs six draws.
            int[] color={7,13,9,6,12,10,5,8};
            var rng=new System.Random(733);
            for(int unit=0;unit<6;unit++){
                var band=new Shape();
                for(int j=0;j<21;j++){
                    float a=(j+(unit%3)*.265f+(float)rng.NextDouble()*.19f)*PI*2/21;
                    int row=unit;
                    V at=Rad(a,4.085f+.297f*row,.299f+.154f*row);
                    V tangent=Rad(a+PI*.5f,1,0);
                    V normal=Rad(a,-1,0);
                    int hue=color[rng.Next(color.Length)];
                    int type=(j+unit*3)%5;
                    float scale=.84f+.30f*(float)rng.NextDouble();
                    void Dot(int col,V p,float w,float h,float d,int n=5){
                        p=at+(p.x*tangent+p.y*V.up+p.z*normal)*scale;
                        band.Ball(col,p.x,p.y,p.z,w*scale,h*scale,d*scale,0,n);
                    }
                    Dot(hue,V.zero,.119f,type==1?.178f:.126f,.119f,7);
                    for(int s=-1;s<=1;s+=2){
                        Dot(4,new V(.039f*s,.03f,.102f),.019f,.025f,.019f);
                        if(type==0 || type==3)Dot(hue,new V(.064f*s,.118f,0),.026f,type==0?.071f:.046f,.03f);
                        if(type==2)Dot(11,new V(.125f*s,.041f,0),.045f,.045f,.045f);
                    }
                    if(type==1)Dot(7,new V(0,-.025f,.117f),.034f,.014f,.034f);
                    if(type==4)Dot(7,new V(0,.119f,0),.044f,.061f,.044f);
                }
                band.Bake(audience,"Choir"+unit,"CheerSquad"+unit,enamel);
            }
            for(int side=0;side<2;side++){
                var root=Fresh(stage.Find("Runner"+side+"/Signs"),"Stagecraft");
                int team=side==0?13:10;
                var path=new Shape();
                for(int i=0;i<3;i++){
                    float baseAngle=(float)i/3;
                    Band(path,team,V.zero,Quaternion.Euler(90,0,0),.342f,.342f,.012f,12,.249f,baseAngle);
                    Band(path,11,V.zero,Quaternion.Euler(90,0,0),.356f,.356f,.003f,8,.07f,baseAngle);
                }
                path.Bake(root,"Orbit","CheerRing"+side,enamel);
                var identity=new Shape();
                if(side==0){
                    Nova(identity,13,V.zero,.078f);
                    Nova(identity,11,new V(0,0,-.02f),.043f);
                }else{
                    for(int d=-1;d<=1;d+=2)
                        Spindle(identity,10,new V(d*.056f,.029f,0),new V(d*.031f,.018f,0),new V(0,-.043f,0),.014f,.012f,.9f,5,4);
                }
                identity.Bake(root,"Badge","CheerBadge"+side,enamel);
                // Authored for actual impact positions. The flare never changes a hit.
                var brush=new Shape();
                for(int i=0;i<3;i++){
                    int row=i==0?11:team;
                    float depth=(i-1)*.029f;
                    Spindle(brush,row,new V(-.12f,0,depth),new V(0,.046f,depth),
                        new V(.27f,-.011f,depth),.019f,.001f,.58f,6,6);
                }
                for(int j=0;j<5;j++)brush.Bake(root,"Echo"+j,"CheerSlash"+side,enamel);
                for(int k=0;k<11;k++){
                    var sigil=new Shape();
                    MakeMotif(sigil,(FrameKind)k);
                    sigil.Bake(root,"Motif"+k,"CheerEmblem"+k,enamel);
                }
                foreach(Transform bit in root)bit.gameObject.SetActive(false);
            }
            for(int j=0;j<3;j++){
                var shapes=new Shape();
                for(int n=0;n<56;n++){
                    var angle=(n*2.39996323f+j*.2f);
                    var place=Rad(angle,.89f+.44f*(float)rng.NextDouble(),(float)rng.NextDouble()*.81f);
                    if(n%3==0)Nova(shapes,7,place,.103f,angle*74);
                    else{
                        var up=Quaternion.Euler(n*33,n*19,n*41)*V.up;
                        Spindle(shapes,color[n%color.Length],place-up*.081f,place+V.up*.041f,place+up*.081f,.022f,.019f,.51f,4,3);
                    }
                }
                var party=shapes.Bake(audience,"Festival"+j,"CheerConfetti"+j,enamel);
                party.gameObject.SetActive(false);
            }
        }
        static void MakeMotif(Shape m,FrameKind form){
            // Each figure is an independent 3D object in a broken annulus, clear
            // of the middle so that an impact can still be seen.
            for(int k=0;k<7;k++){
                float a=PI*2*k/7;
                V p=new V(Cos(a),Sin(a),.16f*Cos(3*a))*.62f;
                V dx=new V(Cos(a),Sin(a),0),dy=new V(-Sin(a),Cos(a),0);
                void Ball(int row,V v,float x,float y,float z)=>m.Ball(row,v.x,v.y,v.z,x,y,z,a*Rad2Deg,8);
                switch(form){
                    case FrameKind.Bud:
                        Ball(5,p,.092f,.065f,.073f);
                        Ball(7,p-V.forward*.063f,.043f,.043f,.027f);break;
                    case FrameKind.Bloom:
                        Spindle(m,6,p-dx*.135f,p+dy*.142f,p+dx*.164f,.063f,.002f,.44f,8,5);
                        Ball(7,p,.034f,.034f,.034f);break;
                    case FrameKind.Crescent:
                        Spindle(m,7,p-dx*.131f,p-.163f*dy,p+dx*.131f,.045f,.017f,.92f,8,7);
                        Ball(15,p-dx*.133f,.029f,.03f,.029f);break;
                    case FrameKind.Reef:
                        Ball(k%2==0?8:13,p,.072f,.072f,.072f);
                        Band(m,7,p,Quaternion.Euler(63,0,k*61),.109f,.105f,.009f,14);break;
                    case FrameKind.Bell:
                        Band(m,13,p,Quaternion.Euler(7,29,k*64),.105f,.105f,.011f,16);
                        Ball(11,p,.036f,.034f,.034f);break;
                    case FrameKind.Forge:
                        for(int j=0;j<4;j++){
                            V start=p+(j/2*dx+(j%2)*dy)*.067f;
                            int row=j==1?11:j==2?13:9;
                            Spindle(m,row,start-dx*.028f,start,start+dx*.028f,.036f,.036f,.78f,4,2);
                        }
                        break;
                    case FrameKind.Ember:
                        Ball(6,p,.079f,.057f,.048f);
                        for(int s=-1;s<=1;s+=2){
                            Ball(4,p+dx*.012f+dy*(.025f*s)-V.forward*.046f,.012f,.011f,.01f);
                        }
                        break;
                    case FrameKind.Chorus:
                        for(int j=-1;j<=1;j++)Spindle(m,7,p-dx*.081f+dy*.051f*j,p+dy*.047f*j,p+dx*.116f+dy*.039f*j,.022f,.003f,.7f,6,4);
                        break;
                    case FrameKind.Ray:
                        Band(m,9,p,Quaternion.Euler(19,0,k*360/7f),.131f,.079f,.014f,14,.75f);break;
                    case FrameKind.Sunbird:
                        Spindle(m,7,p-dx*.132f,p+dy*.07f,p+dx*.18f,.047f,.001f,.71f,6,5);
                        Spindle(m,10,p-dx*.17f,p+dy*.04f,p+dx*.12f,.028f,.001f,.62f,5,6);break;
                    default:Nova(m,11,p,.105f,31*k);break;
                }
            }
        }
    }
}
