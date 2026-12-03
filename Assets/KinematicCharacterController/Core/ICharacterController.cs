using UnityEngine;

namespace KinematicCharacterController
{
    /// <summary>
    /// Supplies gameplay-specific rotation, velocity and collision policy to a KinematicCharacterMotor.
    /// Assign an implementation to the motor's CharacterController property before its first simulation tick.
    /// </summary>
    /// <remarks>
    /// Per simulation tick, the motor calls BeforeCharacterUpdate, performs phase-one grounding and
    /// attachment work, calls PostGroundingUpdate when grounding is enabled, then calls UpdateRotation
    /// and UpdateVelocity during phase two before AfterCharacterUpdate. Collision callbacks are invoked
    /// during the corresponding physics queries.
    /// </remarks>
    public interface ICharacterController
    {
        /// <summary>Updates the character's target rotation for this simulation step.</summary>
        void UpdateRotation(ref Quaternion currentRotation, float deltaTime);

        /// <summary>Updates the character's base velocity for this simulation step.</summary>
        void UpdateVelocity(ref Vector3 currentVelocity, float deltaTime);

        /// <summary>Called at the beginning of phase one, before the motor processes movement.</summary>
        void BeforeCharacterUpdate(float deltaTime);

        /// <summary>Called after ground probing and before attached-rigidbody velocity is applied.</summary>
        void PostGroundingUpdate(float deltaTime);

        /// <summary>Called after phase two has completed movement and collision processing.</summary>
        void AfterCharacterUpdate(float deltaTime);

        /// <summary>Returns whether a collider should participate in motor collision queries.</summary>
        bool IsColliderValidForCollisions(Collider coll);

        /// <summary>Called for a collider hit during ground probing.</summary>
        void OnGroundHit(Collider hitCollider, Vector3 hitNormal, Vector3 hitPoint, ref HitStabilityReport hitStabilityReport);

        /// <summary>Called for a collider hit during the movement sweep.</summary>
        void OnMovementHit(Collider hitCollider, Vector3 hitNormal, Vector3 hitPoint, ref HitStabilityReport hitStabilityReport);

        /// <summary>Allows custom rules to modify the stability report produced for a collision.</summary>
        void ProcessHitStabilityReport(Collider hitCollider, Vector3 hitNormal, Vector3 hitPoint,
            Vector3 atCharacterPosition, Quaternion atCharacterRotation, ref HitStabilityReport hitStabilityReport);

        /// <summary>Called when a discrete collision is detected outside the motor's movement capsule casts.</summary>
        void OnDiscreteCollisionDetected(Collider hitCollider);
    }
}
