using Player.PlayerSettings.Movement;
using UnityEngine;

namespace Player.Scripts.Locomotion.Interface
{
    public interface ICharacterMovementHandler
    {
        void UpdateVelocity(ref Vector3 currentVelocity, bool isStableOnGround, float deltaTime, Vector3 up);
        void BeforeCharacterUpdate(float deltaTime);
        void ComputeMovementInput(Vector3 charForward, Vector3 charRight, Vector3 charUp,
            Vector3 camForward, Vector3 camUp, bool isInFPS);
        void EnableDependency();
        void DisableDependency();
        void UpdateCharacterRotation(float deltaTime, float deltaAngle, bool isInFps);
        void UpdateRawInput();
        bool IsRunning { get; }
        bool IsJumpActive { get; }
        bool IsCrouching { get; }
        bool IsDashing { get; }
        MovementSettings MovementSettings { get; }
    }
}