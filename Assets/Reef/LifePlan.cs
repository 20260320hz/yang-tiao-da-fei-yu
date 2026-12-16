using UnityEngine;
using static UnityEngine.Mathf;

namespace Luma {
    // Each feeding contributes to one of nine pressures. Torso topology, head,
    // crown, limbs, markings and movement are inherited separately, not prefabs.
    public enum FrameKind { Bud, Bloom, Prowler, Crescent, Bell, Reef, Ray, Sunbird, Forge, Chorus, Ember }
    public enum MaskKind { Cub, Seed, Beak, Sprite, Visor, Drake }
    public enum CrestKind { Ears, Fronds, Fins, Horn, Beacon, Feather, Antlers }
    public enum LimbKind { Paw, Root, Paddle, Servo }
    public readonly struct LifePlan {
        public readonly FrameKind frame;
        public readonly MaskKind mask;
        public readonly CrestKind crest;
        public readonly LimbKind limb;
        public readonly int age,arms,secondary,pattern,eyeType,season,graft,anomaly,secondaryGraft;
        public readonly float reach,roundness,spread,spring,bodyScale,aspect,stature,faceScale;
        public readonly uint identity;
        public readonly bool expressed;
        public bool HasFace=>frame!=FrameKind.Crescent && frame!=FrameKind.Bloom &&
            frame!=FrameKind.Bell && frame!=FrameKind.Reef && frame!=FrameKind.Forge && frame!=FrameKind.Ember;
        public bool HasFins=>frame!=FrameKind.Crescent && frame!=FrameKind.Bloom &&
            frame!=FrameKind.Bell && frame!=FrameKind.Forge && frame!=FrameKind.Reef;
        public readonly Color body,trim,light;
        public readonly float molt;
        public static uint Fold(uint x){
            unchecked{
                x=(x^(x>>16))*0x7feb352du;
                x=(x^(x>>15))*0x846ca68bu;
                return x^(x>>16);
            }
        }
        static float Noise(uint hash,int n)=>((Fold(unchecked(hash+0x9e3779b9u*(uint)(n+1)))>>8)+.5f)/16777216f;
        public float Gene(int n)=>Noise(identity,n);
        static readonly float[] baseHue={191,348,24,47,259,166,208,24,222,317,195};
        static readonly float[] hueWidth={138,37,95,9,55,62,40,41,69,64,59};
        static readonly float[] accentOffset={153,133,167,52,83,166,59,176,158,49,152};
        public LifePlan(Genome g){
            this=default;
            age=g.VisibleAge;
            expressed=g.origin!=0 || age!=0;
            if(!expressed)return;
            identity=Fold(g.seed^Fold((uint)g.origin)^Fold((uint)(g.origin>>32)));
            uint id=identity;
            float A(int k)=>Noise(id,k);
            // Stable personal preferences let a second child take a different path,
            // but the most repeatedly practised activity has much more influence.
            int winner=0,runner=0;
            float high=-1,next=-1;
            uint record=id;
            for(int n=0;n<age;n++)record=Fold(record^((uint)g.seasons[n]<<(n*4)));
            for(int channel=1;channel<=9;channel++){
                float affinity=.18f+A(9+channel)*.84f;
                float points=.39f*A(19+channel);
                for(int j=0;j<age;j++){
                    int mark=g.seasons[j],kind=mark&15;
                    float vote=1+(mark>>4)*.07f+.044f*j;
                    if(kind==channel)points+=vote*(.84f+.37f*affinity);
                    else if((kind-1)%3==(channel-1)%3)points+=vote*.44f*affinity;
                    else if((kind-1)/3==(channel-1)/3)points+=vote*.24f*affinity;
                }
                if(points>high){runner=winner;next=high;high=points;winner=channel;}
                else if(points>next){runner=channel;next=points;}
            }
            secondary=runner;
            int bodyType=age==0?0:winner;
            // Some individuals borrow their other parent's body plan; preserve
            // the trained traits in their face and locomotion.
            if(age>=3 && A(40)<.19f && runner>0)bodyType=runner;
            if(g.Ash)bodyType=(int)FrameKind.Ember;
            frame=(FrameKind)bodyType;
            // Preserve trained proportions, movement and primary form. Show the
            // strongest OTHER memory that was actually eaten, with a bias for
            // recent meals. A hypothetical runner-up is not a real ingredient.
            if(age>=2 && !g.Ash){
                float best=0;
                for(int i=0;i<age;i++){
                    int secondaryMeal=g.seasons[i]&15;
                    if(secondaryMeal==bodyType)continue;
                    float weight=A(201+secondaryMeal)*.33f+(secondaryMeal==runner?.31f:0);
                    for(int j=0;j<age;j++)if((g.seasons[j]&15)==secondaryMeal)
                        weight+=1+.071f*j+.05f*(g.seasons[j]>>4);
                    if(weight>best){best=weight;graft=secondaryMeal;}
                }
            }
            anomaly=g.anomaly;
            if(g.primary!=0){
                // Preserve the food graft. Display the last two distinct sources.
                secondaryGraft=graft==g.primary?0:graft;
                for(int i=1;i<=9 && secondaryGraft==0;i++)if(i!=g.primary && g.HasRelic(i))secondaryGraft=i;
                graft=g.primary;
            }
            FrameKind faceSource=(FrameKind)(age>1 && A(41)<.24f?winner:bodyType);
            if(age>1 && next>.38f*high && A(42)<.24f)faceSource=(FrameKind)runner;
            mask=age==0 || g.Ash?MaskKind.Seed:Face(faceSource);
            crest=Top((FrameKind)(age>1 && A(43)<.43f?runner:bodyType));
            if(age>2 && A(44)<.23f)crest=(CrestKind)Min(6,FloorToInt(A(45)*7));
            limb=Feet((FrameKind)(age>1 && A(46)<.21f?runner:bodyType));
            if(frame==FrameKind.Bud)limb=LimbKind.Paw;
            arms=age==0 || g.Ash?0:frame==FrameKind.Chorus?6:frame==FrameKind.Forge?
                A(6)>.5f?4:2:age>1 && runner==9?2:0;
            if(anomaly==3 && HasFace && age>0)arms=6;
            pattern=Min(4,FloorToInt(A(51)*5));
            eyeType=mask==MaskKind.Visor?3:frame==FrameKind.Crescent?1:frame==FrameKind.Ember?4:
                mask==MaskKind.Drake?5:A(49)<.34f?2:A(49)<.52f?1:A(49)<.72f?4:0;
            molt=age/6f;
            reach=.76f+.41f*A(54)+.1f*molt;
            spread=.79f+.32f*A(55)+.14f*molt;
            spring=.77f+.49f*A(56);
            roundness=.87f+.28f*A(57);
            bodyScale=Lerp(.86f,1.02f,molt)*(.92f+.16f*A(52));
            aspect=.84f+.34f*A(53);
            stature=frame==FrameKind.Bud || frame==FrameKind.Ember?-.051f:frame==FrameKind.Crescent?.04f:frame==FrameKind.Bloom || frame==FrameKind.Bell?-.027f:
                frame==FrameKind.Reef?-.035f:frame==FrameKind.Chorus?.037f:0;
            faceScale=(frame==FrameKind.Bud || frame==FrameKind.Ember?.82f:frame==FrameKind.Bell || frame==FrameKind.Bloom?1.02f:.95f)
                      *(.90f+.195f*A(59));
            // Three constrained swatches plus fixed milk-white, cheek and dark iris.
            // Gold crescents, for example, stay in the yellow family even if mixed.
            // A hue alone doesn't distinguish a family against the green meadow.
            // Switch lightness and complementary contrast as well, while retaining
            // a family resemblance when an individual changes form.
            season=Min(5,FloorToInt(A(117)*6));
            float h=baseHue[bodyType]+hueWidth[bodyType]*(2*A(60)-1);
            float dh=accentOffset[bodyType]+(A(61)-.5f)*28;
            float s=Lerp(.48f,.77f,A(62)),v=Lerp(.89f,1,A(63));
            float edge=.54f+.26f*A(64),rim=.78f+.22f*A(65);
            switch(season){
                case 1:h=334+48*A(60);dh=184+30*A(61);s*=.68f;rim*=.74f;break;
                case 2:h=204+56*A(60);dh=134+61*A(61);v*=.72f;rim=1;break;
                case 3:h=264+58*A(60);dh=97+57*A(61);s=.59f+.24f*A(62);rim=1;break;
                case 4:h=145+58*A(60);dh=121+62*A(61);s*=.89f;rim*=.81f;break;
                case 5:h=9+41*A(60);dh=163+41*A(61);edge*=.76f;rim*=.9f;break;
            }
            if(frame==FrameKind.Crescent){
                h=42+11*A(60);v=1;s=.79f+.20f*A(62);
                dh=72+216*A(61);
            }
            if(frame==FrameKind.Forge)v*=.92f;
            float shift=(Noise(record,53)-.5f)*(frame==FrameKind.Crescent?2:11);
            body=Swatch(h+shift,s,v);
            trim=Swatch(h+dh+shift,edge,rim);
            light=Swatch(h+.42f*dh+shift,.17f+.24f*Noise(record,66),1);
        }
        static Color Swatch(float hue,float s,float v)=>Color.HSVToRGB(Repeat(hue/360f,1),Clamp01(s),Clamp01(v));
        static MaskKind Face(FrameKind f){
            switch(f){
                case FrameKind.Crescent:case FrameKind.Bloom:return MaskKind.Seed;
                case FrameKind.Sunbird:case FrameKind.Reef:return MaskKind.Beak;
                case FrameKind.Ray:case FrameKind.Bell:return MaskKind.Sprite;
                case FrameKind.Forge:return MaskKind.Visor;
                case FrameKind.Chorus:return MaskKind.Drake;
                default:return MaskKind.Cub;
            }
        }
        static LimbKind Feet(FrameKind f){
            switch(f){
                case FrameKind.Crescent:case FrameKind.Bloom:case FrameKind.Bell:return LimbKind.Root;
                case FrameKind.Sunbird:case FrameKind.Ray:case FrameKind.Reef:return LimbKind.Paddle;
                case FrameKind.Forge:return LimbKind.Servo;
                default:return LimbKind.Paw;
            }
        }
        static CrestKind Top(FrameKind f){
            switch(f){
                case FrameKind.Crescent:case FrameKind.Bloom:return CrestKind.Fronds;
                case FrameKind.Bell:case FrameKind.Ray:return CrestKind.Fins;
                case FrameKind.Reef:return CrestKind.Antlers;
                case FrameKind.Sunbird:return CrestKind.Feather;
                case FrameKind.Forge:return CrestKind.Beacon;
                case FrameKind.Chorus:return CrestKind.Horn;
                default:return CrestKind.Ears;
            }
        }
        public int Eyes(int n)=>n==0?eyeType:mask==MaskKind.Visor?3:(eyeType+2*n)%6;
        public void Structure(ref int legs,ref int heads,ref int wings,ref int tails,ref int wheels){
            if(!expressed)return;
            if(age==0 || frame==FrameKind.Ember){legs=0;heads=1;wings=wheels=tails=0;return;}
            int extra=Gene(75)>.67f?2:0;
            legs=4+extra;
            wheels=0;
            if(frame==FrameKind.Bloom || frame==FrameKind.Crescent)legs=Gene(76)<.48f?3:4;
            if(frame==FrameKind.Chorus)legs=4;
            if(frame==FrameKind.Crescent)legs=3;
            if(frame==FrameKind.Forge){legs=4+extra;wheels=Gene(79)<.77f?2:0;}
            if(frame==FrameKind.Bell)legs=6+extra;
            if(frame==FrameKind.Ray)legs=Gene(76)>.5f?0:4;
            if(frame==FrameKind.Sunbird || frame==FrameKind.Ray)wings=Max(wings,Gene(77)>.57f?4:2);
            if(!HasFins)wings=0;
            if(frame==FrameKind.Chorus)heads=3;
            else if(frame==FrameKind.Bloom || frame==FrameKind.Bell || frame==FrameKind.Crescent)heads=1;
            else heads=Min(heads,age>=3?2:1);
            if(frame==FrameKind.Crescent || frame==FrameKind.Bell || frame==FrameKind.Reef || frame==FrameKind.Forge)tails=0;
            else if(frame==FrameKind.Bloom)tails=0;
            else if(frame==FrameKind.Ray)tails=Max(2,tails);
            if(anomaly==3 && HasFace)heads=3;
            if(anomaly==2){legs=Max(legs,4);wheels=2;}
            if(anomaly==4)legs=8;
        }
    }
}
