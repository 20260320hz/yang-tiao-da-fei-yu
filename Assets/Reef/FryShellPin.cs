using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace Luma {
    public sealed partial class FirstLight {
        // Identity lives in the existing birth id, independent of equipment,
        // combat rolls, rewind timing, scene changes or the number of visits.
        sealed partial class FryView {
            Transform pin;
            int pinSide;
            float pinScale,pinPhase;
            bool pinVisible;
            public void FitPin(Genome g,System.Action<Transform,Color> tint){
                if(!pin)return;
                pinVisible=g.VisibleAge>0 && g.origin!=0;
                Show(pin,pinVisible);
                if(!pinVisible)return;
                uint code=LifePlan.Fold((uint)g.origin^LifePlan.Fold((uint)(g.origin>>32))^0xb165cc31u);
                pinSide=(code&4)==0?1:-1;
                pinPhase=((code>>3)&255)*(.02454f);
                pinScale=1.05f+.17f*((code>>11)&255)/255f;
                var stone=((code>>19)&3) switch {
                    0=>new Color(1,.75f,.36f),
                    1=>new Color(1,.53f,.63f),
                    2=>new Color(.50f,1,.94f),
                    _=>new Color(.87f,.71f,1)
                };
                int motif=(int)(code&3);
                for(int j=0;j<4;j++)Show(pin.GetChild(j),j==motif);
                tint(pin.GetChild(motif),Color.Lerp(stone,Color.white,.25f*((code>>21)&31)/31f));
            }
            public void SwingPin(float t,float reveal,float pace){
                if(!pin || !pinVisible)return;
                float land=SmoothStep(0,1,InverseLerp(.05f,.95f,reveal));
                float spring=Bell(reveal,.64f,1);
                pin.localPosition=new V(pinSide*(.263f+.102f*(1-land)),.298f+.142f*(1-land),-.233f-.037f*(1-land));
                pin.localRotation=Quaternion.Euler(-5,-pinSide*25,pinSide*(8+(5+pace*7)*Sin(t*3.87f+pinPhase)+135*(1-land)));
                pin.localScale=V.one*(pinScale*Max(.001f,land+.23f*spring));
            }
        }
    }
}