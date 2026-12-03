# Kinematic Character Controller architecture

This repository includes the Kinematic Character Controller (KCC) source under `Assets/KinematicCharacterController`. The core simulation is coordinated by `KinematicCharacterSystem`, while gameplay policy is supplied through `ICharacterController` and moving-platform behavior through `IMoverController`.

## Runtime ownership

- **KinematicCharacterSystem** owns the active motor and mover registries, drives automatic fixed-step simulation, and performs render interpolation.
- **KinematicCharacterMotor** owns a character capsule, transient pose, collision solving, grounding, and attached-rigidbody state.
- **PhysicsMover** owns a kinematic Rigidbody's transient pose and derives linear/angular velocity from its controller's target pose.
- **ICharacterController** supplies character rotation/velocity and collision/grounding policy.
- **IMoverController** supplies a moving platform's target world pose.

A motor needs a `CapsuleCollider` and a configured `ICharacterController` assigned to `CharacterController`. A mover needs a `Rigidbody` and an `IMoverController` assigned to `MoverController`.

## Fixed-step simulation order

With `KCCSettings.AutoSimulation` enabled, the system simulates from `FixedUpdate`:

1. **Pre-simulation interpolation:** remember the previous transient poses and temporarily restore transforms to those poses.
2. **Mover velocity update:** each `PhysicsMover` asks its `IMoverController` for a goal pose and derives linear/angular velocity.
3. **Character phase one:** each motor calls `BeforeCharacterUpdate`, processes queued position changes and initial overlaps, probes ground, calls `PostGroundingUpdate`, and resolves attached-rigidbody state/motion.
4. **Apply mover goals:** move each mover's Transform and Rigidbody to its transient target pose.
5. **Character phase two:** each motor calls `UpdateRotation`, applies queued rotation, resolves overlaps caused by rotation/movers, calls `UpdateVelocity`, performs the movement sweep, processes rigidbody interactions, then calls `AfterCharacterUpdate`.
6. **Post-simulation interpolation:** restore previous render poses and schedule mover Rigidbody motion when physics interpolation is enabled.
7. **Render interpolation:** in `LateUpdate`, blend character and mover Transforms between the previous and current fixed-step poses.

When automatic simulation is disabled, the host is responsible for calling the public simulation/interpolation methods in a compatible order. Avoid mixing manual and automatic simulation.

## Extension callback guide

### ICharacterController

- `BeforeCharacterUpdate(deltaTime)`: prepare per-tick gameplay state before motor movement.
- `UpdateRotation(ref currentRotation, deltaTime)`: provide the character's desired rotation during phase two.
- `UpdateVelocity(ref currentVelocity, deltaTime)`: provide the character's desired base velocity during phase two.
- `PostGroundingUpdate(deltaTime)`: react to the newly computed grounding report before attached-platform movement is applied.
- `AfterCharacterUpdate(deltaTime)`: react after movement and collision processing is complete.
- `IsColliderValidForCollisions(collider)`: exclude colliders from motor queries.
- `OnGroundHit(...)` and `OnMovementHit(...)`: inspect hits and the initial stability report.
- `ProcessHitStabilityReport(...)`: customize the final stability decision for a hit.
- `OnDiscreteCollisionDetected(collider)`: receive discrete collision notifications when enabled.

Assign the controller before the first simulation tick. Keep callback work deterministic and avoid changing the motor's Transform directly during the simulation; use the motor's movement/rotation APIs or update its velocity/rotation through the callbacks.

### IMoverController

- `UpdateMovement(out goalPosition, out goalRotation, deltaTime)`: return the mover's desired world-space pose for this fixed step.
- The motor system derives linear and angular velocity from the previous transient pose to this goal.
- Do not move the Transform or Rigidbody directly inside the callback; return the target pose instead.

## Scaling and profiling

The system preallocates the motor and mover registries and reusable simulation snapshot arrays using `KCCSettings.MotorsListInitialCapacity` and `MoversListInitialCapacity` (both default to 100). During simulation it copies the active registries into those reusable arrays. Those arrays grow only when the number of registered components exceeds their current capacity, and their references are cleared after each tick.

