using System.Collections.Generic;
using RadiationLab.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace RadiationLab.Runtime
{
    public sealed class LabRenderer : MonoBehaviour
    {
        public SimulationHost Host;
        public EquipmentModels Models;
        public Shader SurfaceShader, OutlineShader;
        public Material SurfaceMaterial;
        public Camera ViewCamera { get; private set; }
        readonly Dictionary<int, BodyView> views = new Dictionary<int, BodyView>();
        readonly Matrix4x4[] matrices = new Matrix4x4[1023];
        readonly Vector4[] colors = new Vector4[1023];
        MaterialPropertyBlock batchProperties;
        Mesh floorMesh, gridMesh, sphere, particleMesh, panel, coil, rod, sourceMesh;
        Material surface, outline, lineMaterial;
        Transform equipment;

        public void Initialize()
        {
            batchProperties = new MaterialPropertyBlock();
            floorMesh = LabMeshes.FloorPlane();
            gridMesh = LabMeshes.Grid();
            sphere = LabMeshes.Sphere(); particleMesh = LabMeshes.Sphere(4, 6, false);
            panel = LabMeshes.Panel(); coil = LabMeshes.Torus(); rod = LabMeshes.GraphiteRod(); sourceMesh = LabMeshes.Source();
            surface = SurfaceMaterial != null ? new Material(SurfaceMaterial) : new Material(SurfaceShader);
            surface.enableInstancing = true;
            outline = new Material(OutlineShader); outline.color = LabPalette.Amber;
            lineMaterial = new Material(Shader.Find("Sprites/Default"));
            equipment = new GameObject("Equipment").transform; equipment.SetParent(transform);
            ViewCamera = GetComponentInChildren<Camera>();
            if (ViewCamera == null)
            {
                var cameraObject = new GameObject("Static camera"); cameraObject.transform.SetParent(transform);
                ViewCamera = cameraObject.AddComponent<Camera>();
            }
            if (ViewCamera.GetComponent<AudioListener>() == null)
                ViewCamera.gameObject.AddComponent<AudioListener>();
            ViewCamera.clearFlags = CameraClearFlags.SolidColor; ViewCamera.backgroundColor = LabPalette.Background;
            ViewCamera.allowMSAA = true;
            ViewCamera.orthographic = true;
            ViewCamera.orthographicSize = CameraSize(Host.Scenario, ViewCamera.aspect);
            ViewCamera.nearClipPlane = 0.1f; ViewCamera.farClipPlane = 100;
            FrameCamera();
            MeshObject("Floor", floorMesh, transform, new Vector3(0,-0.45f,0), new Vector3(200,1,200), LabPalette.Floor);
            MeshObject("Grid", gridMesh, transform, Vector3.zero, Vector3.one, LabPalette.Grid);
            Host.SceneChanged += Rebuild;
            Rebuild();
        }

        void Rebuild()
        {
            FrameCamera();
            foreach (Transform child in equipment) { child.gameObject.SetActive(false); Destroy(child.gameObject); }
            views.Clear();
            var source = NewView(0, "Излучатель", sourceMesh, Models == null ? null : Models.emitter, false);
            source.TintSurface = Models == null || Models.emitter == null;
            source.SetColor(LabPalette.Cyan, false);
            foreach (var body in Host.Bodies)
            {
                Mesh mesh = body.Kind == BodyKind.Dosimeter ? sphere : body.Kind == BodyKind.Magnet ? coil : body.Kind == BodyKind.Graphite ? rod : panel;
                GameObject prefab = Models == null ? null : Models.For(body.Kind);
                var view = NewView(body.Id, body.Name, mesh, prefab, body.IsSphere, body.Kind == BodyKind.Graphite);
                view.TintSurface = prefab == null || body.Kind == BodyKind.Dosimeter || body.Kind == BodyKind.Magnet;
                view.UsesTexturedMagnet = body.Kind == BodyKind.Magnet && prefab != null;
                view.SetColor(view.UsesTexturedMagnet ? Color.white : ColorFor(body), false);
                if (body.Kind == BodyKind.Magnet)
                {
                    if (prefab == null)
                    {
                        view.Surface.transform.localScale = new Vector3(0.7f, 0.7f, 0.7f);
                        view.Surface.transform.localPosition = new Vector3(0, -0.3f, 0);
                    }
                    Color boundary = body.Enabled ? LabPalette.Violet : LabPalette.Violet * 0.35f;
                    view.FieldBoundaries = new[]
                    {
                        Circle(view.transform, 0, boundary, 0.004f),
                        Circle(view.transform, 1, boundary, 0.004f)
                    };
                }
                if (body.Name.Contains("каркас") || (body.Kind == BodyKind.Moderator && prefab == null))
                {
                    view.Surface.enabled = false;
                    WireBox(view.transform, body.Kind == BodyKind.Moderator ? LabPalette.Cyan : LabPalette.Steel);
                }
            }
        }

        BodyView NewView(int id, string name, Mesh mesh, GameObject prefab, bool spherical, bool graphite = false)
        {
            var root = new GameObject(name); root.transform.SetParent(equipment);
            var view = root.AddComponent<BodyView>(); view.Id = id;
            GameObject model = null;
            if (prefab != null)
            {
                model = Instantiate(prefab, root.transform);
                foreach (var collider in model.GetComponentsInChildren<Collider>()) Destroy(collider);
                view.Surfaces = model.GetComponentsInChildren<Renderer>();
                view.Surface = view.Surfaces.Length > 0 ? view.Surfaces[0] : null;
            }
            else
            {
                view.Surface = MeshObject("Visual", mesh, root.transform, Vector3.zero, Vector3.one, LabPalette.Steel);
                view.Surfaces = new Renderer[] { view.Surface };
            }
            if (spherical) root.AddComponent<SphereCollider>().radius = 0.5f;
            else if (graphite) root.AddComponent<MeshCollider>().sharedMesh = rod;
            else
            {
                var box = root.AddComponent<BoxCollider>();
                if (id == 0 && model != null)
                {
                    var renderers = model.GetComponentsInChildren<Renderer>();
                    if (renderers.Length > 0)
                    {
                        Bounds bounds = renderers[0].bounds;
                        for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
                        box.center = root.transform.InverseTransformPoint(bounds.center);
                        box.size = bounds.size;
                    }
                }
            }
            var border = new GameObject("Selection outline"); border.transform.SetParent(root.transform, false);
            if (prefab != null)
            {
                var outlineModel = Instantiate(prefab, border.transform);
                foreach (var collider in outlineModel.GetComponentsInChildren<Collider>()) Destroy(collider);
                foreach (var renderer in outlineModel.GetComponentsInChildren<MeshRenderer>())
                    renderer.sharedMaterial = outline;
            }
            else
            {
                border.AddComponent<MeshFilter>().sharedMesh = mesh;
                border.AddComponent<MeshRenderer>().sharedMaterial = outline;
            }
            border.SetActive(false); view.Outline = border;
            views.Add(id, view);
            return view;
        }

        void LateUpdate()
        {
            if (Host == null || Host.World == null) return;
            // Reserve room for both sidebars.
            float scale = Mathf.Min(Screen.width / 1440f, Screen.height / 820f);
            float side = 282 * scale / Screen.width;
            ViewCamera.rect = new Rect(side, 0.09f, 1 - 2 * side, 0.79f);
            ViewCamera.orthographicSize = CameraSize(Host.Scenario, ViewCamera.aspect);
            var emitter = Host.World.Emitter;
            var source = views[0]; source.transform.position = UnityVector(emitter.Position);
            source.transform.rotation = Quaternion.FromToRotation(Vector3.right, UnityVector(emitter.Direction));
            source.Outline.SetActive(Host.SelectedId == 0);
            source.SetColor(emitter.Enabled ? LabPalette.Cyan : LabPalette.Steel, false);
            foreach (var body in Host.Bodies)
            {
                var view = views[body.Id];
                view.transform.position = UnityVector(body.Position); view.transform.localScale = UnityVector(body.Size);
                view.transform.rotation = Quaternion.Euler(0, body.Yaw * Mathf.Rad2Deg, 0);
                view.Outline.SetActive(body.Id == Host.SelectedId);
                Color color = view.UsesTexturedMagnet ? Color.white : ColorFor(body);
                if (body.Kind == BodyKind.Dosimeter) color = LabPalette.Dose(Mathf.Clamp01((float)body.Dose / Host.DoseScale));
                if (body.Activated) color = LabPalette.Amber;
                if (!body.Enabled) color *= 0.35f;
                view.SetColor(color, body.Kind == BodyKind.Dosimeter);
                if (view.FieldBoundaries != null)
                {
                    Color boundary = body.Enabled ? LabPalette.Violet : LabPalette.Violet * 0.35f;
                    foreach (var line in view.FieldBoundaries)
                    {
                        line.startColor = boundary;
                        line.endColor = boundary;
                    }
                }
            }
            DrawParticles();
        }

        void DrawParticles()
        {
            int count = 0;
            for (int i = 0; i < Host.World.ParticleCount; i++)
            {
                ref readonly Particle p = ref Host.World.GetParticle(i);
                float radius = 0.075f + 0.035f * Mathf.Sqrt(p.Weight);
                matrices[count] = Matrix4x4.TRS(UnityVector(p.Position), Quaternion.identity, Vector3.one * radius);
                Color color = p.Secondary ? LabPalette.Amber : LabPalette.Cyan;
                color *= Mathf.Lerp(0.25f, 1.5f, Mathf.Clamp01(p.Weight));
                colors[count++] = color;
                if (count == 1023) { DrawBatch(count); count = 0; }
            }
            if (count > 0) DrawBatch(count);
        }

        void DrawBatch(int count)
        {
            batchProperties.SetVectorArray("_Color", colors);
            batchProperties.SetFloat("_Pattern", 0);
            if (SystemInfo.supportsInstancing)
                Graphics.DrawMeshInstanced(particleMesh, 0, surface, matrices, count, batchProperties, ShadowCastingMode.Off, false, 0, ViewCamera, LightProbeUsage.Off);
            else
                for (int i = 0; i < count; i++) Graphics.DrawMesh(particleMesh, matrices[i], surface, 0, ViewCamera);
        }

        MeshRenderer MeshObject(string name, Mesh mesh, Transform parent, Vector3 position, Vector3 scale, Color color)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false); go.transform.localPosition = position; go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>(); renderer.sharedMaterial = surface;
            var properties = new MaterialPropertyBlock();
            properties.SetColor("_Color", color);
            if (name == "Floor" || name == "Grid") properties.SetFloat("_Pattern", 0);
            renderer.SetPropertyBlock(properties);
            return renderer;
        }

        LineRenderer Circle(Transform parent, int plane, Color color, float width)
        {
            var points = new Vector3[65];
            for (int i = 0; i < points.Length; i++)
            {
                float a = i * Mathf.PI * 2 / 64;
                points[i] = plane == 0 ? new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 0.5f : new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * 0.5f;
            }
            return Line("Field boundary", parent, points, color, width);
        }

        void WireBox(Transform parent, Color color)
        {
            for (int y = -1; y <= 1; y += 2)
                Line("Boundary", parent, new[] { new Vector3(-.5f,y*.5f,-.5f),new Vector3(.5f,y*.5f,-.5f),new Vector3(.5f,y*.5f,.5f),new Vector3(-.5f,y*.5f,.5f),new Vector3(-.5f,y*.5f,-.5f) },color,.018f);
            for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2)
                Line("Boundary",parent,new[] { new Vector3(x*.5f,-.5f,z*.5f),new Vector3(x*.5f,.5f,z*.5f) },color,.018f);
        }

        LineRenderer Line(string name, Transform parent, Vector3[] points, Color color, float width)
        {
            var go = new GameObject(name); go.transform.SetParent(parent,false);
            var line = go.AddComponent<LineRenderer>(); line.useWorldSpace = false; line.sharedMaterial = lineMaterial;
            line.positionCount = points.Length; line.SetPositions(points); line.widthMultiplier = width;
            line.startColor = color; line.endColor = color;
            return line;
        }

        static Color ColorFor(SimulationBody body)
        {
            switch (body.Kind)
            {
                case BodyKind.Absorber: return LabPalette.Concrete;
                case BodyKind.Mirror: return LabPalette.Cyan;
                case BodyKind.Magnet: return LabPalette.Violet;
                case BodyKind.Graphite: return LabPalette.Graphite;
                case BodyKind.Moderator: return LabPalette.Cyan;
                default: return LabPalette.Steel;
            }
        }

        void FrameCamera()
        {
            var focus = CameraFocus(Host.Scenario);
            ViewCamera.transform.position = new Vector3(8, 21, -22) + focus;
            ViewCamera.transform.LookAt(new Vector3(0, 0.7f, 0) + focus);
        }

        public static Vector3 CameraFocus(int scenario)
        {
            return scenario == 1 ? new Vector3(-0.7f, 0, 0) : new Vector3(-3f, 0, 0);
        }

        public static float CameraSize(int scenario, float aspect)
        {
            return scenario == 1
                ? Mathf.Max(7.7f, 10.9f / aspect)
                : Mathf.Max(6.6f, 9.2f / aspect);
        }

        public static Vector3 UnityVector(System.Numerics.Vector3 v) => new Vector3(v.X,v.Y,v.Z);
        void OnDestroy()
        {
            if (Host != null) Host.SceneChanged -= Rebuild;
            foreach (var asset in new Object[] { floorMesh, gridMesh, sphere, particleMesh, panel, coil, rod, sourceMesh, surface, outline, lineMaterial })
                if (asset != null) Destroy(asset);
        }
    }
}
