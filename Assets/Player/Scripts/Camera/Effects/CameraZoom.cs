using Player.Interfaces.Camera.CameraEffects;
using Player.PlayerSettings.Camera;
using Unity.Cinemachine;
using UnityEngine;

namespace Player.Camera.Effects
{
    /// <summary>
    /// Owns the base zoom FOV independently from dynamic FOV modifiers.
    /// This prevents procedural FOV effects from feeding back into the zoom
    /// smoothing calculation on the next frame.
    /// </summary>
    public class CameraZoom : ICameraZoom
    {
        private enum ZoomLevel
        {
            None = 0,
            Small = 1,
            Medium = 2,
            Large = 3
        }

        private float _zoomLockTimer;
        private float _currentVelocity;
        private float _currentFieldOfView;
        private CinemachineCamera _vCam;
        private ZoomLevel _currentZoomLevel = ZoomLevel.None;

        public bool IsZooming => _zoomLockTimer > 0f;
        public CameraZoomSettings ZoomSettings { get; set; }
        public float BaseFieldOfView => _currentFieldOfView;

        public void InitializeFOV(CinemachineCamera vCam)
        {
            if (vCam == null)
                return;

            // Preserve the zoom level when switching between FPS and TPS cameras.
            var fieldOfView = _currentFieldOfView > 0f
                ? _currentFieldOfView
                : (ZoomSettings != null ? ZoomSettings.defaultFOV : vCam.Lens.FieldOfView);

            _vCam = vCam;
            _currentFieldOfView = fieldOfView;
            _vCam.Lens.FieldOfView = _currentFieldOfView;
        }

        public void HandleScrollInput(Vector2 zoomInput)
        {
            if (_vCam == null || ZoomSettings == null)
                return;

            _zoomLockTimer = Mathf.Max(0f, _zoomLockTimer - Time.deltaTime);

            var input = zoomInput.y;
            if (IsZooming || Mathf.Abs(input) <= 0.01f)
                return;

            var direction = input > 0f ? 1 : -1;
            var nextState = (int)_currentZoomLevel + direction;

            _currentZoomLevel = (ZoomLevel)Mathf.Clamp(nextState, 0, 3);
            _zoomLockTimer = Mathf.Max(0f, ZoomSettings.ZoomDuration);
        }

        public void UpdateFOV()
        {
            if (_vCam == null || ZoomSettings == null)
                return;

            var targetFOV = SelectTargetFOV();
            var smoothTime = Mathf.Max(0.001f, ZoomSettings.ZoomDuration);

            _currentFieldOfView = Mathf.SmoothDamp(
                _currentFieldOfView,
                targetFOV,
                ref _currentVelocity,
                smoothTime);

            _vCam.Lens.FieldOfView = _currentFieldOfView;
        }

        public float ReduceSensitivity()
        {
            if (_vCam == null || ZoomSettings == null)
                return 1f;

            var t = Mathf.InverseLerp(
                ZoomSettings.defaultFOV,
                ZoomSettings.defaultFOV * ZoomSettings.bigZoomMult,
                _currentFieldOfView);

            return Mathf.Lerp(1f, 0.25f, t);
        }

        private float SelectTargetFOV()
        {
            return _currentZoomLevel switch
            {
                ZoomLevel.Small => ZoomSettings.defaultFOV * ZoomSettings.smallZoomMult,
                ZoomLevel.Medium => ZoomSettings.defaultFOV * ZoomSettings.mediumZoomMult,
                ZoomLevel.Large => ZoomSettings.defaultFOV * ZoomSettings.bigZoomMult,
                _ => ZoomSettings.defaultFOV
            };
        }
    }
}