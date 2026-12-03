using KinematicCharacterController;
using UnityEngine;

namespace Player.Managers.Movement
{
    /// <summary>Applies water movement while the motor's capsule center is inside a SwimmingVolume.</summary>
    public sealed class SwimmingManager
    {
        private KinematicCharacterMotor _motor;
        private SwimmingVolume _activeVolume;
        private float _strokeDirection;
        private float _strokeRemaining;

        public bool IsSwimming => _activeVolume != null;

        public void Initialize(KinematicCharacterMotor motor)
        {
            _motor = motor;
        }

        public void UpdateVolume()
        {
            if (_motor == null || _motor.Capsule == null)
            {
                _activeVolume = null;
                return;
            }

            _activeVolume = SwimmingVolume.FindContaining(_motor.Capsule.bounds.center);
            if (_activeVolume == null)
            {
                _strokeRemaining = 0f;
                _strokeDirection = 0f;
            }
        }

        public void RequestVerticalStroke(float direction)
        {
            if (!IsSwimming)
                return;

            _strokeDirection = Mathf.Sign(direction);
            _strokeRemaining = 0.18f;
        }

        public bool ApplyVelocity(ref Vector3 velocity, Vector3 moveInput, float deltaTime)
        {
            if (_activeVolume == null)
                return false;

            var up = _activeVolume.WaterUp;
            var planarVelocity = Vector3.ProjectOnPlane(velocity, up);
            var verticalVelocity = Vector3.Dot(velocity, up);
            var targetPlanarVelocity = Vector3.ProjectOnPlane(moveInput, up) * _activeVolume.SwimSpeed;
            var blend = 1f - Mathf.Exp(-Mathf.Max(0f, _activeVolume.Acceleration) * Mathf.Max(0f, deltaTime));

            planarVelocity = Vector3.Lerp(planarVelocity, targetPlanarVelocity, blend);
            planarVelocity *= 1f / (1f + Mathf.Max(0f, _activeVolume.WaterDrag) * Mathf.Max(0f, deltaTime));

            var depth = Vector3.Dot(_activeVolume.SurfacePoint - _motor.Capsule.bounds.center, up);
            var targetVerticalSpeed = Mathf.Clamp(
                depth * _activeVolume.Buoyancy,
                -_activeVolume.VerticalSwimSpeed,
                _activeVolume.VerticalSwimSpeed);

            if (_strokeRemaining > 0f)
            {
                targetVerticalSpeed = _strokeDirection * _activeVolume.VerticalSwimSpeed;
                _strokeRemaining = Mathf.Max(0f, _strokeRemaining - Mathf.Max(0f, deltaTime));
            }

            verticalVelocity = Mathf.Lerp(verticalVelocity, targetVerticalSpeed, blend);
            velocity = planarVelocity + up * verticalVelocity;
            return true;
        }

        public void Reset()
        {
            _activeVolume = null;
            _strokeDirection = 0f;
            _strokeRemaining = 0f;
            _motor = null;
        }
    }
}