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
            if (!missing) return;
            Make("FlatGhost", "Universal Render Pipeline/Lit", m => { m.SetFloat("_Smoothness", 0.1f); m.SetFloat("_Metallic", 0f); MakeTransparent(m); });
            Make("GlowGhost", "Universal Render Pipeline/Unlit", MakeTransparent);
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
            EnsureGhostMaterials();
            var opts = new BuildPlayerOptions { scenes = new[] { "Assets/Scenes/Main.unity" }, locationPathName = "Builds/SkyAges.exe", target = BuildTarget.StandaloneWindows64 };
            BuildPipeline.BuildPlayer(opts);
        }
    }
}
