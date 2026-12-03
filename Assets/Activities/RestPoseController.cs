using UnityEngine;
namespace Petble.Activities
{
    public sealed class RestPoseController : MonoBehaviour
    {
        [SerializeField] private Animator animator;
        [SerializeField,Range(1,2)] private int restMode=1;
        private bool paused,ownsRest;
        [SerializeField,Min(.1f)] private float facialBlendSeconds=.6f;
        private float previousSpeed=1;
        private int facialLayer=-1;
        public float RestFaceWeight=>Ready&&facialLayer>=0?animator.GetLayerWeight(facialLayer):0;
        private void Start(){if(animator!=null)facialLayer=animator.GetLayerIndex("RestFace");}
        private void Update()
        {
            if(paused||!Ready||facialLayer<0)return;
            // Close during the entry, retaining the existing gentle blend and final pose.
            float target=ownsRest&&(IsEnteringRest||IsResting)?1:0;
            animator.SetLayerWeight(facialLayer,Mathf.MoveTowards(animator.GetLayerWeight(facialLayer),target,Mathf.Min(.1f,Time.unscaledDeltaTime)/facialBlendSeconds));
        }
        private bool IsEnteringRest
        {
            get
            {
                string state=restMode==1?"Base Layer.RestSide.Enter":"Base Layer.RestBelly.Enter";
                return animator.GetCurrentAnimatorStateInfo(0).IsName(state)||(animator.IsInTransition(0)&&animator.GetNextAnimatorStateInfo(0).IsName(state));
            }
        }
        public Animator Animator => animator;
        public bool IsIdle => Ready&&!animator.IsInTransition(0)&&animator.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.Idle");
        public bool IsResting => Ready&&!animator.IsInTransition(0)&&animator.GetCurrentAnimatorStateInfo(0).IsName(restMode==1?"Base Layer.RestSide.Rest":"Base Layer.RestBelly.Rest");
        public bool Ready => animator!=null&&animator.isActiveAndEnabled&&animator.isInitialized&&animator.runtimeAnimatorController!=null;
        public void Configure(Animator value) { animator=value; }
        public bool TryRest()
        {
            if(paused||!Ready||(!IsIdle&&!IsResting))return false;
            animator.SetInteger("RestMode",restMode);ownsRest=true;return true;
        }
        public void WakeForFutureActivity()
        {
            if(Ready&&ownsRest)animator.SetInteger("RestMode",0);
            ownsRest=false;
        }
        public void WakeNaturally()=>WakeForFutureActivity();
        public void SetPaused(bool value)
        {
            if(paused==value||animator==null)return;
            paused=value;
            if(value){previousSpeed=animator.speed;animator.speed=0;}
            else animator.speed=previousSpeed;
        }
        private void OnDisable() { SetPaused(false);WakeForFutureActivity();if(Ready&&facialLayer>=0)animator.SetLayerWeight(facialLayer,0); }
    }
}
