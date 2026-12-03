using UnityEngine;

namespace KinematicCharacterController
{
    /// <summary>
    /// Supplies the target world pose for a PhysicsMover on each fixed simulation step.
    /// </summary>
    /// <remarks>
    /// Implementations should calculate a deterministic goal pose from the supplied delta time.
    /// The mover derives linear and angular velocity from the difference between its current
    /// transient pose and the returned goal pose. Do not directly move the Transform or Rigidbody
    /// from this callback; return the desired pose through the out parameters instead.
    /// </remarks>
    public interface IMoverController
    {
        /// <summary>Returns the target world position and rotation for this simulation step.</summary>
        void UpdateMovement(out Vector3 goalPosition, out Quaternion goalRotation, float deltaTime);
    }
}
