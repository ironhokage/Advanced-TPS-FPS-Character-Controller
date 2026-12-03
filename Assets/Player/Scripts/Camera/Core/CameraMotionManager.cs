using UnityEngine;

namespace Player.Scripts.Camera.Core
{
    /// <summary>Produces a small, smoothed positional head-bob offset for the active camera.</summary>
    public sealed class CameraMotionManager
    {
        private float _phase;
        private Vector3 _currentOffset;

        public Vector3 Evaluate(Vector3 planarVelocity, bool grounded, bool isFirstPerson,
            CameraMotionSettings settings, float deltaTime)
        {
            if (settings == null || !settings.EnableHeadBob ||
                (settings.FirstPersonOnly && !isFirstPerson) ||
                !grounded || planarVelocity.magnitude < settings.MovementThreshold)
            {
                var returnBlendSpeed = settings != null ? settings.BlendSpeed : 10f;
                _currentOffset = Vector3.Lerp(
                    _currentOffset, Vector3.zero,
                    1f - Mathf.Exp(-Mathf.Max(0f, returnBlendSpeed) * Mathf.Max(0f, deltaTime)));
                return _currentOffset;
            }

            var speedFactor = Mathf.Clamp01(planarVelocity.magnitude / 8f);
            _phase += Mathf.Max(0f, deltaTime) * Mathf.Max(0f, settings.Frequency) * Mathf.Lerp(0.65f, 1.35f, speedFactor) * Mathf.PI * 2f;

            var target = new Vector3(
                Mathf.Cos(_phase * 0.5f) * settings.HorizontalAmplitude,
                Mathf.Sin(_phase) * settings.VerticalAmplitude,
                0f);

            var blend = 1f - Mathf.Exp(-Mathf.Max(0f, settings.BlendSpeed) * Mathf.Max(0f, deltaTime));
            _currentOffset = Vector3.Lerp(_currentOffset, target, blend);
            return _currentOffset;
        }

        public void Reset()
        {
            _phase = 0f;
            _currentOffset = Vector3.zero;
        }
    }
}