using System.Collections.Generic;
using KinematicCharacterController;
using NUnit.Framework;
using UnityEngine;

namespace Player.Tests
{
    public sealed class KinematicCharacterSystemSimulationTests
    {
        [Test]
        public void Simulate_UsesStableSnapshotWhenCallbacksDisableRegisteredMotors()
        {
            List<KinematicCharacterMotor> previousRegistry = KinematicCharacterSystem.CharacterMotors;
            var testRegistry = new List<KinematicCharacterMotor>();
            var createdObjects = new List<GameObject>();
            KinematicCharacterSystem.CharacterMotors = testRegistry;

            try
            {
                KinematicCharacterSystem.EnsureCreation();

                KinematicCharacterMotor firstMotor = CreateMotor("KCC Snapshot First", createdObjects);
                KinematicCharacterMotor secondMotor = CreateMotor("KCC Snapshot Second", createdObjects);

                var firstController = new CountingController { MotorToDisable = secondMotor };
                var secondController = new CountingController();
                firstMotor.CharacterController = firstController;
                secondMotor.CharacterController = secondController;

                Assert.That(testRegistry.Count, Is.EqualTo(2));

                Assert.DoesNotThrow(() => KinematicCharacterSystem.Simulate(
                    0.02f,
                    testRegistry,
                    new List<PhysicsMover>()));

                Assert.That(firstController.BeforeUpdateCount, Is.EqualTo(1));
                Assert.That(secondController.BeforeUpdateCount, Is.Zero);
                Assert.That(testRegistry.Count, Is.EqualTo(1));
            }
            finally
            {
                for (int i = createdObjects.Count - 1; i >= 0; i--)
                {
                    if (createdObjects[i] != null)
                    {
                        Object.DestroyImmediate(createdObjects[i]);
                    }
                }

                KinematicCharacterSystem.CharacterMotors = previousRegistry;
            }
        }

        private static KinematicCharacterMotor CreateMotor(string objectName, List<GameObject> createdObjects)
        {
            var gameObject = new GameObject(objectName);
            createdObjects.Add(gameObject);
            gameObject.AddComponent<CapsuleCollider>();
            KinematicCharacterMotor motor = gameObject.AddComponent<KinematicCharacterMotor>();
            motor.CollidableLayers = 0;
            motor.StableGroundLayers = 0;
            return motor;
        }

        private sealed class CountingController : ICharacterController
        {
            public KinematicCharacterMotor MotorToDisable;
            public int BeforeUpdateCount;

            public void UpdateRotation(ref Quaternion currentRotation, float deltaTime) { }
            public void UpdateVelocity(ref Vector3 currentVelocity, float deltaTime) { }

            public void BeforeCharacterUpdate(float deltaTime)
            {
                BeforeUpdateCount++;
                if (MotorToDisable != null)
                {
                    MotorToDisable.enabled = false;
                }
            }

            public void PostGroundingUpdate(float deltaTime) { }
            public void AfterCharacterUpdate(float deltaTime) { }
            public bool IsColliderValidForCollisions(Collider coll) { return true; }
            public void OnGroundHit(Collider hitCollider, Vector3 hitNormal, Vector3 hitPoint, ref HitStabilityReport hitStabilityReport) { }
            public void OnMovementHit(Collider hitCollider, Vector3 hitNormal, Vector3 hitPoint, ref HitStabilityReport hitStabilityReport) { }
            public void ProcessHitStabilityReport(Collider hitCollider, Vector3 hitNormal, Vector3 hitPoint,
                Vector3 atCharacterPosition, Quaternion atCharacterRotation, ref HitStabilityReport hitStabilityReport) { }
            public void OnDiscreteCollisionDetected(Collider hitCollider) { }
        }
    }
}
