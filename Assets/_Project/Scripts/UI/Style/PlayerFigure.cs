using Echoes.Core;
using Echoes.Player;
using Echoes.Recording;
using UnityEngine;

namespace Echoes.Style
{
    // Animates the player's sprite with the human figure. Visual only: reads PlayerController, changes nothing
    // in it. The pose comes from the same state the recorder stores (PlayerLoopBridge.AnimStateFor, position,
    // facing), so an echo replaying the recording shows the same poses (Echo.ReplayStep).
    // The player sorts in front of the echoes (their visuals use order 0): every loop starts with the player and
    // the echoes on the same spawn, and an echo's dither drawn over the player made the player look like an echo.
    [RequireComponent(typeof(PlayerController), typeof(SpriteRenderer))]
    public sealed class PlayerFigure : MonoBehaviour
    {
        // In front of echoes and room objects (0); behind world labels such as EXIT signs (3) and juice particles (5).
        public const int SortingOrder = 2;

        PlayerController player;
        SpriteRenderer spriteRenderer;

        public FigurePose Pose { get; private set; }

        void Awake() => Apply();

        void LateUpdate() => Apply();

        // Once per rendered frame; public so EditMode tests (no Awake/LateUpdate there) can run it.
        public void Apply()
        {
            if (player == null) player = GetComponent<PlayerController>();
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            spriteRenderer.sortingOrder = SortingOrder;
            var state = PlayerLoopBridge.AnimStateFor(player.IsGrounded, player.Velocity);
            Pose = FigureFrames.Select(state, player.Position.x);
            spriteRenderer.sprite = FigureSprites.For(Pose);
            spriteRenderer.flipX = !player.FacingRight;
        }
    }
}
