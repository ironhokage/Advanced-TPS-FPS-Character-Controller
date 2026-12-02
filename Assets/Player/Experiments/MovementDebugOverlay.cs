using Player.Scripts.Managers;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Player.Experiments
{
    /// <summary>
    /// Optional on-screen diagnostics for movement experiments.
    /// Attach this component to the same GameObject as PlayerBrainController.
    /// Press F3 to toggle the overlay.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MovementDebugOverlay : MonoBehaviour
    {
        [SerializeField] private PlayerBrainController player;
        [SerializeField] private bool visibleOnStart = true;

        private bool _visible;

        private void Awake()
        {
            _visible = visibleOnStart;

            if (player == null)
                player = GetComponent<PlayerBrainController>();

            if (player == null)
                Debug.LogWarning(
                    ${nameof(MovementDebugOverlay)} requires a {nameof(PlayerBrainController)} reference.",
                    this);
        }

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.f3Key.wasPressedThisFrame)
                _visible = !_visible;
        }

        private void OnGUI()
        {
            if (!_visible || player == null || player.Motor == null)
                return;

            var motor = player.Motor;
            var state = player.PlayerState?.CurrentState?.State;
            var fps = Time.unscaledDeltaTime > 0f
                ? 1f / Time.unscaledDeltaTime
                : 0f;

            GUILayout.BeginArea(new Rect(12f, 12f, 340f, 205f), GUI.skin.box);
            GUILayout.Label("MOVEMENT DIAGNOSTICS  [F3]");
            GUILayout.Label(${"State: {state?.GetType().Name ?? "Not initialized"}");
            GUILayout.Label(${"Speed: {motor.Velocity.magnitude:F2} m/s");
            GUILayout.Label(${"Velocity: {motor.Velocity}");
            GUILayout.Label(${"Grounded: {motor.GroundingStatus.IsStableOnGround}");
            GUILayout.Label(${"Found ground: {motor.GroundingStatus.FoundAnyGround}");
            GUILayout.Label(${"Ground normal: {motor.GroundingStatus.GroundNormal}");
            GUILayout.Label(${"Frame rate: {fps:F0} FPS");
            GUILayout.EndArea();
        }
    }
}