using System;
using RadiationLab.Runtime;
using UnityEditor;
using UnityEngine;

namespace RadiationLab.Editor
{
    public static class MirrorModelInstaller
    {
        [MenuItem("Radiation Lab/Connect mirror model")]
        public static void Install()
        {
            const string modelPath = "Assets/Art/Models/Mirror.fbx";
            const string texturePath = "Assets/Art/Models/Mirror.png";
            const string prefabPath = "Assets/Art/Prefabs/Mirror.prefab";
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            if (model == null || texture == null)
                throw new InvalidOperationException("Mirror.fbx and Mirror.png must be in Assets/Art/Models.");

            var textureImporter = (TextureImporter)AssetImporter.GetAtPath(texturePath);
            textureImporter.filterMode = FilterMode.Point;
            textureImporter.mipmapEnabled = false;
            textureImporter.textureCompression = TextureImporterCompression.Uncompressed;
            textureImporter.SaveAndReimport();

            System.IO.Directory.CreateDirectory("Assets/Art/Materials");
            System.IO.Directory.CreateDirectory("Assets/Art/Prefabs");
            var material = GetMaterial("Assets/Art/Materials/Mirror.mat", texture);

            var root = new GameObject("Mirror");
            try
            {
                var art = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform);
                // FBX front is +Z. The simulated mirror uses +X as its normal.
                art.transform.localRotation = Quaternion.Euler(0, 90, 0);
                art.transform.localScale = new Vector3(1, 0.5f, 1 / 0.18f);
                art.transform.localPosition = new Vector3(1 / 6f, -0.5f, 0);
                foreach (var renderer in art.GetComponentsInChildren<MeshRenderer>())
                    renderer.sharedMaterial = material;

                var prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                var models = AssetDatabase.LoadAssetAtPath<EquipmentModels>("Assets/RadiationLab/EquipmentModels.asset");
                models.mirror = prefab;
                EditorUtility.SetDirty(models);
                AssetDatabase.SaveAssets();
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }

            LabProjectBuilder.PrepareScenes();
        }

        static Material GetMaterial(string path, Texture2D texture)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Unlit/Texture"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = Shader.Find("Unlit/Texture");
            material.mainTexture = texture;
            material.color = Color.white;
            EditorUtility.SetDirty(material);
            return material;
        }
    }
}
