using UnityEngine;
using UnityEditor;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace Luma {
    public static partial class ReefMaker {
        // One visible, shared mesh per grown fry. Battle busts mirror the
        // fighter child order, so the same bake must be applied to both.
        static void BakeShellPins(Transform root){
            var ink=AssetDatabase.LoadAssetAtPath<Material>(Dir+"Silk.mat");
            foreach(string path in new[]{"Garden/Cub/Lineage","Voyage/Forum/Runner0/Lineage",
                "Voyage/Forum/Runner1/Lineage","Voyage/Closeup0/Bust","Voyage/Closeup1/Bust"}){
                var h=root.Find(path+"/Fry/Head");
                if(!h || h.Find("Eyes"))continue;
                var previous=h.Find("ShellPin");
                if(previous)Object.DestroyImmediate(previous.gameObject);
                var socket=Node(h,"ShellPin");
                for(int j=0;j<4;j++){
                    var s=new Shape();
                    // Polished brass hairpin and pearl. Its clasp sits in the hair.
                    s.Ball(2,0,0,.008f,.024f,.021f,.014f,0,10);
                    s.Ring(2,0,0,.002f,.033f,.033f,.0026f,14,280,18);
                    s.Ball(8,.033f,.008f,0,.0055f,.0055f,.0055f,0,7);
                    if(j==0){
                        Nova(s,8,new V(0,0,-.008f),.049f,14);
                        s.Ball(3,0,0,-.014f,.011f,.011f,.007f,0,9);
                    }else if(j==1){
                        s.Ring(8,-.002f,0,-.009f,.021f,.024f,.0078f,66,296,20);
                        Nova(s,8,new V(.017f,.004f,-.011f),.019f,-12);
                    }else if(j==2){
                        for(int k=0;k<5;k++){
                            float angle=k*72*Deg2Rad;
                            s.Ball(8,.021f*Cos(angle),.021f*Sin(angle),-.007f,.017f,.011f,.009f,k*72,8);
                        }
                        s.Ball(2,0,0,-.016f,.011f,.011f,.008f,0,9);
                    }else{
                        // A pair of pearl fins wrapped around a gold bead.
                        for(int k=-1;k<=1;k+=2){
                            s.Ball(8,k*.019f,.012f,-.009f,.011f,.025f,.008f,-34*k,10);
                            s.Ball(8,k*.015f,-.014f,-.008f,.010f,.016f,.008f,32*k,9);
                        }
                        s.Ball(2,0,0,-.015f,.008f,.021f,.009f,0,9);
                    }
                    s.Ball(8,.009f,-.042f,-.005f,.006f,.009f,.006f,0,7);
                    s.Bake(socket,"Pin"+j,"FryPin"+j,ink).gameObject.SetActive(false);
                }
                socket.gameObject.SetActive(false);
            }
        }
    }
}