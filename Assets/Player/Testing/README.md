# Movement test and verification tools

## Generate the movement test scene

1. Save your current Unity scene. The generator also asks before replacing an existing generated test scene.
2. Select **Tools → Character Controller → Generate Movement Test Scene**.
3. Open `Assets/Player/Tests/Scenes/MovementTestScene.unity`.
4. The builder attempts to instantiate the existing player prefab, then creates flat ground, slopes, stairs, a low-ceiling/ledge area, a landing platform and a KCC moving platform.
5. Run the checklist in `docs/movement-test-matrix.md`.

The builder does not modify the source player prefab. If the prefab is missing, the scene is still generated without a player.

## Automated EditMode tests

The `Player.Movement.Tests` assembly contains NUnit tests for the pure movement calculations in `Player.Movement.Math`. Run them from **Window → General → Test Runner → EditMode**. These tests do not prove that the KCC motor, scene references, input actions or player feel are correct; those still require Play Mode checks.

## Movement profiles and comparison

Create reusable assets through **Create → Character Controller → Movement Profile** to bundle ground and air movement, jump, walk/run, crouch and dash tuning. Assign the profile on PlayerBrainController; individual settings remain as fallbacks. Use **Tools → Character Controller → Compare Movement Profiles** to inspect two ScriptableObject settings assets side by side. The candidate column is editable; changes apply to the candidate asset and should be saved deliberately.

## Dash and controls

- Jump uses Space (F remains an alternate); Dash uses Left Alt / gamepad X or Square and the serialized DashSettings in PlayerBrainController or MovementProfile.
- Crouch uses Left Ctrl / gamepad buttonEast. It only changes capsule height and applies the configured crouch movement multiplier; there is no slide behavior.
- Call UniversalInputManager.StartRebinding(actionName, bindingIndex) from a settings UI to begin an interactive rebind. Overrides are saved to PlayerPrefs; ResetBindingOverrides restores defaults.
- PlayerControllerPreferences exposes persistent camera sensitivity and invert-Y preferences. Head-bob has been removed.

## Performance sampling

Add `MovementPerformanceMonitor` beside `MovementDebugOverlay` on the player object. The F3 overlay will display whichever CPU/GPU/memory counters the current Unity Editor and platform expose. Unavailable counters are labelled as such. Use Unity Profiler captures for authoritative profiling and frame-time analysis.

## KCC regression tests

The dedicated KCC PlayMode test assembly includes regression tests for:

- singleton creation, settings initialization and motor/mover registration lifecycle;
- null registry entries, invalid simulation delta times and callback-driven component disable during a simulation tick;
- overlap query buffer saturation, internal buffer growth and movement iteration validation;
- negative arbitrary-axis platform rotation, point velocity on rotating platforms, teleport interpolation history and stale mover velocity.

Run these from **Window → General → Test Runner → PlayMode**. The Unity Editor version for this repository is recorded in `ProjectSettings/ProjectVersion.txt`. The tests still need to be executed in that Editor; repository CI structure checks are not a substitute.

## Generate a repeatable KCC stress scene

1. Open **Tools → KCC → Stress Test Scene Generator**.
2. Choose a character count (1–500), grid width and whether to include stairs/slope geometry.
3. Generate the scene. The tool saves it as `Assets/Player/Testing/KCCStressTest.unity` and asks before overwriting an existing copy.
4. Open the generated scene and enter Play Mode.
5. Profile the fixed-step simulation at 1, 50, 100, 250 and 500 characters. Record CPU time, GC Alloc, query-buffer growth/saturation counters, overlap/projection tracking saturation counters and behavior around the moving platform and collision course.

The generated characters use deterministic circular movement and the platform translates/rotates on a fixed-step controller. The behaviours are editor-test tooling, so this scene is intended for Unity Editor Play Mode profiling and should not be added to a player build. Keep hardware, Unity version, fixed timestep and scene settings constant when comparing captures.
