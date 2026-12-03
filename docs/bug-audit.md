# Bug audit and known limitations

This audit is based on repository source inspection. The Unity Editor and a running player were not available during this repository pass, so fixes marked below are source-level corrections and still require in-editor validation.

## Source issues corrected on the upgrade branch

| Area | Finding | Change |
| --- | --- | --- |
| FPS character rotation | The camera's absolute target yaw was applied repeatedly as a per-frame rotation, which could compound into continuous rotation. | Apply the yaw delta since the previous frame and establish a baseline on camera-mode changes. |
| Movement basis | The FPS fallback projected the up vector onto its own plane, producing a zero vector. | Use safe projected forward/right basis vectors and camera-relative fallback. |
| Ground movement diagnostics | RightDot used ForwardBody, duplicating the forward calculation. | Calculate the right-axis dot product against RightBody. |
| Speed soft clamp | A negative blend amount below max speed could extrapolate the velocity interpolation. | Apply the soft clamp only when speed is above the configured cap. |
| State machine | Transition evaluation was deterministic, but a satisfied global transition targeting the current state could starve state-local transitions. | Skip self-target transitions so local landing transitions can be evaluated; retain explicit transition priority. |
| Player setup | Required Inspector references were dereferenced without actionable validation. | Validate the motor, input manager and walk/run settings before initialization. |
| Camera setup | Missing camera references could lead to null dereferences during update/switch. | Guard camera lookup, switching and update paths; fall back to character forward for movement input. |
| Camera ownership | Duplicate FPS/TPS tags were silently accepted and the cursor could remain locked after disabling the controller. | Require exactly one camera per tag and restore the cursor state when the controller is disabled or destroyed. |
| Camera zoom | The initialization check used OR and could enter the block when either required reference was missing. | Require both the virtual camera and settings object. |
| Zoom / dynamic FOV | The zoom system read back a lens value already modified by dynamic FOV, so the two effects could feed into each other and drift. | Track the zoom/base FOV independently and cache it before applying dynamic modifiers. |
| Camera switching | Zoom and FOV modules could remain bound to the previously active virtual camera after an FPS/TPS switch. | Rebind the camera effects to the active Cinemachine camera while preserving the base zoom value. |
| Immersive camera offset | The immersive effect calculated a final camera position, but the result was not written back to the active virtual camera. | Apply the computed final position after the base camera position is updated. |
| Neutral-slope FOV | A zero slope factor was treated as downhill because Mathf.Sign(0) returns a positive value. | Use a neutral threshold and only apply uphill/downhill curves when a slope factor exists. |
| Gamepad sensitivity | A zero delta/sensitivity combination could divide by zero while normalizing the gamepad smoothing curve. | Guard a near-zero maximum input magnitude. |
| Camera pitch soft zone | A serialized soft-zone value of zero could divide by zero in the pitch-resistance calculation. | Clamp the effective soft-zone width to a small positive value. |
| Jump / air settings | A missing Addressables entry could leave settings null before the movement code used them. | Validate the jump and air-movement settings immediately after loading. |
| Input actions | Missing action names could be dereferenced during event registration. | Centralize action lookup and report missing actions. |
| Input callback lifetime | Action callbacks were attached without retaining delegates for teardown. | Retain each action/delegate pair and unsubscribe on destruction; reset device state when the active device is removed. |
| Gamepad device detection | Gamepad stick input could be classified as buttons, so camera input selection could ignore it. | Classify Gamepad and Joystick devices as joystick input. |
| Spring integration | Invalid timestep or spring parameters could produce non-finite math results. | Guard invalid timestep, mass and stiffness; reset now returns to StartValue. |
| Air physics tuning | Gravity and air drag were hard-coded in the movement callback. | Move both values into InAirMovementSettings and apply them in the in-air movement manager, including frames with no steering input. |
| Lifecycle | Async cancellation and static shared contexts were not consistently cleaned up on teardown. | Cancel in OnDestroy and clear context references owned by this controller. |
| Repository hygiene | IDE workspace files were checked into the Unity project, including inside Assets. | Remove tracked .idea workspace files and ignore IDE-local metadata. |

## Known issues and incomplete areas

These are not claimed as fixed:

