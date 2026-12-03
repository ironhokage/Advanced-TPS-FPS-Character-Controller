using System;
using System.Collections.Generic;
using UnityEngine;

namespace KinematicCharacterController
{
    /// <summary>
    /// Coordinates the fixed-step simulation and render interpolation of character motors and physics movers.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class KinematicCharacterSystem : MonoBehaviour
    {
        private static KinematicCharacterSystem _instance;
        private static bool _ownsSettings;
        private static KinematicCharacterSystem _settingsOwner;
        private static KinematicCharacterMotor[] _simulationMotors = new KinematicCharacterMotor[16];
        private static PhysicsMover[] _simulationMovers = new PhysicsMover[16];

        public static List<KinematicCharacterMotor> CharacterMotors = new List<KinematicCharacterMotor>();
        public static List<PhysicsMover> PhysicsMovers = new List<PhysicsMover>();

        private static float _lastCustomInterpolationStartTime = -1f;
        private static float _lastCustomInterpolationDeltaTime = -1f;

        public static KCCSettings Settings;

        /// <summary>
        /// Resets runtime-only state when entering Play Mode, including when domain reload is disabled.
        /// Active scene components are discovered again by EnsureCreation.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            _instance = null;
            _ownsSettings = false;
            _settingsOwner = null;
            Settings = null;
            // Preserve live scene components when Enter Play Mode has scene reload disabled,
            // while removing destroyed Unity objects left by a previous session.
            for (int i = CharacterMotors.Count - 1; i >= 0; i--)
            {
                if (CharacterMotors[i] == null)
                {
                    CharacterMotors.RemoveAt(i);
                }
            }

            for (int i = PhysicsMovers.Count - 1; i >= 0; i--)
            {
                if (PhysicsMovers[i] == null)
                {
                    PhysicsMovers.RemoveAt(i);
                }
            }

            Array.Clear(_simulationMotors, 0, _simulationMotors.Length);
            Array.Clear(_simulationMovers, 0, _simulationMovers.Length);
            _lastCustomInterpolationStartTime = -1f;
            _lastCustomInterpolationDeltaTime = -1f;
        }

        /// <summary>
        /// Ensures that exactly one active system exists and that runtime settings are initialized.
        /// </summary>
        public static void EnsureCreation()
        {
            if (_instance == null)
            {
                KinematicCharacterSystem existingSystem = FindFirstObjectByType<KinematicCharacterSystem>();
                if (existingSystem != null && existingSystem.isActiveAndEnabled)
                {
                    _instance = existingSystem;
                }
                else
                {
                    GameObject systemGameObject = new GameObject("KinematicCharacterSystem");
                    systemGameObject.hideFlags = HideFlags.NotEditable;
                    _instance = systemGameObject.AddComponent<KinematicCharacterSystem>();
                    _instance.hideFlags = HideFlags.NotEditable;

                    if (Application.isPlaying)
                    {
                        DontDestroyOnLoad(systemGameObject);
                    }
                }
            }

            EnsureSettings();
        }

        /// <summary>
        /// Rebuilds the runtime registries after scene loading. This also covers Enter Play Mode
        /// configurations where scene objects survive without receiving another OnEnable callback.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void RegisterLoadedSceneComponents()
        {
            KinematicCharacterMotor[] motors = FindObjectsByType<KinematicCharacterMotor>(FindObjectsSortMode.None);
            PhysicsMover[] movers = FindObjectsByType<PhysicsMover>(FindObjectsSortMode.None);

            if (motors.Length == 0 && movers.Length == 0)
            {
                return;
            }

            EnsureCreation();

            for (int i = 0; i < motors.Length; i++)
            {
                RegisterCharacterMotor(motors[i]);
            }

            for (int i = 0; i < movers.Length; i++)
            {
                RegisterPhysicsMover(movers[i]);
            }
        }

