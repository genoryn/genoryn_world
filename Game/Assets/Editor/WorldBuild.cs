using UnityEngine;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using System.IO;
public static class WorldBuild {
 [MenuItem("Genoryn/Build World")]
 public static void Export(){
  var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
  EditorSceneManager.SaveScene(scene,"Assets/Genesis.unity");
  EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene("Assets/Genesis.unity",true)};
  PlayerSettings.companyName="Genoryn World Lab";PlayerSettings.productName="Genoryn World";
  PlayerSettings.bundleVersion="0.4.11";
  PlayerSettings.fullScreenMode=FullScreenMode.FullScreenWindow;
  PlayerSettings.allowFullscreenSwitch=true;
  PlayerSettings.resizableWindow=true;
  PlayerSettings.SplashScreen.showUnityLogo=false;
  PlayerSettings.SplashScreen.show=false;
  const string path="Assets/Resources/GenorynMark.png";
  AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
  var importer=(TextureImporter)AssetImporter.GetAtPath(path);
  if(importer.textureCompression!=TextureImporterCompression.Uncompressed || importer.wrapMode!=TextureWrapMode.Clamp){
   importer.textureCompression=TextureImporterCompression.Uncompressed;
   importer.wrapMode=TextureWrapMode.Clamp;
   importer.SaveAndReimport();
  }
  var icon=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
  if(!icon)throw new BuildFailedException("Genoryn application icon missing");
  foreach(var platform in new[]{NamedBuildTarget.Unknown,NamedBuildTarget.Standalone}){
   var sizes=PlayerSettings.GetIconSizes(platform,IconKind.Application);
   if(sizes.Length==0)continue;
   PlayerSettings.SetIcons(platform,System.Array.ConvertAll(sizes,size=>icon),IconKind.Application);
   Debug.Log("Genoryn icons "+platform.TargetName+" "+string.Join(",",sizes));
  }
  AssetDatabase.SaveAssets();
  PlayerSettings.runInBackground=true;PlayerSettings.forceSingleInstance=false;
  bool audioCheck=System.Environment.GetEnvironmentVariable("GNR_DEV_AUDIO_CHECK")=="1";
  var target=Path.GetFullPath(audioCheck?"../work/sound048/bin":"../Build/0.4.11");Directory.CreateDirectory(target);
  var rep=BuildPipeline.BuildPlayer(new BuildPlayerOptions{
   scenes=new[]{"Assets/Genesis.unity"},locationPathName=Path.Combine(target,"GenorynWorld.exe"),
   target=BuildTarget.StandaloneWindows64,options=BuildOptions.None,
   extraScriptingDefines=audioCheck?new[]{"GNR_SOUND_REVIEW"}:System.Array.Empty<string>()
  });
  if(rep.summary.result!=BuildResult.Succeeded)EditorApplication.Exit(1);
 }
}