The snapshot has two purposes: it avoids per-tick `ToArray()` allocations, and it prevents callbacks that enable/disable characters or movers from changing the collection currently being iterated. A component disabled during a callback is skipped in later phases; newly enabled components begin simulation on the next tick.

The collision path also uses expandable, reusable query buffers. Rare capacity growth allocates; steady-state queries within the warmed-up capacities do not resize those buffers. Component lookups in collision handling use `TryGetComponent`, and Transform access uses the built-in `transform` property.

### Repeatable profiling pass

1. Set the expected character and mover counts in `KCCSettings` before the scene starts.
2. Warm up the scene, then profile fixed-step simulation at 1, 50, 100, 250 and 500 active motors.
3. Record CPU time for `KinematicCharacterSystem.Simulate`, `KinematicCharacterMotor.UpdatePhase1` and `UpdatePhase2`.
4. Watch GC Alloc during steady-state movement and note whether query-buffer growth counters increase.
5. Repeat with stairs, dense colliders, moving platforms and multiple characters pushing dynamic rigidbodies.
6. Compare builds on the same hardware, Unity version, fixed timestep and scene; do not compare editor-only timings with player-build timings.

No benchmark numbers are claimed by this repository yet. Capture the baseline on the target Unity Editor/player build before deciding whether more invasive optimizations are worthwhile.
 
## Physics mover rotation, momentum and teleports

A mover's angular velocity is represented as a world-space axis-angle vector in radians per second. The motor converts that vector to an angle-axis quaternion when calculating the linear velocity of a point offset from the mover's center of mass and when rotating a character carried by the mover. This avoids treating angular-velocity components as independent Euler angles, which is incorrect for arbitrary rotation axes.

`PhysicsMover.SetPosition`, `SetRotation` and `SetPositionAndRotation` are immediate pose changes, not simulated movement. They update the matching interpolation baseline and clear the corresponding velocity component so a teleport does not create an artificial carry velocity or a visual interpolation from the old pose. `ApplyState` restores the velocities explicitly after applying the pose.

If a mover has no `IMoverController`, or receives a non-positive simulation delta time, its cached linear and angular velocities are cleared rather than left over from an earlier tick.

## Lifecycle and registration

Motors and movers register from `OnEnable` and unregister from `OnDisable`. Registration is idempotent so repeated enable/registration paths do not add duplicate entries. The system initializes its settings even when a scene contains a manually placed system component.

The system also resets runtime-only singleton/interpolation state at the start of a play session and rebuilds registries after scene loading. This is important when Enter Play Mode Options disable domain or scene reload. Destroyed Unity objects are ignored during simulation/interpolation.

## Collision query buffers and movement limits

The motor uses non-allocating overlap, capsule-cast and raycast queries during normal movement. Its internal result buffers start small and expand on demand when a query fills the entire buffer, up to `MaxCollisionQueryBufferCapacity`. Growth is rare and allocates only when the scene exceeds the current capacity.

Queries that use caller-supplied result arrays cannot replace those arrays. If one of those calls fills the supplied buffer, inspect `LastCollisionQueryBufferWasSaturated` immediately after the query and provide a larger array before relying on the result set. The motor also exposes cumulative buffer growth and saturation counters for profiling.

Overlap tracking and rigidbody projection-hit storage can also grow to the same safety ceiling instead of stopping at their original 16-entry capacity. If the safety ceiling is reached, `OverlapTrackingSaturationCount` and `RigidbodyProjectionHitSaturationCount` report the dropped tracking entries. The configured movement and decollision iteration limits are clamped to valid minimums during validation; movement sweeps now stop at the configured maximum rather than performing an extra sweep.

## Testing checklist

The dedicated KCC PlayMode test assembly includes lifecycle, collision-query, mover and simulation-snapshot regression coverage for:

- singleton creation and settings initialization;
- idempotent motor registration and unregister-on-disable;
- idempotent mover registration and unregister-on-disable;
- null registry entries and non-positive simulation delta time.

Physics behavior still needs Play Mode validation in the Unity Editor. See the KCC maintenance PRs for the specific rotating-platform, collision, and performance scenarios as they are added.
