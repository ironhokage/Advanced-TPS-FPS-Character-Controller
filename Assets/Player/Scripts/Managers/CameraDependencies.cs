using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using KinematicCharacterController;
using Player.Camera.Core;
using Player.Camera.Effects;
using Player.Input;
using Player.Interfaces.Movement.Context;
using Player.Managers.Interfaces;
using Player.Scripts.Camera.Core;
using Player.Scripts.Camera.Effects;
using Player.Scripts.Managers;
using Unity.Cinemachine;
using UnityEngine;

namespace Player.Managers
{
    public class CameraDependencies : ICameraDependency
    {
        private readonly CameraInput _cameraInput = new();
        private readonly CameraRotation _cameraRotation = new();
        private readonly CameraPositionManager _cameraPosition = new();
        private readonly CameraMotionManager _cameraMotionManager = new();
        private readonly EffectsManager _cameraEffectsManager = new();
        private readonly List<CinemachineCamera> _cameras = new();

        private CinemachineCamera _activeCamera;
        private CinemachineCamera _fpsCamera;
        private CinemachineCamera _tpsCamera;
        private bool _isControllerEnabled = true;

        public bool IsCameraActive { get; set; }
        public float TargetYaw { get; set; }
        public KinematicCharacterMotor CharacterMotor { get; set; }
        public CameraMotionSettings MotionSettings { get; set; }

        public Transform TpsCameraTransform => _tpsCamera != null ? _tpsCamera.transform : null;

        private Vector2 _lookVector;
        private static Vector3 CharacterUp => PlayerContext.Orientation != null
            ? PlayerContext.Orientation.CharacterUp
            : Vector3.up;

        public UniTask InitializeCameraDependencies(CancellationTokenSource ctx) =>
            InitializeCameraDependencies(ctx != null ? ctx.Token : CancellationToken.None);

        public async UniTask InitializeCameraDependencies(CancellationToken cancellationToken)
        {
            try
            {
                await _cameraInput.InstantiateAsync(cancellationToken);
                await _cameraRotation.InstantiateAsync(cancellationToken);
                await _cameraPosition.InstantiateAsync(cancellationToken);
                await _cameraEffectsManager.InstantiateAsyncZoomSettings(cancellationToken);
                await _cameraEffectsManager.InstantiateAsyncFOVSettings(cancellationToken);
                await _cameraEffectsManager.InstantiateAsyncImmersiveFOVSettings(cancellationToken);
            }
            catch (OperationCanceledException)
            {
                ReleaseSettings();
                throw;
            }
            catch (Exception exception)
            {
                ReleaseSettings();
                Debug.LogError($"Camera dependency initialization failed: {exception}");
                throw;
            }

            if (_activeCamera == null)
            {
                Debug.LogWarning("Camera dependencies loaded, but no active FPS/TPS camera was assigned. Camera controls remain disabled.");
                return;
            }

            _cameraPosition.CharUp = CharacterUp;
            _cameraEffectsManager.InitializeEffects();
            IsCameraActive = true;
            if (_isControllerEnabled)
                SetCursorState(true);
        }

        public void ReleaseSettings()
        {
            IsCameraActive = false;
            _activeCamera = null;
            _cameraInput.ReleaseSettings();
            _cameraRotation.ReleaseSettings();
            _cameraPosition.ReleaseSettings();
            _cameraMotionManager.Reset();
            _cameraEffectsManager.ReleaseSettings();
        }

        public void UpdateDependency(UniversalInputManager inputManager, bool isInFPS)
        {
            if (!IsCameraActive || _activeCamera == null || inputManager == null)
                return;

            _lookVector = _cameraInput.InputHandler();

            _cameraEffectsManager.ZoomInput = inputManager.ZoomInput;
            _cameraEffectsManager.CameraPitch = _cameraRotation.SmoothedPitch;

            _cameraEffectsManager.UpdateEffects();
            _cameraRotation.HandleRotationInput(_lookVector * _cameraEffectsManager.Sensitivity);
            TargetYaw = _cameraRotation.CameraUpdateRotation(_activeCamera.gameObject, isInFPS);
        }

