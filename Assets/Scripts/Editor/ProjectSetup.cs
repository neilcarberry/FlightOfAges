using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SkyAges.Editor
{
    public static class ProjectSetup
    {
        [MenuItem("Sky Ages/Run Project Setup")]
        public static void Run()
        {
            System.IO.Directory.CreateDirectory("Assets/Resources");
            System.IO.Directory.CreateDirectory("Assets/Scenes");
            System.IO.Directory.CreateDirectory("Assets/Settings");
            SetupURP();
            Make("Flat", "Universal Render Pipeline/Lit", m => { m.SetFloat("_Smoothness", 0.1f); m.SetFloat("_Metallic", 0f); });
            Make("Glow", "Universal Render Pipeline/Unlit", null);
            Make("Sky", "Universal Render Pipeline/Unlit", null);
            EnsureGhostMaterials();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var cam = new GameObject("Main Camera") { tag = "MainCamera" };
            cam.AddComponent<Camera>(); cam.AddComponent<AudioListener>();
            EditorSceneManager.SaveScene(scene, "Assets/Scenes/Main.unity");
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene("Assets/Scenes/Main.unity", true) };

            PlayerSettings.productName = "Sky Ages";
            PlayerSettings.companyName = "SkyAges";
            AssetDatabase.SaveAssets();
            Debug.Log("Sky Ages setup complete.");
        }

        static void SetupURP()
        {
            const string assetPath = "Assets/Settings/SkyAges_URP.asset", rendPath = "Assets/Settings/SkyAges_URP_Renderer.asset";
            var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(assetPath);
            if (asset == null)
            {
                var data = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(data, rendPath);
                asset = UniversalRenderPipelineAsset.Create(data);
                AssetDatabase.CreateAsset(asset, assetPath);
            }
            asset.supportsHDR = true;
            EditorUtility.SetDirty(asset);
            GraphicsSettings.defaultRenderPipeline = asset;
            int current = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++) { QualitySettings.SetQualityLevel(i, false); QualitySettings.renderPipeline = asset; }
            QualitySettings.SetQualityLevel(current, false);
            AssetDatabase.SaveAssets();
        }

        /// <summary>Transparent twins of Flat and Glow, used by Prim.Ghost (e.g. the see-through trench boss). Created if missing.</summary>
        [InitializeOnLoadMethod]
        static void AutoEnsureGhostMaterials() { EditorApplication.delayCall += EnsureGhostMaterials; }

        public static void EnsureGhostMaterials()
        {
            System.IO.Directory.CreateDirectory("Assets/Resources");
            bool missing = AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/FlatGhost.mat") == null || AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/GlowGhost.mat") == null;
            EnsureSceneryMaterials();
            if (!missing) return;
            Make("FlatGhost", "Universal Render Pipeline/Lit", m => { m.SetFloat("_Smoothness", 0.1f); m.SetFloat("_Metallic", 0f); MakeTransparent(m); });
            Make("GlowGhost", "Universal Render Pipeline/Unlit", MakeTransparent);
            AssetDatabase.SaveAssets();
        }

        /// <summary>Materials for the painted scenery (SkyAges/Scenery and SkyAges/SceneryFX shaders). Created if missing.</summary>
        public static void EnsureSceneryMaterials()
        {
            System.IO.Directory.CreateDirectory("Assets/Resources");
            if (Shader.Find("SkyAges/Scenery") == null || Shader.Find("SkyAges/SceneryFX") == null) return;      // shaders not imported yet
            if (AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/Scenery.mat") == null) Make("Scenery", "SkyAges/Scenery", null);
            if (AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/SceneryAlpha.mat") == null)
                Make("SceneryAlpha", "SkyAges/SceneryFX", m => { m.SetFloat("_SrcBlend", 5f); m.SetFloat("_DstBlend", 10f); m.renderQueue = 3000; });
            if (AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/SceneryAdd.mat") == null)
                Make("SceneryAdd", "SkyAges/SceneryFX", m => { m.SetFloat("_SrcBlend", 1f); m.SetFloat("_DstBlend", 1f); m.renderQueue = 3010; });
            AssetDatabase.SaveAssets();
        }

        static void MakeTransparent(Material m)
        {
            m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f);                         // transparent, alpha blend
            m.SetFloat("_SrcBlend", 5f); m.SetFloat("_DstBlend", 10f);                    // SrcAlpha, OneMinusSrcAlpha
            m.SetFloat("_SrcBlendAlpha", 1f); m.SetFloat("_DstBlendAlpha", 10f);
            m.SetFloat("_ZWrite", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.DisableKeyword("_ALPHATEST_ON");
            m.SetShaderPassEnabled("ShadowCaster", false);
            m.renderQueue = 3000;
        }

        static void Make(string name, string shader, System.Action<Material> tweak)
        {
            string path = "Assets/Resources/" + name + ".mat";
            var sh = Shader.Find(shader);
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, path); }
            else m.shader = sh;
            if (tweak != null) tweak(m);
            EditorUtility.SetDirty(m);
        }

        [MenuItem("Sky Ages/Build Windows Player")]
        public static void BuildWindows()
        {
            EnsureGhostMaterials(); EnsureSceneryMaterials();
            var opts = new BuildPlayerOptions { scenes = new[] { "Assets/Scenes/Main.unity" }, locationPathName = "Builds/SkyAges.exe", target = BuildTarget.StandaloneWindows64 };
            BuildPipeline.BuildPlayer(opts);
        }

        /// <summary>
        /// Browser build into Builds/WebGL: a folder of static files any web host can serve (gzip with a built-in
        /// decompression fallback, so no special server headers are needed). Exits non-zero in batch mode if the build fails.
        /// </summary>
        [MenuItem("Sky Ages/Build WebGL")]
        public static void BuildWebGL()
        {
            EnsureGhostMaterials(); EnsureSceneryMaterials();
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.nameFilesAsHashes = true;                     // content-hashed names: hosts can cache them forever
            PlayerSettings.WebGL.template = "PROJECT:SkyAges";                 // Assets/WebGLTemplates/SkyAges: fills the window at 16:9
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
            PlayerSettings.defaultWebScreenWidth = 1280; PlayerSettings.defaultWebScreenHeight = 720;
            PlayerSettings.runInBackground = false;
            var opts = new BuildPlayerOptions { scenes = new[] { "Assets/Scenes/Main.unity" }, locationPathName = "Builds/WebGL", target = BuildTarget.WebGL };
            var report = BuildPipeline.BuildPlayer(opts);
            Debug.Log("WebGL build: " + report.summary.result + "  " + (report.summary.totalSize / (1024 * 1024)) + " MB");
            if (Application.isBatchMode && report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) EditorApplication.Exit(1);
        }
    }
}
