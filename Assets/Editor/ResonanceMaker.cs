using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace Luma
{
    public static partial class ReefMaker
    {
        // All geometry is baked for Spatial Adapter. At runtime only poses,
        // segment scales and visibility change. No new per-frame meshes.
        static void AddResonance(Transform world){
            screen=Mat("Lesson");Transparent(screen);
            var extra=Node(world,"Option2");
            extra.gameObject.AddComponent<BoxCollider>().size=new V(.53f,.37f,.11f);
            void Cards(Transform parent,params int[] ids){
                foreach(int id in ids){
                    int n=id-32;
                    Plate(parent,"Tag"+id,"Lesson"+id,.5f,.25f,n%8*256,n/8*112,256,112);
                    parent.GetChild(parent.childCount-1).gameObject.SetActive(false);
                }
            }
            Cards(world.Find("Title"),34,43,44,45,46,47,48,49,55,56,57,58,59,60,61,62,63,66,67,
                68,69,70,79,80,81,82,83,84,87,90,93,96,99,102,107,108,111,112,115,116,120,121,123,125,126,154,155,165,168,169,170,171,172,173,174);
            Cards(world.Find("Option0"),32,35,36,41,50,52,64,65,72,73,74,75,76,77,78,85,88,91,94,97,100,103,
                104,105,106,109,110,113,114,117,118,122,124,140,141,142,143,144,145,146,147,148,149,150,151,152,156,160,175);
            Cards(world.Find("Option1"),33,37,38,40,42,51,53,54,64,71,72,73,74,75,76,77,86,89,92,95,98,101,104,105,106,
                109,113,114,117,119,122,124,127,153,157,158,159,161,164,167);
            Cards(extra,37,38,39,40,54,65,71,105,109,114,116,117,124,127,152,156,157,158,162,166);
            screen=Mat("LabType");Transparent(screen);
            foreach(int id in new[]{5,26})Plate(world.Find("Title"),"Tag"+id,"Tag"+id,.49f,.245f,id%4*512,id/4*256,512,256);
            screen=Mat("Lesson");Transparent(screen);
            var ranks=Node(world,"Ranks");
            for(int j=128;j<140;j++)Cards(ranks,j);
            var combatType=Mat("SkillType");Transparent(combatType);
            var growthType=Mat("GrowthType");Transparent(growthType);
            void Lines(string name,int first,int end){
                var parent=Node(world,name);
                for(int i=first;i<end;i++){
                    int cell=i<60?i:i-60;
                    screen=i<60?combatType:growthType;
                    // Use distinct bounds as well as UVs for the spatial mesh cache.
                    float w=.515f+.00017f*(cell%16);
                    float h=.064f+.00021f*(cell/16);
                    Plate(parent,"Tag"+i,"Cue"+i,w,h,cell%4*512,cell/4*128+32,512,64);
                    parent.GetChild(parent.childCount-1).gameObject.SetActive(false);
                }
            }
            for(int i=0;i<2;i++){
                Lines("Action"+i,0,60);Lines("Answer"+i,48,60);
                BattleMeshes(world,i);
            }
            for(int j=0;j<3;j++)Lines("Metric"+j,60,72);
            var run=Node(world,"Run");
            for(int k=0;k<3;k++){
                var gate=new Shape();
                gate.Ring(k==0?3:k==1?4:2,0,0,0,.385f,.385f,.032f);
                for(int j=0;j<12;j++){
                    float phi=PI*j/6;
                    gate.Ball(8,.33f*Cos(phi),.33f*Sin(phi),0,.018f,.018f,.022f,0,5);
                }
                if(k==1)for(int j=0;j<4;j++){
                    float phi=PI*j/2;
                    gate.Arc(4,t=>new V(Cos(phi+.7f)*.36f*t,Sin(phi+.7f)*.36f*t,0),.036f);
                }
                gate.Bake(run,"Gate"+k);
            }
            for(int j=0;j<3;j++){
                var guide=new Shape();
                foreach(int sign in new[]{1,-1})guide.Arc(6,t=>new V(sign*.37f,-.35f,6*t),.007f);
                guide.Bake(run,"Lane"+j,"Lane",pos:new V((j-1)*.89f,0,0));
            }
            var path=new Shape();
            for(int j=0;j<18;j++){
                float x=(j-8.5f)*.062f;
                path.Ball(0,x,0,0,.027f,.018f,.008f);
                var p=new Shape();
                p.Ball(2,0,0,0,.025f,.015f,.008f);
                p.Bake(run,"Pip"+j,"GatePass",pos:new V(x,.272f,-.014f));
                var miss=new Shape();
                miss.Ball(4,0,0,0,.015f,.013f,.008f);
                miss.Bake(run,"Miss"+j,"GateFail",pos:new V(x,.272f,-.014f));
            }
            path.Bake(run,"CourseTrack",pos:new V(0,.272f,0));
            var cursor=new Shape();
            cursor.Ball(8,0,0,0,.009f,.022f,.01f);
            cursor.Bake(run,"CourseTime");
            Lines("Lesson",72,124);Lines("Selected",0,48);
        }
        static void BattleMeshes(Transform world,int i){
            var fx=Node(world,"Flow"+i);
            int c=i==0?3:4;
            var ripple=new Shape();
            for(int k=0;k<3;k++){
                float a=k*120;
                ripple.Ring(c,0,0,0,1,1,.023f,a,a+103,32);
                ripple.Ring(8,0,0,0,.968f,.968f,.009f,a+11,a+84,22);
                ripple.Ring(2,0,0,0,.88f,.88f,.012f,a+27,a+74,16);
            }
            ripple.Bake(fx,"Break","Break"+i);
            var flash=new Shape();
            for(int k=0;k<24;k++){
                float a=2*PI*k/24f;
                float z=Sin(k*39f),u=.36f+.58f*Abs(Cos(k*21f));
                var dir=new V(Cos(a),Sin(a),z);
                flash.Surface(4,4,k%3==0?8:k%3==1?c:2,(x,y)=>
                    dir*(.24f+u*y)+new V(-Sin(a),Cos(a),0)*Sin(2*PI*x)*.035f*Sin(PI*y)+V.forward*.02f*Cos(2*PI*x));
            }
            flash.Bake(fx,"Splinters","Splinters"+i);
            var ray=new Shape();
            for(int j=0;j<3;j++){
                float phase=j*2*PI/3;
                ray.Arc(c,t=>new V(.063f*Cos(t*13+phase),.063f*Sin(t*13+phase),t),.013f);
            }
            ray.Arc(8,t=>V.forward*t,.023f);
            ray.Bake(fx,"Ray","Ray"+i);
            var surf=new Shape();
            for(int j=0;j<6;j++){
                float z=j*.046f;
                surf.Ring(j%2==0?c:8,0,0,z,1-z,1-z,.029f-.003f*j,-83+j*12,86+j*8,36);
            }
            surf.Bake(fx,"Crest","Crest"+i);
            var echo=new Shape();
            echo.Ball(c,0,0,0,.076f,.076f,.12f);
            for(int k=0;k<3;k++)echo.Ring(k%2==0?2:c,0,0,k*.032f,.15f,.17f,.012f,k*120,k*120+92,16);
            echo.Bake(fx,"Lure","Lure"+i);
            var bubbles=new Shape();
            for(int j=0;j<12;j++){
                float a=j*1.73f;
                bubbles.Ball(j%3==0?8:c,.087f*Cos(a),.087f*Sin(a),-.057f*j,.013f,.013f,.035f,0,6);
            }
            bubbles.Bake(fx,"Drops","Drops"+i);
            var animal=Node(world,"Spine"+i);
            var vertebra=new Shape();
            vertebra.Ball(i==0?6:9,0,0,0,1,1,1,0,12);
            vertebra.Ring(c,0,0,-.1f,1,1,.04f,0,360,20);
            vertebra.Ring(2,0,0,.25f,.96f,.96f,.026f,0,360,20);
            vertebra.Ball(c,0,.92f,0,.12f,.54f,.4f,0,7);
            for(int j=0;j<9;j++)vertebra.Bake(animal,"Link"+j,"Link"+i);
            var bell=new Shape();
            for(int j=0;j<12;j++){
                float a=j*PI/6;
                bell.Surface(6,9,j%2==0?c:6,(u,v)=>{
                    float phi=a+u*PI/6;
                    return new V(Cos(phi)*Sin(v*1.77f),Sin(phi)*Sin(v*1.77f),
                        -Cos(v*1.77f)+.12f*Sin(u*PI)*v);
                });
                bell.Arc(2,t=>new V(Cos(a)*Sin(t*1.77f),Sin(a)*Sin(t*1.77f),-Cos(t*1.77f)),.017f);
            }
            bell.Bake(animal,"Bell","Bell"+i);
            var tendril=new Shape();
            for(int j=0;j<6;j++){
                float a=j*PI/3;
                tendril.Arc(j%2==0?c:2,t=>new V((.84f-.4f*t)*Cos(a)+.16f*Sin(9*t+a),(.84f-.4f*t)*Sin(a),2.7f*t),.031f);
            }
            tendril.Bake(animal,"Fringe","Fringe"+i);
        }
    }
}
