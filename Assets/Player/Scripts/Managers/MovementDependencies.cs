using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using KinematicCharacterController;
using Player.Input;
using Player.Locomotion.Locomotion;
using Player.Managers.Interfaces;
using Player.Managers.Movement;
using Player.PlayerSettings.Movement;
using Player.PlayerSettings.Jump;
using Player.Scripts.PlayerSettings.Movement;
using Player.Scripts.Locomotion.Interface;
using UnityEngine;

namespace Player.Scripts.Managers
{
    /// <summary>Wires movement subsystems and translates input into character-relative or camera-relative movement.</summary>
    public class MovementDependencies : IMovementDependency, ICharacterMovementHandler
    {
        private readonly PlayerRunManager _runManager = new();
        private readonly PlayerJumpManager _jumpManager = new() { IsJumpActive = false };
        private readonly PlayerGroundMovementManager _groundMovementManager = new();
        private readonly PlayerInAirMovementManager _playerInAirMovementManager = new();
        private readonly CrouchManager _crouchManager = new();
        private readonly DashManager _dashManager = new();

        public bool IsRunning => _runManager.IsRunning;
        public bool IsJumpActive => _jumpManager.IsJumpActive;
        public bool IsCrouching => _crouchManager.IsCrouching;
        public bool IsDashing => _dashManager.IsDashing;
        public MovementSettings GroundMovementSettingsOverride { get; set; }
        public InAirMovementSettings InAirSettingsOverride { get; set; }
        public JumpSettings JumpSettingsOverride { get; set; }
        public CrouchSettings CrouchSettings { get; set; }
        public DashSettings DashSettings { get; set; }

        public KinematicCharacterMotor Motor { get; set; }
        public UniversalInputManager InputManager { get; set; }
        public bool IsActive { get; set; }

        private Vector2 _rawInput;
        private Vector3 _moveInputVector;
        private float _lastFpsYaw;
        private bool _wasInFps;
        private bool _dashInputHeld;

        public UniTask InitializeMovementDependencies(CancellationTokenSource ctx) =>
            InitializeMovementDependencies(ctx != null ? ctx.Token : CancellationToken.None);

        public async UniTask InitializeMovementDependencies(CancellationToken cancellationToken)
        {
            try
            {
                await _groundMovementManager.Initialize(cancellationToken, GroundMovementSettingsOverride);
                await _playerInAirMovementManager.Initialize(cancellationToken, InAirSettingsOverride);
                await _jumpManager.InitializeJumpSett(cancellationToken, JumpSettingsOverride);

                _jumpManager.Motor = Motor;
                _crouchManager.Initialize(Motor, CrouchSettings);
                _dashManager.Initialize(Motor, DashSettings);
                IsActive = true;
                _jumpManager.CanJump = Motor != null;
            }
            catch (OperationCanceledException)
            {
                IsActive = false;
                _jumpManager.CanJump = false;
                _groundMovementManager.ResetContext();
                _playerInAirMovementManager.ReleaseSettings();
                _jumpManager.ReleaseSettings();
                throw;
            }
            catch (Exception exception)
            {
                IsActive = false;
                _jumpManager.CanJump = false;
                _groundMovementManager.ResetContext();
                _playerInAirMovementManager.ReleaseSettings();
                _jumpManager.ReleaseSettings();
                Debug.LogException(exception);
                throw;
            }
        }

        public void UpdateRawInput()
        {
            _rawInput = InputManager != null
                ? Vector2.ClampMagnitude(InputManager.MoveInput, 1f)
                : Vector2.zero;
        }

        public void ComputeMovementInput(Vector3 charForward, Vector3 charRight, Vector3 charUp,
            Vector3 camForward, Vector3 camUp, bool isInFPS)
        {
            var up = charUp.sqrMagnitude > 0.0001f
                ? charUp.normalized
                : (camUp.sqrMagnitude > 0.0001f ? camUp.normalized : Vector3.up);

            var characterForward = Vector3.ProjectOnPlane(charForward, up);
            if (characterForward.sqrMagnitude < 0.0001f)
                characterForward = Vector3.ProjectOnPlane(Vector3.forward, up);
            if (characterForward.sqrMagnitude < 0.0001f)
                characterForward = Vector3.ProjectOnPlane(Vector3.right, up);
            characterForward.Normalize();

            var characterRight = Vector3.ProjectOnPlane(charRight, up);
            if (characterRight.sqrMagnitude < 0.0001f)
                characterRight = Vector3.Cross(up, characterForward);
            characterRight.Normalize();

            var cameraForward = Vector3.ProjectOnPlane(camForward, up);
            if (cameraForward.sqrMagnitude < 0.0001f)
                cameraForward = characterForward;
            cameraForward.Normalize();

            var cameraRight = Vector3.Cross(up, cameraForward).normalized;
            if (cameraRight.sqrMagnitude < 0.0001f)
                cameraRight = characterRight;

            var characterMove = characterForward * _rawInput.y + characterRight * _rawInput.x;
            var cameraMove = cameraForward * _rawInput.y + cameraRight * _rawInput.x;
            _moveInputVector = Vector3.ClampMagnitude(isInFPS ? characterMove : cameraMove, 1f);
        }

