using Echoes.World;
using NUnit.Framework;
using UnityEngine;

namespace Echoes.Tests
{
    public class CrackedWallTests
    {
        [Test]
        public void SolidUntilPassable_ResetRestoresStartState()
        {
            var wall = new GameObject("CrackedWall").AddComponent<CrackedWall>();
            try
            {
                wall.Build(Vector2.one);
                var solid = wall.GetComponent<BoxCollider2D>();
                Assert.AreEqual(Core.Layers.World, wall.gameObject.layer);
                Assert.IsTrue(solid.enabled);

                wall.SetPassable(true);
                Assert.IsTrue(wall.IsPassable);
                Assert.IsFalse(solid.enabled);

                wall.ResetToLoopStart();
                Assert.IsFalse(wall.IsPassable);
                Assert.IsTrue(solid.enabled);
            }
            finally
            {
                Object.DestroyImmediate(wall.gameObject);
            }
        }
    }
}
