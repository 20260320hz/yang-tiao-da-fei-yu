using UnityEngine;
using V=UnityEngine.Vector3;

namespace Luma {
    public static partial class ReefMaker {
        static void BakeGreeting(Transform root,Transform range,Material paint){
            var labels=Mat("Bond");
            Transparent(labels);
            for(int i=0;i<8;i++){
                var m=new Shape();
                m.Surface(1,1,0,(u,v)=>new V((u-.5f)*.736f,(.5f-v)*.092f,0),
                    (u,v)=>new Vector2((1+1022*u)/1024,1-(i*128+1+126*v)/1024));
                var line=m.Bake(root.Find("TideDesk/Notes"),"Tag"+(53+i),"BondCaption"+i,labels);
                line.gameObject.SetActive(false);
            }
            // Keep the target separate so it cannot catch a tap in the preview or the arena.
            var target=Node(range,"Nuzzle");
            var volume=target.gameObject.AddComponent<BoxCollider>();
            volume.size=new V(.61f,.67f,.38f);
            var heart=new Shape();
            for(int d=-1;d<=1;d+=2){
                heart.Ball(6,d*.012f,.002f,0,.014f,.026f,.012f,-d*40,10);
                heart.Ball(11,d*.014f,.016f,-.0085f,.003f,.004f,.002f,18,6);
            }
            for(int i=0;i<3;i++)heart.Bake(range,"Chirp"+i,"BondHeart",paint).gameObject.SetActive(false);
        }
    }
}