- **Addressables handle lifetime:** movement and camera settings loaders now retain their Addressables handles, release them on failed or cancelled initialization, and release successful loads during controller teardown. Expected cancellation is handled separately from load failures so normal teardown does not produce false error logs. Cancellation stops the await; it does not guarantee that the underlying Addressables operation itself is cancelled. Interrupted loads and scene teardown still require Unity Editor verification.
- **Coyote time:** configurable coyote time is now wired into PlayerJumpManager alongside jump buffering. Its timing boundaries still require Play Mode verification.
- **Dash:** the existing Dash action now starts a configurable dash manager with ground/air policy, duration, cooldown and vertical-velocity preservation. Keyboard Space and gamepad west-face-button bindings are present; timing and collisions require Play Mode verification.
- **Swimming:** SwimmingVolume trigger components register active water volumes; the swimming manager applies horizontal swim control, buoyancy/drag and jump/crouch vertical strokes. Water entry/exit, trigger containment and surface behavior require Play Mode verification.
- **Moving platforms:** the KCC motor supports PhysicsMover. A test-scene builder creates a moving platform using that supported integration; actual character attachment, rotation and inherited-momentum behavior still require Play Mode verification.
- **Automated tests:** EditMode NUnit tests cover pure jump-timing, landing-impact and crouch/slide math. They do not yet exercise the live KCC motor, state machine, input lifecycle or camera in Play Mode.
- **Crouch / slide:** the Player action map now defines keyboard/gamepad crouch input. Crouch capsule resizing, safe stand-up overlap checks, slide friction/steering and state-machine states are implemented; low-ceiling and slope behavior still require Play Mode verification.
- **Gravity manager:** active gravity and air drag are now configurable through InAirMovementSettings and applied by PlayerInAirMovementManager. PlayerGravityManager remains scaffold-level and its apex/hang-time logic is not integrated; do not treat it as an active system.
- **Camera smoothing:** TPS camera position and rotation now use the configured TpsCameraPositionSmoothing value. Verify mode switching and camera snap behavior in Play Mode.
- **Head bob:** a new optional CameraMotionManager provides smoothed first-person positional bob based on grounded planar velocity. The older HeadBobManager spring prototype remains unused and should be removed only after confirming no external consumers.
- **Static contexts:** the shared PlayerContext/GroundMovementContext design remains single-player. PlayerContext now enforces one active PlayerBrainController owner and refuses a second registration instead of silently replacing the first. Supporting multiple players still requires instance-scoped contexts throughout dependent systems.
- **Jump state presentation:** jump state hooks currently mainly log enter/exit; animation integration and landing polish remain unfinished.
- **Input rebinding and preferences:** interactive rebinding is exposed through UniversalInputManager and persists Input System overrides in PlayerPrefs. Camera sensitivity multiplier, invert-Y and head-bob preferences also persist; a complete settings UI is not included.
- **Movement profiles:** MovementProfile ScriptableObjects can bundle ground, air, jump, walk/run, crouch/slide, dash and camera-motion settings. Profiles are optional; the existing Addressables settings remain the fallback.
- **Input device policy:** the camera handler selects mouse or joystick look. Keyboard does not produce a camera-look vector, which is expected for mouse-look games but should be documented if alternative control schemes are added.
- **Third-party and package compatibility:** the project uses a fairly recent Unity editor/package set. Upgrade packages separately and test the scene, Addressables, camera and KCC integration after each upgrade.

## High-priority manual verification

Before treating the branch as stable, run these checks in the Unity Editor:

1. Open Assets/OutdoorsScene.unity and confirm all player, camera, settings and Addressables references resolve.
2. Test FPS movement while rotating the mouse in both directions. Confirm the player rotates by the intended yaw delta and does not drift.
3. Switch FPS/TPS repeatedly and check there is no sudden yaw or camera snap.
4. Test keyboard and gamepad move/look input.
5. Test idle → walk → run, release-to-idle, jump from idle/walk/run, airborne steering and landing.
6. Test slopes while moving forward, backward and sideways.
7. Test zoom/FOV and verify that the Cinemachine camera's final lens/position values are updated as intended.
8. Toggle the F3 diagnostics overlay and compare its speed/grounded values with the Inspector and Profiler.
9. Generate the MovementTestScene and test crouch under the low ceiling, dash cooldowns, water entry/exit, and moving-platform attachment.
10. Test interactive rebinding, confirm saved overrides survive a restart, and reset them to defaults.
9. Build Windows and Linux players locally or via configured CI and test both executables.

## Audit boundaries

This pass focused on the project's own Assets/Player code and repository configuration. KCC's bundled sample/walkthrough scripts and third-party assets were not rewritten as part of the controller upgrade.
