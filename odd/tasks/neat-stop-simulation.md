# Stop NEAT training and persist latest valid genomes
Implement the user's Stop Simulation request in `Scene02NEATRaceTrainning` on the existing feature branch.
Preserve existing event types, training behavior, restart semantics, and unrelated working-tree changes.

## Specs

### S1 — Stop button event flow
> “Add a UI button named `StopSimulationButton`, following the existing `StartSimulationButton` implementation and project conventions.”
> “On click, publish the existing `GameStopsSimpleEventSO`. It is already created and registered in `EventsInstaller`; do not modify its creation or registration.”

### S2 — Stop the complete training lifecycle
> “Stop both NEAT populations from evolving or advancing generations.”
> “Stop all vehicles immediately.”
> “Prevent further fitness reporting and evaluation updates.”

### S3 — Persist latest valid state for both roles
> “`NeatGenomeServer` must subscribe to `GameStopsSimpleEventSO` and save the latest valid training data for both constant-speed and adaptive-speed models.”
> “This save must happen regardless of whether the maximum number of generations has been reached.”
> “Ensure the training state is still available when the save operation executes.”

### S4 — Preserve save/start behavior and prevent duplicates
> “Prevent duplicate saves and ensure the training state is still available when the save operation executes.”
> “Preserve the existing maximum-generation saving behavior, Start button behavior, and genome persistence format.”
> “Check whether restarting through Start after stopping is supported safely. Do not introduce restart functionality if it requires unrelated architectural changes.”

### S5 — Architecture and scope
> “Inspect the existing event flow, training lifecycle, vehicle controllers, and genome persistence implementation before making changes.”
> “Reuse existing components and abstractions. Do not introduce a parallel persistence mechanism.”
> “Keep constant-speed and adaptive-speed training independent.”
> “Follow `AGENTS.md` and existing Unity conventions. Avoid unnecessary abstractions, defensive checks, or unrelated refactoring.”
> “Wire all required Inspector references and scene changes.”
> “Do not modify unrelated scenes or assets.”

### S6 — Verification and reporting
> “Perform focused source-level and scene-asset consistency checks.”
> “Do not launch Unity, run builds, or execute Unity tests. I will handle Unity execution and testing.”
> “Report actual changes, verification results, unresolved risks, and Git commits.”
> “Include measured elapsed time in minutes and seconds per phase, model attribution where available, and total elapsed time. Do not estimate timings.”

## Tasks
- T1 [S1-S2,S4] Publish the existing stop event from a training button and stop both coordinators/vehicles without adding restart behavior; route: parent inline; commit: `15eb6ee` (`feat(neat): persist training progress on stop`).
- T2 [S3-S4] Cache each role's latest valid best snapshot and extend the existing genome persistence component to subscribe to the existing stop event, save both unsaved roles, and preserve maximum-generation saves; route: parent inline; commit: `15eb6ee` (`feat(neat): persist training progress on stop`).
- T3 [S5-S6] Wire only the training scene, add focused Core/source checks, verify references and restart semantics, and report limits; route: parent inline; commit: `aa94dad` (`feat(neat): wire StopSimulationButton`).

## Log

### L1 — Original request
Implement a Stop Simulation button in `Scene02NEATRaceTrainning`.

### Requirements

1. Add a UI button named `StopSimulationButton`, following the existing `StartSimulationButton` implementation and project conventions.
2. On click, publish the existing `GameStopsSimpleEventSO`. It is already created and registered in `EventsInstaller`; do not modify its creation or registration.
3. Ensure the event stops the entire training process:
   - Stop both NEAT populations from evolving or advancing generations.
   - Stop all vehicles immediately.
   - Prevent further fitness reporting and evaluation updates.
4. `NeatGenomeServer` must subscribe to `GameStopsSimpleEventSO` and save the latest valid training data for both constant-speed and adaptive-speed models.
5. This save must happen regardless of whether the maximum number of generations has been reached.
6. Prevent duplicate saves and ensure the training state is still available when the save operation executes.
7. Preserve the existing maximum-generation saving behavior, Start button behavior, and genome persistence format.
8. Check whether restarting through Start after stopping is supported safely. Do not introduce restart functionality if it requires unrelated architectural changes.

