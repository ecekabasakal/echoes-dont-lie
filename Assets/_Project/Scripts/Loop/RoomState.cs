using System;
using UnityEngine;

namespace Echoes.Loop
{
    // Per-room loop settings (filled from level data by the level loader).
    [Serializable]
    public sealed class RoomState
    {
        public const float DefaultLoopSeconds = 15f;
        public const int DefaultMaxEchoes = 4;

        public float LoopSeconds = DefaultLoopSeconds;
        public int MaxEchoes = DefaultMaxEchoes;
        public Vector2 SpawnPoint;

        public RoomState() { }

        public RoomState(float loopSeconds, int maxEchoes, Vector2 spawnPoint)
        {
            LoopSeconds = loopSeconds;
            MaxEchoes = maxEchoes;
            SpawnPoint = spawnPoint;
        }
    }
}
