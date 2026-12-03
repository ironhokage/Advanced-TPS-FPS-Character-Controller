using UnityEngine;

namespace Player.Testing.Math
{
    /// <summary>Pure movement calculations shared by runtime systems and EditMode tests.</summary>
    public static class MovementMath
    {
        public static float CalculateCrouchHeight(float standingHeight, float radius, float heightRatio)
        {
            var minimumHeight = Mathf.Max(0.01f, radius * 2f + 0.01f);
            return Mathf.Max(minimumHeight, standingHeight * Mathf.Clamp(heightRatio, 0.35f, 1f));
        }

        public static float AdvanceTimer(float remaining, float deltaTime)
        {
            return Mathf.Max(0f, remaining - Mathf.Max(0f, deltaTime));
        }

        public static bool IsWithinCoyoteWindow(float remaining)
        {
            return remaining > 0f;
        }

        public static bool ShouldConsumeJumpBuffer(float remaining, bool isStableOnGround)
        {
            return remaining > 0f && isStableOnGround;
        }

        public static float CalculateLandingImpactSpeed(float previousVerticalSpeed)
        {
            return Mathf.Max(0f, -previousVerticalSpeed);
        }

    }
}