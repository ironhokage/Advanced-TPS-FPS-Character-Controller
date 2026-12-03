using Player.Interfaces.Camera.CameraEffects;
using Player.Interfaces.Movement.Context;
using Player.Managers.Helpers;
using Player.PlayerSettings.Camera;
using Player.Scripts.StateMachines.Base;
using Player.StateMachines.CameraSM_s;
using Unity.Cinemachine;
using UnityEngine;

namespace Player.Scripts.Camera.Effects
{
    /// <summary>
    /// Adds restrained speed, acceleration, slope and pitch response to the
    /// independently-owned zoom FOV. All changes are smoothed in degrees.
    /// </summary>
    public sealed class DynamicCameraFOV : IDynamicFOV
    {
        private CinemachineCamera _vCam;
        private float _baseFieldOfView;
        private float _deltaTime;
        private float _previousSpeedRatio;
        private float _accelerationFov;
        private float _accelerationFovVelocity;
        private float _fovVelocity;
        private float _previousCharacterDirection;
        private readonly MovementStateSM _moveState = new();

        private static IState ActiveState => PlayerContext.State?.PlayerState?.CurrentState?.State;
        private static PlayerGroundMovementHelper.SlopeData PlayerSlopeData =>
            GroundMovementContext.DirectionHooks != null
                ? GroundMovementContext.DirectionHooks.SlopeData
                : default;
        private static float SpeedRatio => GroundMovementContext.MovementHooks != null
            ? GroundMovementContext.MovementHooks.SpeedRatio
            : 0f;
        private static float ForwardDirection => GroundMovementContext.MovementHooks != null
            ? GroundMovementContext.MovementHooks.LocalForwardVelocity
            : 0f;

        public float FOVSpeedMultiplier { get; set; } = 1f;
        public float FOVSlopeScalingMultiplier { get; set; } = 1f;
        public float FOVStateMultiplier { get; set; } = 1f;
        public CameraFOVSettings CameraFOVSettings { get; set; }

        public void InitializeDynamicFOV(CinemachineCamera vCam)
        {
            _vCam = vCam;
            _fovVelocity = 0f;
            _accelerationFovVelocity = 0f;
        }

        public void CacheReferences(float delta)
        {
            _deltaTime = Mathf.Clamp(delta, 0f, 0.05f);
            if (_vCam != null)
                _baseFieldOfView = _vCam.Lens.FieldOfView;
        }

        public void UpdateCameraFOV(float pitchFactor)
        {
            if (_vCam == null || CameraFOVSettings == null)
                return;

            var settings = CameraFOVSettings;
            var baseFov = _baseFieldOfView > 0f ? _baseFieldOfView : _vCam.Lens.FieldOfView;
            var targetFov = baseFov;

            if (settings.enabled)
            {
                var speedRatio = Mathf.Clamp01(SpeedRatio);
                var speedDelta = _deltaTime > 0.0001f
                    ? (speedRatio - _previousSpeedRatio) / _deltaTime
                    : 0f;
                _previousSpeedRatio = speedRatio;

                var runWeight = settings.fovRunStateCurve != null
                    ? Mathf.Clamp01(settings.fovRunStateCurve.Evaluate(speedRatio))
                    : speedRatio;
                var runBoost = settings.RunFOVBoost * runWeight;

                var accelerationWeight = Mathf.Clamp01(speedDelta / Mathf.Max(0.1f, settings.AccelerationResponse));
                var accelerationTarget = settings.AccelerationFOVBoost * accelerationWeight;
                _accelerationFov = Mathf.SmoothDamp(
                    _accelerationFov,
                    accelerationTarget,
                    ref _accelerationFovVelocity,
                    0.2f,
                    Mathf.Infinity,
                    _deltaTime);

                var slope = PlayerSlopeData.Factor;
                var slopeWeight = Mathf.Clamp01(Mathf.Abs(slope));
                var slopeCurve = slope >= 0f
                    ? settings.fovDownhillSlopeStateCurve
                    : settings.fovUphillSlopeStateCurve;
                var slopeBoost = slopeCurve != null
                    ? settings.MaxSlopeFOVOffset * Mathf.Clamp01(slopeCurve.Evaluate(slopeWeight))
                    : settings.MaxSlopeFOVOffset * slopeWeight;

                var movementState = _moveState.UpdateMoveState();
                var forwardDirection = ForwardDirection;
                _previousCharacterDirection = Mathf.Lerp(
                    _previousCharacterDirection,
                    forwardDirection,
                    1f - Mathf.Exp(-8f * _deltaTime));
                var stopOffset = movementState == MovementStateSM.MoveState.Stop &&
                                 Mathf.Abs(_previousCharacterDirection) > 0.001f
                    ? -settings.MaxStopFOVOffset
                    : 0f;

                var pitchOffset = settings.MaxPitchFOVOffset * Mathf.Clamp(pitchFactor, -1f, 1f);
                targetFov += runBoost + _accelerationFov + slopeBoost + stopOffset + pitchOffset;
            }
            else
            {
                _accelerationFov = 0f;
                _previousSpeedRatio = Mathf.Clamp01(SpeedRatio);
            }

            targetFov = Mathf.Clamp(targetFov, settings.MinFieldOfView, settings.MaxFieldOfView);
            var smoothTime = Mathf.Max(0.01f, settings.FOVSmoothTime);
            var current = _vCam.Lens.FieldOfView;
            var finalFov = Mathf.SmoothDamp(
                current,
                targetFov,
                ref _fovVelocity,
                smoothTime,
                Mathf.Infinity,
                _deltaTime);
            _vCam.Lens.FieldOfView = finalFov;

            FOVSpeedMultiplier = baseFov > 0f ? finalFov / baseFov : 1f;
            FOVSlopeScalingMultiplier = 1f;
            FOVStateMultiplier = 1f;
        }
    }
}