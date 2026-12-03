using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using KinematicCharacterController;
using Player.Input;
using Player.Interfaces.Movement;
using Player.Interfaces.Movement.Context;
using Player.Managers;
using Player.Managers.Movement;
using Player.PlayerSettings.Movement;
using Player.StateMachines.Base;
using Player.Scripts.Camera.Core;
using Unity.Cinemachine;
using UnityEngine;

namespace Player.Scripts.Managers
{
    [DefaultExecutionOrder(-60)]
    public class PlayerBrainController : MonoBehaviour, IMovementContext, IOrientationDataProvider, IDataProvider
    {
        [Header("Cinemachine Virtual Cameras")]
        [Tooltip("Assign one camera tagged FPSVCam and one tagged TPSVCam.")]
        [SerializeField] private List<CinemachineCamera> cameras = new();

        [Space(2)]
        [Header("Global input handler")]
        [SerializeField] private UniversalInputManager inputManager;

        [Space(2)]
        [Header("KCC Motor")]
        [SerializeField] private KinematicCharacterMotor kccMotor;

        [Space(2)]
        [Header("Movement Settings")]
        [SerializeField] private WalkSettings walkSettings;
        [SerializeField] private RunSettings runSettings;
        [SerializeField] private MovementProfile movementProfile;
        [SerializeField] private CrouchSlideSettings crouchSlideSettings = new();
        [SerializeField] private DashSettings dashSettings = new();
        [SerializeField] private CameraMotionSettings cameraMotionSettings = new();

        private readonly KCCMovementCharacterController _kccMovementCharacterController = new();
        private readonly MovementDependencies _movementDependency = new();
        private readonly CameraDependencies _cameraDependency = new();
        private bool _isInFPS = true;

        private void Awake()
        {
            PlayerControllerPreferences.Load();

            // Claim the shared context before mutating the motor. This also protects
            // against duplicate PlayerBrainController components referencing the same KCC motor.
            if (!SetupInterfaces())
            {
                Debug.LogError("Only one active PlayerBrainController is supported by the current static movement contexts. Disable the duplicate controller or migrate to instance-scoped contexts.", this);
                enabled = false;
                return;
            }

            if (!ValidateDependencies())
            {
                PlayerContext.Unregister(this);
                enabled = false;
                return;
            }

            _kccMovementCharacterController.AwakeKCCMotor();

            _cameraDependency.GetCameraReferences(cameras);
            // Tie asynchronous initialization to this component's lifetime.
            InitializeAsync(destroyCancellationToken).Forget();
        }

