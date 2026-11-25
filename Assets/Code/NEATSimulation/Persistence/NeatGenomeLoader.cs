using System;
using NeatCore.Configuration;
using NeatCore.Genetics;
using NeatSimulation.Integration;
using Services.EventQueue;
using Services.EventQueue.Events.ScriptableObjects;
using UnityEngine;
using UnityEngine.Assertions;

namespace NeatSimulation.Persistence
{
    public sealed class NeatGenomeLoader : MonoBehaviour
    {
        private const int ExpectedInputCount = 5;
        private const int ConstantSpeedOutputCount = 1;
        private const int AdaptiveSpeedOutputCount = 2;

        [SerializeField] private string fileName = FilePermanentDataAdapter.DefaultFileName;
        [SerializeField] private EventId dataLoaderCompletedEventId;
        [SerializeField] private PretrainedNeatSimulationAdapter constantSpeedAdapter;
        [SerializeField] private PretrainedNeatSimulationAdapter adaptiveSpeedAdapter;

        private bool _loadAttempted;

        private void Awake()
        {
            Assert.IsNotNull(dataLoaderCompletedEventId, "dataLoaderCompletedEventId must be != null");
            Assert.IsNotNull(constantSpeedAdapter, "constantSpeedAdapter must be != null");
            Assert.IsNotNull(adaptiveSpeedAdapter, "adaptiveSpeedAdapter must be != null");

            if (_loadAttempted)
            {
                return;
            }

            _loadAttempted = true;
            if (!HasValidConfiguration())
            {
                return;
            }

            LoadAndPublishCompletion();
        }

        private bool HasValidConfiguration()
        {
            if (string.IsNullOrWhiteSpace(fileName) || dataLoaderCompletedEventId == null ||
                constantSpeedAdapter == null || adaptiveSpeedAdapter == null ||
                constantSpeedAdapter == adaptiveSpeedAdapter)
            {
                Debug.LogError($"[{nameof(NeatGenomeLoader)}] File, event, and two distinct adapters are required.");
                return false;
            }

            if (constantSpeedAdapter.VehicleRole != NeatGenomeVehicleRole.ConstantSpeed ||
                adaptiveSpeedAdapter.VehicleRole != NeatGenomeVehicleRole.AdaptiveSpeed)
            {
                Debug.LogError($"[{nameof(NeatGenomeLoader)}] Adapter roles do not match their assigned vehicles.");
                return false;
            }

            return true;
        }

        private void LoadAndPublishCompletion()
        {
            var permanentData = ServiceLocator.GetService<IPermanentData>();
            if (!permanentData.TryLoadStructuredDataFromFile(
                    fileName,
                    NeatGenomeSaver.ConstantSpeedGenomeKey,
                    out NeatGenomeRecord constantSpeedRecord) ||
                !permanentData.TryLoadStructuredDataFromFile(
                    fileName,
                    NeatGenomeSaver.AdaptiveSpeedGenomeKey,
                    out NeatGenomeRecord adaptiveSpeedRecord))
            {
                Debug.LogError($"[{nameof(NeatGenomeLoader)}] Could not load both pretrained genomes from '{fileName}'.");
                return;
            }

            if (!ValidateRecord(
                    constantSpeedRecord,
                    NeatGenomeSaver.ConstantSpeedRole,
                    ConstantSpeedOutputCount) ||
                !ValidateRecord(
                    adaptiveSpeedRecord,
                    NeatGenomeSaver.AdaptiveSpeedRole,
                    AdaptiveSpeedOutputCount))
            {
                return;
            }

            try
            {
                var constantSpeedGenome = constantSpeedRecord.genome.ToGenome();
                var adaptiveSpeedGenome = adaptiveSpeedRecord.genome.ToGenome();
                var constantSpeedController = constantSpeedAdapter.PrepareController(
                    constantSpeedGenome,
                    constantSpeedRecord.activationFunction);
                var adaptiveSpeedController = adaptiveSpeedAdapter.PrepareController(
                    adaptiveSpeedGenome,
                    adaptiveSpeedRecord.activationFunction);

                constantSpeedAdapter.AssignController(constantSpeedController);
                adaptiveSpeedAdapter.AssignController(adaptiveSpeedController);
            }
            catch (Exception exception)
            {
                Debug.LogError($"[{nameof(NeatGenomeLoader)}] Pretrained genomes could not be prepared: {exception}");
                return;
            }

            ServiceLocator.GetService<EventQueue>()
                .EnqueueEvent(dataLoaderCompletedEventId, EventArgs.Empty);
        }

        private static bool ValidateRecord(NeatGenomeRecord record, string expectedRole, int expectedOutputCount)
        {
            if (record == null || record.schemaVersion != NeatGenomeSaver.CurrentSchemaVersion ||
                record.vehicleRole != expectedRole || record.inputCount != ExpectedInputCount ||
                record.outputCount != expectedOutputCount || record.genome == null ||
                !Enum.IsDefined(typeof(ActivationFunction), record.activationFunction))
            {
                Debug.LogError($"[{nameof(NeatGenomeLoader)}] A pretrained genome record has invalid metadata.");
                return false;
            }

            try
            {
                record.genome.ValidateShape(ExpectedInputCount, expectedOutputCount);
                return true;
            }
            catch (Exception exception)
            {
                Debug.LogError($"[{nameof(NeatGenomeLoader)}] A pretrained genome failed gene validation: {exception}");
                return false;
            }
        }
    }
}