        public void LateUpdateDependency(bool isInFPS)
        {
            if (!IsCameraActive || _activeCamera == null || CharacterMotor == null)
                return;

            _cameraPosition.ComputeCameraPositionCoordinates(
                isInFPS,
                _activeCamera.gameObject,
                CharacterMotor.transform,
                _cameraRotation.SmoothedYaw,
                _cameraRotation.SmoothedPitch);

            // Camera positioning writes the base position first. The immersive
            // effect then returns the final offset position for this frame.
            _cameraEffectsManager.AnchorPosition = _activeCamera.transform.position;
            _cameraEffectsManager.LateUpdateEffects();
            var planarVelocity = Vector3.ProjectOnPlane(CharacterMotor.Velocity, CharacterMotor.CharacterUp);
            PlayerControllerPreferences.Load();
            var activeMotionSettings = PlayerControllerPreferences.Current.EnableHeadBob
                ? MotionSettings
                : null;
            var headBobOffset = _cameraMotionManager.Evaluate(
                planarVelocity,
                CharacterMotor.GroundingStatus.IsStableOnGround,
                isInFPS,
                activeMotionSettings,
                Time.deltaTime);
            _activeCamera.transform.position = _cameraEffectsManager.ActiveOffset +
                _activeCamera.transform.rotation * headBobOffset;
        }

        public void GetCameraReferences(List<CinemachineCamera> cameras)
        {
            _fpsCamera = null;
            _tpsCamera = null;

            if (cameras == null)
            {
                Debug.LogError("Camera list is not assigned on PlayerBrainController.");
                return;
            }

            foreach (var camera in cameras)
            {
                if (camera == null)
                    continue;

                if (camera.CompareTag("FPSVCam"))
                    _fpsCamera = camera;
                else if (camera.CompareTag("TPSVCam"))
                    _tpsCamera = camera;
            }

            if (_fpsCamera == null || _tpsCamera == null)
                Debug.LogWarning("Assign both Cinemachine cameras and tag them FPSVCam and TPSVCam.");
        }

        private void SwitchCam(CinemachineCamera camera)
        {
            if (camera == null)
                return;

            camera.Priority = 99;
            _activeCamera = camera;

            foreach (var candidate in _cameras)
            {
                if (candidate != null && candidate != camera)
                    candidate.Priority = 0;
            }
        }

        private bool IsActiveCamera(CinemachineCamera camera) => camera != null && camera == _activeCamera;

        public void OnCamSwitchTriggered(ref bool isInFPS)
        {
            if (_fpsCamera == null || _tpsCamera == null)
                return;

            if (IsActiveCamera(_fpsCamera))
            {
                SwitchCam(_tpsCamera);
                isInFPS = false;
                SnapTpsCameraBehindCharacter();
            }
            else if (IsActiveCamera(_tpsCamera))
            {
                SwitchCam(_fpsCamera);
                isInFPS = true;
            }

            CameraSwitcher(isInFPS);
        }

        public void CameraSwitcher(bool isInFPS)
        {
            _cameras.Clear();

            if (_fpsCamera == null || _tpsCamera == null)
            {
                IsCameraActive = false;
                return;
            }

            _activeCamera = isInFPS ? _fpsCamera : _tpsCamera;
            _cameraEffectsManager.SetCamera(_activeCamera);

            _cameras.Add(_fpsCamera);
            _cameras.Add(_tpsCamera);

            SwitchCam(_activeCamera);
        }

        private void SnapTpsCameraBehindCharacter()
        {
            if (_tpsCamera == null || CharacterMotor == null || _cameraRotation.RotationSettings == null)
                return;

            var cameraRotationSettings = _cameraRotation.RotationSettings;
            var characterUp = CharacterMotor.CharacterUp;
            var flatForward = Vector3.ProjectOnPlane(CharacterMotor.CharacterForward, characterUp);

            if (flatForward.sqrMagnitude < 0.001f)
                flatForward = Vector3.ProjectOnPlane(Vector3.forward, characterUp);
            if (flatForward.sqrMagnitude < 0.001f)
                flatForward = Vector3.ProjectOnPlane(Vector3.right, characterUp);

            flatForward.Normalize();
            var targetYaw = Mathf.Atan2(flatForward.x, flatForward.z) * Mathf.Rad2Deg;

            _cameraRotation.ResetTpsOrientation(targetYaw, cameraRotationSettings.TargetPitch);

            _cameraPosition.ComputeCameraPositionCoordinates(
                false,
                _tpsCamera.gameObject,
                CharacterMotor.transform,
                targetYaw,
                cameraRotationSettings.TargetPitch);
        }

        public void SetControllerEnabled(bool isEnabled)
        {
            _isControllerEnabled = isEnabled;
            if (IsCameraActive)
                SetCursorState(isEnabled);
        }

        private static void SetCursorState(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}