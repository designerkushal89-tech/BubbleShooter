using System.IO; using UnityEditor; using UnityEditor.Build; using UnityEditor.Build.Reporting; using UnityEngine; using UnityEngine.Rendering;
// Menu: Bubble Shooter > ...   Mobile settings, shader templates and APK build.
public static class MobileBuild {
  const string Dir = "Assets/Resources/ShaderKeep/";
  static Material Mat(string name, string shader) {
    var m = AssetDatabase.LoadAssetAtPath<Material>(Dir + name + ".mat"); if (m != null) return m;
    m = new Material(Shader.Find(shader)); AssetDatabase.CreateAsset(m, Dir + name + ".mat"); return m;
  }
  [MenuItem("Bubble Shooter/1. Apply mobile settings")]
  public static void Setup() {
    Directory.CreateDirectory(Dir); AssetDatabase.Refresh();
    Mat("KeepLit", "Universal Render Pipeline/Lit"); Mat("KeepUnlit", "Universal Render Pipeline/Unlit"); Mat("KeepSprite", "Sprites/Default");
    var e = Mat("KeepLitEmission", "Universal Render Pipeline/Lit"); e.EnableKeyword("_EMISSION"); e.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None; e.SetColor("_EmissionColor", Color.white); EditorUtility.SetDirty(e);
    var i = Mat("KeepIce", "Universal Render Pipeline/Unlit"); i.SetFloat("_Surface", 1); i.SetFloat("_Blend", 0); i.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); i.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha); i.SetFloat("_ZWrite", 0);
    i.SetOverrideTag("RenderType", "Transparent"); i.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); i.renderQueue = 3000; EditorUtility.SetDirty(i);
    PlayerSettings.productName = "Bubble Shooter 3D";
    PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
    if (PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android).Contains("unity.template")) PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.example.bubbleshooter3d");
    PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP); PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARMv7 | AndroidArchitecture.ARM64; // many cheaper phones run only 32-bit apps
    const string icon = "Assets/AppIcon.png";
    PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { AssetDatabase.LoadAssetAtPath<Texture2D>(icon) }, IconKind.Any);
    // Game uses the classic Input Manager (touch + IMGUI). "Both" is not supported on Android.
    var ps = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]); ps.FindProperty("activeInputHandler").intValue = 0;
    // the loading picture is shown while the engine starts, so the screen is not black
    var sp = ps.FindProperty("androidSplashScreen"); if (sp != null) sp.objectReferenceValue = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Splash.png"); ps.FindProperty("AndroidSplashScreenScale").intValue = (int)AndroidSplashScreenScale.ScaleToFill; ps.FindProperty("m_ShowUnitySplashScreen").boolValue = false; ps.FindProperty("m_SplashScreenBackgroundColor").colorValue = new Color(.03f, .05f, .16f);
    // the game draws its own light: no HDR, no shadows, no extra camera copies. Saves a lot on phones
    var rp = AssetDatabase.LoadMainAssetAtPath("Assets/Settings/Mobile_RPAsset.asset"); if (rp != null) { var so = new SerializedObject(rp); so.FindProperty("m_SupportsHDR").boolValue = false; so.FindProperty("m_MainLightShadowsSupported").boolValue = false; so.FindProperty("m_AdditionalLightsRenderingMode").intValue = 0; so.FindProperty("m_AdditionalLightShadowsSupported").boolValue = false; so.FindProperty("m_RequireDepthTexture").boolValue = false; so.FindProperty("m_RequireOpaqueTexture").boolValue = false; so.FindProperty("m_MSAA").intValue = 1; so.FindProperty("m_RenderScale").floatValue = 1; so.ApplyModifiedPropertiesWithoutUndo(); } ps.ApplyModifiedPropertiesWithoutUndo();
    AssetDatabase.SaveAssets(); Debug.Log("MOBILESETUP done");
  }
  static bool Build(BuildTarget t, string path, BuildOptions o) {
    var r = BuildPipeline.BuildPlayer(new[] { "Assets/Scenes/SampleScene.unity" }, path, t, o);
    Debug.Log("TESTBUILD " + t + " " + r.summary.result + " errors=" + r.summary.totalErrors + " size=" + r.summary.totalSize / 1048576 + "MB"); return r.summary.result == BuildResult.Succeeded;
  }
  [MenuItem("Bubble Shooter/2. Build Android APK")]
  public static void Apk() { Setup(); if (Build(BuildTarget.Android, "Build/BubbleShooter3D.apk", BuildOptions.None)) EditorUtility.RevealInFinder("Build/BubbleShooter3D.apk"); }
  public static void CliSetup() { Setup(); EditorApplication.Exit(0); }
  public static void CliWin() { PlayerSettings.fullScreenMode = FullScreenMode.Windowed; PlayerSettings.runInBackground = true; EditorApplication.Exit(Build(BuildTarget.StandaloneWindows64, System.Environment.GetEnvironmentVariable("BUBBLE_OUT") ?? "Build/BubbleShooter.exe", BuildOptions.Development) ? 0 : 1); }
  // BUBBLE_ARCH=v7: light 32-bit Mono build for a quick test on an older phone. Not for the store.
  public static void CliApk() { Setup(); if (System.Environment.GetEnvironmentVariable("BUBBLE_ARCH") == "v7") { PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.Mono2x); PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Android, ManagedStrippingLevel.Disabled); PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARMv7; PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 }); } EditorUserBuildSettings.exportAsGoogleAndroidProject = System.Environment.GetEnvironmentVariable("BUBBLE_EXPORT") == "1"; string f = System.Environment.GetEnvironmentVariable("BUBBLE_OUT") ?? "Build/BubbleShooter3D.apk"; Directory.CreateDirectory(Path.GetDirectoryName(f)); EditorApplication.Exit(Build(BuildTarget.Android, f, BuildOptions.None) ? 0 : 1); }
}
// Import settings for the design pictures and the music.
class UiImport : AssetPostprocessor {
  void OnPreprocessTexture() {
    if (!assetPath.StartsWith("Assets/Resources/UI/")) return; var t = (TextureImporter)assetImporter; bool sheet = Path.GetFileName(assetPath).StartsWith("s_") || Path.GetFileName(assetPath).StartsWith("bg");
    t.textureType = TextureImporterType.Default; t.mipmapEnabled = false; t.wrapMode = TextureWrapMode.Clamp; t.npotScale = TextureImporterNPOTScale.None; t.maxTextureSize = 2048; t.alphaIsTransparency = !sheet; t.isReadable = false; t.textureCompression = TextureImporterCompression.CompressedHQ; string file = Path.GetFileName(assetPath);
    if (file.StartsWith("set_") || file == "balls.png") { t.mipmapEnabled = true; t.mipMapBias = -.5f; } if (file == "laser_parts.png") { t.sRGBTexture = false; t.alphaIsTransparency = false; } // bubbles are drawn small; the laser parts are masks
    var a = t.GetPlatformTextureSettings("Android"); a.overridden = true; a.maxTextureSize = 2048; a.format = sheet ? TextureImporterFormat.ASTC_6x6 : TextureImporterFormat.ASTC_4x4; t.SetPlatformTextureSettings(a);
  }
  void OnPreprocessAudio() { if (!assetPath.EndsWith("Sfx/music.wav")) return; var a = (AudioImporter)assetImporter; var s = a.defaultSampleSettings; s.loadType = AudioClipLoadType.Streaming; s.compressionFormat = AudioCompressionFormat.Vorbis; s.quality = .45f; a.defaultSampleSettings = s; }
}
