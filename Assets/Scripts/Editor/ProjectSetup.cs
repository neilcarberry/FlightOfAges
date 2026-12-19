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
            var opts = new BuildPlayerOptions { scenes = new[] { "Assets/Scenes/Main.unity" }, locationPathName = "Builds/SkyAges.exe", target = BuildTarget.StandaloneWindows64 };
            BuildPipeline.BuildPlayer(opts);
        }
    }
}
