using UnityEngine;
using V=UnityEngine.Vector3;
using static UnityEngine.Mathf;

namespace Luma {
    public sealed partial class FirstLight {
        // Fit copies only. The combatant and its session journal remain untouched until confirm.
        TideDuel.Swimmer model;
        float spin,turntable;
        void Fitting(int k,float t){
            if(!OwnPet || Step!=Chapter.Hub || friend.primary==0)return;
            if(k==57 && menu==Desk.Journal){
                turntable=0;spin=2;
                SetMenu(Desk.Fitting,t);Decorate(false);TryOn(friend.primary);return;
            }
            if(menu!=Desk.Fitting || model==null)return;
            if(k==58){
                int id=model.gene.primary;
                for(int j=0;j<9;j++){
                    id=id%9+1;
                    if(friend.HasRelic(id)){TryOn(id);break;}
                }
            }else if(k==60 && spin>=1.5f){
                spin=0;Signal(14,.45f);
            }else if(k==59 && friend.HasRelic(model.gene.primary)){
                friend.primary=model.gene.primary;
                pupil=mannequin=null;model=null;
                SetMenu(Desk.Play,t);lastGarden=-1;interest=rest=0;exhibit=0;
                PopMolt();Signal(13,.71f);SaveLab(Chapter.Hub);
            }else if(k==45){
                model=null;SetMenu(Desk.Journal,t);JournalPage();
            }
        }
        void TryOn(int id){
            if(!friend.HasRelic(id) || !Genome.TryRead(friend.Pack(),out var copy))return;
            copy.primary=(byte)id;
            model=new TideDuel.Swimmer(copy,0);
            Layout(pausedAt);ClearBooth();
            Slip(58+id,0,.289f,.99f);
            Slip(id==friend.primary?68:69,0,-.226f,.79f);
            if(friend.RelicCount==1)Slip(70,0,-.304f,.74f);
            Show(garden,true);
            Signal(14,.47f);FitFrame(0);
        }
        void FitFrame(float dt){
            if(model==null)return;
            spin+=dt;turntable+=dt;
            var feet=petPos;float face=yawPet,pace=runSpeed;
            garden.localPosition=new V(0,eyeY-.225f,1.54f);
            garden.localScale=V.one;
            petPos=V.zero;runSpeed=0;
            yawPet=180+18*Sin(turntable*1.56f)+360*SmoothStep(0,1,spin/1.5f);
            PoseCub(model,turntable,0);
            cub.localPosition=V.zero;
            cub.localScale=V.one*(.51f+.032f*Bell(spin,0,1.5f));
            Show(nuzzle,false);
            petPos=feet;yawPet=face;runSpeed=pace;
        }
    }
}
