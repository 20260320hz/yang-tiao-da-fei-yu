using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace Luma {
    public static partial class ReefMaker {
        // Print a layered comic burst in metres. This is geometry in the scene,
        // not a screen effect. It never covers the camera or creates a collider.
        static void BakeEncore(Transform root){
            var desk=root.Find("TideDesk");var notes=desk.Find("Notes");
            var badge=Mat("Thunder");Transparent(badge);
            for(int i=0;i<4;i++){
                bool button=i==0;
                var parent=button?desk:notes;
                string id=button?"Key38":"Tag"+(88+i);
                if(parent.Find(id))Object.DestroyImmediate(parent.Find(id).gameObject);
                var card=new Shape();
                card.Surface(1,1,0,(u,v)=>new V((u-.5f)*(button?.147f:.736f),(.5f-v)*(button?.037f:.092f),0),
                    (u,v)=>new Vector2((2+(button?508:1020)*u)/1024f,1-(i*128+2+124*v)/512f));
                var node=card.Bake(parent,id,"ThunderWord"+i,badge);
                if(button)node.gameObject.AddComponent<BoxCollider>().size=new V(.151f,.057f,.025f);
                node.gameObject.SetActive(false);
            }
            var circus=root.Find("Wilds/Circus");
            var panel=Node(circus,"Encore");
            var paint=Mat("Glaze");
            var rng=new System.Random(7867);
            float R()=> (float)rng.NextDouble();
            // The outside ink, two uneven cut paper sheets and halftone dots
            // share one opaque material. Three editions, one active at a time.
            int[] baseInk={10,13,9},bright={7,5,6},pin={11,11,7};
            for(int style=0;style<3;style++){
                var m=new Shape();
                int sides=18+style*2;
                void Panel(int col,float radius,float angle,float width,float plane,float lum){
                    var light=new Vector2(lum,(col+.5f)/16);
                    for(int i=0;i<sides;i++){
                        float a=2*PI*i/sides+angle;
                        float deep=(.68f+.056f*Sin(4.63f*i))*radius;
                        float peak=(1.12f+.16f*Sin(6.7f*i)+.087f*Cos(1.47f*i))*radius;
                        V Pt(float phase,float r)=>new V(r*Cos(phase),r*Sin(phase)*.91f,plane);
                        V b=Pt(a-width*.52f,deep),c=Pt(a+width*.49f,deep),p=Pt(a+width*.12f,peak);
                        m.Surface(1,1,col,(u,v)=>V.LerpUnclamped(V.LerpUnclamped(b,c,u),p,v),(u,v)=>light);
                        m.Surface(1,1,col,(u,v)=>V.LerpUnclamped(V.LerpUnclamped(b,c,u),new V(0,0,plane),v),(u,v)=>light);
                    }
                }
                float w=2*PI/sides;
                Panel(4,1.08f,0,w*1.14f,.084f,.32f);
                Panel(baseInk[style],1.017f,0,w*1.11f,.067f,.76f);
                Panel(bright[style],.795f,w*.39f,w*1.15f,.049f,.91f);
                Panel(pin[style],.61f,w*.27f,w*1.13f,.033f,.91f);
                for(int k=0;k<5;k++){
                    int count=56+2*k;
                    float r=.493f+.052f*k;
                    for(int j=0;j<count;j++){
                        float a=2*PI*(j+(k%2)*.5f)/count;
                        V dot=new V(r*Cos(a),.91f*r*Sin(a),.018f);
                        float d=.0064f+.0028f*k;
                        int ink=k<3?baseInk[style]:4;
                        m.Surface(7,1,ink,(u,v)=>dot+d*v*new V(Cos(2*PI*u),Sin(2*PI*u),0),
                            (u,v)=>new Vector2(.52f,(ink+.5f)/16));
                    }
                }
                m.Bake(panel,"Pop"+style,"ThunderPop"+style,paint).gameObject.SetActive(false);
            }
            for(int layer=0;layer<2;layer++){
                var mark=new Shape();
                for(int j=0;j<12;j++){
                    float a=PI*2*(j+R()*.57f)/12;
                    float f=.89f+R()*.345f;
                    var p=new V(Cos(a)*f,Sin(a)*f,.195f-R()*.43f);
                    int color=j%3==0?11:j%3==1?7:13;
                    if(layer==0)Nova(mark,color,p,.073f+.053f*R(),a*Rad2Deg);
                    else{
                        var q=Quaternion.Euler(j*13,23*Cos(a),a*Rad2Deg-90);
                        Spindle(mark,color,p,p+q*new V(.023f,.095f,0),p+q*new V(-.076f,.168f,0),.04f,.004f,.68f,5,6);
                        mark.Ball(4,p.x,p.y,p.z,.026f,.026f,.026f,0,6);
                    }
                }
                mark.Bake(panel,"Wham"+layer,"ThunderWham"+layer,paint);
            }
            var bleachers=Node(panel,"Bleachers");
            bleachers.gameObject.SetActive(false);
            for(int kind=0;kind<11;kind++){
                var fans=Node(panel,"Club"+kind);
                var form=new Shape();
                if(kind!=0 && kind!=10)Charm(form,kind-1);
                else{
                    bool ash=kind==10;
                    form.Ball(ash?11:7,0,0,0,.117f,.148f,.105f,0,14);
                    for(int s=-1;s<=1;s+=2){
                        form.Ball(4,.04f*s,.018f,-.095f,.019f,.031f,.011f,0,8);
                        form.Ball(11,.04f*s+.004f,.033f,-.104f,.006f,.007f,.006f,0,6);
                        form.Ball(6,.068f*s,-.022f,-.085f,.022f,.012f,.011f,0,8);
                        form.Ball(ash?11:9,.118f*s,.009f,0,.029f,.069f,.029f,-s*41,8);
                    }
                    form.Ball(4,0,-.019f,-.103f,.009f,.013f,.008f,0,7);
                    if(ash){
                        Band(form,7,new V(0,.176f,0),Quaternion.Euler(71,0,14),.089f,.079f,.009f,18);
                        for(int j=-1;j<=1;j++)form.Ball(11,j*.059f,-.115f,0,.046f,.051f,.075f,0,8);
                    }else Nova(form,11,new V(.002f,.103f,-.08f),.04f,-16);
                }
                // The other nine are instances of existing meshes. No extra
                // components on the originals, and no untappable ghost targets.
                string name=kind==0 || kind==10?"ThunderFan"+kind:"WildFind"+(kind-1);
                for(int f=0;f<6;f++)form.Bake(fans,"Fan"+f,name,paint);
                form.Bake(bleachers,"Guest"+kind,name,paint);
                if(kind==10)form.Bake(bleachers,"Guest11",name,paint);
                fans.gameObject.SetActive(false);
            }
            panel.gameObject.SetActive(false);
        }
    }
}
