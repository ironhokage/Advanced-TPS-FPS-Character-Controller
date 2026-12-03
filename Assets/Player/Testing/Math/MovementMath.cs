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

        public static float CalculateSlideSpeed(float currentSpeed, float friction, float deltaTime)
        {
            return Mathf.Max(0f, currentSpeed - Mathf.Max(0f, friction) * Mathf.Max(0f, deltaTime));
        }

        public static Vector3 CalculateSteeredDirection(
            Vector3 currentDirection,
            Vector3 inputDirection,
            float steeringDegreesPerSecond,
            float deltaTime,
            Vector3 up)
        {
            var current = Vector3.ProjectOnPlane(currentDirection, up);
            var input = Vector3.ProjectOnPlane(inputDirection, up);

            if (input.sqrMagnitude <= 0.0001f)
                return current.sqrMagnitude > 0.0001f ? current.normalized : Vector3.zero;

            if (current.sqrMagnitude <= 0.0001f)
                return input.normalized;

            return Vector3.RotateTowards(
                current.normalized,
                input.normalized,
                Mathf.Max(0f, steeringDegreesPerSecond) * Mathf.Deg2Rad * Mathf.Max(0f, deltaTime),
                0f).normalized;
        }
    }
}