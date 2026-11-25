---
sessionId: session-261125-112145-1i8d
---

# Requirements

### Overview & Goals
Persist the best constant-speed and adaptive-speed NEAT genomes produced in `Scene02NEATRaceTrainning`, then let `Scene03NEATRaceTest` load and run both saved networks without training or evolution.

### Functional Requirements
- Preserve existing scalar/group key-value persistence while adding structured genome save/load support.
- Save each vehicle’s best genome to the registered permanent-data file under a distinct stable role key; preserve the genome’s genes and metadata needed to reconstruct and validate it.
- Capture the best genome from the terminal generation as well as earlier generations, without changing fitness scoring or population evolution.
- Allow the test scene to select a data filename in the Inspector. Load the constant-speed `5-input/1-output` genome and adaptive-speed `5-input/2-output` genome from that same selected file, validate both before use, and deliver each only to its matching vehicle.
- Keep saving and loading responsibilities in separate classes. The test scene must not evolve genomes.
- Keep the Start button hidden and both coordinators idle until both loads and validations succeed. Then publish the existing `DataLoaderCompletedSimpleEventSO`; retain the existing UI visibility and `GameStartsEvent` button flow. A failed or partial load must not publish completion or start either vehicle.
- Refresh persistent project context and remove or update active references to the legacy `Scene02NEATRace` name.

### Scope Boundaries
- Do not reorder `ServicesInstaller.Awake()` install calls, introduce a new EventQueue event type, replace the Service Locator/EventQueue, or change training fitness/evolution behavior.
- Do not run Unity, Unity CLI, Editor operations, or runtime tests; leave scene execution and manual validation to the user.

# Technical Design

### Current Implementation
- `IPermanentData` in `Assets/Code/Services/PermanentData/Interfaces/IPermanentData.cs` currently exposes scalar and grouped operations. `FilePermanentDataAdapter` in `Assets/Code/Services/PermanentData/Adapters/FilePermanentDataAdapter.cs` stores string/integer entries in its versioned JSON envelope using `JsonUtility`, with existing backup/recovery behavior. `ServicesInstaller.InstallPermanentDataSaver()` registers it through `ServiceLocator`; preserve the four-call `Awake()` order.
- `Genome` in `Assets/Code/NEAT/Genome/Genome.cs` contains `Id`, node and connection gene lists, fitness/adjusted fitness, species, and generation. `NeatAlgorithm.BuildNetwork(Genome)` delegates to the existing Core network builder. `NeatSimulationAdapterBase.ReportFitness()` skips `NextGeneration()` at its generation limit, so `BestGenome` is not updated from the terminal evaluated population.
- `Scene03NEATRaceTest.unity` currently has the same two evolutionary adapter components and `NeatSimulationCoordinator` branches as training. Its `StartSimulationButton` already publishes the shared `GameStartsEvent`. `DataLoaderCompletedSimpleEventSO` is an existing `SimpleEventSO`; wire it into the existing event installation/UI flow rather than creating a new event type.
- `AllScenes` already lists the renamed training and test scenes in index order, while `ServicesInstaller.StartNextScene()` casts that enum to the build-scene index. Keep those indices aligned.

### Key Decisions
- Store a pure-C# `GenomeSnapshot` in the NEAT Core assembly, with arrays for node and connection genes and the genome’s scalar metadata. A Unity-side record adds schema version, vehicle role, input/output counts, and activation function. Store each serialized record as a separate structured value under a stable constant-speed or adaptive-speed key in the existing file’s string-entry collection; this avoids serializing runtime `Genome` properties directly and keeps the Core free of Unity APIs.
- Extend `IPermanentData` with structured save/load and named-file structured read methods. `FilePermanentDataAdapter` serializes records to JSON strings through the existing file envelope; named-file reads use the same persistent-data path and filename safety rules. Implement the new contract in `PlayerPrefsPermanentDataAdapter` without changing legacy key-value behavior; named-file reads there must fail explicitly because it is not a file store.
- Use separate `NeatGenomeSaver` and `NeatGenomeLoader` classes. Training adapters call the saver only when final evaluation completes. In testing, two existing coordinators receive a one-shot `PretrainedNeatSimulationAdapter` configured for its role; it creates one controller from the supplied genome and never calls evolution. Extract the existing constant/adaptive network-controller mappings for reuse by training and testing adapters.

