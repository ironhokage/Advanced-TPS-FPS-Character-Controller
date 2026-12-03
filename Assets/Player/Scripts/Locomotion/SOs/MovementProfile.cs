using Player.Managers.Movement;
using Player.Scripts.Camera.Core;
using UnityEngine;

namespace Player.PlayerSettings.Movement
{
    /// <summary>Reusable bundle of movement tuning assets and stance/dash/camera settings.</summary>
    [CreateAssetMenu(fileName = "MovementProfile", menuName = "Character Controller/Movement Profile")]
    public sealed class MovementProfile : ScriptableObject
    {
        public WalkSettings WalkSettings;
        public RunSettings RunSettings;
        public CrouchSlideSettings CrouchSlideSettings = new();
        public DashSettings DashSettings = new();
        public CameraMotionSettings CameraMotionSettings = new();
    }
}