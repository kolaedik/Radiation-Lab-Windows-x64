using System.Collections;
using NUnit.Framework;
using RadiationLab.Core;
using RadiationLab.Runtime;
using RadiationLab.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace RadiationLab.Tests
{
    public sealed class SceneSmokeTests
    {
        [UnityTest]
        public IEnumerator PreparedSceneCreatesCameraAndEquipment()
        {
            yield return SceneManager.LoadSceneAsync("01_Attenuation");
            yield return null;

            var renderer = Object.FindObjectOfType<LabRenderer>();
            Assert.IsNotNull(renderer);
            Assert.IsNotNull(renderer.ViewCamera);
            Assert.Greater(Object.FindObjectsOfType<BodyView>().Length, 1);
            Assert.IsNotNull(renderer.ViewCamera.GetComponent<AudioListener>());
            Assert.IsNotNull(Object.FindObjectOfType<DebugPanel>().GetComponent<AudioSource>());
            Assert.IsNotNull(Resources.Load<AudioClip>("Audio/ButtonClick"));
            BodyView emitter = null;
            foreach (var view in Object.FindObjectsOfType<BodyView>())
                if (view.Id == 0) emitter = view;
            Assert.IsNotNull(emitter);
            var sourceRenderers = emitter.GetComponentsInChildren<MeshRenderer>();
            Assert.GreaterOrEqual(sourceRenderers.Length, 20);
            Assert.AreEqual("Unlit/Texture", sourceRenderers[0].sharedMaterial.shader.name);
            Assert.IsNotNull(sourceRenderers[0].sharedMaterial.mainTexture);
            var art = emitter.transform.GetChild(0).GetChild(0);
            Assert.Greater(Vector3.Dot(art.TransformDirection(Vector3.left), emitter.transform.right), 0.99f);
            foreach (var body in Object.FindObjectOfType<SimulationHost>().Bodies)
                if (body.Kind == BodyKind.Absorber) StringAssert.Contains("щит", body.Name);
        }

        [UnityTest]
        public IEnumerator ReflectionSceneUsesMirrorModel()
        {
            yield return SceneManager.LoadSceneAsync("02_Reflection");
            yield return null;

            int mirrorId = -1;
            foreach (var body in Object.FindObjectOfType<SimulationHost>().Bodies)
                if (body.Kind == BodyKind.Mirror) mirrorId = body.Id;
            Assert.Greater(mirrorId, 0);

            BodyView mirror = null;
            foreach (var view in Object.FindObjectsOfType<BodyView>())
                if (view.Id == mirrorId) mirror = view;
            Assert.IsNotNull(mirror);
            var renderers = mirror.GetComponentsInChildren<MeshRenderer>();
            Assert.GreaterOrEqual(renderers.Length, 5);
            Assert.AreEqual("Unlit/Texture", renderers[0].sharedMaterial.shader.name);
            foreach (var renderer in renderers)
                Assert.IsNotNull(renderer.sharedMaterial.mainTexture);
            var art = mirror.transform.GetChild(0).GetChild(0);
            Assert.Greater(Vector3.Dot(art.TransformDirection(Vector3.forward), mirror.transform.right), 0.99f);
        }

        [UnityTest]
        public IEnumerator ReflectionSceneUsesMagnetModel()
        {
            yield return SceneManager.LoadSceneAsync("02_Reflection");
            yield return null;
            yield return null;

            var host = Object.FindObjectOfType<SimulationHost>();
            int magnets = 0, enabled = 0, inactiveId = -1;
            foreach (var body in host.Bodies)
            {
                if (body.Kind != BodyKind.Magnet) continue;
                magnets++;
                if (body.Enabled) enabled++;
                else if (inactiveId < 0) inactiveId = body.Id;
                BodyView view = null;
                foreach (var candidate in Object.FindObjectsOfType<BodyView>())
                    if (candidate.Id == body.Id) view = candidate;
                Assert.IsNotNull(view);
                var renderers = view.transform.GetChild(0).GetComponentsInChildren<MeshRenderer>();
                Assert.AreEqual(3, renderers.Length);
                foreach (var renderer in renderers)
                {
                    Assert.AreEqual("RadiationLab/ModelTexture", renderer.sharedMaterial.shader.name);
                    Assert.AreEqual("Magnet1", renderer.sharedMaterial.mainTexture.name);
                    var block = new MaterialPropertyBlock();
                    renderer.GetPropertyBlock(block);
                    Assert.AreEqual(body.Enabled ? 1f : 0.35f, block.GetColor("_Color").r, 0.01f);
                }
                Assert.AreEqual(2, view.FieldBoundaries.Length);
            }
            Assert.AreEqual(3, magnets);
            Assert.AreEqual(1, enabled);

            var switched = host.ReadBody(inactiveId);
            switched.Enabled = true;
            host.ChangeBody(switched);
            yield return null;
            foreach (var view in Object.FindObjectsOfType<BodyView>())
                if (view.Id == inactiveId)
                {
                    Assert.AreEqual(1f, view.DisplayColor.r, 0.01f);
                    foreach (var line in view.FieldBoundaries)
                        Assert.AreEqual(LabPalette.Violet.r, line.startColor.r, 0.01f);
                }
        }
    }
}