### Components & Contracts
- Add a Core `GenomeSnapshot` conversion contract that copies/reconstructs `Genome` gene arrays and preserves `Id`, `Generation`, `Fitness`, `AdjustedFitness`, and `SpeciesId`.
- Add a Unity-side genome record containing `schemaVersion`, `vehicleRole`, `inputCount`, `outputCount`, `activationFunction`, and the `GenomeSnapshot`. Use stable role keys for the two records; the loader’s filename is a serialized Inspector field, not a hardcoded path.
- Add a Core best-genome capture operation used by `NextGeneration()` and by the final-generation branch in `NeatSimulationAdapterBase`. The existing constant/adaptive adapters identify their roles and pass the captured genome plus configured shape/activation metadata to `NeatGenomeSaver`.
- `NeatGenomeLoader` reads both role-keyed records from the selected filename, validates schema/role/gene data and the exact `5/1` and `5/2` shapes, then assigns them to explicit Inspector references for the two fixed-genome adapters. It publishes the existing completion event only after both assignments succeed.
- The test adapters implement `INeatSimulationAdapter` and reuse `NeatSimulationCoordinator`, the existing vehicle/controller contracts, and `NeatAlgorithm.BuildNetwork`/Core network construction. Each adapter supplies exactly one controller and reports no fitness-driven evolution; after that evaluation it returns an empty population so the coordinator’s existing stop path applies.

### Scene, Inspector & Documentation Changes
- In `Scene02NEATRaceTrainning.unity`, assign the shared saver to the constant-speed `NeatSimulationAdapter` and `AdaptiveNeatSimulationAdapter`; leave the two existing coordinators, vehicle prefab references, and training settings intact.
- In `Scene03NEATRaceTest.unity`, replace the evolutionary adapters with the two fixed-genome adapters, add `NeatGenomeLoader`, assign its file field and explicit adapter references, and preserve the existing `NeatSimulationCoordinator`, car prefab, checkpoint, and Start button publisher references. Set the Start UI inactive initially and connect its visibility starter to the existing data-loader completion event.
- Add the existing `DataLoaderCompletedSimpleEventSO` asset to the event installation configuration used by the scenes, and ensure the test scene’s existing `SceneStarter`/visibility listener handles it. Keep both coordinators waiting on the already-used `GameStartsEvent` until the user presses Start.
- Update `ProjectSettings/EditorBuildSettings.asset` so the renamed training scene occupies its enum-aligned slot and the test scene is included at its matching slot. Remove the old scene asset only after serialized-reference checks confirm it is no longer used.
- Update `Documentation/ProjectStatus.md`, add a concise persistence/scene-flow architecture note under `Documentation/Architecture/`, and add its link in `AGENTS.md`. Update active documentation/context references to the exact `Scene02NEATRaceTrainning` and `Scene03NEATRaceTest` names; preserve unrelated historical records.

### Risks
- `JsonUtility` requires serializable field-based DTOs and does not directly preserve `Genome` properties or generic dictionaries; serialize explicit snapshots and retain the existing envelope version.
- Any mismatch between `AllScenes` enum values and `EditorBuildSettings` order can load the wrong scene because the installer uses the enum as a build index.
- A stale filename, missing role key, unsupported schema, malformed gene arrays, or wrong network shape must leave Start unavailable and must not partially configure one vehicle.

# Testing

### Focused Validation
- Extend the existing pure-Core checks in `Assets/Tests/NEAT.Tests/ConsoleTestRunner.cs` and related genome tests for snapshot round-trip coverage, preservation of all gene/scalar fields, invalid shape/role rejection, and terminal-generation best capture.
- Verify source-level contracts for the structured persistence overloads and explicit named-file behavior in both `IPermanentData` implementations; verify legacy scalar/group APIs remain unchanged.
- Verify scene assets have two role-matched fixed adapters, explicit loader references, initially hidden Start UI, existing event IDs, and correct build-index alignment; confirm failure paths do not emit completion.
- Per the execution constraint, do not invoke Unity, the Unity CLI, Editor operations, or runtime tests. Report those checks as not executed and leave in-Editor/manual scene validation to the user.

