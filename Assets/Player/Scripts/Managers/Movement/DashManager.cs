using UnityEngine;

namespace Player.Managers.Movement
{
    /// <summary>Short, cooldown-limited dash that leaves gravity and vertical velocity ownership to the movement system.</summary>
    public sealed class DashManager
    {
        private KinematicCharacterController.KinematicCharacterMotor _motor;
        private DashSettings _settings;
        private Vector3 _direction;
        private float _remainingDuration;
        private float _cooldownRemaining;

        public bool IsDashing { get; private set; }

        public void Initialize(KinematicCharacterController.KinematicCharacterMotor motor, DashSettings settings)
        {
            _motor = motor;
            _settings = settings ?? new DashSettings();
        }

        public bool TryStart(Vector3 movementInput, bool isStableOnGround)
        {
            if (_motor == null || _settings == null || IsDashing || _cooldownRemaining > 0f)
                return false;

            if (!isStableOnGround && !_settings.AllowAirDash)
                return false;

            var up = _motor.CharacterUp;
            var direction = Vector3.ProjectOnPlane(movementInput, up);
            if (direction.sqrMagnitude <= 0.0001f)
                direction = Vector3.ProjectOnPlane(_motor.CharacterForward, up);

            if (direction.sqrMagnitude <= 0.0001f)
                return false;

            _direction = direction.normalized;
            _remainingDuration = Mathf.Max(0.01f, _settings.DashDuration);
            _cooldownRemaining = _remainingDuration + Mathf.Max(0f, _settings.Cooldown);
            IsDashing = true;
            return true;
        }

        public void BeforeCharacterUpdate(float deltaTime)
        {
            var elapsed = Mathf.Max(0f, deltaTime);
            _cooldownRemaining = Mathf.Max(0f, _cooldownRemaining - elapsed);

            if (!IsDashing)
                return;

            _remainingDuration -= elapsed;
            if (_remainingDuration <= 0f)
                IsDashing = false;
        }

        public bool ApplyVelocity(ref Vector3 velocity, Vector3 up)
        {
            if (!IsDashing || _settings == null)
                return false;

            var verticalVelocity = _settings.PreserveVerticalVelocity
                ? Vector3.Project(velocity, up)
                : Vector3.zero;

            velocity = _direction * Mathf.Max(0f, _settings.DashSpeed) + verticalVelocity;
            return true;
        }

        public void Cancel()
        {
            IsDashing = false;
            _remainingDuration = 0f;
        }

        public void Reset()
        {
            Cancel();
            _cooldownRemaining = 0f;
            _motor = null;
        }
    }
}