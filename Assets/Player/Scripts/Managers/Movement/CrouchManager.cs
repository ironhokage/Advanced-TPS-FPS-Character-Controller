using KinematicCharacterController;
using Player.Testing.Math;
using UnityEngine;

namespace Player.Managers.Movement
{
    /// <summary>
    /// Owns the crouched capsule dimensions and safely restores standing height.
    /// KCC remains the sole authority that resolves character collisions.
    /// </summary>
    public sealed class CrouchManager
    {
        private readonly Collider[] _overlapBuffer = new Collider[32];
        private KinematicCharacterMotor _motor;
        private CrouchSettings _settings;
        private float _standingRadius;
        private float _standingHeight;
        private float _standingYOffset;
        private float _crouchedHeight;
        private bool _crouchHeld;
        private bool _standRequested;

        public bool IsCrouching { get; private set; }

        public void Initialize(KinematicCharacterMotor motor, CrouchSettings settings)
        {
            _motor = motor;
            _settings = settings ?? new CrouchSettings();

            if (_motor == null || _motor.Capsule == null)
            {
                Debug.LogWarning("Crouching is disabled because the KCC motor capsule is not initialized.");
                _motor = null;
                return;
            }

            _standingRadius = _motor.Capsule.radius;
            _standingHeight = _motor.Capsule.height;
            _standingYOffset = _motor.Capsule.center.y;
            _crouchedHeight = MovementMath.CalculateCrouchHeight(
                _standingHeight, _standingRadius, _settings.CrouchHeightRatio);
        }

        public void HandleCrouchPressed()
        {
            if (_motor == null || _settings == null)
                return;

            _crouchHeld = true;
            _standRequested = false;
            SetCrouched(true);
        }

        public void HandleCrouchReleased()
        {
            _crouchHeld = false;
            _standRequested = true;
            TryStand();
        }

        public void BeforeCharacterUpdate()
        {
            if (_standRequested && !_crouchHeld)
                TryStand();
        }

        public Vector3 ModifyMovementInput(Vector3 input)
        {
            if (!IsCrouching || _settings == null)
                return input;

            return input * Mathf.Clamp01(_settings.CrouchMovementMultiplier);
        }

        public void Reset()
        {
            _crouchHeld = false;
            _standRequested = IsCrouching;
            if (IsCrouching)
                TryStand();
            _motor = null;
        }

        private void SetCrouched(bool crouched)
        {
            if (_motor == null)
                return;

            if (IsCrouching == crouched)
            {
                if (!crouched)
                    _standRequested = false;
                return;
            }

            if (crouched)
            {
                var crouchedYOffset = _standingYOffset - ((_standingHeight - _crouchedHeight) * 0.5f);
                _motor.SetCapsuleDimensions(_standingRadius, _crouchedHeight, crouchedYOffset);
                IsCrouching = true;
                return;
            }

            if (!CanFitStandingCapsule())
            {
                IsCrouching = true;
                _standRequested = true;
                return;
            }

            _motor.SetCapsuleDimensions(_standingRadius, _standingHeight, _standingYOffset);
            IsCrouching = false;
            _standRequested = false;
        }

        private void TryStand()
        {
            if (!_standRequested || _motor == null)
                return;
            SetCrouched(false);
        }

        private bool CanFitStandingCapsule()
        {
            var up = _motor.CharacterUp.sqrMagnitude > 0.0001f
                ? _motor.CharacterUp.normalized
                : Vector3.up;
            var center = _motor.transform.TransformPoint(new Vector3(0f, _standingYOffset, 0f));
            var hemisphereOffset = Mathf.Max(0f, (_standingHeight * 0.5f) - _standingRadius);
            var bottom = center - up * hemisphereOffset;
            var top = center + up * hemisphereOffset;
            var hitCount = Physics.OverlapCapsuleNonAlloc(
                bottom, top, _standingRadius, _overlapBuffer,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

            if (hitCount >= _overlapBuffer.Length)
                return false;

            for (var i = 0; i < hitCount; i++)
            {
                var hit = _overlapBuffer[i];
                if (hit == null || hit == _motor.GroundingStatus.GroundCollider)
                    continue;
                if (hit.transform == _motor.transform || hit.transform.IsChildOf(_motor.transform))
                    continue;
                return false;
            }

            return true;
        }
    }
}