### Implementation constraints

- Inspect the existing event flow, training lifecycle, vehicle controllers, and genome persistence implementation before making changes.
- Reuse existing components and abstractions. Do not introduce a parallel persistence mechanism.
- Keep constant-speed and adaptive-speed training independent.
- Follow `AGENTS.md` and existing Unity conventions. Avoid unnecessary abstractions, defensive checks, or unrelated refactoring.
- Wire all required Inspector references and scene changes.
- Do not modify unrelated scenes or assets.

### Model selection and workflow

Inspect the available OpenCode Go models and select the most suitable model for each task, balancing implementation quality, execution time, and token consumption. Use stronger models for architecture-sensitive changes and cheaper/faster models for straightforward scene wiring or documentation. Avoid unnecessary agent delegation and redundant reviews. Report the selected models and their responsibilities.

### Verification and reporting

- Perform focused source-level and scene-asset consistency checks.
- Do not launch Unity, run builds, or execute Unity tests. I will handle Unity execution and testing.
- Report actual changes, verification results, unresolved risks, and Git commits.
- Include measured elapsed time in minutes and seconds per phase, model attribution where available, and total elapsed time. Do not estimate timings.

### L2 — Existing lifecycle and implementation choice
The code contains no `NeatGenomeServer`; `NeatGenomeSaver` is the existing shared persistence component, so it is being extended as the stop-event subscriber rather than introducing another persistence mechanism. `NeatSimulationCoordinator.StopSimulation()` already disables updates, stops/destroys vehicles and clears evaluation records; `_stopRequested` is sticky, so Start after Stop is intentionally unsupported.

### L3 — T1 verified at source level
Added a Core capture overload that considers only evaluated genomes, optional coordinator subscription to the existing GameStops event, and a Stop button publisher. Focused source assertions passed for candidate filtering, Start guard and stop teardown. Regression source was added but not run because Unity tests/builds are prohibited.

### L4 — T2 source checks
`NeatGenomeSaver` caches immutable per-role best snapshots, subscribes/unsubscribes to GameStops, preserves max-generation saves and guards each role against duplicate writes. Adapter reporting updates the cache only when historical best fitness improves. Focused source assertions passed; tests were not executed.

### L5 — T3 scene and asset checks
`StopSimulationButton` was cloned from the existing Start button UI, placed above it, and wired to `StopSimulationButtonPublisher`. The existing EventId was assigned to both training coordinators and the shared saver; Scene00's existing event registration was untouched. Static YAML checks passed with 1129 unique anchors, all non-null GameObject/component references resolving, Start and Stop callbacks preserved, both coordinator references and saver/event IDs correct; `git diff --check` passed after trimming whitespace only in the new YAML docs. Unity/manual tests were not run.

### L6 — Restart, risk and review status
Restart after Stop is not supported: existing `StopSimulation()` leaves `_stopRequested` true and `OnGameStarts()` rejects later starts. No restart path was added. Risk: item 6 (the Unity event/scene shutdown behavior has no runnable regression test under the user's runtime-test prohibition). Independent source/YAML verification found no blocker. Native review was not retried because the prior inspect failed with `candidate-owner-parent-chmod-ineffective` on this clone's filesystem; no lineage or authority mutation occurred.

### L7 — Measured implementation time and model attribution
Phase 1 (Core stop coordination, publisher and saver integration): 7m27s (16:22:37–16:30:04). Phase 2 (training scene wiring and source/asset validation): 5m22s (16:30:04–16:35:26). Phase 3 (independent verification and commit close): 7m53s (16:35:26–16:43:19). Total elapsed: 20m42s (16:22:37–16:43:19). Active parent model: `opencode-go-console/gpt-6-luna`; catalog inventory contained 36 entries. The configured explorer's exact model ID was not exposed and it was cancelled after no findings were returned; the independent verifier's exact model ID was not exposed. No implementation writer was delegated.

### L8 — Independent verification
The read-only verifier returned S1-S4 as met, no code blocker, and a PASS on structural YAML/source checks. It did not run Unity/compiler/build/runtime checks; no executable runtime regression test exists for this event/scene flow, as required by the user's constraint.
