using UnityEngine;
using Petble.Interaction;
namespace Petble.Activities
{
    [DefaultExecutionOrder(-200)]
    public sealed class PointerInputRouter : MonoBehaviour, IInteractionPointerSource
    {
        [SerializeField] private MonoBehaviour provider;
        private IInteractionPointerSource source;
        private int frame=-1,sessionVersion=-1;
        private PointerSample sample;
        private Texture2D transparentCursor;
        private bool ownsSystemCursor;

        internal void SetCustomCursorActive(bool active)
        {
            if(!active || !isActiveAndEnabled || !Application.isFocused)
            {
                RestoreSystemCursor();
                return;
            }

            if(!ownsSystemCursor)
            {
                if(transparentCursor==null)
                {
                    transparentCursor=new Texture2D(16,16,TextureFormat.RGBA32,false)
                        {name="Petble transparent cursor",hideFlags=HideFlags.HideAndDontSave};
                    transparentCursor.SetPixels32(new Color32[16*16]);
                    transparentCursor.Apply();
                }
                // Keep the native cursor transparent if the host redraws it.
                Cursor.SetCursor(transparentCursor,Vector2.zero,CursorMode.Auto);
                ownsSystemCursor=true;
            }
            Cursor.visible=false;
        }

        private void RestoreSystemCursor()
        {
            if(!ownsSystemCursor)return;
            Cursor.SetCursor(null,Vector2.zero,CursorMode.Auto);
            Cursor.visible=true;
            ownsSystemCursor=false;
        }

        private void OnApplicationFocus(bool focused)
        {
            if(!focused)RestoreSystemCursor();
        }

        private void OnDestroy()
        {
            RestoreSystemCursor();
            if(transparentCursor!=null)Destroy(transparentCursor);
        }
        public void Configure(MonoBehaviour value) { provider=value;SetSource(value as IInteractionPointerSource); }
        public void SetSource(IInteractionPointerSource value) { source=value;frame=-1;sessionVersion=InteractionSession.Version; }
        private void OnDisable() { RestoreSystemCursor();source=null;frame=-1;sessionVersion=-1; }
        public PointerSample ReadSample()
        {
            if(!isActiveAndEnabled)return default;
            if(sessionVersion!=InteractionSession.Version)SetSource(provider as IInteractionPointerSource);
            if(frame!=Time.frameCount) { frame=Time.frameCount;source ??= provider as IInteractionPointerSource;sample=source!=null?source.ReadSample():default; }
            return sample;
        }
    }
}
