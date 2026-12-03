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
        private bool _hasSmoothedTpsPosition;
        private Vector3 _smoothedTpsPosition;
        private bool _wasInFps = true;
        private GameObject _lastCameraObject;
        private bool _isModeTransitioning;
        private Vector3 _transitionStartPosition;
        private Quaternion _transitionStartRotation;
        private float _transitionElapsed;

        public UniTask<CameraPositionSettings> InstantiateAsync() => InstantiateAsync(CancellationToken.None);

        public async UniTask<CameraPositionSettings> InstantiateAsync(CancellationToken cancellationToken)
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
            _isModeTransitioning = false;
            _hasSmoothedTpsPosition = false;
            if (!_hasSettingsHandle)
                return;
            if (_settingsHandle.IsValid())
                Addressables.Release(_settingsHandle);
            _hasSettingsHandle = false;
        }

        public void BeginModeTransition(Vector3 sourcePosition, Quaternion sourceRotation)
        {
            _transitionStartPosition = sourcePosition;
            _transitionStartRotation = sourceRotation;
            _transitionElapsed = 0f;
            _isModeTransitioning = true;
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

            if (cameraObject != _lastCameraObject || isInFPS != _wasInFps)
            {
                _hasSmoothedTpsPosition = false;
                _lastCameraObject = cameraObject;
                _wasInFps = isInFPS;
            }

            if (isInFPS)
                CalculateFPSPosition(cameraObject, characterTransform);
            else
                CalculateTPSPosition(cameraObject, characterTransform, smoothedYaw, smoothedPitch);

            ApplyModeTransition(cameraObject);
        }

        private void ApplyModeTransition(GameObject cameraObject)
        {
            if (!_isModeTransitioning || cameraObject == null)
                return;

            var duration = Mathf.Max(0.05f, PositionSettings.ModeTransitionDuration);
            _transitionElapsed += Mathf.Max(0f, Time.deltaTime);
            var t = Mathf.Clamp01(_transitionElapsed / duration);
            var eased = Mathf.SmoothStep(0f, 1f, t);
            var targetPosition = cameraObject.transform.position;
            var targetRotation = cameraObject.transform.rotation;

            cameraObject.transform.position = Vector3.Lerp(_transitionStartPosition, targetPosition, eased);
            cameraObject.transform.rotation = Quaternion.Slerp(_transitionStartRotation, targetRotation, eased);

            if (t >= 1f)
                _isModeTransitioning = false;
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

            var targetPosition = characterTransform.position + worldOffset;
            var targetRotation = Quaternion.LookRotation(lookTarget - targetPosition, up);
            var smoothing = Mathf.Max(0f, PositionSettings.TpsCameraPositionSmoothing);
            var blend = smoothing <= 0f
                ? 1f
                : 1f - Mathf.Exp(-smoothing * Mathf.Max(0f, Time.deltaTime));

            if (!_hasSmoothedTpsPosition)
            {
                _smoothedTpsPosition = cameraObject.transform.position;
                _hasSmoothedTpsPosition = true;
            }

            _smoothedTpsPosition = Vector3.Lerp(_smoothedTpsPosition, targetPosition, blend);
            cameraObject.transform.position = _smoothedTpsPosition;
            cameraObject.transform.rotation = Quaternion.Slerp(
                cameraObject.transform.rotation, targetRotation, blend);
        }
    }
}