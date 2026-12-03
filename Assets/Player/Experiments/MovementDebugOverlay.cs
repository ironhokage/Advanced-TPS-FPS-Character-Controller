using Player.Scripts.Managers;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Player.Experiments
{
    /// <summary>
    /// Optional on-screen and scene-view diagnostics for movement experiments.
    /// Attach to the same GameObject as PlayerBrainController and press F3 to toggle the overlay.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MovementDebugOverlay : MonoBehaviour
    {
        [SerializeField] private PlayerBrainController player;
        [SerializeField] private bool visibleOnStart = true;
        [SerializeField] private bool drawVelocityAndGroundGizmos = true;
        [SerializeField] private MovementPerformanceMonitor performanceMonitor;
        [SerializeField, Min(0.1f)] private float velocityGizmoScale = 0.25f;
        [SerializeField, Min(0.1f)] private float groundNormalGizmoLength = 1.25f;

        private bool _visible;

        private void Awake()
        {
            _visible = visibleOnStart;

            if (player == null)
                player = GetComponent<PlayerBrainController>();

            if (performanceMonitor == null)
                performanceMonitor = GetComponent<MovementPerformanceMonitor>();

            if (player == null)
                Debug.LogWarning(
                    $"{nameof(MovementDebugOverlay)} requires a {nameof(PlayerBrainController)} reference.",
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
            var frameTime = Time.unscaledDeltaTime;
            var fps = frameTime > 0f ? 1f / frameTime : 0f;
            var verticalSpeed = Vector3.Dot(motor.Velocity, motor.CharacterUp);
            var horizontalSpeed = Vector3.ProjectOnPlane(motor.Velocity, motor.CharacterUp).magnitude;

            GUILayout.BeginArea(new Rect(12f, 12f, 400f, 430f), GUI.skin.box);
            GUILayout.Label("MOVEMENT DIAGNOSTICS  [F3]");
            GUILayout.Label($"State: {state?.GetType().Name ?? "Not initialized"}");
            GUILayout.Label($"Speed: {motor.Velocity.magnitude:F2} m/s");
            GUILayout.Label($"Horizontal / vertical: {horizontalSpeed:F2} / {verticalSpeed:F2} m/s");
            GUILayout.Label($"Velocity: {motor.Velocity}");
            GUILayout.Label($"Grounded: {motor.GroundingStatus.IsStableOnGround}");
            GUILayout.Label($"Last landing impact: {player.LastLandingSpeed:F2} m/s");
            GUILayout.Label($"Crouching / sliding: {player.IsCrouching} / {player.IsSliding}");
            GUILayout.Label($"Dashing / swimming: {player.IsDashing} / {player.IsSwimming}");
            GUILayout.Label($"Found ground: {motor.GroundingStatus.FoundAnyGround}");
            GUILayout.Label($"Ground normal: {motor.GroundingStatus.GroundNormal}");
            GUILayout.Label($"Slope angle: {Vector3.Angle(motor.GroundingStatus.GroundNormal, motor.CharacterUp):F1}°");
            GUILayout.Label($"Ground collider: {motor.GroundingStatus.GroundCollider?.name ?? "None"}");
            GUILayout.Label($"Snap prevented: {motor.GroundingStatus.SnappingPrevented}");
            GUILayout.Label($"Frame rate: {fps:F0} FPS");
            if (performanceMonitor != null)
            {
                GUILayout.Label(performanceMonitor.HasMainThread
                    ? $"Main thread: {performanceMonitor.MainThreadMilliseconds:F2} ms"
                    : "Main thread: unavailable");
                GUILayout.Label(performanceMonitor.HasRenderThread
                    ? $"Render thread: {performanceMonitor.RenderThreadMilliseconds:F2} ms"
                    : "Render thread: unavailable");
                GUILayout.Label(performanceMonitor.HasGpuFrame
                    ? $"GPU frame: {performanceMonitor.GpuFrameMilliseconds:F2} ms"
                    : "GPU frame: unavailable");
                GUILayout.Label(performanceMonitor.HasGcAllocated
                    ? $"GC allocated/frame: {performanceMonitor.GcAllocatedBytes} B"
                    : "GC allocated/frame: unavailable");
                GUILayout.Label(performanceMonitor.HasSystemMemory
                    ? $"System memory: {performanceMonitor.SystemMemoryBytes / (1024f * 1024f):F1} MB"
                    : "System memory: unavailable");
            }
            GUILayout.EndArea();
        }

        private void OnDrawGizmosSelected()
        {
            if (!drawVelocityAndGroundGizmos || !Application.isPlaying)
                return;

            var activePlayer = player != null ? player : GetComponent<PlayerBrainController>();
            if (activePlayer == null || activePlayer.Motor == null)
                return;

            var motor = activePlayer.Motor;
            var origin = motor.transform.position;

            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(origin, origin + motor.Velocity * velocityGizmoScale);

            if (motor.GroundingStatus.FoundAnyGround)
            {
                Gizmos.color = Color.yellow;
                Gizmos.DrawLine(
                    origin,
                    origin + motor.GroundingStatus.GroundNormal * groundNormalGizmoLength);
            }
        }
    }
}