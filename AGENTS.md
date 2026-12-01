# AGENTS.md — Pediatric BCI Interface / Petble

## Research purpose
Research title: **Interface Cérebro-Máquina para Neuro-Habilitação de Membros Superiores em Crianças com Paralisia Cerebral**.

Petble is a playful 3D research interface, not a conventional pet simulator. The project proposes natural, accessible and eventually coadaptive brain-computer interaction (BCI/ICC) for upper-limb neuro-habilitation. A child-friendly virtual agent presents visual/auditory stimuli, computer vision measures motor interactions, and future EEG integration supports investigation of individualized sensorimotor cortical patterns. Reducing continuous verbal prompting does not remove human supervision. Neuroplasticity, clinical efficacy and semi-supervised/coadaptive learning are research goals, not established outcomes.

Use Brazilian Portuguese for user-facing communication and research documentation; English for code, identifiers, filenames and commits.

## Provisional target population
- Children aged 2–5 years with unilateral spastic cerebral palsy (hemiparesis), levels II–III of Mini-MACS/MACS according to age and clinician assessment.
- GMFCS and communication characteristics may be recorded for characterization. MACS measures habitual manual ability, not global severity or isolated arm range.
- Accommodate verbal/nonverbal communication, different cognitive and motor abilities, and independent limb calibration. Do not assume bilateral symmetry or fine finger dexterity.
- This is a working design scope, subject to supervisor, clinical and ethics review; formal eligibility and intervention parameters remain open.

## Shibi and gameplay — current MVP direction (2026-12-01)
Shibi is a friendly, cheerful and patient Shiba Inu, not a rigid instructor. In guided interaction he proactively presents one simulated need at a time. The child may respond or spontaneously choose any available activity in free play, including repeating completed activities. A supervised experimental mode may constrain task order and stimuli separately; it must not remove the ability to refuse, request help/repetition, pause or stop. No suffering, decay bars, guilt or penalties for non-response.

### Communication, scene and menu
- A large pictorial thought bubble above Shibi is the primary request cue. Use matching recognizable pictograms, optional brief Portuguese narration, no required literacy/speech or flashing. The bubble is a cue, not the primary selection target.
- Hybrid layout: keep the ball as a visible physical object in the room. Rest may be triggered through a bed/appropriate icon; use a small pictorial menu for social actions (petting, give paw) and optionally music if the instrument is not readily accessible. Avoid a large permanent menu. Exact layout, icon art and menu size need visual approval.
- Pending activities have a discreet non-flashing golden exclamation marker on their object or corresponding menu option. Remove it after first completion, without disabling the activity. Avoid competing cues; prioritize the active task.
- A guided request can highlight the matching menu icon or scene object. For petting/give paw, selecting the menu option activates the contextual target; do not award a task completion simply for opening the action. All selections must be accessible without clicking, dragging or finger gestures. For technical tests mouse simulates wrist coordinates.
- After a completed interaction, feedback/reaction and reward animation finish, then allow at least 7 seconds of free play (configurable). Shibi may look toward the camera with his existing friendly appearance; do not invent a smile animation or modify the rig. If a child initiates a task, defer the next request until it finishes and restart the interval. After the interval, choose one suitable request, prioritizing incomplete missions with configurable randomization. Do not stack requests or interrupt a task. If a spontaneous action differs from a pending request, allow it; suspend/clear or defer the old cue and log the distinction. No-response requests wait without pressure; permit help/skip/pause/stop. Exact scheduling and random weights are adjustable design defaults.

### Shared pointer and contextual assistance
- Keep one shared logical pointer position driven initially by existing mouse input and later by the calibrated wrist tracked by Python/MediaPipe. Preserve anatomical laterality and the existing normalized coordinate contract. A wrist position controls an icon, not inferred finger pose or palm orientation.
- Preferred visual direction: a small, clearly visible stylized paw cursor in normal navigation (not a permanent realistic human hand). While selectable actions are available, maintain perceptible position feedback, including during inactivity; hide on invalid tracking or when interaction is disabled. Optional hide/dim during noninteractive feedback or supervised rest, with predictable reappearance. Validate size/contrast and avoid confusion with reward paw tokens.
- Contextual targets use a clear stable circle or highlight with dwell progress. A cartoon glove/mitten or receptive palm may appear only during the matching social action or automated feedback; final art is not fixed. Do not constantly change the pointer's identity between activities. Any demonstration pointer must be distinguishable from the child-controlled pointer. Never silently move the logical pointer to complete a task.
- Reuse IInteractionPointerSource, PointerSample, DwellSelector and DwellProgressView from the ball branch, extracting/generalizing narrowly where necessary. A single active selector/task owns input; prevent simultaneous or duplicate selections, require exit/reentry/rearm, handle stale/invalid samples, loss of focus, pauses and cancellations. Dwell duration (initial technical example 1 s), hit area, sensitivity, assistance and target positions remain configurable. No required finger gestures or fixed physical reach. Separate automatically animated feedback from measured movement.

