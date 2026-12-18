using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
#if UNITY_ANDROID
using UnityEditor.Android;
#endif

// Native Android launcher artwork. This is a flat icon, not a PICO depth icon.
// Run with -buildTarget Android -executeMethod FryAppIcon.Apply before building.
public static class FryAppIcon {
    const string Artwork="Assets/Reef/Brand/FryAppIcon.png";
    const string ClearLayer="Assets/Reef/Brand/FryIconAdaptiveClear.asset";
    static void Need(bool ok,string why){if(!ok)throw new InvalidOperationException("FryAppIcon: "+why);}

    public static void Apply(){
#if UNITY_ANDROID
        Need(Application.isBatchMode,"run in the project's batch build, preserving unsaved Editor work");
        Need(EditorUserBuildSettings.activeBuildTarget==BuildTarget.Android,"Android must be the active target");
        Need(File.Exists(Artwork),"missing source artwork "+Artwork);
        var target=NamedBuildTarget.Android;
        string identity=PlayerSettings.GetApplicationIdentifier(target),version=PlayerSettings.bundleVersion;
        int code=PlayerSettings.Android.bundleVersionCode;
        AssetDatabase.ImportAsset(Artwork,ImportAssetOptions.ForceSynchronousImport);
        var importer=AssetImporter.GetAtPath(Artwork) as TextureImporter;
        Need(importer,"artwork has no texture importer");
        importer.textureType=TextureImporterType.Default;
        importer.textureShape=TextureImporterShape.Texture2D;
        importer.sRGBTexture=true;importer.mipmapEnabled=false;
        importer.alphaSource=TextureImporterAlphaSource.FromInput;
        importer.alphaIsTransparency=false;importer.isReadable=false;
        importer.npotScale=TextureImporterNPOTScale.None;
        importer.maxTextureSize=1024;importer.textureCompression=TextureImporterCompression.Uncompressed;
        importer.wrapMode=TextureWrapMode.Clamp;importer.filterMode=FilterMode.Bilinear;
        importer.SaveAndReimport();
        var artwork=AssetDatabase.LoadAssetAtPath<Texture2D>(Artwork);
        Need(artwork && artwork.width==artwork.height && artwork.width>=512,"source must import as a square of at least 512 px");

        // Unity's default icon is also explicit; platform-specific slots below
        // prevent a generated Android resource from falling back to Unity art.
        var sizes=PlayerSettings.GetIconSizes(NamedBuildTarget.Unknown,IconKind.Application);
        Need(sizes.Length>0,"default icon slot missing");
        var defaults=new Texture2D[sizes.Length];
        for(int i=0;i<defaults.Length;i++)defaults[i]=artwork;
        PlayerSettings.SetIcons(NamedBuildTarget.Unknown,defaults,IconKind.Application);

        int legacy=SetSingle(AndroidPlatformIconKind.Legacy,artwork);
        int round=SetSingle(AndroidPlatformIconKind.Round,artwork);
        var clear=TransparentCompatibilityLayer();
        var adaptive=PlayerSettings.GetPlatformIcons(target,AndroidPlatformIconKind.Adaptive);
        Need(adaptive.Length>0,"adaptive icon slots missing");
        foreach(var slot in adaptive){
            Need(slot.maxLayerCount==2,"unexpected adaptive layer contract");
            // Verified against this Editor's AndroidPlatformIconKind initializer:
            // index 0 = Background, index 1 = Foreground. Artwork stays intact;
            // the empty foreground satisfies Android's adaptive XML contract.
            slot.SetTextures(new[]{artwork,clear});
        }
        PlayerSettings.SetPlatformIcons(target,AndroidPlatformIconKind.Adaptive,adaptive);
        Verify(AndroidPlatformIconKind.Legacy,artwork,null,legacy);
        Verify(AndroidPlatformIconKind.Round,artwork,null,round);
        Verify(AndroidPlatformIconKind.Adaptive,artwork,clear,adaptive.Length);
        foreach(var texture in PlayerSettings.GetIcons(NamedBuildTarget.Unknown,IconKind.Application))
            Need(texture==artwork,"default icon read-back differs");
        Need(PlayerSettings.GetApplicationIdentifier(target)==identity && PlayerSettings.bundleVersion==version &&
            PlayerSettings.Android.bundleVersionCode==code,"application identity or version changed");
        AssetDatabase.SaveAssets();
        Debug.Log($"FryAppIcon PASS default={defaults.Length} legacy={legacy} round={round} adaptive={adaptive.Length} pngGuid={AssetDatabase.AssetPathToGUID(Artwork)} imported={artwork.width}x{artwork.height} flatArtwork=true transparentCompatibilityForeground=true identityUnchanged=true");
#else
        throw new InvalidOperationException("FryAppIcon requires -buildTarget Android and Android Build Support");
#endif
    }

#if UNITY_ANDROID
    static int SetSingle(PlatformIconKind kind,Texture2D artwork){
        var slots=PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android,kind);
        Need(slots.Length>0,"missing icon slots "+kind);
        foreach(var slot in slots){Need(slot.maxLayerCount==1,"unexpected single-layer icon contract");slot.SetTexture(artwork);}
        PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android,kind,slots);
        return slots.Length;
    }
    static void Verify(PlatformIconKind kind,Texture2D artwork,Texture2D foreground,int count){
        var slots=PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android,kind);
        Need(slots.Length==count,"icon slot count changed "+kind);
        foreach(var slot in slots){
            Need(slot.GetTexture(0)==artwork,"artwork read-back differs "+kind+" "+slot.width);
            if(foreground)Need(slot.GetTexture(1)==foreground,"foreground read-back differs "+slot.width);
        }
    }
    static Texture2D TransparentCompatibilityLayer(){
        var clear=AssetDatabase.LoadAssetAtPath<Texture2D>(ClearLayer);
        if(!clear){
            clear=new Texture2D(2,2,TextureFormat.RGBA32,false){name="FryIconAdaptiveClear",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
            clear.SetPixels(new[]{Color.clear,Color.clear,Color.clear,Color.clear});clear.Apply(false,false);
            AssetDatabase.CreateAsset(clear,ClearLayer);
        }
        Need(clear.width==2 && clear.height==2,"unexpected compatibility texture dimensions");
        foreach(var pixel in clear.GetPixels32())Need(pixel.a==0,"compatibility foreground must be transparent");
        return clear;
    }
#endif
}
