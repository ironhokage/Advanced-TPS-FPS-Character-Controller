using System;
using UnityEngine;

namespace Player.Scripts.Camera.Core
{
    [Serializable]
    public sealed class CameraMotionSettings
    {
        public bool EnableHeadBob = true;
        public bool FirstPersonOnly = true;
        [Min(0f)] public float VerticalAmplitude = 0.035f;
        [Min(0f)] public float HorizontalAmplitude = 0.02f;
        [Min(0f)] public float Frequency = 8f;
        [Min(0f)] public float MovementThreshold = 0.1f;
        [Min(0f)] public float BlendSpeed = 10f;
    }
}