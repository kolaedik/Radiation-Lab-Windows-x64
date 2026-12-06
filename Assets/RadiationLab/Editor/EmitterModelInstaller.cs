using System;
using RadiationLab.Runtime;
using UnityEditor;
using UnityEngine;

namespace RadiationLab.Editor
{
    public static class EmitterModelInstaller
    {
        [MenuItem("Radiation Lab/Connect emitter model")]
        public static void Install()
        {
            const string modelPath = "Assets/Art/Models/Emitter.fbx";
            const string texturePath = "Assets/Art/Models/Emitter.png";
            const string materialPath = "Assets/Art/Materials/Emitter.mat";
            const string prefabPath = "Assets/Art/Prefabs/Emitter.prefab";

            var model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            if (model == null || texture == null)
                throw new InvalidOperationException("Emitter.fbx and Emitter.png must be in Assets/Art/Models.");

            var textureImporter = (TextureImporter)AssetImporter.GetAtPath(texturePath);
            textureImporter.filterMode = FilterMode.Point;
            textureImporter.mipmapEnabled = false;
            textureImporter.textureCompression = TextureImporterCompression.Uncompressed;
            textureImporter.SaveAndReimport();

            System.IO.Directory.CreateDirectory("Assets/Art/Materials");
            System.IO.Directory.CreateDirectory("Assets/Art/Prefabs");
            var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (material == null)
            {
                material = new Material(Shader.Find("Unlit/Texture"));
                AssetDatabase.CreateAsset(material, materialPath);
            }
            material.shader = Shader.Find("Unlit/Texture");
            material.mainTexture = texture;
            material.color = Color.white;
            EditorUtility.SetDirty(material);

            var root = new GameObject("Emitter");
            try
            {
                var art = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform);
                // The nozzle points along the FBX's -X axis; the simulation emits along +X.
                art.transform.localRotation = Quaternion.Euler(0, 180, 0);
                art.transform.localPosition = new Vector3(-0.59f, -0.34f, 0);
                foreach (var renderer in art.GetComponentsInChildren<MeshRenderer>())
                    renderer.sharedMaterial = material;
                var prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                var models = AssetDatabase.LoadAssetAtPath<EquipmentModels>("Assets/RadiationLab/EquipmentModels.asset");
                models.emitter = prefab;
                EditorUtility.SetDirty(models);
                AssetDatabase.SaveAssets();
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }

            LabProjectBuilder.PrepareScenes();
        }
    }
}
