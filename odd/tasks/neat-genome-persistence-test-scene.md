# NEAT genome persistence and test scene
Implement `.junie/plans/neat-genome-persistence-test-scene.md` on `feature/Saving-data`.
Preserve existing working-tree changes and never run Unity, Unity CLI, Editor operations, builds, or runtime tests.

## Specs

### S1 — Snapshot and structured persistence
> “Preserve existing scalar/group key-value persistence while adding structured genome save/load support.”
> “Keep the NEAT core independent of Unity.”
> “Add a Unity-independent `GenomeSnapshot` under `Assets/Code/NEAT/Genome/` to copy and reconstruct `Genome` metadata and node/connection arrays.”
> “Extend `IPermanentData` with structured save/load and named-file read contracts; implement them in `FilePermanentDataAdapter` using JSON strings in the existing versioned file envelope.”
> “Update `PlayerPrefsPermanentDataAdapter` to satisfy the new interface without changing legacy key-value behavior; make unsupported named-file access explicit.”

### S2 — Save terminal best genomes
> “Capture the best genome from the terminal generation as well as earlier generations, without changing fitness scoring or population evolution.”
> “Both training branches save their role-specific best genome once the final population has been evaluated, including a winner from the terminal generation.”
> “Add a pure-Core regression case proving terminal-generation best capture does not advance evolution.”

### S3 — Load fixed genomes and gate start
> “The test scene runs one loaded controller per vehicle and exposes Start only after both selected-file genomes pass validation.”
> “Load the constant-speed `5-input/1-output` genome and adaptive-speed `5-input/2-output` genome from that same selected file, validate both before use, and deliver each only to its matching vehicle.”
> “A failed or partial load must not publish completion or start either vehicle.”
> “Keep both coordinators idle until both loads and validations succeed. Then publish the existing `DataLoaderCompletedSimpleEventSO`; retain the existing UI visibility and `GameStartsEvent` button flow.”
> “Keep saving and loading responsibilities in separate classes. The test scene must not evolve genomes.”

### S4 — Scene alignment and context
> “Refresh persistent project context and remove or update active references to the legacy `Scene02NEATRace` name.”
> “Do not reorder `ServicesInstaller.Awake()` install calls, introduce a new EventQueue event type, replace the Service Locator/EventQueue, or change training fitness/evolution behavior.”
> “Update `ProjectSettings/EditorBuildSettings.asset` so the renamed training scene occupies its enum-aligned slot and the test scene is included at its matching slot.”
> “Update `Documentation/ProjectStatus.md`, add `Documentation/Architecture/NeatGenomePersistence.md`, and link it from `AGENTS.md`.”

### S5 — Verification and limits
> “Perform source-level checks, focused tests and asset consistency checks specified in the plan, where possible without Unity.”
> “Do not run Unity, Unity Editor operations, builds or runtime tests. I will handle Unity execution and manual validation.”
> “Report any checks that could not be performed and why. Never claim that something was tested when it was not.”

## Tasks
- T1 [S1] Add snapshots and structured persistence with Core round-trip/malformed-shape checks; route: parent inline; commit: `664bc29` (`feat(neat): add genome snapshot persistence`).
- T2 [S2] Capture and save each training branch's terminal best genome without advancing evolution; route: parent inline + shared-controller extraction; commit: `6125aee` (`feat(neat): persist terminal generation winners`).
- T3 [S3] Add validated loader and fixed inference adapters, then gate test-scene start; route: parent inline + `gentle-ai-worker` for disjoint controller extraction/test-scene YAML; commit: `2b41f28` (`feat(neat): load fixed genome controllers`).
- T4 [S4-S5] Align scenes/build settings/docs and run allowed source/asset checks; route: parent inline + `gentle-ai-worker` for disjoint documentation surfaces; commit: none (related user-provided scenes remain untracked; dependent scene/settings/docs changes are left in the working tree).

## Log

### L1 — Original request
Read and execute the implementation plan in:

`.junie/plans/neat-genome-persistence-test-scene.md`

## 1. Model selection and task allocation

Before starting implementation:

- Inspect all models available through OpenCode Go, including models other than the currently selected defaults.
- Select the models offering the best balance of implementation quality, execution speed and token consumption.
- Assign each implementation, analysis and review task to the most cost-effective model capable of handling it reliably.
- Use more capable models only for tasks where their additional reasoning or coding quality justifies the extra cost.
- Avoid unnecessary agent delegation, parallel work and redundant reviews.
- Briefly report the selected models and their assigned responsibilities before implementation.

## 2. Implementation requirements

Follow the Junie plan as the implementation specification.

- Respect the existing project architecture, coding conventions and `AGENTS.md` instructions.
- Preserve existing functionality and behavior, especially the current NEAT training pipelines.
- Keep the NEAT core independent of Unity.
- Maintain clear separation between genome saving, loading, training and inference responsibilities.
- Preserve the independence of the constant-speed and adaptive-speed populations.
- Do not introduce unnecessary abstractions, dependencies or overengineering.
- Do not silently change the approved design. If a significant technical issue makes a planned step unsuitable, explain it and choose the smallest architecture-consistent solution.
- Preserve unrelated existing working-tree changes. Do not overwrite or discard user modifications.
- Inspect the final diff for unintended changes.

