#if UNITY_EDITOR
using KinematicCharacterController;
using UnityEngine;

namespace Player.Testing
{
    /// <summary>
    /// Deterministic circular locomotion used only by the generated KCC stress scene.
    /// </summary>
    public sealed class KCCStressTestController : MonoBehaviour, ICharacterController
    {
        public KinematicCharacterMotor Motor { get; set; }
        public float Speed = 2f;
        public float TurnRate = 0.8f;
        [SerializeField] private float _phaseOffset;
        public float PhaseOffset
        {
            get { return _phaseOffset; }
            set
            {
                _phaseOffset = value;
                _phase = value;
                UpdateDirection();
            }
        }

        private float _phase;
        private Vector3 _movementDirection = Vector3.forward;

        private void Awake()
        {
            _phase = PhaseOffset;
            UpdateDirection();
        }

        private void Start()
        {
            // CharacterController is a non-serialized interface on the motor.
            // Reconnect it after scene load, not only when the editor generator creates the objects.
            if (Motor == null)
            {
                Motor = GetComponent<KinematicCharacterMotor>();
            }

            if (Motor != null)
            {
                Motor.CharacterController = this;
            }
        }

        public void UpdateRotation(ref Quaternion currentRotation, float deltaTime)
        {
            if (_movementDirection.sqrMagnitude > 0.0001f)
            {
                currentRotation = Quaternion.LookRotation(_movementDirection, Vector3.up);
            }
        }

        public void UpdateVelocity(ref Vector3 currentVelocity, float deltaTime)
        {
            _phase += TurnRate * deltaTime;
            UpdateDirection();

            currentVelocity.x = _movementDirection.x * Speed;
            currentVelocity.z = _movementDirection.z * Speed;

            if (Motor != null && Motor.GroundingStatus.IsStableOnGround)
            {
                if (currentVelocity.y < 0f)
                {
                    currentVelocity.y = 0f;
                }
            }
            else
            {
                currentVelocity += Physics.gravity * deltaTime;
            }
        }

        private void UpdateDirection()
        {
            _movementDirection = new Vector3(Mathf.Cos(_phase), 0f, Mathf.Sin(_phase)).normalized;
        }

        public void BeforeCharacterUpdate(float deltaTime) { }
        public void PostGroundingUpdate(float deltaTime) { }
        public void AfterCharacterUpdate(float deltaTime) { }
        public bool IsColliderValidForCollisions(Collider coll) { return true; }
        public void OnGroundHit(Collider hitCollider, Vector3 hitNormal, Vector3 hitPoint, ref HitStabilityReport hitStabilityReport) { }
        public void OnMovementHit(Collider hitCollider, Vector3 hitNormal, Vector3 hitPoint, ref HitStabilityReport hitStabilityReport) { }
        public void ProcessHitStabilityReport(Collider hitCollider, Vector3 hitNormal, Vector3 hitPoint,
            Vector3 atCharacterPosition, Quaternion atCharacterRotation, ref HitStabilityReport hitStabilityReport) { }
        public void OnDiscreteCollisionDetected(Collider hitCollider) { }
    }

    /// <summary>
    /// Deterministic translating and rotating platform motion for the generated KCC stress scene.
    /// </summary>
    public sealed class KCCStressTestMoverController : MonoBehaviour, IMoverController
    {
        public Vector3 PositionAmplitude = new Vector3(1.5f, 0.35f, 0f);
        public float RotationSpeedDegrees = 35f;

        private Vector3 _initialPosition;
        private Quaternion _initialRotation;
        private float _elapsed;
        private bool _initialized;

        private void Awake()
        {
            CacheInitialPose();
        }

        private void Start()
        {
            // MoverController is also a non-serialized interface reference.
            // Reconnect it after scene load so the generated platform keeps moving.
            PhysicsMover mover = GetComponent<PhysicsMover>();
            if (mover != null)
            {
                mover.MoverController = this;
            }
        }

        private void CacheInitialPose()
        {
            _initialPosition = transform.position;
            _initialRotation = transform.rotation;
            _initialized = true;
        }

        public void UpdateMovement(out Vector3 goalPosition, out Quaternion goalRotation, float deltaTime)
        {
            if (!_initialized)
            {
                CacheInitialPose();
            }

            _elapsed += deltaTime;
            goalPosition = _initialPosition + PositionAmplitude * Mathf.Sin(_elapsed);
            goalRotation = _initialRotation * Quaternion.AngleAxis(_elapsed * RotationSpeedDegrees, Vector3.up);
        }
    }
}

#endif
