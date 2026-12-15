using System.Collections.Generic;
using Echoes.Player;
using UnityEngine;

namespace Echoes.Recording
{
    // Owns the pooled Echo objects of a room: one per recording, oldest first.
    public sealed class EchoSpawner : MonoBehaviour
    {
        // Matches the player's collider (PlayerController.BodySize, centred).
        [SerializeField] Vector2 bodySize = PlayerController.BodySize;
        [SerializeField] Vector2 bodyOffset = Vector2.zero;
        [SerializeField] float headHeight = 0.1f;

        readonly List<Echo> pool = new List<Echo>(8);
        readonly List<ForgedDeviation> forgeries = new List<ForgedDeviation>(2);
        int activeCount;

        public int ActiveCount => activeCount;
        public int PooledCount => pool.Count;
        public Echo GetActive(int index) => index < activeCount ? pool[index] : null;

        public Vector2 BodySize => bodySize;

        // Also resizes echoes that were already created by Prewarm.
        public void Configure(Vector2 size, Vector2 offset, float headThickness)
        {
            bodySize = size;
            bodyOffset = offset;
            headHeight = headThickness;
            for (int i = 0; i < pool.Count; i++) pool[i].Build(bodySize, bodyOffset, headHeight);
        }

        // Creates the Echo objects up front (call on room load) so making an echo later allocates nothing.
        public void Prewarm(int count)
        {
            while (pool.Count < count) pool.Add(CreateEcho(pool.Count));
        }

        // The room's forged echoes (ForgedEchoModifier). Applied to the echoes at the next Sync; null or
        // empty = none. Echo number n is the active echo at index n - 1 (recordings are oldest first).
        public void SetForgeries(IReadOnlyList<ForgedDeviation> deviations)
        {
            forgeries.Clear();
            if (deviations != null)
                for (int i = 0; i < deviations.Count; i++) forgeries.Add(deviations[i]);
        }

        public ForgedDeviation ForgeryFor(int echoNumber)
        {
            for (int i = 0; i < forgeries.Count; i++)
                if (forgeries[i].EchoNumber == echoNumber) return forgeries[i];
            return null;
        }

        // Binds one active Echo per recording and puts all of them back at frame 0.
        public void Sync(IReadOnlyList<EchoRecording> recordings, int currentLoop)
        {
            int count = recordings?.Count ?? 0;
            Prewarm(count);
            for (int i = 0; i < pool.Count; i++)
            {
                var echo = pool[i];
                if (i < count)
                {
                    var recording = recordings[i];
                    if (!echo.gameObject.activeSelf) echo.gameObject.SetActive(true);
                    echo.Bind(recording, Mathf.Max(0, currentLoop - recording.RecordedInLoop - 1));
                    echo.SetForgery(ForgeryFor(i + 1));
                    echo.ResetToLoopStart();
                }
                else
                {
                    echo.Unbind();
                    if (echo.gameObject.activeSelf) echo.gameObject.SetActive(false);
                }
            }
            activeCount = count;
        }

        public void ApplyStep(int step)
        {
            for (int i = 0; i < activeCount; i++) pool[i].ReplayStep(step);
        }

        public void HideAll() => Sync(null, 0);

        Echo CreateEcho(int index)
        {
            var go = new GameObject("Echo " + index);
            go.transform.SetParent(transform, false);
            var echo = go.AddComponent<Echo>();
            echo.Build(bodySize, bodyOffset, headHeight);
            go.SetActive(false);
            return echo;
        }
    }
}
