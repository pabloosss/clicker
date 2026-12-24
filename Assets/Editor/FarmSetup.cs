using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Potato.Editor
{
    // Use Unity's own editor factories so package references match the installed URP.
    public static class FarmSetup
    {
        const string ScenePath = "Assets/Scenes/Farma.unity";

        [InitializeOnLoadMethod]
        static void OnLoad() => EditorApplication.delayCall += Prepare;

        [MenuItem("Potato Empire/Przygotuj projekt")]
        public static void Prepare()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Pipeline.asset");
            if (!pipeline)
            {
                var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>("Assets/PipelineRenderer.asset");
                if (!renderer)
                {
                    renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                    AssetDatabase.CreateAsset(renderer, "Assets/PipelineRenderer.asset");
                }
                pipeline = UniversalRenderPipelineAsset.Create(renderer);
                pipeline.shadowDistance = 55;
                pipeline.msaaSampleCount = 4;
                AssetDatabase.CreateAsset(pipeline, "Assets/Pipeline.asset");
            }
            if (GraphicsSettings.defaultRenderPipeline != pipeline)
                GraphicsSettings.defaultRenderPipeline = pipeline;
            if (QualitySettings.renderPipeline != pipeline)
                QualitySettings.renderPipeline = pipeline;
            AssetDatabase.SaveAssets();
            var active = SceneManager.GetActiveScene();
            if (active.isLoaded && !active.isDirty && string.IsNullOrEmpty(active.path) && SceneManager.sceneCount == 1)
                EditorSceneManager.OpenScene(ScenePath);
        }
    }
}
