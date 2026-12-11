using System;
using UnityEngine;
using WarmFront.Domain.Endless;
using NumericsQuaternion = System.Numerics.Quaternion;
using NumericsVector = System.Numerics.Vector3;

namespace WarmFront.Endless.Unity
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody))]
    public class ArcadeFlightMotor : MonoBehaviour
    {
        private const float BaseMass = 95f;
        private const float MaximumAngularSpeed = 5.5f;
        private const float MinimumForwardSpeed = 0.5f;

        [SerializeField] private Rigidbody _body;

        private ArcadeFlightDynamics _dynamics;
        private Vector3 _pausedVelocity;
        private Vector3 _pausedAngularVelocity;
        private Vector3 _impactPoint;
        private bool _isSimulating;
        private bool _isImpactPending;

        private void OnCollisionEnter(Collision collision)
        {
            if (_isSimulating == false || _isImpactPending || collision.contactCount == 0)
            {
                return;
            }

            _isImpactPending = true;
            _impactPoint = collision.GetContact(0).point;
        }

        public void SetUp(Rigidbody body)
        {
            if (body == null || body.gameObject != gameObject)
            {
                throw new ArgumentException("The flight motor requires a Rigidbody on the same GameObject.",
                    nameof(body));
            }

            _body = body;
        }

        public void Begin(Vector3 spawn, GlideTuning tuning)
        {
            if (float.IsFinite(spawn.x) == false || float.IsFinite(spawn.y) == false ||
                float.IsFinite(spawn.z) == false)
            {
                throw new ArgumentOutOfRangeException(nameof(spawn));
            }

            if (_body == null)
            {
                SetUp(GetComponent<Rigidbody>());
            }

            _isImpactPending = false;
            _dynamics = new ArcadeFlightDynamics(tuning);
            _body.useGravity = true;
            _body.mass = BaseMass * tuning.Modifiers.Mass;
            _body.linearDamping = 0f;
            _body.angularDamping = 0.04f;
            _body.maxAngularVelocity = MaximumAngularSpeed;
            _body.position = spawn;
            _body.rotation = ToUnity(ArcadeFlightDynamics.ReadLaunchRotation());
            _pausedVelocity = ToUnity(ArcadeFlightDynamics.ReadLaunchVelocity());
            _pausedAngularVelocity = Vector3.zero;
            _isSimulating = false;
            SetSimulationEnabled(true);
        }

        public void SetSimulationEnabled(bool isEnabled)
        {
            if (_dynamics == null || _isSimulating == isEnabled)
            {
                return;
            }

            _isSimulating = isEnabled;
            if (isEnabled)
            {
                _body.isKinematic = false;
                _body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                _body.linearVelocity = _pausedVelocity;
                _body.angularVelocity = _pausedAngularVelocity;
                _body.WakeUp();
                return;
            }

            _pausedVelocity = _body.linearVelocity;
            _pausedAngularVelocity = _body.angularVelocity;
            _body.collisionDetectionMode = CollisionDetectionMode.Discrete;
            _body.isKinematic = true;
        }

        public void Step(GlideInput input, Vector3 wind, float lift, float seconds)
        {
            if (_isSimulating == false || seconds <= 0f)
            {
                return;
            }

            Quaternion rotation = _body.rotation;
            ArcadeFlightForces forces = _dynamics.Evaluate(input, ToNumerics(_body.linearVelocity),
                ToNumerics(rotation), ToNumerics(_body.angularVelocity), ToNumerics(wind), lift, seconds,
                _body.position.x);

            Vector3 acceleration = ToUnity(forces.LinearAcceleration);
            ApplyCorridorLimit(acceleration, seconds);
            _body.AddForce(acceleration, ForceMode.Acceleration);
            _body.AddTorque(ToUnity(forces.AngularAcceleration), ForceMode.Acceleration);
        }

        public GlideState ReadState()
        {
            if (_dynamics == null)
            {
                return default;
            }

            Vector3 velocity = _pausedVelocity;
            if (_isSimulating)
            {
                velocity = _body.linearVelocity;
            }

            return _dynamics.ReadState(ToNumerics(_body.position), ToNumerics(velocity), ToNumerics(_body.rotation));
        }

        public bool TryRecover()
        {
            return _isSimulating && _dynamics.TryRecover();
        }

        public bool TryReadImpact(out Vector3 worldImpact)
        {
            if (_isImpactPending == false)
            {
                worldImpact = default;
                return false;
            }

            worldImpact = _impactPoint;
            _isImpactPending = false;
            return true;
        }

        private void ApplyCorridorLimit(Vector3 acceleration, float seconds)
        {
            float x = _body.position.x;
            float width = ArcadeFlightDynamics.CorridorHalfWidth;
            Vector3 velocity = _body.linearVelocity;
            Vector3 predicted = velocity + acceleration * seconds;
            float left = Mathf.Max(0f, width + x);
            float right = Mathf.Max(0f, width - x);
            float lateralSpeed = Mathf.Clamp(predicted.x, -left / seconds, right / seconds);
            float forwardSpeed = Mathf.Max(MinimumForwardSpeed, predicted.z);
            if (lateralSpeed == predicted.x && forwardSpeed == predicted.z)
            {
                return;
            }

            velocity.x += lateralSpeed - predicted.x;
            velocity.z += forwardSpeed - predicted.z;
            _body.linearVelocity = velocity;
        }

        private static NumericsVector ToNumerics(Vector3 value)
        {
            return new NumericsVector(value.x, value.y, value.z);
        }

        private static NumericsQuaternion ToNumerics(Quaternion value)
        {
            return new NumericsQuaternion(value.x, value.y, value.z, value.w);
        }

        private static Vector3 ToUnity(NumericsVector value)
        {
            return new Vector3(value.X, value.Y, value.Z);
        }

        private static Quaternion ToUnity(NumericsQuaternion value)
        {
            return new Quaternion(value.X, value.Y, value.Z, value.W);
        }
    }
}
