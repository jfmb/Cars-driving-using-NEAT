using System;
using System.Collections.Generic;
using NeatCore.Network;
using UnityEngine;

namespace NeatSimulation.Integration
{
    public sealed class AdaptiveSpeedNetworkVehicleController : INeatVehicleController
    {
        private readonly NeuralNetwork _network;
        private readonly float[] _inputs;

        public AdaptiveSpeedNetworkVehicleController(NeuralNetwork network, int inputCount)
        {
            _network = network ?? throw new ArgumentNullException(nameof(network));
            if (inputCount <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(inputCount));
            }

            _inputs = new float[inputCount];
        }

        public VehicleControlOutput EvaluateControl(IReadOnlyList<float> sensorReadings)
        {
            if (sensorReadings == null)
            {
                throw new ArgumentNullException(nameof(sensorReadings));
            }

            if (sensorReadings.Count != _inputs.Length)
            {
                throw new ArgumentException(
                    $"Expected {_inputs.Length} sensor readings, received {sensorReadings.Count}.",
                    nameof(sensorReadings));
            }

            for (var i = 0; i < _inputs.Length; i++)
            {
                _inputs[i] = sensorReadings[i];
            }

            var outputs = _network.Evaluate(_inputs);
            return new VehicleControlOutput(
                NormalizeOutput(outputs[0]),
                NormalizeOutput(outputs[1]));
        }

        private static float NormalizeOutput(float output)
        {
            if (float.IsNaN(output) || float.IsInfinity(output))
            {
                return 0f;
            }

            return Mathf.Clamp(output, -1f, 1f);
        }
    }
}
