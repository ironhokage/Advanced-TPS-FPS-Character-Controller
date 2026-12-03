# Movement test and verification tools

## Generate the movement test scene

1. Save your current Unity scene. The generator also asks before replacing an existing generated test scene.
2. Select **Tools → Character Controller → Generate Movement Test Scene**.
3. Open `Assets/Player/Tests/Scenes/MovementTestScene.unity`.
4. The builder attempts to instantiate the existing player prefab, then creates flat ground, slopes, stairs, a low-ceiling/ledge area, a landing platform and a KCC moving platform and a swimming trigger volume.
5. Run the checklist in `docs/movement-test-matrix.md`.

The builder does not modify the source player prefab. If the prefab is missing, the scene is still generated without a player.

## Automated EditMode tests

The `Player.Movement.Tests` assembly contains NUnit tests for the pure movement calculations in `Player.Movement.Math`. Run them from **Window → General → Test Runner → EditMode**. These tests do not prove that the KCC motor, scene references, input actions or player feel are correct; those still require Play Mode checks.

## Movement profiles and comparison

Create reusable assets through **Create → Character Controller → Movement Profile** to bundle ground and air movement, jump, walk/run, crouch/slide, dash and camera-motion tuning. Assign the profile on PlayerBrainController; individual settings remain as fallbacks. Use **Tools → Character Controller → Compare Movement Profiles** to inspect two ScriptableObject settings assets side by side. The candidate column is editable; changes apply to the candidate asset and should be saved deliberately.

## Dash, swimming and controls

- Dash uses the existing Dash input action (Space / gamepad X or Square) and the serialized DashSettings in the PlayerBrainController or MovementProfile.
- Crouch uses Left Ctrl / gamepad buttonEast. If sprinting above the slide threshold, crouch starts a momentum slide.
- Swimming volumes use a trigger collider with SwimmingVolume. Place the volume transform at the water surface, or configure SurfaceOffset. Jump strokes move upward and crouch strokes move downward while inside water.
- Call UniversalInputManager.StartRebinding(actionName, bindingIndex) from a settings UI to begin an interactive rebind. Overrides are saved to PlayerPrefs; ResetBindingOverrides restores defaults.
- PlayerControllerPreferences exposes persistent camera sensitivity, invert-Y and head-bob preferences.

## Performance sampling

Add `MovementPerformanceMonitor` beside `MovementDebugOverlay` on the player object. The F3 overlay will display whichever CPU/GPU/memory counters the current Unity Editor and platform expose. Unavailable counters are labelled as such. Use Unity Profiler captures for authoritative profiling and frame-time analysis.
