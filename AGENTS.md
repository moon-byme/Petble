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

## Shibi and gameplay
Shibi, a friendly Shiba Inu, is the proactive virtual agent. The child does not choose the main therapeutic activity. Shibi expresses a simulated need or playful intention and initiates a task selected by the system within a supervised session plan. The child responds through accessible upper-limb interaction, may choose among objects or rewards, and can request help, repetition, pause, refuse or stop. Never use simulated suffering, hunger penalties, blame or pressure to continue.

### Need presentation — approved design direction
A large pictorial thought bubble above Shibi is the primary communication mechanism, inspired by virtual pet games for preschool children. Shibi initiates the activity by showing a recognizable picture of the current need (e.g. food, bath, play/ball, sleep, water). The child identifies the pictured need and responds by selecting or interacting with the corresponding accessible object in the environment. Use clear, consistent illustrations matching the actual objects where possible; do not require reading, speech or color recognition alone. The bubble serves as a cue, not the primary selection target. Natural dog behavior (e.g. looking toward a toy, wagging its tail, play bow if available) and brief Portuguese narration may reinforce the cue, depending on the child's needs. Inspect actual animation clips first. Avoid rapid flashing. Begin with one need and one accessible object; introduce alternatives gradually and provide graded visual/audio guidance as needed. Exact timing, artwork, animation clips and cue sequence remain to be implemented and validated. Preserve the child's ability to request help, repeat, pause or stop.

### Core loop
1. Prepare a comfortable supervised interaction state.
2. Shibi expresses a need and presents a request.
3. Child attempts a motor response toward accessible targets.
4. Assess valid tracking, selection and progress; distinguish tracking loss from unsuccessful movement.
5. Offer graded assistance when needed; never infer comprehension from motor failure.
6. Provide positive feedback and optional rewards; log events.
7. Continue to the next planned task or pause/stop.

### First playable activity: fetch
Shibi wants to play and requests a ball. Begin with one ball and cause-and-effect; later introduce color, size or spatial alternatives. Start with mouse/debug input and a configurable dwell interaction; later use calibrated wrist input through the same interface. No mandatory grasp, finger gesture, drag, click or rigid timing. On selection, Shibi fetches/plays with the ball and returns or gives a verified available animation response. Inspect actual rig/clips; do not invent clips. Log request, target, response, assistance, outcome and reward. Prevent duplicate rewards. Support pause/reset/stop.

### Future guided-play activities
- Fetch: color, size, spatial concepts and turn-taking.
- Feeding: narrated counting and quantities without requiring reading/numeral knowledge.
- Find a toy: near/far, above/below and next to.
- Daily care: sequencing, routines and understanding needs.
- Emotions: recognizing behavioral cues and responding with choices.
- Music: virtual instruments, cause/effect, sound patterns and optional sequencing without rigid tempo.
- Communication: pictograms, optional narration, intentional choices and help/repeat/rest requests inspired by AAC/CAA; not a validated AAC treatment.
- Optional caregiver cooperation later. Do not claim social or clinical benefits without evidence.

### Motivation
Use visual paw tokens (patinhas), immediate friendly feedback and optional unlockable toys, accessories, decorations or treats. Keep the economy simple and visual; basic care remains available without currency. Reward intentional attempts, participation and completion with or without assistance; communicative choices may also earn rewards. Illustrative values (+1 attempt, +2 completion, +1 choice) and prices are not final. No negative points, competitive rankings, speed-based penalties, monetization or pressure. Recreational score must be separate from scientific metrics.

### Independent adaptations
- Motor: individual comfortable workspace, gain/sensitivity, target size, distance, position, smoothing, dwell and response window.
- Educational: number of alternatives, concept complexity, memory and sequencing.
- Communication: pictograms, brief instructions, repetition, demonstrations and visual/audio cues.
Start with transparent configurable rules and approved bounds before ML. Example assistance: request → static highlight → directional cue → demonstration → easier target. Log configuration and changes with reason/time; allow supervisor override. Preserve comparable experimental conditions when required. Do not automatically change all dimensions at once or infer cognitive deficits from unsuccessful movement.

Music should be gentle, optional and independently adjustable from narration/effects. Log stimulus onsets and control auditory/visual conditions for EEG. Always support pause/stop.

## Current repository and proposed architecture
On 2026-11-29 the main branch contains the Python prototype; no Unity project directory was visible at root. The separate local Petble Unity 6 URP project reportedly has a textured room and Shibi. Inspect local assets, editor version, hierarchy and actual animation clips before modifying them.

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

Copy this file into the separate Unity project root beside Assets, Packages and ProjectSettings if developing there. Decide repository layout deliberately before combining projects. Do not commit Unity generated Library, Temp, Logs, Obj or builds; review asset licensing and storage first.

