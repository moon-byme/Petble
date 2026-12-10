using System;
using UnityEngine;
namespace Petble.Interaction
{
    [DisallowMultipleComponent]
    public sealed class DwellSelector : MonoBehaviour
    {
        [SerializeField] private MonoBehaviour pointerSource;
        [SerializeField] private MonoBehaviour target;
        [SerializeField] private Camera projectionCamera;
        [SerializeField] private Canvas canvas;
        [SerializeField, Min(.2f)] private float dwellSeconds=2f;
        private IInteractionPointerSource source;
        private bool active, armed, inside, completed, suspended;
        private float elapsed;
        public event Action<PointerSample> Entered;
        public event Action<PointerSample,float,string> Exited;
        public event Action<PointerSample,float> Selected;
        public bool HasConfiguration => target is IDwellTarget && projectionCamera!=null && canvas!=null && (source!=null || pointerSource is IInteractionPointerSource);
        public PointerSample CaptureSample()=>source!=null?source.ReadSample():default;
        public float Progress => Mathf.Clamp01(elapsed/Mathf.Max(.2f,dwellSeconds));
        public float DwellSeconds => dwellSeconds;
        public void SetDwellSeconds(float seconds)
        {
            if(float.IsNaN(seconds)||float.IsInfinity(seconds))throw new ArgumentOutOfRangeException(nameof(seconds));
            seconds=Mathf.Max(.2f,seconds);
            if(Mathf.Approximately(dwellSeconds,seconds))return;
            StopSelection("duration_changed");dwellSeconds=seconds;
        }
        public bool IsInside => inside;
        public bool IsArmed => armed;
        public bool IsSelecting => active;
        public PointerSample LastSample {get;private set;}
        public void Configure(MonoBehaviour input,MonoBehaviour ball,Camera camera,Canvas owner)
        { pointerSource=input;target=ball;projectionCamera=camera;canvas=owner;source=input as IInteractionPointerSource; }
        public void SetTarget(MonoBehaviour value)
        { StopSelection("target_changed");target=value; }
        private void Awake() { if(source==null)source=pointerSource as IInteractionPointerSource; }
        public void SetPointerSource(IInteractionPointerSource input)
        { StopSelection("input_changed");source=input; }
        public void BeginSelection()=>StartSelection(false);
        public void ResumeSelection()=>StartSelection(true);
        private void StartSelection(bool resume)
        {
            bool ready=resume&&suspended&&armed;
            StopSelection("rearmed");active=true;armed=ready;completed=false;
        }
        // While the body is busy, observe valid exits but never accumulate dwell or select.
        // Pause, reset, configuration changes and input loss still discard the rearm.
        public void SuspendSelection(string reason="target_busy")
        {
            bool ready=armed&&!completed;
            StopSelection(reason);suspended=true;armed=ready;completed=false;
            bool valid=ReadHit(out var sample,out bool hit);LastSample=sample;
            if(!valid)armed=false;
            else if(!hit)armed=true;
        }
        public void StopSelection(string reason="stopped")
        {
            if(inside)Exited?.Invoke(LastSample,elapsed,reason);
            active=armed=inside=suspended=false;elapsed=0;
        }
        private bool ReadHit(out PointerSample sample,out bool hit)
        {
            if(source==null)source=pointerSource as IInteractionPointerSource;
            sample=source!=null?source.ReadSample():default;hit=false;
            if(!sample.IsFresh(Time.realtimeSinceStartupAsDouble)||Time.unscaledDeltaTime>.2f||
                !(target is IDwellTarget area)||canvas==null||
                !area.ProjectArea(projectionCamera,canvas.scaleFactor,out Vector2 center,out Vector2 radii))return false;
            Vector2 delta=Vector2.Scale(sample.Position,new Vector2(Screen.width,Screen.height))-center;
            hit=delta.x*delta.x/(radii.x*radii.x)+delta.y*delta.y/(radii.y*radii.y)<=1;
            return true;
        }
        private void OnDisable() => StopSelection("disabled");
        private void Update()
        {
            if(!active || completed)return;
            bool valid=ReadHit(out var sample,out bool hit);
            LastSample=sample;
            if(!valid)
            {
                if(inside)Exited?.Invoke(sample,elapsed,"input_invalid_or_target_unavailable");
                inside=false;armed=false;elapsed=0;return;
            }
            if(!hit)
            {
                if(inside)Exited?.Invoke(sample,elapsed,"pointer_left");
                inside=false;elapsed=0;armed=true;return;
            }
            if(!armed)return; // A valid exit is required after request, pause, reset or tracking loss.
            if(!inside) { inside=true;elapsed=0;Entered?.Invoke(sample);return; }
            elapsed+=Time.unscaledDeltaTime;
            if(elapsed<Mathf.Max(.2f,dwellSeconds))return;
            float confirmedSeconds=elapsed;
            completed=true;active=false;inside=false;elapsed=0;
            Selected?.Invoke(sample,confirmedSeconds); // Latch before callbacks prevents duplicate selection.
        }
    }
}
