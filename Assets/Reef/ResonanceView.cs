using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace Luma
{
    public sealed partial class FirstLight
    {
        readonly Transform[] flow=new Transform[2],spines=new Transform[2],actions=new Transform[2],answers=new Transform[2],
            metric=new Transform[3],eyesOf=new Transform[2],strokes=new Transform[2];
        readonly int[] actionId={-2,-2},answerId={-2,-2};
        readonly float[] prevValue=new float[12],attribute=new float[12],priority=new float[12];
        readonly Transform[,] effects=new Transform[2,6];
        Transform lesson,selected,ranks;
        void BindResonance(){
            lesson=world.Find("Lesson");selected=world.Find("Selected");ranks=world.Find("Ranks");
            for(int j=0;j<3;j++)metric[j]=world.Find("Metric"+j);
            for(int i=0;i<2;i++){
                flow[i]=world.Find("Flow"+i);spines[i]=world.Find("Spine"+i);
                for(int j=0;j<6;j++)effects[i,j]=flow[i].GetChild(j);
                actions[i]=world.Find("Action"+i);answers[i]=world.Find("Answer"+i);
                var animal=i==0?F("Aster"):world.Find("Rival");
                eyesOf[i]=animal.Find("Gaze");strokes[i]=animal.Find("Train");
            }
        }
        static void Row(Transform parent,int index,ref int previous){
            if(index==previous)return;
            previous=index;
            Show(parent,index>=0);
            if(index>=0)Label(parent,index);
        }
        void UpdateLesson(){
            Show(ranks,Step==Chapter.Match && ladder);
            if(ranks.gameObject.activeSelf)Label(ranks,128+rank);
            int line=-1;
            switch(Step){
                case Chapter.Change:line=72+learned;break;
                case Chapter.Course:line=118+challenge;break;
                case Chapter.Hub:break;
                case Chapter.Debrief:
                    line=encounter==0?((friend.gifts&32)!=0?98:99):
                        encounter==4?((friend.gifts&1)!=0?100:101):
                        encounter==1?(friend.width>128?102:103):
                        encounter==5 && (friend.gifts&4)!=0?104:78+TideArts.Level(friend);break;
                case Chapter.Forge:case Chapter.Tune:
                    line=86+4*locus+((friend.Variant(formIndex)>>(2*locus))&3);break;
            }
            Show(lesson,line>=0);
            if(line>=0)Label(lesson,line);
            Show(selected,Step==Chapter.Forge || Step==Chapter.Tune);
            if(selected.gameObject.activeSelf){
                int mask=TideArts.Known(friend);
                int tone=0;
                for(int i=0;i<6;i++)
                    if((mask&(1<<i))!=0 && ((mask&(1<<tone))==0 || TideArts.Affinity(friend,i)>TideArts.Affinity(friend,tone)))tone=i;
                Label(selected,formIndex*6+tone);
            }
            Stats(Step==Chapter.Match?enemy:friend);
        }
        // Show a contextual shortlist; no filtering of simulation inputs.
        void Stats(Genome g){
            attribute[0]=g.Agility/2.8f;
            attribute[1]=.33f+g.width/760f+g.shell*.0032f;
            attribute[2]=(1.62f+.004f*g.lift+.0017f*g.fin)/2.46f;
            attribute[3]=.31f+.005f*g.pulse;
            attribute[4]=.23f+g.tail/430f;
            attribute[5]=g.eye/255f;
            attribute[6]=(.235f+g.pulse*.0011f)/.4f;
            attribute[7]=.16f+g.width/640f+g.shell*.004f;
            attribute[8]=.17f+.007f*g.lift;
            attribute[9]=.1f+g.shell*.009f;
            attribute[10]=.2f+g.shell*.004f+g.lift*.003f;
            attribute[11]=g.arch/255f;
            for(int j=0;j<12;j++){
                priority[j]=Abs(attribute[j]-prevValue[j])*2+attribute[j]*.23f;
                if(Step==Chapter.Hub && afterGlow>0 && (j==(reaction==9?8:reaction==10?9:6)))priority[j]+=4;
                if(Step==Chapter.Sculpt && j==ShapeMetric[parameter])priority[j]+=5;
                if(Step==Chapter.Course && (j==0 || j==2 || j==1))priority[j]+=1;
                if((j==0 && g.Has(1)) || (j==9 && g.Has(2)) || (j==6 && g.Has(4)))priority[j]+=.53f;
                if(Step==Chapter.Match && (j==8 || j==10 || j==9))priority[j]+=.31f;
                prevValue[j]=attribute[j];
            }
            for(int k=0;k<3;k++){
                int top=0;
                for(int j=1;j<12;j++)if(priority[j]>priority[top])top=j;
                priority[top]=-10;
                Label(metric[k],60+top);
                gauges.GetChild(k*2).localScale=new V((Step==Chapter.Hub?.424f:.317f)*Clamp(attribute[top],.01f,1),Step==Chapter.Hub?.028f:.023f,.01f);
            }
        }
        void Readout(bool fight){
            bool detail=!(Step==Chapter.Hub && crossing>0 && !toolsOpen && !shopping && !tasting) && !(teachingMeal && challenge==0) && !fight && !juggling && !showing && !greeting && !roaming && Step!=Chapter.Guide && Step!=Chapter.Hatch && Step!=Chapter.Resume &&
                Step!=Chapter.Confirm && Step!=Chapter.Result && Step!=Chapter.Tune && Step!=Chapter.Forge;
            bool twin=detail && Step!=Chapter.Course && Step!=Chapter.Match;
            Show(profile,twin);
            Show(gauges,detail);
            title.localPosition=fight?new V(0,eyeY+.52f,1.12f):new V(twin?-.286f:0,eyeY+.61f,1.94f);
            title.localScale=V.one*(fight?.543f:1.05f);
            profile.localPosition=new V(.286f,eyeY+.61f,1.94f);
            profile.localScale=V.one*1.05f;
            lesson.localPosition=new V(0,eyeY+.796f,1.94f);
            lesson.localScale=V.one*1.38f;
            selected.localPosition=new V(0,eyeY+.41f,1.94f);
            selected.localScale=V.one*1.4f;
            ranks.localPosition=new V(-.56f,eyeY+.61f,1.94f);
            bool nursery=Step==Chapter.Hub;
            for(int k=0;k<3;k++){
                Show(metric[k],detail);
                if(!detail)continue;
                float slot=(k-1)*(nursery?.587f:.45f);
                metric[k].localPosition=new V(slot,eyeY+(nursery?.736f:.417f),1.93f);
                float bump=nursery && k==0?.073f*Clamp01(afterGlow):0;
                metric[k].localScale=V.one*(nursery?1.05f+bump:.837f);
                var fill=gauges.GetChild(k*2);var rail=gauges.GetChild(k*2+1);
                rail.localPosition=new V(slot-(nursery?.212f:.16f),eyeY+(nursery?.655f:.36f),1.95f);
                rail.localScale=new V(nursery?.424f:.317f,nursery?.031f:.026f,.009f);
                fill.localPosition=rail.localPosition-V.forward*.009f;
            }
        }
        void SwimBody(int i,Genome g,Transform actor,V pos,float scale,Quaternion rot,float t){
            var u=Step==Chapter.Fight?duel.units[i]:null;
            float load=u!=null && u.wind>0?1-u.wind/u.prep:0;
            float kick=u==null?0:Clamp01(u.force*.013f);
            float stretch=1-.12f*load+.07f*kick;
            float width=.78f+.44f*g.width/255;
            float length=(.74f+.54f*g.length/255)*stretch;
            actor.localScale=new V(width,width,length)*scale;
            eyesOf[i].localScale=V.one*(.48f+.0041f*g.eye);
            var train=strokes[i];
            train.localScale=new V(1+g.pulse*.003f,1,.61f+g.tail*.0034f);
            float swim=Sin(t*4.9f+g.Allele(0)*3);
            train.localRotation=Quaternion.Euler(11*g.Bend+load*24-kick*31,18*swim-21*kick,0);
            var spine=spines[i];
            Show(spine,scale>.001f);
            spine.localPosition=pos;spine.localRotation=rot;spine.localScale=V.one*scale;
            float eel=Clamp01((g.length-140)/85f);
            float bell=Clamp01((g.width-155)/77f);
            for(int k=0;k<9;k++){
                Transform link=spine.GetChild(k);
                float q=k/8f;
                float r=(.39f-.214f*q)*eel*width;
                Show(link,r>.002f);
                if(r>.002f){
                    link.localPosition=new V(.22f*q*Sin(t*5-4*q),g.Bend*q*q+.13f*q*swim,1.29f*length+q*2.62f*eel);
                    link.localScale=new V(r,r,.31f*eel);
                }
            }
            var hood=spine.GetChild(9);var fringe=spine.GetChild(10);
            Show(hood,bell>.01f);Show(fringe,bell>.01f);
            hood.localPosition=new V(0,0,-.17f);
            float dome=bell*(1.19f+.074f*swim);
            hood.localScale=new V(dome,dome,bell*.83f);
            fringe.localScale=new V(dome,dome,bell*(1+g.tail/310f));
            fringe.localRotation=Quaternion.Euler(g.Bend*12,swim*13,t*32);
        }
        // One impact language per confirmed strike. ShowIntent and Flair also
        // position the stage-specific meshes, so apply these limits afterwards.
        void ShapeImpact(int i,float clock){
            var fx=signs[i];var fan=supporters[i];
            var hit=fx.last;
            float age=clock-fx.at;
            var ring=effects[i,0];
            Show(effects[i,1],false); // the old full spherical starburst
            bool block=hit.blocked && age>=0 && age<.235f;
            Show(ring,block);
            if(block){
                // An empty shield ripple keeps the defending face visible.
                float pulse=Clamp01(age/.235f);
                var face=ToScene(duel.units[1-i].face);
                ring.localPosition=Place(hit.point);
                ring.localRotation=Quaternion.LookRotation(face.sqrMagnitude>.001f?face:V.forward,V.up)
                    *Quaternion.Euler(0,0,45*pulse);
                ring.localScale=V.one*(.13f+.22f*pulse)*Min(1,6*(1-pulse));
            }
            if(age<0 || age>=.57f)return;
            // A guarded charge used to produce the same fireworks as a knockout.
            // Ordinary hits retain only the short coloured traces in Flair.
            bool strong=!hit.blocked && (hit.ram || hit.charged);
            if(!strong){Show(fx.shards,false);Show(fx.rill,false);}
            else if(fx.shards.gameObject.activeSelf){
                var away=ToScene(duel.units[1-i].pos-duel.units[i].pos);
                away.y=0;
                if(away.sqrMagnitude<.001f)away=ToScene(duel.units[i].face);
                if(away.sqrMagnitude>.001f){
                    away.Normalize();
                    fx.shards.localRotation=Quaternion.LookRotation(away,V.up);
                    fx.shards.localPosition+=away*(.39f*Clamp01(age/.24f));
                }
                fx.shards.localScale=V.Scale(fx.shards.localScale,new V(.34f,.37f,.62f));
            }
            if(!hit.blocked && age<.34f){
                foreach(var echo in fan.ink)
                    if(echo.gameObject.activeSelf)echo.localScale*=strong?.52f:.76f;
            }
            var crest=fan.emblems[fan.kind];
            if(crest.gameObject.activeSelf){
                if(hit.blocked)Show(crest,false);
                else{
                    // Keep the individual emblem as a floor decal below the duel.
                    crest.localPosition=new V(fan.point.x,.033f,fan.point.z);
                    crest.localRotation=Quaternion.Euler(90,age*87,0);
                    crest.localScale*=.61f;
                }
            }
        }
        void FightView(int i,TideDuel.Swimmer u,Vector3 pos,float t){
            float elapsed=t-entered;
            sockets[i].display.ReadClash(elapsed,signs[1-i],signs[i]);
            float sign=i==0?-1:1;
            int selectedId=u.wind>0?u.choice:u.last;
            int response=u.advantage>0?48+u.impactSkill%6:u.resisted>0?58:u.guard>0?54:u.dodge>0?55:u.wind>0?56:-1;
            // A single caption per fighter. A defence or confirmed counter
            // replaces the move name instead of making players read both.
            bool preparing=response==56 && selectedId>=0;
            if(preparing)response=-1;
            bool striking=preparing || u.dash>0 || u.beam>0 || u.explode>0;
            Row(actions[i],response<0 && striking && selectedId>=0?selectedId%48:-1,ref actionId[i]);
            Row(answers[i],response,ref answerId[i]);
            actions[i].localPosition=answers[i].localPosition=new V(sign*.354f,eyeY+.307f,1.12f);
            actions[i].localScale=answers[i].localScale=V.one*.746f;
            var line=effects[i,2];var surge=effects[i,3];var lure=effects[i,4];
            bool lockOn=u.wind>0 && u.kind==Form.Ray;
            bool fire=u.beam>0 && u.last>=0;
            bool visible=lockOn || (fire && TideArts.Shape(u.last)==Form.Ray);
            Show(line,visible);
            if(visible){
                V v=ToScene(u.heading);
                line.localPosition=lockOn?pos:Place(u.origin);
                line.localRotation=Quaternion.LookRotation(v);
                float r=lockOn?.082f:1.7f*Clamp01(u.beam/.13f);
                line.localScale=new V(r,r,3.9f);
            }
            bool fan=fire && TideArts.Shape(u.last)==Form.Fan;
            bool mine=duel.sparks[i].life>0 && duel.sparks[i].form==Form.Mine;
            bool rush=u.dash>0 && !duel.Finished;
            Show(surge,fan || mine || rush);
            if(fan){
                surge.localPosition=Place(u.origin);
                // Sweep the crest through the actual approach vector, switching sides with the footwork.
                float duration=StrokeRecipe.For(u.last).life;
                float phase=Clamp01(1-u.beam/duration);
                // A deflected arc dies at the guard instead of sweeping through
                // both silhouettes. End it before the fist finishes snapping back.
                var stroke=signs[i];
                float age=elapsed-stroke.at;
                bool stopped=stroke.last.blocked && stroke.last.skill==u.last && age>=0 && age<duration;
                float fade=stopped?1-E(age,.032f,.131f):1-E(phase,.71f,1);
                if(stopped)phase=Min(phase,.46f);
                float swing=TideArts.Move(u.last)==TideArts.Motion.SlipLeft?-1:
                    TideArts.Move(u.last)==TideArts.Motion.SlipRight?1:sign;
                surge.localRotation=Quaternion.LookRotation(ToScene(u.heading))*
                    Quaternion.Euler(0,-90+swing*Lerp(-54,49,phase),swing*Lerp(-28,34,phase));
                float radius=(u.heavy?1.25f:1.06f)*(.38f+.62f*Sin(phase*2.12f))*fade;
                surge.localScale=new V(radius,radius*.52f,(1+phase)*fade);
            }else if(rush){
                var axis=ToScene(u.heading);
                surge.localPosition=pos+axis*.11f;
                surge.localRotation=Quaternion.LookRotation(axis)*Quaternion.Euler(0,-90,sign*12);
                float width=.39f+.19f*Clamp01(u.vel.Length()/4);
                surge.localScale=new V(width,width*.76f,1.45f);
            }else if(mine){
                surge.localPosition=Place(duel.sparks[i].pos);
                surge.localRotation=Quaternion.Euler(75,t*194,0);
                surge.localScale=V.one*(.44f+.08f*Cos(t*28));
            }
            Scale(lure,u.wake>0?Min(1,u.wake*6):0);lure.localPosition=Place(u.decoy);
            var bubbles=effects[i,5];
            var s=duel.sparks[i];
            Show(bubbles,s.life>0);
            if(s.life>0){
                bubbles.localPosition=Place(s.pos);
                if(s.vel.LengthSquared()>.001f)bubbles.localRotation=Quaternion.LookRotation(ToScene(s.vel));
            }
        }
    }
}
