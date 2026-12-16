using Echoes.Core;
using Echoes.Player;
using Echoes.Recording;
using UnityEngine;

namespace Echoes.Style
{
    // Animates the player's sprite with the human figure. Visual only: reads PlayerController, changes nothing
    // in it. The pose comes from the same state the recorder stores (PlayerLoopBridge.AnimStateFor, position,
    // facing), so an echo replaying the recording shows the same poses (Echo.ReplayStep).
    [RequireComponent(typeof(PlayerController), typeof(SpriteRenderer))]
    public sealed class PlayerFigure : MonoBehaviour
    {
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
            var state = PlayerLoopBridge.AnimStateFor(player.IsGrounded, player.Velocity);
            Pose = FigureFrames.Select(state, player.Position.x);
            spriteRenderer.sprite = FigureSprites.For(Pose);
            spriteRenderer.flipX = !player.FacingRight;
        }
    }
}
