using Player.Managers.Movement;
using Player.Scripts.StateMachines.Base;
using UnityEngine;

namespace Player.StateMachines.MovementStates
{
    public sealed class SwimmingState : BaseState
    {
        public SwimmingState(KCCMovementCharacterController controller, Animator animator)
            : base(controller, animator) { }
    }
}