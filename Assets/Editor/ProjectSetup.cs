using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace StarSproutRally.Editor
{
    [InitializeOnLoad]
    public static class ProjectSetup
    {
        static ProjectSetup()
        {
            EditorApplication.delayCall += EnsureScene;
            EditorApplication.delayCall += HandlePlayRequest;
        }

        static void HandlePlayRequest()
        {
            const string request = "Temp/StarSproutPlay.request";
            if (!System.IO.File.Exists(request) || Application.isPlaying || EditorApplication.isCompiling) return;
            System.IO.File.Delete(request);
            EditorSceneManager.OpenScene("Assets/Scenes/Main.unity", OpenSceneMode.Single);
            EditorApplication.isPlaying = true;
        }
        [MenuItem("StarSprout/重建 MVP 場景")]
        public static void EnsureScene()
        {
            if (Application.isPlaying || EditorApplication.isCompiling) return;
            const string path = "Assets/Scenes/Main.unity";
            if (System.IO.File.Exists(path)) return;
            System.IO.Directory.CreateDirectory("Assets/Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("Game Bootstrap").AddComponent<GameBootstrap>();
            EditorSceneManager.SaveScene(scene, path);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(path, true) };
            AssetDatabase.SaveAssets();
            Debug.Log("StarSprout Rally MVP scene created. Press Play!");
        }
    }
}
