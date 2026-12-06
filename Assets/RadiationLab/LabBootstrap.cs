using RadiationLab.Runtime;
using RadiationLab.UI;
using UnityEngine;

namespace RadiationLab
{
    public sealed class LabBootstrap : MonoBehaviour
    {
        [Range(0,2)] public int Scenario;
        public EquipmentModels Models;
        public Shader SurfaceShader;
        public Shader OutlineShader;
        public Material SurfaceMaterial;

        void Awake()
        {
            var preview = transform.Find("Scene preview");
            if (preview != null) preview.gameObject.SetActive(false);
            QualitySettings.vSyncCount = 0;
            var host = gameObject.AddComponent<SimulationHost>();
            host.Initialize(Scenario);
            var renderer = gameObject.AddComponent<LabRenderer>();
            renderer.Host = host; renderer.Models = Models;
            renderer.SurfaceShader = SurfaceShader; renderer.OutlineShader = OutlineShader;
            renderer.SurfaceMaterial = SurfaceMaterial;
            renderer.Initialize();
            var panelObject = new GameObject("Debug UI"); panelObject.transform.SetParent(transform);
            var panel = panelObject.AddComponent<DebugPanel>(); panel.Session = host;
            var mouse = gameObject.AddComponent<MouseInteraction>();
            mouse.Session = host; mouse.ViewCamera = renderer.ViewCamera; mouse.PointerOverUI = panel.ContainsPointer;
        }
    }
}
