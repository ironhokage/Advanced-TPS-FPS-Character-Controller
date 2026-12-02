# Architecture overview

## Design intent

The existing controller remains the source of truth. This project uses composition: a Unity-facing brain coordinates input, the KCC motor, movement subsystems, camera systems and state changes.

The architecture is useful for experimentation, but it is not yet a fully decoupled reusable package. Some systems read shared static contexts, so the current implementation is best treated as a single active player-controller setup.

## Runtime flow

```mermaid
flowchart TD
    Input[UniversalInputManager] --> Brain[PlayerBrainController]
    Brain --> Movement[MovementDependencies]
    Brain --> Camera[CameraDependencies]
    Movement --> Ground[PlayerGroundMovementManager]
    Movement --> Air[PlayerInAirMovementManager]
    Movement --> Jump[PlayerJumpManager]
    Brain --> Motor[KinematicCharacterMotor]
    Motor --> Handler[KCCMovementCharacterController]
    Handler --> State[StateMachine]
    State --> Idle[Idle / Walk / Run]
    State --> JumpState[Jump]
    State --> AirState[InAir]
    Camera --> CameraRig[FPS / TPS Cinemachine]
    Camera --> Effects[Zoom / FOV / spring effects]
```

## Main responsibilities

### PlayerBrainController

Unity MonoBehaviour entry point. It validates serialized references, registers the shared PlayerContext interfaces, initializes the movement/camera subsystems, routes per-frame input and updates the KCC wrapper.

It should remain a coordinator rather than absorbing the movement algorithms.

### MovementDependencies

Owns the movement managers and translates raw 2D input into a movement vector. It handles the high-level hand-off for movement velocity, jump buffering and run input.

### KCCMovementCharacterController

Implements KCC's **ICharacterController** contract and owns the project's movement state machine. KCC remains responsible for collision-aware character motor simulation; this wrapper supplies project-specific rotation, velocity and callbacks.

### Ground and air movement

- **PlayerGroundMovementManager** handles ground acceleration, direction, slope influence, responsiveness and drag.
- **PlayerInAirMovementManager** applies configurable gravity and air drag, then handles airborne steering and horizontal velocity limiting. Gravity magnitude and air drag live in the `InAirMovementSettings` asset so the active physics behavior is tunable without editing code.
- **PlayerJumpManager** handles jump input, jump buffering and the takeoff velocity.

### CameraDependencies

Coordinates camera settings, input, camera rotation/position and camera effects. The scene must supply the required tagged Cinemachine virtual cameras and Addressables settings.

### Shared contexts

**PlayerContext** and **GroundMovementContext** expose the active movement, orientation and diagnostic interfaces to subsystems that need them. `PlayerContext` now tracks its registering controller and rejects a second active owner; teardown only clears references belonging to that owner. This makes the existing single-player limitation explicit and prevents silent context replacement. Multiple simultaneous players still require instance-scoped contexts throughout the dependent systems.

## Unity asset organization

- **Assets/Player/Scripts/Camera**: camera input, positioning, rotation, FOV and effects.
- **Assets/Player/Scripts/Locomotion**: movement helpers, interfaces, settings and managers.
- **Assets/Player/Scripts/Managers**: top-level coordination and KCC integration.
- **Assets/Player/Scripts/Physics**: gravity and physics settings; some of this area is still scaffold-level.
- **Assets/Player/Scripts/StateMachines**: state interfaces, transition machinery and movement states.
- **Assets/Player/Spring**: reusable damped spring utilities and behaviours.
- **Assets/Player/Experiments**: optional diagnostics and isolated experiments.

Existing Unity folders were not mass-renamed or moved during this upgrade. Keep .meta files with their assets: Unity uses their GUIDs to preserve prefab, scene and ScriptableObject references.

## Extension rules

1. Keep the primary controller implementation in Assets/Player/Scripts.
2. Put temporary prototypes and visual debugging tools in Assets/Player/Experiments.
3. Make tuning values configurable through ScriptableObjects when they are part of normal controller behavior.
4. Avoid adding global static state unless the single-player limitation is intentional.
5. When changing a component's serialized fields or moving an asset, preserve the .meta GUID and inspect prefab/scene references.
6. Keep third-party source and attribution intact.
