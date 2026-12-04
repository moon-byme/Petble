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
        public void Configure(MonoBehaviour value) { provider=value;SetSource(value as IInteractionPointerSource); }
        public void SetSource(IInteractionPointerSource value) { source=value;frame=-1;sessionVersion=InteractionSession.Version; }
        private void OnDisable() { source=null;frame=-1;sessionVersion=-1; }
        public PointerSample ReadSample()
        {
            if(!isActiveAndEnabled)return default;
            if(sessionVersion!=InteractionSession.Version)SetSource(provider as IInteractionPointerSource);
            if(frame!=Time.frameCount) { frame=Time.frameCount;source ??= provider as IInteractionPointerSource;sample=source!=null?source.ReadSample():default; }
            return sample;
        }
    }
}
