# Upgrade roadmap

The goal is to preserve the existing character controller and make it dependable as a long-lived movement sandbox.

## Milestones

### 1. Stabilize the controller

- [x] Inspect the Unity project structure and project/package versions.
- [x] Correct FPS yaw accumulation.
- [x] Correct the zero-vector movement fallback.
- [x] Fix the duplicated right-axis movement diagnostic.
- [x] Fix the ground-speed soft-clamp interpolation.
- [x] Make state transitions deterministic and skip self-target transitions so global conditions cannot starve local landing transitions.
- [x] Connect jump/air/landing state paths.
- [x] Add basic dependency validation and camera null guards.
- [x] Harden Input Action registration and gamepad classification.
- [x] Guard the damped float spring against invalid parameters.
- [x] Separate base zoom FOV from dynamic FOV modifiers.
- [x] Rebind camera effects when switching between FPS and TPS.
- [x] Apply the immersive camera offset to the active camera transform.
- [x] Guard pitch soft-zone and gamepad sensitivity edge cases.
- [x] Validate jump and in-air settings after Addressables loading.
- [ ] Verify all changes in the Unity Editor.
- [ ] Run the manual movement checklist in the bug audit.

### 2. Improve repository maintainability

- [x] Remove tracked .idea workspace files.
- [x] Ignore local IDE workspace directories.
- [x] Add a dedicated Experiments folder and usage guide.
- [x] Rewrite the root README.
- [x] Add architecture, bug-audit and roadmap documentation.
- [x] Add cross-platform project validation.
- [ ] Decide whether to add a root project license after reviewing all third-party rights.
- [ ] Consider assembly definitions only after mapping the real dependency graph.

### 3. Cross-platform CI

- [x] Add Windows and Linux static project-validation jobs.
- [x] Add Unity Windows 64-bit and Linux 64-bit build jobs gated by Unity license secrets.
- [ ] Configure the repository's Unity license secrets.
- [ ] Verify a green Windows player build.
- [ ] Verify a green Linux player build.
- [ ] Add EditMode/PlayMode tests after a test assembly and test cases exist.

### 4. Movement experiments

- [x] Add an optional F3 movement diagnostics overlay.
- [ ] Add a dedicated movement test scene with flat ground, slopes, stairs, ledges and moving platforms.
- [ ] Add a reproducible test checklist for camera switching, input devices, jumps, landings and air steering.
- [ ] Add a configurable movement comparison tool for walk/run acceleration, braking and air-control settings.
- [ ] Add optional gizmos for velocity, input direction, ground normal and slope direction.
- [ ] Add a safe experiment template: hypothesis, settings, reproduction steps, observations and result.

### 5. Deeper architecture upgrades

- [x] Move active gravity acceleration and air drag out of hard-coded movement code into serialized `InAirMovementSettings` values.

- [x] Define ownership and release rules for movement and camera Addressables handles; release them on failure, cancellation and controller teardown.
- [ ] Verify interrupted Addressables loads and teardown behavior in the Unity Editor.
- [ ] Decide whether the static PlayerContext pattern should remain single-player or become instance-scoped.
- [ ] Implement coyote time if it remains a desired feature.
- [ ] Connect dash and crouch only when their intended behavior is designed and tested.
- [ ] Finish or remove unused `PlayerGravityManager` apex/hang-time scaffolding after deciding whether variable-height jump behavior is wanted.
- [ ] Finish camera offset/head-bob integration.
- [ ] Add tests for pure movement math and state-machine transitions.

## Definition of done for a movement change

A change is ready to merge into the primary controller only when:

- The intended behavior is written down.
- The change has a reproducible test case.
- FPS and TPS camera modes were checked.
- Keyboard and gamepad input were checked where applicable.
- Grounded, airborne and landing behavior were checked.
- No new console errors or missing serialized references were introduced.
- The README/audit/experiment notes reflect any new limitation or setting.

## Working rhythm

Treat this repository as an occasional project, not a second deadline-heavy engine project. Keep each experiment small enough to finish in a sitting or two, leave a note describing the current state, and make the main controller the stable baseline.


## 6. Code quality and confidence backlog

These are investigation and implementation candidates, not claims that the current code is broken. Work from a reproducible issue, make one focused change, and verify it in the Unity Editor.

- [ ] Audit Addressables handle ownership: define who releases each handle, including success, failure, cancellation, disable, and destroy paths.
- [ ] Review async initialization lifecycle and cancellation. Confirm partially initialized dependencies cannot be used after disable/destroy; add focused tests where practical.
- [x] Make the single-player static-context assumption explicit and reject duplicate PlayerBrainController registration; multi-player remains out of scope until contexts are instance-scoped.
- [ ] Add EditMode tests for pure movement math and settings validation after extracting only logic testable without Unity scene state.
- [ ] Add PlayMode tests for a small set of stable controller behaviors once a reliable test scene exists.
- [x] Validate camera tag counts at runtime and report missing/duplicate FPS/TPS camera assignments.
- [x] Restore the cursor's prior state when the controller is disabled or destroyed.
- [ ] Audit incomplete features (coyote time, dash, crouch, gravity scaffolding, camera smoothing, head bob) and choose per feature: implement, document as unsupported, or remove after reference/asset checks.
- [x] Retain and unsubscribe Input System action callbacks on destruction; reset input state on disable and active-device removal.
- [x] Tie async initialization cancellation to the controller's destroy token.
- [ ] Add a reproducible movement test scene and record baseline settings before tuning behavior.
- [ ] Review package/editor compatibility and third-party notices before dependency upgrades.

**Human verification required:** every behavior-affecting change needs an Editor/Play Mode check. Static validation and CI cannot establish movement feel or prove serialized scene references work at runtime.
