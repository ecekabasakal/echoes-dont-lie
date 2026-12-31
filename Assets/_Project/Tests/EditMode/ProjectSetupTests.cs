using Echoes.Core;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Echoes.Tests
{
    public class ProjectSetupTests
    {
        [Test]
        public void PhysicsRunsAt50Hz()
        {
            Assert.That(Time.fixedDeltaTime, Is.EqualTo(1f / BuildInfo.PhysicsHz).Within(1e-5f));
        }

        // WebGL2 only (no WebGPU): release builds must have 0 warnings (ProjectSetup.SetupWebGLGraphics).
        [Test]
        public void WebGLUsesWebGL2Only()
        {
            Assert.IsFalse(PlayerSettings.GetUseDefaultGraphicsAPIs(BuildTarget.WebGL));
            CollectionAssert.AreEqual(new[] { GraphicsDeviceType.OpenGLES3 }, PlayerSettings.GetGraphicsAPIs(BuildTarget.WebGL));
        }

        [Test]
        public void SerializationIsForceText()
        {
            Assert.AreEqual(SerializationMode.ForceText, EditorSettings.serializationMode);
        }

        [Test]
        public void MetaFilesAreVisible()
        {
            Assert.AreEqual("Visible Meta Files", VersionControlSettings.mode);
        }

        [Test]
        public void UrpWith2DRendererIsActive()
        {
            var urp = GraphicsSettings.defaultRenderPipeline as UniversalRenderPipelineAsset;
            Assert.IsNotNull(urp, "Default render pipeline is not URP");
            Assert.IsInstanceOf<Renderer2DData>(urp.rendererDataList[0]);
        }

        [Test]
        public void GameplayLayersAreNamed()
        {
            foreach (var (index, name) in Layers.All)
                Assert.AreEqual(index, LayerMask.NameToLayer(name), name);
        }

        [Test]
        public void CollisionMatrixMatchesLayers()
        {
            foreach (var (a, b, collide) in Layers.CollisionMatrix)
                Assert.AreEqual(collide, !Physics2D.GetIgnoreLayerCollision(a, b),
                    $"{LayerMask.LayerToName(a)} vs {LayerMask.LayerToName(b)}");
        }

        [Test]
        public void CollisionMatrixListsEveryLayerPairOnce()
        {
            var seen = new System.Collections.Generic.HashSet<(int, int)>();
            foreach (var (a, b, _) in Layers.CollisionMatrix)
                Assert.IsTrue(seen.Add((System.Math.Min(a, b), System.Math.Max(a, b))), $"duplicate pair {a},{b}");
            int n = Layers.All.Length;
            Assert.AreEqual(n * (n + 1) / 2, seen.Count);
        }
    }
}