### Five MVP activities
These are the five intended mission categories, all repeatable and available through accessible free interaction; the exact graphics and timing are subject to visual testing.

1. Petting (Carinho): Shibi shows a recognizable heart/petting pictogram; child selects corresponding menu option (or an accessible direct shortcut if enabled). Present a stable configurable circle near the head/dorsum. Child moves the paw cursor into the area and completes dwell. Provide immediate gentle feedback (e.g. hearts, a brief stylized hand/glove stroke if visually approved) and a friendly reaction. Use existing TailWag, LookAround or their compatible combination, randomizing among valid options without abrupt interruption; avoid consecutive identical reactions where possible. No requirement to stroke repeatedly in the first version. Optional later actual side-to-side movement should be a separate configurable mode with distinct logging.
2. Give paw (Toca aqui, Shibi): thought bubble with hand plus small heart. Menu action activates a stable accessible target near/below the intended final position of the raised paw. Child brings cursor to target and completes dwell. Trigger GivePaw once only when compatible with Animator state; a stylized palm-up hand/mitten may be shown beneath the paw during the gesture, aligned to the actual rig and safe from clipping. Hold/contact is visual feedback, not a measured child movement. Do not make the child chase an animated paw or assume finger tracking. Actual clip timing and visual alignment must be verified.
3. Ball play: retain the existing ball prefab, pointer input, dwell and event logging. Replace the current GivePaw reaction with an honest playful response (e.g. Roll or TailWag, visually reviewed). Do not imply that Shibi fetched/held/carried the ball with a paw or walked if clips do not exist. Existing implementation is a technical single-trial baseline, not a completed MVP activity flow.
4. Rest: child responds to rest pictogram or selects accessible bed/rest action. Use existing RestMode and natural entry/exit clips. Shibi may lie on side or belly; after a configurable short interval return naturally to seated Idle. If child initiates ball or another incompatible action while resting, begin the exit transition promptly and execute the requested action once ready, without abrupt pose jumps. No separate mandatory wake button. No forced interruption or punishment. Rest is a game interaction, distinct from a participant-requested session pause.
5. Music: thought bubble with note; small accessible virtual instrument (e.g. xylophone) or menu entry. Large keys/targets produce distinct pleasant notes via intentional accessible selection, no rigid tempo. Shibi reacts with available head/tail motion. Initial proposal: complete after three valid note selections (configurable), then allow repetitions/free play without awarding repeatedly for holding one target. Do not require a memorized sequence in the baseline. Music remains a required mission category for the recreational MVP, with researcher adaptation/waiver where necessary.

### Rewards and progression
- Only two recreational levels in the MVP: 0 and 1. First valid completion of each of the five categories awards 4 paw tokens; later valid repetitions award 1. Completion with assistance has the same reward. No automatic rewards for hover, menu entry, cancelled attempts or automated animation alone. Use unique attempt IDs and idempotent reward handling; require an intentional new interaction/rearm.
- Level 1 requires at least 25 accumulated tokens and completion of each of the five categories (20 tokens from first completions, five more from repetitions in the default case). A supervisor can adapt or waive inaccessible requirements; document exceptions, do not falsely record a clinical success. Keep rewards attainable without forcing inaccessible tasks. No order restriction, no loss of earned tokens. Allow continued play after level 1. Do not add a full shop or higher levels now.
- UI: simple rounded progress bar with a paw emblem and level number, inspired by the user's reference. On completion, the awarded paw tokens appear near the interaction/Shibi and animate gently toward the progress indicator, increasing it by the actual award exactly once. Avoid confusing cursor vs reward. Use optional short pleasant sound and friendly animation. If tokens reach 25 before all missions are complete, keep pending mission cues visible and do not imply level 1 is already unlocked. Exact visual treatment and token count beyond 25 remain configurable.
- Level 1 reward: a wearable accessory for Shibi (bandana suggested; final artwork pending). A new human friend/cousin character, cooperative play, social turn-taking and further levels are future expansion only; potentially a later unlock ("Oba! Uma nova amiga chegou!"). Do not implement that character, store or economy now.
- Recreational progression is independent of motor ability, clinical classification, scientific metrics and difficulty level. No penalties, rankings, monetization or speed-based score. Attempts receive encouraging feedback without requiring a token award. Log guided vs spontaneous interaction, category, initial vs repeat completion, assistance, stimulus/reaction onset, random choice/seed when applicable and rewards separately. Experimental mode may control or disable random behavior and music for EEG comparability.