        private static void EnsureSettings()
        {
            if (Settings == null)
            {
                Settings = ScriptableObject.CreateInstance<KCCSettings>();
                Settings.hideFlags = HideFlags.HideAndDontSave;
                _ownsSettings = true;
                SetCharacterMotorsCapacity(Settings.MotorsListInitialCapacity);
                SetPhysicsMoversCapacity(Settings.MoversListInitialCapacity);
                EnsureSimulationBufferCapacity(Settings.MotorsListInitialCapacity, Settings.MoversListInitialCapacity);
            }
            if (_ownsSettings)
            {
                _settingsOwner = _instance;
            }
        }

        /// <summary>
        /// Gets the active system instance, if one has been created.
        /// </summary>
        public static KinematicCharacterSystem GetInstance()
        {
            return _instance;
        }

        /// <summary>
        /// Sets the maximum capacity of the character motors list, without shrinking below its current count.
        /// </summary>
        public static void SetCharacterMotorsCapacity(int capacity)
        {
            CharacterMotors.Capacity = Mathf.Max(capacity, CharacterMotors.Count);
        }

        /// <summary>
        /// Registers a character motor. Repeated registration is ignored.
        /// </summary>
        public static void RegisterCharacterMotor(KinematicCharacterMotor motor)
        {
            if (motor != null && !CharacterMotors.Contains(motor))
            {
                CharacterMotors.Add(motor);
            }
        }

        /// <summary>
        /// Unregisters a character motor. Safe to call more than once.
        /// </summary>
        public static void UnregisterCharacterMotor(KinematicCharacterMotor motor)
        {
            if (motor != null)
            {
                CharacterMotors.Remove(motor);
            }
        }

        /// <summary>
        /// Sets the maximum capacity of the physics movers list, without shrinking below its current count.
        /// </summary>
        public static void SetPhysicsMoversCapacity(int capacity)
        {
            PhysicsMovers.Capacity = Mathf.Max(capacity, PhysicsMovers.Count);
        }

        /// <summary>
        /// Registers a physics mover. Repeated registration is ignored.
        /// </summary>
        public static void RegisterPhysicsMover(PhysicsMover mover)
        {
            if (mover == null)
            {
                return;
            }

            if (!mover.Rigidbody)
            {
                mover.ValidateData();
            }

            if (!mover.Rigidbody)
            {
                Debug.LogError("Cannot register a PhysicsMover without a Rigidbody.", mover);
                return;
            }

            if (!PhysicsMovers.Contains(mover))
            {
                PhysicsMovers.Add(mover);
                mover.Rigidbody.interpolation = RigidbodyInterpolation.None;
            }
        }

