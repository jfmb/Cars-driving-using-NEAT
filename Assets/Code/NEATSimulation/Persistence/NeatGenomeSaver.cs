using System;
using NeatCore.Configuration;
using NeatCore.Genetics;
using Services.EventQueue;
using Services.EventQueue.Events.ScriptableObjects;
using UnityEngine;
using UnityEngine.Assertions;

namespace NeatSimulation.Persistence
{
    public enum NeatGenomeVehicleRole
    {
        ConstantSpeed,
        AdaptiveSpeed
    }

    [Serializable]
    public sealed class NeatGenomeRecord
    {
        public int schemaVersion;
        public string vehicleRole;
        public int inputCount;
        public int outputCount;
        public ActivationFunction activationFunction;
        public GenomeSnapshot genome;
    }

    public sealed class NeatGenomeSaver : MonoBehaviour
    {
        public const int CurrentSchemaVersion = 1;
        public const string ConstantSpeedGenomeKey = "neat.genome.constant-speed";
        public const string AdaptiveSpeedGenomeKey = "neat.genome.adaptive-speed";
        public const string ConstantSpeedRole = "constant-speed";
        public const string AdaptiveSpeedRole = "adaptive-speed";

        private static readonly string[] StorageKeys =
        {
            ConstantSpeedGenomeKey,
            AdaptiveSpeedGenomeKey
        };

        private static readonly string[] RoleNames =
        {
            ConstantSpeedRole,
            AdaptiveSpeedRole
        };

        [SerializeField] private EventId gameStopsEventId;

        private readonly NeatGenomeRecord[] _latestRecords = new NeatGenomeRecord[2];
        private readonly bool[] _saveAttempted = new bool[2];
        private SimpleEvent _gameStopsEvent;
        private bool _stopSaveHandled;

        private void Awake()
        {
            Assert.IsNotNull(gameStopsEventId, "gameStopsEventId must be != null");
        }

        private void OnEnable()
        {
            _gameStopsEvent = (SimpleEvent)ServiceLocator.GetService<EventQueue>()
                .GetEventWithEventId(gameStopsEventId);
            _gameStopsEvent.SimpleEventSender += SaveLatestOnStop;
        }

        private void OnDisable()
        {
            if (_gameStopsEvent != null)
            {
                _gameStopsEvent.SimpleEventSender -= SaveLatestOnStop;
            }
        }

        public void Save(
            Genome genome,
            NeatGenomeVehicleRole vehicleRole,
            int inputCount,
            int outputCount,
            ActivationFunction activationFunction)
        {
            if (genome == null)
            {
                throw new ArgumentNullException(nameof(genome));
            }

            if (_stopSaveHandled)
            {
                return;
            }

            CacheLatest(genome, vehicleRole, inputCount, outputCount, activationFunction);
            SaveLatestRole(vehicleRole);
        }

        public void CacheLatest(
            Genome genome,
            NeatGenomeVehicleRole vehicleRole,
            int inputCount,
            int outputCount,
            ActivationFunction activationFunction)
        {
            if (_stopSaveHandled)
            {
                return;
            }

            if (genome == null)
            {
                throw new ArgumentNullException(nameof(genome));
            }

            var roleIndex = GetRoleIndex(vehicleRole);
            var snapshot = GenomeSnapshot.FromGenome(genome);
            snapshot.ValidateShape(inputCount, outputCount);
            var currentRecord = _latestRecords[roleIndex];
            if (currentRecord != null && snapshot.fitness <= currentRecord.genome.fitness)
            {
                return;
            }

            _latestRecords[roleIndex] = new NeatGenomeRecord
            {
                schemaVersion = CurrentSchemaVersion,
                vehicleRole = RoleNames[roleIndex],
                inputCount = inputCount,
                outputCount = outputCount,
                activationFunction = activationFunction,
                genome = snapshot
            };
        }

        private void SaveLatestOnStop()
        {
            if (_stopSaveHandled)
            {
                return;
            }

            _stopSaveHandled = true;
            SaveLatestRole(NeatGenomeVehicleRole.ConstantSpeed);
            SaveLatestRole(NeatGenomeVehicleRole.AdaptiveSpeed);
        }

        private void SaveLatestRole(NeatGenomeVehicleRole vehicleRole)
        {
            var roleIndex = GetRoleIndex(vehicleRole);
            if (_saveAttempted[roleIndex] || _latestRecords[roleIndex] == null)
            {
                return;
            }

            _saveAttempted[roleIndex] = true;
            ServiceLocator.GetService<IPermanentData>()
                .SaveStructuredData(StorageKeys[roleIndex], _latestRecords[roleIndex]);
        }

        public static string GetStorageKey(NeatGenomeVehicleRole vehicleRole)
        {
            return StorageKeys[GetRoleIndex(vehicleRole)];
        }

        private static int GetRoleIndex(NeatGenomeVehicleRole vehicleRole)
        {
            switch (vehicleRole)
            {
                case NeatGenomeVehicleRole.ConstantSpeed:
                    return 0;
                case NeatGenomeVehicleRole.AdaptiveSpeed:
                    return 1;
                default:
                    throw new ArgumentOutOfRangeException(nameof(vehicleRole), vehicleRole, null);
            }
        }
    }
}
