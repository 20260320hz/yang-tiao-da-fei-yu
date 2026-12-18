using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using N=System.Numerics.Vector3;

namespace Luma {
    public sealed partial class FirstLight {
        // Only compact learning history belongs in the local checkpoint.
        // A bout needs only the six past molts, never the current partial counts.
        [System.Serializable] sealed class Habitat {
            public float time,work,sky,ground,chase;
            public int[] habits=new int[9];
            public int previousRescues,sidestep;
            public int bites,weather,visit,trinket;
            public int visitor,lastVisitor,arrivals,rescues,progress,marks,companionSide;
            public float visitClock,nextVisit,targetX,followed;
            public bool stimulus,surge;
        }
        Habitat habitat=new Habitat();
        Transform garden,cub,beacon,reeds,bloomRing;
        readonly Transform[] fruit=new Transform[5],motes=new Transform[20],pearls=new Transform[6];
        Sockets cubSockets;
        TideDuel.Swimmer pupil;
        V pointerGoal=new V(0,.2f,0),lightPos,petPos,lastGoal;
        float lastHand=-2,lastGarden=-1,interest,petition,jump,stepPhase,breathe,nextMeal,afterGlow,joy;
        float yawPet=180,travel,runSpeed,echoTime;
        // A tap makes the cub pursue a particular moving seed. Looking away must
        // not cancel it. The cub still has to run and get within biting range.
        int leadStar=-1;
        float pursueTime,practiceWindow,thinkTime;
        bool copying;
        int taught=-1;
        void TryImitation(float dt){
            practiceWindow=Max(0,practiceWindow-dt);thinkTime-=dt;
            if(habitat.visitor==2 || interest>0 || leadStar>=0 || completed || practiceWindow<=1 || taught<0 || thinkTime>0)return;
            // Repeat the last demonstrated motion. Never self-renew the learning window.
            int best=-1;
            float wish=taught==0?.377f:taught==1?.086f:.218f;
            float score=.117f;
            for(int i=0;i<fruit.Length;i++){
                if(picked[i]>0 || food[i].sqrMagnitude<.0001f)continue;
                if(i==trail)continue;
                float cost=Abs(food[i].y-wish)+Abs(petPos.x-food[i].x)*.035f;
                if(cost>=score)continue;
                score=cost;best=i;
            }
            if(best<0)return;
            copying=true;leadStar=best;pursueTime=2.6f;
            interest=2.25f;thinkTime=3.6f;
        }
        int CallStar(Transform hit){
            if(!hit || Step!=Chapter.Hub || Frozen || completed || roaming || greeting || showing || juggling || tasting)return -1;
            for(int i=0;i<fruit.Length;i++){
                if(hit!=fruit[i] || !hit.gameObject.activeInHierarchy || picked[i]>0)continue;
                copying=false;leadStar=i;pursueTime=3.8f;
                // A successful dodge is a place to stay, not a cue to chase a second seed.
                if(habitat.visitor==2 && (i==0 || i==4)){
                    habitat.sidestep=i==0?-1:1;
                    habitat.stimulus=true;
                }
                pointerGoal=lastGoal=food[i];
                interest=2.25f;
                lastHand=Time.unscaledTime;
#if DEVELOPMENT_BUILD
                Debug.Log($"[Hunt] called seed {i}");
#endif
                return i;
            }
            return -1;
        }
        // A short optional trail between visitors. Reuse the existing twenty motes
        // as a moving guide, then open them into a crown. No new scene objects.
        int trail=-1,links,skipSeed=-1;
        float trailTime,radiance;
        void ClearTrail(){trail=-1;links=0;trailTime=0;skipSeed=-1;}
        void ThreadStar(int caught,bool manual){
            var h=habitat;
            if(!manual || h.weather!=3 || h.surge || visitorLine>=0 || h.visitor!=0)return;
            if(trail<0){
                if(h.nextVisit-h.work<12 || Stages[challenge]-h.work<13)return;
                skipSeed=caught;
            }else{
                if(caught!=trail)return;
                if(++links==2){
                    h.surge=true;h.work+=5;ClearTrail();radiance=2.14f;
                    echoTime=1.52f;Signal(13,.72f);return;
                }
            }
            int next=-1;float best=-1;
            for(int j=0;j<fruit.Length;j++){
                if(j==caught || j==skipSeed || picked[j]>0)continue;
                // Cross the pool while varying height. The player can point or tap.
                float score=Abs(food[j].x-food[caught].x)+.58f*Abs(food[j].y-food[caught].y);
                if(score>best){next=j;best=score;}
            }
            if(next<0){ClearTrail();return;}
            trail=next;trailTime=7;
        }
        void DrawTrail(float now){
            for(int j=0;j<motes.Length;j++){
                float f=Repeat(j/(float)motes.Length+now*1.13f,1);
                if(trail>=0){
                    var point=V.Lerp(petPos+V.up*.14f,food[trail],f);
                    motes[j].localPosition=point+new V(0,Sin(PI*f)*.078f,-.047f);
                    Scale(motes[j],(.77f+Sin(PI*f)*.59f)*Clamp01(trailTime*2));
                }else{
                    float t=1-Clamp01(radiance/2.14f),a=2*PI*j/motes.Length+3*t;
                    float d=(.174f+.254f*t)*(j%2==0?1:.64f);
                    motes[j].localPosition=petPos+new V(Cos(a)*d,.118f+.17f*Sin(PI*t)+Sin(a)*d*.53f,-.12f);
                    Scale(motes[j],1.72f*Sin(PI*t));
                }
            }
        }
        int reaction=4,chain,which=-1;
        readonly float[] picked=new float[5];
        readonly V[] food=new V[5];
        static readonly float[] Stages={7,19,18,15,19,18};
        void BindGarden(){
            garden=F("Garden");cub=garden.Find("Cub");cubSockets=new Sockets(cub);BindVisitors();
            beacon=garden.Find("Beacon");reeds=garden.Find("LuminousReeds");bloomRing=garden.Find("MoltingHalo");
            for(int i=0;i<fruit.Length;i++)fruit[i]=garden.Find("Fruit"+i);
            for(int i=0;i<motes.Length;i++)motes[i]=garden.Find("Drift"+i);
            for(int i=0;i<pearls.Length;i++)pearls[i]=garden.Find("Pearl"+i);
        }
        void ResetGarden(Habitat state){
            habitat=state??new Habitat();
            if(habitat.visitor<0 || habitat.visitor>4 || habitat.visitor!=0 && Abs(habitat.companionSide)!=1)habitat.visitor=0;
            if(habitat.habits==null || habitat.habits.Length!=9)habitat.habits=new int[9];
            ResetVisitors();ResetTrip();ClearGreeting();Stow();EndBall();suns=0;CancelTaste();curiosity=dishTime=0;
            if(habitat.trinket<0 || habitat.trinket>9)habitat.trinket=0;visits=0;eraNote=flare=0;lastFamily=-1;
            leadStar=-1;pursueTime=practiceWindow=thinkTime=0;taught=-1;copying=false;
            lastGarden=-1;interest=petition=jump=runSpeed=travel=afterGlow=joy=echoTime=nextMeal=0;
            mannequin=null;System.Array.Clear(food,0,food.Length);
            pointerGoal=lightPos=lastGoal=new V(0,.18f,0);petPos=V.zero;
            ClearTrail();radiance=exhibit=0;displayHeading=180;
            which=-1;chain=0;pupil=null;help=false;yawPet=180;
            System.Array.Clear(picked,0,picked.Length);
            ResetDailyLife();
        }
        // Once the creature is grown, use the same surface to inspect its
        // silhouette. No feeding targets, passive head movement or stat changes.
        float displayHeading=180,exhibit;
        void GuideLight(float x,float y,bool finger=true){
            if(roaming || greeting || showing || juggling || tasting || shopping)return;
            if(!finger && !completed && challenge==0 && habitat.bites==0 && interest<=0)return;
            if(completed){
                if(finger){
                    float turn=Clamp((Abs(x)-.032f)/.327f,0,1);
                    displayHeading=180+Sign(x)*180*turn;
                }
                return;
            }
            V point=new V(Clamp(x,-.425f,.425f),Clamp(y,.043f,.437f),0);
            if(leadStar>=0){
                if(!copying || !finger || (lastGoal-point).sqrMagnitude<.0049f)return;
                copying=false;leadStar=-1;
            }
            if(finger)lastHand=Time.unscaledTime;
            if((lastGoal-point).sqrMagnitude>.00065f){
                travel+=Min(.12f,V.Distance(lastGoal,point));
                lastGoal=point;interest=2.25f;
            }
            pointerGoal=point;
        }
        int GardenMessage(){
            if(eraNote>0 && (completed || visitorLine<0))return eraMessage;
            if(completed)return friend.Ash?71:friend.VisibleAge==0?84:friend.keepsake>0?73:challenge<HatchRounds?72:76;
            if(visitorLine>=0)return visitorLine;
            if(visits==0 && habitat.bites>=1 && afterGlow<=0 && habitat.time<12 && !help && trail<0)return 53;
            if(help)return 5;
            if(trail>=0)return 8;
            if(afterGlow>0)return reaction;
            if(copying || practiceWindow>0 && interest<=0)return 19;
            if(habitat.work>=Stages[challenge] && habitat.bites<2)return 4;
            if(challenge==0 && habitat.time<5)return 61;
            if(challenge==1 && habitat.bites==0 && CanTaste)return 99;
            if(habitat.time<5)return 4;
            if(visits==0 && habitat.time<10 && interest<=0)return 53;
            if(interest<=0)return 4;
            if(habitat.weather==0)return 5;
            return habitat.weather==3?5:5+habitat.weather;
        }
        void LearnFromHunt(int mode){
            dailyLife.Fed();
            RememberCare(FryExperience.Feed);Voice(FryVoice.Cue.Happy);
            var h=habitat;
            h.habits[biome*3+mode]++;
            if(mode==0)h.sky+=h.weather==2?1.4f:1;
            if(mode==1)h.ground+=h.weather==1?1.4f:1;
            if(mode==2)h.chase+=h.weather==3?1.55f:1;
            h.bites++;
            // Repeating one action soon stops paying out. Capture the habit even when the gene gains taper.
            int gain=h.bites<=3 || h.bites%11==0?1:0;
            if(mode==0){friend.lift=Min(100,friend.lift+gain);friend.fin=(byte)Min(255,friend.fin+3*gain);}
            if(mode==1){friend.shell=Min(100,friend.shell+gain);friend.width=(byte)Min(255,friend.width+3*gain);}
            if(mode==2){friend.pulse=Min(100,friend.pulse+gain);friend.tail=(byte)Min(255,friend.tail+3*gain);}
            friend.Express();
            reaction=9+mode;afterGlow=1.48f;
            pupil=null;mannequin=null;
            Stats(friend);
        }
        void Molt(){
            var h=habitat;
            float a=h.sky+.08f*friend.Allele(83+challenge);
            float b=h.ground+.08f*friend.Allele(93+challenge);
            int main=a>=b && a>=h.chase?0:b>=h.chase?1:2;
            // Count real feedings. Switching scenery on the last frame cannot reroll the whole stage.
            int place=biome;
            for(int k=0;k<3;k++)if(h.habits[k*3+main]>h.habits[place*3+main])place=k;
            if(h.trinket!=0 && (challenge==0 || (challenge==1 && h.bites==1))){
                main=(h.trinket-1)%3;place=(h.trinket-1)/3;
            }
            h.trinket=0;
            int mark=(h.rescues>h.previousRescues?1:0)+(h.habits[place*3+main]*3>=h.bites*2?2:0);
            if(friend.Age<6)friend.Remember(place,main,mark);
            h.previousRescues=h.rescues;
            System.Array.Clear(h.habits,0,9);
            int bonus=challenge==0?24:13;
            if(main==0){
                friend.lift=Min(100,friend.lift+bonus);friend.fin=(byte)Min(255,friend.fin+59);
            }else if(main==1){
                friend.shell=Min(100,friend.shell+bonus);friend.width=(byte)Min(255,friend.width+35);
            }else{
                friend.pulse=Min(100,friend.pulse+bonus);friend.tail=(byte)Min(255,friend.tail+52);
            }
            friend.memory|=1<<((main+challenge)%6);
            friend.Focus(main==1?1:2,challenge%3,(main+challenge)%4);
            friend.Express();reaction=9+main;afterGlow=3;echoTime=1.52f;
            if(challenge==1 || challenge==4)
                friend.gifts|=main==0?1:main==1?16:4;
            h.bites=0;h.sky=h.ground=h.chase=h.work=0;
            challenge++;round=challenge;completed=challenge>=HatchRounds;
            if(completed){firstDuel=true;displayHeading=180;exhibit=0;}
            ClearTrail();h.surge=false;radiance=0;
            h.weather=challenge==3?3:1+(h.weather+rng.Next(2))%3;
            practiceWindow=0;copying=false;leadStar=-1;interest=0;
            h.nextVisit=challenge==3?90:0;h.visitor=0;ResetVisitors();
            h.visit++;pupil=mannequin=null;
            Stats(friend);SaveLab(Chapter.Hub);AnnounceBody();PopMolt();
            // Only describe traits that are visible on this very individual.
            if(challenge==2){
                var plan=new LifePlan(friend);
                Notice(plan.graft>0?99+plan.graft:109,3.6f);
            }
            Layout(lastGarden);Play(6);
        }
        void Decorate(bool feeding){
            for(int i=0;i<garden.childCount;i++){
                var item=garden.GetChild(i);
                if(item!=cub && item!=warm)Show(item,feeding);
            }
        }
        TideDuel.Swimmer mannequin;
        void Showcase(float t){
            Show(beast,false);Show(spines[0],false);Show(morphs[0],false);Show(halos[0],false);
            if(beacon.gameObject.activeSelf || pearls[0].gameObject.activeSelf)Decorate(false);
            var g=Step==Chapter.Match?enemy:friend;
            if(mannequin==null || mannequin.gene!=g)mannequin=new TideDuel.Swimmer(g,0);
            garden.localPosition=new V(0,eyeY-.206f,1.68f);
            var save=petPos;float facing=yawPet,pace=runSpeed;
            petPos=V.zero;runSpeed=0;yawPet=159+19*Sin(t*.92f);
            PoseCub(mannequin,t,0);
            cub.localScale=V.one*(.60f+.017f*Sin(t*3));
            petPos=save;yawPet=facing;runSpeed=pace;
            dais.localPosition=new V(0,eyeY-.21f,1.68f);
            dais.localScale=V.one*.5f;
            if(Step==Chapter.Match && OwnPet){
                Show(journal,true);journal.localPosition=new V(0,eyeY+.44f,1);
                int winner=48+Chronicle.Prize(enemy);
                if(!wordsInBook[winner].gameObject.activeSelf || wordsInBook[winner].localPosition!=V.zero){
                    foreach(var word in wordsInBook)if(word)Show(word,false);
                    foreach(var digit in counters)Show(digit,false);
                    Show(wordsInBook[winner],true);
                    wordsInBook[winner].localPosition=V.zero;wordsInBook[winner].localScale=V.one*.81f;
                }
            }
            if(Step==Chapter.Result){
                title.localPosition=new V(0,eyeY+.69f,1.94f);
                Homecoming(t);StealCard(t);
            }
        }
        // Project the last posed face onto each seed's depth in garden space.
        // Include the rotating pad's half-diagonal, not just the glowing core.
        // A shallow overlap can still occlude the curved brow from either eye.
        static V BendStar(V p,int index,V eye,V face){
            var sight=face-eye;
            float depth=p.z-eye.z;
            if(sight.z<=.18f || depth<=.07f || p.z-face.z>=.14f)return p;
            float ratio=depth/sight.z;
            V centre=eye+sight*ratio;
            float halfWidth=.098f+.088f*ratio;
            float halfHeight=.087f+.063f*ratio;
            float dx=p.x-centre.x,dy=p.y-centre.y;
            float blend=(1-E(p.z-face.z,.049f,.14f))*(1-E(Abs(dy),halfHeight*.58f,halfHeight*1.18f));
            if(blend<=0 || Abs(dx)>=halfWidth*1.35f)return p;
            if(index==2){
                // The high fruit crosses both sides. A fixed upper arc lets
                // it cross the midline without flipping from cheek to cheek.
                float u=Clamp(dx/(halfWidth*1.35f),-1,1);
                float arch=1-E(Abs(u),.12f,.87f);
                p.x+=blend*.32f*halfWidth*Sin(PI*u);
                p.y+=blend*arch*Max(0,halfHeight-dy);
            }else{
                // The other four seeds drift in from their own side.
                float side=index<2?-1:1;
                float edge=1-E(Abs(dx),halfWidth,halfWidth*1.35f);
                p.x+=side*blend*edge*Max(0,halfWidth-side*dx);
            }
            return p;
        }
        void GardenFrame(float t){

            Show(garden,true);Show(beast,false);Show(spines[0],false);Show(morphs[0],false);Show(halos[0],false);
            Show(dais,false);Show(lesson,false);Show(profile,false);Show(title,false);

            float dt=lastGarden<0?0:Clamp(t-lastGarden,0,.1f);lastGarden=t;
            // Mature/kept fish skip the growth loop, but its final reaction must
            // still finish before autonomous life can start.
            if(completed){
                afterGlow=Max(0,afterGlow-dt);echoTime=Max(0,echoTime-dt);
                nextMeal=Max(0,nextMeal-dt);
            }
            if(FieldFrame(dt))return;
            eraNote-=dt;dishTime-=dt;
            if(completed){DisplayPet(dt);return;}
            var h=habitat;h.time+=dt;float now=h.time;
            radiance-=dt;trailTime-=dt;
            if(trail>=0 && (trailTime<=0 || picked[trail]>0 || h.visitor!=0))ClearTrail();
            interest-=dt;afterGlow-=dt;nextMeal-=dt;echoTime-=dt;joy-=dt;
            if(travel>.26f){petition=.56f;travel=0;}petition-=dt;
            var nearest=10f;int prey=-1;
            float wind=!completed && h.weather==1?Sin(now*1.64f)*.14f:0;
            reeds.localRotation=Quaternion.Euler(0,0,-wind*29);
            TryImitation(dt);
            if(leadStar>=0){
                pursueTime-=dt;
                if(pursueTime<=0 || picked[leadStar]>0){leadStar=-1;copying=false;interest=0;}
                else{pointerGoal=food[leadStar];interest=2.25f;}
            }
            lightPos=V.Lerp(lightPos,pointerGoal,1-Exp(-dt*16));
            Show(beacon,!completed);
            beacon.localPosition=lightPos+V.back*.117f;
            beacon.localRotation=Quaternion.Euler(0,0,-100*now);
            // A pending press (including a menu key) must not change paths.
            // Only an actual pursuit, guide motion or trail takes control.
            bool idle=leadStar<0 && interest<=0 && trail<0 &&
                cubSockets.display.young && cub.gameObject.activeInHierarchy;
            V eye=default,face=default;
            if(idle){
                eye=garden.InverseTransformPoint(GroundPose(lastPose,out _)?lastPose.position:
                    transform.TransformPoint(V.up*eyeY));
                face=garden.InverseTransformPoint(cubSockets.display.FryFace);
            }
            for(int j=0;j<fruit.Length;j++){
                if(completed){Show(fruit[j],false);continue;}
                float phase=.41f*now+j*2.4f;
                float x=(j-2)*.164f+.071f*Sin(phase)+wind*.38f;
                float y=.082f+.143f*(j%3)+.042f*Sin(phase*2)+
                    (h.weather==2?.058f*Sin(now+j):0);
                V p=new V(x,y,.046f*Cos(phase));
                if(idle)p=BendStar(p,j,eye,face);
                if(picked[j]>0){
                    picked[j]-=dt;Scale(fruit[j],0);food[j]=p;continue;
                }
                if(food[j].sqrMagnitude<.0001f)food[j]=p;
                float r=V.Distance(p,lightPos);
                float pull=leadStar>=0?0:interest>0?1-SmoothStep(0,1,InverseLerp(.09f,.255f,r)):0;
                food[j]=V.Lerp(food[j],V.Lerp(p,lightPos,pull*.8f),1-Exp(-dt*6));
                fruit[j].localPosition=food[j];
                fruit[j].localRotation=Quaternion.Euler(0,0,83*now+j*101);
                Scale(fruit[j],(trail==j?1.74f+.21f*Sin(now*9):leadStar==j?1.48f:.97f)+.28f*pull+.095f*Sin(phase*5));
                float d=V.Distance(food[j],lightPos);
                if(d<nearest){nearest=d;prey=j;}
            }
            if(leadStar>=0)prey=leadStar;
            bool led=leadStar>=0 || (interest>0 && prey>=0 && nearest<.166f);
            V target=led?food[prey]:interest>0?lightPos:new V(.21f*Sin(now*.81f),.115f,.074f*Cos(now*.88f));
            if(h.visitor==2 && h.sidestep!=0 && interest<=0)target.x=.317f*Sign(h.sidestep);
            if(completed)target=V.zero;
            if(h.weather==3 && interest>0)target.x+=Sin(now*6)*.04f;
            float glide=Max(.12f,.315f+friend.lift*.002f-friend.shell*.00084f);
            if(leadStar>=0)glide=Max(.48f,glide);
            float prev=petPos.x;
            petPos.x=Clamp(MoveTowards(prev,target.x,dt*glide)+wind*dt*(1-.007f*friend.shell),-.39f,.39f);
            runSpeed=dt>0?Abs(petPos.x-prev)/dt:0;
            float dx=target.x-petPos.x;
            float altitude=target.y-.116f;
            if(jump<=0 && altitude>.067f && interest>0 && Abs(dx)<.159f)jump=1;
            jump=Max(0,jump-dt*(h.weather==2?.99f:1.58f));
            float peak=Clamp(altitude+.03f,.11f,.246f+.00047f*friend.lift);
            petPos.y=peak*Sin(PI*jump);
            petPos.z=MoveTowards(petPos.z,led?target.z:.083f*Sin(now*.94f),dt*.27f);
            float desired=180-Clamp(dx*326,-68,68);
            if(interest<=0)desired=180+16*Sin(now*1.72f);
            if(completed){
                desired=displayHeading;exhibit=MoveTowards(exhibit,1,dt*1.7f);
                runSpeed=Max(runSpeed,Clamp01(Abs(DeltaAngle(yawPet,desired))*.012f)*.21f);
            }
            yawPet=MoveTowardsAngle(yawPet,desired,dt*196);
            if(!completed && (interest>0 || practiceWindow>0)){
                // Time practising dominates rapid taps. Let the player watch without stalling.
                h.work+=dt*(practiceWindow>0?.94f:led?.92f:.51f);
                if(led && nextMeal<=0 && Abs(dx)<.102f && Abs(petPos.y+.116f-target.y)<.095f){
                    picked[prey]=4.7f;Scale(fruit[prey],0);
                    bool combo=joy>-.96f && which!=prey;
                    chain=combo?chain+1:1;which=prey;joy=.74f;
                    nextMeal=1.12f;
                    // Let actual low pursuit win over the last instant of a bobbing fruit.
                    int mode=lightPos.y>.254f && petPos.y>.038f?0:lightPos.y<.158f && petPos.y<.064f?1:2;
                    if(mode==2 && petition>0 && lightPos.y>=.158f && lightPos.y<=.254f)h.chase+=.42f;
                    ThreadStar(prey,!copying);
                    if(!copying){taught=mode;practiceWindow=13.2f;thinkTime=3.15f;}
                    if(leadStar==prey){
                        copying=false;
                        leadStar=-1;interest=0;
#if DEVELOPMENT_BUILD
                        Debug.Log($"[Hunt] caught seed {prey} habit {mode} at {h.time:F2}");
#endif
                    }
                    FeedVisitor(mode);LearnFromHunt(mode);
                    h.work+=combo?.19f:.083f;
                    Signal(mode==0?9:mode==1?8:10,chain>=3?.66f:.53f);
                }
                if(h.work>=Stages[challenge] && h.bites>=2 && jump<=0 && h.visitor==0)Molt();
            }
            VisitorStep(dt);
            if(h.visitor!=0)ClearTrail();
            float fraction=completed?1:Min(.99f,h.work/Stages[challenge]);
            for(int j=0;j<pearls.Length;j++){
                pearls[j].localPosition=new V((j-2.5f)*.047f,.017f,-.332f+.003f*Pow(j-2.5f,2));
                Scale(pearls[j],j<challenge?1:j==challenge?.65f+fraction+.2f*Sin(6*now):.26f);
            }
            if(trail>=0 || radiance>0)DrawTrail(now);
            else for(int j=0;j<motes.Length;j++){
                float a=j*2.4f+now*(.5f+.11f*(j%3));float life=Repeat(now*.42f+j*.618f,1);
                V swirl=new V(.432f*Cos(a),life*.35f,Sin(a)*.22f);
                V gust=new V((life-.5f)*.94f,.058f+.014f*j,.08f*Sin(a));
                V glint=petPos+new V(.16f*Cos(a),.056f+.145f*life,.16f*Sin(a));
                motes[j].localPosition=V.Lerp(h.weather==1?gust:swirl,glint,Clamp01(Max(joy*1.5f,echoTime)));
                Scale(motes[j],Sin(PI*life)*(h.weather==1?1.1f:.62f));
            }
            if(pupil==null || pupil.gene!=friend)pupil=new TideDuel.Swimmer(friend,0);
            float glow=Max(0,echoTime);
            bloomRing.localPosition=petPos+V.up*.107f;
            bloomRing.localRotation=Quaternion.Euler(40,now*112,now*64);
            Scale(bloomRing,glow>0?.25f*Sin(PI*glow/1.52f):0);
            PoseCub(pupil,now,dt);
            if(completed)cub.localScale*=1+.22f*SmoothStep(0,1,exhibit);
        }
        void PoseCub(TideDuel.Swimmer u,float t,float dt){
            var a=u.anatomy;
            float speed=Clamp01(runSpeed*3.2f);stepPhase+=dt*(3+speed*12);
            breathe=.5f+.5f*Sin(t*4.4f);
            var rot=Quaternion.Euler(0,yawPet,0);a.rotation=rot;
            V f=rot*V.forward;
            u.pos=N.Zero;u.face=new N(f.x,0,f.z);a.bob=.83f*breathe;
            a.roll+=speed*dt*400;
            foreach(var p in a.parts){
                V v=p.seat;float cycle=p.index*1.52f;
                if(p.kind==Organ.Paw){
                    float gait=stepPhase+p.phase*2*PI;
                    v.z+=Sin(gait)*.092f*speed;v.y+=Max(0,Cos(gait))*.085f*speed;
                }else if(p.kind==Organ.Head){
                    v.y+=.026f*Sin(t*3+cycle)+.067f*Max(0,joy);
                    v.z+=.039f*breathe;
                    if(Step==Chapter.Hub && !roaming && interest>0)v.y+=Clamp((lightPos.y-petPos.y-.16f)*.29f,-.045f,.071f);
                }else if(p.kind==Organ.Wing){
                    v.y+=Sin(t*(jump>0?19:3))*(jump>0?.233f:.051f);
                }else if(p.kind==Organ.Tail)v.x+=.077f*Sin(t*6+cycle);
                p.position=(p.parent<0?V.zero:a.parts[p.parent].position)+rot*v;
            }
            PoseRunner(0,u,t,1,true);
            cub.localPosition=petPos;
            if(Step==Chapter.Hub && biome==1){
                float cycle=wanderTime*3.6f;
                cub.localPosition+=V.up*(.056f+.024f*Sin(cycle));
                cub.localRotation=Quaternion.Euler(-6*Cos(cycle),0,8*Sin(cycle*.53f));
            }else cub.localRotation=Quaternion.identity;
            if(Step==Chapter.Hub && !roaming && interest>0){
                var turn=Quaternion.Euler(-Clamp((lightPos.y-petPos.y-.16f)*89,-13,20),0,0);
                for(int i=0;i<a.heads;i++){
                    cubSockets.faces[i].localRotation*=turn;
                    cubSockets.eyes[i].localRotation*=turn;
                }
            }
            float size=cubSockets.display.young?.362f:.318f+.058f*Clamp01(friend.Mass/180f);
            cub.localScale=new V(1,1+.024f*breathe,1)*size;
            GrowPose();
            ReactSurprise();
            SpinCatch();
            if(!greeting && !showing && !juggling && !tasting)FollowCub();

            for(int j=0;j<a.heads;j++){
                float blink=Repeat(t+u.gene.Allele(22)+j*1.17f,3.39f+.23f*j);
                var eyes=cubSockets.eyes[j];
                if(Step==Chapter.Hub && interest<=0){
                    // Let each head settle at its own pace and glance back at the player.
                    float settle=Sin(t*1.14f+j*2.5f+u.gene.Allele(23)*6);
                    float perk=SmoothStep(0,1,Clamp01(joy*1.7f));
                    var look=Quaternion.Euler(-5-8*perk,5*settle,settle*(5+9*perk));
                    cubSockets.faces[j].localRotation*=look;
                    eyes.localRotation*=look;
                }
                var scale=eyes.localScale;scale.y*=.16f+.84f*SmoothStep(0,1,Clamp01(Abs(blink-.08f)*14));eyes.localScale=scale;
            }
            cubSockets.display.Face(u);
        }
    }
}
