using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace RumoAoTopo.EditorTools
{
    /// <summary>Menu "Rumo ao Topo": configura o projeto e gera a cena do protótipo em 1 clique.</summary>
    public static class PrototypeSetup
    {
        public const string ScenePath = "Assets/_Project/Scenes/Prototype.unity";
        const string MaterialsDir = "Assets/_Project/Resources/RumoAoTopo";

        [MenuItem("Rumo ao Topo/1. Configurar projeto e criar cena do protótipo", priority = 0)]
        public static void Setup()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            SetupSilently();
            EditorUtility.DisplayDialog("Rumo ao Topo",
                "Pronto! A cena do protótipo foi criada e aberta.\n\nAperte Play (▶) para testar.", "OK");
        }

        /// <summary>Mesma configuração, sem janelas (usada pelo build por linha de comando).</summary>
        public static void SetupSilently()
        {
            Directory.CreateDirectory("Assets/_Project/Scenes");
            Directory.CreateDirectory(MaterialsDir);
            AssetDatabase.Refresh();

            CreateBaseMaterials();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            new GameObject("PrototypeBootstrap").AddComponent<PrototypeBootstrap>();
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };

            ConfigurePlayer();
            AssetDatabase.SaveAssets();

            Debug.Log("[Rumo ao Topo] Projeto configurado. Cena criada em " + ScenePath + ".");
        }

        [MenuItem("Rumo ao Topo/2. Abrir cena do protótipo", priority = 1)]
        public static void OpenScene()
        {
            if (!File.Exists(ScenePath))
            {
                Setup();
                return;
            }
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(ScenePath);
        }

        [MenuItem("Rumo ao Topo/3. Apagar save local da carreira", priority = 20)]
        public static void DeleteSave()
        {
            var path = Path.Combine(Application.persistentDataPath, "career_v1.json");
            if (File.Exists(path)) File.Delete(path);
            PlayerPrefs.DeleteKey("rat.tutorial.done");
            Debug.Log("[Rumo ao Topo] Save local apagado: " + path);
        }

        static void CreateBaseMaterials()
        {
            bool srp = GraphicsSettings.currentRenderPipeline != null;
            CreateMaterial("Lit", Shader.Find(srp ? "Universal Render Pipeline/Lit" : "Standard"));
            CreateMaterial("Unlit", Shader.Find(srp ? "Universal Render Pipeline/Unlit" : "Unlit/Color"));
        }

        static void CreateMaterial(string name, Shader shader)
        {
            if (shader == null)
            {
                Debug.LogWarning($"[Rumo ao Topo] Shader para '{name}' não encontrado.");
                return;
            }
            string path = $"{MaterialsDir}/{name}.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null)
            {
                existing.shader = shader;
                EditorUtility.SetDirty(existing);
            }
            else AssetDatabase.CreateAsset(new Material(shader), path);
        }

        /// <summary>Jogo vertical (retrato), Android IL2CPP ARM64.</summary>
        public static void ConfigurePlayer()
        {
            PlayerSettings.companyName = "RumoAoTopo";
            PlayerSettings.productName = "Rumo ao Topo";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.dougstudios.rumoaotopo");
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        }
    }
}
