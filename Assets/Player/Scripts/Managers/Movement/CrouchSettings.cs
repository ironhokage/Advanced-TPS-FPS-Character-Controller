using System;
using UnityEngine;

namespace Player.Managers.Movement
{
    /// <summary>Serializable tuning values for crouch stance.</summary>
    [Serializable]
    public sealed class CrouchSettings
    {
        [Header("Crouch")]
        [Range(0.35f, 0.9f)] public float CrouchHeightRatio = 0.55f;
        [Range(0.1f, 1f)] public float CrouchMovementMultiplier = 0.55f;
    }
}