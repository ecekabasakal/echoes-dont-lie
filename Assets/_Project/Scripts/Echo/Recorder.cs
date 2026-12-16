namespace Echoes.Recording
{
    // Implemented by whatever is being recorded (an adapter around the player).
    public interface IRecordSource
    {
        EchoFrame Capture();
    }

    // Copies one frame from the source into the target recording per call. No allocations.
    public sealed class Recorder
    {
        public IRecordSource Source { get; set; }
        public EchoRecording Target { get; set; }

        // False when there is no source/target or the target is full.
        public bool Capture()
        {
            if (Source == null || Target == null) return false;
            return Target.TryAdd(Source.Capture());
        }
    }
}
