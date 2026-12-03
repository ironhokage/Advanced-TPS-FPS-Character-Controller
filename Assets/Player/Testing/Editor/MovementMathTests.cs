using NUnit.Framework;
using Player.Testing.Math;
using UnityEngine;

namespace Player.Tests
{
    public sealed class MovementMathTests
    {
        [Test]
        public void CrouchHeightNeverDropsBelowCapsuleDiameter()
        {
            var height = MovementMath.CalculateCrouchHeight(2f, 0.5f, 0.35f);
            Assert.That(height, Is.GreaterThanOrEqualTo(1.01f));
        }

        [Test]
        public void CrouchHeightUsesConfiguredRatioWhenValid()
        {
            var height = MovementMath.CalculateCrouchHeight(2f, 0.4f, 0.6f);
            Assert.That(height, Is.EqualTo(1.2f).Within(0.0001f));
        }

        [Test]
        public void CoyoteWindowAndJumpBufferRespectTheirBoundaries()
        {
            Assert.That(MovementMath.IsWithinCoyoteWindow(0.001f), Is.True);
            Assert.That(MovementMath.IsWithinCoyoteWindow(0f), Is.False);
            Assert.That(MovementMath.ShouldConsumeJumpBuffer(0.1f, true), Is.True);
            Assert.That(MovementMath.ShouldConsumeJumpBuffer(0.1f, false), Is.False);
            Assert.That(MovementMath.AdvanceTimer(0.1f, 0.2f), Is.Zero);
        }

        [Test]
        public void LandingImpactUsesOnlyDownwardVerticalSpeed()
        {
            Assert.That(MovementMath.CalculateLandingImpactSpeed(-8f), Is.EqualTo(8f));
            Assert.That(MovementMath.CalculateLandingImpactSpeed(3f), Is.Zero);
        }


    }
}