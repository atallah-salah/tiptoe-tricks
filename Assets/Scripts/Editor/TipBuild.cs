using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;

// Headless WebGL build (same approach as stealth-top TopBuild / hell HellBuild): the scene is generated, not hand-edited.
public static class TipBuild
{
    const string ScenePath = "Assets/Scenes/Main.unity";
    [MenuItem("Tiptoe/Build WebGL")]
    public static void BuildWebGL()
    {
        AssetDatabase.Refresh();
        System.IO.Directory.CreateDirectory("Assets/Scenes");
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var cam = new GameObject("Main Camera").AddComponent<Camera>(); cam.tag = "MainCamera"; cam.orthographic = true; cam.orthographicSize = 3.4f;
        cam.transform.position = new Vector3(0, 0, -10); cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color32(104, 150, 70, 255);
        cam.gameObject.AddComponent<AudioListener>();
        var es = new GameObject("EventSystem"); es.AddComponent<EventSystem>(); es.AddComponent<StandaloneInputModule>();
        new GameObject("Game").AddComponent<Game>();
        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        PlayerSettings.companyName = "atallah"; PlayerSettings.productName = "Tiptoe Tricks"; PlayerSettings.bundleVersion = "0.1.0";
        PlayerSettings.colorSpace = ColorSpace.Gamma;
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
        PlayerSettings.WebGL.template = "PROJECT:Tiptoe";
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip; PlayerSettings.WebGL.decompressionFallback = true;
        PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
        PlayerSettings.runInBackground = true;
        PlayerSettings.SetManagedStrippingLevel(BuildTargetGroup.WebGL, ManagedStrippingLevel.Low);
        PlayerSettings.SplashScreen.show = false;
        QualitySettings.antiAliasing = 0;
        PlayerSettings.WebGL.exceptionSupport = System.Environment.GetEnvironmentVariable("TIP_DEV") == "1" ? WebGLExceptionSupport.FullWithStacktrace : WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
        var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { ScenePath }, locationPathName = "Build/WebGL", target = BuildTarget.WebGL, options = System.Environment.GetEnvironmentVariable("TIP_DEV") == "1" ? BuildOptions.Development : BuildOptions.None });
        Debug.Log("TIPTOE BUILD RESULT: " + r.summary.result + " size=" + r.summary.totalSize);
        EditorApplication.Exit(r.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded ? 0 : 1);
    }
}

// Painted art keeps full quality: uncompressed, trilinear mips (smooth when zoomed out), floors repeat.
public class TipTexImport : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!assetPath.Contains("Resources/art/")) return;
        var t = (TextureImporter)assetImporter;
        t.textureType = TextureImporterType.Default; t.alphaIsTransparency = true; t.mipmapEnabled = true;
        t.filterMode = FilterMode.Trilinear; t.textureCompression = TextureImporterCompression.Uncompressed; t.maxTextureSize = 4096;
        t.npotScale = TextureImporterNPOTScale.None; t.isReadable = false; t.anisoLevel = 2;
        t.wrapMode = assetPath.Contains("floor_") ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
        t.sRGBTexture = true;
    }
}
