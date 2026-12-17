using UnityEngine;

namespace Luma {
    public sealed partial class FirstLight {
        sealed partial class FryView {
            Transform browL,browR;
            bool browsBound;
            public void PokeBrow(float anger){
                float amount=Mathf.Clamp01(anger);
                if(!browsBound){
                    if(amount<=0)return;
                    browL=head.Find("BrowL");
                    browR=head.Find("BrowR");
                    browsBound=true;
                }
                if(!browL || !browR)return;
                bool show=amount>0;
                if(browL.gameObject.activeSelf!=show)browL.gameObject.SetActive(show);
                if(browR.gameObject.activeSelf!=show)browR.gameObject.SetActive(show);
                if(!show)return;
                // Compress the stroke vertically. X and depth stay on the skin
                // even when her head tilts or the whole character grows.
                browL.localScale=browR.localScale=new Vector3(1,amount,1);
            }
        }
    }
}
