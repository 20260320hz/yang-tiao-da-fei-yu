using UnityEngine;
using ByteDance.PICO.SpatialAdapter;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using Phase=UnityEngine.InputSystem.TouchPhase;
using Touch=UnityEngine.InputSystem.EnhancedTouch.Touch;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace Luma
{
    public sealed partial class FirstLight:MonoBehaviour
    {
        public AudioClip wake;
        Transform beast,wingL,wingR,tail,eyes,left,right,gate,eye,fault,beam,shield,shock,seed,words,nova;
        Transform[] stars,jellies;
        Transform keeper,scarfA,scarfB;
        AudioSource source;
        Material sky;
        Color skyTint = Color.white;
        void OnDestroy(){ if(sky)Destroy(sky); }
        float start,answered=-99,eyeY=1.52f;
        int caption=-2;
        bool begun;
        public bool preview;
        Transform F(string path)=>transform.Find(path);
        Transform[] Group(string path)
        {
            var p=F(path);var t=new Transform[p.childCount];
            for(int i=0;i<t.Length;i++) t[i]=p.GetChild(i);
            return t;
        }
        public void Bind()
        {
            keeper=F("Keeper");scarfA=F("Keeper/Scarf0");scarfB=F("Keeper/Scarf1");
            BindVoyage();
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
            begun=true;start=Time.time;answered=-99;
            source.Stop();source.Play();
            Debug.Log("[FirstLight] Begin 360 / "+eyeY);
        }
        public const float TutorialAt=15f;
        float touched=-99;
        void Update()
        {
            if(preview)return;
            if(!begun){
#if UNITY_ANDROID && !UNITY_EDITOR
                var pose=new Pose(V.zero,Quaternion.identity);
                SpatialAdapterRuntime.GetHMDPose(ref pose);
                if(pose.position.y>.65f && pose.position.y<2.2f)eyeY=pose.position.y;
                transform.position=new V(pose.position.x,0,pose.position.z);
                transform.rotation=Quaternion.Euler(0,pose.rotation.eulerAngles.y,0);
#endif
                StartStory();
            }
            float t=Time.time-start;
            if(t>=TutorialAt && t-touched>.35f && (answered<0 || t-answered>1.45f)){
                int choice=Pressed();
                if(choice>=0)Choose(choice,t);
            }
            Seek(t);
        }
        int Pick(Transform target){
            if(answered<0)return target.IsChildOf(seed)?0:-1;
            if(target.IsChildOf(options[0]))return 0;
            if(target.IsChildOf(options[1]))return 1;
            return -1;
        }
        int Pressed()
        {
            foreach(var touch in Touch.activeTouches){
                var s=SpatialInputSupport.GetInputState(touch);
                if(s.phase==Phase.Began && s.targetObject)return Pick(s.targetObject.transform);
            }
#if UNITY_EDITOR
            var kb=Keyboard.current;
            if(kb!=null){
                if(kb.spaceKey.wasPressedThisFrame || kb.digit1Key.wasPressedThisFrame)return 0;
                if(kb.digit2Key.wasPressedThisFrame)return 1;
            }
            if(Mouse.current!=null && Mouse.current.leftButton.wasPressedThisFrame &&
                Physics.Raycast(Camera.main.ScreenPointToRay(Mouse.current.position.ReadValue()),out var hit))
                return Pick(hit.transform);
#endif
            return -1;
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
            if(id>=0){
                words.localPosition=new V(0,eyeY-.394f-.017f*(1-opacity),1.01f);
                words.localRotation=Quaternion.Euler(21,0,0);
                words.localScale=V.one*(.425f+.12f*opacity);
            }
        }
        public void Seek(float elapsed)
        {
            float y=eyeY;
            // One pass through the breach. No second approach or camera motion.
            float t=elapsed<6.1f ? elapsed*.98f :
                elapsed<9.21f ? Lerp(5.978f,14.55f,(elapsed-6.1f)/3.11f) :
                elapsed<10.42f ? Lerp(14.55f,17.8f,(elapsed-9.21f)/1.21f) :
                20.58f+(elapsed-10.42f)*3.31f;
            if(elapsed>=12.2f)t=26.4718f+elapsed-12.2f;
            Scale(keeper,.96f*(1-E(elapsed,2.25f,3.15f)));
            keeper.localPosition=new V(.63f,y-1.34f,2.32f);
            scarfA.localRotation=Quaternion.Euler(0,0,-9+7*Sin(elapsed*4));
            scarfB.localRotation=Quaternion.Euler(0,0,-12+10*Sin(elapsed*4+1.5f));
            bool logo=elapsed>=11.62f && elapsed<14.92f;
            int id=logo ? 0 : elapsed<TutorialAt ? -1 : answered<0 ? (touched<0?4:5) : elapsed-answered<1.45f?6:-1;
            Say(id,1);
            if(logo){
                words.localPosition=new V(0,y,1.65f);
                words.localRotation=Quaternion.identity;
                words.localScale=V.one*(.89f+.09f*E(elapsed,11.62f,13.9f))*
                    E(elapsed,11.62f,11.89f)*(1-E(elapsed,14.64f,14.92f));
            }
            if(answered>=0 && elapsed-answered>=.48f){
                Scale(seed,0);
                Voyage(elapsed);
                return;
            }
            for(int i=0;i<jellies.Length;i++){
                float a=1.12f+i*.72f+t*.037f;
                Transform jelly=jellies[i];
                jelly.localPosition=new V(Sin(a)*(5.5f+.7f*(i%3)),3.15f+3.8f*E(Cos(a),.60f,.97f)+1.35f*Sin(.63f*t+i*2)+.55f*(i%3),Cos(a)*6.2f);
                jelly.localRotation=Quaternion.Euler(6,0,Sin(t+i)*13);
                jelly.localScale=new V(1,1+.22f*Sin(2*t+i),1)*(.78f+.18f*(i%4));
            }
            // The guardian circles in, recognises the viewer, then turns to face the breach.
            float near=E(t,0,5.35f),turn=E(t,8.2f,11.15f),ret=E(t,16.6f,19.85f),loss=E(t,21.3f,24.75f);
            float hit=(1-E(t,14.65f,17.2f))*E(t,14.46f,14.75f);
            float ex=turn-ret;
            // Shift the lighting at the breach. Never drive the headset pose.
            var tint=Color.Lerp(Color.white,new Color(1,.12f,.28f,1),E(t,7.35f,11.6f)*(1-E(t,16.16f,18.2f)));
            tint=Color.Lerp(tint,new Color(.018f,.028f,.09f,1),E(elapsed,10.8f,11.64f)*(1-E(elapsed,14.75f,15.9f)));
            if(sky && skyTint!=tint){
                skyTint=tint;
                sky.SetColor("_BaseColor",tint);
            }
            float meet=E(t,3.42f,6.92f)*(1-E(t,7.65f,9.88f));
            float farewell=0;
            float sway=Sin(t*1.52f);
            float x=Lerp(-5.31f,.23f,near)-1.32f*ex-.44f*Bell(t,7.35f,11.78f)-.23f*hit;
            x-=.24f*meet+.52f*farewell;
            float h=Lerp(4.96f,y,near)+.106f*sway+.42f*ex-.28f*loss-.23f*hit;
            float z=Lerp(11.9f,3.19f,near)+1.01f*ex-.58f*hit+.35f*loss-.93f*meet-.56f*farewell;
            beast.localPosition=new V(x,h,z);
            beast.localRotation=Quaternion.Euler(-16*(1-near)+4*sway+21*ex+9*hit,
                -39*(1-near)+13*Sin(t*.98f)-116*ex-29*meet-34*farewell,
                24*(1-near)+6*Sin(t*1.27f)+28*Bell(t,8,11.3f)+11*hit*Sin(t*15)-16*loss);
            Scale(beast,(1-loss)*(.94f+.12f*ex));
            float lift=12*Sin(2*t)+6*Sin(3.3f*t)-22*ret+-14*ex+hit*8*Sin(23*t);
            wingL.localRotation=Quaternion.Euler(0,0,-lift);
            wingR.localRotation=Quaternion.Euler(0,0,lift);
            left.localRotation=Quaternion.Euler(8*Sin(3*t),0,13*Sin(2*t+.4f));
            right.localRotation=Quaternion.Euler(8*Sin(3*t),0,-13*Sin(2*t));
            tail.localRotation=Quaternion.Euler(Sin(t*1.65f)*18,Sin(t*2.1f)*17,0);
            eyes.localScale=new V(1,Max(.04f,1-.95f*Pow(Max(0,Cos((t-5.65f)*1.65f)),110)-E(t,21.05f,21.86f)),1);
            // The beam lives beyond the guardian. A radial wave rolls out, never moving the camera.
            Scale(gate,(1+.17f*E(t,10.2f,13.7f))*E(t,6.7f,10.25f)*(1-E(t,15.45f,17.2f)));
            fault.localRotation=Quaternion.Euler(0,0,t*17);
            eye.localScale=new V(1,.09f+.91f*E(t,8.7f,10.55f),1);
            float ray=E(t,13.5f,14.52f)*(1-E(t,16,16.32f));
            var origin=gate.localPosition+new V(0,0,-.6f);
            var delta=shield.localPosition-origin;
            Scale(beam,ray);
            beam.localRotation=Quaternion.LookRotation(delta)*Quaternion.Euler(0,0,t*345);
            beam.localPosition=origin+.5f*delta*ray;
            if(ray>.001f)beam.localScale=new V(Sqrt(ray),Sqrt(ray),ray*delta.magnitude/7.8f);
            Scale(nova,E(t,14.47f,14.57f)*(1-E(t,15.98f,16.67f))*(.89f+.19f*Sin(t*22)));
            nova.localRotation=Quaternion.Euler(0,0,68*t);
            Scale(shield,E(t,11.35f,13.2f)*(1+.042f*Sin(t*13)*hit)*(1-E(t,16,17.45f)));
            shield.localRotation=Quaternion.Euler(0,0,18*t);
            float wave=t<15.35f?t-14.48f:t-15.35f;
            Scale(shock,wave>0 && wave<1.2f?wave*7:0);
            shock.localPosition=new V(.16f,1.93f,4.75f-.9f*wave);
            float birth=E(elapsed,14.78f,15.02f);
            float beat=Pow(Max(0,Sin((t-25)*3.49f)),12);
            float response=Bell(elapsed,touched,touched+.62f);
            seed.localPosition=new V(0,y-.032f+.035f*Sin(t*2),Lerp(3.2f,1.19f,birth)-.1f*response);
            seed.localRotation=Quaternion.Euler(0,17*Sin(1.65f*t),Sin(t)*6);
            Scale(seed,birth*(1.17f+.1f*beat+.22f*response)*(1-E(elapsed,answered+.18f,answered+.48f)*(answered<0?0:1)));
            for(int i=0;i<stars.Length;i++){
                float k=i*.618034f, a=k*PI*2;
                float f=Repeat(k,1),speed=.45f+f;
                float r=1.64f+1.1f*Cos(k*11);
                V p=new V(r*Cos(a+speed*t*.7f),y+r*.51f*Sin(a+speed*t),2.8f+1.3f*Sin(2*a+t));
                float dissolve=E(t,20.6f+f,22.9f+f);
                float gather=E(t,22.7f+1.14f*f,25.45f+.91f*f);
                V sourcePoint=new V(1.96f*Cos(a),y+.42f*Sin(a),2.92f+.37f*Sin(4*a));
                float burst=Bell(t,14.5f,17.8f);
                var v=V.Lerp(sourcePoint,p,dissolve);
                if(t<18)v=sourcePoint+new V(2.4f*Cos(a),1.9f*Sin(a),-1.2f*f)*burst;
                if(t>26.4f){
                    v=seed.localPosition+new V(.36f*Cos(a+t),.31f*Sin(a+t),.31f*Sin(a*3+t));
                }else v=V.Lerp(v,seed.localPosition,gather);
                stars[i].localPosition=v;stars[i].localRotation=Quaternion.Euler(0,0,(a+t)*Rad2Deg);
                Scale(stars[i],burst*1.6f+1.48f*E(t,20.55f+f,21.9f+f)*(1-gather)+response*.65f);
            }
        }
    }
}
