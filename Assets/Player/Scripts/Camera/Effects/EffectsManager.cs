using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Player.Camera.Effects;
using Player.Interfaces.Camera.CameraEffects;
using Player.Interfaces.Movement.Context;
using Player.PlayerSettings.Camera;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace Player.Scripts.Camera.Effects
{
    public class EffectsManager : ICameraEffectsManager
    {
        private AsyncOperationHandle<CameraZoomSettings> _zoomSettingsHandle;
        private AsyncOperationHandle<CameraFOVSettings> _fovSettingsHandle;
        private AsyncOperationHandle<ImmersiveFOVSettings> _immersiveSettingsHandle;
        private bool _hasZoomSettingsHandle;
        private bool _hasFovSettingsHandle;
        private bool _hasImmersiveSettingsHandle;

        #region Variables
        public CinemachineCamera VCam { get; set; }
        public Transform CameraTransform { get; set; }
        public Vector2 ZoomInput { get; set; }
        public float CameraPitch { get; set; }
        public Vector3 ActiveOffset { get; set; }
        public Vector3 AnchorPosition { get; set; }
        public float Sensitivity { get; set; }

        #endregion
        
        #region Sub-Module Interfaces
        private readonly IDynamicFOV _dynamicFOV = new DynamicCameraFOV();
        private readonly ICameraZoom _cameraZoom = new CameraZoom();
        private readonly IBodyImmersiveFOV _bodyImmersiveFOV = new ImmersiveFOV();

        #endregion
        
        private static float ClampedDeltaTime => PlayerContext.State != null ? PlayerContext.State.ClampedDeltaTime : Time.deltaTime;
        
        public UniTask<CameraZoomSettings> InstantiateAsyncZoomSettings() =>
            InstantiateAsyncZoomSettings(CancellationToken.None);

        public UniTask<CameraFOVSettings> InstantiateAsyncFOVSettings() =>
            InstantiateAsyncFOVSettings(CancellationToken.None);

        public UniTask<ImmersiveFOVSettings> InstantiateAsyncImmersiveFOVSettings() =>
            InstantiateAsyncImmersiveFOVSettings(CancellationToken.None);

        #region Instantiate Zoom Settings
        public async UniTask<CameraZoomSettings> InstantiateAsyncZoomSettings(CancellationToken cancellationToken = default)
        {
            try
            {
                _zoomSettingsHandle = Addressables.LoadAssetAsync<CameraZoomSettings>("CameraZoomSettings");
                _hasZoomSettingsHandle = true;
                _cameraZoom.ZoomSettings = await _zoomSettingsHandle.ToUniTask(cancellationToken: cancellationToken);
                if (_cameraZoom.ZoomSettings == null)
                    throw new InvalidOperationException("Addressable 'CameraZoomSettings' resolved to null.");
                
                return _cameraZoom.ZoomSettings;
            }
            catch (OperationCanceledException)
            {
                ReleaseSettings();
                throw;
            }
            catch (Exception e)
            {
                ReleaseSettings();
                Debug.LogError("Camera zoom settings could not be instantiated: " + e.Message);
                throw;
            }
        }

        #endregion
        
        #region Instantiate Dynamic Camera FOV
        public async UniTask<CameraFOVSettings> InstantiateAsyncFOVSettings(CancellationToken cancellationToken = default)
        {
            try
            {
                _fovSettingsHandle = Addressables.LoadAssetAsync<CameraFOVSettings>("CameraFOVSettings");
                _hasFovSettingsHandle = true;
                _dynamicFOV.CameraFOVSettings = await _fovSettingsHandle.ToUniTask(cancellationToken: cancellationToken);
                if (_dynamicFOV.CameraFOVSettings == null)
                    throw new InvalidOperationException("Addressable 'CameraFOVSettings' resolved to null.");
                
                return _dynamicFOV.CameraFOVSettings;
            }
            catch (OperationCanceledException)
            {
                ReleaseSettings();
                throw;
            }
            catch (Exception e)
            {
                ReleaseSettings();
                Debug.LogError("Camera fov settings could not be instantiated: " + e.Message);
                throw;
            }
        }
        #endregion

        #region Instantiate Immersive FOV
        public async UniTask<ImmersiveFOVSettings> InstantiateAsyncImmersiveFOVSettings(CancellationToken cancellationToken = default)
        {
            try
            {
                _immersiveSettingsHandle = Addressables.LoadAssetAsync<ImmersiveFOVSettings>("ImmersiveFOVSettings");
                _hasImmersiveSettingsHandle = true;
                _bodyImmersiveFOV.ImmersiveFOVSettings = await _immersiveSettingsHandle.ToUniTask(cancellationToken: cancellationToken);
                if (_bodyImmersiveFOV.ImmersiveFOVSettings == null)
                    throw new InvalidOperationException("Addressable 'ImmersiveFOVSettings' resolved to null.");
                return _bodyImmersiveFOV.ImmersiveFOVSettings;
            }
            catch (OperationCanceledException)
            {
                ReleaseSettings();
                throw;
            }
            catch (Exception e)
            {
                ReleaseSettings();
                Debug.LogError("Immersive FOV settings could not be instantiated: " + e.Message);
                throw;
            }
        }
        #endregion

        public void ReleaseSettings()
        {
            if (_hasZoomSettingsHandle && _zoomSettingsHandle.IsValid()) Addressables.Release(_zoomSettingsHandle);
            if (_hasFovSettingsHandle && _fovSettingsHandle.IsValid()) Addressables.Release(_fovSettingsHandle);
            if (_hasImmersiveSettingsHandle && _immersiveSettingsHandle.IsValid()) Addressables.Release(_immersiveSettingsHandle);
            _hasZoomSettingsHandle = false;
            _hasFovSettingsHandle = false;
            _hasImmersiveSettingsHandle = false;
            _cameraZoom.ZoomSettings = null;
            _dynamicFOV.CameraFOVSettings = null;
            _bodyImmersiveFOV.ImmersiveFOVSettings = null;
        }

        #region InitializeMovementDependencies Camera Effects
        public void InitializeEffects()
        {
            SetCamera(VCam);
        }

        /// <summary>
        /// Rebinds camera effects when switching the active Cinemachine camera.
        /// Zoom state is preserved by CameraZoom across the rebind.
        /// </summary>
        public void SetCamera(CinemachineCamera camera)
        {
            VCam = camera;
            CameraTransform = camera != null ? camera.transform : null;
            AnchorPosition = CameraTransform != null ? CameraTransform.position : Vector3.zero;

            if (camera == null)
                return;

            if (_cameraZoom.ZoomSettings != null)
                _cameraZoom.InitializeFOV(camera);

            _dynamicFOV.InitializeDynamicFOV(camera);
            _bodyImmersiveFOV.Initialize(CameraTransform, camera);
        }

        // ReSharper disable Unity.PerformanceAnalysis
        public void UpdateEffects()
        {
            _cameraZoom.HandleScrollInput(ZoomInput);
            _cameraZoom.UpdateFOV();
            Sensitivity = _cameraZoom.ReduceSensitivity();
            
            _dynamicFOV.CacheReferences(ClampedDeltaTime);
        }
        
        public void LateUpdateEffects()
        {
            ActiveOffset = _bodyImmersiveFOV.DepthOffsetFOVModifier(CameraPitch, AnchorPosition, ClampedDeltaTime);
            _dynamicFOV.UpdateCameraFOV(_bodyImmersiveFOV.PitchFactor);
        }
        
        #endregion
    }
}
