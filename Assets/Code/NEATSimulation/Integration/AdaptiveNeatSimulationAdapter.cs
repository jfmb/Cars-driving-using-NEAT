using System.Collections.Generic;
using NeatCore.Network;
using NeatSimulation.Persistence;

namespace NeatSimulation.Integration
{
    /// <summary>
    /// Owns an independent two-output NEAT population for steering and normalized target speed.
    /// </summary>
    public sealed class AdaptiveNeatSimulationAdapter : NeatSimulationAdapterBase
    {
        protected override int RequiredInputCount => 5;
        protected override int RequiredOutputCount => 2;
        protected override NeatGenomeVehicleRole GenomeVehicleRole => NeatGenomeVehicleRole.AdaptiveSpeed;
        protected override string OutputCountAssertionMessage =>
            "numOutputs must be exactly 2 for adaptive vehicle control";
        protected override string OutputCountExceptionMessage =>
            "The adaptive vehicle simulation requires exactly two NEAT outputs.";

        private void Reset()
        {
            SetNetworkShape(5, 2);
        }

        protected override void Awake()
        {
            base.Awake();
        }

        protected override INeatVehicleController CreateVehicleController(NeuralNetwork network, int inputCount)
        {
            return new AdaptiveSpeedNetworkVehicleController(network, inputCount);
        }
    }
}
