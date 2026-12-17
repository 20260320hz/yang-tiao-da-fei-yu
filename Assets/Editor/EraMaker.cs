using UnityEngine;
using V=UnityEngine.Vector3;

namespace Luma {
    public static partial class ReefMaker {
        static void AddEra(Transform root){
            BakeCircus(root);BakeSun(root);BakeFinds(root);
            var desk=root.Find("TideDesk");var notes=desk.Find("Notes");
            if(notes.childCount<61)throw new System.Exception("BakeRange must precede growth UI.");
            for(int i=30;i<39;i++)if(desk.Find("Key"+i))Object.DestroyImmediate(desk.Find("Key"+i).gameObject);
            for(int i=61;i<92;i++)if(notes.Find("Tag"+i))Object.DestroyImmediate(notes.Find("Tag"+i).gameObject);
            var label=Mat("Era");Transparent(label);
            for(int j=0;j<36;j++){
                bool button=j<8;
                int n=button?j:j-8,w=button?512:1024;
                int start=n%(2048/w)*w,y=(button?0:256)+128*(n/(2048/w));
                var m=new Shape();
                m.Surface(1,1,0,(u,v)=>new V((u-.5f)*(button?.147f:.736f),(.5f-v)*(button?.037f:.092f),0),
                    (u,v)=>new Vector2((start+2+(w-4)*u)/2048,1-(y+2+124*v)/2048));
                var target=m.Bake(button?desk:notes,button?"Key"+(30+n):"Tag"+(61+n),"EraLabel"+j,label);
                if(button)target.gameObject.AddComponent<BoxCollider>().size=new V(.151f,.057f,.025f);
                target.gameObject.SetActive(false);
            }
            BakeEncore(root);BakeWarm(root);BakeMixedLabels(root);BakeJournal(root);BakeBazaar(root);BakeCoach(root);
        }
    }
}
