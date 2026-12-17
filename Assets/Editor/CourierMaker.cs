using UnityEngine;
using UnityEditor;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace Luma {
    public static partial class ReefMaker {
        // Sky courier. Positive Z faces along the path. Colour bands share
        // the exact same border vertices so neither eye sees a floating decal.
        static void BakeCourier(Transform root){
            var env=root.Find("Wilds");
            var old=env.Find("Courier");
            if(old)Object.DestroyImmediate(old.gameObject);
            var fish=Node(env,"Courier");
            var ink=AssetDatabase.LoadAssetAtPath<Material>(Dir+"Silk.mat");
            static Vector2 Swatch(int row,float light)=>new Vector2(Clamp(light,.03f,.97f),(row+.5f)/16f);
            static V Hull(float a,float v,float lift=0){
                float w=Sin(PI*.5f*v);
                float z=-.84f+1.68f*w,h=.115f+.32f*SmoothStep(0,1,InverseLerp(0,.77f,w));
                h*=Sqrt(Max(0,1-Pow(w,9)));
                float axis=.044f*Cos(w*PI)-.006f;
                return new V((h*1.13f+lift)*Cos(a),axis+(h*.862f+lift)*Sin(a),z);
            }
            var body=new Shape();
            void Stripe(float start,float end,int row,int segments,float low,float high){
                body.Surface(segments,24,row,(u,v)=>Hull(Lerp(start,end,u)*PI,v),
                    (u,v)=>Swatch(row,Lerp(low,high,u)+.10f*Sin(v*PI)));
            }
            Stripe(-.066f,.052f,11,3,.31f,.83f);
            Stripe(.052f,.5f,0,8,.28f,.86f);
            Stripe(.5f,.948f,0,8,.86f,.28f);
            Stripe(.948f,1.066f,11,3,.83f,.31f);
            Stripe(1.066f,1.094f,2,1,.76f,.96f);
            Stripe(1.094f,1.905f,8,15,.86f,.48f);
            Stripe(1.905f,1.934f,2,1,.96f,.76f);
            for(int k=-1;k<=1;k+=2){
                var at=Hull(k>0?-.028f:PI+.028f,.639f);
                void Dot(int row,V p,float x,float y,float z,int n=8)=>body.Ball(row,p.x,p.y,p.z,x,y,z,0,n);
                Dot(2,at,.038f,.086f,.09f,12);
                Dot(7,at+new V(k*.012f,0,0),.049f,.076f,.08f,14);
                Dot(3,at+new V(k*.04f,-.023f,0),.021f,.042f,.05f,10);
                Dot(8,at+new V(k*.049f,.023f,.018f),.015f,.021f,.02f,8);
                Dot(8,at+new V(k*.056f,-.019f,-.025f),.01f,.01f,.012f);
                for(int j=0;j<12;j++){
                    float v=.14f+j*.035f;
                    var p=Hull((k>0?.08f:.92f)*PI+k*(.092f+.086f*Sin(j*.79f)),v,.004f);
                    float r=(j%4==0?.028f:.014f)*SmoothStep(.43f,1,v*2);
                    Dot(j%4==0?2:8,p,r,r*(j%4==0?1.5f:1),r,6);
                }
            }
            body.Bake(fish,"Body","CourierBody",ink);
            // Curved rays form tapered foil sections, not flat cards.
            Shape Blade(int k,bool fluke){
                var s=new Shape();
                V Surface(float angle,float w){
                    float bow=Sin(PI*w);
                    float span=fluke?.58f:.76f;
                    float depth=(fluke?.10f:.145f)*(1-w)+(fluke?.11f:.10f)*bow;
                    return new V(k*span*w,Sin(angle)*.31f*depth+.092f*w*w-(fluke?0:.13f)*bow,
                        Cos(angle)*depth-(fluke?.36f:.59f)*Pow(w,1.42f));
                }
                void Band(float a,float b,int row,int n){
                    s.Surface(n,14,row,(u,v)=>Surface(Lerp(a,b,k<0?u:1-u)*PI,v),
                        (u,v)=>Swatch(row,.32f+.5f*v+.12f*Sin(u*PI)));
                }
                Band(-.082f,.082f,2,2);
                Band(.082f,.76f,1,5);
                Band(.76f,1.14f,3,3);
                Band(1.14f,1.918f,11,5);
                return s;
            }
            var trunk=new Shape();
            trunk.Surface(18,11,1,(u,v)=>{
                float r=Lerp(.134f,.043f,1-v);
                return new V(Cos(u*2*PI)*r*1.12f,Sin(u*2*PI)*r*.84f+.083f*(1-v)*(1-v),-.61f*(1-v));
            },(u,v)=>Swatch(u>.54f && u<.96f?8:1,.31f+.5f*v));
            var tail=trunk.Bake(fish,"Train","CourierTrain",ink,new V(0,.044f,-.765f));
            for(int k=-1;k<=1;k+=2){
                var side=k<0?"L":"R";
                Blade(k,true).Bake(tail,"Fan"+side,"CourierFan"+side,ink,new V(0,.082f,-.589f));
                Blade(k,false).Bake(fish,"Fin"+side,"CourierFin"+side,ink,new V(k*.36f,-.12f,.11f));
            }
            var school=new Shape();
            for(int j=0;j<7;j++){
                float x=.9f+.59f*Sin(j*2.3f), y=-.28f+.49f*Cos(j*1.68f),z=-.33f*j-.16f;
                school.Ball(j%3==0?8:2,x,y,z,.038f,.064f,.122f,-19,8);
                school.Ball(2,x,y,z-.117f,.016f,.078f,.034f,14,7);
            }
            school.Bake(fish,"Escort","CourierShoal",ink);
            fish.gameObject.SetActive(false);
        }
    }
}
