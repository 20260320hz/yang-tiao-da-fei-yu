using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Luma;
using Object=UnityEngine.Object;

public static class FryVoiceMaker {
    public static void Bake(){
        if(!Application.isBatchMode)throw new InvalidOperationException("Batch only");
        AssetDatabase.Refresh();
        foreach(var file in Directory.GetFiles("Assets/Reef/Voice","*.wav")){
            var importer=AssetImporter.GetAtPath(file.Replace('\\','/')) as AudioImporter;
            if(!importer)throw new InvalidOperationException("Missing audio importer "+file);
            importer.forceToMono=true;importer.loadInBackground=false;
            var sample=importer.defaultSampleSettings;
            sample.preloadAudioData=true;
            sample.loadType=AudioClipLoadType.DecompressOnLoad;
            sample.compressionFormat=AudioCompressionFormat.PCM;
            sample.sampleRateSetting=AudioSampleRateSetting.PreserveSampleRate;
            importer.defaultSampleSettings=sample;importer.SaveAndReimport();
        }
        EditorSceneManager.OpenScene("Assets/Scenes/FirstLight.unity");
        var game=Object.FindFirstObjectByType<FirstLight>();
        if(!game)throw new InvalidOperationException("Missing FirstLight");
        Bind(game);
        EditorSceneManager.MarkSceneDirty(game.gameObject.scene);
        EditorSceneManager.SaveScene(game.gameObject.scene);
        AssetDatabase.SaveAssets();
        Debug.Log("FryVoiceMaker PASS 12 cues / 24 offline clips");
    }
    public static void Bind(FirstLight game){
        var voice=game.GetComponent<FryVoice>();
        if(!voice)voice=game.gameObject.AddComponent<FryVoice>();
        var cues=(FryVoice.Cue[])Enum.GetValues(typeof(FryVoice.Cue));
        voice.banks=new FryVoice.CueBank[cues.Length];
        for(int i=0;i<cues.Length;i++){
            var clips=new AudioClip[2];
            for(int j=0;j<2;j++){
                clips[j]=AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/Reef/Voice/Fry{cues[i]}{j}.wav");
                if(!clips[j] || clips[j].length<.15f || clips[j].length>4)
                    throw new InvalidOperationException("Invalid voice "+cues[i]+j);
            }
            voice.banks[i]=new FryVoice.CueBank{cue=cues[i],clips=clips};
        }
        voice.volume=.8f;voice.spatialMix=.85f;
        EditorUtility.SetDirty(voice);
    }
}
