using System;
using Cysharp.Threading.Tasks;
using Player.Camera.Interfaces.CameraCore;
using Player.Input;
using Player.Input.Interface;
using Player.Interfaces.Input;
using Player.PlayerSettings.Camera;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace Player.Camera.Core
{
    public class CameraInput : ICameraInput
    {
        private CameraInputSettings _inputSettings;

        private readonly IMouse _mouse = new MouseInputHandler();
        private readonly IJoystick _joystick = new JoystickInputHandler();

        public Vector2 FinalInput { get; set; }

        public async UniTask<CameraInputSettings> InstantiateAsync()
        {
            try
            {
                var handle = Addressables.LoadAssetAsync<CameraInputSettings>("CameraInputSettings");
                _inputSettings = await handle.ToUniTask();

                if (_inputSettings == null)
                    throw new InvalidOperationException("Addressable 'CameraInputSettings' resolved to null.");

                return _inputSettings;
            }
            catch (Exception exception)
            {
                Debug.LogError("Failed to load CameraInputSettings: " + exception.Message);
                throw;
            }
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

            return FinalInput;
        }
    }
}