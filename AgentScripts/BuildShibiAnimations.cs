using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Security.Cryptography;
using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using Newtonsoft.Json;

public static class BuildShibiAnimations
{
    public const string SourcePath = "Assets/Molder/Dog/baby.glb";
    public const string Root = "Assets/Animations/Shibi";
    public const string ControllerPath = Root + "/Shibi.controller";
    const string ExpectedHash = "c1217ae166550540b30641424d1f834b4461e5d1c1e0ed27407c65a92183b3eb";
    const float Rate = 24f;
    const int ClosureFrames = 6;

    public class ClipSpec
    {
        public string name;
        public int startFrame, endFrame;
        public bool loop, tailOnly;
        public float startSeconds => startFrame / Rate;
        public float endSeconds => endFrame / Rate;
        public ClipSpec(string n, int a, int b, bool repeat = false, bool tail = false)
        { name = n; startFrame = a; endFrame = b; loop = repeat; tailOnly = tail; }
    }
    public static readonly ClipSpec[] Specs = {
        new ClipSpec("Idle", 812, 846, true),
        new ClipSpec("RestSideEnter", 35, 70),
        new ClipSpec("RestSide", 106, 132, true),
        new ClipSpec("RestSideExit", 135, 178),
        new ClipSpec("RestBellyEnter", 203, 216),
        new ClipSpec("RestBelly", 273, 309, true),
        new ClipSpec("RestBellyExit", 402, 428),
        new ClipSpec("Roll", 216, 260),
        new ClipSpec("GivePawEnter", 428, 439),
        new ClipSpec("GivePawHold", 439, 513),
        new ClipSpec("GivePawExit", 513, 534),
        new ClipSpec("LookAround", 607, 784),
        new ClipSpec("TailWag", 812, 846, true, true)
    };

