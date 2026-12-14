using System;
using UnityEngine;

namespace Echoes.Player
{
    /// <summary>
    /// Feel values for the player. Units: world units (1 tile = 1 unit) and seconds.
    /// Coyote and buffer ranges come from spec Section 4.1; the rest are starting values for the M1 playtest.
    /// </summary>
    [Serializable]
    public sealed class PlayerTuning
    {
        public const float BaseGravity = 9.81f;

        [Header("Run")]
        [Min(0f)] public float moveSpeed = 6f;
        [Min(0f)] public float groundAcceleration = 80f;
        [Min(0f)] public float groundDeceleration = 90f;
        [Min(0f)] public float airAcceleration = 50f;
        [Min(0f)] public float airDeceleration = 30f;

        [Header("Jump")]
        [Tooltip("Upward velocity at jump start. With gravityScale 4 this gives an apex of about 2.5 units.")]
        [Min(0f)] public float jumpVelocity = 14f;
        [Tooltip("Multiplier on BaseGravity (9.81). The Rigidbody2D's own gravity is off; the motor applies gravity.")]
        [Min(0f)] public float gravityScale = 4f;
        [Tooltip("Extra gravity while falling.")]
        [Min(1f)] public float fallMultiplier = 1.6f;
        [Tooltip("Upward velocity is multiplied by this when jump is released early.")]
        [Range(0f, 1f)] public float jumpCutMultiplier = 0.5f;
        [Min(0f)] public float maxFallSpeed = 20f;

        [Header("Forgiveness (spec 4.1, tunable)")]
        [Range(0.06f, 0.12f)] public float coyoteTime = 0.1f;
        [Range(0.08f, 0.15f)] public float jumpBufferTime = 0.12f;

        public float Gravity => BaseGravity * gravityScale;
    }
}
