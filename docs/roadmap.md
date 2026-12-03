# Upgrade roadmap

The goal is to preserve the existing character controller and make it dependable as a long-lived movement sandbox.

## Completed in this improvement pass

- [x] Add configurable coyote time to the existing jump settings and jump manager.
- [x] Expand the optional F3 overlay with horizontal/vertical speed and Scene-view velocity/ground-normal gizmos.
- [x] Document a repeatable manual movement test matrix.

## Milestones

### 1. Stabilize the controller

- [x] Inspect the Unity project structure and project/package versions.
- [x] Correct FPS yaw accumulation and zero-vector movement fallback.
- [x] Fix movement diagnostics and ground-speed soft-clamp interpolation.
- [x] Make state transitions deterministic and prevent self-target global transitions from starving landing transitions.
- [x] Connect jump/air/landing state paths.
- [x] Add dependency validation and camera null guards.
- [x] Harden Input Action registration, gamepad classification and device-removal handling.
- [x] Guard the damped float spring against invalid parameters.
- [x] Separate base zoom FOV from dynamic FOV modifiers and rebind effects on FPS/TPS switches.
- [x] Apply immersive camera offset to the active camera transform.
- [x] Guard pitch soft-zone and gamepad sensitivity edge cases.
- [x] Validate jump and in-air settings after Addressables loading.
- [x] Implement configurable coyote time alongside existing jump buffering.
- [ ] Verify all behavior changes in the Unity Editor.
- [ ] Run the manual movement checklist in `docs/movement-test-matrix.md`.

### 2. Improve repository maintainability

- [x] Remove tracked IDE workspace files and ignore local workspace directories.
- [x] Add a dedicated Experiments folder and usage guide.
- [x] Rewrite the root README and add architecture, bug-audit and roadmap documentation.
- [x] Add cross-platform project validation.
- [ ] Review third-party rights before deciding whether to add a root project license.
- [ ] Consider assembly definitions only after mapping the real dependency graph.

### 3. Cross-platform CI and automated tests

- [x] Add Windows and Linux static project-validation jobs.
- [x] Add Unity Windows 64-bit and Linux 64-bit build jobs gated by Unity license secrets.
- [ ] Configure the repository's Unity license secrets.
- [ ] Verify green Windows and Linux player builds.
- [ ] Establish a test assembly strategy that can test project code without destabilizing the existing Unity asset/assembly layout.
- [ ] Add EditMode tests for pure movement math and state-machine transitions.
- [ ] Add PlayMode tests for a small set of stable controller behaviors.

### 4. Movement experiments

- [x] Add an optional F3 movement diagnostics overlay.
- [x] Add velocity and ground-normal Scene-view gizmos.
- [x] Add a reproducible manual movement test matrix.
- [ ] Build a dedicated movement test scene with flat ground, slopes, stairs, ledges and moving platforms.
- [ ] Add a configurable movement comparison tool for walk/run acceleration, braking and air-control settings.
- [ ] Add a safe experiment template: hypothesis, settings, reproduction steps, observations and result.

### 5. Character movement extensions

- [ ] Verify and document KCC moving-platform behavior using a project-owned test scene.
- [ ] Design crouch as a reversible capsule/stance change, including obstruction checks before standing.
- [ ] Design slide as a separate movement mode that consumes crouch/stance state rather than a second competing controller.
- [ ] Prototype mantle/vault traversal in an isolated experiment before integrating it into the main state machine.
- [ ] Review jump apex/variable-height behavior separately; do not activate the unfinished gravity/apex scaffolding as part of this pass.
- [ ] Tune camera smoothing and head-bob only after recording a baseline and checking FPS/TPS.

## Explicitly out of scope

- A new Gravity Manager or replacement gravity architecture.
- Multi-player support while the shared static contexts remain in place.
- Broad controller rewrites or mass asset/folder moves.

## Definition of done for a movement change

A change is ready to merge into the primary controller only when:

- The intended behavior is written down.
- The change has a reproducible test case.
- FPS and TPS camera modes were checked.
- Keyboard and gamepad input were checked where applicable.
- Grounded, airborne and landing behavior were checked.
- No new console errors or missing serialized references were introduced.
- Documentation reflects new settings and known limitations.

## Working rhythm

Keep each experiment small enough to finish in a sitting or two. Make the main controller the stable baseline, and keep prototypes isolated until their behavior is understood.

**Human verification required:** static validation and CI cannot establish movement feel or prove serialized scene references work at runtime.
