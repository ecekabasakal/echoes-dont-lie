using System;
using Echoes.Levels;
using UnityEngine;

namespace Echoes.World
{
    // Set dressing from a 'decor' legend entry (pipe, cable, rail, vent, sign, crate, window). Purely visual: no
    // collider, not a trigger, never blocks or reacts to anything. Built by the room loader with the transform at
    // the rect center.
    //
    // Drawing: Style.DecorLook draws the look; Drawer, when set, replaces it (tests only).
    public sealed class Decor : MonoBehaviour
    {
        // Behind the player, echoes, room objects and the final room's figures (-10 and up); in front of the
        // room ambience (RoomAmbience, -90 and below).
        public const int SortingOrder = -60;

        // Test override: draws a decor instead of Style.DecorLook. Null = the real look.
        public static Action<Decor> Drawer;

        public DecorKind Look { get; private set; }
        public RectInt Rect { get; private set; } // tiles, relative to the room root
        public bool IsBuilt { get; private set; }

        public void Build(DecorKind look, RectInt rect)
        {
            if (IsBuilt) return;
            IsBuilt = true;
            Look = look;
            Rect = rect;
            if (Drawer != null) Drawer(this);
            else Echoes.Style.DecorLook.Draw(this);
        }
    }
}
