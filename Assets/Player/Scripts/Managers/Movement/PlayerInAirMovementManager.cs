using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Player.Interfaces.Movement.Context;
using Player.Managers.Interfaces;
using Player.Scripts.PlayerSettings.Movement;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace Player.Managers.Movement
{
    public class PlayerInAirMovementManager : IAirMovement
    {
        #region Interface Implementation
        private static bool FoundAnyGround => PlayerContext.Movement.FoundAnyGround;
        private static Vector3 CharacterUp => PlayerContext.Orientation.CharacterUp;
        private static Vector3 GroundNormal => PlayerContext.Movement.GroundNormal;
        private static float ClampedDeltaTime => PlayerContext.State.ClampedDeltaTime;
        public InAirMovementSettings Settings { get; set; }
        private UnityEngine.ResourceManagement.AsyncOperations.AsyncOperationHandle<InAirMovementSettings> _settingsHandle;
        private bool _hasSettingsHandle;
        #endregion
        
        public void ReleaseSettings()
        {
            Settings = null;
            if (!_hasSettingsHandle)
                return;

            if (_settingsHandle.IsValid())
                Addressables.Release(_settingsHandle);

            _hasSettingsHandle = false;
        }

        #region Air Movement Parameters
        private float _airAccelerationSpeed;
        private float _maxAirMoveSpeed;
        #endregion

        public UniTask<InAirMovementSettings> Initialize() => Initialize(CancellationToken.None, null);

        public async UniTask<InAirMovementSettings> Initialize(
            CancellationToken cancellationToken = default,
            InAirMovementSettings settingsOverride = null)
        {
            if (settingsOverride != null)
            {
                Settings = settingsOverride;
                _airAccelerationSpeed = Settings.AirAccelerationSpeed;
                _maxAirMoveSpeed = Settings.MaxAirMoveSpeed;
                return Settings;
            }

            try
            {
                _settingsHandle = Addressables.LoadAssetAsync<InAirMovementSettings>("AirMovementSettings");
                _hasSettingsHandle = true;
                Settings = await _settingsHandle.ToUniTask(cancellationToken: cancellationToken);

                if (Settings == null)
                    throw new InvalidOperationException("Addressable 'AirMovementSettings' resolved to null.");

                _airAccelerationSpeed = Settings.AirAccelerationSpeed;
                _maxAirMoveSpeed = Settings.MaxAirMoveSpeed;

                return Settings;
            }
            catch (OperationCanceledException)
            {
                ReleaseSettings();
                throw;
            }
            catch(Exception e)
            {
                ReleaseSettings();
                Debug.LogError("Failed to load AirMovementSettings: " + e.Message);
                throw;
            }
        }

        #region Air Movement

        /// <summary>
        /// Handles acceleration while the character is airborne.
        /// Includes velocity clamping and wall climb prevention.
        /// </summary>
        public void HandleInAirMovement(
            ref Vector3 velocity,
            Vector3 moveInputVector,
            float deltaTime)
        {
            if (Settings == null)
                return;

            var physicsDeltaTime = Mathf.Max(0f, deltaTime);
            velocity += CharacterUp * (-Mathf.Max(0f, Settings.GravityAcceleration) * physicsDeltaTime);
            velocity *= 1f / (1f + Mathf.Max(0f, Settings.AirDrag) * physicsDeltaTime);

            // No input means no steering acceleration, but gravity and air drag still apply.
            if (moveInputVector.sqrMagnitude <= 0f)
                return;

            // Compute air acceleration
            var addedVelocity = moveInputVector * (_airAccelerationSpeed * ClampedDeltaTime);

            // Project velocity onto horizontal movement plane
            var velocityOnInputPlane = Vector3.ProjectOnPlane(velocity, CharacterUp);

            /*
             Limit total air speed caused by kccMovement input.
            */
            if (velocityOnInputPlane.magnitude < _maxAirMoveSpeed)
            {
                var newTotal = Vector3.ClampMagnitude(
                    velocityOnInputPlane + addedVelocity,
                    _maxAirMoveSpeed);

                addedVelocity = newTotal - velocityOnInputPlane;
            }
            else
            {
                /*
                 If already exceeding max air speed,
                 prevent acceleration in the same direction.
                */
                if (Vector3.Dot(velocityOnInputPlane, addedVelocity) > 0f)
                {
                    addedVelocity = Vector3.ProjectOnPlane(
                        addedVelocity,
                        velocityOnInputPlane.normalized);
                }
            }

            /*
             Prevent climbing steep surfaces while airborne.
            */
            if (FoundAnyGround)
            {
                if (Vector3.Dot(velocity + addedVelocity, addedVelocity) > 0f)
                {
                    var obstructionNormal =
                        Vector3.Cross(
                            Vector3.Cross(CharacterUp, GroundNormal),
                            CharacterUp).normalized;

                    addedVelocity = Vector3.ProjectOnPlane(
                        addedVelocity,
                        obstructionNormal);
                }
            }

            // Apply final air acceleration
            velocity += addedVelocity;
        }

        #endregion
    }
}
