using UnityEngine;
namespace Petble.Interaction
{
    public enum PointerDataKind { MouseSimulation, SyntheticTest, TrackedMotor }
    public readonly struct PointerSample
    {
        // Normalized full game viewport, bottom-left origin. Timestamp uses Unity's monotonic unscaled clock.
        public readonly Vector2 Position;
        public readonly double Timestamp;
        public readonly bool Valid;
        public readonly PointerDataKind Kind;
        public readonly string Source;
        public PointerSample(Vector2 position, double timestamp, bool valid, PointerDataKind kind, string source)
        { Position=position; Timestamp=timestamp; Valid=valid; Kind=kind; Source=source; }
        public bool IsFresh(double now, double maxAge=.25) => Valid && now-Timestamp>=-.05 && now-Timestamp<=maxAge &&
            !float.IsNaN(Position.x) && !float.IsNaN(Position.y) && !float.IsInfinity(Position.x) && !float.IsInfinity(Position.y) &&
            Position.x>=0 && Position.x<=1 && Position.y>=0 && Position.y<=1;
    }
    public interface IInteractionPointerSource { PointerSample ReadSample(); }
}
