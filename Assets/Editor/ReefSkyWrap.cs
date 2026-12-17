using UnityEditor;
using UnityEngine;

// Horizon spans 360 degrees. The painted panorama doesn't have periodic
// edges. Join them at import time, before mip generation and ASTC encoding.
// Neither the source painting nor the forward view at u=.31 is retouched.
public sealed class ReefSkyWrap : AssetPostprocessor {
    const string Sky="Assets/Reef/Solstice.png";
    void OnPreprocessTexture(){
        if(assetPath!=Sky)return;
        var setup=(TextureImporter)assetImporter;
        setup.wrapModeU=TextureWrapMode.Repeat;
        setup.wrapModeV=TextureWrapMode.Clamp;
    }
    void OnPostprocessTexture(Texture2D texture){
        if(assetPath!=Sky || texture.width<40)return;
        int width=texture.width, band=width/24;
        var pixels=texture.GetPixels32();
        var row=new Color32[width];
        Color32 Sample(float u){
            int a=Mathf.FloorToInt(u);
            return Color32.Lerp(row[a],row[a+1],u-a);
        }
        // Ease back to a 1:1 mapping over four bands. Both sides cross the
        // same samples with matching slopes instead of mirroring the clouds.
        float Offset(int x)=>band+x*.5f+x*x/(16f*band);
        for(int y=0;y<texture.height;y++){
            int begin=y*width;
            System.Array.Copy(pixels,begin,row,0,width);
            for(int i=0;i<4*band;i++){
                var left=Sample(Offset(i));
                var right=Sample(width-1-Offset(i));
                if(i<band){
                    var other=Offset(-i);
                    float mix=Mathf.SmoothStep(0,1,(band-i)/(2f*band));
                    left=Color32.Lerp(left,Sample(width-1-other),mix);
                    right=Color32.Lerp(right,Sample(other),mix);
                }
                pixels[begin+i]=left;
                pixels[begin+width-1-i]=right;
            }
        }
        texture.SetPixels32(pixels);
        texture.Apply(true,false);
    }
    public static void Recheck(){
        AssetDatabase.ImportAsset(Sky, ImportAssetOptions.ForceUpdate);
        GuideSchoolReview.Run();
    }
}
