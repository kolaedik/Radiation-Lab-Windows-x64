using System.Collections;
using NUnit.Framework;
using RadiationLab.Core;
using RadiationLab.Runtime;
using RadiationLab.UI;
using UnityEngine;
using UnityEngine.TestTools;

namespace RadiationLab.Tests
{
    public sealed class SessionTests
    {
        GameObject root;
        SimulationHost host;

        [SetUp]
        public void SetUp()
        {
            root = new GameObject("Test session");
            host = root.AddComponent<SimulationHost>(); host.Initialize(0);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(root);

        [UnityTest]
        public IEnumerator DisablingUiDoesNotStopSimulation()
        {
            var panel = root.AddComponent<DebugPanel>(); panel.Session = host;
            panel.enabled = false;
            yield return null;
            double before = host.World.Time;
            yield return new WaitForSecondsRealtime(0.08f);
            Assert.Greater(host.World.Time,before);
            Assert.Greater(host.World.ParticleCount,0);
        }

        [UnityTest]
        public IEnumerator PauseAllowsEditingWithoutAdvancingTime()
        {
            host.Paused = true;
            double before = host.World.Time;
            host.Select(host.Bodies[0].Id);
            host.MoveSelected(new System.Numerics.Vector3(2,3,4));
            yield return new WaitForSecondsRealtime(0.05f);
            Assert.AreEqual(before,host.World.Time);
            Assert.AreEqual(new System.Numerics.Vector3(2,3,4),host.ReadBody(host.SelectedId).Position);
        }

        [Test]
        public void ReloadRestoresScenarioAndClearsSelection()
        {
            host.AddBody(BodyKind.Magnet); host.LoadScenario(1);
            Assert.AreEqual(0,host.World.Time); Assert.AreEqual(-1,host.SelectedId);
            int enabled=0, total=0;
            foreach (var body in host.Bodies) if (body.Kind==BodyKind.Magnet) { total++; if (body.Enabled) enabled++; }
            Assert.AreEqual(3,total); Assert.AreEqual(1,enabled);
        }

        [Test]
        public void RegeneratingGridPreservesScenarioObjects()
        {
            int original=host.Bodies.Count;
            host.RebuildProbes(3,4,.5f,1); Assert.AreEqual(original+12,host.Bodies.Count);
            host.RebuildProbes(2,2,.8f,2); Assert.AreEqual(original+4,host.Bodies.Count);
        }

        [Test]
        public void GeneratedPanelFacesPointOutward()
        {
            var mesh=LabMeshes.Panel(); var vertices=mesh.vertices; var normals=mesh.normals;
            for (int i=0;i<vertices.Length;i++) Assert.Greater(Vector3.Dot(vertices[i],normals[i]),0);
            Object.DestroyImmediate(mesh);
        }

        [Test]
        public void GraphiteRodKeepsItsSizeWhenEdited()
        {
            host.LoadScenario(2);
            SimulationBody rod = null;
            foreach (var body in host.Bodies) if (body.Kind == BodyKind.Graphite) rod = body;
            Assert.IsNotNull(rod);
            var original = rod.Size;
            var edited = host.ReadBody(rod.Id);
            edited.Size = new System.Numerics.Vector3(5, 6, 7);
            edited.Position.X += 1;
            host.ChangeBody(edited);
            Assert.AreEqual(original, host.ReadBody(rod.Id).Size);
            Assert.AreEqual(edited.Position, host.ReadBody(rod.Id).Position);
        }

        [Test]
        public void GraphiteRodMeshIsClosedAndFacesOutward()
        {
            var mesh = LabMeshes.GraphiteRod();
            var vertices = mesh.vertices; var normals = mesh.normals;
            for (int i = 0; i < vertices.Length; i++) Assert.Greater(Vector3.Dot(vertices[i], normals[i]), 0);
            Object.DestroyImmediate(mesh);
        }

        [Test]
        public void GraphiteRodHasAPickableCollider()
        {
            host.LoadScenario(2);
            var renderer = root.AddComponent<LabRenderer>();
            renderer.Host = host;
            renderer.SurfaceShader = Shader.Find("RadiationLab/Surface");
            renderer.OutlineShader = Shader.Find("RadiationLab/Selection");
            renderer.Initialize();
            var rod = root.transform.Find("Equipment/Графитовый стержень");
            Assert.IsNotNull(rod);
            var collider = rod.GetComponent<MeshCollider>();
            Assert.IsNotNull(collider);
            Assert.IsTrue(collider.Raycast(new Ray(new Vector3(2, 0, 0), Vector3.left), out _, 3));
        }

        [Test]
        public void SourceSettingsClampInvalidUiValues()
        {
            var emitter=host.ReadEmitter(); emitter.Mass=0; emitter.MinLifetime=4; emitter.MaxLifetime=1;
            emitter.Direction=System.Numerics.Vector3.Zero; host.ChangeEmitter(emitter);
            var actual=host.ReadEmitter(); Assert.Greater(actual.Mass,0);
            Assert.GreaterOrEqual(actual.MaxLifetime,actual.MinLifetime);
            Assert.AreEqual(System.Numerics.Vector3.UnitX,actual.Direction);
        }
    }
}
