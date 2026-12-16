using UnityEngine;
using V=UnityEngine.Vector3;
namespace Luma {
    public static partial class ReefMaker {
        static void BakeBazaar(Transform root){
            Pantry(root);
            var desk=root.Find("TideDesk");
            if(desk.Find("Booth"))Object.DestroyImmediate(desk.Find("Booth").gameObject);
            var booth=Node(desk,"Booth");
            var mat=Mat("Bazaar");Transparent(mat);
            for(int i=0;i<55;i++){
                int x=i%4*512,y=i/4*84;
                var m=new Shape();
                bool key=i<8;
                m.Surface(1,1,0,(u,v)=>new V((u-.5f)*(key?.147f:.56f),(.5f-v)*(key?.037f:.081f),0),
                    (u,v)=>new Vector2((x+2+508*u)/2048,1-(y+2+80*v)/2048));
                string label=key?"Key"+(49+i):"Slip"+i;
                if(key && desk.Find(label))Object.DestroyImmediate(desk.Find(label).gameObject);
                var t=m.Bake(key?desk:booth,label,"BazaarType"+i,mat);
                if(key)t.gameObject.AddComponent<BoxCollider>().size=new V(.151f,.057f,.025f);
                t.gameObject.SetActive(false);
            }
            booth.gameObject.SetActive(false);
        }
    }
}
