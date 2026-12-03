using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Player.Input
{
    [DefaultExecutionOrder(-90)]
    public class UniversalInputManager : MonoBehaviour
    {
        public static UniversalInputManager Instance { get; private set; }

        [Header("Input Actions Reference")]
        [SerializeField] private PlayerInput playerInputActions;
        [SerializeField] private string playerActionMapName = "Player";
        [SerializeField] private bool debugInputs = true;

        public enum TypeOfInput
        {
            None,
            Mouse,
            Keyboard,
            Joystick,
            GamepadButtons
        }

        private InputActionMap _playerMap;
        private InputDevice _lastInputDevice;
        private InputRebindingService _rebindingService;
        private readonly List<ActionBinding> _registeredBindings = new();

        private sealed class ActionBinding
        {
            public InputAction Action;
            public Action<InputAction.CallbackContext> Performed;
            public Action<InputAction.CallbackContext> Canceled;
        }

        public event Action OnJumpTriggered;
        public event Action OnJumpReleased;
        public event Action OnCrouchTriggered;
        public event Action OnCrouchReleased;
        public event Action OnRunStarted;
        public event Action OnRunStopped;
        public event Action OnDashTriggered;
        public event Action OnDashReleased;
        public event Action OnCamSwitchTriggered;
        public event Action OnCamSwitchReleased;
        public event Action<string> OnBindingRebound;

        public Vector2 MoveInput { get; private set; }
        public Vector2 CameraLookInput { get; private set; }
        public Vector2 ZoomInput { get; private set; }

        public static TypeOfInput CurrentInputType { get; private set; } = TypeOfInput.None;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
            InitializeInput();
        }

        private void InitializeInput()
        {
            if (playerInputActions == null || playerInputActions.actions == null)
            {
                Debug.LogError("UniversalInputManager: PlayerInput / InputActionAsset is missing.", this);
                return;
            }

            _playerMap = playerInputActions.actions.FindActionMap(playerActionMapName, false);
            if (_playerMap == null)
            {
                Debug.LogError($"UniversalInputManager: Action Map '{playerActionMapName}' was not found.", this);
                return;
            }

            _rebindingService = new InputRebindingService(playerInputActions.actions);
            _rebindingService.OnBindingRebound += actionName => OnBindingRebound?.Invoke(actionName);
            _rebindingService.LoadOverrides();
            RegisterPlayerInputActions();
        }

        private void RegisterPlayerInputActions()
        {
            BindAction(
                "Move",
                context =>
                {
                    MoveInput = Vector2.ClampMagnitude(context.ReadValue<Vector2>(), 1f);
                    DetectInputDevice(context);
                    LogInput($"[Input] Move: {MoveInput}");
                },
                context =>
                {
                    MoveInput = Vector2.zero;
                    DetectInputDevice(context);
                    LogInput("[Input] Move: Canceled");
                });

            BindAction(
                "CameraLook",
                context =>
                {
                    CameraLookInput = context.ReadValue<Vector2>();
                    DetectInputDevice(context);
                    LogInput($"[Input] CameraLook: {CameraLookInput}");
                },
                _ => CameraLookInput = Vector2.zero);

            BindAction(
                "Jump",
                context =>
                {
                    OnJumpTriggered?.Invoke();
                    DetectInputDevice(context);
                    LogInput("[Input] Jump: Triggered");
                },
                context =>
                {
                    OnJumpReleased?.Invoke();
                    DetectInputDevice(context);
                    LogInput("[Input] Jump: Released");
                });

            BindAction(
                "CamSwitch",
                context =>
                {
                    OnCamSwitchTriggered?.Invoke();
                    DetectInputDevice(context);
                    LogInput("[Input] Camera switch: Triggered");
                },
                context =>
                {
                    OnCamSwitchReleased?.Invoke();
                    DetectInputDevice(context);
                    LogInput("[Input] Camera switch: Released");
                });

            BindAction(
                "Run",
                context =>
                {
                    OnRunStarted?.Invoke();
                    DetectInputDevice(context);
                    LogInput("[Input] Run: Started");
                },
                context =>
                {
                    OnRunStopped?.Invoke();
                    DetectInputDevice(context);
                    LogInput("[Input] Run: Stopped");
                });

            BindAction(
                "Crouch",
                context =>
                {
                    OnCrouchTriggered?.Invoke();
                    DetectInputDevice(context);
                    LogInput("[Input] Crouch: Started");
                },
                context =>
                {
                    OnCrouchReleased?.Invoke();
                    DetectInputDevice(context);
                    LogInput("[Input] Crouch: Released");
                });

            BindAction(
                "Zoom",
                context =>
                {
                    ZoomInput = context.ReadValue<Vector2>();
                    DetectInputDevice(context);
                    LogInput($"[Input] Zoom: {ZoomInput}");
                },
                context =>
                {
                    ZoomInput = Vector2.zero;
                    DetectInputDevice(context);
                });

            BindAction(
                "Dash",
                context =>
                {
                    OnDashTriggered?.Invoke();
                    DetectInputDevice(context);
                    LogInput("[Input] Dash: Triggered");
                },
                context =>
                {
                    OnDashReleased?.Invoke();
                    DetectInputDevice(context);
                    LogInput("[Input] Dash: Released");
                });
        }

        private void BindAction(
            string actionName,
            Action<InputAction.CallbackContext> performed,
            Action<InputAction.CallbackContext> canceled)
        {
            var action = _playerMap != null
                ? _playerMap.FindAction(actionName, false)
                : null;

            if (action == null)
            {
                Debug.LogError(
                    $"UniversalInputManager: Required action '{actionName}' was not found in map '{playerActionMapName}'.",
                    this);
                return;
            }

            if (performed != null)
                action.performed += performed;

            if (canceled != null)
                action.canceled += canceled;

            _registeredBindings.Add(new ActionBinding
            {
                Action = action,
                Performed = performed,
                Canceled = canceled
            });
        }

        private void DetectInputDevice(InputAction.CallbackContext context)
        {
            var device = context.control != null ? context.control.device : null;
            if (device == null)
                return;

            _lastInputDevice = device;
            CurrentInputType = device switch
            {
                Mouse => TypeOfInput.Mouse,
                Keyboard => TypeOfInput.Keyboard,
                Gamepad => TypeOfInput.Joystick,
                Joystick => TypeOfInput.Joystick,
                _ => CurrentInputType
            };

            if (debugInputs)
                Debug.Log($"Device: {device.displayName} | Control: {context.control.displayName}");
        }

        private void OnDeviceChange(InputDevice device, InputDeviceChange change)
        {
            if (change != InputDeviceChange.Added && change != InputDeviceChange.Removed)
                return;

            if (change == InputDeviceChange.Removed && ReferenceEquals(device, _lastInputDevice))
            {
                _lastInputDevice = null;
                CurrentInputType = TypeOfInput.None;
                MoveInput = Vector2.zero;
                CameraLookInput = Vector2.zero;
                ZoomInput = Vector2.zero;
            }

            if (debugInputs)
                Debug.Log($"Device '{device}' was {change}");
        }

        private void OnEnable()
        {
            _playerMap?.Enable();
            InputSystem.onDeviceChange += OnDeviceChange;
        }

        private void OnDisable()
        {
            _rebindingService?.CancelRebinding();
            _playerMap?.Disable();
            InputSystem.onDeviceChange -= OnDeviceChange;

            MoveInput = Vector2.zero;
            CameraLookInput = Vector2.zero;
            ZoomInput = Vector2.zero;
            if (Instance == this)
                CurrentInputType = TypeOfInput.None;
        }

        public void StartRebinding(string actionName, int bindingIndex)
        {
            _rebindingService?.StartRebinding(actionName, bindingIndex);
        }

        public string GetBindingDisplayString(string actionName, int bindingIndex)
        {
            return _rebindingService?.GetBindingDisplayString(actionName, bindingIndex) ?? string.Empty;
        }

        public void ResetBindingOverrides()
        {
            _rebindingService?.ResetOverrides();
        }

        private void OnDestroy()
        {
            _rebindingService?.CancelRebinding();
            UnregisterPlayerInputActions();
            if (Instance == this)
            {
                Instance = null;
                CurrentInputType = TypeOfInput.None;
            }
        }

        private void UnregisterPlayerInputActions()
        {
            foreach (var binding in _registeredBindings)
            {
                if (binding.Action == null)
                    continue;

                if (binding.Performed != null)
                    binding.Action.performed -= binding.Performed;

                if (binding.Canceled != null)
                    binding.Action.canceled -= binding.Canceled;
            }

            _registeredBindings.Clear();
        }

        private void LogInput(string message)
        {
            if (debugInputs)
                Debug.Log(message);
        }
    }
}