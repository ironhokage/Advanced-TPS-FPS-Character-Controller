# Movement test and verification tools

## Generate the movement test scene

1. Save your current Unity scene.
2. Select **Tools → Character Controller → Generate Movement Test Scene**.
3. Open `Assets/Player/Tests/Scenes/MovementTestScene.unity`.
4. The builder attempts to instantiate the existing player prefab, then creates flat ground, slopes, stairs, a low-ceiling/ledge area, a landing platform and a KCC moving platform.
5. Run the checklist in `docs/movement-test-matrix.md`.

The builder does not modify the source player prefab. If the prefab is missing, the scene is still generated without a player.

## Automated EditMode tests

The `Player.Movement.Tests` assembly contains NUnit tests for the pure movement calculations in `Player.Movement.Math`. Run them from **Window → General → Test Runner → EditMode**. These tests do not prove that the KCC motor, scene references, input actions or player feel are correct; those still require Play Mode checks.

## Movement profile comparison

Use **Tools → Character Controller → Compare Movement Profiles** to inspect two ScriptableObject settings assets side by side. The candidate column is editable; changes apply to the candidate asset and should be saved deliberately.

## Performance sampling

Add `MovementPerformanceMonitor` beside `MovementDebugOverlay` on the player object. The F3 overlay will display whichever CPU/GPU/memory counters the current Unity Editor and platform expose. Unavailable counters are labelled as such. Use Unity Profiler captures for authoritative profiling and frame-time analysis.
