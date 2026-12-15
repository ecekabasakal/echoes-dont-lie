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

        static ForgedEchoEntry Forged(int echo, float at, float dx, ForgedAction action = ForgedAction.StepOff) =>
            new ForgedEchoEntry { EchoNumber = echo, AtSeconds = at, Dx = dx, Action = action };

        [Test]
        public void ValidForgedEcho_HasNoMessages()
        {
            var d = ValidRoom();
            d.ForgedEchoes.Add(Forged(2, 6.5f, -1f));
            Assert.IsEmpty(LevelValidator.Validate(d, "code"));
        }

        [Test]
        public void ForgedEcho_Rules()
        {
            var d = ValidRoom(); // loop 15, maxEchoes 4
            d.ForgedEchoes.Add(Forged(1, 1f, 1f, ForgedAction.Unset));
            Assert.IsTrue(HasError(d, "has no action"));

            d = ValidRoom();
            d.ForgedEchoes.Add(Forged(5, 1f, 1f));
            Assert.IsTrue(HasError(d, "can never exist"));

            d = ValidRoom();
            d.ForgedEchoes.Add(Forged(0, 1f, 1f));
            Assert.IsTrue(HasError(d, "must be 1 or more"));

            d = ValidRoom();
            d.ForgedEchoes.Add(Forged(1, 15f, 1f));
            Assert.IsTrue(HasError(d, "less than the loop length"));

            d = ValidRoom();
            d.ForgedEchoes.Add(Forged(1, 1f, 0f));
            Assert.IsTrue(HasError(d, "non-zero dx"));

            d = ValidRoom();
            d.ForgedEchoes.Add(Forged(3, 1f, 1f));
            d.ForgedEchoes.Add(Forged(3, 2f, -1f));
            Assert.IsTrue(HasError(d, "forged twice"));
        }

        [Test]
        public void ForgedStepOff_WiderThanTheRoom_IsError()
        {
            var d = ValidRoom(); // 5 wide
            d.ForgedEchoes.Add(Forged(1, 1f, -5f));
            Assert.IsTrue(HasError(d, "is not inside the 5-tile-wide room"));

            d = ValidRoom();
            d.ForgedEchoes.Add(Forged(1, 1f, 4.5f));
            Assert.IsEmpty(LevelValidator.Validate(d, "code"));
        }

        [Test]
        public void SpawnTouchingTheCloseButton_IsError(
            [Values(1, 0)] int dx, [Values(1, 0, -1)] int dy)
        {
            var d = ValidRoom(); // spawn at (0, 1)
            if (dx == 0 && dy == 0) dx = 1;
            d.DialogButtons.Add(new DialogButtonDefinition { Symbol = 'C', Rect = new RectInt(dx, 1 + dy, 1, 1), IsClose = true });
            Assert.IsTrue(HasError(d, "touches close-button 'C'"), $"button at {dx},{1 + dy}");
        }

        [Test]
        public void SpawnTwoTilesFromTheCloseButton_IsValid_AndReportButtonNeverCounts()
        {
            var d = ValidRoom();
            d.DialogButtons.Add(new DialogButtonDefinition { Symbol = 'C', Rect = new RectInt(2, 1, 2, 1), IsClose = true });
            d.DialogButtons.Add(new DialogButtonDefinition { Symbol = 'R', Rect = new RectInt(1, 1, 1, 1) });
            Assert.IsEmpty(LevelValidator.Validate(d, "code"));
        }

        [Test]
        public void DialogPartsAndButtons_AreValid()
        {
            var d = ValidRoom();
            var dialog = new DialogDefinition { Symbol = 'T' };
            dialog.Cells.Add(new Vector2Int(1, 2));
            dialog.Cells.Add(new Vector2Int(2, 2));
            d.Dialogs.Add(dialog);
            d.DialogButtons.Add(new DialogButtonDefinition { Symbol = 'C', Rect = new RectInt(3, 2, 1, 1), IsClose = true });
            Assert.IsEmpty(LevelValidator.Validate(d, "code"));
        }
    }
}
