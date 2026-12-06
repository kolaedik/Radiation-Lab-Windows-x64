using System;
using System.IO;
using RadiationLab.Core;
using RadiationLab.Runtime;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace RadiationLab.Editor
{
    public static class LabProjectBuilder
    {
        const string ModelDirectory = "Assets/Art/Models";
        static readonly string[] ScenePaths =
        {
            "Assets/Scenes/01_Attenuation.unity",
            "Assets/Scenes/02_Reflection.unity",
            "Assets/Scenes/03_SecondaryEmission.unity"
        };

        [MenuItem("Radiation Lab/Prepare scenes")]
        public static void PrepareScenes()
        {
            const string modelPath = "Assets/RadiationLab/EquipmentModels.asset";
            var models = AssetDatabase.LoadAssetAtPath<EquipmentModels>(modelPath);
            if (models == null) { models = ScriptableObject.CreateInstance<EquipmentModels>(); AssetDatabase.CreateAsset(models,modelPath); }
            const string materialPath = "Assets/RadiationLab/InstancedSurface.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (material == null)
            {
                material = new Material(Shader.Find("RadiationLab/Surface")) { enableInstancing = true };
                AssetDatabase.CreateAsset(material,materialPath);
            }
            material.enableInstancing = true;
            EditorUtility.SetDirty(material);
            for (int i = 0; i < ScenePaths.Length; i++)
            {
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                var root = new GameObject("Radiation Lab");
                var bootstrap = root.AddComponent<LabBootstrap>(); bootstrap.Scenario = i; bootstrap.Models = models;
                bootstrap.SurfaceShader = Shader.Find("RadiationLab/Surface");
                bootstrap.OutlineShader = Shader.Find("RadiationLab/Selection");
                bootstrap.SurfaceMaterial = material;
                AddScenePreview(root.transform, i, models);
                RenderSettings.skybox = null;
                EditorSceneManager.SaveScene(scene,ScenePaths[i]);
            }
            EditorBuildSettings.scenes = Array.ConvertAll(ScenePaths,path => new EditorBuildSettingsScene(path,true));
            PlayerSettings.productName = "Radiation Lab";
            PlayerSettings.companyName = "Burmalda";
            PlayerSettings.defaultScreenWidth = 1600; PlayerSettings.defaultScreenHeight = 1000;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;
            PlayerSettings.enableFrameTimingStats = true;
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Standalone,ScriptingImplementation.Mono2x);
            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene(ScenePaths[0]);
        }

        static void AddScenePreview(Transform parent, int scenario, EquipmentModels models)
        {
            var cameraObject = new GameObject("Static camera");
            cameraObject.transform.SetParent(parent, false);
            var camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = LabPalette.Background;
            camera.orthographic = true;
            camera.orthographicSize = LabRenderer.CameraSize(scenario, camera.aspect);
            var focus = LabRenderer.CameraFocus(scenario);
            camera.transform.position = new Vector3(8, 21, -22) + focus;
            camera.transform.LookAt(new Vector3(0, 0.7f, 0) + focus);

            // These objects make the scene readable before Play. EditorOnly keeps them out of the build.
            var preview = new GameObject("Scene preview");
            preview.tag = "EditorOnly";
            preview.transform.SetParent(parent, false);
            var floor = PreviewMesh("Floor", LabMeshes.FloorPlane);
            var grid = PreviewMesh("Grid", LabMeshes.Grid);
            var panel = PreviewMesh("Panel", LabMeshes.Panel);
            var sphere = PreviewMesh("Sphere_Pixel", () => LabMeshes.Sphere());
            var coil = PreviewMesh("Coil_Pixel", () => LabMeshes.Torus());
            var rod = PreviewMesh("GraphiteRod", LabMeshes.GraphiteRod);
            var source = PreviewMesh("Source", LabMeshes.Source);
            PreviewObject("Floor", floor, LabPalette.Floor, preview.transform,
                new Vector3(0, -0.45f, 0), new Vector3(200, 1, 200), Quaternion.identity);
            PreviewObject("Grid", grid, LabPalette.Grid, preview.transform,
                Vector3.zero, Vector3.one, Quaternion.identity);

            var world = ScenarioCatalog.Create(scenario);
            if (models.emitter != null)
            {
                var emitterPreview = (GameObject)PrefabUtility.InstantiatePrefab(models.emitter, preview.transform);
                emitterPreview.name = "Излучатель";
                emitterPreview.transform.localPosition = LabRenderer.UnityVector(world.Emitter.Position);
                emitterPreview.transform.localRotation = Quaternion.FromToRotation(Vector3.right,
                    LabRenderer.UnityVector(world.Emitter.Direction));
            }
            else
                PreviewObject("Излучатель", source, LabPalette.Cyan, preview.transform,
                    LabRenderer.UnityVector(world.Emitter.Position), Vector3.one,
                    Quaternion.FromToRotation(Vector3.right, LabRenderer.UnityVector(world.Emitter.Direction)));
            foreach (var body in world.Bodies)
            {
                Mesh mesh = body.Kind == BodyKind.Dosimeter ? sphere : body.Kind == BodyKind.Magnet ? coil : body.Kind == BodyKind.Graphite ? rod : panel;
                GameObject prefab = models.For(body.Kind);
                Color color = body.Kind == BodyKind.Absorber ? LabPalette.Concrete :
                    body.Kind == BodyKind.Mirror || body.Kind == BodyKind.Moderator ? LabPalette.Cyan :
                    body.Kind == BodyKind.Magnet ? LabPalette.Violet :
                    body.Kind == BodyKind.Graphite ? LabPalette.Graphite : LabPalette.Steel;
                if (!body.Enabled) color *= 0.35f;
                var size = LabRenderer.UnityVector(body.Size);
                if (body.Kind == BodyKind.Magnet) size *= 0.7f;
                if (prefab != null)
                {
                    var item = (GameObject)PrefabUtility.InstantiatePrefab(prefab, preview.transform);
                    item.name = body.Name;
                    item.transform.localPosition = LabRenderer.UnityVector(body.Position);
                    item.transform.localScale = LabRenderer.UnityVector(body.Size);
                    item.transform.localRotation = Quaternion.Euler(0, body.Yaw * Mathf.Rad2Deg, 0);
                    if (body.Kind == BodyKind.Magnet && !body.Enabled)
                    {
                        var offMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/MagnetOff.mat");
                        foreach (var renderer in item.GetComponentsInChildren<MeshRenderer>())
                            renderer.sharedMaterial = offMaterial;
                    }
                }
                else
                    PreviewObject(body.Name, mesh, color, preview.transform,
                        LabRenderer.UnityVector(body.Position), size,
                        Quaternion.Euler(0, body.Yaw * Mathf.Rad2Deg, 0));
            }
        }

        static Mesh PreviewMesh(string name, Func<Mesh> create)
        {
            string path = ModelDirectory + "/" + name + ".asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh != null) return mesh;
            Directory.CreateDirectory(ModelDirectory);
            mesh = create();
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        static void PreviewObject(string name, Mesh mesh, Color color, Transform parent,
            Vector3 position, Vector3 scale, Quaternion rotation)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            go.transform.localRotation = rotation;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = PreviewMaterial(color);
            if (name == "Floor" || name == "Grid")
            {
                var properties = new MaterialPropertyBlock();
                properties.SetFloat("_Pattern", 0);
                renderer.SetPropertyBlock(properties);
            }
        }

        static Material PreviewMaterial(Color color)
        {
            string hex = ColorUtility.ToHtmlStringRGB(color);
            string path = ModelDirectory + "/Color_" + hex + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            Directory.CreateDirectory(ModelDirectory);
            material = new Material(Shader.Find("RadiationLab/Surface"));
            material.color = color;
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        [MenuItem("Radiation Lab/Build Windows")]
        public static void BuildWindows()
        {
            PrepareScenes();
            Directory.CreateDirectory("Builds/Windows");
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = ScenePaths,
                locationPathName = "Builds/Windows/RadiationLab.exe",
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            });
            if (report.summary.result != BuildResult.Succeeded) throw new Exception("Player build failed: " + report.summary.result);
        }
    }
}
