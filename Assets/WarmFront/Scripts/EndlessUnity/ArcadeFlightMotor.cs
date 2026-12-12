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

        [SerializeField] private Rigidbody _body;

        private ArcadeFlightDynamics _dynamics;
        private Vector3 _pausedVelocity;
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
            _body.position = spawn;
            _body.rotation = Quaternion.identity;
            _pausedVelocity = ToUnity(ArcadeFlightDynamics.ReadLaunchVelocity());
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
                _body.angularVelocity = Vector3.zero;
                _body.WakeUp();
                return;
            }

            _pausedVelocity = _body.linearVelocity;
            _body.collisionDetectionMode = CollisionDetectionMode.Discrete;
            _body.isKinematic = true;
        }

        public void Step(GlideInput input, Vector3 wind, float lift, float boost, float seconds)
        {
            if (_isSimulating == false || seconds <= 0f)
            {
                return;
            }

            ArcadeFlightForces forces = _dynamics.Evaluate(input, ToNumerics(_body.position),
                ToNumerics(_body.linearVelocity), ToNumerics(wind), lift, boost, seconds);
            _body.AddForce(ToUnity(forces.LinearAcceleration), ForceMode.Acceleration);
            _body.MoveRotation(ToUnity(forces.Attitude));
        }

        public void ApplyContact(FlockPass contact)
        {
            if (_isSimulating)
            {
                _dynamics.ApplyContact(contact, _body.linearVelocity.z);
            }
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

            return _dynamics.ReadState(ToNumerics(_body.position), ToNumerics(velocity));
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

        private static NumericsVector ToNumerics(Vector3 value)
        {
            return new NumericsVector(value.x, value.y, value.z);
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
