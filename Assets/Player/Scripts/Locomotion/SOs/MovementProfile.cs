using Player.Managers.Movement;
using Player.Scripts.PlayerSettings.Movement;
using Player.PlayerSettings.Jump;
using UnityEngine;
using UnityEngine.Serialization;

namespace Player.PlayerSettings.Movement
{
    /// <summary>Reusable bundle of movement tuning assets and crouch/dash settings.</summary>
    [CreateAssetMenu(fileName = "MovementProfile", menuName = "Character Controller/Movement Profile")]
    public sealed class MovementProfile : ScriptableObject
    {
        public MovementSettings GroundMovementSettings;
        public InAirMovementSettings InAirMovementSettings;
        public JumpSettings JumpSettings;
        public WalkSettings WalkSettings;
        public RunSettings RunSettings;
        [FormerlySerializedAs("CrouchSlideSettings")]
        public CrouchSettings CrouchSettings = new();
        public DashSettings DashSettings = new();
    }
}