## 3. Unity and verification constraints

- Do not run Unity, Unity Editor operations, builds or runtime tests. I will handle Unity execution and manual validation.
- Perform the source-level checks, focused tests and asset consistency checks specified in the plan, where possible without Unity.
- Before any Unity CLI interaction (if one becomes unavoidable), inspect its configuration and optimize output verbosity and log filtering to minimize token consumption. Do not run Unity without my authorization.
- Report any checks that could not be performed and why. Never claim that something was tested when it was not.

## 4. Completion report

At the end, provide a concise but detailed implementation report containing:

1. **Implemented changes:** summarize the main changes by phase.
2. **Time breakdown:** report elapsed time in minutes and seconds for each implementation phase, separately.
3. **Model attribution:** identify the exact model that performed each phase, including reviews and delegated tasks.
4. **Total time:** total elapsed implementation time in minutes and seconds.
5. **Verification:** list the checks performed and their results.
6. **Git:** list the commits created, if any, with their hashes and messages.
7. **Outstanding issues:** identify incomplete tasks, limitations or decisions requiring my attention.

Measure actual elapsed time for each phase. Do not estimate or invent timings. If a phase involves multiple models, report their individual contributions where measurable.

Prioritize a correct, maintainable implementation over minimizing the number of modified files, but avoid unnecessary changes and token expenditure.

### L2 — Test-scene visibility premise mismatch
The current `Scene03NEATRaceTest.unity` has no `SceneStarter` or `FeatureStarter`; its Start button is active. The existing `LoadSceneEventListener` is for asynchronous scene navigation, not readiness UI. Add a minimal `GameObjectActivationStarter` and wire it through the existing `SceneStarter`/`DataLoaderCompleted` event so loader/UI concerns remain separate; no new event type is introduced.

### L3 — T3 implementation progress
T3 completed: loader validates schema, role, shape, activation enum and gene integrity for both records before preparing/assigning either controller; it enqueues completion only after both assignments. The test scene now has two role-matched fixed adapters, one-controller coordinator populations, inactive Start, and SceneStarter wired to activate Start only after DataLoaderCompleted. Parent structural verification found 1121 unique YAML anchors, no dangling non-null component/GameObject references, both population sizes set to 1, and the expected event/adapter/button references; comparison against the training scene found only the intended test-mode deltas. Unity, compilation, builds and runtime tests remain unrun per instruction; no C# compiler is available. The configured worker's exact underlying model is not exposed to the parent.

### L4 — Existing event registration
`Scene00.unity`'s `EventsInstaller.eventsToInstall` already contains `DataLoaderCompletedSimpleEventSO` once (GUID `f90d8d443a154814850c396a951966b3`), so preserve and verify that entry instead of duplicating it. The corresponding `DataLoaderCompletedEventId` GUID is `833e98138cc540e6ad39f519ea0c235b`.

### L5 — T3 verification and timing
Parent's structural check found 1121 unique YAML anchors and no dangling non-null component/GameObject refs; test-scene adapter role, controller counts, completion-event ID, Start inactive state, and SceneStarter target all matched. Comparison to the training scene showed only the intended test-mode deltas. T3 elapsed 7m53s (12:57:24–13:05:17) and used GPT-6 Luna plus the configured `gentle-ai-worker`; the worker's exact model is not exposed in this runtime.

### L6 — T4 completion
Training scene references one shared `NeatGenomeSaver` from both independent evolutionary adapters. Build Settings indices 3 and 4 now point to the renamed training and test scenes and their GUIDs match the scene metas. Scene00 already registered the completion event once; the registered data file and test loader both select `gameInfo.txt`. Documentation and `AGENTS.md` are updated. Static source, YAML reference, build-order, event-registration, route-state and whitespace checks passed. No Unity, compiler, build, or runtime tests were run. T4 elapsed 10m09s (13:05:17–13:15:26).

### L7 — Review and verification blockers
`gentle-ai-verify` could not inspect the pinned T1 commit: scratch preparation failed twice before any probes, and the task was not retried. Native review assessment identified T1 as high risk (item 3) and due; inspect then stopped with blocker category `diagnosis-required`, actor `unknown`, code `candidate-owner-parent-chmod-ineffective`, and `lineage_created: false`. The Git common directory is on a filesystem that does not honor the required POSIX chmod; the provider says use its structured diagnostic/supported continuation to identify cause, and that no retry or authority mutation is implied. No native review ran. T1's implementation is committed but independent verification/native review remain unavailable; do not claim this high-risk unit is fully verified.

### L8 — Measured implementation time and attribution
Measured phase elapsed: T1 1m46s (12:51:48–12:53:34), T2 1m45s (12:55:15–12:57:00), T3 7m53s (12:57:24–13:05:17), T4 10m09s (13:05:17–13:15:26); total wall-clock implementation elapsed from first source write to final checks: 23m38s (12:51:48–13:15:26). Parent model was `opencode-go-console/gpt-6-luna`. Both configured agents' exact underlying model IDs were not exposed; their roles were read-only exploration (timed out), controller/test-scene implementation, documentation, and independent verification (failed before probes).
