using System;
using UnityEngine;
namespace Petble.Interaction
{
    [DisallowMultipleComponent]
    public sealed class ShibiReactionController : MonoBehaviour
    {
        [SerializeField] private Animator animator;
        [SerializeField,Min(1)] private float entryTimeout=3;
        private static readonly int Idle=Animator.StringToHash("Base Layer.Idle");
        private static readonly int GivePaw=Animator.StringToHash("GivePaw");
        private static readonly int TailWag=Animator.StringToHash("TailWag");
        private bool requested,sent,entered,ownsTail,paused;
        private float entryWait;
        public bool IsBusy => requested;
        public bool IsBodyIdle => animator!=null && animator.isActiveAndEnabled && animator.isInitialized &&
            !animator.IsInTransition(0) && animator.GetCurrentAnimatorStateInfo(0).fullPathHash==Idle;
        public event Action Completed;
        public event Action<string> Failed;
        public void Configure(Animator dog) => animator=dog;
        public bool Request()
        {
            if(requested || animator==null || animator.runtimeAnimatorController==null)return false;
            requested=true;sent=entered=false;entryWait=0;return true;
        }
        private void Update()
        {
            if(!requested || paused)return;
            if(animator==null || !animator.isActiveAndEnabled || animator.runtimeAnimatorController==null)
            { Cancel();Failed?.Invoke("animator_unavailable");return; }
            if(!sent)
            {
                // Wait for natural Idle. No trigger is queued while the body is occupied.
                if(!IsBodyIdle || animator.GetInteger("RestMode")!=0 || animator.speed<=0)return;
                animator.ResetTrigger(GivePaw);animator.SetTrigger(GivePaw);sent=true;
                if(!animator.GetBool(TailWag)){animator.SetBool(TailWag,true);ownsTail=true;}
                return;
            }
            if(!IsBodyIdle)entered=true;
            if(entered && IsBodyIdle)
            { Cancel();Completed?.Invoke();return; }
            if(!entered && animator.speed>0)
            {
                entryWait+=Time.unscaledDeltaTime;
                if(entryWait>entryTimeout){Cancel();Failed?.Invoke("reaction_entry_timeout");}
            }
        }
        public void SetPaused(bool value)=>paused=value;
        public void Cancel()
        {
            // Clearing an unconsumed owned trigger does not interrupt an action that already started.
            if(sent && animator!=null)animator.ResetTrigger(GivePaw);
            if(ownsTail && animator!=null)animator.SetBool(TailWag,false);
            requested=sent=entered=ownsTail=paused=false;
        }
        private void OnDisable() => Cancel();
    }
}
