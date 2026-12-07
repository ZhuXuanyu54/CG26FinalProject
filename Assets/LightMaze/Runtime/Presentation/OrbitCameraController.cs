using UnityEngine;

namespace LightMaze.Presentation
{
    [RequireComponent(typeof(Camera))]
    public sealed class OrbitCameraController : MonoBehaviour
    {
        private Vector3 _focusPoint = new Vector3(0f, 0.25f, 0.1f);
        private float _yaw = 0f;
        private float _pitch = 47f;
        private float _distance = 19.6f;

        private float _targetYaw = 0f;
        private float _targetPitch = 47f;
        private float _targetDistance = 19.6f;
        private bool _topDownMode;
        private float _shakeTrauma;
        private Vector3 _lastMousePos;
        private bool _orbitDragging;

        public bool IsTopDownMode => _topDownMode;

        public void Configure(Vector3 focusPoint, float yawDegrees, float pitchDegrees, float distance)
        {
            _focusPoint = focusPoint;
            _yaw = _targetYaw = yawDegrees;
            _pitch = _targetPitch = pitchDegrees;
            _distance = _targetDistance = distance;
            _topDownMode = false;
            ApplyCameraPose(Vector3.zero);
        }

        public void ToggleTopDownMode()
        {
            _topDownMode = !_topDownMode;
            if (_topDownMode)
            {
                _targetYaw = 0f;
                _targetPitch = 86f;
                _targetDistance = 19.2f;
            }
            else
            {
                _targetYaw = 0f;
                _targetPitch = 47f;
                _targetDistance = 19.6f;
            }
        }

        public void AddShake(float trauma)
        {
            _shakeTrauma = Mathf.Clamp01(_shakeTrauma + trauma);
        }

        private void LateUpdate()
        {
            if (Input.GetKeyDown(KeyCode.V))
            {
                ToggleTopDownMode();
            }

            if (Input.GetMouseButtonDown(1))
            {
                _orbitDragging = true;
                _lastMousePos = Input.mousePosition;
            }
            else if (Input.GetMouseButtonUp(1))
            {
                _orbitDragging = false;
            }

            if (_orbitDragging && Input.GetMouseButton(1))
            {
                Vector3 delta = Input.mousePosition - _lastMousePos;
                _lastMousePos = Input.mousePosition;
                _targetYaw += delta.x * 0.28f;
                _targetPitch = Mathf.Clamp(_targetPitch - delta.y * 0.22f, 22f, 87f);
                _topDownMode = _targetPitch > 80f;
            }

            float dt = Time.unscaledDeltaTime;
            float lerpFactor = 1f - Mathf.Exp(-12f * dt);
            _yaw = Mathf.LerpAngle(_yaw, _targetYaw, lerpFactor);
            _pitch = Mathf.Lerp(_pitch, _targetPitch, lerpFactor);
            _distance = Mathf.Lerp(_distance, _targetDistance, lerpFactor);

            Vector3 shakeOffset = Vector3.zero;
            if (_shakeTrauma > 0.001f)
            {
                float power = _shakeTrauma * _shakeTrauma * 0.28f;
                shakeOffset = new Vector3(
                    (Mathf.PerlinNoise(Time.unscaledTime * 28f, 0f) - 0.5f) * power,
                    (Mathf.PerlinNoise(0f, Time.unscaledTime * 28f) - 0.5f) * power,
                    0f);
                _shakeTrauma = Mathf.Max(0f, _shakeTrauma - dt * 1.9f);
            }

            ApplyCameraPose(shakeOffset);
        }

        private void ApplyCameraPose(Vector3 shakeOffset)
        {
            Quaternion rot = Quaternion.Euler(_pitch, _yaw, 0f);
            Vector3 offset = rot * (Vector3.back * _distance);
            transform.position = _focusPoint + offset + shakeOffset;
            transform.LookAt(_focusPoint + shakeOffset * 0.35f, Vector3.up);
        }
    }
}
