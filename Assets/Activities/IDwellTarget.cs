using UnityEngine;
namespace Petble.Interaction
{
    public interface IDwellTarget
    {
        bool Available { get; }
        bool ProjectArea(Camera camera, float scale, out Vector2 center, out Vector2 radii);
    }
}