        /// <summary>
        /// Unregisters a physics mover. Safe to call more than once.
        /// </summary>
        public static void UnregisterPhysicsMover(PhysicsMover mover)
        {
            if (mover != null)
            {
                PhysicsMovers.Remove(mover);
            }
        }

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }

            _instance = this;
            EnsureSettings();
        }

        private void OnEnable()
        {
            if (_instance == null)
            {
                _instance = this;
                EnsureSettings();
            }
            else if (_instance != this)
            {
                Destroy(gameObject);
            }
        }

        private void OnDisable()
        {
            if (_instance == this)
            {
                _instance = null;
            }
        }

        private void OnDestroy()
        {
            if (_instance == this)
            {
                _instance = null;
            }

            // Only the system that currently owns the runtime settings may destroy them.
            // A duplicate or previously disabled system must not tear down another instance's settings.
            if (_settingsOwner == this)
            {
                if (_ownsSettings && Settings != null)
                {
                    if (Application.isPlaying)
                    {
                        Destroy(Settings);
                    }
                    else
                    {
                        DestroyImmediate(Settings);
                    }
                }

                Settings = null;
                _ownsSettings = false;
                _settingsOwner = null;
            }
        }

        private void FixedUpdate()
        {
            if (Settings == null || !Settings.AutoSimulation)
            {
                return;
            }

            float deltaTime = Time.fixedDeltaTime;
            if (Settings.Interpolate)
            {
                PreSimulationInterpolationUpdate(deltaTime);
            }

            Simulate(deltaTime, CharacterMotors, PhysicsMovers);

            if (Settings.Interpolate)
            {
                PostSimulationInterpolationUpdate(deltaTime);
            }
        }

        private void LateUpdate()
        {
            if (Settings != null && Settings.Interpolate && _lastCustomInterpolationDeltaTime > 0f)
            {
                CustomInterpolationUpdate();
            }
        }

        /// <summary>
        /// Remembers the point to interpolate from for character motors and physics movers.
        /// </summary>
        public static void PreSimulationInterpolationUpdate(float deltaTime)
        {
            for (int i = 0; i < CharacterMotors.Count; i++)
            {
                KinematicCharacterMotor motor = CharacterMotors[i];
                if (motor == null || motor.Transform == null)
                {
                    continue;
                }

                motor.InitialTickPosition = motor.TransientPosition;
                motor.InitialTickRotation = motor.TransientRotation;
                motor.Transform.SetPositionAndRotation(motor.TransientPosition, motor.TransientRotation);
            }

            for (int i = 0; i < PhysicsMovers.Count; i++)
            {
                PhysicsMover mover = PhysicsMovers[i];
                if (mover == null || mover.Transform == null || mover.Rigidbody == null)
                {
                    continue;
                }

                mover.InitialTickPosition = mover.TransientPosition;
                mover.InitialTickRotation = mover.TransientRotation;
                mover.Transform.SetPositionAndRotation(mover.TransientPosition, mover.TransientRotation);
                mover.Rigidbody.position = mover.TransientPosition;
                mover.Rigidbody.rotation = mover.TransientRotation;
            }
        }

        /// <summary>
        /// Ticks movers and characters in the required simulation order.
        /// </summary>
        public static void Simulate(float deltaTime, List<KinematicCharacterMotor> motors, List<PhysicsMover> movers)
        {
            if (deltaTime <= 0f || motors == null || movers == null)
            {
                return;
            }

            int characterMotorsCount = motors.Count;
            int physicsMoversCount = movers.Count;
            EnsureSimulationBufferCapacity(characterMotorsCount, physicsMoversCount);
            motors.CopyTo(_simulationMotors, 0);
            movers.CopyTo(_simulationMovers, 0);

            try
            {
                // Snapshotting keeps callback-driven enable/disable operations from mutating
                // the collections being iterated. Buffers are reused between ticks.
                // Phase 1: calculate mover goals and update character movement/grounding.
                for (int i = 0; i < physicsMoversCount; i++)
                {
                    PhysicsMover mover = _simulationMovers[i];
                    if (mover != null && mover.isActiveAndEnabled)
                    {
                        mover.VelocityUpdate(deltaTime);
                    }
                }

                for (int i = 0; i < characterMotorsCount; i++)
                {
                    KinematicCharacterMotor motor = _simulationMotors[i];
                    if (motor != null && motor.isActiveAndEnabled && motor.CharacterController != null)
                    {
                        motor.UpdatePhase1(deltaTime);
                    }
                }

                // Apply mover goals before character phase 2 so characters collide with their new poses.
                for (int i = 0; i < physicsMoversCount; i++)
                {
                    PhysicsMover mover = _simulationMovers[i];
                    if (mover == null || !mover.isActiveAndEnabled || mover.Transform == null || mover.Rigidbody == null)
                    {
                        continue;
                    }

                    mover.Transform.SetPositionAndRotation(mover.TransientPosition, mover.TransientRotation);
                    mover.Rigidbody.position = mover.TransientPosition;
                    mover.Rigidbody.rotation = mover.TransientRotation;
                }

                // Phase 2: resolve character movement against the updated world.
                for (int i = 0; i < characterMotorsCount; i++)
                {
                    KinematicCharacterMotor motor = _simulationMotors[i];
                    if (motor == null || !motor.isActiveAndEnabled ||
                        motor.CharacterController == null || motor.Transform == null)
                    {
                        continue;
                    }

                    motor.UpdatePhase2(deltaTime);
                    motor.Transform.SetPositionAndRotation(motor.TransientPosition, motor.TransientRotation);
                }
            }
            finally
            {
                Array.Clear(_simulationMotors, 0, characterMotorsCount);
                Array.Clear(_simulationMovers, 0, physicsMoversCount);
            }
        }

        private static void EnsureSimulationBufferCapacity(int motorCount, int moverCount)
        {
            if (_simulationMotors.Length < motorCount)
            {
                Array.Resize(ref _simulationMotors, Mathf.NextPowerOfTwo(motorCount));
            }

            if (_simulationMovers.Length < moverCount)
            {
                Array.Resize(ref _simulationMovers, Mathf.NextPowerOfTwo(moverCount));
            }
        }

        /// <summary>
        /// Initiates interpolation for character motors and physics movers after a simulation tick.
        /// </summary>
        public static void PostSimulationInterpolationUpdate(float deltaTime)
        {
            if (deltaTime <= 0f)
            {
                return;
            }

            _lastCustomInterpolationStartTime = Time.time;
            _lastCustomInterpolationDeltaTime = deltaTime;

            for (int i = 0; i < CharacterMotors.Count; i++)
            {
                KinematicCharacterMotor motor = CharacterMotors[i];
                if (motor != null && motor.Transform != null)
                {
                    motor.Transform.SetPositionAndRotation(motor.InitialTickPosition, motor.InitialTickRotation);
                }
            }

            for (int i = 0; i < PhysicsMovers.Count; i++)
            {
                PhysicsMover mover = PhysicsMovers[i];
                if (mover == null || mover.Transform == null || mover.Rigidbody == null)
                {
                    continue;
                }

                if (mover.MoveWithPhysics)
                {
                    mover.Rigidbody.position = mover.InitialTickPosition;
                    mover.Rigidbody.rotation = mover.InitialTickRotation;
                    mover.Rigidbody.MovePosition(mover.TransientPosition);
                    mover.Rigidbody.MoveRotation(mover.TransientRotation);
                }
                else
                {
                    mover.Rigidbody.position = mover.TransientPosition;
                    mover.Rigidbody.rotation = mover.TransientRotation;
                }
            }
        }

        /// <summary>
        /// Handles per-frame interpolation between the previous and current simulation poses.
        /// </summary>
        private static void CustomInterpolationUpdate()
        {
            float interpolationFactor = Mathf.Clamp01(
                (Time.time - _lastCustomInterpolationStartTime) / _lastCustomInterpolationDeltaTime);

            for (int i = 0; i < CharacterMotors.Count; i++)
            {
                KinematicCharacterMotor motor = CharacterMotors[i];
                if (motor == null || motor.Transform == null)
                {
                    continue;
                }

                motor.Transform.SetPositionAndRotation(
                    Vector3.Lerp(motor.InitialTickPosition, motor.TransientPosition, interpolationFactor),
                    Quaternion.Slerp(motor.InitialTickRotation, motor.TransientRotation, interpolationFactor));
            }

            for (int i = 0; i < PhysicsMovers.Count; i++)
            {
                PhysicsMover mover = PhysicsMovers[i];
                if (mover == null || mover.Transform == null)
                {
                    continue;
                }

                mover.Transform.SetPositionAndRotation(
                    Vector3.Lerp(mover.InitialTickPosition, mover.TransientPosition, interpolationFactor),
                    Quaternion.Slerp(mover.InitialTickRotation, mover.TransientRotation, interpolationFactor));

                Vector3 newPosition = mover.Transform.position;
                Quaternion newRotation = mover.Transform.rotation;
                mover.PositionDeltaFromInterpolation = newPosition - mover.LatestInterpolationPosition;
                mover.RotationDeltaFromInterpolation = Quaternion.Inverse(mover.LatestInterpolationRotation) * newRotation;
                mover.LatestInterpolationPosition = newPosition;
                mover.LatestInterpolationRotation = newRotation;
            }
        }
    }
}
