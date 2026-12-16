using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace Luma {
    public static partial class ReefMaker {
        static void BakeJournal(Transform root){
            var desk=root.Find("TideDesk");
            var mat=Mat("Journal");Transparent(mat);
            if(desk.Find("Journal"))Object.DestroyImmediate(desk.Find("Journal").gameObject);
            var paper=Node(desk,"Journal");
            var caption=Node(paper,"Words");
            for(int n=0;n<82;n++){
                int x=n%4*512,y=n/4*88;
                bool key=n<8,number=n>=72 && n<82;
                float w=key?.147f:number?.048f:n>=82?.158f:.56f;
                float h=key?.037f:number?.059f:n>=82?.066f:.081f;
                var m=new Shape();
                m.Surface(1,1,0,(u,v)=>new V((u-.5f)*w,(.5f-v)*h,0),
                    (u,v)=>new Vector2((x+(number?224+64*u:2+508*u))/2048,1-(y+2+84*v)/2048));
                if(number){
                    for(int i=0;i<9;i++)m.Bake(paper,"Digit"+i+"_"+(n-72),"JournalType"+n,mat).gameObject.SetActive(false);
                }else{
                    string label=key?"Key"+(n+41):"Word"+n;
                    if(key && desk.Find(label))Object.DestroyImmediate(desk.Find(label).gameObject);
                    var t=m.Bake(key?desk:caption,label,"JournalType"+n,mat);
                    if(key)t.gameObject.AddComponent<BoxCollider>().size=new V(.151f,.057f,.025f);
                    t.gameObject.SetActive(false);
                }
            }
            paper.gameObject.SetActive(false);
        }
        static void AddSatellites(Transform kit,Material mat){
            for(int slot=1;slot<=5;slot++){
                var m=new Shape();
                int count=slot==3?3:slot==1?7:slot==5?9:6;
                for(int i=0;i<count;i++){
                    float a=2*PI*i/count;
                    float r=.399f+.05f*Sin(5*a);
                    V p=new V(r*Cos(a),.089f*Sin(3*a),r*Sin(a));
                    var q=Quaternion.LookRotation(new V(-Cos(a),0,-Sin(a)));
                    void Orb(int color,float x,float y,float z,float w,float h,float d){
                        var v=p+q*new V(x,y,z);
                        m.Ball(color,v.x,v.y,v.z,w,h,d,0,8);
                    }
                    if(slot==2){
                        Nova(m,i%2==0?7:10,p,.105f,a*Rad2Deg);
                        Spindle(m,7,p,p+q*V.right*.065f,p+q*V.right*.213f,.046f,.002f,1,6,6);
                    }else if(slot==4){
                        Leaf(m,8,p,p+V.up*.214f,.111f,.034f,21);
                        for(int j=0;j<5;j++)Orb(i%2==0?6:10,.063f*Cos(j*1.257f),.12f+.058f*Sin(j*1.257f),0,.049f,.048f,.046f);
                        Orb(7,0,.12f,-.035f,.044f,.045f,.044f);
                    }else{
                        float s=slot==3?.137f:slot==1?.071f:.056f;
                        Orb(slot==3?9:11,0,0,0,s,s,s);
                        if(slot==1){
                            Orb(13,0,0,-s*.81f,.048f,.048f,.048f);
                            Orb(4,0,0,-s*1.3f,.026f,.028f,.026f);
                            Orb(11,-.013f,.016f,-s*1.55f,.011f,.011f,.011f);
                        }else{
                            for(int side=-1;side<=1;side+=2){
                                Orb(slot==3?7:4,side*s*.39f,0,-.89f*s,.18f*s,.27f*s,.17f*s);
                                Orb(slot==3?6:11,side*s*.67f,s*.75f,0,.34f*s,.43f*s,.36f*s);
                            }
                            Orb(4,0,-.38f*s,-s,.127f*s,.12f*s,.12f*s);
                        }
                    }
                }
                m.Bake(kit,"Orbiter"+slot,"JournalSatellite"+slot,mat).gameObject.SetActive(false);
            }
        }
    }
}
