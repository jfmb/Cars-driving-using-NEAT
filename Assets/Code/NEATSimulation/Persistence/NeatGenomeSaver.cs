using System;
using NeatCore.Configuration;
using NeatCore.Genetics;
using UnityEngine;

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

            var snapshot = GenomeSnapshot.FromGenome(genome);
            snapshot.ValidateShape(inputCount, outputCount);
            var storageKey = GetStorageKey(vehicleRole);

            var record = new NeatGenomeRecord
            {
                schemaVersion = CurrentSchemaVersion,
                vehicleRole = storageKey == ConstantSpeedGenomeKey ? ConstantSpeedRole : AdaptiveSpeedRole,
                inputCount = inputCount,
                outputCount = outputCount,
                activationFunction = activationFunction,
                genome = snapshot
            };

            ServiceLocator.GetService<IPermanentData>()
                .SaveStructuredData(storageKey, record);
        }

        public static string GetStorageKey(NeatGenomeVehicleRole vehicleRole)
        {
            switch (vehicleRole)
            {
                case NeatGenomeVehicleRole.ConstantSpeed:
                    return ConstantSpeedGenomeKey;
                case NeatGenomeVehicleRole.AdaptiveSpeed:
                    return AdaptiveSpeedGenomeKey;
                default:
                    throw new ArgumentOutOfRangeException(nameof(vehicleRole), vehicleRole, null);
            }
        }
    }
}
