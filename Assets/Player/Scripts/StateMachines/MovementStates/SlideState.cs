using Player.Managers.Movement;
using Player.Scripts.StateMachines.Base;
using UnityEngine;

namespace Player.StateMachines.MovementStates
{
    public sealed class SlideState : BaseState
    {
        public SlideState(KCCMovementCharacterController controller, Animator animator)
            : base(controller, animator) { }
    }
}