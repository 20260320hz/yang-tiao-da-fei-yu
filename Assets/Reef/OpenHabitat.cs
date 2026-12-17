using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace Luma {
    public sealed partial class FirstLight {
        // Model space remains metres. Only the actor and its local targets move.
        // Never move the camera or rotate the scenery to fake a turn.
        const float FieldSize=2.68f,FieldDistance=3.13f,GroundDrop=1.12f;
        Transform wilds;
        Transform[] landscapes,water;
        readonly Transform[] oldDecor=new Transform[4];
        readonly Skipper[] wildlife=new Skipper[7];
        sealed class Skipper {
            public Transform body,left,right;
            public float angle,radius,speed,height,age,period;
        }
        readonly Transform[] bubbles=new Transform[14],shoals=new Transform[5],hares=new Transform[3];
        readonly float[] hareAngle=new float[3];
        readonly float[] hareDistance=new float[3];
        float sniff;
        int biome;
        System.Random trailRandom;
        float wanderTime,rest,heading,radius,nextLeg,goalRadius,pace,sign,flight;
        bool roaming,calling;
        float strollLeft;
        int onReturn=-1;
        V homePosition;
        void BindRange(){
            wilds=F("Wilds");BindCourier();BindGreeting();BindCircus();BindBall();BindFinds();
            landscapes=new Transform[3];water=new Transform[3];
            for(int i=0;i<landscapes.Length;i++){
                landscapes[i]=wilds.Find("Biome"+i);
                water[i]=landscapes[i].Find("Ripples");
                // The farthest performers can outgrow the old 22 m sea and 37 m sky.
                // Move only the distant painted shell. Keep nearby props and the viewer fixed.
                var skyWall=landscapes[i].Find(i==1?"BlueWater":"Sky");
                skyWall.localScale=V.one*(i==1?3.7f:2.2f);
                if(i==1)skyWall.localPosition=V.down*3.24f;
            }
            string[] names={"MoonPool","LuminousReeds","PoolVeins","TideLily"};
            for(int j=0;j<names.Length;j++)oldDecor[j]=garden.Find(names[j]);
            trailRandom=new System.Random(preview?1407:System.Environment.TickCount);
            for(int j=0;j<shoals.Length;j++)shoals[j]=landscapes[1].Find("Shoal"+j);
            for(int j=0;j<bubbles.Length;j++)bubbles[j]=landscapes[1].Find("Bubbles"+j);
            for(int j=0;j<hares.Length;j++){
                hares[j]=wilds.Find("Hare"+j);
                hareAngle[j]=j==0?-.66f:j*2.14f+Any(-.53f,.36f);
                hareDistance[j]=Any(2.35f,3.94f);
            }
            for(int j=0;j<wildlife.Length;j++){
                var body=wilds.Find("Sprite"+j);
                wildlife[j]=new Skipper{body=body,left=body.GetChild(1),right=body.GetChild(2)};
                Spawn(wildlife[j],j==0);
            }
        }
        float Any(float low,float high)=>Lerp(low,high,(float)trailRandom.NextDouble());
        void Spawn(Skipper s,bool ahead){
            s.angle=ahead?.67f:Any(-PI,PI);
            s.radius=Any(2.6f,6.3f);s.speed=Any(.16f,.45f)*(Any(0,1)<.5f?1:-1);
            s.height=Any(.46f,2.26f);s.age=0;s.period=Any(8,19);
        }
        static V SweepPoint(float angle,float distance,float y)=>new V(Sin(angle)*distance,y,Cos(angle)*distance);
        void RangeStep(float dt){
            wanderTime+=dt;
            for(int i=0;i<landscapes.Length;i++)Show(landscapes[i],biome==i);
            if(water[biome])water[biome].localRotation=Quaternion.Euler(0,2*Sin(wanderTime*.31f),0);
            for(int j=0;j<hares.Length;j++){
                var hare=hares[j];Show(hare,biome==0);
                if(biome!=0)continue;
                float phase=Repeat(wanderTime+j*1.53f,4.2f);
                float hop=phase<1.8f?Max(0,Sin(phase*PI/.6f)*Sin(phase*PI/.6f)):0;
                float d=j==0?-1:1;
                hareAngle[j]+=d*hop*.93f*dt;
                hare.localPosition=SweepPoint(hareAngle[j],hareDistance[j],hop*.186f-.012f);
                hare.localRotation=Quaternion.Euler(0,hareAngle[j]*Rad2Deg+90*d+14*Sin(wanderTime*3+j),0);
                hare.localScale=V.one*(j==0?1.15f:.85f);
            }
            if(biome==1){
                for(int i=0;i<shoals.Length;i++){
                    float sign=i%2==0?1:-1;
                    float angle=1.26f*i+sign*wanderTime*(.21f+.018f*i);
                    var fish=shoals[i];
                    // Give the giant space, keep fish elsewhere in the sea.
                    float front=showing?1f-SmoothStep(0,1,InverseLerp(.44f,1.04f,Abs(DeltaAngle(0,angle*Rad2Deg))*Deg2Rad)):0;
                    Scale(fish,1-.9999f*front*ascent);
                    fish.localPosition=SweepPoint(angle,3.72f+.77f*Sin(i+wanderTime*.36f),1.26f+.94f*Sin(8*i+wanderTime*.64f));
                    fish.localRotation=Quaternion.Euler(9*Sin(i+wanderTime),angle*Rad2Deg+sign*90+7*Cos(wanderTime*6+i),6*Sin(i+wanderTime));
                }
                for(int i=0;i<bubbles.Length;i++){
                    float phase=Repeat(i*.618f+wanderTime*(.144f+.013f*(i%4)),1);
                    var air=bubbles[i];
                    float theta=2.39996f*i+.069f*Sin(wanderTime+2*i);
                    air.localPosition=SweepPoint(theta,1.77f+(i%5)*.74f,phase*4.15f-.55f);
                    air.localRotation=Quaternion.Euler(0,theta*Rad2Deg,0);
                    Scale(air,Sin(PI*phase));
                }
            }
            for(int i=0;i<wildlife.Length;i++){
                var s=wildlife[i];
                s.age+=dt;
                if(s.age>s.period)Spawn(s,false);
                float phase=wanderTime+i*9.35f;
                s.angle+=s.speed*dt;
                float alt=s.height+.24f*Sin(phase*1.73f);
                if(biome==1){Show(s.body,false);continue;}
                if(biome==2)alt+=.53f*Sin(phase);
                s.body.localPosition=SweepPoint(s.angle,s.radius+.52f*Cos(phase*.8f),alt);
                s.body.localRotation=Quaternion.Euler(-14*Cos(phase),s.angle*Rad2Deg+90*Sign(s.speed),12*Sin(phase));
                float flap=Sin(phase*(biome==0?14:6))*49;
                s.left.localRotation=Quaternion.Euler(0,0,-flap);
                s.right.localRotation=Quaternion.Euler(0,0,flap);
                float fade=Clamp01(Min(s.age,s.period-s.age)*1.8f);
                Scale(s.body,fade*(biome==0?.55f:1.28f));
            }
        }
        void SetBiome(int i){
            biome=i%landscapes.Length;
            RangeStep(0);Signal(10,.42f);
        }
        void ResetTrip(){
            roaming=calling=false;rest=flight=strollLeft=0;onReturn=-1;wantsGreeting=false;
        }
        void StartTrip(){
            if(greeting || roaming || tasting || Step!=Chapter.Hub || Frozen)return;
            roaming=true;calling=false;rest=0;strollLeft=0;
            homePosition=petPos;
            var from=new V(petPos.x*FieldSize,0,FieldDistance+petPos.z*FieldSize);
            heading=Atan2(from.x,from.z);radius=from.magnitude;
            sign=Any(0,1)<.5f?-1:1;
            nextLeg=sniff=0;flight=petPos.y*FieldSize;
            Decorate(false);Signal(11,.35f);
        }
        void ReturnPet(){
            if(!roaming || calling)return;
            calling=true;strollLeft=0;
            Signal(9,.48f);
        }
        // A manual expedition can last as long as the player wants. An unprompted
        // detour is short. An activity picked on the way home replaces the last.
        void CompanionAction(int key){
            if(Frozen || Step!=Chapter.Hub)return;
            if(roaming){
                onReturn=key;wantsGreeting=false;ReturnPet();return;
            }
            if(key==35)Peek();
            else if(key==37)StartBall();
            else if(key==21 || key==22){if(visitorLine<0)help=!help;}
            else Keep(key);
        }
        void FreeRun(float dt){
            if(strollLeft>0 && (strollLeft-=dt)<=0)ReturnPet();
            if(reeds.gameObject.activeSelf)Decorate(false);
            if(pupil==null || pupil.gene!=friend)pupil=new TideDuel.Swimmer(friend,0);
            nextLeg-=dt;sniff-=dt;
            if(nextLeg<=0){
                nextLeg=Any(1.32f,3.3f);
                goalRadius=Any(1.71f,3.93f);
                if(Any(0,1)<.29f)sniff=Any(.31f,.83f);
                if(Any(0,1)<.125f)sign*=-1;
                pace=Any(1.71f,2.65f);
            }
            V before=SweepPoint(heading,radius,0);
            float goal=Atan2(homePosition.x*FieldSize,FieldDistance+FieldSize*homePosition.z);
            float dock=new Vector2(homePosition.x*FieldSize,FieldDistance+FieldSize*homePosition.z).magnitude;
            if(calling){
                heading=MoveTowardsAngle(heading*Rad2Deg,goal*Rad2Deg,dt*158)*Deg2Rad;
                radius=MoveTowards(radius,dock,dt*3);
            }else if(sniff>0){
                // Briefly face the nearest visitor instead of pacing in a circle.
                V towards=V.zero;float best=float.MaxValue;
                void Look(Transform animal){
                    var offset=animal.localPosition-before;
                    if(offset.sqrMagnitude>=best)return;
                    towards=offset;best=offset.sqrMagnitude;
                }
                if(biome==1){foreach(var fish in shoals)Look(fish);}
                else foreach(var animal in wildlife)Look(animal.body);
                if(biome==0)foreach(var animal in hares)Look(animal);
                yawPet=MoveTowardsAngle(yawPet,Atan2(towards.x,towards.z)*Rad2Deg,dt*224);
                goalRadius=Clamp((before+towards).magnitude,1.72f,3.94f);
            }else{
                heading=Repeat(heading+sign*dt*pace/Max(1.75f,radius),2*PI);
                radius=MoveTowards(radius,goalRadius,dt*.97f);
            }
            float targetHeight=biome==0?0:biome==1?.68f+.65f*Sin(wanderTime*1.17f):
                .94f+.77f*Sin(wanderTime*1.63f);
            if(biome==0 && Sin(wanderTime*2.17f)>.69f)targetHeight=.41f;
            flight=MoveTowards(flight,calling?homePosition.y*FieldSize:targetHeight,dt*2.53f);
            var path=SweepPoint(heading,radius,0);
            var velocity=(path-before)/Max(dt,.001f);
            if(velocity.sqrMagnitude>.001f)
                yawPet=MoveTowardsAngle(yawPet,Atan2(velocity.x,velocity.z)*Rad2Deg,dt*335);
            runSpeed=Clamp(velocity.magnitude*.15f,0,.52f);
            petPos=(path+V.up*flight-V.forward*FieldDistance)/FieldSize;
            PoseCub(pupil,wanderTime,dt);
            if(calling && (petPos-homePosition).sqrMagnitude<.00012f){
                petPos=homePosition;
                bool greet=wantsGreeting;
                int action=onReturn;
                ResetTrip();interest=0;leadStar=-1;copying=false;
                if(greet)BeginGreeting();
                else if(action>=0)CompanionAction(action);
                else Signal(8,.45f);
            }
        }
        // Shortest return arc, centre of the habitat always clear of the player.
        bool FieldFrame(float dt){
            wilds.localPosition=V.up*(eyeY-GroundDrop);
            garden.localPosition=new V(0,eyeY-GroundDrop,FieldDistance);
            garden.localScale=V.one*FieldSize;
            RangeStep(dt);VisitHome(dt);DirectSurprise(dt);Parade();HatchRibbons(dt);
            if(shopping){Arrange(dt);return true;}
            if(tasting){TasteFrame(dt);return true;}
            WanderFind(dt);
            if(juggling){PlayBall(dt);return true;}
            if(showing){TitanFrame(dt);return true;}
            if(greeting){GreetingFrame(dt);return true;}
            if(!roaming && !completed && interest<=0 && practiceWindow<=0 && habitat.visitor==0 &&
                visitorLine<0 && jump<=0 && trail<0 && !help && habitat.bites>0)rest+=dt;
            else rest=0;
            if(rest>17 && !tap.active){
                StartTrip();
                if(roaming)strollLeft=8;
            }
            if(roaming){FreeRun(dt);return true;}
            if(!beacon.gameObject.activeSelf && !completed)Decorate(true);
            foreach(var obj in oldDecor)if(obj)Show(obj,false);
            return false;
        }
    }
}
