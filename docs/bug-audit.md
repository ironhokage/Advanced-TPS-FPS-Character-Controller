# Bug audit and known limitations

This audit is based on repository source inspection. The Unity Editor and a running player were not available during this repository pass, so fixes marked below are source-level corrections and still require in-editor validation.

## Source issues corrected on the upgrade branch

| Area | Finding | Change |
| --- | --- | --- |
| FPS character rotation | The camera's absolute target yaw was applied repeatedly as a per-frame rotation, which could compound into continuous rotation. | Apply the yaw delta since the previous frame and establish a baseline on camera-mode changes. |
| Movement basis | The FPS fallback projected the up vector onto its own plane, producing a zero vector. | Use safe projected forward/right basis vectors and camera-relative fallback. |
| Ground movement diagnostics | RightDot used ForwardBody, duplicating the forward calculation. | Calculate the right-axis dot product against RightBody. |
| Speed soft clamp | A negative blend amount below max speed could extrapolate the velocity interpolation. | Apply the soft clamp only when speed is above the configured cap. |
| State machine | Transition sets used unordered iteration, and jump/air state paths were incomplete in the KCC wrapper. | Make transition evaluation deterministic and wire ground, jump, air and landing state paths. |
| Player setup | Required Inspector references were dereferenced without actionable validation. | Validate the motor, input manager and walk/run settings before initialization. |
| Camera setup | Missing camera references could lead to null dereferences during update/switch. | Guard camera lookup, switching and update paths; fall back to character forward for movement input. |
| Camera zoom | The initialization check used OR and could enter the block when either required reference was missing. | Require both the virtual camera and settings object. |
| Input actions | Missing action names could be dereferenced during event registration. | Centralize action lookup and report missing actions. |
| Gamepad device detection | Gamepad stick input could be classified as buttons, so camera input selection could ignore it. | Classify Gamepad and Joystick devices as joystick input. |
| Spring integration | Invalid timestep or spring parameters could produce non-finite math results. | Guard invalid timestep, mass and stiffness; reset now returns to StartValue. |
| Lifecycle | Async cancellation and static shared contexts were not consistently cleaned up on teardown. | Cancel in OnDestroy and clear context references owned by this controller. |
| Repository hygiene | IDE workspace files were checked into the Unity project, including inside Assets. | Remove tracked .idea workspace files and ignore IDE-local metadata. |

## Known issues and incomplete areas

These are not claimed as fixed:

- **Addressables handle lifetime:** the settings loaders call Addressables.LoadAssetAsync; handle ownership/release still needs a consistent lifecycle design. Cancellation of the await does not necessarily mean the underlying Addressables operation was cancelled.
- **Coyote time:** coyote settings assets exist, but the current jump manager primarily implements jump buffering. Verify whether coyote time is actually wired before relying on it.
- **Dash:** the Input Actions asset has a Dash action and the input manager emits dash events, but dash is not yet connected to the primary movement state graph.
- **Crouch:** crouch events exist in the input manager, but the current Player action map does not define a Crouch action.
- **Gravity manager:** PlayerGravityManager appears scaffold-level and is not the active gravity implementation used by the current movement callback.
- **Camera offset chain:** the immersive FOV effect computes an offset, but verify whether that value reaches the final camera anchor/position in the scene.
- **Camera smoothing setting:** TpsCameraPositionSmoothing is present in CameraPositionSettings; the current camera positioning implementation does not appear to apply it.
- **Head bob:** the stop-state spring target updates in HeadBobManager are commented out; this effect should be treated as incomplete.
- **Static contexts:** the shared PlayerContext/GroundMovementContext design assumes one active player. Supporting multiple players requires replacing or scoping these static references.
- **Jump state presentation:** jump state hooks currently mainly log enter/exit; animation integration and landing polish remain unfinished.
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
9. Build Windows and Linux players locally or via configured CI and test both executables.

## Audit boundaries

This pass focused on the project's own Assets/Player code and repository configuration. KCC's bundled sample/walkthrough scripts and third-party assets were not rewritten as part of the controller upgrade.
