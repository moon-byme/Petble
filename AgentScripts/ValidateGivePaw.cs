using System;
using System.Collections;
using System.IO;
using Petble.Activities;
using Petble.Interaction;
using UnityEditor.Media;
using UnityEngine;

// Run through the project's Unity Pipeline external script workflow in Play Mode.
public sealed class ValidateGivePaw : MonoBehaviour
{
    private const string Output = "Artifacts/GivePaw";
    private sealed class Pointer : IInteractionPointerSource
    {
        public Vector2 Position;
        public bool Valid = true;
        public PointerSample ReadSample() => new PointerSample(Position, Time.realtimeSinceStartupAsDouble,
            Valid, PointerDataKind.SyntheticTest, "give-paw-test");
    }

    public static string StartValidation()
    {
        if (!Application.isPlaying) throw new InvalidOperationException("Enter Play Mode first.");
        Directory.CreateDirectory(Output);
        File.WriteAllText(Output + "/checks.txt", "");
        var runner = new GameObject(nameof(ValidateGivePaw)).AddComponent<ValidateGivePaw>();
        runner.StartCoroutine(runner.Verify());
        return Output;
    }

    private static void Check(bool passed, string description)
    {
        File.AppendAllText(Output + "/checks.txt", (passed ? "PASS " : "FAIL ") + description + "\n");
        if (!passed) throw new InvalidOperationException(description);
    }

    private static IEnumerator Until(Func<bool> condition, string description, float seconds = 18)
    {
        float deadline = Time.realtimeSinceStartup + seconds;
        bool passed;
        while (!(passed = condition()) && Time.realtimeSinceStartup < deadline) yield return null;
        Check(passed, description);
    }

    private static Vector2 ScreenPoint(MonoBehaviour target)
    {
        var canvas = GameObject.Find("GivePawHalo").GetComponentInParent<Canvas>();
        if (!((IDwellTarget)target).ProjectArea(Camera.main, canvas.scaleFactor, out var center, out _))
            throw new InvalidOperationException("Target projection unavailable.");
        return new Vector2(center.x / Screen.width, center.y / Screen.height);
    }

    private IEnumerator Verify()
    {
        var rest = FindAnyObjectByType<RestActivityController>();
        var paw = FindAnyObjectByType<GivePawActivity>();
        var pose = FindAnyObjectByType<RestPoseController>();
        var rewards = FindAnyObjectByType<ProgressionController>();
        var view = FindAnyObjectByType<RestInterfaceView>();
        var router = FindAnyObjectByType<PointerInputRouter>();
        var pointer = new Pointer { Position = new Vector2(.95f, .1f) };
        router.SetSource(pointer);
        rest.Cancel();
        rewards.ResetSession();
        Check(paw != null && paw.TryRequest(), "Give Paw starts from idle");
        Check(!rest.TryRequestRest(), "Rest cannot start during Give Paw");
        yield return Until(() => paw.Available && rest.Selector.IsArmed, "Halo visible and selector armed");
        pointer.Position = ScreenPoint(paw);
        yield return Until(() => rest.Selector.Progress > .15f, "Palm starts dwell");
        paw.SetPaused(true);
        yield return new WaitForSecondsRealtime(1.1f);
        Check(rewards.Model.Total == 0 && !rest.Selector.IsSelecting, "Pause prevents completion");
        paw.SetPaused(false);
        pointer.Position = new Vector2(.95f, .1f);
        yield return Until(() => rest.Selector.IsArmed, "Resume requires leaving the target");
        pointer.Position = ScreenPoint(paw);
        yield return Until(() => rest.Selector.Progress > .15f, "Dwell restarts");
        pointer.Valid = false;
        yield return Until(() => !rest.Selector.IsArmed, "Input loss clears dwell");
        paw.Cancel();
        Check(!paw.IsActive && rewards.Model.Total == 0, "Cancelled request gives zero paws");
        pointer.Valid = true;
        pointer.Position = new Vector2(.95f, .1f);

        yield return RecordGreeting(paw, rest.Selector, pointer);
        Check(rewards.Model.Total == 4 && view.DisplayedPaws == 4 && pose.IsIdle, "Four paws arrive and Shibi returns to Idle");
        Check(!paw.TryRequest() && !rest.TryRequestRest(), "Both activities respect the shared seven-second interval");
        yield return Until(paw.TryRequest, "A repeat can start after the interval");
        yield return Until(() => paw.Available && rest.Selector.IsArmed, "Repeat halo is ready");
        pointer.Position = ScreenPoint(paw);
        yield return Until(() => rewards.Model.Total == 5, "Repeat grants one paw");
        yield return Until(() => !paw.IsActive, "Repeat returns to Idle");
        yield return Until(rest.TryRequestRest, "Rest can start after Give Paw cooldown");
        pointer.Position = new Vector2(.95f, .1f);
        yield return Until(() => rest.Selector.IsArmed, "Rest selector restored");
        pointer.Position = ScreenPoint(FindAnyObjectByType<RestInteractionTarget>());
        yield return Until(() => pose.IsResting && rewards.Model.Total == 9, "Original rest pose and first reward");
        yield return Until(() => pose.IsIdle && rest.State == RestActivityState.Awake, "Natural wake finishes in Idle");
        Check(view.EmittedSleepLetters == 8 && rewards.Model.Total == 9 && rewards.Model.Level == 0,
            "Eight sleep signals, no duplicate rewards, level gate maintained");
        router.SetSource(null);
    }

