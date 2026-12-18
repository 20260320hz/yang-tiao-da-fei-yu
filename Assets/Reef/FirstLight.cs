using UnityEngine;
using UnityEngine.InputSystem.EnhancedTouch;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace Luma
{
    public sealed partial class FirstLight:MonoBehaviour
    {
        public AudioClip wake;
        Transform beast,wingL,wingR,tail,eyes,left,right,gate,beam,shield,shock,seed,words,nova;
        Transform[] stars,jellies;
        Transform keeper;
        AudioSource source;
        Material sky;
        Color skyTint = Color.white;
        void OnDestroy(){ gameBall?.Dispose();gameBall=null;ReleaseLife();duel?.Dispose();if(sky)Destroy(sky); }
        float start,answered=-99,eyeY=1.52f;
        int caption=-2;
        bool begun;
        public bool preview;
        // Editor playback suppresses input. A practice build must keep live input and audio.
#if LUMA_PRACTICE
        bool Isolated=>true;
#else
        bool Isolated=>preview;
#endif
        Transform F(string path)=>transform.Find(path);
        Transform[] Group(string path)
        {
            var p=F(path);var t=new Transform[p.childCount];
            for(int i=0;i<t.Length;i++) t[i]=p.GetChild(i);
            return t;
        }
        public void Bind()
        {
            keeper=F("Keeper");
            BindVoyage();BindControls();BindDesk();
            beast=F("Aster");wingL=F("Aster/WingL");wingR=F("Aster/WingR");eyes=F("Aster/Gaze");
            tail=F("Aster/Train");left=F("Aster/RibbonL");right=F("Aster/RibbonR");
            nova=F("Nova");gate=F("Rift");BindSplash();
            beam=F("Stream");shield=F("Ward");shock=F("Front");seed=F("Seed");words=F("Dialogue");
            peekTail=seed.Find("PeekTail");
            stars=Group("Sparks");jellies=Group("Drifters");source=GetComponent<AudioSource>();
            caption=-2;BindCompanion();
        }
        void Awake(){
            Bind();
            var dome=F("Horizon").GetComponent<MeshRenderer>();
            sky=dome.material;
            Seek(0);
        }
        void OnEnable(){EnhancedTouchSupport.Enable();}
        void OnDisable(){if(fryVoice)fryVoice.Stop();EnhancedTouchSupport.Disable();}
        void StartStory()
        {
            BeginArrival();begun=true;start=Time.time;answered=-99;
            source.Stop();source.Play();
            Debug.Log("[FirstLight] Begin 360 / "+eyeY+" / melee / isolated="+Isolated);
        }
        public const float TutorialAt=10f;
        // At rest the centre is ~15 degrees below level. The caption is
        // angled toward the eyes and set slightly back, clear of the shell.
        const float EggDrop=.099f, EggReach=.368f, HintDrop=.213f, HintReach=.388f;
        float touched=-99;
        void Update()
        {
            if(preview || Suspended)return;
            var pose=TrackingPose();
            if(!begun){
                if(!OpeningReady(pose,Time.unscaledDeltaTime))return;
                StartStory();
            }
            float t=Frozen?pausedAt:Time.time-start;
            FrameStage(pose,t,Time.unscaledDeltaTime);
            if(menu==Desk.Replay)DrawReplay(Time.unscaledDeltaTime);
            Seek(t);
            GuideFrame(t);
            ReadControls(t);
        }
        static float E(float t,float a,float b)=>SmoothStep(0,1,(t-a)/(b-a));
        static float Bell(float t,float a,float b)=>Sin(PI*Clamp01((t-a)/(b-a)));
        static void Scale(Transform obj,float k)
        {
            bool on=k>.001f;
            if(obj.gameObject.activeSelf!=on)obj.gameObject.SetActive(on);
            if(on)obj.localScale=V.one*k;
        }
        void Say(int id,float opacity)
        {
            if(id!=caption){
                for(int i=0;i<words.childCount;i++)words.GetChild(i).gameObject.SetActive(i==id);
                caption=id;
            }
            if(id==4){
                words.localPosition=new V(0,eyeY-HintDrop,HintReach);
                words.localRotation=Quaternion.Euler(Atan2(HintDrop,HintReach)*Rad2Deg,0,0);
                words.localScale=V.one*.224f;
            }else if(id>=0){
                words.localPosition=new V(0,eyeY-.394f-.017f*(1-opacity),1.01f);
                words.localRotation=Quaternion.Euler(21,0,0);
                words.localScale=V.one*(.425f+.12f*opacity);
            }
        }
        public void Seek(float elapsed)
        {
            CompanionFrame(elapsed);
            if(menu==Desk.Fitting)FitFrame(preview?1f/24:Min(.1f,Time.unscaledDeltaTime));
            if(Frozen){
                if(peekTail)Show(peekTail,false);
                if(pool && pool.gameObject.activeSelf){
                    Show(swat,false);
                    foreach(var sheet in foamPuffs)Show(sheet,false);
                }
                return;
            }
            Layout(elapsed);
            if(answered>=0 && elapsed-answered>=.48f){
                Say(!arrival && elapsed-answered<1.45f?6:-1,1);
                Scale(seed,0);
                Voyage(elapsed);
                // Voyage calls RevealFry, which restores the head before this nod.
                if(arrival && Step==Chapter.Hatch && welcome!=null && welcome.rig.gameObject.activeSelf){
                    float age=elapsed-answered;
                    welcome.Expression(false,false);
                    welcome.React(11*Bell(age,.68f,1.15f)-4*Bell(age,1.15f,1.48f),5*Bell(age,.78f,1.07f),0);
                }
                return;
            }
            OpeningSound(elapsed);
            float t=elapsed;
            bool logo=t>=7.875f && t<9.48f;
            Say(logo ? 0 : t<TutorialAt ? -1 : answered<0 ? 4 : 6,1);
            if(logo){
                words.localPosition=new V(0,eyeY+.071f,1.62f);
                words.localRotation=Quaternion.identity;
                words.localScale=V.one*(.90f+.10f*E(t,7.88f,9.34f))*
                    E(t,7.875f,8.06f)*(1-E(t,9.27f,9.48f));
            }

            SplashSet(t);
            float response=Bell(t,touched,touched+.62f);
            EggLanding(t,response);
            PeekFromShell(t);
            MoteTrail(t,response);
        }

        Transform peekTail;
        void PeekFromShell(float t){
            if(!peekTail)return;
            bool below=t>=6.74f && t<7.16f;
            if(!arrival || !seed.gameObject.activeSelf || (!below && t<9.54f)){
                Show(peekTail,false);return;
            }
            // One short flick and one softer return. On landing she forgets to
            // hide the tip. Hold still after that so the teaching hand reads.
            float beat=t-(below?6.74f:9.54f);
            float outwards=E(beat,0,.106f)*(below?1-E(beat,.296f,.42f):1);
            float wag=21*Bell(beat,.025f,.145f)-14*Bell(beat,.145f,.325f);
            if(answered>=0){
                float age=t-answered;
                outwards=1-E(age,0,.075f)+E(age,.13f,.26f)*(1+.14f*Bell(age,.17f,.33f))*(1-E(age,.32f,.43f));
                wag+=26*Bell(age,.14f,.28f)-12*Bell(age,.28f,.42f);
            }
            Show(peekTail,outwards>.001f);
            if(outwards<=.001f)return;
            // The pearl has a .20 radius. The connected fluke runs along +X;
            // even at full extension its root stays well inside the pearl.
            var turn=Quaternion.Inverse(seed.localRotation)*Quaternion.Euler(0,0,126+wag);
            peekTail.localRotation=turn;
            peekTail.localPosition=turn*new V(-.021f+.133f*outwards,0,-.026f);
            peekTail.localScale=V.one*(.60f+.22f*outwards);
        }

        // CrestScore runs at 24 frames per second. Keep the original pitch. After
        // frame 174, splice into its silent bar, then let the harp (267) lead the title.
        bool scoreSpliced;
        void OpeningSound(float t){
            if(!begun || preview || answered>=0 || !source || !source.clip || source.loop || !source.isPlaying)return;
            if(t>=7.25f && t<TutorialAt && !scoreSpliced && source.clip.length>13.25f){
                source.volume=0;
                source.time=t+3.25f;
                scoreSpliced=true;
            }
            if(t>=7.09f && t<7.25f)source.volume=1-E(t,7.09f,7.25f);
            else if(t>=7.25f && t<7.88f)source.volume=E(t,7.25f,7.77f);
            else if(t>=7.88f && t<9.63f)source.volume=.91f;
            else if(t>=9.63f){
                source.volume=.91f*(1-E(t,9.63f,10f));
                if(t>=10f){source.Stop();source.volume=1;}
            }
        }

        Transform pool,bedSet,swat;
        readonly Transform[] foamPuffs=new Transform[2],minnows=new Transform[3],pearlsOfAir=new Transform[7];
        void BindSplash(){
            pool=F("FirstSplash");
            if(!pool)return; // Old scenes may still be open on the first import.
            bedSet=pool.Find("Bed");swat=pool.Find("Whack");
            for(int j=0;j<foamPuffs.Length;j++)foamPuffs[j]=pool.Find("Spray"+j);
            for(int j=0;j<minnows.Length;j++)minnows[j]=pool.Find("Shoal"+j);
            for(int j=0;j<pearlsOfAir.Length;j++)pearlsOfAir[j]=pool.Find("Bubbles"+j);
            Show(pool,false);
        }

        // Two sets, one stationary spectator. The fin covers the cut to the
        // sand; world-space tracking, horizon and camera orientation never change.
        void SplashSet(float t){
            Show(keeper,false);Show(beast,false);Show(gate,false);Show(beam,false);
            Show(shield,false);Show(shock,false);Show(nova,false);
            bool down=t>=4.34f;
            bool visible=arrival && t<7.33f && (t<3.91f || down);
            float night=1-E(t,9.38f,10.8f);
            var tint=Color.Lerp(Color.white,new Color(.003f,.007f,.022f),night);
            if(!pool && visible)tint=new Color(.22f,.65f,.86f);
            if(sky && skyTint!=tint){
                skyTint=tint;sky.SetColor("_BaseColor",tint);
            }
            for(int i=0;i<jellies.Length;i++){
                var jelly=jellies[i];Show(jelly,t>=9.48f);
                if(t<9.48f)continue;
                float a=1.12f+i*.82f+t*.041f;
                jelly.localPosition=new V(Sin(a)*(6.2f+.7f*(i%3)),eyeY+.88f+1.53f*Sin(.63f*t+i*2),Cos(a)*7.2f);
                jelly.localRotation=Quaternion.Euler(6,0,Sin(t+i)*13);
                jelly.localScale=new V(1,1+.22f*Sin(2*t+i),1)*((.78f+.18f*(i%4))*(1-night));
            }
            if(welcome!=null){
                Show(welcome.rig,visible && t<7.02f);
                if(visible && t<7.02f)FishCharge(t,down);
                else welcome.Expression(false,false);
            }
            if(!pool)return;
            Show(pool,visible);
            if(!visible)return;
            pool.localPosition=V.up*eyeY;
            // Lagoon sand is modelled at -0.81 m; after the cut it is 33 cm
            // below the viewer. No interpolated floor motion during either shot.
            bedSet.localPosition=V.up*(down?.48f:-.52f);
            for(int i=0;i<minnows.Length;i++){
                var group=minnows[i];
                float s=i==1?-1:1,a=(i-1)*1.45f+.46f*s*t;
                group.localPosition=new V(4*Sin(a),.56f+.45f*Sin(t+i*3),4*Cos(a));
                group.localRotation=Quaternion.Euler(7*Sin(3*t),90*s+a*Rad2Deg,6*Sin(t*4+i));
            }
            for(int i=0;i<pearlsOfAir.Length;i++){
                var air=pearlsOfAir[i];
                float s=i%2==0?1:-1,f=Repeat(.384f*i+.51f*t,1);
                air.localPosition=new V(s*(.39f+.219f*i+.09f*Sin(i+t*5)),f*2.34f-(down?.25f:1.2f),1.12f+.29f*i);
                air.localRotation=Quaternion.Euler(0,s*18,0);
                air.localScale=V.one*Sin(f*PI);
            }
            for(int i=0;i<foamPuffs.Length;i++){
                var spray=foamPuffs[i];
                float from=down?4.32f+.18f*i:2.33f+.53f*i;
                float p=E(t,from,from+(down?1f:.94f));
                float r=down?.42f+.98f*p:.33f+1.54f*p;
                Show(spray,p>.001f && p<.999f);
                spray.localPosition=new V((i==0?-.16f:.13f)*(1-p),-.07f,down?1.28f:2.21f-1.42f*p);
                spray.localRotation=Quaternion.Euler(0,0,81*i+29*p);
                spray.localScale=V.one*r;
            }
            if(!down){
                float swing=E(t,3.28f,3.84f);
                Scale(swat,(.11f+2.05f*swing*swing)*E(t,3.26f,3.46f));
                swat.localRotation=Quaternion.Euler(-4,6,-62+95*swing);
                swat.localPosition=new V(.72f-.71f*swing,-.52f+.64f*swing,1.15f-.51f*swing);
            }else Show(swat,false);
        }

        void FishCharge(float t,bool down){
            var fish=welcome.rig;
            if(!down){
                float chase=E(t,0,1.58f),rush=E(t,1.87f,3.17f),spin=E(t,3.18f,3.78f);
                float bounce=Bell(t,.46f,1.66f),leap=Bell(t,2.12f,3.12f);
                float yaw=-35*(1-chase)+16*chase-16*rush+157*spin;
                float roll=-22*bounce+13*leap+29*spin;
                float size=.84f-.06f*rush;
                var anchor=new V(-2.41f+2.98f*chase-.57f*rush+.42f*spin,
                    eyeY-.19f+.38f*bounce+.26f*leap+.08f*rush+.18f*spin,
                    6.14f-3.58f*chase-1.53f*rush+.51f*spin);
                fish.localRotation=Quaternion.Euler(6*bounce-18*leap+3*rush,yaw,roll);
                Scale(fish,size);
                fish.localPosition=anchor-fish.localRotation*(V.up*(1.08f*size));
                welcome.Animate(t,1-rush+.82f*spin,Bell(t,1.27f,2.32f),leap,spin,0);
                welcome.React(6*leap,-4*rush,Clamp01(rush+leap));
                // She enjoys the jump, then realises how close she is.
                welcome.Expression(false,t>=2.55f && t<2.87f);
                return;
            }
            // She hurries over and bends at the hips to look down at the viewer.
            // Alternate the head tilt as though checking for a response.
            float kneel=E(t,4.46f,5.42f);
            float worry=Bell(t,4.72f,5.48f)-Bell(t,5.52f,6.3f);
            float recoil=Bell(t,6.04f,6.53f);
            float curl=E(t,6.44f,6.99f);
            float height=.505f*(1-curl);
            fish.localRotation=Quaternion.Euler(-6-25*kneel+15*recoil,17*(1-kneel)+148*curl,5*worry);
            Scale(fish,height);
            fish.localPosition=V.Lerp(new V(.47f*(1-kneel)+.047f*worry,
                eyeY-.246f+.06f*Bell(t,4.39f,4.97f),2.6f-1.14f*kneel+.13f*recoil),
                new V(0,eyeY-.03f,1.56f),curl);
            welcome.Animate(t,1-kneel,.27f*recoil,0,recoil,0);
            // Two little checks for a response, then a sheepish grin.
            float relief=Bell(t,5.87f,6.40f);
            welcome.React(10*worry-6*relief,5*Sin(t*9)*kneel-4*relief,.48f*kneel+.42f*recoil);
            welcome.Expression(Abs(t-5.35f)<.064f || Abs(t-5.62f)<.058f,t>=5.96f && t<6.32f);
        }

        void EggLanding(float t,float response){
            if(arrival && t>=6.55f && t<7.38f){
                float wrap=E(t,6.55f,6.98f),fade=E(t,7.07f,7.32f);
                seed.localPosition=new V(0,eyeY-.03f,1.56f);
                seed.localRotation=Quaternion.Euler(0,180*wrap,0);
                Scale(seed,wrap*(1-fade)*.74f);
                return;
            }
            float flight=E(t,9.21f,TutorialAt);
            float hatch=E(t,8.75f,9.62f);
            float beat=Pow(Max(0,Sin((t-TutorialAt)*3.49f)),12);
            // Ease in inverse depth for a constant apparent speed in the last metre.
            float z=1/Lerp(1/3.12f,1/EggReach,flight);
            seed.localPosition=new V(0,eyeY-Lerp(.76f,EggDrop,flight)+.006f*Sin(t*2),z-.029f*response);
            seed.localRotation=Quaternion.Euler(0,17*Sin(1.65f*t)+160*(1-flight),Sin(t)*6);
            Scale(seed,hatch*(1-.35f*flight)*(.55f+.033f*beat+.08f*response)*(1-E(t,answered+.18f,answered+.48f)*(answered<0?0:1)));
        }

        void MoteTrail(float t,float response){
            float rush=E(t,2.31f,3.8f);
            float burst=Bell(t,2.32f,3.77f);
            float spiral=Bell(t,6.32f,7.29f);
            for(int i=0;i<stars.Length;i++){
                float k=i*.618034f,f=Repeat(k,1),a=k*PI*2+t*1.18f;
                float r=.42f+(.59f+f)*rush;
                V p=new V(r*Cos(a),eyeY+r*.76f*Sin(a),2.9f-rush*(1.3f+.72f*f));
                if(t>6){
                    float distance=.58f*(1-E(t,6.32f+f*.12f,7.21f));
                    p=new V(distance*Cos(a),eyeY-.03f+distance*Sin(a),1.56f+.09f*Sin(a*3));
                }
                if(t>=7.3f)p=seed.localPosition+new V(.28f*Cos(a+t),.23f*Sin(a+t),.18f*Sin(a*3+t));
                stars[i].localPosition=p;
                stars[i].localRotation=Quaternion.Euler(0,0,a*Rad2Deg-90);
                Scale(stars[i],(arrival?.97f*burst+.38f*spiral:0)+response*.54f);
            }
        }
    }
}
