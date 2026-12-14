using System.Linq;
using Echoes.Levels;
using NUnit.Framework;
using UnityEngine;

namespace Echoes.Tests.Levels
{
    // Validator on definitions built in code (no text), e.g. by future editor tools.
    public class LevelValidatorTests
    {
        static LevelDefinition ValidRoom()
        {
            var d = new LevelDefinition { Id = "v", Title = "Valid", Width = 5, Height = 3, Tiles = new TileType[15] };
            d.Spawns.Add(new SpawnDefinition { Symbol = 'P', Rect = new RectInt(0, 1, 1, 1) });
            d.Exits.Add(new ExitDefinition { Symbol = 'X', Rect = new RectInt(4, 1, 1, 1) });
            return d;
        }

        static bool HasError(LevelDefinition d, string contains) =>
            LevelValidator.Validate(d, "code").Any(m => m.IsError && m.Text.Contains(contains));

        [Test]
        public void ValidRoom_HasNoMessages()
        {
            Assert.IsEmpty(LevelValidator.Validate(ValidRoom(), "code"));
        }

        [Test]
        public void HazardWithDefaultLethality_IsError()
        {
            var d = ValidRoom();
            d.Hazards.Add(new HazardDefinition { Symbol = 'R', Visual = HazardVisual.RedFloor }); // Lethality left Unset
            Assert.IsTrue(HasError(d, "no explicit lethality"));
        }

        [Test]
        public void HazardWithDefaultVisual_IsError()
        {
            var d = ValidRoom();
            d.Hazards.Add(new HazardDefinition { Symbol = 'R', Lethality = Lethality.Safe });
            Assert.IsTrue(HasError(d, "no visual type"));
        }

        [Test]
        public void SafeSpikesAndLethalRedFloor_AreValid()
        {
            var d = ValidRoom();
            d.Hazards.Add(new HazardDefinition { Symbol = '^', Visual = HazardVisual.Spikes, Lethality = Lethality.Safe });
            d.Hazards.Add(new HazardDefinition { Symbol = 'R', Visual = HazardVisual.RedFloor, Lethality = Lethality.Lethal });
            Assert.IsEmpty(LevelValidator.Validate(d, "code"));
            Assert.IsFalse(d.Hazards[0].IsLethal);
            Assert.IsTrue(d.Hazards[1].IsLethal);
        }

        [Test]
        public void NoSpawn_NoRealExit_AreErrors()
        {
            var d = ValidRoom();
            d.Spawns.Clear();
            d.Exits[0].IsFake = true;
            Assert.IsTrue(HasError(d, "no spawn"));
            Assert.IsTrue(HasError(d, "no real exit"));
        }

        [Test]
        public void PlatformStartOutsideGrid_IsError()
        {
            var d = ValidRoom();
            d.MovingPlatforms.Add(new MovingPlatformDefinition { Symbol = '=', Rect = new RectInt(4, 2, 2, 1), Offset = Vector2Int.left, PeriodSeconds = 2f });
            Assert.IsTrue(HasError(d, "start is outside"));
        }

        [Test]
        public void TilesArrayMismatch_IsError()
        {
            var d = ValidRoom();
            d.Tiles = new TileType[3];
            Assert.IsTrue(HasError(d, "tile array"));
        }

        [Test]
        public void DisplayedLoopMustBePositive()
        {
            var d = ValidRoom();
            d.DisplayedLoopSeconds = 0f;
            Assert.IsTrue(HasError(d, "displayedLoop must be greater than 0"));
        }
    }
}
