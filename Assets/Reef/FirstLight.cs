using UnityEngine;
using UnityEngine.InputSystem.EnhancedTouch;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace Luma
{
    public sealed partial class FirstLight:MonoBehaviour
    {
        public AudioClip wake;
        Transform beast,wingL,wingR,tail,eyes,left,right,gate,eye,fault,beam,shield,shock,seed,words,nova;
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
            nova=F("Nova");gate=F("Rift");eye=F("Rift/Eye");fault=F("Rift/Fault");
            beam=F("Stream");shield=F("Ward");shock=F("Front");seed=F("Seed");words=F("Dialogue");
            stars=Group("Sparks");jellies=Group("Drifters");source=GetComponent<AudioSource>();
            caption=-2;
        }
        void Awake(){
            Bind();
            var dome=F("Horizon").GetComponent<MeshRenderer>();
            sky=dome.material;
            Seek(0);
        }
        void OnEnable(){EnhancedTouchSupport.Enable();}
        void OnDisable()=>EnhancedTouchSupport.Disable();
        void StartStory()
        {
            BeginArrival();begun=true;start=Time.time;answered=-99;
            source.Stop();source.Play();
            Debug.Log("[FirstLight] Begin 360 / "+eyeY+" / melee / isolated="+Isolated);
        }
        public const float TutorialAt=10f;
        // At rest the centre is ~15 degrees below level. The caption is
        // angled toward the eyes and set slightly back, clear of the shell.
        const float EggDrop=.156f, EggReach=.572f, HintDrop=.335f, HintReach=.61f;
        float touched=-99;
        void Update()
        {
            if(preview)return;
            var pose=Head();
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
                words.localScale=V.one*.35f;
            }else if(id>=0){
                words.localPosition=new V(0,eyeY-.394f-.017f*(1-opacity),1.01f);
                words.localRotation=Quaternion.Euler(21,0,0);
                words.localScale=V.one*(.425f+.12f*opacity);
            }
        }
        public void Seek(float elapsed)
        {
            if(menu==Desk.Fitting)FitFrame(preview?1f/24:Min(.1f,Time.unscaledDeltaTime));
            if(Frozen)return;
            Layout(elapsed);
            if(answered>=0 && elapsed-answered>=.48f){
                Say(!arrival && elapsed-answered<1.45f?6:-1,1);
                Scale(seed,0);
                Voyage(elapsed);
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

            // Everything moves in stage space. The player keeps their own camera, including pitch.
            float day=E(t,.06f,1.56f);
            float eclipse=E(t,3.71f,4.43f)*(1-E(t,6.08f,6.70f));
            float night=E(t,6.54f,7.29f)*(1-E(t,9.38f,10.8f));
            Color tint=Color.Lerp(new Color(.026f,.05f,.135f),Color.white,day);
            tint=Color.Lerp(tint,new Color(.73f,.085f,.22f),eclipse);
            tint=Color.Lerp(tint,new Color(.009f,.018f,.06f),night);
            if(sky && skyTint!=tint){
                skyTint=tint;sky.SetColor("_BaseColor",tint);
            }
            for(int i=0;i<jellies.Length;i++){
                float a=1.12f+i*.82f+t*.041f;
                Transform jelly=jellies[i];
                jelly.localPosition=new V(Sin(a)*(6.2f+.7f*(i%3)),eyeY+.88f+1.53f*Sin(.63f*t+i*2),Cos(a)*7.2f);
                jelly.localRotation=Quaternion.Euler(6,0,Sin(t+i)*13);
                jelly.localScale=new V(1,1+.22f*Sin(2*t+i),1)*((.78f+.18f*(i%4))*(1-night));
            }
            FirstRescue(t);
            Breach(t);
            float response=Bell(t,touched,touched+.62f);
            EggLanding(t,response);
            MoteTrail(t,response);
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

        // The same little fish returns after the shell opens. Keep the viewer
        // still: the moving anchor is just below her eyes, never the camera.
        void FirstRescue(float t){
            Show(keeper,false);
            Show(beast,false);
            if(welcome==null)return;
            var fish=welcome.rig;
            if(!arrival || t<.32f || t>=6.99f){Show(fish,false);return;}

            float enter=E(t,.32f,1.57f);
            float bound=Bell(t,.42f,1.57f),dart=E(t,1.57f,2.39f);
            float hop=Bell(t,1.57f,2.39f),meet=E(t,2.35f,2.99f);
            float hello=Bell(t,2.54f,3.71f);
            float startle=Bell(t,3.69f,4.38f),retreat=E(t,3.68f,4.44f);
            float turn=E(t,4.03f,4.96f),brace=E(t,4.88f,5.52f);
            float hit=Bell(t,6.07f,6.49f),returning=E(t,6.16f,6.82f);
            float collapse=E(t,6.53f,6.99f);
            float wave=Bell(t,2.64f,3.15f)+Bell(t,3.15f,3.64f);
            float dive=Bell(t,4.56f,5.57f);

            // Follow a runaway spark left to right. Settle close for a beat,
            // flinch at the rupture, then interpose herself between us and it.
            float x=Lerp(-3.48f,-.79f,enter)+1.16f*dart-.39f*meet
                    -.53f*retreat+.18f*brace+.35f*returning;
            float y=Lerp(-.46f,.024f,enter)+.65f*bound+.31f*hop-.13f*meet
                    +.21f*startle+.16f*dive-.095f*brace-.12f*hit
                    +.024f*Sin(t*7)*(1-collapse);
            float z=Lerp(6.5f,2.87f,enter)-1.07f*dart-.64f*meet
                    +.58f*retreat+.69f*brace-.39f*hit-.28f*returning;
            var anchor=V.Lerp(new V(x,eyeY+y,z),new V(0,eyeY-.08f,2.34f),collapse);
            float yaw=-32*(1-dart)+19*dart-19*meet-27*retreat-132*turn+159*returning;
            float roll=-18*bound-15*hop+6*hello+14*startle+9*dive-18*hit;
            var rotation=Quaternion.Euler(-7*hop+4*hello+8*startle-12*dive+11*hit,yaw,roll);
            float size=(.82f-.168f*meet+.17f*brace)*E(t,.32f,.79f)*(1-collapse);
            Scale(fish,size);
            fish.localRotation=rotation;
            fish.localPosition=anchor-rotation*(V.up*(1.08f*size));
            float protect=brace*(1-returning);
            welcome.Animate(t,Clamp01(bound+hop+dive),.46f*hello,protect,hit,0);
            welcome.React(-10*hello+5*startle,4*wave-6*hit,
                Clamp01(.69f*wave+startle+.85f*protect+.8f*Bell(t,6.39f,6.93f)));
        }

        V RunawaySpark(float t){
            float a=E(t,.23f,1.36f),b=E(t,1.29f,2.28f),c=E(t,2.19f,2.68f);
            return new V(-1.32f*a+2.06f*b-.46f*c,
                eyeY+.38f*Sin(5*t)*Bell(t,.12f,2.61f)-.29f*c,4.3f-2.14f*a-.76f*b-.49f*c);
        }

        void Breach(float t){
            // The eye snaps open on two isolated notes. Lance, refracted halo
            // and debris originate at the same point, at any seated/standing height.
            const float impact=146f/24;
            float pull=E(t,6.25f,7.24f);
            float iris=E(t,4.39f,4.63f)*.42f+E(t,4.89f,5.04f)*.58f;
            gate.localPosition=new V(1.2f*(1-iris),eyeY+.41f-.28f*iris,11.4f-1.27f*iris);
            Scale(gate,E(t,3.78f,4.65f)*(1.19f+.34f*iris)*(1-pull));
            fault.localRotation=Quaternion.Euler(0,0,t*18+pull*123);
            eye.localScale=new V(1,.05f+.95f*iris,1);
            shield.localPosition=new V(0,eyeY,4.36f);
            Scale(shield,E(t,5.02f,5.53f)*(1-.21f*pull)*(1-E(t,impact,6.47f)));
            shield.localRotation=Quaternion.Euler(0,0,41*t+26*pull);
            float ray=E(t,5.63f,impact)*(1-E(t,impact,6.29f));
            var origin=gate.localPosition+new V(0,0,-.65f);
            var delta=shield.localPosition-origin;
            Scale(beam,ray);
            beam.localRotation=Quaternion.LookRotation(delta)*Quaternion.Euler(0,0,t*345);
            beam.localPosition=origin+.5f*delta*ray;
            if(ray>.001f)beam.localScale=new V(Sqrt(ray),Sqrt(ray),ray*delta.magnitude/7.8f);
            // MoteTrail owns this mesh while the fish chases the spark.
            if(!arrival || t>=2.94f){
                nova.localPosition=shield.localPosition-V.forward*.18f;
                Scale(nova,E(t,impact-.023f,impact+.072f)*(1-E(t,6.21f,6.91f))*1.46f);
            }
            nova.localRotation=Quaternion.Euler(0,0,86*t+pull*70);
            float wave=E(t,impact,6.68f);
            shock.localPosition=shield.localPosition-V.forward*(wave*1.63f);
            Scale(shock,t<6.68f?wave*6.4f:0);
        }

        void EggLanding(float t,float response){
            if(arrival && t>=6.55f && t<7.38f){
                // The protective bubble closes on the character, then winks out
                // before stage alignment. The same pearl arrives below the title.
                float wrap=E(t,6.55f,6.98f),fade=E(t,7.07f,7.37f);
                seed.localPosition=new V(0,eyeY-.08f,2.34f);
                seed.localRotation=Quaternion.Euler(0,180*wrap,0);
                Scale(seed,wrap*(1-fade)*1.12f);
                return;
            }
            float flight=E(t,9.21f,TutorialAt);
            float hatch=E(t,8.75f,9.62f);
            float beat=Pow(Max(0,Sin((t-TutorialAt)*3.49f)),12);
            // Ease in inverse depth for a constant apparent speed in the last metre.
            float z=1/Lerp(1/3.12f,1/EggReach,flight);
            seed.localPosition=new V(0,eyeY-Lerp(.76f,EggDrop,flight)+.006f*Sin(t*2),z-.029f*response);
            seed.localRotation=Quaternion.Euler(0,17*Sin(1.65f*t)+160*(1-flight),Sin(t)*6);
            Scale(seed,hatch*(.55f+.033f*beat+.08f*response)*(1-E(t,answered+.18f,answered+.48f)*(answered<0?0:1)));
        }

        void MoteTrail(float t,float response){
            if(arrival && t<2.94f){
                float glow=E(t,.03f,.22f)*(1-E(t,2.43f,2.94f));
                nova.localPosition=RunawaySpark(t);
                Scale(nova,glow*(.056f+.039f*Bell(t,.06f,.44f)));
                for(int i=0;i<stars.Length;i++){
                    float f=(i+1f)/stars.Length,a=i*2.4f+t*6;
                    var offset=new V(Cos(a),Sin(a),0)*(.125f*Sin(PI*f));
                    stars[i].localPosition=RunawaySpark(Max(0,t-.37f*f))+offset;
                    stars[i].localRotation=Quaternion.Euler(0,0,a*Rad2Deg);
                    Scale(stars[i],.54f*glow*(1-f));
                }
                return;
            }
            float burst=E(t,6.08f,6.54f);
            float pulse=Bell(t,.03f,.56f)+.66f*Bell(t,.57f,.98f);
            for(int i=0;i<stars.Length;i++){
                float k=i*.618034f,a=k*PI*2;
                float f=Repeat(k,1);
                float pull=E(t,6.44f+.22f*f,7.19f+.1f*f);
                float angle=a+pull*2.5f;
                float ring=(.31f+.12f*pulse)*E(t,0,.13f)*(1-E(t,.78f,1.27f));
                float r=ring+(1.56f+2.55f*f)*burst*(1-pull);
                V centre=V.Lerp(new V(0,eyeY,4.36f),new V(0,eyeY-.08f,2.34f),pull);
                V p=centre+new V(r*Cos(angle),r*.73f*Sin(angle),-burst*(1-pull)*(1.1f+1.68f*f));
                float flare=E(t,6.075f,6.16f)*(1-E(t,7.01f,7.3f));
                if(t>=7.3f)p=seed.localPosition+new V(.28f*Cos(a+t),.23f*Sin(a+t),.18f*Sin(a*3+t));
                stars[i].localPosition=p;
                stars[i].localRotation=Quaternion.Euler(0,0,angle*Rad2Deg-90);
                Scale(stars[i],.72f*ring+1.65f*flare+response*.54f);
            }
        }
    }
}
