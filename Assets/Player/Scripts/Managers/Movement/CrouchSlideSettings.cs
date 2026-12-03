using System;
using UnityEngine;

namespace Player.Managers.Movement
{
    /// <summary>Serializable tuning values for crouch and slide movement.</summary>
    [Serializable]
    public sealed class CrouchSlideSettings
    {
        [Header("Crouch")]
        [Range(0.35f, 0.9f)] public float CrouchHeightRatio = 0.55f;
        [Range(0.1f, 1f)] public float CrouchMovementMultiplier = 0.55f;

        [Header("Slide")]
        public bool EnableSlide = true;
        [Min(0f)] public float MinimumSlideStartSpeed = 6.5f;
        [Min(0f)] public float SlideFriction = 4.5f;
        [Min(0.1f)] public float MaximumSlideDuration = 1.2f;
        [Min(0f)] public float SlideSteeringDegreesPerSecond = 80f;
        [Min(0f)] public float SlideStopSpeed = 1.5f;
    }
}