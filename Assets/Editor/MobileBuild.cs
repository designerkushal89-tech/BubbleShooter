using System.IO; using UnityEditor; using UnityEditor.Build; using UnityEditor.Build.Reporting; using UnityEngine; using UnityEngine.Rendering;
// Menu: Bubble Shooter > ...   Mobile settings, shader templates and APK build.
public static class MobileBuild {
  const string Dir = "Assets/Resources/ShaderKeep/";
  static Material Mat(string name, string shader) {
    var m = AssetDatabase.LoadAssetAtPath<Material>(Dir + name + ".mat"); if (m != null) return m;
    m = new Material(Shader.Find(shader)); AssetDatabase.CreateAsset(m, Dir + name + ".mat"); return m;
  }
  [MenuItem("Bubble Shooter/1. Mobile settings lagao")]
  public static void Setup() {
    Directory.CreateDirectory(Dir); AssetDatabase.Refresh();
    Mat("KeepLit", "Universal Render Pipeline/Lit"); Mat("KeepUnlit", "Universal Render Pipeline/Unlit"); Mat("KeepSprite", "Sprites/Default");
    var e = Mat("KeepLitEmission", "Universal Render Pipeline/Lit"); e.EnableKeyword("_EMISSION"); e.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None; e.SetColor("_EmissionColor", Color.white); EditorUtility.SetDirty(e);
    var i = Mat("KeepIce", "Universal Render Pipeline/Unlit"); i.SetFloat("_Surface", 1); i.SetFloat("_Blend", 0); i.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); i.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha); i.SetFloat("_ZWrite", 0);
    i.SetOverrideTag("RenderType", "Transparent"); i.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); i.renderQueue = 3000; EditorUtility.SetDirty(i);
    PlayerSettings.productName = "Bubble Shooter 3D";
    PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
    if (PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android).Contains("unity.template")) PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.example.bubbleshooter3d");
    PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP); PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
    const string icon = "Assets/AppIcon.png";
    if (!File.Exists(icon)) { File.WriteAllBytes(icon, Bubble3D.Art.AppIcon().EncodeToPNG()); AssetDatabase.ImportAsset(icon); }
    PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { AssetDatabase.LoadAssetAtPath<Texture2D>(icon) }, IconKind.Any);
    // Game uses the classic Input Manager (touch + IMGUI). "Both" is not supported on Android.
    var ps = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]); ps.FindProperty("activeInputHandler").intValue = 0; ps.ApplyModifiedPropertiesWithoutUndo();
    AssetDatabase.SaveAssets(); Debug.Log("MOBILESETUP done");
  }
  static bool Build(BuildTarget t, string path, BuildOptions o) {
    var r = BuildPipeline.BuildPlayer(new[] { "Assets/Scenes/SampleScene.unity" }, path, t, o);
    Debug.Log("TESTBUILD " + t + " " + r.summary.result + " errors=" + r.summary.totalErrors + " size=" + r.summary.totalSize / 1048576 + "MB"); return r.summary.result == BuildResult.Succeeded;
  }
  [MenuItem("Bubble Shooter/2. Android APK banao")]
  public static void Apk() { Setup(); if (Build(BuildTarget.Android, "Build/BubbleShooter3D.apk", BuildOptions.None)) EditorUtility.RevealInFinder("Build/BubbleShooter3D.apk"); }
  public static void CliSetup() { Setup(); EditorApplication.Exit(0); }
  public static void CliWin() { PlayerSettings.fullScreenMode = FullScreenMode.Windowed; PlayerSettings.runInBackground = true; EditorApplication.Exit(Build(BuildTarget.StandaloneWindows64, "Build/BubbleShooter.exe", BuildOptions.Development) ? 0 : 1); }
  public static void CliApk() { EditorApplication.Exit(Build(BuildTarget.Android, "Build/BubbleShooter3D.apk", BuildOptions.None) ? 0 : 1); }
}
