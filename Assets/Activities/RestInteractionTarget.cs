using UnityEngine;
using Petble.Interaction;
namespace Petble.Activities
{
    public sealed class RestInteractionTarget : MonoBehaviour, IDwellTarget
    {
        [SerializeField] private Renderer halo;
        [SerializeField] private Vector2 worldRadii=new Vector2(12,13);
        [SerializeField] private Vector2 minimumScreenRadii=new Vector2(70,28);
        private static readonly int BaseColor=Shader.PropertyToID("_BaseColor");
        private MaterialPropertyBlock properties;
        private Color originalColor;
        private float opacity;
        private bool visible;
        public bool Available => isActiveAndEnabled&&halo!=null&&halo.enabled;
        public void Configure(Renderer visual) { halo=visual; }
        public void SetVisible(bool value, bool soften=false)
        {
            if(halo==null)return;
            visible=value;
            if(properties==null)
            {
                properties=new MaterialPropertyBlock();
                halo.GetPropertyBlock(properties);
                originalColor=halo.sharedMaterial.GetColor(BaseColor);
            }
            if(!soften)ApplyOpacity(value?1:0);
        }

        private void LateUpdate()
        {
            float wanted=visible?1:0;
            if(properties!=null&&opacity!=wanted)
                ApplyOpacity(Mathf.MoveTowards(opacity,wanted,Time.unscaledDeltaTime*7));
        }

        private void ApplyOpacity(float value)
        {
            opacity=value;
            Color color=originalColor;
            color.a*=opacity;
            properties.SetColor(BaseColor,color);
            halo.SetPropertyBlock(properties);
            halo.enabled=opacity>0;
        }
        public bool ProjectArea(Camera camera,float scale,out Vector2 center,out Vector2 radii)
        {
            center=radii=Vector2.zero;if(!isActiveAndEnabled||halo==null||camera==null)return false;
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