### Future guided-play expansion
Feeding/counting, hydration, toy search/spatial language, daily care, emotion recognition, more music patterns, human friend/caregiver cooperation are future ideas, not MVP requirements. Communication uses pictograms, choices and optional narration inspired by AAC/CAA, not a validated AAC treatment. Do not claim social or clinical benefits without evidence.

### Independent adaptations
- Motor: individual comfortable workspace, gain/sensitivity, target size, distance, position, smoothing, dwell and response window.
- Educational: number of alternatives, concept complexity, memory and sequencing.
- Communication: pictograms, brief instructions, repetition, demonstrations and visual/audio cues.
Start with transparent configurable rules and approved bounds before ML. Example assistance: request → static highlight → directional cue → demonstration → easier target. Log configuration and changes with reason/time; allow supervisor override. Preserve comparable experimental conditions when required. Do not automatically change all dimensions at once or infer cognitive deficits from unsuccessful movement.

Music should be gentle, optional and independently adjustable from narration/effects. Log stimulus onsets and control auditory/visual conditions for EEG. Always support pause/stop.

## Current repository and proposed architecture
Two repositories: moon-byme/pediatric-bci-interface contains the Python research prototype; moon-byme/Petble is the separate private Unity 6000.6.3f1 URP game. As inspected on 2026-12-01, Petble main includes animation and thought-bubble work; feature/ball-interaction contains the documented ball interaction, input abstraction and event log. Read Docs/ShibiAnimations.md, Docs/ShibiCommunication.md and Docs/BallInteraction.md (on the ball branch) and corresponding validation reports. The existing ball response uses GivePaw; this is intentionally superseded by the MVP direction above. Animator parameters: RestMode (0/1/2), Roll, GivePaw, LookAround, TailWag; actions must respect Idle and existing transitions. Inspect latest local branch, assets and uncommitted edits before changes.

Existing files (verify code and runtime before relying on behavior):
- main.py, interaction_test.py: entry point and interaction prototype.
- pose_tracking.py, calibration.py: tracking and calibration.
- trajectory.py, motor_metrics.py: trajectories and motion metrics.
- data_logger.py, analyze_session.py: logging and session analysis.
- models/, agents/, data/: supporting directories.
- camera.py and game.py were empty at inspection.

Preserve the working MediaPipe Pose Landmarker/OpenCV prototype. Track shoulders, elbows and wrists. Keep anatomical left/right correct: process unmirrored camera frames and explicitly mirror presentation/interaction coordinates only. Calibrate each arm independently, use comfortable interaction workspace (not clinical ROM), smooth interaction coordinates, handle low confidence, occlusion and stale/missing samples safely. Hand/finger tracking is deferred.

Target architecture (not yet implemented end-to-end):
- Python: camera, pose inference, calibration, coordinate mapping, tracking validity, trajectories and metrics.
- Unity/C#: Shibi, scene, task states, accessible pointer/targets, assistance, feedback, rewards and supervisor controls.
- Local versioned transport contract: protocol TBD; define normalized coordinates, origin/range, active arm, timestamp and validity. Separate raw measurements from smoothed/gain-adjusted cursor data.
- Input abstraction: mouse and camera feed identical task logic.
- Logging: stable trial/session IDs, documented synchronized time bases, event markers and settings snapshots. Preserve existing formats unless migration is agreed.
- Future EEG acquisition and processing: separate layer, synchronized behavioral markers. Mouse/webcam-only prototype is not yet an EEG-driven BCI.

