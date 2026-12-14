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
    }
}
