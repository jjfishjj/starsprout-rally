using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace StarSproutRally.Editor
{
    public static class WindowsBuild
    {
        public const string OutputPath = "Builds/Windows/StarSproutRally.exe";
        const string MaterialDirectory = "Assets/Resources/Materials";
        const string LitMaterialPath = MaterialDirectory + "/StarSproutLit.mat";
        const string TransparentMaterialPath = MaterialDirectory + "/StarSproutTransparent.mat";

        [InitializeOnLoadMethod]
        static void InitializeRuntimeAssets()
        {
            EditorApplication.delayCall += EnsureRuntimeAssets;
        }

        public static void EnsureRuntimeAssets()
        {
            if (Application.isPlaying || EditorApplication.isCompiling) return;
            Directory.CreateDirectory(MaterialDirectory);
            Shader shader = Shader.Find("Standard");
            if (!shader) throw new System.InvalidOperationException("Unity Standard shader is unavailable.");

            Material lit = AssetDatabase.LoadAssetAtPath<Material>(LitMaterialPath);
            if (!lit)
            {
                lit = new Material(shader) { name = "StarSprout Lit", enableInstancing = true };
                AssetDatabase.CreateAsset(lit, LitMaterialPath);
            }
            else lit.shader = shader;

            Material transparent = AssetDatabase.LoadAssetAtPath<Material>(TransparentMaterialPath);
            if (!transparent)
            {
                transparent = new Material(shader) { name = "StarSprout Transparent", enableInstancing = true };
                AssetDatabase.CreateAsset(transparent, TransparentMaterialPath);
            }
            else transparent.shader = shader;
            RuntimeArt.ConfigureTransparent(transparent);
            EditorUtility.SetDirty(lit);
            EditorUtility.SetDirty(transparent);
            AssetDatabase.SaveAssets();
        }

        [MenuItem("StarSprout/建置 Windows 版本")]
        public static void Build()
        {
            EnsureRuntimeAssets();
            Directory.CreateDirectory(Path.GetDirectoryName(OutputPath));
            string[] scenes = { "Assets/Scenes/Main.unity" };
            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = OutputPath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;
            if (summary.result == BuildResult.Succeeded)
                Debug.Log($"STARSPROUT_WINDOWS_BUILD_PASS path={OutputPath} bytes={summary.totalSize}");
            else
                Debug.LogError($"STARSPROUT_WINDOWS_BUILD_FAIL result={summary.result} errors={summary.totalErrors}");
        }
    }
}
