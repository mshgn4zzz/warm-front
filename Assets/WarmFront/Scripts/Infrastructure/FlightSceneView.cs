using System;
using UnityEngine;
using WarmFront.Domain;

namespace WarmFront.Infrastructure
{
    public class FlightSceneView
    {
        private const float WingFoldDegrees = 72f;
        private const float MaximumBankDegrees = 26f;
        private const float MaximumPitchDegrees = 18f;
        private const float CameraSnapResponse = 5.7f;

        private readonly Transform _craft;
        private readonly Transform _leftWing;
        private readonly Transform _rightWing;
        private readonly Camera _camera;
        private readonly Quaternion _leftRest;
        private readonly Quaternion _rightRest;
        private readonly float _defaultFieldOfView;

        private float _shakeTime;

        public FlightSceneView(Transform craft, Transform leftWing, Transform rightWing, Camera camera)
        {
            _craft = craft;
            _leftWing = leftWing;
            _rightWing = rightWing;
            _camera = camera;
            _leftRest = leftWing.localRotation;
            _rightRest = rightWing.localRotation;
            _defaultFieldOfView = camera.fieldOfView;
        }

        public void Render(FlightState state, float seconds, bool isSnap)
        {
            if (isSnap)
            {
                _shakeTime = 0f;
            }

            _shakeTime += seconds;
            Vector3 position = new(state.Position.X, state.Position.Y, state.Position.Z);
            float verticalAngle = Mathf.Atan2(-state.Velocity.Y, state.Speed) * Mathf.Rad2Deg;
            float preferredPitch = Mathf.Lerp(verticalAngle, state.Pitch * MaximumPitchDegrees, 0.30f);
            float pitch = Mathf.Clamp(preferredPitch, -MaximumPitchDegrees, MaximumPitchDegrees);
            float yaw = Mathf.Atan2(state.Velocity.X, state.Speed) * Mathf.Rad2Deg * 0.5f;
            _craft.SetPositionAndRotation(position, Quaternion.Euler(pitch, yaw, -state.Bank * MaximumBankDegrees));
            RenderWings(state);

            float boost = Mathf.InverseLerp(30f, 52f, state.Speed);
            Vector3 followOffset = new(-state.Bank * 1.7f, 5.65f + boost * 0.6f, -18.2f - boost * 2.0f);
            Vector3 cameraGoal = position + followOffset;
            Vector3 lookAt = position + new Vector3(state.Bank * 4f, 1.1f, 27f);
            float blend = 1f - MathF.Exp(-CameraSnapResponse * seconds);
            if (isSnap)
            {
                blend = 1f;
            }

            Transform cameraTransform = _camera.transform;
            cameraTransform.position = Vector3.Lerp(cameraTransform.position, cameraGoal, blend);
            Quaternion facing = Quaternion.LookRotation(lookAt - cameraTransform.position, Vector3.up);
            cameraTransform.rotation = Quaternion.Slerp(cameraTransform.rotation, facing, blend);
            _camera.fieldOfView = Mathf.Lerp(_camera.fieldOfView, _defaultFieldOfView + boost * 9f, blend);
        }

        private void RenderWings(FlightState state)
        {
            float fold = state.WingFold * WingFoldDegrees;
            float pressure = Mathf.InverseLerp(34f, 52f, state.Speed) * (1f - state.WingFold * 0.55f);
            float tremor = pressure * Mathf.Sin(_shakeTime * 49f) * 2.15f;
            _leftWing.localRotation = _leftRest * Quaternion.Euler(0f, -fold, tremor);
            _rightWing.localRotation = _rightRest * Quaternion.Euler(0f, fold, -tremor);
        }
    }
}
