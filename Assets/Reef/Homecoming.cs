using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace Luma {
    public sealed partial class FirstLight {
        Transform warm,palmPrint;
        readonly Transform[] ribbons=new Transform[3],gifts=new Transform[6];
        float greetedAt=-20;
        int afterMatchLine;
        bool Toast=>duel.Victory && !duel.Draw;
        void BindWarm(){
            warm=F("Garden").Find("Homecoming");palmPrint=warm.Find("Bump");
            for(int k=0;k<6;k++)gifts[k]=warm.Find("Heart"+k);
            for(int k=0;k<3;k++)ribbons[k]=warm.Find("Glitter"+k);
        }
        void ResetWarm(){
            greetedAt=stolen=-20;afterMatchLine=-1;
            if(warm)Show(warm,false);
        }
        int VictoryNote(float time)=>time-greetedAt<3.03f?afterMatchLine:scoutingNote;
        void Acknowledge(float time){
            if(Frozen || Step!=Chapter.Result || duel==null || !duel.Finished || time-greetedAt<3.06f)return;
            greetedAt=time;
            int count=(int)(LifePlan.Fold(friend.seed+(uint)(duels+duel.events.Count))%3);
            afterMatchLine=duel.Draw?98:Toast?92+count:95+count;
            Signal(Toast?16:15,.76f);
        }
        // Come together without moving the spectator. The character bows after
        // a loss. A near touch or a distant eye-hand press lets them lean in.
        void Homecoming(float time){
            float beat=time-greetedAt;
            bool touching=beat>=0 && beat<3.06f;
            float closer=touching?E(beat,.07f,.81f)*(1-E(beat,2.13f,3.04f)):0;
            float joy=Bell(beat,.35f,1.73f);
            float bound=Bell(beat,0,.81f)+Bell(beat,2.13f,3.04f);
            float happy=Toast?1:0;
            float nod=touching?Sin((beat-.63f)*7)*joy:0;
            float breathe=Sin(time*2.56f);
            float bounce=Toast?.021f*(1+breathe):.004f*breathe;
            float reach=Lerp(1.68f,.754f,closer);
            float size=IsFry(mannequin.gene)?.48f:mannequin.plan.frame switch{
                FrameKind.Bud=>.718f,FrameKind.Ember=>.59f,FrameKind.Bell=>.537f,
                FrameKind.Chorus=>.521f,FrameKind.Crescent=>.528f,FrameKind.Reef=>.51f,_=>.566f
            };
            float intimacy=IsFry(mannequin.gene)?1.05f:mannequin.plan.frame switch{
                FrameKind.Bud=>1.7f,FrameKind.Crescent=>1.31f,FrameKind.Chorus=>1.28f,
                FrameKind.Reef=>1.33f,FrameKind.Ember=>1.4f,_=>1.46f
            };
            float pulse=Lerp(1,intimacy,closer)+.018f*breathe;
            float stretch=1+.063f*bound+.047f*nod;
            float playful=happy*3.8f*Sin(time*3.46f);
            float mood=Lerp(7,-3,happy)*(1-closer);
            cub.localScale=new V(1,stretch,1)*(size*pulse*reach/1.68f);
            float down=eyeY-.245f*reach/1.68f+closer*.014f;
            cub.localPosition=new V(-.071f*bound+.026f*closer,down+bounce*(1-closer)+.068f*bound+.015f*nod,reach)-garden.localPosition;
            cub.localRotation=Quaternion.Euler(mood+7*nod,3*Sin(time),playful+closer*(Toast?9:-14)+4*nod);
            float smile=E(beat,.64f,.93f)*(1-E(beat,1.57f,1.94f));
            for(int j=0;j<mannequin.anatomy.heads;j++){
                var tilt=Quaternion.Euler(-mood-6*nod,0,Sin(time*2+j)*5+closer*6);
                var eye=cubSockets.eyes[j];
                cubSockets.faces[j].localRotation*=tilt;
                eye.localRotation*=tilt;
                var gaze=eye.localScale;gaze.y*=Lerp(1,.19f,smile);eye.localScale=gaze;
            }
            cubSockets.display.Face(mannequin);
            Show(warm,touching);
            if(!touching)return;
            warm.localPosition=new V(0,eyeY,0)-garden.localPosition;
            // A bright paw-print answers the tap even on forms without paws.
            float clap=Bell(beat,.16f,1.69f);
            float stamp=E(beat,.16f,.78f);
            palmPrint.localPosition=V.Lerp(new V(-.278f,-.018f,.56f),new V(-.16f,.035f,.62f),stamp);
            palmPrint.localRotation=Quaternion.Euler(0,-14,-28+stamp*34);
            Scale(palmPrint,Toast?clap*(1+.23f*Sin(stamp*PI)):0);
            for(int i=0;i<6;i++){
                var heart=gifts[i];
                float p=Clamp01((beat-.08f-i*.218f)/1.36f);
                float wide=i%2==0?-1:1;
                float h=Sin(PI*p);
                float d=1.05f-.41f*h;
                heart.localPosition=new V(wide*d*(.245f+.105f*h+.043f*Sin(i+beat*5)),d*(.39f*p-.087f+.029f*Sin(p*PI)),d);
                heart.localRotation=Quaternion.Euler(0,wide*26,wide*(31-58*p));
                Scale(heart,h*(i%3==0?1.17f:.72f));
            }
            for(int i=0;i<3;i++){
                float p=Clamp01((beat-.28f-i*.14f)/1.82f);
                var rays=ribbons[i];
                rays.localPosition=new V(0,.026f,1.19f+.072f*i);
                rays.localRotation=Quaternion.Euler(i*7,0,p*(i==1?68:-37));
                Scale(rays,Sin(PI*p)*(1+.31f*p));
            }
        }
    }
}
