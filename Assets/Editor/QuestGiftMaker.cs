using UnityEngine;
using V=UnityEngine.Vector3;

namespace Luma {
    public static partial class ReefMaker {
        // A separate display copy keeps the live rig, replay and wardrobe intact.
        // Copy shared assets only. The two near receivers never rotate with the art.
        public static void BakeQuestGifts(Transform root){
            var previous=root.Find("QuestGifts");
            if(previous)Object.DestroyImmediate(previous.gameObject);
            var gifts=Node(root,"QuestGifts");
            var pet=Node(gifts,"Pet");
            pet.gameObject.AddComponent<SphereCollider>().radius=.040f;
            var face=Node(pet,"Face");
            face.gameObject.AddComponent<SphereCollider>().radius=.16f;
            var prize=Node(gifts,"Prize");
            prize.gameObject.AddComponent<SphereCollider>().radius=.033f;
            Transform Art(Transform parent,string path,string name){
                var source=root.Find(path);
                if(!source)throw new System.InvalidOperationException("Missing quest prop "+path);
                var part=Node(parent,name);
                part.gameObject.AddComponent<MeshFilter>().sharedMesh=source.GetComponent<MeshFilter>().sharedMesh;
                part.gameObject.AddComponent<MeshRenderer>().sharedMaterials=source.GetComponent<MeshRenderer>().sharedMaterials;
                return part;
            }
            var cue=Node(pet,"Cue",new V(.048f,-.009f,0));
            cue.gameObject.AddComponent<SphereCollider>().radius=.017f;
            Art(cue,"Garden/Homecoming/Bump","Bump").localScale=V.one*.209f;
            Art(cue,"Garden/Homecoming/Heart0","Heart").localScale=V.one*.49f;
            var trim=Art(prize,"ReefTrial/Portal/Orbit","Orbit");
            trim.localScale=V.one*.54f;
            var gold=UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(Dir+"Silk.mat");
            var coin=new Shape();
            coin.Ball(7,0,0,.007f,.031f,.031f,.004f,0,24);
            coin.Ring(2,0,0,.005f,.031f,.031f,.0014f,0,360,28);
            coin.Ring(3,0,0,.004f,.028f,.028f,.0006f,0,360,26);
            coin.Bake(prize,"Coin","FryPrizePlate",gold);
            for(int id=1;id<=9;id++){
                for(int side=0;side<2;side++){
                    string name="Graft"+id+(side==0?"L":"R");
                    var part=id>=7
                        ? GraftArt(id,side==0?-1:1,false).Bake(prize,name,"Prize"+name,
                            root.Find("Garden/Cub/Lineage/"+name).GetComponent<MeshRenderer>().sharedMaterial)
                        : Art(prize,"Garden/Cub/Lineage/"+name,name);
                    var bounds=part.GetComponent<MeshFilter>().sharedMesh.bounds;
                    var facing=Quaternion.Euler(0,180,side==0?-10:10);
                    float factor=(id==8?.030f:.026f)/Mathf.Max(.001f,bounds.size.x,bounds.size.y,bounds.size.z);
                    part.localScale=V.one*factor;
                    part.localRotation=facing;
                    // Looking towards +Z reverses the displayed left and right.
                    part.localPosition=new V(side==0?.0135f:-.0135f,side==0?.0035f:-.0035f,-.008f)-facing*(bounds.center*factor);
                    part.gameObject.SetActive(false);
                }
            }
            gifts.gameObject.SetActive(false);
        }
    }
}
