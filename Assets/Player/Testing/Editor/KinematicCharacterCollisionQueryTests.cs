using System.Collections.Generic;
using System.Reflection;
using KinematicCharacterController;
using NUnit.Framework;
using UnityEngine;

namespace Player.Tests
{
    public sealed class KinematicCharacterCollisionQueryTests
    {
        private readonly List<GameObject> _createdObjects = new List<GameObject>();
        private KinematicCharacterMotor _motor;
        private const int TestLayer = 31;
        private const int TestColliderCount = 24;

        [SetUp]
        public void SetUp()
        {
            KinematicCharacterSystem.EnsureCreation();

            GameObject character = CreateObject("KCC Collision Query Test Character");
            character.AddComponent<CapsuleCollider>();
            _motor = character.AddComponent<KinematicCharacterMotor>();
            _motor.CharacterController = new AcceptAllCollidersController();
            _motor.CollidableLayers = 1 << TestLayer;

            for (int i = 0; i < TestColliderCount; i++)
            {
                GameObject obstacle = CreateObject("KCC Overlap Obstacle " + i);
                obstacle.layer = TestLayer;
                SphereCollider collider = obstacle.AddComponent<SphereCollider>();
                collider.radius = 0.1f;
                obstacle.transform.position = new Vector3(0f, 1f, 0f);
            }

            Physics.SyncTransforms();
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
            Physics.SyncTransforms();
        }

        [Test]
        public void CallerSuppliedOverlapBufferReportsPossibleTruncation()
        {
            var smallBuffer = new Collider[1];

            int hitCount = _motor.CharacterCollisionsOverlap(
                _motor.transform.position,
                _motor.transform.rotation,
                smallBuffer);

            Assert.That(hitCount, Is.EqualTo(smallBuffer.Length));
            Assert.That(_motor.LastCollisionQueryBufferWasSaturated, Is.True);
            Assert.That(_motor.CollisionQueryBufferSaturationCount, Is.GreaterThan(0));
        }

        [Test]
        public void MotorValidationClampsMovementAndDecollisionIterationsToSafeMinimums()
        {
            _motor.MaxMovementIterations = 0;
            _motor.MaxDecollisionIterations = 0;

            _motor.ValidateData();

            Assert.That(_motor.MaxMovementIterations, Is.EqualTo(1));
            Assert.That(_motor.MaxDecollisionIterations, Is.EqualTo(1));
        }

        [Test]
        public void InternalOverlapBufferGrowsAndRepeatsTheQueryWhenFull()
        {
            FieldInfo bufferField = typeof(KinematicCharacterMotor).GetField(
                "_internalProbedColliders",
                BindingFlags.Instance | BindingFlags.NonPublic);

            Assert.That(bufferField, Is.Not.Null);
            var internalBuffer = (Collider[])bufferField.GetValue(_motor);

            int hitCount = _motor.CharacterCollisionsOverlap(
                _motor.transform.position,
                _motor.transform.rotation,
                internalBuffer);

            var expandedBuffer = (Collider[])bufferField.GetValue(_motor);

            Assert.That(hitCount, Is.EqualTo(TestColliderCount));
            Assert.That(expandedBuffer.Length, Is.GreaterThan(internalBuffer.Length));
            Assert.That(_motor.CollisionQueryBufferGrowthCount, Is.GreaterThan(0));
            Assert.That(_motor.LastCollisionQueryBufferWasSaturated, Is.False);
        }

        private GameObject CreateObject(string objectName)
        {
            var gameObject = new GameObject(objectName);
            _createdObjects.Add(gameObject);
            return gameObject;
        }

        private sealed class AcceptAllCollidersController : ICharacterController
        {
            public void UpdateRotation(ref Quaternion currentRotation, float deltaTime) { }
            public void UpdateVelocity(ref Vector3 currentVelocity, float deltaTime) { }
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
    }
}
