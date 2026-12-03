using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Player.Camera.Interfaces.CameraCore;
using Player.Input;
using Player.Input.Interface;
using Player.Interfaces.Input;
using Player.PlayerSettings.Camera;
using Player.Scripts.Managers;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace Player.Camera.Core
{
    public class CameraInput : ICameraInput
    {
        private AsyncOperationHandle<CameraInputSettings> _settingsHandle;
        private bool _hasSettingsHandle;
        private CameraInputSettings _inputSettings;

        private readonly IMouse _mouse = new MouseInputHandler();
        private readonly IJoystick _joystick = new JoystickInputHandler();

        public Vector2 FinalInput { get; set; }

        public UniTask<CameraInputSettings> InstantiateAsync() => InstantiateAsync(CancellationToken.None);

        public async UniTask<CameraInputSettings> InstantiateAsync(CancellationToken cancellationToken)
        {
            try
            {
                _settingsHandle = Addressables.LoadAssetAsync<CameraInputSettings>("CameraInputSettings");
                _hasSettingsHandle = true;
                _inputSettings = await _settingsHandle.ToUniTask(cancellationToken: cancellationToken);

                if (_inputSettings == null)
                    throw new InvalidOperationException("Addressable 'CameraInputSettings' resolved to null.");

                return _inputSettings;
            }
            catch (OperationCanceledException)
            {
                ReleaseSettings();
                throw;
            }
            catch (Exception exception)
            {
                ReleaseSettings();
                Debug.LogError("Failed to load CameraInputSettings: " + exception.Message);
                throw;
            }
        }

        public void ReleaseSettings()
        {
            _inputSettings = null;
            if (!_hasSettingsHandle)
                return;
            if (_settingsHandle.IsValid())
                Addressables.Release(_settingsHandle);
            _hasSettingsHandle = false;
        }

        public Vector2 InputHandler()
        {
            var inputManager = UniversalInputManager.Instance;
            if (inputManager == null || _inputSettings == null)
                return Vector2.zero;

            var initialInput = inputManager.CameraLookInput;
            var mouse = _mouse.MouseInput(initialInput, _inputSettings);
            var joystick = _joystick.JoystickInput(initialInput, _inputSettings);

            FinalInput = UniversalInputManager.CurrentInputType switch
            {
                UniversalInputManager.TypeOfInput.Mouse => mouse,
                UniversalInputManager.TypeOfInput.Joystick => joystick,
                _ => Vector2.zero
            };

            PlayerControllerPreferences.Load();
            var preferences = PlayerControllerPreferences.Current;
            var finalInput = FinalInput * preferences.CameraSensitivityMultiplier;
            if (preferences.InvertCameraY)
                finalInput.y = -finalInput.y;

            FinalInput = finalInput;
            return FinalInput;
        }
    }
}