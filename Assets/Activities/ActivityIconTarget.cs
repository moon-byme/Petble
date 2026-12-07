using UnityEngine;
using Petble.Interaction;
namespace Petble.Activities
{
    // Uses the same selector and input contract as activity halos.
    public sealed class ActivityIconTarget : MonoBehaviour, IDwellTarget
    {
        private readonly Vector3[] corners=new Vector3[4];
        private RectTransform rect;
        public bool Available => isActiveAndEnabled;
        public bool ProjectArea(Camera camera,float scale,out Vector2 center,out Vector2 radii)
        {
            rect ??= (RectTransform)transform;
            rect.GetWorldCorners(corners);
            Vector2 min=RectTransformUtility.WorldToScreenPoint(null,corners[0]);
            Vector2 max=RectTransformUtility.WorldToScreenPoint(null,corners[2]);
            center=(min+max)*.5f;radii=(max-min)*.5f;
            return Available&&radii.x>0&&radii.y>0;
        }
    }
}