    public static AnimationClip Source() => AssetDatabase.LoadAllAssetsAtPath(SourcePath).OfType<AnimationClip>().Single();
    public static string Hash(string path)
    {
        using (var sha = SHA256.Create())
            return BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(path))).Replace("-", "").ToLowerInvariant();
    }
    public static bool IsTail(string path)
    {
        var parts = path.Split('/');
        return parts.Any(p => p.StartsWith("tail_", StringComparison.Ordinal));
    }

    public static string Build()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Build requires Edit Mode.");
        if (Hash(SourcePath) != ExpectedHash) throw new InvalidOperationException("Source GLB differs from reviewed baseline.");
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.path != "Assets/Scenes/SampleScene.unity" || scene.isDirty)
            throw new InvalidOperationException("Expected the saved, clean SampleScene.");
        var target = scene.GetRootGameObjects().Single(g => g.name == "baby");
        var animator = target.GetComponent<Animator>();
        var before = PoseSignature(target);
        var room = scene.GetRootGameObjects().Single(g => g.name == "room_clean");
        var roomBefore = PoseSignature(room);
        var originalSource = Source();

        Folder("Assets/Animations");
        Folder(Root);
        Folder(Root + "/Clips");
        var created = new Dictionary<string, AnimationClip>();
        foreach (var spec in Specs)
            created.Add(spec.name, Extract(originalSource, spec));

        var controller = MakeController(created);
        Undo.RecordObject(animator, "Assign Shibi animation controller");
        animator.runtimeAnimatorController = controller;
        // Root translation belongs to the existing scene. COG animation stays inside the skeleton.
        animator.applyRootMotion = false;
        PrefabUtility.RecordPrefabInstancePropertyModifications(animator);
        EditorUtility.SetDirty(animator);
        if (before != PoseSignature(target) || roomBefore != PoseSignature(room))
            throw new InvalidOperationException("A model transform changed during authoring.");
        EditorSceneManager.MarkSceneDirty(scene);
        AssetDatabase.SaveAssets();
        if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save the controller assignment.");
        if (Hash(SourcePath) != ExpectedHash) throw new InvalidOperationException("Source GLB changed.");
        Directory.CreateDirectory("Artifacts/Shibi");
        var json = JsonConvert.SerializeObject(new {
            source = SourcePath, sourceSha256 = ExpectedHash, sourceFrameRate = Rate,
            importedFrameRate = originalSource.frameRate, loopClosureFrames = ClosureFrames,
            controller = ControllerPath, clips = Specs, transformsPreserved = true
        }, Formatting.Indented);
        File.WriteAllText("Artifacts/Shibi/build.json", json);
        return json;
    }

    static void Folder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        var parent = path.Substring(0, path.LastIndexOf('/'));
        AssetDatabase.CreateFolder(parent, path.Substring(path.LastIndexOf('/') + 1));
    }

    static AnimationClip Extract(AnimationClip source, ClipSpec spec)
    {
        var generated = new AnimationClip { name = spec.name, frameRate = Rate, legacy = false };
        var bindings = AnimationUtility.GetCurveBindings(source).Where(b => !spec.tailOnly || IsTail(b.path)).ToArray();
        var curves = bindings.Select(b => Slice(AnimationUtility.GetEditorCurve(source, b), spec)).ToArray();
        AnimationUtility.SetEditorCurves(generated, bindings, curves);
        var settings = AnimationUtility.GetAnimationClipSettings(source);
        settings.startTime = 0;
        settings.stopTime = (spec.endFrame - spec.startFrame) / Rate;
        settings.loopTime = spec.loop;
        settings.loopBlend = false;
        settings.hasAdditiveReferencePose = false;
        AnimationUtility.SetAnimationClipSettings(generated, settings);
        generated.wrapMode = spec.loop ? WrapMode.Loop : WrapMode.ClampForever;
        var path = Root + "/Clips/" + spec.name + ".anim";
        var existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (existing == null)
        {
            AssetDatabase.CreateAsset(generated, path);
            return generated;
        }
        // Rebuilding derived assets preserves their .meta GUIDs.
        EditorUtility.CopySerialized(generated, existing);
        UnityEngine.Object.DestroyImmediate(generated);
        EditorUtility.SetDirty(existing);
        return existing;
    }

    static AnimationCurve Slice(AnimationCurve source, ClipSpec spec)
    {
        float start = spec.startSeconds, end = spec.endSeconds, length = end - start;
        float closure = ClosureFrames / Rate;
        const float tolerance = .00001f;
        var times = new SortedSet<float> { 0, length };
        var originals = new Dictionary<float, Keyframe>();
        foreach (var key in source.keys)
        {
            if (key.time < start - tolerance || key.time > end + tolerance) continue;
            float local = Mathf.Abs(key.time-start)<tolerance ? 0 :
                Mathf.Abs(key.time-end)<tolerance ? length : key.time-start;
            times.Add(local); originals[local] = key;
        }
        if (spec.loop)
        {
            for (int i=0;i<=ClosureFrames;i++)
            {
                float candidate = Mathf.Max(0,length-closure+i/Rate);
                // Imported absolute times lose a few ULPs when rebased. Never create near-duplicate keys.
                if (!times.Any(t=>Mathf.Abs(t-candidate)<tolerance)) times.Add(candidate);
            }
        }
        float delta = source.Evaluate(start) - source.Evaluate(end);
        float Value(float local)
        {
            float value = source.Evaluate(start + local);
            if (!spec.loop || local <= length - closure) return value;
            float u = Mathf.Clamp01((local - (length - closure)) / closure);
            return value + delta * (u * u * (3 - 2 * u));
        }
        var keys = new List<Keyframe>();
        foreach (var time in times)
        {
            // Keep both original tangents at the start of the closure, so the preceding segment stays exact.
            bool corrected = spec.loop && time > length-closure+tolerance && Mathf.Abs(delta)>.0000001f;
            if (!corrected && originals.TryGetValue(time,out var original))
            {
                original.time=time;keys.Add(original);
            }
            else
            {
                const float epsilon=.0001f;
                float a=Mathf.Max(0,time-epsilon),b=Mathf.Min(length,time+epsilon);
                float value=Value(time);
                float incoming=time>a?(value-Value(a))/(time-a):b>time?(Value(b)-value)/(b-time):0;
                float outgoing=b>time?(Value(b)-value)/(b-time):incoming;
                keys.Add(new Keyframe(time,value,incoming,outgoing));
            }
        }
        if(spec.loop)
        {
            var first=keys[0];var last=keys[keys.Count-1];
            last.value=first.value;last.inTangent=first.outTangent;last.outTangent=first.outTangent;
            keys[keys.Count-1]=last;
        }
        return new AnimationCurve(keys.ToArray()){preWrapMode=WrapMode.ClampForever,postWrapMode=WrapMode.ClampForever};
    }

    static AnimatorController MakeController(Dictionary<string, AnimationClip> clips)
    {
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (controller == null)
            controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        // The API creates a default layer too. Replace it on first creation as well as on rebuild.
        controller.layers = Array.Empty<AnimatorControllerLayer>();
        controller.parameters = Array.Empty<AnimatorControllerParameter>();
        foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(ControllerPath))
            if (asset != null && asset != controller) UnityEngine.Object.DestroyImmediate(asset, true);
        var machine = new AnimatorStateMachine { name = "Base Layer" };
        AssetDatabase.AddObjectToAsset(machine, controller);
        controller.AddLayer(new AnimatorControllerLayer { name = "Base Layer", defaultWeight = 1, stateMachine = machine });
        controller.AddParameter("RestMode", AnimatorControllerParameterType.Int);
        foreach (var trigger in new [] { "Roll", "GivePaw", "LookAround" })
            controller.AddParameter(trigger, AnimatorControllerParameterType.Trigger);
        controller.AddParameter("TailWag", AnimatorControllerParameterType.Bool);

        AnimatorState State(AnimatorStateMachine parent, string name, string motion, float x, float y)
        {
            var state = parent.AddState(name, new Vector3(x,y));
            state.motion = motion == null ? null : clips[motion];
            state.writeDefaultValues = false;
            return state;
        }
        AnimatorStateTransition Link(AnimatorState a, AnimatorState b, bool end, float duration = .08f)
        {
            var link = a.AddTransition(b);
            link.hasExitTime = end; link.exitTime = 1;
            link.hasFixedDuration = true; link.duration = duration;
            link.interruptionSource = TransitionInterruptionSource.None;
            return link;
        }
        var idle = State(machine, "Idle", "Idle", 280,0);
        machine.defaultState = idle;
        AnimatorStateMachine Sub(string name, float y)
        {
            return machine.AddStateMachine(name, new Vector3(560,y));
        }
        void Rest(string label, int mode, float y)
        {
            var sm = Sub(label,y);
            var enter = State(sm,"Enter",label+"Enter",240,0);
            var rest = State(sm,"Rest",label,480,0);
            var exit = State(sm,"Exit",label+"Exit",720,0);
            sm.defaultState = enter;
            var to = idle.AddTransition(sm); to.hasExitTime = false; to.duration = .16f; to.hasFixedDuration = true;
            to.AddCondition(AnimatorConditionMode.Equals,mode,"RestMode");
            Link(enter,rest,true);
            var wake = Link(rest,exit,false); wake.AddCondition(AnimatorConditionMode.NotEqual,mode,"RestMode");
            Link(exit,idle,true,.16f);
        }
        Rest("RestSide",1,-180);
        Rest("RestBelly",2,0);
        var rollMachine = Sub("Roll",180);
        var rollEnter = State(rollMachine,"Enter","RestBellyEnter",240,0);
        var rollAction = State(rollMachine,"Roll","Roll",480,0);
        var rollExit = State(rollMachine,"Exit","RestBellyExit",720,0);
        rollMachine.defaultState = rollEnter;
        var rollRequest = idle.AddTransition(rollMachine);
        rollRequest.hasExitTime = false; rollRequest.duration = .16f; rollRequest.hasFixedDuration = true;
        rollRequest.AddCondition(AnimatorConditionMode.If,0,"Roll");
        rollRequest.AddCondition(AnimatorConditionMode.Equals,0,"RestMode");
        Link(rollEnter,rollAction,true,0);
        Link(rollAction,rollExit,true,.12f);
        Link(rollExit,idle,true,.16f);

        var pawMachine = Sub("GivePaw",360);
        var pawEnter = State(pawMachine,"Enter","GivePawEnter",240,0);
        var pawHold = State(pawMachine,"Hold","GivePawHold",480,0);
        var pawExit = State(pawMachine,"Exit","GivePawExit",720,0);
        pawMachine.defaultState = pawEnter;
        var pawRequest = idle.AddTransition(pawMachine);
        pawRequest.hasExitTime = false; pawRequest.duration = .12f; pawRequest.hasFixedDuration = true;
        pawRequest.AddCondition(AnimatorConditionMode.If,0,"GivePaw");
        pawRequest.AddCondition(AnimatorConditionMode.Equals,0,"RestMode");
        Link(pawEnter,pawHold,true,0); Link(pawHold,pawExit,true,0); Link(pawExit,idle,true,.16f);

        var attention = State(machine,"LookAround","LookAround",280,440);
        var lookRequest = Link(idle,attention,false,.16f);
        lookRequest.AddCondition(AnimatorConditionMode.If,0,"LookAround");
        lookRequest.AddCondition(AnimatorConditionMode.Equals,0,"RestMode");
        Link(attention,idle,true,.16f);

        var tailMachine = new AnimatorStateMachine { name = "Tail" };
        AssetDatabase.AddObjectToAsset(tailMachine,controller);
        var off = State(tailMachine,"Off",null,240,0);
        var wag = State(tailMachine,"Wag","TailWag",480,0);
        tailMachine.defaultState = off;
        var on = Link(off,wag,false,.15f); on.AddCondition(AnimatorConditionMode.If,0,"TailWag");
        var stop = Link(wag,off,false,.15f); stop.AddCondition(AnimatorConditionMode.IfNot,0,"TailWag");

        var maskPath = Root+"/Tail.mask";
        var mask = AssetDatabase.LoadAssetAtPath<AvatarMask>(maskPath);
        if (mask == null) { mask = new AvatarMask { name = "Tail" }; AssetDatabase.CreateAsset(mask,maskPath); }
        var tailPaths = AnimationUtility.GetCurveBindings(clips["TailWag"]).Select(b=>b.path).Distinct().ToArray();
        mask.transformCount = tailPaths.Length;
        for (int i=0;i<tailPaths.Length;i++) { mask.SetTransformPath(i,tailPaths[i]); mask.SetTransformActive(i,true); }
        for(int i=0;i<(int)AvatarMaskBodyPart.LastBodyPart;i++) mask.SetHumanoidBodyPartActive((AvatarMaskBodyPart)i,false);
        controller.AddLayer(new AnimatorControllerLayer { name = "Tail", defaultWeight = 1,
            stateMachine = tailMachine, avatarMask = mask, blendingMode = AnimatorLayerBlendingMode.Override });
        EditorUtility.SetDirty(mask); EditorUtility.SetDirty(controller);
        return controller;
    }

    static string PoseSignature(GameObject root)
    {
        return string.Join("\n", root.GetComponentsInChildren<Transform>(true).Select(t =>
            AnimationUtility.CalculateTransformPath(t,root.transform) + "|" +
            t.localPosition.ToString("R") + "|" + t.localRotation.ToString("R") + "|" + t.localScale.ToString("R")));
    }
}

