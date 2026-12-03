using UnityEngine;

namespace Player.PlayerSettings.Camera
{
    [CreateAssetMenu(fileName = "CameraFOVSettings", menuName = "Scriptable Objects/CameraFOVSettings")]
    public class CameraFOVSettings : ScriptableObject
    {
        [Header("Feature Status")]
        public bool enabled = true;

        [Header("Smoothing")]
        [Tooltip("SmoothDamp time for all dynamic FOV changes.")]
        [Min(0.01f)] public float FOVSmoothTime = 0.35f;
        [Min(0.1f)] public float AccelerationResponse = 5f;

        [Header("Dynamic FOV in degrees")]
        [Tooltip("Maximum additional FOV at full run speed.")]
        [Range(0f, 15f)] public float RunFOVBoost = 7f;
        [Tooltip("Short FOV response to positive acceleration.")]
        [Range(0f, 8f)] public float AccelerationFOVBoost = 2f;
        [Tooltip("Additional FOV while looking up or down.")]
        [Range(0f, 10f)] public float MaxPitchFOVOffset = 4f;
        [Range(0f, 5f)] public float MaxSlopeFOVOffset = 2f;
        [Range(0f, 5f)] public float MaxStopFOVOffset = 1f;
        [Range(40f, 70f)] public float MinFieldOfView = 55f;
        [Range(70f, 110f)] public float MaxFieldOfView = 90f;

        [Header("Response Curves")]
        public AnimationCurve fovRunStateCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
        public AnimationCurve fovDownhillSlopeStateCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
        public AnimationCurve fovUphillSlopeStateCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
    }
}