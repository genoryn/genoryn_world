using UnityEngine;
using UnityEditor;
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
  PlayerSettings.bundleVersion="0.4.0";PlayerSettings.defaultScreenWidth=1536;PlayerSettings.defaultScreenHeight=864;
  PlayerSettings.fullScreenMode=FullScreenMode.Windowed;PlayerSettings.resizableWindow=true;
  PlayerSettings.runInBackground=true;PlayerSettings.forceSingleInstance=false;
  var target=Path.GetFullPath("../Build/0.4.0");Directory.CreateDirectory(target);
  var rep=BuildPipeline.BuildPlayer(new[]{"Assets/Genesis.unity"},Path.Combine(target,"GenorynWorld.exe"),BuildTarget.StandaloneWindows64,BuildOptions.None);
  if(rep.summary.result!=BuildResult.Succeeded)EditorApplication.Exit(1);
 }
}