        private async UniTask InitializeAsync(CancellationToken cancellationToken)
        {
            // Camera and movement use separate addressable settings. A missing
            // camera asset should not prevent the character from moving, and
            // vice versa.
            try
            {
                await _cameraDependency.InitializeCameraDependencies(cancellationToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch (Exception exception)
            {
                Debug.LogError($"Camera initialization failed: {exception}", this);
            }

            try
            {
                await _movementDependency.InitializeMovementDependencies(cancellationToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch (Exception exception)
            {
                Debug.LogError($"Movement initialization failed: {exception}", this);
            }
        }

        private bool ValidateDependencies()
        {
            var valid = true;

            if (kccMotor == null)
            {
                Debug.LogError($"{nameof(PlayerBrainController)} requires a KinematicCharacterMotor reference.", this);
                valid = false;
            }

            if (inputManager == null)
            {
                Debug.LogError($"{nameof(PlayerBrainController)} requires a UniversalInputManager reference.", this);
                valid = false;
            }

            var activeWalkSettings = movementProfile != null && movementProfile.WalkSettings != null
                ? movementProfile.WalkSettings
                : walkSettings;
            var activeRunSettings = movementProfile != null && movementProfile.RunSettings != null
                ? movementProfile.RunSettings
                : runSettings;

            if (activeWalkSettings == null)
            {
                Debug.LogError($"{nameof(PlayerBrainController)} requires WalkSettings or a valid MovementProfile.", this);
                valid = false;
            }

            if (activeRunSettings == null)
            {
                Debug.LogError($"{nameof(PlayerBrainController)} requires RunSettings or a valid MovementProfile.", this);
                valid = false;
            }

            if (!valid)
                return false;

            kccMotor.CharacterController = _kccMovementCharacterController;

            _kccMovementCharacterController.WalkSettings = activeWalkSettings;
            _kccMovementCharacterController.RunSettings = activeRunSettings;
            _kccMovementCharacterController.MovementHandler = _movementDependency;
            _kccMovementCharacterController.Motor = kccMotor;

            _movementDependency.Motor = kccMotor;
            _movementDependency.InputManager = inputManager;
            _movementDependency.GroundMovementSettingsOverride = movementProfile != null ? movementProfile.GroundMovementSettings : null;
            _movementDependency.InAirSettingsOverride = movementProfile != null ? movementProfile.InAirMovementSettings : null;
            _movementDependency.JumpSettingsOverride = movementProfile != null ? movementProfile.JumpSettings : null;
            _movementDependency.StanceSettings = movementProfile != null && movementProfile.CrouchSlideSettings != null
                ? movementProfile.CrouchSlideSettings
                : crouchSlideSettings;
            _movementDependency.DashSettings = movementProfile != null && movementProfile.DashSettings != null
                ? movementProfile.DashSettings
                : dashSettings;
            _cameraDependency.MotionSettings = movementProfile != null && movementProfile.CameraMotionSettings != null
                ? movementProfile.CameraMotionSettings
                : cameraMotionSettings;
            _cameraDependency.CharacterMotor = kccMotor;

            return true;
        }

        private bool SetupInterfaces()
        {
            return PlayerContext.TryRegister(this, this, this, this);
        }

        private void FixedUpdate()
        {
            if (kccMotor == null)
                return;

            _kccMovementCharacterController.FixedUpdateKCCMotor();
        }

        private void Update()
        {
            if (kccMotor == null || inputManager == null)
                return;

            _cameraDependency.UpdateDependency(inputManager, _isInFPS);
            _movementDependency.UpdateRawInput();

            var tpsCamera = _cameraDependency.TpsCameraTransform;
            var cameraForward = tpsCamera != null
                ? tpsCamera.forward
                : kccMotor.CharacterForward;

            _movementDependency.ComputeMovementInput(
                kccMotor.CharacterForward,
                kccMotor.CharacterRight,
                kccMotor.CharacterUp,
                cameraForward,
                kccMotor.CharacterUp,
                _isInFPS);

            _movementDependency.UpdateCharacterRotation(
                ClampedDeltaTime,
                _cameraDependency.TargetYaw,
                _isInFPS);

            _kccMovementCharacterController.UpdateKCCMotor();
        }

        private void LateUpdate()
        {
            if (kccMotor == null)
                return;

            _cameraDependency.LateUpdateDependency(_isInFPS);
        }

        private void OnCamSwitchTriggered()
        {
            _cameraDependency.OnCamSwitchTriggered(ref _isInFPS);
        }

        private void OnEnable()
        {
            if (inputManager != null)
                inputManager.OnCamSwitchTriggered += OnCamSwitchTriggered;

            _cameraDependency.CameraSwitcher(_isInFPS);
            _cameraDependency.SetControllerEnabled(true);
            _movementDependency.EnableDependency();
        }

        private void OnDisable()
        {
            if (inputManager != null)
                inputManager.OnCamSwitchTriggered -= OnCamSwitchTriggered;

            _movementDependency.DisableDependency();
            _cameraDependency.SetControllerEnabled(false);
        }

        private void OnDestroy()
        {
            _movementDependency.Reset();
            _cameraDependency.ReleaseSettings();

            PlayerContext.Unregister(this);
        }

        #region Character Ground
        public Vector3 GroundNormal => kccMotor != null
            ? kccMotor.GroundingStatus.GroundNormal
            : Vector3.up;

        public bool IsStableOnGround => kccMotor != null &&
            kccMotor.GroundingStatus.IsStableOnGround;

        public bool FoundAnyGround => kccMotor != null &&
            kccMotor.GroundingStatus.FoundAnyGround;

        public Vector3 DownhillDir => kccMotor != null
            ? Vector3.ProjectOnPlane(-kccMotor.CharacterUp, kccMotor.GroundingStatus.GroundNormal).normalized
            : Vector3.zero;
        #endregion

        #region Character Axes
        public Vector3 CharacterUp => kccMotor != null ? kccMotor.CharacterUp : Vector3.up;
        public Vector3 ForwardBody => kccMotor != null ? kccMotor.CharacterForward : Vector3.forward;
        public Vector3 RightBody => kccMotor != null ? kccMotor.CharacterRight : Vector3.right;
        public Vector3 UpBody => CharacterUp;
        #endregion

        #region Misc
        public KinematicCharacterMotor Motor => kccMotor;
        public StateMachine PlayerState => _kccMovementCharacterController.PlayerStateMachine;
        public bool IsCrouching => _movementDependency.IsCrouching;
        public bool IsSliding => _movementDependency.IsSliding;
        public bool IsDashing => _movementDependency.IsDashing;
        public bool IsSwimming => _movementDependency.IsSwimming;
        public float LastLandingSpeed => _kccMovementCharacterController.LastLandingSpeed;
        public float ClampedDeltaTime => Mathf.Clamp(Time.deltaTime, 0f, 0.033f);
        #endregion
    }
}