    private static IEnumerator RecordGreeting(GivePawActivity paw, DwellSelector selector, Pointer pointer)
    {
        Check(paw.TryRequest(), "Give Paw can restart after a cancellation");
        int width = Screen.width, height = Screen.height;
        int requestFrame = -1;
        Texture2D requestImage = null, dwellImage = null, contactImage = null;
        float previousDelta = Time.captureDeltaTime;
        Time.captureDeltaTime = 1f / 30;
        try
        {
            using var encoder = new MediaEncoder(Output + "/GivePaw.mp4", new VideoTrackAttributes
            {
                frameRate = new MediaRational(30), width = (uint)width, height = (uint)height, includeAlpha = false
            });
            for (int i = 0; i < 255; i++)
            {
                yield return new WaitForEndOfFrame();
                var frame = ScreenCapture.CaptureScreenshotAsTexture();
                try
                {
                    if (!encoder.AddFrame(frame)) throw new InvalidOperationException("Video encoder rejected frame.");
                    if (paw.Available && selector.IsArmed && requestFrame < 0)
                    {
                        requestFrame = i;
                        requestImage = frame;
                    }
                    if (requestFrame >= 0 && i >= requestFrame + 22 && paw.Available)
                        pointer.Position = selector.IsArmed ? ScreenPoint(paw) : new Vector2(.95f, .1f);
                    if (dwellImage == null && selector.Progress > .45f) dwellImage = frame;
                    if (dwellImage != null && contactImage == null && paw.IsActive && !paw.Available && !selector.IsSelecting)
                        contactImage = frame;
                }
                finally { if (frame != requestImage && frame != dwellImage && frame != contactImage) Destroy(frame); }
                if (requestFrame >= 0 && !paw.IsActive && i > requestFrame + 175) break;
            }
        }
        finally { Time.captureDeltaTime = previousDelta; }
        foreach (var item in new[] { (requestImage, "Request"), (dwellImage, "Dwell"), (contactImage, "Contact") })
        {
            if (item.Item1 == null) continue;
            Save(item.Item1, item.Item2);
            Destroy(item.Item1);
        }
        Check(requestImage != null && dwellImage != null && contactImage != null, "Game View recording and three screenshots captured");
        pointer.Position = new Vector2(.95f, .1f);
    }

    private static void Save(Texture2D image, string name) =>
        File.WriteAllBytes(Output + "/" + name + ".png", image.EncodeToPNG());
}
