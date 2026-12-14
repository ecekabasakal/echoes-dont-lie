using System;

namespace Echoes.Recording
{
    // Preallocated recordings for one room (max echoes + 1: the echoes plus the loop being recorded).
    public sealed class RecordingPool
    {
        readonly EchoRecording[] free;
        int freeCount;

        public RecordingPool(int count, int frameCapacity)
        {
            if (count < 1) throw new ArgumentOutOfRangeException(nameof(count), count, "Pool needs at least one recording.");
            free = new EchoRecording[count];
            for (int i = 0; i < count; i++) free[i] = new EchoRecording(frameCapacity);
            freeCount = count;
            FrameCapacity = frameCapacity;
        }

        public int FrameCapacity { get; }
        public int TotalCount => free.Length;
        public int FreeCount => freeCount;

        public EchoRecording Rent()
        {
            if (freeCount == 0) throw new InvalidOperationException("Recording pool is empty.");
            var recording = free[--freeCount];
            free[freeCount] = null;
            recording.Clear();
            return recording;
        }

        public void Return(EchoRecording recording)
        {
            if (recording == null) throw new ArgumentNullException(nameof(recording));
            if (recording.Capacity != FrameCapacity || freeCount == free.Length)
                throw new InvalidOperationException("Recording does not belong to this pool.");
            for (int i = 0; i < freeCount; i++)
                if (ReferenceEquals(free[i], recording)) throw new InvalidOperationException("Recording returned twice.");
            recording.Clear();
            free[freeCount++] = recording;
        }
    }
}
