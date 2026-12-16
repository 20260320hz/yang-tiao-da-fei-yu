using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace Luma {
    public sealed partial class FirstLight {
        enum Volley { Ready, Serve, Wait, Return, Dance }
        SunPhysics gameBall;
        Volley leg;
        bool juggling=>gameBall!=null;
        Transform pocket,streak,train;
        readonly Transform[] sparks=new Transform[8],moons=new Transform[3];
        readonly V[] track=new V[8];
        int streakCount,returns,suns;
        V returningTo,restingAt,launchGate,oldPlace;
        float starAge,blip,oldFacing,oldRunning,palmLife,traced,stepAside;
        int RallyHint=>returns>=9?83:leg==Volley.Dance?85:leg==Volley.Return?88:returns%3==0?87:returns%3==1?81:82;
        void BindBall(){
            pocket=wilds.Find("PocketSun");streak=wilds.Find("FireTrail");train=wilds.Find("ThirdWheel");
            for(int i=0;i<sparks.Length;i++)sparks[i]=streak.GetChild(i);
            for(int i=0;i<moons.Length;i++)moons[i]=train.GetChild(i);
        }
        void StartBall(){
            if(Frozen || Step!=Chapter.Hub || showing || roaming || juggling || friend==null)return;
            if(greeting)ClearGreeting();
            if(pupil==null || pupil.gene!=friend)pupil=new TideDuel.Swimmer(friend,0);
            oldPlace=petPos;oldFacing=yawPet;oldRunning=runSpeed;
            leg=Volley.Ready;returns=streakCount=0;starAge=traced=palmLife=stepAside=0;
            help=false;rest=0;blip=-2;
            gameBall=new SunPhysics();
            launchGate=new V(0,.79f,2.48f);gameBall.Place(launchGate);
            Decorate(false);Show(nuzzle,false);Show(train,false);
            Signal(14,.53f);
        }
        void EndBall(){
            if(!juggling)return;
            Show(pocket,false);Show(streak,false);Show(circus,false);Show(encore,false);
            gameBall.Dispose();gameBall=null;
            petPos=oldPlace;yawPet=oldFacing;runSpeed=oldRunning;lastGarden=-1;rest=0;
            if(suns>0)Notice(suns==3?83:85);
        }
        void HandBall(bool a,V left,bool b,V right){
            if(!juggling || Frozen)return;
            // Use both hands independently, even if the left hand was feeding.
            V origin=V.up*(eyeY-GroundDrop);
            palmLife=.16f;gameBall.Track(a,left-origin,b,right-origin);
        }
        bool Redirect(Transform hit){
            if(hit!=pocket || !juggling || Frozen || Step!=Chapter.Hub || !pocket.gameObject.activeInHierarchy)return false;
            if(leg==Volley.Serve || leg==Volley.Wait)SendBack();
            return true;
        }
        void SendBack(){
            if(leg!=Volley.Serve && leg!=Volley.Wait)return;
            float mood=pupil.plan.Gene(151+returns%13);
            float side=returns%2==0?1:-1;
            stepAside=side*Lerp(.34f,.86f,mood);
            returningTo=new V(stepAside,.71f+.244f*mood,2.62f);
            // The companion runs under the arc. The hand actually has to reach
            // the sun, while a remote pinch can volley without arm movement.
            gameBall.Send(returningTo,.81f-.072f*(returns%3),3.86f);
            leg=Volley.Return;starAge=0;blip=.73f;
            Signal(9+returns%3,.64f);
        }
        void ServeSun(){
            float spin=pupil.plan.Gene(123+returns%17);
            restingAt=new V((spin-.5f)*.392f,.933f+.083f*Sin(returns*1.36f),.614f);
            float delay=.995f-.063f*(returns%3);
            gameBall.Place(launchGate);
            gameBall.Send(restingAt,delay,3.16f+.34f*spin);
            leg=Volley.Serve;starAge=0;
            Signal(8,.48f);
        }
        void ScoreCatch(){
            ++returns;starAge=0;blip=.82f;
            bool feast=returns%3==0;
            if(feast)suns=Min(3,suns+1);
            launchGate=gameBall.Point;
            leg=feast?Volley.Dance:Volley.Ready;
            Signal(feast?16:14,feast?.88f:.59f);
        }
        void PlayBall(float dt){
            starAge+=dt;blip-=dt;palmLife-=dt;
            if(palmLife<0)gameBall.Track(false,V.zero,false,V.zero);
            bool volley=leg==Volley.Return;
            bool inbound=leg==Volley.Serve;
            var seat=new V(stepAside,biome==1?.123f:0,2.91f);
            V goal=(seat-V.forward*FieldDistance)/FieldSize;
            V delta=goal-petPos;
            runSpeed=Clamp(delta.magnitude*2,0,.53f);
            petPos=V.MoveTowards(petPos,goal,dt*(volley?1.60f:1.07f));
            float tilt=Clamp(delta.x*142,-36,36);
            yawPet=MoveTowardsAngle(yawPet,180+stepAside*17-tilt,dt*261);
            float reach=volley?SmoothStep(0,1,starAge/.58f):
                leg==Volley.Ready || leg==Volley.Dance?1-SmoothStep(0,1,starAge/.33f):0;
            if(returns==0 && !volley)reach=0;
            float cheer=leg==Volley.Dance?Sin(Clamp01(starAge/1.34f)*PI):0;
            float swat=Sin(Clamp01(blip/.73f)*PI);
            PoseCub(pupil,wanderTime,dt);Show(nuzzle,false);
            cub.localPosition+=V.up*((.10f*reach+.31f*cheer+.082f*swat)/FieldSize);
            cub.localRotation=Quaternion.Euler(-reach*12+7*swat,0,
                Sin(starAge*10)*12*cheer+swat*9*Sign(stepAside));
            V nose=V.forward*FieldDistance+petPos*FieldSize+new V(0,.57f,-.29f);
            nose.y=Lerp(nose.y,returningTo.y,reach);
            if(leg==Volley.Wait)gameBall.Place(restingAt+V.up*(.022f*Sin(starAge*3)));
            bool touched=gameBall.Advance(dt,volley || inbound,volley,nose);
            if(volley){
                if(touched)ScoreCatch();
                else if(starAge>1.07f){
                    // If the pet got there late, serve again. No point for a miss.
                    launchGate=nose;leg=Volley.Ready;starAge=0;
                }
            }else if(inbound || leg==Volley.Wait){
                if(touched && gameBall.Point.z<1.18f)SendBack();
                else if(inbound && gameBall.Point.z<=restingAt.z){
                    gameBall.Place(restingAt);leg=Volley.Wait;starAge=0;
                }
            }else{
                bool dance=leg==Volley.Dance;
                launchGate=V.Lerp(launchGate,nose+V.up*(.29f+.41f*cheer),1-Exp(-12*dt));
                gameBall.Place(launchGate);
                if(starAge>(dance?2.28f:returns==0?.87f:.49f))ServeSun();
            }
            Show(circus,leg==Volley.Dance);
            if(leg==Volley.Dance)OrbitBurst(nose+new V(0,.22f,.47f),1.23f,starAge,pupil.plan);
            Show(pocket,true);
            pocket.localPosition=gameBall.Point;
            float bulge=1+.26f*swat+1.35f*cheer;
            pocket.localScale=V.one*bulge;
            pocket.localRotation=Quaternion.Euler(7,stepAside*11,Sin(wanderTime*4.2f)*11);
            pocket.GetChild(0).localRotation=Quaternion.Euler(0,0,starAge*62);
            Show(pocket.GetChild(1),returns>=2);
            var halo=pocket.GetChild(2);
            halo.localRotation=Quaternion.Euler(0,0,wanderTime*155);
            Show(halo,leg==Volley.Serve || leg==Volley.Wait);
            Show(streak,inbound || volley);
            if(inbound || volley){
                traced+=dt;
                if(traced>=.038f){
                    traced=0;
                    for(int j=track.Length-1;j>0;j--)track[j]=track[j-1];
                    track[0]=gameBall.Point;
                    streakCount=Min(streakCount+1,track.Length);
                }
                for(int j=0;j<sparks.Length;j++){
                    var spark=sparks[j];
                    bool show=j<streakCount && j>=1;
                    Show(spark,show);if(!show)continue;
                    spark.localPosition=track[j];spark.localRotation=Quaternion.Euler(0,0,66*j+wanderTime*110);
                    spark.localScale=V.one*(1-j*.094f);
                }
            }else streakCount=0;
        }
        // Earned in the current garden only. These companions never change
        // an opponent's collision volume, stats, or the 63-byte snapshot.
        void Parade(){
            bool show=suns>0 && Step==Chapter.Hub && !Frozen && !juggling && !showing && !greeting;
            Show(train,show);if(!show)return;
            V p=V.forward*FieldDistance+petPos*FieldSize;
            for(int j=0;j<moons.Length;j++){
                var m=moons[j];Show(m,j<suns);
                if(j>=suns)continue;
                float time=wanderTime-j*.52f;
                float yaw=time*.86f;
                m.localPosition=p+new V(.70f*Cos(yaw),.79f+.122f*Sin(time*4),.59f*Sin(yaw));
                var to=m.localPosition-V.up*GroundDrop;
                m.localRotation=Quaternion.LookRotation(to,V.up)*Quaternion.Euler(0,0,12*Sin(time*2));
                m.localScale=V.one*(1-j*.17f);
                m.GetChild(0).localRotation=Quaternion.Euler(0,0,time*55);
            }
        }
    }
}
