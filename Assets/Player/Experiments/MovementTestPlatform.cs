using KinematicCharacterController;
using UnityEngine;

namespace Player.Experiments
{
    /// <summary>Simple deterministic translating/rotating KCC PhysicsMover for the generated test scene.</summary>
    [DisallowMultipleComponent]
    public sealed class MovementTestPlatform : MonoBehaviour, IMoverController
    {
        [SerializeField] private PhysicsMover mover;
        [SerializeField] private Vector3 translationAxis = Vector3.right;
        [SerializeField, Min(0f)] private float translationDistance = 3f;
        [SerializeField, Min(0.01f)] private float cyclesPerSecond = 0.25f;
        [SerializeField] private Vector3 rotationAxis = Vector3.up;
        [SerializeField, Min(0f)] private float rotationDegreesPerSecond;

        private Vector3 _origin;
        private Quaternion _initialRotation;
        private float _elapsed;

        private void Awake()
        {
            if (mover == null)
                mover = GetComponent<PhysicsMover>();

            if (mover == null)
            {
                Debug.LogError($"{nameof(MovementTestPlatform)} requires a {nameof(PhysicsMover)}.", this);
                enabled = false;
                return;
            }

            _origin = transform.position;
            _initialRotation = transform.rotation;
            mover.MoverController = this;
        }

        public void UpdateMovement(out Vector3 goalPosition, out Quaternion goalRotation, float deltaTime)
        {
            _elapsed += Mathf.Max(0f, deltaTime);
            var phase = _elapsed * Mathf.Max(0.01f, cyclesPerSecond) * Mathf.PI * 2f;
            var axis = translationAxis.sqrMagnitude > 0.0001f ? translationAxis.normalized : Vector3.right;
            goalPosition = _origin + axis * (Mathf.Sin(phase) * translationDistance);

            var rotation = rotationAxis.sqrMagnitude > 0.0001f
                ? Quaternion.AngleAxis(rotationDegreesPerSecond * _elapsed, rotationAxis.normalized)
                : Quaternion.identity;
            goalRotation = rotation * _initialRotation;
        }
    }
}