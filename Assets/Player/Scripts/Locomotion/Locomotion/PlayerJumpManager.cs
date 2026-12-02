using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using KinematicCharacterController;
using Player.Managers.Interfaces;
using Player.PlayerSettings.Jump;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace Player.Locomotion.Locomotion
{
    /// <summary>
    /// Handles jump input, buffered takeoff and vertical velocity application.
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

        public bool CanJump;

        public async UniTask<JumpSettings> InitializeJumpSett(CancellationToken cancellationToken = default)
        {
            try
            {
                _settingsHandle = Addressables.LoadAssetAsync<JumpSettings>("JumpSettings");
                _hasSettingsHandle = true;
                Settings = await _settingsHandle.ToUniTask(cancellationToken: cancellationToken);

                if (Settings == null)
                    throw new InvalidOperationException("Addressable 'JumpSettings' resolved to null.");

                IsJumpActive = false;
                _jumpBufferCounter = 0f;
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

            if (Motor.GroundingStatus.IsStableOnGround)
            {
                IsJumpActive = true;
                _velocityTakeoff = CalculateTakeoffSpeed();
            }
            else
            {
                _jumpBufferCounter = Mathf.Max(0f, Settings.JumpBufferTime);
            }
        }

        public void HandleJumpReleased()
        {
            // The current controller uses a fixed-height jump. This hook is kept
            // for a future variable-height jump implementation.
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
        }

        public void UpdateJumpBuffer(float delta)
        {
            if (Motor == null || Settings == null)
                return;

            _jumpBufferCounter = Mathf.Max(0f, _jumpBufferCounter - Mathf.Max(0f, delta));

            if (_jumpBufferCounter > 0f && Motor.GroundingStatus.IsStableOnGround)
            {
                IsJumpActive = true;
                _velocityTakeoff = CalculateTakeoffSpeed();
            }
        }

        private float CalculateTakeoffSpeed()
        {
            return Mathf.Sqrt(
                2f * Mathf.Abs(Settings.JumpUpSpeed) * Mathf.Max(0f, Settings.JumpHeight));
        }
    }
}