using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
namespace Petble.Interaction
{
    [Serializable]
    public sealed class InteractionEventRecord
    {
        public int schemaVersion=3;
        public string sessionId,attemptId,eventName,utcTimestamp,source,dataKind,reason,activityId;
        public string requestOrigin;
        public double monotonicSeconds;
        public float selectionSeconds;
        public bool simulated,inputValid,selectionDurationAvailable;
    }
    [DisallowMultipleComponent]
    public sealed class InteractionEventLog : MonoBehaviour
    {
        [SerializeField, Min(32)] private int capacity=1000;
        private readonly List<InteractionEventRecord> records=new List<InteractionEventRecord>();
        private string sessionId;
        public IReadOnlyList<InteractionEventRecord> Records { get {EnsureSession();return records;} }
        public int DroppedRecords {get;private set;}
        public event Action<InteractionEventRecord> Recorded;
        private void Awake()=>EnsureSession();
        private void OnEnable()=>EnsureSession();
        private void EnsureSession() { if(sessionId==InteractionSession.Id)return;sessionId=InteractionSession.Id;records.Clear();DroppedRecords=0; }
        public void Record(string attempt,string name,PointerSample sample,float seconds=0,string reason="",string activity="",string requestOrigin="")
        {
            EnsureSession();
            var item=new InteractionEventRecord {sessionId=sessionId,attemptId=attempt,eventName=name,activityId=activity,
                utcTimestamp=DateTime.UtcNow.ToString("O"),monotonicSeconds=Time.realtimeSinceStartupAsDouble,
                requestOrigin=requestOrigin,source=sample.Source??"none",dataKind=sample.Kind.ToString(),simulated=sample.Kind!=PointerDataKind.TrackedMotor,
                selectionSeconds=seconds,reason=reason,inputValid=sample.IsFresh(Time.realtimeSinceStartupAsDouble),
                selectionDurationAvailable=name=="target_exited"||name=="selection_completed"};
            if(records.Count>=Mathf.Max(32,capacity)){records.RemoveAt(0);DroppedRecords++;}
            records.Add(item);Recorded?.Invoke(item);
        }
        [Serializable] private sealed class Export { public string purpose="technical-interaction-events"; public int droppedRecords; public InteractionEventRecord[] events; }
        public string ToJson() { EnsureSession();return JsonUtility.ToJson(new Export{droppedRecords=DroppedRecords,events=records.ToArray()},true); }
        public string ExportTechnicalEvents()
        {
            string folder=Path.Combine(Application.persistentDataPath,"TechnicalTests");Directory.CreateDirectory(folder);
            string path=Path.Combine(folder,"ball-events-"+sessionId+".json");File.WriteAllText(path,ToJson());return path;
        }
        [ContextMenu("Technical tests/Export events")]
        private void ExportFromInspector() { if(Application.isPlaying)ExportTechnicalEvents(); }
    }
}
