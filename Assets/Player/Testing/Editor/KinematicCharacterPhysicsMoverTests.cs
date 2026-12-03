using System.Collections.Generic;
using KinematicCharacterController;
using NUnit.Framework;
using UnityEngine;

namespace Player.Tests
{
    public sealed class KinematicCharacterPhysicsMoverTests
    {
        private readonly List<GameObject> _createdObjects = new List<GameObject>();
        private PhysicsMover _mover;
        private KinematicCharacterMotor _motor;

        [SetUp]
        public void SetUp()
        {
            KinematicCharacterSystem.EnsureCreation();

            GameObject platform = CreateObject("KCC Physics Mover Test Platform");
            platform.AddComponent<Rigidbody>();
            _mover = platform.AddComponent<PhysicsMover>();

            GameObject character = CreateObject("KCC Physics Mover Test Character");
            character.AddComponent<CapsuleCollider>();
            _motor = character.AddComponent<KinematicCharacterMotor>();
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
        public void VelocityUpdate_UsesShortestAxisAngleForNegativePlatformRotation()
        {
            Vector3 axis = new Vector3(1f, 2f, -3f).normalized;
            const float angleDegrees = -3f;
            const float deltaTime = 0.02f;
            Quaternion targetRotation = Quaternion.AngleAxis(angleDegrees, axis) * _mover.TransientRotation;
            _mover.MoverController = new FixedPoseMoverController(_mover.TransientPosition, targetRotation);

            _mover.VelocityUpdate(deltaTime);

            Vector3 expectedAngularVelocity = axis * (angleDegrees * Mathf.Deg2Rad / deltaTime);
            Assert.That(Vector3.Distance(_mover.AngularVelocity, expectedAngularVelocity), Is.LessThan(0.0001f));
        }

        [Test]
        public void AttachedPointVelocity_UsesAxisAngleForArbitraryRotationAxis()
        {
            Vector3 angularVelocity = new Vector3(0.75f, 1.25f, -0.5f);
            Vector3 point = new Vector3(1f, 0.2f, 0.4f);
            const float deltaTime = 0.15f;

            _mover.ApplyState(new PhysicsMoverState
            {
                Position = Vector3.zero,
                Rotation = Quaternion.identity,
                Velocity = Vector3.zero,
                AngularVelocity = angularVelocity
            });

            _motor.GetVelocityFromRigidbodyMovement(
                _mover.Rigidbody,
                point,
                deltaTime,
                out Vector3 actualLinearVelocity,
                out Vector3 actualAngularVelocity);

            Quaternion expectedRotation = Quaternion.AngleAxis(
                angularVelocity.magnitude * deltaTime * Mathf.Rad2Deg,
                angularVelocity.normalized);
            Vector3 expectedLinearVelocity = (expectedRotation * point - point) / deltaTime;

            Assert.That(Vector3.Distance(actualAngularVelocity, angularVelocity), Is.LessThan(0.0001f));
            Assert.That(Vector3.Distance(actualLinearVelocity, expectedLinearVelocity), Is.LessThan(0.0001f));
        }

        [Test]
        public void Teleport_ResetsVelocityAndInterpolationHistory()
        {
            _mover.ApplyState(new PhysicsMoverState
            {
                Position = Vector3.one,
                Rotation = Quaternion.Euler(10f, 20f, 30f),
                Velocity = new Vector3(3f, 2f, 1f),
                AngularVelocity = new Vector3(0.5f, 1f, 0.25f)
            });

            Vector3 destination = new Vector3(10f, 4f, -2f);
            Quaternion destinationRotation = Quaternion.Euler(0f, 90f, 0f);
            _mover.SetPositionAndRotation(destination, destinationRotation);

            Assert.That(_mover.Velocity, Is.EqualTo(Vector3.zero));
            Assert.That(_mover.AngularVelocity, Is.EqualTo(Vector3.zero));
            Assert.That(_mover.InitialTickPosition, Is.EqualTo(destination));
            Assert.That(_mover.InitialTickRotation, Is.EqualTo(destinationRotation));
            Assert.That(_mover.LatestInterpolationPosition, Is.EqualTo(destination));
            Assert.That(_mover.LatestInterpolationRotation, Is.EqualTo(destinationRotation));
            Assert.That(_mover.PositionDeltaFromInterpolation, Is.EqualTo(Vector3.zero));
            Assert.That(_mover.RotationDeltaFromInterpolation, Is.EqualTo(Quaternion.identity));
        }

        [Test]
        public void VelocityUpdate_WithNoControllerOrInvalidDeltaTime_ClearsStaleVelocity()
        {
            _mover.ApplyState(new PhysicsMoverState
            {
                Position = Vector3.zero,
                Rotation = Quaternion.identity,
                Velocity = Vector3.one,
                AngularVelocity = Vector3.one
            });
            _mover.MoverController = null;

            _mover.VelocityUpdate(0f);

            Assert.That(_mover.Velocity, Is.EqualTo(Vector3.zero));
            Assert.That(_mover.AngularVelocity, Is.EqualTo(Vector3.zero));
        }

        private GameObject CreateObject(string objectName)
        {
            var gameObject = new GameObject(objectName);
            _createdObjects.Add(gameObject);
            return gameObject;
        }

        private sealed class FixedPoseMoverController : IMoverController
        {
            private readonly Vector3 _goalPosition;
            private readonly Quaternion _goalRotation;

            public FixedPoseMoverController(Vector3 goalPosition, Quaternion goalRotation)
            {
                _goalPosition = goalPosition;
                _goalRotation = goalRotation;
            }

            public void UpdateMovement(out Vector3 goalPosition, out Quaternion goalRotation, float deltaTime)
            {
                goalPosition = _goalPosition;
                goalRotation = _goalRotation;
            }
        }
    }
}
