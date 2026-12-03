using System.Collections.Generic;
using UnityEngine;

namespace Player.Managers.Movement
{
    /// <summary>
    /// A trigger volume that marks an area as swimmable. Place its transform at
    /// the water surface and set SurfaceOffset if the collider is centered below it.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Collider))]
    public sealed class SwimmingVolume : MonoBehaviour
    {
        private static readonly List<SwimmingVolume> ActiveVolumes = new();
        [SerializeField] private Collider volumeCollider;
        [Min(0f)] public float SurfaceOffset;
        [Min(0f)] public float SwimSpeed = 4f;
        [Min(0f)] public float VerticalSwimSpeed = 3f;
        [Min(0f)] public float Buoyancy = 2.5f;
        [Min(0f)] public float WaterDrag = 1.5f;
        [Min(0f)] public float Acceleration = 5f;

        public Vector3 WaterUp => transform.up.sqrMagnitude > 0.0001f ? transform.up.normalized : Vector3.up;
        public Vector3 SurfacePoint => transform.position + WaterUp * SurfaceOffset;

        private void Awake()
        {
            if (volumeCollider == null)
                volumeCollider = GetComponent<Collider>();

            if (volumeCollider != null && !volumeCollider.isTrigger)
                Debug.LogWarning($"{nameof(SwimmingVolume)} expects its collider to be a trigger.", this);
        }

        private void OnEnable()
        {
            if (!ActiveVolumes.Contains(this))
                ActiveVolumes.Add(this);
        }

        private void OnDisable()
        {
            ActiveVolumes.Remove(this);
        }

        public bool ContainsPoint(Vector3 point)
        {
            if (volumeCollider == null || !volumeCollider.enabled)
                return false;

            var closest = volumeCollider.ClosestPoint(point);
            return (closest - point).sqrMagnitude <= 0.0001f;
        }

        public static SwimmingVolume FindContaining(Vector3 point)
        {
            for (var i = ActiveVolumes.Count - 1; i >= 0; i--)
            {
                var volume = ActiveVolumes[i];
                if (volume == null || !volume.isActiveAndEnabled)
                {
                    ActiveVolumes.RemoveAt(i);
                    continue;
                }

                if (volume.ContainsPoint(point))
                    return volume;
            }

            return null;
        }
    }
}