# Delivery Steps

###   Step 1: Add genome snapshots and structured persistence
The existing persistence service can save typed genome records and load them from an Inspector-selected file without changing scalar/group behavior.

- Add a Unity-independent `GenomeSnapshot` under `Assets/Code/NEAT/Genome/` to copy and reconstruct `Genome` metadata and node/connection arrays.
- Extend `IPermanentData` with structured save/load and named-file read contracts; implement them in `FilePermanentDataAdapter` using JSON strings in the existing versioned file envelope.
- Update `PlayerPrefsPermanentDataAdapter` to satisfy the new interface without changing legacy key-value behavior; make unsupported named-file access explicit.
- Add Core snapshot round-trip and malformed-shape test cases to the existing `Assets/Tests/NEAT.Tests/` console test set; do not run Unity or runtime tests.

###   Step 2: Save each training adapter’s final best genome
Both training branches save their role-specific best genome once the final population has been evaluated, including a winner from the terminal generation.

- Add a Core best-genome capture method in `Assets/Code/NEAT/Evolution/NeatAlgorithm.cs` and use it in `NextGeneration()` plus the final-generation branch of `NeatSimulationAdapterBase.ReportFitness()` without changing fitness or evolution sequencing.
- Add a separate `NeatGenomeSaver` and role/schema metadata record under `Assets/Code/NEATSimulation/` persistence code; write constant-speed and adaptive-speed values under distinct stable keys through the registered `IPermanentData` service.
- Connect `NeatSimulationAdapter` and `AdaptiveNeatSimulationAdapter` completion to the saver, preserving their current generation limits and coordinator setup.
- Add a pure-Core regression case proving terminal-generation best capture does not advance evolution.

###   Step 3: Load fixed genomes and gate test-scene start
The test scene runs one loaded controller per vehicle and exposes Start only after both selected-file genomes pass validation.

- Add `NeatGenomeLoader` with an Inspector filename and explicit references to the constant-speed and adaptive-speed test adapters; read both role keys from the same selected file and validate schema, role, `5/1` and `5/2` shape, and gene integrity before assigning either.
- Add `PretrainedNeatSimulationAdapter` implementing `INeatSimulationAdapter`; it serves one controller per branch and does not create/evolve a NEAT population.
- Extract and reuse the existing one-output and two-output controller mappings from `NeatSimulationAdapter` and `AdaptiveNeatSimulationAdapter` so test inference matches training behavior.
- In `Scene03NEATRaceTest.unity`, replace the evolutionary adapters while retaining both `NeatSimulationCoordinator` instances, vehicle prefab references, checkpoints, and `StartSimulationButtonPublisher`.
- Keep Start hidden until both assignments succeed, then enqueue the existing `DataLoaderCompletedSimpleEventSO`; retain the existing visibility starter and `GameStartsEvent` so both vehicles stay idle until the user presses Start. Add source-level failure-path checks; do not run Unity.

###   Step 4: Align scene assets and persistent project context
Scene routing, serialized event wiring, and project documentation consistently identify the renamed training and non-evolving test scenes.

- In `Scene02NEATRaceTrainning.unity`, assign the saver to both existing training adapters without changing coordinator or vehicle prefab configuration.
- Register the existing `DataLoaderCompletedSimpleEventSO` through the current event installation setup and configure the test scene’s UI visibility listener and initially inactive Start UI.
- Update `ProjectSettings/EditorBuildSettings.asset` to align training/test scene entries with the existing `AllScenes` order used by `ServicesInstaller`; remove `Scene02NEATRace.unity` and its metadata only after checking live references.
- Update `Documentation/ProjectStatus.md`, add `Documentation/Architecture/NeatGenomePersistence.md`, and link it from `AGENTS.md`; replace obsolete active scene references while leaving unrelated historical records intact.
- Perform source/asset consistency checks only; do not run Unity, CLI builds, Editor operations, or runtime tests.