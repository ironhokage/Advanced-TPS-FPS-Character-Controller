# Upgrade roadmap

The goal is to preserve the existing PlayerBrainController + Kinematic Character Controller architecture and make it dependable as a long-lived movement sandbox.

## Completed in this improvement pass

- [x] Add configurable coyote time alongside jump buffering.
- [x] Expand F3 diagnostics with horizontal/vertical speed, ground collider, slope angle and snap status.
- [x] Add Scene-view velocity and ground-normal gizmos.
- [x] Add optional ProfilerRecorder sampling for CPU, GPU, GC allocation and system memory counters.
- [x] Add a generated movement test-scene builder with flat ground, slopes, stairs, ledges/low ceiling, landing platform and a KCC PhysicsMover platform.
- [x] Add EditMode tests for pure jump-timing, landing-impact and crouch movement calculations.
- [x] Add a movement ScriptableObject profile comparison EditorWindow.
- [x] Add configurable crouch with capsule resizing and obstruction checks before standing.
- [x] Connect dash input to a configurable dash manager and state-machine state.
- [x] Add reusable MovementProfile assets that can bundle ground, air, jump, walk/run, crouch and dash settings.
- [x] Add persistent interactive input rebinding and player-facing camera preferences.
- [x] Add crouch-only state-machine support and keyboard/gamepad input bindings.
- [x] Apply configured TPS camera position/rotation smoothing.
- [x] Document the manual test matrix and editor tools.

## Remaining verification and follow-up

### 1. Grounding and landing

- [x] Expose stable-ground, found-ground, slope-angle, ground-normal, collider, snapping and last-landing-impact diagnostics.
- [x] Add repeatable test cases for slopes, steps, ledges, jumps and landings.
- [ ] Verify grounding and landing behavior in Play Mode across frame rates and both camera modes.
- [ ] Tune KCC grounding values only after recording a baseline and identifying a reproducible failure.

### 2. Movement test scene and moving platforms

- [x] Add an Editor command to generate a dedicated movement test scene.
- [x] Use the project's KCC PhysicsMover integration for the moving-platform test object.
- [ ] Generate/open the scene in Unity and verify the project player prefab and platform behavior.
- [ ] Record translating and rotating platform results in the movement test matrix.

### 3. Automated tests

- [x] Add a dedicated math assembly and EditMode NUnit tests for crouch-height constraints.
- [ ] Run the EditMode suite in Unity Test Runner.
- [ ] Add PlayMode tests for the actual PlayerBrainController, input lifecycle, coyote-time boundaries, crouch obstruction, dash and moving-platform behavior.
- [ ] Add test results or CI execution once the Unity Test Runner setup is validated in the Editor.

### 4. Character movement

- [x] Add crouch stance with capsule-foot preservation and safe stand-up overlap checks.
- [ ] Verify crouch under low ceilings and standing after leaving obstructions.
- [ ] Verify dash cooldown, air-dash policy and collision behavior.

### 5. Camera and performance

- [x] Remove slide mechanics and leave crouch as a standalone stance.
- [x] Remove both head-bob implementations and their user preferences.
- [x] Add eased FPS/TPS camera pose transitions and speed/acceleration-based dynamic FOV.

- [x] Apply exponential smoothing to TPS camera position and rotation using the existing setting.
- [x] Add optional runtime ProfilerRecorder counters and expose supported metrics through F3.
- [ ] Verify the new eased FPS/TPS transition framing in Play Mode at different movement speeds.
- [ ] Capture Unity Profiler baselines and compare CPU/GPU frame time, GC allocation and memory on target hardware.
- [ ] Review whether the legacy HeadBobManager prototype can be removed after confirming there are no external references.

### 6. Tooling and documentation

- [x] Add a side-by-side ScriptableObject movement profile comparison window.
- [x] Add a repeatable manual movement test matrix.
- [x] Add setup instructions for the generated test scene, tests, comparison window and profiler overlay.
- [ ] Verify all new Editor tooling in the target Unity Editor version.

## Explicitly out of scope

- A new Gravity Manager or replacement gravity architecture.
- Mantling and vaulting.
- Multi-player support while the shared static contexts remain in place.
- A broad rewrite of the KCC motor or wholesale asset/folder moves.

## Definition of done for a movement change

A change is ready to merge into the primary controller only when:

- The intended behavior is written down.
- The change has a reproducible test case.
- FPS and TPS camera modes were checked where relevant.
- Keyboard and gamepad input were checked where applicable.
- Grounded, airborne, landing and stance behavior were checked.
- No new console errors or missing serialized references were introduced.
- Documentation reflects new settings and known limitations.

**Human verification required:** static validation and CI cannot establish movement feel or prove serialized scene references, Addressables assets or runtime physics behavior work correctly.
