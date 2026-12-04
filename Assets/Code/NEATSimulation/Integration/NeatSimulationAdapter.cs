using NeatCore.Network;
using NeatSimulation.Persistence;

namespace NeatSimulation.Integration
{
    /// <summary>
    /// Owns the legacy one-output NEAT population and adapts each genome's steering output.
    /// </summary>
    public sealed class NeatSimulationAdapter : NeatSimulationAdapterBase
    {
        protected override int RequiredOutputCount => 1;
        protected override NeatGenomeVehicleRole GenomeVehicleRole => NeatGenomeVehicleRole.ConstantSpeed;

        protected override void Awake()
        {
            base.Awake();
        }

        protected override INeatVehicleController CreateVehicleController(NeuralNetwork network, int inputCount)
        {
            return new ConstantSpeedNetworkVehicleController(network, inputCount);
        }
    }
}