## Research data and safeguards
Candidate records: anonymized session/trial identifiers, arm, calibration/configuration, tracking quality, raw/mapped coordinates, target, instruction/stimulus onsets, movement onset/offset, response time, movement duration, trajectory length, amplitude, velocity, movement regularity, dwell, success, assistance, pauses and adaptations. Document units, coordinate frames and thresholds. Distinguish refusal, timeout, tracking loss, assisted and unassisted completion. Missing is not zero. Cursor speed is not physical arm velocity. Trunk compensation is exploratory and requires suitable tracking/validation.

Webcam estimates require validation before clinical interpretation. Never classify MACS/Mini-MACS/GMFCS automatically, diagnose or infer comprehension, fatigue or neural reorganization from isolated measurements. Keep game score independent from research outcomes.

Future EEG: explore mu/beta ERD/ERS relative to a defined baseline, synchronize behavioral/stimulus events and document artifacts/confounds. Typically developing children's cortical patterns are a research reference, not a normalization target. Semi-supervised/coadaptive modeling is a later exploratory stage with validation and researcher oversight.

Research prototype only; no validated therapy or medical device claims. Obtain ethics approval, guardian consent, age-appropriate assent where applicable, and qualified clinical supervision before involving children. Respect withdrawal, comfort and data minimization. The separate Unity repository moon-byme/Petble is private because of asset redistribution restrictions. Do not make it public without reviewing those licenses. In public or private copies, never commit identifiable participant information, webcam recordings, EEG recordings, consent documents or secrets. Use synthetic test data and review data handling before real collection.

## Incremental plan
1. Verify Unity agent tools, editor access, scene, camera, lighting, URP materials, Shibi rig and clips. Preserve appearance.
2. Implement small fetch prototype: mouse, dwell, explicit states, feedback and verified animation.
3. Add proactive need cues, instructions, pause/help/stop, paw rewards and event logging.
4. Implement independent motor/educational/communication settings and rule-based assistance.
5. Integrate Python via agreed local protocol; validate coordinate mapping, laterality, tracking loss, workspace reachability and latency.
6. Consolidate trial/session logs and test analysis.
7. Expand activities, music and customization.
8. Define EEG protocol/synchronization and investigate coadaptation only after prerequisites and approval.

## Agent workflow
- Inspect current branch and existing code before edits. Use Unity and Unity Essentials plugins if available; verify their capabilities rather than assuming direct editor access.
- Make small reviewable changes; preserve working tracking, calibration, materials, geometry, rig, animations and transforms unless changes are explicitly requested and justified.
- Preserve Unity .meta files and GUIDs; use supported editor workflows for scenes/prefabs.
- Use English identifiers, modular code, explicit states, configurable parameters, documented contracts. Avoid unnecessary dependencies, additional motion sensors, mandatory fine-hand gestures and large refactors.
- Test normal path, tracking loss, wrong target, repeat selection, no response, assisted completion, pause/reset/stop, missing asset and input substitution. Report actual tests and anything not run.
- Report changed files, assumptions, limitations and next steps. Do not claim proposed or untested functionality is implemented. Ask before changing clinical scope or collecting real participant data.

## Approved rest and progression implementation direction (2026-12-01)
- Rest on the existing rug replaces the automatic ball request for now. Preserve ball files and disable its scene objects; do not develop a new ball.
- Use an existing rest animation and its natural enter/exit transitions; never move Shibi, the rug, the bed or the camera to implement this activity.
- The thought cloud shows a bed and Zzz; selection occurs on a warm soft golden rug halo with configurable dwell and a reusable paw cursor.
- Affection, GivePaw and Music menu entries are visual/technical placeholders only. They cannot complete activities or grant rewards yet.
- Approved recreational rewards: first completion of each implemented activity +4 paws; each repeat +1. Each completion has a unique receipt. No penalties or duplicated rewards.
- The initial HUD shows 0/25 paws and level 0. Level 1 requires all five mandatory activities implemented and completed at least once plus 25 paws. Repeated rest alone must never unlock it.
- The configurable provisional catalog is rest, play, affection, give-paw and music; only rest is enabled in this stage. Do not treat unimplemented activities as completed.
- Prepare an accessory unlock event at level 1; do not equip or unlock an accessory while the gate is incomplete.
- Show four separate gently floating reward paws on first completion, one on repeats, traveling to the badge with visual count increments on arrival.
- Provide at least seven free seconds between completed activities, pause/resume/cancel/repeat and natural waking for future activities. Do not impose a rigid activity order or automatic mission loop.
- Preserve the existing communication, animation and input architecture. Unity owns presentation/tasks/rewards; future Python owns tracking/calibration/motor metrics. No effective Python/EEG integration in this stage.
- These approved reward values supersede the earlier illustrative motivation values for this implementation. Ball/fetch remains a deferred activity, not the active default.
- Commit and push the feature branch and open a PR for user review; do not merge without review.
