using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace Luma {
    public static partial class ReefMaker {
        static void BakeWarm(Transform root){
            var desk=root.Find("TideDesk");var notes=desk.Find("Notes");
            var words=Mat("Homecoming");Transparent(words);
            for(int i=0;i<9;i++){
                bool button=i<2;
                var parent=button?desk:notes;
                string label=button?"Key"+(39+i):"Tag"+(90+i);
                if(parent.Find(label))Object.DestroyImmediate(parent.Find(label).gameObject);
                var panel=new Shape();
                int px=button?i*512:0,py=button?0:(i-1)*128;
                panel.Surface(1,1,0,(u,v)=>new V((u-.5f)*(button?.147f:.736f),(.5f-v)*(button?.037f:.092f),0),
                    (u,v)=>new Vector2((px+2+(button?508:1020)*u)/1024,1-(py+2+124*v)/1024));
                var node=panel.Bake(parent,label,"WarmWord"+i,words);
                if(button)node.gameObject.AddComponent<BoxCollider>().size=new V(.151f,.057f,.025f);
                node.gameObject.SetActive(false);
            }
            var garden=root.Find("Garden");
            if(garden.Find("Homecoming"))Object.DestroyImmediate(garden.Find("Homecoming").gameObject);
            var village=Node(garden,"Homecoming");
            var paint=Mat("Glaze");
            var heart=new Shape();
            for(int d=-1;d<=1;d+=2){
                heart.Ball(4,d*.013f,.002f,.002f,.017f,.029f,.014f,-d*40,10);
                heart.Ball(6,d*.012f,.002f,-.006f,.0155f,.027f,.013f,-d*40,10);
                heart.Ball(11,d*.014f,.016f,-.017f,.003f,.005f,.0025f,-d*40,8);
            }
            for(int k=0;k<6;k++)heart.Bake(village,"Heart"+k,"WarmBeat",paint);
            var hand=new Shape();
            hand.Ball(4,0,0,.006f,.061f,.061f,.012f,0,24);
            Band(hand,7,V.zero,Quaternion.identity,.058f,.058f,.0035f);
            hand.Ball(7,0,-.012f,-.009f,.027f,.021f,.011f,0,16);
            for(int j=0;j<4;j++){
                var q=Quaternion.Euler(0,0,(j-1.5f)*39);
                var p=q*new V(0,.038f,0)+new V(0,-.005f,-.009f);
                hand.Ball(5,p.x,p.y,p.z,.0086f,.012f,.009f,(j-1.5f)*39,10);
            }
            for(int j=0;j<7;j++){
                var q=Quaternion.Euler(0,0,j*360f/7);
                Nova(hand,j%2==0?11:7,q*V.up*.072f,.012f,j*360f/7);
            }
            hand.Bake(village,"Bump","WarmPaw",paint);
            for(int k=0;k<3;k++){
                var sparks=new Shape();
                for(int j=0;j<9;j++){
                    float angle=2*PI*(j+k*.28f)/9;
                    var p=new V(Cos(angle)*(.367f+.053f*k),Sin(angle)*(.243f+.03f*k),.044f*Cos(angle*4));
                    Nova(sparks,j%2==1?7:k==0?6:11,p,.023f+.013f*Sin(2*j+k),angle*Rad2Deg);
                }
                sparks.Bake(village,"Glitter"+k,"WarmLight"+k,paint);
            }
            village.gameObject.SetActive(false);
        }
    }
}
