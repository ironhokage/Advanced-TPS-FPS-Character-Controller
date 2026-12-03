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
    /// <summary>
    /// Wires the movement subsystems together and translates player input into
    /// character-relative or camera-relative movement.
    /// </summary>
    public class MovementDependencies : IMovementDependency, ICharacterMovementHandler
    {
        private readonly PlayerRunManager _runManager = new();
        private readonly PlayerJumpManager _jumpManager = new() { IsJumpActive = false };
        private readonly PlayerGroundMovementManager _groundMovementManager = new();
        private readonly PlayerInAirMovementManager _playerInAirMovementManager = new();
        private readonly CrouchSlideManager _crouchSlideManager = new();
        private readonly DashManager _dashManager = new();
        private readonly SwimmingManager _swimmingManager = new();

        public bool IsRunning => _runManager.IsRunning;
        public bool IsJumpActive => _jumpManager.IsJumpActive;
        public bool IsCrouching => _crouchSlideManager.IsCrouching;
        public bool IsSliding => _crouchSlideManager.IsSliding;
        public bool IsDashing => _dashManager.IsDashing;
        public bool IsSwimming => _swimmingManager.IsSwimming;
        public MovementSettings GroundMovementSettingsOverride { get; set; }
        public InAirMovementSettings InAirSettingsOverride { get; set; }
        public JumpSettings JumpSettingsOverride { get; set; }
        public CrouchSlideSettings StanceSettings { get; set; }
        public DashSettings DashSettings { get; set; }

        public KinematicCharacterMotor Motor { get; set; }
        public UniversalInputManager InputManager { get; set; }
        public bool IsActive { get; set; }

        private Vector2 _rawInput;
        private Vector3 _moveInputVector;
        private float _lastFpsYaw;
        private bool _wasInFps;

        public async UniTask InitializeMovementDependencies(CancellationToken cancellationToken)
        {
            try
            {
                await _groundMovementManager.Initialize(cancellationToken, GroundMovementSettingsOverride);
                await _playerInAirMovementManager.Initialize(cancellationToken, InAirSettingsOverride);
                await _jumpManager.InitializeJumpSett(cancellationToken, JumpSettingsOverride);

                _jumpManager.Motor = Motor;
                _crouchSlideManager.Initialize(Motor, StanceSettings);
                _dashManager.Initialize(Motor, DashSettings);
                _swimmingManager.Initialize(Motor);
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
            catch (Exception e)
            {
                IsActive = false;
                _jumpManager.CanJump = false;
                _groundMovementManager.ResetContext();
                _playerInAirMovementManager.ReleaseSettings();
                _jumpManager.ReleaseSettings();
                Debug.LogException(e);
                throw;
            }
        }

        public void UpdateRawInput()
        {
            _rawInput = InputManager != null
                ? Vector2.ClampMagnitude(InputManager.MoveInput, 1f)
                : Vector2.zero;
        }

        public void ComputeMovementInput(
            Vector3 charForward,
            Vector3 charRight,
            Vector3 charUp,
            Vector3 camForward,
            Vector3 camUp,
            bool isInFPS)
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

            if (charRight.sqrMagnitude > 0.0001f &&
                Vector3.Dot(characterRight, charRight) < 0f)
            {
                characterRight = -characterRight;
            }

            var cameraForward = Vector3.ProjectOnPlane(camForward, up);
            if (cameraForward.sqrMagnitude < 0.0001f)
                cameraForward = characterForward;
            cameraForward.Normalize();

            var cameraRight = Vector3.Cross(up, cameraForward).normalized;
            if (cameraRight.sqrMagnitude < 0.0001f)
                cameraRight = characterRight;

            var characterMove = characterForward * _rawInput.y + characterRight * _rawInput.x;
            var cameraMove = cameraForward * _rawInput.y + cameraRight * _rawInput.x;

            _moveInputVector = Vector3.ClampMagnitude(
                isInFPS ? characterMove : cameraMove,
                1f);
        }

        /// <summary>
        /// In first person, deltaAngle is the camera's absolute target yaw.
        /// Apply only the change since the previous frame; applying the absolute
        /// yaw every frame compounds rotation and causes continuous drift.
        /// </summary>
        public void UpdateCharacterRotation(float deltaTime, float deltaAngle, bool isInFps)
        {
            if (Motor == null)
                return;

            if (isInFps)
            {
                // Establish a baseline on entering FPS so switching camera modes
                // does not cause a sudden rotation jump.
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
                    Motor.SetRotation(
                        yawRotation * Motor.TransientRotation,
                        bypassInterpolation: true);
                }

                return;
            }

            _wasInFps = false;

            if (_moveInputVector.sqrMagnitude <= 0.001f || deltaTime <= 0f)
                return;

            var targetRotation = Quaternion.LookRotation(_moveInputVector, Motor.CharacterUp);
            var blend = 1f - Mathf.Exp(-10f * deltaTime);
            var smoothedRotation = Quaternion.Slerp(
                Motor.TransientRotation,
                targetRotation,
                blend);

            Motor.SetRotation(smoothedRotation, bypassInterpolation: true);
        }

        public void UpdateVelocity(
            ref Vector3 currentVelocity,
            bool isStableOnGround,
            float deltaTime,
            Vector3 up)
        {
            if (!IsActive)
                return;

            if (_swimmingManager.IsSwimming)
            {
                _dashManager.Cancel();
                _crouchSlideManager.CancelSlide();
                _swimmingManager.ApplyVelocity(ref currentVelocity, _moveInputVector, deltaTime);
                return;
            }

            if (_dashManager.ApplyVelocity(ref currentVelocity, up))
            {
                _jumpManager.ApplyJumpForce(ref currentVelocity);
                return;
            }

            if (isStableOnGround)
            {
                if (!_crouchSlideManager.ApplySlideVelocity(
                        ref currentVelocity, _moveInputVector, deltaTime, up))
                {
                    _groundMovementManager.HandleGroundMovement(
                        ref currentVelocity,
                        _crouchSlideManager.ModifyMovementInput(_moveInputVector));
                }
            }
            else
            {
                _crouchSlideManager.CancelSlide();
                _playerInAirMovementManager.HandleInAirMovement(
                    ref currentVelocity,
                    _moveInputVector,
                    deltaTime);
            }

            _jumpManager.ApplyJumpForce(ref currentVelocity);
        }

        public void BeforeCharacterUpdate(float deltaTime)
        {
            if (!IsActive)
                return;

            _swimmingManager.UpdateVolume();
            if (_swimmingManager.IsSwimming)
            {
                _dashManager.Cancel();
                _crouchSlideManager.CancelSlide();
                _crouchSlideManager.HandleCrouchReleased();
                _jumpManager.CancelPendingJump();
            }

            _dashManager.BeforeCharacterUpdate(deltaTime);
            _crouchSlideManager.BeforeCharacterUpdate(deltaTime);

            // Jump input is repurposed as an upward swim stroke while in water.
            // Do not advance or consume a previously buffered ground jump here.
            if (!_swimmingManager.IsSwimming)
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
            InputManager.OnCrouchReleased += _crouchSlideManager.HandleCrouchReleased;
            InputManager.OnDashTriggered += OnDashPressed;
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
                InputManager.OnCrouchReleased -= _crouchSlideManager.HandleCrouchReleased;
                InputManager.OnDashTriggered -= OnDashPressed;
            }

            _runManager.HandleRunReleased();
            _crouchSlideManager.HandleCrouchReleased();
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
            _crouchSlideManager.Reset();
            _dashManager.Reset();
            _swimmingManager.Reset();
        }

        private void OnJumpPressed()
        {
            if (_swimmingManager.IsSwimming)
            {
                _swimmingManager.RequestVerticalStroke(1f);
                return;
            }

            _dashManager.Cancel();

            if (_crouchSlideManager.IsSliding &&
                _jumpManager.Settings != null &&
                !_jumpManager.Settings.AllowJumpingWhenSliding)
                return;

            _jumpManager.HandleJumpPressed();
        }

        private void OnCrouchPressed()
        {
            if (!IsActive)
                return;

            if (_swimmingManager.IsSwimming)
            {
                _swimmingManager.RequestVerticalStroke(-1f);
                return;
            }

            _crouchSlideManager.HandleCrouchPressed(_runManager.IsRunning);
        }

        private void OnDashPressed()
        {
            if (!IsActive || _swimmingManager.IsSwimming || Motor == null)
                return;

            _dashManager.TryStart(_moveInputVector, Motor.GroundingStatus.IsStableOnGround);
        }

        private void OnRunStarted()
        {
            if (!IsActive)
                return;

            _runManager.HandleRunPressed(_rawInput.y);
        }

        public MovementSettings MovementSettings
        {
            get => _groundMovementManager.Settings;
            set => _groundMovementManager.Settings = value;
        }
    }
}