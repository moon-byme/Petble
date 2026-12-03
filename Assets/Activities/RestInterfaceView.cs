using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Petble.Interaction;
namespace Petble.Activities
{
    // Presentation only: awards are committed once by ProgressionModel, never by a token arrival.
    public sealed class RestInterfaceView : MonoBehaviour
    {
        [SerializeField] private Canvas canvas;
        [SerializeField] private Camera worldCamera;
        [SerializeField] private Transform head;
        [SerializeField] private PointerInputRouter pointer;
        [SerializeField] private DwellSelector selector;
        [SerializeField] private RestPoseController pose;
        [SerializeField] private ProgressionController progression;
        [SerializeField] private InteractionEventLog eventLog;
        [SerializeField] private RectTransform badge,cursor,cursorHalo,zzz;
        [SerializeField] private Image barFill,cursorProgress;
        [SerializeField] private TMP_Text counter,level;
        [SerializeField] private TMP_Text[] sleepLetters;
        [SerializeField,Min(.2f)] private float sleepEmissionInterval=.65f;
        [SerializeField,Min(.5f)] private float sleepLetterLifetime=3;
        [SerializeField] private Vector2 sleepHeadOffset=new Vector2(-25,105);
        [SerializeField] private Vector2 sleepTravel=new Vector2(125,165);
        private Vector2[] sleepStarts;
        private float sleepClock;
        private bool sleepRunning;
        public bool HasSleepSignals=>sleepLetters!=null&&sleepLetters.Length==8&&Array.TrueForAll(sleepLetters,l=>l!=null);
        public int EmittedSleepLetters {get;private set;}
        public bool SleepSignalsFinished {get;private set;}
        public float SleepSignalTime=>sleepClock;
        public int ActiveSleepLetters {get;private set;}
        [SerializeField] private RectTransform[] menuItems;
        [SerializeField] private Image[] tokenImages;
        [SerializeField,Min(.2f)] private float floatSeconds=.65f;
        [SerializeField,Min(.2f)] private float flightSeconds=1.15f;
        [SerializeField,Min(0)] private float tokenStagger=.16f;
        private readonly Queue<RewardGrant> queue=new Queue<RewardGrant>();
        private RewardGrant grant;
        private Vector2[] starts;
        private float clock,pulse,fill,visualTime;
        private int arrived,displayed;
        private bool animating,paused,originalCursorVisible,cursorOwned;
        public int DisplayedPaws=>displayed;
        public int ArrivedTokens {get;private set;}
        public int ActiveTokens=>animating?grant.Amount-arrived:0;
        public void Configure(Canvas owner,Camera camera,Transform anchor,PointerInputRouter input,DwellSelector dwell,RestPoseController rest,ProgressionController progress,InteractionEventLog log)
        {canvas=owner;worldCamera=camera;head=anchor;pointer=input;selector=dwell;pose=rest;progression=progress;eventLog=log;}
        private void OnEnable()
        {
            if(progression!=null){progression.Awarded+=OnAward;progression.Reset+=ResetDisplay;}
            originalCursorVisible=Cursor.visible;ResetDisplay();
        }
        private void OnDisable()
        {
            if(progression!=null){progression.Awarded-=OnAward;progression.Reset-=ResetDisplay;}
            RestoreCursor();queue.Clear();animating=false;StopSleepSignals();
            if(tokenImages!=null)foreach(var item in tokenImages)if(item!=null)item.enabled=false;
            displayed=progression!=null&&progression.Model!=null?progression.Model.Total:0;
        }
        public void SetPaused(bool value)=>paused=value;
        private void ResetDisplay()
        {
            queue.Clear();animating=false;displayed=progression!=null&&progression.Model!=null?progression.Model.Total:0;fill=Mathf.Clamp01((float)displayed/ProgressionController.Goal);ArrivedTokens=0;
            if(tokenImages!=null)foreach(var item in tokenImages)if(item!=null)item.enabled=false;
            RefreshCounter();
        }
        private void OnAward(RewardGrant value)=>queue.Enqueue(value);
        private void RefreshCounter()
        {
            if(counter!=null)counter.text=displayed+"/"+ProgressionController.Goal;
            if(level!=null)level.text=(progression!=null&&progression.Model!=null&&displayed>=progression.Model.Total?progression.Model.Level:0).ToString();
        }
        private Vector2 Local(Vector2 screen)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)canvas.transform,screen,null,out var point);return point;
        }
        private Vector2 Clamp(Vector2 point,float padding)
        {
            Rect safe=Screen.safeArea;Vector2 low=Local(safe.min)+Vector2.one*padding,high=Local(safe.max)-Vector2.one*padding;
            return new Vector2(Mathf.Clamp(point.x,low.x,high.x),Mathf.Clamp(point.y,low.y,high.y));
        }
        private void LateUpdate()
        {
            if(canvas==null)return;
            float dt=Mathf.Min(.1f,Time.unscaledDeltaTime);if(!paused)visualTime+=dt;
            UpdateCursor(dt);
            UpdateSleepSignals(dt);
            if(paused)return;
            if(!animating&&queue.Count>0)BeginTokens(queue.Dequeue());
            if(animating)UpdateTokens(dt);
            pulse=Mathf.MoveTowards(pulse,0,dt*2);
            if(badge!=null)badge.localScale=Vector3.one*(1+.06f*Mathf.Sin(pulse*Mathf.PI));
            fill=Mathf.MoveTowards(fill,Mathf.Clamp01((float)displayed/ProgressionController.Goal),dt*.5f);
            if(barFill!=null)barFill.fillAmount=fill;
        }
        public void BeginSleepSignals()
        {
            StopSleepSignals();SleepSignalsFinished=false;EmittedSleepLetters=0;sleepClock=0;
            if(sleepLetters==null||sleepLetters.Length==0||head==null||worldCamera==null||canvas==null)return;
            sleepStarts=new Vector2[sleepLetters.Length];sleepRunning=true;
            if(zzz!=null)zzz.gameObject.SetActive(true);
        }
        public void StopSleepSignals()
        {
            sleepRunning=false;SleepSignalsFinished=false;ActiveSleepLetters=0;
            if(sleepLetters!=null)foreach(var letter in sleepLetters)if(letter!=null)letter.enabled=false;
        }
        private void UpdateSleepSignals(float dt)
        {
            if(!sleepRunning||paused)return;
            sleepClock+=dt;ActiveSleepLetters=0;
            for(int i=0;i<sleepLetters.Length;i++)
            {
                float age=sleepClock-i*sleepEmissionInterval;
                var letter=sleepLetters[i];if(letter==null||age<0)continue;
                if(i>=EmittedSleepLetters)
                {
                    Vector3 screen=worldCamera.WorldToScreenPoint(head.position);
                    // Keep the entire straight path inside the safe area.
                    Vector2 start=Local(screen)+sleepHeadOffset;
                    Vector2 end=Clamp(start+sleepTravel,55);
                    sleepStarts[i]=Clamp(end-sleepTravel,55);EmittedSleepLetters=i+1;
                }
                if(age>=sleepLetterLifetime){letter.enabled=false;continue;}
                float t=Mathf.Clamp01(age/sleepLetterLifetime);
                letter.enabled=true;ActiveSleepLetters++;
                letter.rectTransform.anchoredPosition=sleepStarts[i]+sleepTravel*t;
                letter.rectTransform.localScale=Vector3.one*Mathf.Lerp(.65f,1.25f,t);
                Color color=letter.color;
                color.a=Mathf.SmoothStep(0,1,Mathf.Clamp01(age/.18f))*(1-Mathf.SmoothStep(0,1,t));letter.color=color;
            }
            if(EmittedSleepLetters==sleepLetters.Length&&ActiveSleepLetters==0)
            {sleepRunning=false;SleepSignalsFinished=true;}
        }
        private void UpdateCursor(float dt)
        {
            if(pointer==null||cursor==null)return;
            var sample=pointer.ReadSample();bool valid=sample.IsFresh(Time.realtimeSinceStartupAsDouble);
            cursor.gameObject.SetActive(valid);
            if(!valid){RestoreCursor();return;}
            if(Application.isFocused){if(!cursorOwned){originalCursorVisible=Cursor.visible;cursorOwned=true;}Cursor.visible=false;}
            else RestoreCursor();
            Vector2 screen=Vector2.Scale(sample.Position,new Vector2(Screen.width,Screen.height));
            cursor.anchoredPosition=Clamp(Local(screen),48);
            bool hover=selector!=null&&selector.IsInside;
            if(menuItems!=null)foreach(var item in menuItems)
            {
                if(item==null)continue;
                bool over=RectTransformUtility.RectangleContainsScreenPoint(item,screen,null);
                item.localScale=Vector3.Lerp(item.localScale,Vector3.one*(over?1.06f:1),dt*10);
                hover|=over;
            }
            cursor.localScale=Vector3.Lerp(cursor.localScale,Vector3.one*(hover?1.07f:1),dt*10);
            if(cursorHalo!=null)cursorHalo.localScale=Vector3.one*(hover?1.08f:1);
            if(cursorProgress!=null){cursorProgress.fillAmount=selector!=null?selector.Progress:0;cursorProgress.enabled=selector!=null&&selector.Progress>0;}
        }
        private void RestoreCursor(){if(cursorOwned){Cursor.visible=originalCursorVisible;cursorOwned=false;}}
        private void BeginTokens(RewardGrant value)
        {
            grant=value;clock=0;arrived=0;animating=true;starts=new Vector2[value.Amount];
            Vector3 screen=worldCamera.WorldToScreenPoint(head.position);
            Vector2 origin=Local(screen);
            Vector2[] offsets={new Vector2(-175,-110),new Vector2(180,-130),new Vector2(-205,-245),new Vector2(205,-255)};
            for(int i=0;i<value.Amount;i++)
            {
                starts[i]=Clamp(origin+offsets[i%offsets.Length],80);
                tokenImages[i].enabled=false;tokenImages[i].rectTransform.anchoredPosition=starts[i];
            }
        }
        private void UpdateTokens(float dt)
        {
            clock+=dt;
            Vector2 destination=Local(RectTransformUtility.WorldToScreenPoint(null,badge.position));
            for(int i=0;i<grant.Amount;i++)
            {
                var image=tokenImages[i];float age=clock-i*tokenStagger;
                if(age<0)continue;
                if(age>=floatSeconds+flightSeconds)
                {
                    if(image.enabled)
                    {
                        image.enabled=false;arrived++;ArrivedTokens++;displayed++;pulse=1;RefreshCounter();
                        eventLog?.Record(grant.CompletionId,"reward_token_arrived",pointer.ReadSample(),0,(i+1)+"/"+grant.Amount,grant.ActivityId);
                    }
                    continue;
                }
                image.enabled=true;float travel=Mathf.Clamp01((age-floatSeconds)/flightSeconds);
                Vector2 start=starts[i]+Vector2.up*(Mathf.Min(age,floatSeconds)*22);
                Vector2 control=(start+destination)*.5f+Vector2.up*90;
                float eased=travel*travel*(3-2*travel);
                image.rectTransform.anchoredPosition=(1-eased)*(1-eased)*start+2*(1-eased)*eased*control+eased*eased*destination;
                image.rectTransform.localScale=Vector3.one*Mathf.Lerp(1,.7f,travel);
                image.color=new Color(1,1,1,Mathf.Clamp01(age/.18f));
            }
            if(arrived>=grant.Amount){animating=false;RefreshCounter();}
        }
    }
}