Maintain a synchronized AGENTS.md in both repositories; the local Unity copy belongs beside Assets, Packages and ProjectSettings. Do not overwrite local changes or merge branches blindly; synchronize this design documentation while preserving the active implementation branch. Decide repository layout deliberately before combining projects. Do not commit Unity generated Library, Temp, Logs, Obj or builds; review asset licensing and storage first.

## Research data and safeguards
Candidate records: anonymized session/trial identifiers, arm, calibration/configuration, tracking quality, raw/mapped coordinates, target, instruction/stimulus onsets, movement onset/offset, response time, movement duration, trajectory length, amplitude, velocity, movement regularity, dwell, success, assistance, pauses and adaptations. Document units, coordinate frames and thresholds. Distinguish refusal, timeout, tracking loss, assisted and unassisted completion. Missing is not zero. Cursor speed is not physical arm velocity. Trunk compensation is exploratory and requires suitable tracking/validation.

Webcam estimates require validation before clinical interpretation. Never classify MACS/Mini-MACS/GMFCS automatically, diagnose or infer comprehension, fatigue or neural reorganization from isolated measurements. Keep game score independent from research outcomes.

Future EEG: explore mu/beta ERD/ERS relative to a defined baseline, synchronize behavioral/stimulus events and document artifacts/confounds. Typically developing children's cortical patterns are a research reference, not a normalization target. Semi-supervised/coadaptive modeling is a later exploratory stage with validation and researcher oversight.

Research prototype only; no validated therapy or medical device claims. Obtain ethics approval, guardian consent, age-appropriate assent where applicable, and qualified clinical supervision before involving children. Respect withdrawal, comfort and data minimization. The Python repository is public and Petble is private; in neither repository commit identifiable participant information, webcam recordings, EEG recordings, consent documents or secrets. Use synthetic test data and review data handling before real collection.

## Incremental plan — current priorities
1. Established technical baseline: Unity/CLI connection, versioning, 13 Shibi clips and Animator, thought bubbles, and one ball interaction with modular input/dwell/logging. Verify branch and latest local changes before editing; do not treat Editor testing as clinical validation or a player build.
2. Next recommended task: implement Petting (Carinho) as the smallest new meaningful vertical slice. Reuse pointer/dwell, add a minimal contextual menu entry, heart pictogram, head target, visible paw pointer and valid friendly reaction. Keep reward/progression hooks separate; do not implement all activities at once. Rest is mechanically simpler but petting establishes reusable interaction UI.
3. Add rest and give-paw, refine ball response; implement music with accessible note targets. Build a small shared activity coordinator to support guided/free play without multiple simultaneous selectors and to enforce the seven-second interval.
4. Add five mission markers, first/repeat rewards, level progress and wearable level-1 reward. Test duplicates, repeat/free interactions, paused/resting states, accessibility overrides and progression.
5. Implement independent motor/educational/communication settings and rule-based assistance.
6. Integrate Python via agreed local protocol; validate coordinate mapping, laterality, tracking loss, workspace reachability and latency. Consolidate session logs and test analysis.
7. Define EEG protocol/synchronization and investigate coadaptation only after prerequisites and approval. Human friend, more activities, store and higher levels are later optional expansion.

## Agent workflow
- Inspect current branch and existing code before edits. Use Unity and Unity Essentials plugins if available; verify their capabilities rather than assuming direct editor access.
- Make small reviewable changes; preserve working tracking, calibration, materials, geometry, rig, animations and transforms unless changes are explicitly requested and justified.
- Preserve Unity .meta files and GUIDs; use supported editor workflows for scenes/prefabs.
- Use English identifiers, modular code, explicit states, configurable parameters, documented contracts. Avoid unnecessary dependencies, additional motion sensors, mandatory fine-hand gestures and large refactors.
- Test normal path, tracking loss, wrong target, repeat selection, no response, assisted completion, pause/reset/stop, missing asset and input substitution. Report actual tests and anything not run.
- Report changed files, assumptions, limitations and next steps. Do not claim proposed or untested functionality is implemented. Ask before changing clinical scope or collecting real participant data.
