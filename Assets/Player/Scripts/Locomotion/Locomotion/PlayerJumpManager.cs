using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using KinematicCharacterController;
using Player.Managers.Interfaces;
using Player.PlayerSettings.Jump;
using Player.Testing.Math;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace Player.Locomotion.Locomotion
{
    /// <summary>
    /// Handles jump input, buffered takeoff, coyote time and vertical velocity application.
    /// </summary>
    public class PlayerJumpManager : IJump
    {
        public JumpSettings Settings { get; set; }
        private UnityEngine.ResourceManagement.AsyncOperations.AsyncOperationHandle<JumpSettings> _settingsHandle;
        private bool _hasSettingsHandle;
        public KinematicCharacterMotor Motor { get; set; }

        public bool IsJumpActive;
        private float _velocityTakeoff;
        private float _jumpBufferCounter;
        private float _coyoteTimeCounter;

        public bool CanJump;

        public async UniTask<JumpSettings> InitializeJumpSett(
            CancellationToken cancellationToken = default,
            JumpSettings settingsOverride = null)
        {
            if (settingsOverride != null)
            {
                Settings = settingsOverride;
                IsJumpActive = false;
                _jumpBufferCounter = 0f;
                _coyoteTimeCounter = 0f;
                return Settings;
            }

            try
            {
                _settingsHandle = Addressables.LoadAssetAsync<JumpSettings>("JumpSettings");
                _hasSettingsHandle = true;
                Settings = await _settingsHandle.ToUniTask(cancellationToken: cancellationToken);

                if (Settings == null)
                    throw new InvalidOperationException("Addressable 'JumpSettings' resolved to null.");

                IsJumpActive = false;
                _jumpBufferCounter = 0f;
                _coyoteTimeCounter = 0f;
                return Settings;
            }
            catch (OperationCanceledException)
            {
                ReleaseSettings();
                throw;
            }
            catch (Exception exception)
            {
                ReleaseSettings();
                Debug.LogException(exception);
                throw;
            }
        }

        public void ReleaseSettings()
        {
            Settings = null;
            CanJump = false;
            IsJumpActive = false;
            _jumpBufferCounter = 0f;
            _coyoteTimeCounter = 0f;

            if (!_hasSettingsHandle)
                return;

            if (_settingsHandle.IsValid())
                Addressables.Release(_settingsHandle);

            _hasSettingsHandle = false;
        }

        public void HandleJumpPressed()
        {
            if (!CanJump || Settings == null)
                return;

            if (Motor == null)
            {
                Debug.LogError($"{nameof(PlayerJumpManager)}.{nameof(HandleJumpPressed)}: Motor is null");
                return;
            }

            if (Motor.GroundingStatus.IsStableOnGround || MovementMath.IsWithinCoyoteWindow(_coyoteTimeCounter))
            {
                BeginJump();
            }
            else
            {
                _jumpBufferCounter = Mathf.Max(0f, Settings.JumpBufferTime);
            }
        }

        public void HandleJumpReleased()
        {
            // Variable-height jumping remains a separate movement experiment.
        }

        /// <summary>Clears queued or active jumps when another movement mode takes ownership.</summary>
        public void CancelPendingJump()
        {
            IsJumpActive = false;
            _velocityTakeoff = 0f;
            _jumpBufferCounter = 0f;
            _coyoteTimeCounter = 0f;
        }

        public void ApplyJumpForce(ref Vector3 currentVelocity)
        {
            if (!IsJumpActive || Motor == null || Settings == null)
                return;

            Motor.ForceUnground(0f);

            var currentVerticalSpeed = Vector3.Dot(currentVelocity, Motor.CharacterUp);
            var targetVerticalSpeed = Mathf.Max(currentVerticalSpeed, _velocityTakeoff);
            var jumpVelocityDifference = Motor.CharacterUp * (targetVerticalSpeed - currentVerticalSpeed);
            currentVelocity += jumpVelocityDifference;

            IsJumpActive = false;
            _jumpBufferCounter = 0f;
            _coyoteTimeCounter = 0f;
        }

        public void UpdateJumpBuffer(float delta)
        {
            if (Motor == null || Settings == null)
                return;

            var elapsed = Mathf.Max(0f, delta);
            var isStableOnGround = Motor.GroundingStatus.IsStableOnGround;

            // Refresh the grace period while grounded, but do not refresh it on
            // the same simulation step in which a jump has already been queued.
            if (isStableOnGround && !IsJumpActive)
                _coyoteTimeCounter = Mathf.Max(0f, Settings.CoyoteTime);
            else if (!isStableOnGround)
                _coyoteTimeCounter = MovementMath.AdvanceTimer(_coyoteTimeCounter, elapsed);

            _jumpBufferCounter = MovementMath.AdvanceTimer(_jumpBufferCounter, elapsed);

            if (MovementMath.ShouldConsumeJumpBuffer(_jumpBufferCounter, isStableOnGround))
                BeginJump();
        }

        private void BeginJump()
        {
            IsJumpActive = true;
            _velocityTakeoff = CalculateTakeoffSpeed();
            _jumpBufferCounter = 0f;
            _coyoteTimeCounter = 0f;
        }

        private float CalculateTakeoffSpeed()
        {
            return Mathf.Sqrt(
                2f * Mathf.Abs(Settings.JumpUpSpeed) * Mathf.Max(0f, Settings.JumpHeight));
        }
    }
}