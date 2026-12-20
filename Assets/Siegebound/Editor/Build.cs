using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Siegebound
{
    public static class Build
    {
        const string Scene = "Assets/Siegebound/Battlefield.unity";
        [MenuItem("Siegebound/Generate Battlefield")]
        public static void Generate()
        {
            const string path = "Assets/Siegebound/FieldPipeline.asset";
            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
            if (!pipeline)
            {
                var renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(renderer, "Assets/Siegebound/FieldRenderer.asset");
                pipeline = UniversalRenderPipelineAsset.Create(renderer);
                AssetDatabase.CreateAsset(pipeline, path);
            }
            GraphicsSettings.defaultRenderPipeline = pipeline;
            // All instancing materials are created at runtime. Retain their shader variants.
            var settings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset")[0]);
            var stripping = settings.FindProperty("m_InstancingStripping");
            if (stripping == null) throw new BuildFailedException("Verify instancing stripping settings");
            stripping.intValue = 2; // KeepAll
            settings.ApplyModifiedPropertiesWithoutUndo();
            QualitySettings.renderPipeline = pipeline;
            PlayerSettings.productName = "SIEGEBOUND";
            PlayerSettings.iOS.targetDevice = iOSTargetDevice.iPhoneOnly;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, "com.siegebound.battlefield");
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.iOS, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.iOS, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.iOS, new[] { GraphicsDeviceType.Metal });
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("Battlefield").AddComponent<Sandbox>();
            if (!EditorSceneManager.SaveScene(scene, Scene)) throw new BuildFailedException("Scene generation failed");
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Scene, true) };
            AssetDatabase.SaveAssets();
        }

        public static void Export()
        {
            Generate();
            var report = BuildPipeline.BuildPlayer(new[] { Scene }, "Builds/iOS", BuildTarget.iOS, BuildOptions.None);
            if (report.summary.result != BuildResult.Succeeded) throw new BuildFailedException(report.summary.result.ToString());
        }
    }
}
