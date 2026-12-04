using NeatSimulation.Integration;
using UnityEngine;
using UnityEngine.Assertions;

namespace NeatSimulation.Vehicles
{
    /// <summary>
    /// Drives one vehicle with a constant positive engine speed and continuous steering in [-1, 1].
    /// Without an initialized NEAT controller the vehicle stands still: no steering or movement is
    /// fabricated to compensate for the missing NEAT Core.
    /// </summary>
    [RequireComponent(typeof(Rigidbody), typeof(VehicleSensors))]
    public class VehicleController : VehicleControllerBase
    {
        private const string TrackLayerName = "Track";
        private const float MinSteering = -1f;
        private const float MaxSteering = 1f;

        [Tooltip("Constant forward speed in meters per second; must stay positive.")]
        [SerializeField] private float speed = 5f;
        [Tooltip("Turn rate in degrees per second applied at full steering.")]
        [SerializeField] private float steeringDegreesPerSecond = 180f;

        private INeatVehicleController _controller;
        private VehicleSensors _sensors;
        private int _trackLayer;
        private Rigidbody _rigidbody;
        private float _steeringRadiansPerSecond;

        
        public override float GetCurrentSpeed()
        {
            return speed;
        }

        private void Awake()
        {
            Assert.IsTrue(speed > 0f, "speed must be > 0");
            Assert.IsTrue(steeringDegreesPerSecond > 0f, "steeringDegreesPerSecond must be > 0");
            _trackLayer = LayerMask.NameToLayer(TrackLayerName);
            Assert.IsTrue(_trackLayer >= 0, $"Layer '{TrackLayerName}' must exist");
            _rigidbody = GetComponent<Rigidbody>();
            _sensors = GetComponent<VehicleSensors>();
            Assert.IsNotNull(_rigidbody, "rigidbody must be != null");
            Assert.IsNotNull(_sensors, "sensors must be != null");
            _steeringRadiansPerSecond = steeringDegreesPerSecond * Mathf.Deg2Rad;
        }

        private void FixedUpdate()
        {
            if (_controller == null)
            {
                return;
            }

            _sensors.Sample();
            var control = _controller.EvaluateControl(_sensors.Readings);
            var steering = Mathf.Clamp(control.Steering, MinSteering, MaxSteering);
            // The raceCarRed model's nose points along local -Z.
            _rigidbody.linearVelocity = -transform.forward * speed;
            _rigidbody.angularVelocity = transform.up * (steering * _steeringRadiansPerSecond);
        }

        private void OnCollisionEnter(Collision other)
        {
            if (other.gameObject.layer == _trackLayer)
            {
                return;
            }

            RegisterCollision(other.collider);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.GetComponent<VehicleCheckpoint>() != null)
            {
                return;
            }

            RegisterCollision(other);
        }

        private void RegisterCollision(Collider other)
        {
            Debug.LogWarning(
                $"[{name}] Collision with {other.name}, " +
                $"Layer: {LayerMask.LayerToName(other.gameObject.layer)}");
            HasCollided = true;
            StopDriving();
        }

        private void StopDriving()
        {
            _controller = null;
            _rigidbody.linearVelocity = Vector3.zero;
            _rigidbody.angularVelocity = Vector3.zero;
        }

        /// <summary>
        /// Connects the optional NEAT policy for this vehicle. A null controller leaves the vehicle
        /// stationary.
        /// </summary>
        public override void Initialize(INeatVehicleController controller)
        {
            _controller = controller;
        }

        /// <summary>
        /// Clears the collision flag before starting a new evaluation.
        /// </summary>
        public override void ResetCollisionState()
        {
            HasCollided = false;
        }

        public override void StopAfterEvaluation()
        {
            StopDriving();
        }

        public override VehicleEvaluationBase GetOrAddEvaluation()
        {
            var evaluation = GetComponent<VehicleEvaluation>();
            if (evaluation == null)
            {
                evaluation = gameObject.AddComponent<VehicleEvaluation>();
            }

            return evaluation;
        }
    }
}
