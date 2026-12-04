# NEAT Genome Persistence

How the NEAT training scenes save their terminal best genomes and how `Scene03NEATRaceTest` loads them into fixed, non-evolving controllers. Saving and loading live in separate classes; the test scene never evolves genomes.

## Architecture overview

```
Training (Scene02NEATRaceTrainning)                    Test (Scene03NEATRaceTest)
─────────────────────────────────────                  ─────────────────────────────────────
NeatSimulationAdapter / AdaptiveNeatSimulationAdapter  NeatGenomeLoader (Awake, one-shot)
  → NeatAlgorithm.CaptureBestGenome()                    → IPermanentData.TryLoadStructuredDataFromFile
  → NeatGenomeSaver.Save()                                 for both role keys, same selected file
  → IPermanentData.SaveStructuredData()                  → validate schema, role, shape, genes
  → versioned permanent-data file envelope               → prepare + assign one controller per adapter
                                                       → enqueue DataLoaderCompletedSimpleEventSO
                                                       → SceneStarter activates the Start UI
                                                       → Start button publishes GameStartsEvent
                                                       → coordinators run the loaded controllers
```

## Core files

- `Assets/Code/NEAT/Genome/GenomeSnapshot.cs` — Unity-independent snapshot/restore of a `Genome`.
- `Assets/Code/Services/PermanentData/Interfaces/IPermanentData.cs` — structured persistence contract.
- `Assets/Code/Services/PermanentData/Adapters/FilePermanentDataAdapter.cs` — file-backed implementation.
- `Assets/Code/NEATSimulation/Persistence/NeatGenomeSaver.cs` — training-side writer, record type, role keys.
- `Assets/Code/NEATSimulation/Persistence/NeatGenomeLoader.cs` — test-side reader and validator.
- `Assets/Code/NEATSimulation/Integration/PretrainedNeatSimulationAdapter.cs` — non-evolving test adapter.
- `Assets/Code/NEATSimulation/Integration/ConstantSpeedNetworkVehicleController.cs`, `AdaptiveSpeedNetworkVehicleController.cs` — fixed inference controllers reused from training.

## Genome snapshot (Core)

`GenomeSnapshot` lives under `Assets/Code/NEAT/Genome/` and has no Unity dependency. `GenomeSnapshot.FromGenome(Genome)` copies the genome's scalar metadata (`Id`, `Generation`, `Fitness`, `AdjustedFitness`, `SpeciesId`) and its node and connection gene arrays; `ToGenome()` reconstructs an equivalent `Genome`. `ValidateShape(inputCount, outputCount)` checks the gene arrays against the expected network shape.

## Structured persistence contract

`IPermanentData` keeps its legacy scalar/group key-value members and adds:

```csharp
public void SaveStructuredData<T>(string key, T data) where T : class;
public bool TryLoadStructuredData<T>(string key, out T data) where T : class;
public bool TryLoadStructuredDataFromFile<T>(string fileName, string key, out T data) where T : class;
```

- `FilePermanentDataAdapter` (the registered adapter) serializes records to JSON strings stored in the existing versioned file envelope; named-file reads resolve against the persistent-data path with the existing filename safety rules.
- `PlayerPrefsPermanentDataAdapter` implements the new members without changing legacy key-value behavior; named-file access fails explicitly because it is not a file store.

## Genome record and role keys

`NeatGenomeRecord` (serialized via `JsonUtility`) carries `schemaVersion`, `vehicleRole`, `inputCount`, `outputCount`, `activationFunction`, and the `GenomeSnapshot`. `NeatGenomeSaver` writes one record per role under stable storage keys:

| Role key (storage) | Role string | Shape | Controller |
|---|---|---|---|
| `neat.genome.constant-speed` | `constant-speed` | 5 inputs / 1 output | `ConstantSpeedNetworkVehicleController` |
| `neat.genome.adaptive-speed` | `adaptive-speed` | 5 inputs / 2 outputs | `AdaptiveSpeedNetworkVehicleController` |

`CurrentSchemaVersion` is `1`; records with any other version are rejected on load.

## Save path (training)

Both training adapters extend `NeatSimulationAdapterBase`, which holds a serialized `NeatGenomeSaver` reference (one shared saver component assigned to both in `Scene02NEATRaceTrainning`). When the last individual of a generation reports fitness:

- At the generation limit, the adapter calls `NeatAlgorithm.CaptureBestGenome()` — the same capture operation `NextGeneration()` uses — and saves the winner with its role, shape (`5/1` or `5/2`), and configured activation function. The saver validates the snapshot's shape before writing. This runs instead of advancing the population, so terminal-generation capture does not change evolution or fitness scoring.
- Otherwise the population evolves as before.

## Load path (test scene)

`NeatGenomeLoader` runs once in `Awake()` with an Inspector-selected `fileName` (default `FilePermanentDataAdapter.DefaultFileName`, `gameInfo.txt` in the test scene) and explicit references to the two `PretrainedNeatSimulationAdapter`s. It:

1. Requires a valid file name, the completion event, and two distinct adapters whose `VehicleRole` fields match their assigned vehicles.
2. Loads both role-keyed records from that same file via `TryLoadStructuredDataFromFile`.
3. Validates each record before preparing either controller: schema version, role string, exact 5-input/1-output and 5-input/2-output shapes, defined `ActivationFunction`, and gene integrity (`ValidateShape`).
4. Reconstructs both `Genome`s, builds the role-matched controllers (`PrepareController`), and assigns each to its matching adapter (`AssignController`).
5. Only after both assignments succeed, enqueues the existing `DataLoaderCompletedSimpleEventSO` through the installed `EventQueue`.

Any missing record, unsupported schema, malformed gene array, wrong shape, or preparation failure stops the flow with an error and never publishes completion, so neither vehicle is configured and Start stays unavailable.

## Start gating flow

`DataLoaderCompletedSimpleEventSO` is an existing event, already registered exactly once by Scene00's `EventsInstaller` (`DataLoaderCompletedEventId` GUID `833e98138cc540e6ad39f519ea0c235b`). The test scene's `SceneStarter` subscribes to it; on completion it runs its `startersAtAwake`, which include a `GameObjectActivationStarter` that activates the previously inactive Start UI. The Start button publishes the existing `GameStartsEvent` (unchanged flow), and each `NeatSimulationCoordinator` stays idle until that event. No new event type was introduced.

## Non-evolving test adapters

`PretrainedNeatSimulationAdapter` implements the existing `INeatSimulationAdapter` contract without training: `PrepareController` builds one `NeuralNetwork` from the supplied genome, `CreatePopulation` returns that single controller (population size 1) exactly once and an empty list afterward, and `ReportFitness` only records evaluation completion — it never evolves, saves, or creates a NEAT population. Controllers are the same type-matched mappings training uses, so test inference matches training behavior.

## What this document does not cover

- The `INeatSimulationAdapter` / `INeatVehicleController` contracts: see `Documentation/NEAT/SimulationIntegration.md`.
- The EventQueue, event creation and registration lifecycle: see `Documentation/Architecture/EventSystem.md`.
- The `IPermanentData` scalar/group API and file envelope: see the adapter source and `Documentation/ProjectStatus.md`.

## Verification note

Per project constraints, Unity compilation, Editor wiring checks, builds, and runtime validation were not run for this persistence feature. Source-level and scene-YAML structural checks were performed; in-Editor and manual validation remain outstanding (see `Documentation/ProjectStatus.md`).
