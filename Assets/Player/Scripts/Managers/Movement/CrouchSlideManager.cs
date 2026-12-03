using Player.Testing.Math;
using KinematicCharacterController;
using UnityEngine;

namespace Player.Managers.Movement
{
    /// <summary>
    /// Owns the character's crouched capsule dimensions and momentum-based slide.
    /// The KCC motor remains the sole authority that resolves character collisions.
    /// </summary>
    public sealed class CrouchSlideManager
    {
        private readonly Collider[] _overlapBuffer = new Collider[32];
        private KinematicCharacterMotor _motor;
        private CrouchSlideSettings _settings;
        private float _standingRadius;
        private float _standingHeight;
        private float _standingYOffset;
        private float _crouchedHeight;
        private float _slideTimeRemaining;
        private bool _crouchHeld;
        private bool _standRequested;
        private Vector3 _slideDirection;

        public bool IsCrouching { get; private set; }
        public bool IsSliding { get; private set; }

        public void Initialize(KinematicCharacterMotor motor, CrouchSlideSettings settings)
        {
            _motor = motor;
            _settings = settings ?? new CrouchSlideSettings();

            if (_motor == null || _motor.Capsule == null)
            {
                Debug.LogWarning("Crouch/slide is disabled because the KCC motor capsule is not initialized.");
                _motor = null;
                return;
            }

            _standingRadius = _motor.Capsule.radius;
            _standingHeight = _motor.Capsule.height;
            _standingYOffset = _motor.Capsule.center.y;
            _crouchedHeight = MovementMath.CalculateCrouchHeight(
                _standingHeight, _standingRadius, _settings.CrouchHeightRatio);
        }

        public void HandleCrouchPressed(bool isRunning)
        {
            if (_motor == null || _settings == null)
                return;

            _crouchHeld = true;
            _standRequested = false;
            SetCrouched(true);

            var planarVelocity = Vector3.ProjectOnPlane(_motor.Velocity, _motor.CharacterUp);
            if (_settings.EnableSlide && isRunning &&
                planarVelocity.magnitude >= Mathf.Max(0f, _settings.MinimumSlideStartSpeed))
            {
                IsSliding = true;
                _slideTimeRemaining = Mathf.Max(0.1f, _settings.MaximumSlideDuration);
                _slideDirection = planarVelocity.normalized;
            }
        }

        public void HandleCrouchReleased()
        {
            _crouchHeld = false;
            IsSliding = false;
            _standRequested = true;
            TryStand();
        }

        public void BeforeCharacterUpdate(float deltaTime)
        {
            if (IsSliding)
            {
                _slideTimeRemaining -= Mathf.Max(0f, deltaTime);
                var planarSpeed = _motor != null
                    ? Vector3.ProjectOnPlane(_motor.Velocity, _motor.CharacterUp).magnitude
                    : 0f;

                if (_slideTimeRemaining <= 0f || planarSpeed <= _settings.SlideStopSpeed)
                    IsSliding = false;
            }

            if (_standRequested && !_crouchHeld && !IsSliding)
                TryStand();
        }

        public Vector3 ModifyMovementInput(Vector3 input)
        {
            if (!IsCrouching || IsSliding || _settings == null)
                return input;

            return input * Mathf.Clamp01(_settings.CrouchMovementMultiplier);
        }

        /// <summary>Returns true when the slide system supplied the grounded planar velocity.</summary>
        public bool ApplySlideVelocity(ref Vector3 velocity, Vector3 input, float deltaTime, Vector3 up)
        {
            if (!IsSliding || _motor == null || _settings == null)
                return false;

            var verticalVelocity = Vector3.Project(velocity, up);
            var planarVelocity = Vector3.ProjectOnPlane(velocity, up);
            var speed = MovementMath.CalculateSlideSpeed(
                planarVelocity.magnitude, _settings.SlideFriction, deltaTime);

            if (speed <= _settings.SlideStopSpeed)
            {
                IsSliding = false;
                return false;
            }

            _slideDirection = MovementMath.CalculateSteeredDirection(
                _slideDirection, input, _settings.SlideSteeringDegreesPerSecond, deltaTime, up);

            var groundNormal = _motor.GroundingStatus.GroundNormal;
            if (groundNormal.sqrMagnitude > 0.0001f)
                _slideDirection = Vector3.ProjectOnPlane(_slideDirection, groundNormal).normalized;

            if (_slideDirection.sqrMagnitude <= 0.0001f)
                _slideDirection = planarVelocity.normalized;

            velocity = _slideDirection * speed + verticalVelocity;
            return true;
        }

        public void CancelSlide()
        {
            IsSliding = false;
        }

        public void Reset()
        {
            _crouchHeld = false;
            IsSliding = false;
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

            // If the buffer fills, conservatively refuse to stand rather than risk clipping.
            if (hitCount >= _overlapBuffer.Length)
                return false;

            for (var i = 0; i < hitCount; i++)
            {
                var hit = _overlapBuffer[i];
                if (hit == null)
                    continue;

                if (hit == _motor.GroundingStatus.GroundCollider)
                    continue;

                if (hit.transform == _motor.transform || hit.transform.IsChildOf(_motor.transform))
                    continue;

                return false;
            }

            return true;
        }
    }
}