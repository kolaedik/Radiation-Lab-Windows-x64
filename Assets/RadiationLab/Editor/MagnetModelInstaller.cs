using System;
using RadiationLab.Runtime;
using UnityEditor;
using UnityEngine;

namespace RadiationLab.Editor
{
    public static class MagnetModelInstaller
    {
        const string ModelPath = "Assets/Art/Models/Magnet.fbx";
        const string TexturePath = "Assets/Art/Models/Magnet1.png";
        const string PrefabPath = "Assets/Art/Prefabs/Magnet.prefab";

        [MenuItem("Radiation Lab/Connect magnet model")]
        public static void Install()
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(TexturePath);
            if (model == null || texture == null)
                throw new InvalidOperationException("Magnet.fbx and Magnet1.png must be in Assets/Art/Models.");

            var textureImporter = (TextureImporter)AssetImporter.GetAtPath(TexturePath);
            textureImporter.filterMode = FilterMode.Point;
            textureImporter.mipmapEnabled = false;
            textureImporter.textureCompression = TextureImporterCompression.Uncompressed;
            textureImporter.SaveAndReimport();

            var material = GetMaterial("Assets/Art/Materials/Magnet.mat", texture, Color.white);
            GetMaterial("Assets/Art/Materials/MagnetOff.mat", texture, new Color(0.35f, 0.35f, 0.35f));

            var root = new GameObject("Magnet");
            try
            {
                var art = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform);
                var renderers = art.GetComponentsInChildren<MeshRenderer>();
                if (renderers.Length == 0) throw new InvalidOperationException("Magnet.fbx contains no meshes.");

                var bounds = renderers[0].bounds;
                foreach (var renderer in renderers)
                {
                    bounds.Encapsulate(renderer.bounds);
                    renderer.sharedMaterial = material;
                }
                float longest = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
                if (longest < 0.001f) throw new InvalidOperationException("Magnet.fbx has empty bounds.");
                float scale = 0.7f / longest;
                art.transform.localScale *= scale;
                art.transform.localPosition = new Vector3(-bounds.center.x * scale,
                    -0.375f - bounds.min.y * scale, -bounds.center.z * scale);

                var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                var models = AssetDatabase.LoadAssetAtPath<EquipmentModels>("Assets/RadiationLab/EquipmentModels.asset");
                models.magnet = prefab;
                EditorUtility.SetDirty(models);
                AssetDatabase.SaveAssets();
                Debug.Log("Magnet model: " + renderers.Length + " meshes, bounds " + bounds.size);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }

            LabProjectBuilder.PrepareScenes();
        }

        static Material GetMaterial(string path, Texture2D texture, Color tint)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("RadiationLab/ModelTexture"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = Shader.Find("RadiationLab/ModelTexture");
            material.mainTexture = texture;
            material.color = tint;
            EditorUtility.SetDirty(material);
            return material;
        }
    }
}
