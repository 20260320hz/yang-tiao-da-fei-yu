using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace Luma {
    public sealed partial class FirstLight {
        Transform finds,glint,hatching;
        readonly Transform[] charms=new Transform[9],shards=new Transform[4];
        float curiosity,approaching,homeLook,homeSpeed,hatchAge=-1;
        int wandering=-1,offered=-1;
        V heldStart,homePose,popSite;
        bool tasting=>offered>=0;
        const int CharmTarget=1200;
        const float WatchFor=5.68f;
        void BindFinds(){
            BindPantry();finds=wilds.Find("Strays");glint=finds.Find("Glint");
            hatching=wilds.Find("Hatching");
            for(int j=0;j<9;j++)charms[j]=finds.Find("Trinket"+j);
            for(int j=0;j<4;j++)shards[j]=hatching.Find("Shard"+j);
        }
        void HideFinds(){
            if(finds)Show(finds,false);
            if(pantry)Show(pantry,false);
            if(hatching)Show(hatching,false);
        }
        void CancelTaste(){
            if(tasting){petPos=homePose;yawPet=homeLook;runSpeed=homeSpeed;}
            if(pickedSnack>=0)prank.pendingSpeed=-1;
            offered=wandering=-1;hatchAge=-1;ClearSnacks();
            HideFinds();
        }
        bool CanTaste=>Step==Chapter.Hub && !Frozen && !roaming && !greeting && !juggling &&
            !showing && !tasting && !completed && habitat.visitor==0 && visitorLine<0 &&
            habitat.trinket==0 && !help && hatchAge<0 && challenge<HatchRounds;
        int FindAt(Transform hit){
            if(wandering<0 || !hit || !CanTaste || !finds.gameObject.activeInHierarchy)return -1;
            return hit==charms[wandering]?CharmTarget+wandering:-1;
        }
        bool Offer(int id){
            if(id<CharmTarget || id>=CharmTarget+9 || id-CharmTarget!=wandering ||
                 !CanTaste || !finds.gameObject.activeInHierarchy)return false;
            offered=wandering;approaching=0;
            launchSize=finds.localScale.x;
            heldStart=finds.localPosition;homePose=petPos;homeLook=yawPet;homeSpeed=runSpeed;
            rest=0;interest=0;copying=false;leadStar=-1;
            Decorate(false);Show(nuzzle,false);Signal(14,.61f);
            return true;
        }
        void WanderFind(float dt){
            if(!CanTaste){Show(finds,false);return;}
            // Dwell on the same prop during a held pinch. Each place has its own
            // three roaming visitors. None is a button or an automatic feed.
            if(!tap.active)curiosity+=dt;
            int tick=FloorToInt(curiosity/WatchFor);
            float u=Repeat(curiosity,WatchFor)/WatchFor;
            int start=((int)(friend.seed%3)+challenge)%3;
            if(challenge==1 && (friend.seasons[0]&15)==start+3*biome+1)start=(start+1)%3;
            int index=(tick+start)%3+3*biome;
            if(index!=wandering){
                wandering=index;
                for(int j=0;j<9;j++)Show(charms[j],j==index);
            }
            if(u<.046f || u>.977f){Show(finds,false);return;}
            float grow=Min(SmoothStep(0,1,(u-.046f)/.09f),SmoothStep(0,1,(.977f-u)/.082f));
            float angle=2*PI*u;
            float side=(tick+challenge)%2==0?1:-1;
            Show(finds,true);
            finds.localPosition=new V(side*(.548f+.134f*Cos(angle)),1.327f+.058f*Sin(3*angle),2.65f+.13f*Cos(2*angle));
            finds.localRotation=Quaternion.Euler(6*Sin(angle),side*12+18*Sin(2*angle),8*Sin(angle*4));
            finds.localScale=V.one*(.24f+grow*.86f);
            glint.localRotation=Quaternion.Euler(0,0,wanderTime*60);
        }
        // Shrinking at a fixed time used to erase the food in mid-air. Keep
        // both items visible until each reaches the actual moving mouth.
        static float BiteScale(V centre,V mouth,float u){
            float near=SmoothStep(0,1,InverseLerp(.115f,.012f,V.Distance(centre,mouth)));
            return 1-near*SmoothStep(0,1,InverseLerp(.776f,.969f,u));
        }
        V DinerMouth(){
            if(cubSockets.display.young)return cubSockets.display.FryMouth;
            int heads=pupil.anatomy.heads;
            if(heads>0 && pupil.plan.HasFace)
                return cubSockets.faces[heads==3?1:0].TransformPoint(new V(0,-.045f,.15f));
            return cub.TransformPoint(new V(0,.41f,-.15f));
        }
        void TasteFrame(float dt){
            if(pupil==null || pupil.gene!=friend)pupil=new TideDuel.Swimmer(friend,0);
            approaching+=dt;
            Show(nuzzle,false);Show(finds,pickedSnack<0);
            float u=Clamp01(approaching/1.08f);
            float fly=1-Pow(1-Clamp01(u/.835f),1.31f);
            float excitement=Sin(PI*fly);
            float pursue=SmoothStep(0,1,Clamp01(2*u));
            float side=Clamp(heldStart.x*2.1f,-1,1);
            V goal=new V(Clamp(heldStart.x*.65f,-.61f,.61f)/FieldSize,0,0);
            float hop=Sin(PI*Clamp01((u-.42f)/.55f));
            petPos=V.Lerp(homePose,goal,pursue)+new V(0,.125f,-.118f)*hop;
            float yaw=180-25*side*excitement;
            yawPet=LerpAngle(homeLook,yaw,pursue);
            runSpeed=Clamp01(1-pursue)*.47f;
            PoseCub(pupil,wanderTime,dt);
            float chew=Sin(PI*InverseLerp(.835f,1,u));
            float squash=.062f*excitement+.134f*chew;
            cub.localScale=V.Scale(cub.localScale,new V(1+squash,1-squash,1+.5f*squash));
            if(cubSockets.display.young){
                float lift=Lerp(Clamp((heldStart.y-.76f)*2,-1,1),1,excitement)*(1-fly);
                cubSockets.display.ReachFood(side*(1-fly),lift,Max(excitement,reachAmount*(1-fly)),chew);
            }
            // Sample after the jump, the head turn and the squash. The last
            // part of the bite is parented mathematically to the animated jaw.
            V target=DinerMouth();
            if(pickedSnack>=0)SnackMotion(pantry.InverseTransformPoint(target),u,fly);
            else{
                V mouth=wilds.InverseTransformPoint(target);
                var drift=new V(-heldStart.x*.32f,.31f,-.49f);
                finds.localPosition=V.Lerp(heldStart,mouth,fly)+drift*excitement;
                finds.localRotation=Quaternion.Euler(0,fly*360,11+22*Sin(5*PI*u));
                finds.localScale=V.one*(Lerp(launchSize,1,fly)*BiteScale(finds.localPosition,mouth,u));
                glint.localRotation=Quaternion.Euler(0,0,u*560);
            }
            if(u<1)return;
            int first=ingredient,second=pickedSnack;
            if(pickedSnack>=0)RestoreTable();
            int toy=offered;offered=wandering=-1;curiosity=0;
            Show(finds,false);
            if(first>=0 && second>=0 && challenge==0){
                Digest(recipes[first]);Digest(toy);
                dishLabel=DishLabel(first,second);dishTime=3.15f;
                return;
            }
            Digest(toy);
        }
        void Digest(int toy){
            var h=habitat;
            // One spectacular meal per age. Later meals count as three bites
            // in the normal habit tally. Normal feeding can still outweigh it.
            h.trinket=toy+1;
            LearnFromHunt(toy%3);
            h.habits[toy]+=2;
            switch(toy%3){
                case 0:h.sky+=2;break;
                case 1:h.ground+=2;break;
                default:h.chase+=2;break;
            }
            jump=0;lastGoal=pointerGoal=lightPos=new V(0,.184f,0);
            if(challenge==0 || (challenge==1 && h.bites==1)){
                Molt();
            }else{
                h.work=Min(Stages[challenge],h.work+2.44f);
                taught=toy%3;practiceWindow=12;thinkTime=1.4f;
                joy=.71f;afterGlow=1.52f;
                PopMolt(.77f);Notice(78,2.37f);
                Signal(13,.69f);SaveLab(Chapter.Hub);
            }
        }
        float splashScale=1;
        void PopMolt(float size=1){
            hatchAge=0;popSite=petPos*FieldSize+new V(0,.28f,FieldDistance);
            splashScale=size;wandering=-1;Show(finds,false);
        }
        void HatchRibbons(float dt){
            if(hatchAge<0 || greeting || showing || roaming || juggling || tasting){
                if(hatching.gameObject.activeSelf)Show(hatching,false);
                return;
            }
            hatchAge+=dt;
            if(hatchAge>=1.38f){hatchAge=-1;Show(hatching,false);return;}
            Show(hatching,true);
            hatching.localPosition=popSite;
            float sense=(challenge%2==0?1:-1);
            for(int j=0;j<shards.Length;j++){
                float u=Clamp01((hatchAge-j*.097f)/1.06f);
                float a=Sin(u*PI);
                var chunk=shards[j];Show(chunk,a>.002f);
                if(a<=.002f)continue;
                float spin=(j%2==0?1:-1)*sense;
                float stretch=1-Pow(1-u,3);
                chunk.localPosition=V.up*(a*(.39f+.105f*j)+.17f*u);
                chunk.localRotation=Quaternion.Euler(24*Cos(u*PI+j),spin*(u*104+challenge*47),13*Sin(u*8));
                float r=(.21f+1.11f*stretch)*SmoothStep(0,1,Clamp01(6*(1-u)));
                chunk.localScale=V.one*(r*splashScale);
            }
        }
        void GrowPose(){
            if(hatchAge<0 || Step!=Chapter.Hub || showing || greeting || juggling || roaming || tasting)return;
            float bounce=hatchAge*13;
            float w=Exp(-4*hatchAge)*splashScale;
            float tall=1+w*(.39f*Sin(bounce)-.34f*Cos(bounce));
            cub.localScale=V.Scale(cub.localScale,new V(1/Sqrt(tall),tall,1/Sqrt(tall)));
            cub.localPosition+=V.up*(.144f*Sin(PI*Clamp01(hatchAge/.69f))*splashScale);
            cub.localRotation*=Quaternion.Euler(0,0,16*Sin(bounce*.7f)*w);
        }
    }
}
