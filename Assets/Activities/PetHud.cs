using System;
using Petble.Interaction;
using UnityEngine;
using UnityEngine.UI;

namespace Petble.Activities
{
    internal sealed class PetHud : IDisposable
    {
        private static readonly Color Pending=new Color32(232,165,164,255);
        private static readonly Color Active=new Color32(243,202,115,255);
        private static readonly Color Done=new Color32(163,204,169,255);
        private static readonly string[] Ids={"rest","affection","give-paw","music","play"};
        private const float Spacing=134, RowWidth=652, RowHeight=123;
        private readonly RectTransform canvas,root,pawItem;
        private readonly Outline[] outlines=new Outline[Ids.Length];
        private readonly string[] attempts=new string[Ids.Length];
        private readonly bool[] completed=new bool[Ids.Length],rewarded=new bool[Ids.Length];
        private readonly InteractionEventLog log;
        private Rect safeArea;
        private Vector2 canvasSize;

        public PetHud(Canvas owner,RectTransform affection,RectTransform givePaw,RectTransform music,
            Sprite restIcon,Sprite ballIcon,InteractionEventLog log)
        {
            canvas=(RectTransform)owner.transform;
            this.log=log;
            root=new GameObject("ShibiPanel",typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(canvas,false);
            root.anchorMin=root.anchorMax=root.pivot=Vector2.zero;
            root.sizeDelta=new Vector2(RowWidth,RowHeight);
            root.SetAsFirstSibling();
            pawItem=givePaw;

            var items=new[]{CopyItem(affection,restIcon),affection,givePaw,music,CopyItem(affection,ballIcon)};
            for(int i=0;i<items.Length;i++)
            {
                var item=items[i];
                item.name="Activity-"+Ids[i];
                item.SetParent(root,false);
                item.anchorMin=item.anchorMax=Vector2.zero;
                item.anchoredPosition=new Vector2(58+i*Spacing,58);
                item.gameObject.SetActive(true);
                // Preserve the original button art and apply state on its outer edge.
                var outline=item.gameObject.AddComponent<Outline>();
                outline.effectDistance=new Vector2(4,-4);
                outline.effectColor=Pending;
                outlines[i]=outline;
            }

            Layout();
            foreach(var record in log.Records)OnEvent(record);
            log.Recorded+=OnEvent;
        }

        private static RectTransform CopyItem(RectTransform original,Sprite icon)
        {
            var copy=UnityEngine.Object.Instantiate(original);
            var image=copy.Find("Icon").GetComponent<Image>();
            image.sprite=icon;
            image.preserveAspect=true;
            return copy;
        }

        public void Layout()
        {
            var safe=Screen.safeArea;
            if(safe==safeArea&&canvas.rect.size==canvasSize)return;
            safeArea=safe;
            canvasSize=canvas.rect.size;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvas,safe.min,null,out var origin);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvas,safe.max,null,out var end);
            Vector2 usable=end-origin;
            float scale=Mathf.Min(.83f,Mathf.Min(usable.x*.46f/RowWidth,usable.y*.21f/RowHeight));
            root.localScale=Vector3.one*scale;
            root.anchoredPosition=origin-canvas.rect.min+Vector2.one*16;
        }

        public void HandleClick(Vector2 point,Action requestPaw)
        {
            if(RectTransformUtility.RectangleContainsScreenPoint(pawItem,point))requestPaw?.Invoke();
        }

        private void OnEvent(InteractionEventRecord record)
        {
            int index=Array.IndexOf(Ids,record.activityId);
            if(index<0)return;
            if(record.eventName=="request_presented")
            {
                attempts[index]=record.attemptId;
                rewarded[index]=false;
                outlines[index].effectColor=Active;
            }
            else if(attempts[index]!=null&&attempts[index]==record.attemptId)
            {
                if(record.eventName=="reward_granted")rewarded[index]=true;
                if(record.eventName=="activity_ended"||record.eventName=="cancelled")
                {
                    if(record.eventName=="activity_ended"&&rewarded[index])completed[index]=true;
                    attempts[index]=null;
                    outlines[index].effectColor=completed[index]?Done:Pending;
                }
            }
        }

        public void Reset()
        {
            Array.Clear(attempts,0,attempts.Length);
            Array.Clear(completed,0,completed.Length);
            Array.Clear(rewarded,0,rewarded.Length);
            foreach(var outline in outlines)outline.effectColor=Pending;
        }

        public void Dispose()=>log.Recorded-=OnEvent;
    }
}
