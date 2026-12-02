using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Player.Camera.SOs;
using Player.Scripts.Camera.Interfaces.CameraCore;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace Player.Scripts.Camera.Core
{
    public class CameraPositionManager : ICameraPosition
    {
        private AsyncOperationHandle<CameraPositionSettings> _settingsHandle;
        private bool _hasSettingsHandle;
        public CameraPositionSettings PositionSettings { get; set; }
        public Vector3 CharUp { get; set; } = Vector3.up;

        public async UniTask<CameraPositionSettings> InstantiateAsync(CancellationToken cancellationToken = default)
        {
            try
            {
                _settingsHandle = Addressables.LoadAssetAsync<CameraPositionSettings>("CameraPositionSettings");
                _hasSettingsHandle = true;
                PositionSettings = await _settingsHandle.ToUniTask(cancellationToken: cancellationToken);

                if (PositionSettings == null)
                    throw new InvalidOperationException("Addressable 'CameraPositionSettings' resolved to null.");

                return PositionSettings;
            }
            catch (OperationCanceledException)
            {
                ReleaseSettings();
                throw;
            }
            catch (Exception exception)
            {
                ReleaseSettings();
                Debug.LogError($"Failed to load CameraPositionSettings: {exception}");
                throw;
            }
        }

        public void ReleaseSettings()
        {
            PositionSettings = null;
            if (!_hasSettingsHandle)
                return;
            if (_settingsHandle.IsValid())
                Addressables.Release(_settingsHandle);
            _hasSettingsHandle = false;
        }

        public void ComputeCameraPositionCoordinates(
            bool isInFPS,
            GameObject cameraObject,
            Transform characterTransform,
            float smoothedYaw,
            float smoothedPitch)
        {
            if (cameraObject == null || characterTransform == null || PositionSettings == null)
                return;

            if (isInFPS)
                CalculateFPSPosition(cameraObject, characterTransform);
            else
                CalculateTPSPosition(cameraObject, characterTransform, smoothedYaw, smoothedPitch);
        }

        private void CalculateFPSPosition(GameObject cameraObject, Transform characterTransform)
        {
            var up = CharUp.sqrMagnitude > 0.0001f ? CharUp.normalized : Vector3.up;
            var eyeOffset = PositionSettings.FPSEyeOffset * up;

            var forwardDirection = Vector3.ProjectOnPlane(characterTransform.forward, up);
            if (forwardDirection.sqrMagnitude < 0.0001f)
                forwardDirection = Vector3.ProjectOnPlane(Vector3.forward, up);

            var forwardOffset = forwardDirection.normalized * PositionSettings.ForwardDistance;
            cameraObject.transform.position = characterTransform.position + eyeOffset + forwardOffset;
        }

        private void CalculateTPSPosition(
            GameObject cameraObject,
            Transform characterTransform,
            float smoothedYaw,
            float smoothedPitch)
        {
            var up = CharUp.sqrMagnitude > 0.0001f ? CharUp.normalized : Vector3.up;
            var fullRotation = Quaternion.Euler(smoothedPitch, smoothedYaw, 0f);

            var localOffset = new Vector3(
                PositionSettings.TPSXAxisOffset,
                PositionSettings.TPSEyeOffset,
                PositionSettings.TPSZAxisOffset);

            var worldOffset = fullRotation * localOffset;
            var lookTarget = characterTransform.position + up * PositionSettings.TPSEyeOffset;

            cameraObject.transform.position = characterTransform.position + worldOffset;
            cameraObject.transform.LookAt(lookTarget, up);
        }
    }
}