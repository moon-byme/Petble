using UnityEngine;
using Petble.Interaction;
namespace Petble.Activities
{
    public sealed class RestInteractionTarget : MonoBehaviour, IDwellTarget
    {
        [SerializeField] private Renderer halo;
        [SerializeField] private Vector2 worldRadii=new Vector2(12,13);
        [SerializeField] private Vector2 minimumScreenRadii=new Vector2(70,28);
        public bool Available => isActiveAndEnabled&&halo!=null&&halo.enabled;
        public void Configure(Renderer visual) { halo=visual; }
        public void SetVisible(bool value) { if(halo!=null)halo.enabled=value; }
        public bool ProjectArea(Camera camera,float scale,out Vector2 center,out Vector2 radii)
        {
            center=radii=Vector2.zero;if(!Available||camera==null)return false;
            Vector3 p=camera.WorldToScreenPoint(transform.position);if(p.z<=camera.nearClipPlane)return false;
            center=p;
            Vector3 x=camera.WorldToScreenPoint(transform.position+Vector3.right*worldRadii.x);
            Vector3 z=camera.WorldToScreenPoint(transform.position+Vector3.forward*worldRadii.y);
            radii=new Vector2(Mathf.Max(minimumScreenRadii.x*scale,Mathf.Abs(x.x-p.x)),
                Mathf.Max(minimumScreenRadii.y*scale,Mathf.Abs(z.y-p.y)));
            Rect safe=Screen.safeArea;
            return center.x-radii.x>=safe.xMin&&center.x+radii.x<=safe.xMax&&
                center.y-radii.y>=safe.yMin&&center.y+radii.y<=safe.yMax&&camera.pixelRect.Contains(center);
        }
    }
}
