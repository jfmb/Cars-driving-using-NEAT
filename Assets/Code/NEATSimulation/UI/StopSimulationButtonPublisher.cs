using System;
using Services.EventQueue;
using Services.EventQueue.Events.ScriptableObjects;
using UnityEngine;
using UnityEngine.Assertions;

namespace NeatSimulation.UI
{
    public sealed class StopSimulationButtonPublisher : MonoBehaviour
    {
        [SerializeField] private EventId gameStopsEventId;

        private void Awake()
        {
            Assert.IsNotNull(gameStopsEventId, "gameStopsEventId must be != null");
        }

        public void PublishStopSimulation()
        {
            ServiceLocator.GetService<EventQueue>().EnqueueEvent(gameStopsEventId, EventArgs.Empty);
        }
    }
}
