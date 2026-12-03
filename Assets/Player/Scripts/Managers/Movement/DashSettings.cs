using System;
using UnityEngine;

namespace Player.Managers.Movement
{
    [Serializable]
    public sealed class DashSettings
    {
        [Min(0f)] public float DashSpeed = 18f;
        [Min(0.01f)] public float DashDuration = 0.2f;
        [Min(0f)] public float Cooldown = 0.8f;
        public bool AllowAirDash = true;
        public bool PreserveVerticalVelocity = true;
    }
}