        public void UpdateCharacterRotation(float deltaTime, float deltaAngle, bool isInFps)
        {
            if (Motor == null)
                return;

            if (isInFps)
            {
                if (!_wasInFps)
                {
                    _lastFpsYaw = deltaAngle;
                    _wasInFps = true;
                    return;
                }

                var yawDelta = Mathf.DeltaAngle(_lastFpsYaw, deltaAngle);
                _lastFpsYaw = deltaAngle;
                if (Mathf.Abs(yawDelta) > 0.0001f)
                {
                    var yawRotation = Quaternion.AngleAxis(yawDelta, Motor.CharacterUp);
                    Motor.SetRotation(yawRotation * Motor.TransientRotation, bypassInterpolation: true);
                }
                return;
            }

            _wasInFps = false;
            if (_moveInputVector.sqrMagnitude <= 0.001f || deltaTime <= 0f)
                return;

            var targetRotation = Quaternion.LookRotation(_moveInputVector, Motor.CharacterUp);
            var blend = 1f - Mathf.Exp(-10f * deltaTime);
            Motor.SetRotation(Quaternion.Slerp(Motor.TransientRotation, targetRotation, blend), bypassInterpolation: true);
        }

        public void UpdateVelocity(ref Vector3 currentVelocity, bool isStableOnGround, float deltaTime, Vector3 up)
        {
            if (!IsActive)
                return;

            if (_dashManager.ApplyVelocity(ref currentVelocity, up))
            {
                _jumpManager.ApplyJumpForce(ref currentVelocity);
                return;
            }

            if (isStableOnGround)
            {
                _groundMovementManager.HandleGroundMovement(
                    ref currentVelocity,
                    _crouchManager.ModifyMovementInput(_moveInputVector));
            }
            else
            {
                _playerInAirMovementManager.HandleInAirMovement(ref currentVelocity, _moveInputVector, deltaTime);
            }

            _jumpManager.ApplyJumpForce(ref currentVelocity);
        }

        public void BeforeCharacterUpdate(float deltaTime)
        {
            if (!IsActive)
                return;

            _dashManager.BeforeCharacterUpdate(deltaTime);
            _crouchManager.BeforeCharacterUpdate();
            _jumpManager.UpdateJumpBuffer(deltaTime);
        }

        public void EnableDependency()
        {
            if (InputManager == null)
                return;

            InputManager.OnJumpTriggered += OnJumpPressed;
            InputManager.OnJumpReleased += _jumpManager.HandleJumpReleased;
            InputManager.OnRunStarted += OnRunStarted;
            InputManager.OnRunStopped += _runManager.HandleRunReleased;
            InputManager.OnCrouchTriggered += OnCrouchPressed;
            InputManager.OnCrouchReleased += _crouchManager.HandleCrouchReleased;
            InputManager.OnDashTriggered += OnDashPressed;
            InputManager.OnDashReleased += OnDashReleased;
        }

        public void DisableDependency()
        {
            if (InputManager != null)
            {
                InputManager.OnJumpTriggered -= OnJumpPressed;
                InputManager.OnJumpReleased -= _jumpManager.HandleJumpReleased;
                InputManager.OnRunStarted -= OnRunStarted;
                InputManager.OnRunStopped -= _runManager.HandleRunReleased;
                InputManager.OnCrouchTriggered -= OnCrouchPressed;
                InputManager.OnCrouchReleased -= _crouchManager.HandleCrouchReleased;
                InputManager.OnDashTriggered -= OnDashPressed;
                InputManager.OnDashReleased -= OnDashReleased;
            }

            _runManager.HandleRunReleased();
            _crouchManager.HandleCrouchReleased();
            _dashInputHeld = false;
            _dashManager.Cancel();
        }

        public void Reset()
        {
            DisableDependency();
            IsActive = false;
            _jumpManager.CanJump = false;
            _groundMovementManager.ResetContext();
            _playerInAirMovementManager.ReleaseSettings();
            _jumpManager.ReleaseSettings();
            _crouchManager.Reset();
            _dashManager.Reset();
        }

        private void OnJumpPressed()
        {
            _dashManager.Cancel();
            _jumpManager.HandleJumpPressed();
        }

        private void OnCrouchPressed()
        {
            if (IsActive)
                _crouchManager.HandleCrouchPressed();
        }

        private void OnDashPressed()
        {
            // A dash is a press-edge action: holding the button must never queue
            // another dash when the current dash/cooldown finishes.
            if (_dashInputHeld)
                return;

            _dashInputHeld = true;
            if (IsActive && Motor != null)
                _dashManager.TryStart(_moveInputVector, Motor.GroundingStatus.IsStableOnGround);
        }

        private void OnDashReleased()
        {
            _dashInputHeld = false;
        }

        private void OnRunStarted()
        {
            if (IsActive)
                _runManager.HandleRunPressed(_rawInput.y);
        }

        public MovementSettings MovementSettings
        {
            get => _groundMovementManager.Settings;
            set => _groundMovementManager.Settings = value;
        }
    }
}