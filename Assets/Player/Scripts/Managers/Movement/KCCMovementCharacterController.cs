using KinematicCharacterController;
using Player.Managers.Interfaces;
using Player.PlayerSettings.Movement;
using Player.Scripts.Locomotion.Interface;
using Player.Scripts.StateMachines.Base;
using Player.Scripts.StateMachines.MovementStates;
using Player.StateMachines.Base;
using Player.StateMachines.MovementStates;
using Player.StateMachines.SpecialStates;
using Player.Testing.Math;
using UnityEngine;

namespace Player.Managers.Movement
{
    public class KCCMovementCharacterController : 
        IKCCMovement,
        ICharacterController
    {
        #region Initialization Variables
        public WalkSettings WalkSettings { get; set; }
        public RunSettings RunSettings { get; set; }
        #endregion
        
        #region Misc
        public KinematicCharacterMotor Motor { get; set; }
        public StateMachine PlayerStateMachine { get; set; }
        public ICharacterMovementHandler MovementHandler { get; set; }
        #endregion
        
        private bool _isInitialized;
        private bool _wasStableGrounded;
        private float _lastAirVerticalSpeed;
        public float LastLandingSpeed { get; private set; }
        
        public void AwakeKCCMotor()
        {
            SetupStateMachine();
            _isInitialized = true;
        }

        public void FixedUpdateKCCMotor()
        {
            if (_isInitialized && MovementHandler != null && PlayerStateMachine != null)
                PlayerStateMachine.FixedUpdate();
        }
        
        public void UpdateKCCMotor()
        {
            if (!_isInitialized || MovementHandler == null || PlayerStateMachine == null) return;
            try
            {
                PlayerStateMachine.Update(); 
            }
            catch (System.Exception e) { Debug.LogError($"StateMachine error: {e}"); }
        }

        #region Setup Procedures
        private void SetupStateMachine()
        {
            if (Motor == null || MovementHandler == null)
                throw new System.InvalidOperationException("The KCC motor and movement handler must be assigned before state machine setup.");

            PlayerStateMachine = new StateMachine();

            var idleState = new IdleState(this, animator: null);
            var walkState = new WalkState(this, animator: null, WalkSettings, MovementHandler);
            var runState = new RunState(this, animator: null, RunSettings, MovementHandler);
            var jumpState = new JumpState(this, animator: null);
            var inAirState = new InAirState(this, animator: null);
            var crouchState = new CrouchState(this, animator: null);
            var slideState = new SlideState(this, animator: null);
            var dashState = new DashState(this, animator: null);
            var swimmingState = new SwimmingState(this, animator: null);

            // Global transitions are registered first so jump and airborne
            // states take priority over ordinary ground locomotion transitions.
            Any(swimmingState, () => MovementHandler.IsSwimming);
            Any(jumpState, () => IsStableOnGround && MovementHandler.IsJumpActive);
            Any(dashState, () => MovementHandler.IsDashing);
            Any(inAirState, () => !IsStableOnGround);
            Any(slideState, () => IsStableOnGround && MovementHandler.IsSliding);
            Any(crouchState, () => IsStableOnGround &&
                MovementHandler.IsCrouching && !MovementHandler.IsSliding);

            // Idle transitions.
            At(idleState, runState, () => IsStableOnGround && MovementHandler.IsRunning && HorizontalSpeed > 0.05f);
            At(idleState, walkState, () => IsStableOnGround && !MovementHandler.IsRunning && HorizontalSpeed > 0.05f);

            // Ground locomotion transitions.
            At(walkState, idleState, () => IsStableOnGround && !MovementHandler.IsRunning && HorizontalSpeed <= 0.05f);
            At(walkState, runState, () => IsStableOnGround && MovementHandler.IsRunning);
            At(runState, idleState, () => IsStableOnGround && !MovementHandler.IsRunning && HorizontalSpeed <= 0.05f);
            At(runState, walkState, () => IsStableOnGround && !MovementHandler.IsRunning && HorizontalSpeed > 0.05f);

            // Dash and swimming return to the correct locomotion state when they end.
            At(dashState, inAirState, () => !IsStableOnGround && !MovementHandler.IsDashing);
            At(dashState, crouchState, () => IsStableOnGround && !MovementHandler.IsDashing && MovementHandler.IsCrouching);
            At(dashState, slideState, () => IsStableOnGround && !MovementHandler.IsDashing && MovementHandler.IsSliding);
            At(dashState, idleState, () => IsStableOnGround && !MovementHandler.IsDashing && !MovementHandler.IsCrouching && !MovementHandler.IsSliding && HorizontalSpeed <= 0.05f);
            At(dashState, runState, () => IsStableOnGround && !MovementHandler.IsDashing && !MovementHandler.IsCrouching && !MovementHandler.IsSliding && MovementHandler.IsRunning && HorizontalSpeed > 0.05f);
            At(dashState, walkState, () => IsStableOnGround && !MovementHandler.IsDashing && !MovementHandler.IsCrouching && !MovementHandler.IsSliding && !MovementHandler.IsRunning && HorizontalSpeed > 0.05f);

            At(swimmingState, inAirState, () => !MovementHandler.IsSwimming && !IsStableOnGround);
            At(swimmingState, crouchState, () => !MovementHandler.IsSwimming && IsStableOnGround && MovementHandler.IsCrouching);
            At(swimmingState, idleState, () => !MovementHandler.IsSwimming && IsStableOnGround && !MovementHandler.IsCrouching && HorizontalSpeed <= 0.05f);
            At(swimmingState, runState, () => !MovementHandler.IsSwimming && IsStableOnGround && !MovementHandler.IsCrouching && MovementHandler.IsRunning && HorizontalSpeed > 0.05f);
            At(swimmingState, walkState, () => !MovementHandler.IsSwimming && IsStableOnGround && !MovementHandler.IsCrouching && !MovementHandler.IsRunning && HorizontalSpeed > 0.05f);

            // Stance transitions restore the appropriate locomotion state.
            At(crouchState, idleState, () => IsStableOnGround && !MovementHandler.IsCrouching && HorizontalSpeed <= 0.05f);
            At(crouchState, runState, () => IsStableOnGround && !MovementHandler.IsCrouching && MovementHandler.IsRunning && HorizontalSpeed > 0.05f);
            At(crouchState, walkState, () => IsStableOnGround && !MovementHandler.IsCrouching && !MovementHandler.IsRunning && HorizontalSpeed > 0.05f);
            At(slideState, crouchState, () => IsStableOnGround && !MovementHandler.IsSliding && MovementHandler.IsCrouching);
            At(slideState, idleState, () => IsStableOnGround && !MovementHandler.IsSliding && !MovementHandler.IsCrouching && HorizontalSpeed <= 0.05f);
            At(slideState, runState, () => IsStableOnGround && !MovementHandler.IsSliding && !MovementHandler.IsCrouching && MovementHandler.IsRunning && HorizontalSpeed > 0.05f);
            At(slideState, walkState, () => IsStableOnGround && !MovementHandler.IsSliding && !MovementHandler.IsCrouching && !MovementHandler.IsRunning && HorizontalSpeed > 0.05f);

            // Landing transitions restore the appropriate ground locomotion state.
            At(jumpState, idleState, () => IsStableOnGround && !MovementHandler.IsJumpActive && HorizontalSpeed <= 0.05f);
            At(jumpState, runState, () => IsStableOnGround && !MovementHandler.IsJumpActive && MovementHandler.IsRunning && HorizontalSpeed > 0.05f);
            At(jumpState, walkState, () => IsStableOnGround && !MovementHandler.IsJumpActive && !MovementHandler.IsRunning && HorizontalSpeed > 0.05f);

            At(inAirState, idleState, () => IsStableOnGround && HorizontalSpeed <= 0.05f);
            At(inAirState, runState, () => IsStableOnGround && MovementHandler.IsRunning && HorizontalSpeed > 0.05f);
            At(inAirState, walkState, () => IsStableOnGround && !MovementHandler.IsRunning && HorizontalSpeed > 0.05f);

            PlayerStateMachine.SetState(idleState);
        }

        private bool IsStableOnGround =>
            Motor != null && Motor.GroundingStatus.IsStableOnGround;

        private float HorizontalSpeed =>
            Motor != null
                ? Vector3.ProjectOnPlane(Motor.Velocity, Motor.CharacterUp).magnitude
                : 0f;
        #endregion

        #region State Machine Helpers
        private void At(IState from, IState to, System.Func<bool> condition) =>
            PlayerStateMachine.AddTransition(from, to, new FuncPredicate(condition));

        private void Any(IState to, System.Func<bool> condition) =>
            PlayerStateMachine.AddAnyTransition(to, new FuncPredicate(condition));
        #endregion

        #region ICharacterController Implementation
        public void UpdateRotation(ref Quaternion currentRotation, float deltaTime) { }
        public void UpdateVelocity(ref Vector3 currentVelocity, float deltaTime) => MovementHandler?.UpdateVelocity(ref currentVelocity, 
            Motor.GroundingStatus.IsStableOnGround, deltaTime, Motor.CharacterUp);
        public void BeforeCharacterUpdate(float deltaTime) => MovementHandler?.BeforeCharacterUpdate(deltaTime); 
        public void AfterCharacterUpdate(float deltaTime) { }
        public void PostGroundingUpdate(float deltaTime)
        {
            if (Motor == null)
                return;

            var isStableGrounded = Motor.GroundingStatus.IsStableOnGround;
            if (isStableGrounded && !_wasStableGrounded)
                LastLandingSpeed = MovementMath.CalculateLandingImpactSpeed(_lastAirVerticalSpeed);

            // Preserve the most recent airborne vertical speed before the motor
            // resolves the next landing. Sampling only while airborne avoids
            // replacing the impact speed with the grounded velocity.
            _lastAirVerticalSpeed = isStableGrounded
                ? 0f
                : Vector3.Dot(Motor.Velocity, Motor.CharacterUp);

            _wasStableGrounded = isStableGrounded;
        }
        public bool IsColliderValidForCollisions(Collider coll) => true;
        public void OnGroundHit(Collider hitCollider, Vector3 hitNormal, Vector3 hitPoint, ref HitStabilityReport hitStabilityReport) { }
        public void OnMovementHit(Collider hitCollider, Vector3 hitNormal, Vector3 hitPoint, ref HitStabilityReport hitStabilityReport) { }
        public void ProcessHitStabilityReport(Collider hitCollider, Vector3 hitNormal, Vector3 hitPoint, Vector3 atCharacterPosition,
            Quaternion atCharacterRotation, ref HitStabilityReport hitStabilityReport) { }
        public void OnDiscreteCollisionDetected(Collider hitCollider) { }
        #endregion
    }
} 