public static class ValidateShibiAnimations
{
    static string Serialize(object value) => JsonConvert.SerializeObject(value, Formatting.Indented);

    public static string Assets()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Asset checks require Edit Mode.");
        var source = BuildShibiAnimations.Source();
        var originalBindings = AnimationUtility.GetCurveBindings(source);
        var scene = EditorSceneManager.NewPreviewScene();
        var results = new List<object>();
        try
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(BuildShibiAnimations.SourcePath);
            var copy = (GameObject)PrefabUtility.InstantiatePrefab(prefab,scene);
            copy.GetComponent<Animator>().enabled = false;
            foreach(var spec in BuildShibiAnimations.Specs)
            {
                var path = BuildShibiAnimations.Root+"/Clips/"+spec.name+".anim";
                var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
                var bindings = AnimationUtility.GetCurveBindings(clip);
                int expected = originalBindings.Count(b => !spec.tailOnly || BuildShibiAnimations.IsTail(b.path));
                if(bindings.Length != expected) throw new Exception(spec.name+": missing curves.");
                float maxError = 0;
                foreach(var binding in bindings)
                {
                    if(copy.transform.Find(binding.path)==null) throw new Exception("Unresolved path: "+binding.path);
                    var original = AnimationUtility.GetEditorCurve(source,binding);
                    var derived = AnimationUtility.GetEditorCurve(clip,binding);
                    float preservedEnd = clip.length - (spec.loop ? 6/24f : 0);
                    int count = Mathf.FloorToInt(preservedEnd*96f);
                    for(int frame=0;frame<=count;frame++)
                    {
                        float time=frame/96f;
                        maxError=Mathf.Max(maxError,Mathf.Abs(original.Evaluate(spec.startSeconds+time)-derived.Evaluate(time)));
                    }
                }
                if(maxError>.003f) throw new Exception(spec.name+": extraction error "+maxError);
                float seamPosition=0,seamAngle=0;
                if(spec.loop)
                {
                    // Apply a complete pose before the partial tail clip.
                    BuildShibiAnimations.Source().SampleAnimation(copy,spec.startSeconds);
                    clip.SampleAnimation(copy,0);
                    var nodes=copy.GetComponentsInChildren<Transform>();
                    var positions=nodes.Select(n=>n.localPosition).ToArray();
                    var rotations=nodes.Select(n=>n.localRotation).ToArray();
                    clip.SampleAnimation(copy,clip.length);
                    for(int i=0;i<nodes.Length;i++)
                    {
                        seamPosition=Mathf.Max(seamPosition,Vector3.Distance(positions[i],nodes[i].localPosition));
                        seamAngle=Mathf.Max(seamAngle,Quaternion.Angle(rotations[i],nodes[i].localRotation));
                    }
                    if(seamPosition>.0001f || seamAngle>.12f) throw new Exception(spec.name+": open loop seam.");
                }
                if(clip.legacy || clip.isHumanMotion) throw new Exception("Unexpected rig conversion.");
                if(AnimationUtility.GetAnimationEvents(clip).Length!=0) throw new Exception("Unexpected animation event.");
                results.Add(new { clip=spec.name, curves=bindings.Length, frames=spec.endFrame-spec.startFrame,
                    length=clip.length, loop=clip.isLooping, sourceErrorOutsideClosure=maxError,
                    seamLocalPositionError=seamPosition,seamLocalAngleError=seamAngle });
            }
        }
        finally { EditorSceneManager.ClosePreviewScene(scene); }
        var controller=AssetDatabase.LoadAssetAtPath<AnimatorController>(BuildShibiAnimations.ControllerPath);
        if(controller.layers.Length!=2 || controller.layers[0].stateMachine.defaultState.name!="Idle")
            throw new Exception("Controller default/layers invalid.");
        if(controller.layers[1].avatarMask.transformCount!=7) throw new Exception("Tail mask scope invalid.");
        var report=new { passed=true, checks="curve paths, subframe extraction, loops, rig type, events, controller, tail mask",
            clips=results, parameters=controller.parameters.Select(p=>new {p.name,type=p.type.ToString()}).ToArray() };
        var json=Serialize(report);
        File.WriteAllText("Artifacts/Shibi/asset-validation.json",json);
        return json;
    }

    public static string Previews()
    {
        var paths = new List<string>();
        foreach (var spec in BuildShibiAnimations.Specs) paths.Add(RenderPreview(spec.name));
        return Serialize(new { previews = paths });
    }

    public static string RenderPreview(string name)
    {
        if(EditorApplication.isPlaying) throw new InvalidOperationException("Render preview outside Play Mode.");
        var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(BuildShibiAnimations.Root+"/Clips/"+name+".anim");
        if(clip==null) throw new ArgumentException("Unknown clip.");
        var scene=EditorSceneManager.NewPreviewScene();
        var preview=new PreviewRenderUtility();
        Mesh baked=null;
        try
        {
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(BuildShibiAnimations.SourcePath);
            var copy=(GameObject)PrefabUtility.InstantiatePrefab(prefab,scene);
            copy.GetComponent<Animator>().enabled=false;
            preview.AddSingleGO(copy);
            var mesh=copy.GetComponentInChildren<SkinnedMeshRenderer>();
            BuildShibiAnimations.Source().SampleAnimation(copy,0);
            var bounds=mesh.bounds;
            // A SkinnedMeshRenderer can reuse the first skinning result for multiple renders in one Editor frame.
            // Bake only this isolated preview copy so every captured time displays its current bones.
            baked=new Mesh { name="ShibiPreviewBake", hideFlags=HideFlags.HideAndDontSave };
            var visual=new GameObject("ShibiPreviewMesh");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(visual,copy.scene);
            visual.layer=mesh.gameObject.layer;
            visual.hideFlags=HideFlags.HideAndDontSave;
            visual.transform.SetParent(copy.transform,false);
            visual.AddComponent<MeshFilter>().sharedMesh=baked;
            visual.AddComponent<MeshRenderer>().sharedMaterials=mesh.sharedMaterials;
            mesh.enabled=false;
            var center=bounds.center;
            float size=Mathf.Max(bounds.size.x,bounds.size.y,bounds.size.z)*1.35f;
            preview.camera.fieldOfView=32;
            preview.camera.nearClipPlane=.01f;preview.camera.farClipPlane=100;
            preview.camera.clearFlags=CameraClearFlags.SolidColor;
            preview.camera.backgroundColor=new Color(.23f,.26f,.3f,1);
            preview.camera.transform.position=center+new Vector3(1.6f,.55f,2.2f).normalized*size*2.4f;
            preview.camera.transform.rotation=Quaternion.LookRotation(center-preview.camera.transform.position);
            preview.ambientColor=new Color(.45f,.45f,.45f,1);
            preview.lights[0].intensity=1.2f;
            preview.lights[0].transform.rotation=Quaternion.Euler(40,30,0);
            preview.lights[1].intensity=.7f;
            preview.lights[1].transform.rotation=Quaternion.Euler(20,190,0);
            var fractions=clip.isLooping?new[]{0f,.5f,.85f,.95f,1f,.05f}:new[]{0f,.2f,.4f,.6f,.8f,1f};
            var pixels=new Texture2D(320*fractions.Length,320,TextureFormat.RGB24,false);
            Directory.CreateDirectory("Artifacts/Shibi/previews");
            for(int i=0;i<fractions.Length;i++)
            {
                BuildShibiAnimations.Source().SampleAnimation(copy,33.833333f);
                clip.SampleAnimation(copy,clip.length*fractions[i]);
                mesh.enabled=true;
                mesh.BakeMesh(baked);
                baked.RecalculateBounds();
                visual.GetComponent<MeshFilter>().sharedMesh=null;
                visual.GetComponent<MeshFilter>().sharedMesh=baked;
                mesh.enabled=false;
                preview.BeginPreview(new Rect(0,0,320,320),GUIStyle.none);
                preview.Render(true);
                var texture=preview.EndPreview();
                var rt=RenderTexture.GetTemporary(320,320,0,RenderTextureFormat.ARGB32);
                var old=RenderTexture.active;
                try
                {
                    Graphics.Blit(texture,rt);
                    RenderTexture.active=rt;
                    pixels.ReadPixels(new Rect(0,0,320,320),i*320,0);
                }
                finally {RenderTexture.active=old;RenderTexture.ReleaseTemporary(rt);}
            }
            pixels.Apply();
            var path="Artifacts/Shibi/previews/"+name+".png";
            File.WriteAllBytes(path,pixels.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(pixels);
            return path;
        }
        finally {preview.Cleanup();if(baked!=null)UnityEngine.Object.DestroyImmediate(baked);EditorSceneManager.ClosePreviewScene(scene); }
    }

    public static async System.Threading.Tasks.Task<string> PlayMode()
    {
        if(!EditorApplication.isPlaying) throw new InvalidOperationException("Enter Play Mode first.");
        var target=GameObject.Find("/baby");
        var animator=target.GetComponent<Animator>();
        var room=GameObject.Find("/room_clean");
        var modelPosition=target.transform.localPosition;var modelRotation=target.transform.localRotation;var modelScale=target.transform.localScale;
        var roomPosition=room.transform.localPosition;var roomRotation=room.transform.localRotation;var roomScale=room.transform.localScale;
        var all=target.GetComponentsInChildren<Transform>();
        var left=all.Single(t=>t.name=="L_hand_jnt.108");
        var head=all.Single(t=>t.name=="head_jnt.40");
        var knownStates=new [] {"Idle","RestSide.Enter","RestSide.Rest","RestSide.Exit",
            "RestBelly.Enter","RestBelly.Rest","RestBelly.Exit","Roll.Enter","Roll.Roll","Roll.Exit",
            "GivePaw.Enter","GivePaw.Hold","GivePaw.Exit","LookAround"};
        var checks=new List<object>();
        var visited=new HashSet<string>();
        int manualSteps=0;
        float pawMin=float.MaxValue,pawMax=float.MinValue,maxHeadAngle=0;
        Quaternion initialHead=Quaternion.identity;
        bool measurePaw=false,measureHead=false;
        void Require(bool condition,string message) {if(!condition) throw new Exception(message);}
        void CheckRoots()
        {
            Require(target.transform.localPosition==modelPosition && target.transform.localRotation==modelRotation && target.transform.localScale==modelScale,"Shibi root changed.");
            Require(room.transform.localPosition==roomPosition && room.transform.localRotation==roomRotation && room.transform.localScale==roomScale,"Room root changed.");
        }
        async System.Threading.Tasks.Task Advance(float seconds)
        {
            for(int frame=0;frame<Mathf.CeilToInt(seconds*60);frame++)
            {
                animator.Update(1/60f);manualSteps++;
                var state=animator.GetCurrentAnimatorStateInfo(0);
                foreach(var path in knownStates) if(state.IsName("Base Layer."+path)) visited.Add(path);
                if(measurePaw)
                {
                    float y=target.transform.InverseTransformPoint(left.position).y;
                    pawMin=Mathf.Min(pawMin,y);pawMax=Mathf.Max(pawMax,y);
                }
                if(measureHead) maxHeadAngle=Mathf.Max(maxHeadAngle,Quaternion.Angle(initialHead,head.localRotation));
                CheckRoots();
                if(frame%30==0) await System.Threading.Tasks.Task.Yield();
            }
        }
        void Reset()
        {
            animator.speed=1;animator.enabled=true;
            foreach(var trigger in new[]{"Roll","GivePaw","LookAround"}) animator.ResetTrigger(trigger);
            animator.SetInteger("RestMode",0);animator.SetBool("TailWag",false);
            animator.Rebind();animator.Update(0);
            animator.Play("Base Layer.Idle",0,0);animator.Play("Tail.Off",1,0);animator.Update(0);
        }
        bool In(string path)=>animator.GetCurrentAnimatorStateInfo(0).IsName("Base Layer."+path);
        try
        {
            int frameStart=Time.frameCount;
            await System.Threading.Tasks.Task.Delay(350);
            Require(Time.frameCount>frameStart,"Player loop did not advance.");
            checks.Add(new {name="realPlayerFramesAdvancing",passed=true,start=frameStart,end=Time.frameCount});
            Reset();
            await Advance(4);
            Require(In("Idle") && animator.GetCurrentAnimatorStateInfo(0).normalizedTime>2,"Idle did not repeat.");
            checks.Add(new{name="defaultIdleRepeated",passed=true});

            animator.SetInteger("RestMode",1);await Advance(2.1f);
            Require(In("RestSide.Rest"),"Side rest did not settle.");
            await Advance(3);Require(In("RestSide.Rest"),"Side rest did not hold.");
            animator.SetInteger("RestMode",0);await Advance(2.3f);
            Require(In("Idle"),"Side rest did not return to Idle.");
            checks.Add(new{name="sideRestEnterLoopWake",passed=true});

            animator.SetInteger("RestMode",2);await Advance(1.1f);
            Require(In("RestBelly.Rest"),"Belly rest did not settle.");
            await Advance(3.5f);animator.SetInteger("RestMode",0);await Advance(1.8f);
            Require(In("Idle"),"Belly rest did not return to Idle.");
            checks.Add(new{name="bellyRestEnterLoopWake",passed=true});

            foreach(var action in new[]{"Roll","GivePaw","LookAround"})
            {
                Reset();visited.Clear();
                measurePaw=action=="GivePaw";measureHead=action=="LookAround";initialHead=head.localRotation;
                animator.SetTrigger(action);
                await Advance(action=="LookAround"?8.5f:action=="GivePaw"?5.2f:4.8f);
                Require(In("Idle"),action+" did not return to Idle.");
                var expected=action=="Roll"?new[]{"Roll.Enter","Roll.Roll","Roll.Exit"}:
                    action=="GivePaw"?new[]{"GivePaw.Enter","GivePaw.Hold","GivePaw.Exit"}:new[]{"LookAround"};
                Require(expected.All(visited.Contains),action+" skipped a required state.");
                if(measurePaw) Require(pawMax-pawMin>.2f,"Paw did not rise and lower.");
                if(measureHead) Require(maxHeadAngle>10,"Attention did not turn the head.");
                checks.Add(new{name=action,passed=true,visited=visited.OrderBy(s=>s).ToArray()});
                measurePaw=false;measureHead=false;
            }
            Reset();animator.SetTrigger("GivePaw");animator.SetTrigger("GivePaw");
            await Advance(5.2f);Require(In("Idle"),"Repeated trigger failed.");
            checks.Add(new{name="repeatedTriggerIsOneRequest",passed=true});

            Reset();animator.SetInteger("RestMode",2);
            animator.Play("Base Layer.RestBelly.Rest",0,.5f);animator.Play("Tail.Off",1,0);animator.Update(0);
            var locals=all.Select(t=>t.localRotation).ToArray();
            var positions=all.Select(t=>t.localPosition).ToArray();
            animator.Play("Tail.Wag",1,.5f);animator.Update(0);
            float otherAngle=0,tailAngle=0,otherPosition=0;
            for(int i=0;i<all.Length;i++)
            {
                bool tail=BuildShibiAnimations.IsTail(AnimationUtility.CalculateTransformPath(all[i],target.transform));
                float angle=Quaternion.Angle(locals[i],all[i].localRotation);
                if(tail) tailAngle=Mathf.Max(tailAngle,angle);
                else {otherAngle=Mathf.Max(otherAngle,angle);otherPosition=Mathf.Max(otherPosition,Vector3.Distance(positions[i],all[i].localPosition));}
            }
            Require(tailAngle>1 && otherAngle<.12f && otherPosition<.0001f,"Tail mask affected body or did not animate.");
            animator.SetBool("TailWag",true);await Advance(4);
            Require(animator.GetCurrentAnimatorStateInfo(1).IsName("Tail.Wag"),"Tail did not loop.");
            animator.SetBool("TailWag",false);await Advance(.5f);
            Require(animator.GetCurrentAnimatorStateInfo(1).IsName("Tail.Off"),"Tail did not stop.");
            checks.Add(new{name="tailIsolationRepeatAndStop",passed=true,tailAngle,otherAngle,otherPosition});

            Reset();await Advance(.2f);
            animator.speed=0;float pause=animator.GetCurrentAnimatorStateInfo(0).normalizedTime;
            await Advance(.5f);
            Require(Mathf.Abs(animator.GetCurrentAnimatorStateInfo(0).normalizedTime-pause)<.0001f,"Animator pause failed.");
            animator.speed=1;await Advance(.3f);
            Require(animator.GetCurrentAnimatorStateInfo(0).normalizedTime>pause,"Animator resume failed.");
            checks.Add(new{name="animatorPauseResume",passed=true});
            animator.enabled=false;float disabled=animator.GetCurrentAnimatorStateInfo(0).normalizedTime;
            await System.Threading.Tasks.Task.Delay(250);
            Require(Mathf.Abs(animator.GetCurrentAnimatorStateInfo(0).normalizedTime-disabled)<.0001f,"Disabled Animator advanced.");
            animator.enabled=true;await Advance(.3f);CheckRoots();
            checks.Add(new{name="disableEnableAndRootPreservation",passed=true});

            var report=new {passed=true,checks,manualAnimatorSteps=manualSteps,realFrames=Time.frameCount-frameStart,
                pawTravelInModelMeters=pawMax-pawMin,lookHeadRotationDegrees=maxHeadAngle,shibiRootPosition=modelPosition.ToString(),
                shibiRootScale=modelScale.ToString(),sourceSha256=BuildShibiAnimations.Hash(BuildShibiAnimations.SourcePath)};
            var json=Serialize(report);File.WriteAllText("Artifacts/Shibi/playmode-validation.json",json);return json;
        }
        finally {animator.speed=1;animator.enabled=true;animator.SetBool("TailWag",false);animator.SetInteger("RestMode",0);}
    }
}
