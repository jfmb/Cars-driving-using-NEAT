using System;
using System.Collections.Generic;
using NeatCore.Configuration;
using NeatCore.Genetics;
using NeatCore.Network;
using NeatSimulation.Persistence;
using UnityEngine;

namespace NeatSimulation.Integration
{
    public sealed class PretrainedNeatSimulationAdapter : MonoBehaviour, INeatSimulationAdapter
    {
        private const int InputCount = 5;

        [SerializeField] private NeatGenomeVehicleRole vehicleRole;

        private INeatVehicleController _controller;
        private bool _evaluationCompleted;

        public NeatGenomeVehicleRole VehicleRole => vehicleRole;

        public INeatVehicleController PrepareController(Genome genome, ActivationFunction activationFunction)
        {
            if (genome == null)
            {
                throw new ArgumentNullException(nameof(genome));
            }

            var outputCount = GetExpectedOutputCount();
            GenomeSnapshot.FromGenome(genome).ValidateShape(InputCount, outputCount);
            var network = NeuralNetwork.BuildFromGenome(genome, activationFunction);
            return vehicleRole == NeatGenomeVehicleRole.ConstantSpeed
                ? new ConstantSpeedNetworkVehicleController(network, InputCount)
                : new AdaptiveSpeedNetworkVehicleController(network, InputCount);
        }

        public void AssignController(INeatVehicleController controller)
        {
            if (controller == null)
            {
                throw new ArgumentNullException(nameof(controller));
            }

            if (_controller != null)
            {
                throw new InvalidOperationException("A pretrained controller has already been assigned.");
            }

            if (!IsMatchingController(controller))
            {
                throw new ArgumentException("The pretrained controller does not match this vehicle role.",
                    nameof(controller));
            }

            _controller = controller;
            _evaluationCompleted = false;
        }

        private bool IsMatchingController(INeatVehicleController controller)
        {
            switch (vehicleRole)
            {
                case NeatGenomeVehicleRole.ConstantSpeed:
                    return controller is ConstantSpeedNetworkVehicleController;
                case NeatGenomeVehicleRole.AdaptiveSpeed:
                    return controller is AdaptiveSpeedNetworkVehicleController;
                default:
                    return false;
            }
        }

        public IReadOnlyList<INeatVehicleController> CreatePopulation(int populationSize)
        {
            if (_controller == null || _evaluationCompleted)
            {
                return Array.Empty<INeatVehicleController>();
            }

            if (populationSize != 1)
            {
                Debug.LogError(
                    $"[{nameof(PretrainedNeatSimulationAdapter)}] Expected population size 1, received {populationSize}.");
                return Array.Empty<INeatVehicleController>();
            }

            return new[] { _controller };
        }

        public void ReportFitness(int individualId, float fitness)
        {
            if (individualId == 0 && _controller != null && !_evaluationCompleted)
            {
                _evaluationCompleted = true;
            }
        }

        private int GetExpectedOutputCount()
        {
            switch (vehicleRole)
            {
                case NeatGenomeVehicleRole.ConstantSpeed:
                    return 1;
                case NeatGenomeVehicleRole.AdaptiveSpeed:
                    return 2;
                default:
                    throw new InvalidOperationException($"Unsupported vehicle role: {vehicleRole}.");
            }
        }
    }
}
