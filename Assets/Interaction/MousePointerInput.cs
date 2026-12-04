using UnityEngine;
using UnityEngine.InputSystem;
namespace Petble.Interaction
{
    [DisallowMultipleComponent]
    public sealed class MousePointerInput : MonoBehaviour, IInteractionPointerSource
    {
        public PointerSample ReadSample()
        {
            var mouse=Mouse.current;
            bool valid=isActiveAndEnabled && Application.isFocused && mouse!=null && Screen.width>0 && Screen.height>0;
            Vector2 point=mouse!=null?mouse.position.ReadValue():Vector2.zero;
            return new PointerSample(new Vector2(point.x/Mathf.Max(1,Screen.width),point.y/Mathf.Max(1,Screen.height)),
                Time.realtimeSinceStartupAsDouble,valid,PointerDataKind.MouseSimulation,"mouse-debug");
        }
    }
}
