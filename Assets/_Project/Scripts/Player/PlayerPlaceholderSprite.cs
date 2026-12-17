using Echoes.Style;
using UnityEngine;

namespace Echoes.Player
{
    /// <summary>The player's first sprite: the human figure's idle pose (0.8 x 1 units, centered like the collider).
    /// Style.PlayerFigure animates it.</summary>
    public static class PlayerPlaceholderSprite
    {
        public static Sprite Get() => FigureSprites.Idle;
    }
}
