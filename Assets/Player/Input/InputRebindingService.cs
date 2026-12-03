using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Player.Input
{
    /// <summary>Interactive Input System rebinding with PlayerPrefs-backed override persistence.</summary>
    public sealed class InputRebindingService
    {
        private const string OverridesKey = "AdvancedTPSFPSController.InputBindingOverrides";
        private readonly InputActionAsset _actions;
        private InputActionRebindingExtensions.RebindingOperation _activeOperation;

        public event Action<string> OnBindingRebound;

        public InputRebindingService(InputActionAsset actions)
        {
            _actions = actions;
        }

        public void LoadOverrides()
        {
            if (_actions == null)
                return;

            var json = PlayerPrefs.GetString(OverridesKey, string.Empty);
            if (string.IsNullOrEmpty(json))
                return;

            try
            {
                _actions.LoadBindingOverridesFromJson(json);

                // Dash moved from Space to Left Alt so Space can be the primary
                // jump key. Remove only the obsolete saved Dash override.
                var dash = _actions.FindAction("Dash", false);
                var removedLegacyDashBinding = false;
                if (dash != null)
                {
                    for (var i = 0; i < dash.bindings.Count; i++)
                    {
                        if (dash.bindings[i].overridePath == "<Keyboard>/space")
                        {
                            dash.RemoveBindingOverride(i);
                            removedLegacyDashBinding = true;
                        }
                    }
                }

                if (removedLegacyDashBinding)
                    SaveOverrides();
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"Could not load saved input overrides: {exception.Message}");
            }
        }

        public string GetBindingDisplayString(string actionName, int bindingIndex)
        {
            var action = _actions != null ? _actions.FindAction(actionName, false) : null;
            if (action == null || bindingIndex < 0 || bindingIndex >= action.bindings.Count)
                return string.Empty;

            return action.GetBindingDisplayString(bindingIndex);
        }

        public void StartRebinding(string actionName, int bindingIndex)
        {
            if (_actions == null)
            {
                Debug.LogError("Cannot rebind input: InputActionAsset is missing.");
                return;
            }

            var action = _actions.FindAction(actionName, false);
            if (action == null)
            {
                Debug.LogError($"Cannot rebind input: action '{actionName}' was not found.");
                return;
            }

            if (!action.enabled)
            {
                Debug.LogWarning($"Cannot rebind '{actionName}' while its action map is disabled.");
                return;
            }

            if (bindingIndex < 0 || bindingIndex >= action.bindings.Count)
            {
                Debug.LogError($"Cannot rebind input: binding index {bindingIndex} is invalid for '{actionName}'.");
                return;
            }

            CancelRebinding();
            action.Disable();

            _activeOperation = action.PerformInteractiveRebinding(bindingIndex)
                .OnComplete(operation =>
                {
                    operation.Dispose();
                    _activeOperation = null;
                    action.Enable();
                    SaveOverrides();
                    OnBindingRebound?.Invoke(actionName);
                })
                .OnCancel(operation =>
                {
                    operation.Dispose();
                    _activeOperation = null;
                    action.Enable();
                });

            _activeOperation.Start();
        }

        public void ResetOverrides()
        {
            CancelRebinding();
            _actions?.RemoveAllBindingOverrides();
            SaveOverrides();
        }

        public void CancelRebinding()
        {
            var operation = _activeOperation;
            if (operation == null)
                return;

            _activeOperation = null;
            operation.Cancel();
        }

        private void SaveOverrides()
        {
            if (_actions == null)
                return;

            PlayerPrefs.SetString(OverridesKey, _actions.SaveBindingOverridesAsJson());
            PlayerPrefs.Save();
        }
    }
}