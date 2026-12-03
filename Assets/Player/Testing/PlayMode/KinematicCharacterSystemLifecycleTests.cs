using System.Collections.Generic;
using KinematicCharacterController;
using NUnit.Framework;
using UnityEngine;

namespace Player.Tests
{
    public sealed class KinematicCharacterSystemLifecycleTests
    {
        private readonly List<GameObject> _createdObjects = new List<GameObject>();
        private int _initialMotorCount;
        private int _initialMoverCount;

        [SetUp]
        public void SetUp()
        {
            KinematicCharacterSystem.EnsureCreation();
            _initialMotorCount = KinematicCharacterSystem.CharacterMotors.Count;
            _initialMoverCount = KinematicCharacterSystem.PhysicsMovers.Count;
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = _createdObjects.Count - 1; i >= 0; i--)
            {
                if (_createdObjects[i] != null)
                {
                    Object.DestroyImmediate(_createdObjects[i]);
                }
            }

            _createdObjects.Clear();
        }

        [Test]
        public void EnsureCreation_IsIdempotentAndInitializesSettings()
        {
            KinematicCharacterSystem first = KinematicCharacterSystem.GetInstance();

            KinematicCharacterSystem.EnsureCreation();
            KinematicCharacterSystem.EnsureCreation();

            Assert.That(first, Is.Not.Null);
            Assert.That(KinematicCharacterSystem.GetInstance(), Is.SameAs(first));
            Assert.That(KinematicCharacterSystem.Settings, Is.Not.Null);
        }

        [Test]
        public void CharacterMotorRegistration_IsIdempotentAndUnregistersOnDisable()
        {
            GameObject character = CreateObject("KCC Test Character");
            character.AddComponent<CapsuleCollider>();
            KinematicCharacterMotor motor = character.AddComponent<KinematicCharacterMotor>();

            Assert.That(KinematicCharacterSystem.CharacterMotors.Count, Is.EqualTo(_initialMotorCount + 1));

            KinematicCharacterSystem.RegisterCharacterMotor(motor);
            KinematicCharacterSystem.RegisterCharacterMotor(motor);
            Assert.That(KinematicCharacterSystem.CharacterMotors.Count, Is.EqualTo(_initialMotorCount + 1));

            motor.enabled = false;
            Assert.That(KinematicCharacterSystem.CharacterMotors.Count, Is.EqualTo(_initialMotorCount));

            motor.enabled = true;
            Assert.That(KinematicCharacterSystem.CharacterMotors.Count, Is.EqualTo(_initialMotorCount + 1));
        }

        [Test]
        public void PhysicsMoverRegistration_IsIdempotentAndUnregistersOnDisable()
        {
            GameObject platform = CreateObject("KCC Test Physics Mover");
            platform.AddComponent<Rigidbody>();
            PhysicsMover mover = platform.AddComponent<PhysicsMover>();

            Assert.That(KinematicCharacterSystem.PhysicsMovers.Count, Is.EqualTo(_initialMoverCount + 1));

            KinematicCharacterSystem.RegisterPhysicsMover(mover);
            KinematicCharacterSystem.RegisterPhysicsMover(mover);
            Assert.That(KinematicCharacterSystem.PhysicsMovers.Count, Is.EqualTo(_initialMoverCount + 1));

            mover.enabled = false;
            Assert.That(KinematicCharacterSystem.PhysicsMovers.Count, Is.EqualTo(_initialMoverCount));

            mover.enabled = true;
            Assert.That(KinematicCharacterSystem.PhysicsMovers.Count, Is.EqualTo(_initialMoverCount + 1));
        }

        [Test]
        public void Simulate_SafelyIgnoresNullRegistryEntries()
        {
            var motors = new List<KinematicCharacterMotor> { null };
            var movers = new List<PhysicsMover> { null };

            Assert.DoesNotThrow(() => KinematicCharacterSystem.Simulate(0.02f, motors, movers));
        }

        [Test]
        public void Simulate_IgnoresNonPositiveDeltaTime()
        {
            var motors = new List<KinematicCharacterMotor> { null };
            var movers = new List<PhysicsMover> { null };

            Assert.DoesNotThrow(() => KinematicCharacterSystem.Simulate(0f, motors, movers));
            Assert.DoesNotThrow(() => KinematicCharacterSystem.Simulate(-0.02f, motors, movers));
        }

        private GameObject CreateObject(string objectName)
        {
            var gameObject = new GameObject(objectName);
            _createdObjects.Add(gameObject);
            return gameObject;
        }
    }
}
