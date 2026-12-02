# Advanced TPS / FPS Character Controller

[![Windows CI](https://github.com/ironhokage/Advanced-TPS-FPS-Character-Controller/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/ironhokage/Advanced-TPS-FPS-Character-Controller/actions/workflows/ci.yml)
[![Linux CI](https://github.com/ironhokage/Advanced-TPS-FPS-Character-Controller/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/ironhokage/Advanced-TPS-FPS-Character-Controller/actions/workflows/ci.yml)

A personal Unity movement laboratory for maintaining and improving my existing first-person / third-person controller. This is an occasional, hands-on project: a place to test movement ideas, learn from playtests, and have fun without turning it into a second engine-sized commitment.

## Movement goal

The long-term feel target is to learn from **Cyberpunk 2077** and **Mirror's Edge** while making something of my own:

- **Dynamic:** momentum, acceleration, air control, slopes, landings, and camera response should make movement feel alive.
- **Grounded and believable:** motion should have weight and readable physical cues, without treating realism as a requirement to copy every real-world limitation.
- **Easy to control:** input should be predictable, responsive, and forgiving. The player should feel in charge, not fight the controller.
- **Expressive:** sprinting, jumping, turning, and landing should each have a distinct, readable feel.

These games are references for feel and design study, not a feature checklist or a promise to reproduce their systems. The goal is a controller with its own identity.

## Keep the controller

The existing **PlayerBrainController + Kinematic Character Controller (KCC)** setup remains the primary implementation. Improvements should strengthen, clarify, or extend that controller—not replace it with a new controller architecture.

The project is intentionally allowed to be a little “vibe coded”: small experiments, quick prototypes, and occasional playful ideas are welcome. Keep experiments isolated, record what they taught me, and only promote tested improvements into the main controller.

The existing **PlayerBrainController + Kinematic Character Controller (KCC)** implementation remains the primary controller. The project is being improved around that architecture rather than replaced with a different controller.

> **Project status:** active personal/learning project. Some systems are implemented, some are experimental, and runtime behavior still needs to be verified in the Unity Editor. See [the audit](docs/bug-audit.md) and [roadmap](docs/roadmap.md).

## What this project is for

- Maintaining one primary TPS/FPS character controller.
- Studying movement, camera behavior, acceleration, slopes, jumping, and spring-based motion.
- Trying isolated ideas without destabilizing the main controller.
- Testing gameplay and movement concepts that may later inform other projects, including Lucent.
- Keeping the project easy to reopen and continue after a break.

This is deliberately not intended to become a giant general-purpose framework just for the sake of abstraction.

## Current implementation

The repository contains systems for:

| System | Current implementation |
| --- | --- |
| Character motor | Kinematic Character Controller |
| Main orchestration | **PlayerBrainController** |
| Input | Unity Input System via **UniversalInputManager** |
| Perspective | Separate Cinemachine FPS and TPS virtual cameras |
| Ground locomotion | Configurable walk/run settings, acceleration, deceleration, slope and direction factors |
| Air movement | Air steering and velocity limiting |
| Jumping | Jump input, jump buffering and takeoff velocity |
| State machine | Idle, walk, run, jump and in-air states |
| Camera | Rotation, position, zoom, dynamic FOV and procedural effects |
| Spring utilities | Float, Vector2 and Vector3 spring implementations |
| Experiments | Optional movement diagnostics and a place for isolated prototypes |

These are code-level observations, not a claim that every feature has passed a complete playtest. Validate the controller with the checklist in [the roadmap](docs/roadmap.md).

## Requirements

- **Unity Editor:** **6000.5.3f1** (the version recorded by this repository).
- Unity packages are declared in **Packages/manifest.json**.
- The Kinematic Character Controller source is present under **Assets/KinematicCharacterController**.
- The project uses UniTask, Addressables, Cinemachine 3, the Input System and HDRP.
- Git LFS is not currently configured through a repository .gitattributes file.

Open the repository root as the Unity project. Allow the Package Manager to resolve dependencies before opening the main scene.

### Important dependency and licensing note

The repository currently has no root LICENSE file. Do not assume the whole project is open-source or that third-party assets can be redistributed. The KCC asset, packages, models, textures and spring code may have separate terms. The spring implementation includes its upstream MIT attribution in the source file; keep that notice when modifying or copying it.

## Open and run

1. Clone the repository.
2. Open the project root in Unity Hub using Unity **6000.5.3f1**.
3. Let Unity resolve the packages in **Packages/manifest.json**.
4. Open **Assets/OutdoorsScene.unity** (it is currently the enabled scene in Build Settings).
5. Check the player prefab/scene object has its serialized references assigned:
   - KCC motor
   - Universal input manager
   - Walk and Run settings
   - FPS and TPS Cinemachine cameras tagged **FPSVCam** and **TPSVCam**
   - Required Addressables settings and entries
6. Enter Play Mode and test the controls below.

If the scene does not run as expected, start with the Console errors and the [known issues](docs/bug-audit.md). The repository is not yet a plug-and-play Unity package.

## Controls

These are the bindings currently stored in **Assets/Player/Input/UniversalInputActions.inputactions**.

| Action | Keyboard / mouse | Gamepad |
| --- | --- | --- |
| Move | WASD | Left stick |
| Look | Mouse delta | Right stick |
| Jump | F | South face button |
| Run | Left Shift | Left stick press |
| Change camera | V | Select / touchpad button |
| Zoom | Mouse wheel | D-pad |
| Dash | Space | Not currently bound |

The Input Actions asset also contains a separate **UserElements** map and an unused **New action map**. Dash and crouch are not yet integrated into the main movement state graph; see the audit.

## Project structure

The structure is organized by responsibility. Existing Unity assets have intentionally not been mass-moved during this upgrade because Unity serializes references through .meta GUIDs.

```text
Assets/
├── Player/
│   ├── Events/
│   ├── Experiments/            # Optional diagnostics and isolated prototypes
│   ├── Input/
│   ├── Prefabs/
│   ├── Scripts/
│   │   ├── Camera/
│   │   ├── Locomotion/
│   │   ├── Managers/
│   │   ├── Physics/
│   │   ├── StateMachines/
│   │   └── TestingScripts/
│   ├── Spring/
│   ├── Utilities/
│   └── Visuals/
├── KinematicCharacterController/ # KCC source, examples and walkthroughs
└── Thirdparty/                   # Third-party content

Packages/                         # Unity package manifest and lockfile
ProjectSettings/                  # Editor, player and build settings
docs/                             # Architecture, audit and roadmap
scripts/ci/                       # Cross-platform repository validation
.github/workflows/                # CI definitions
```

See [Architecture](docs/architecture.md) for the main runtime flow.

## Movement experiments

The primary controller stays in **Assets/Player/Scripts**. Optional experiments live separately in **Assets/Player/Experiments**.

### Movement debug overlay

1. Add **MovementDebugOverlay** to the same GameObject as **PlayerBrainController**.
2. Leave its Player field empty to auto-find the controller, or assign it.
3. Enter Play Mode.
4. Press **F3** to toggle the overlay.

It shows the current state, speed, velocity, grounding information, ground normal and approximate FPS. It is a lightweight diagnostic overlay, not a replacement for the Unity Profiler.

Keep prototypes isolated until they've been tested. Promote an experiment into the main controller only after checking FPS and TPS, keyboard and gamepad input, slopes, jumping and landings.

## CI: Windows and Linux

The workflow at **.github/workflows/ci.yml** has two layers:

1. **Project validation on Windows and Linux:** checks the Unity project layout, package manifest, Input Actions, scene references, required tags and C# metadata.
2. **Unity player builds:** creates Windows 64-bit and Linux 64-bit builds using GameCI when Unity license secrets are configured.

### Configure Unity build secrets

For a Unity Personal license, add this repository secret:

- **UNITY_LICENSE** — contents of your Unity license file.

For a Unity Professional license, add:

- **UNITY_EMAIL**
- **UNITY_PASSWORD**
- **UNITY_SERIAL**

GameCI's Unity Builder uses these credentials to activate Unity during CI. Without them, the cross-platform validation jobs still run, and the Unity build jobs report that they were skipped. See the [GameCI builder documentation](https://game.ci/docs/github/builder/) and [license activation guide](https://game.ci/docs/github/activation/).

The project does not yet contain a dedicated EditMode/PlayMode test suite. CI therefore does not pretend that automated gameplay tests exist; the Unity builds serve as compilation/import/build checks until tests are added.

## Building locally

Use Unity's Build Profiles / Build Settings to build the enabled scene for:

- Windows: **StandaloneWindows64**
- Linux: **StandaloneLinux64**

The checked-in Build Settings currently enable **Assets/OutdoorsScene.unity**. Confirm that Addressables content is configured for the chosen build mode before producing a player.

## Documentation

- [Architecture overview](docs/architecture.md)
- [Bug audit and known limitations](docs/bug-audit.md)
- [Upgrade roadmap and playtest checklist](docs/roadmap.md)
- [Movement experiments](Assets/Player/Experiments/README.md)
- [Low-pressure hobby year plan](docs/hobby-year-plan.md)

## Development approach

The controller is the main project, not a disposable prototype. Keep changes incremental:

1. Reproduce a problem.
2. Identify the system responsible.
3. Make the smallest safe change.
4. Validate in the Unity Editor.
5. Record what changed and how it was tested.

Avoid broad rewrites and unnecessary folder moves. Preserve serialized asset references and existing .meta GUIDs.

## Credits

- [Kinematic Character Controller](https://assetstore.unity.com/packages/tools/physics/kinematic-character-controller-99131)
- [UniTask](https://github.com/Cysharp/UniTask)
- [Juicy Springs / LlamaAcademy](https://github.com/llamacademy/juicy-springs)
- Original spring implementation attribution is included in **Assets/Player/Spring/BaseSpring.cs** and **FloatSpring.cs**.

Third-party names and links are provided for attribution and dependency discovery; their owners retain their respective rights.


## Timed update plan

This is a lightweight cadence, not a deadline. Use it when Lucent work is on track; skip a session whenever it would distract from Lucent.

| Timebox | Focus | Deliverable |
| --- | --- | --- |
| Session 1 — 30–60 min | Check CI, reproduce current issues, capture a baseline | Note scene, settings, input device, route, and what feels wrong |
| Session 2 — 30–60 min | Pick one variable: acceleration, air control, jump, camera, or landing | One isolated experiment and before/after notes |
| Session 3 — 30–60 min | Test in FPS/TPS and keyboard/gamepad where available | Keep/revert decision and a short test record |
| Session 4 — 30 min | Clean up and decide the next tiny task | Small commit or parked experiment; no forced feature |
| Ongoing — every 2–4 weeks | Revisit only if it is still fun or useful | One focused improvement, or no change |

**Stop rule:** if a task expands beyond two short sessions, park it with a note. Do not let this project take time from Lucent's current milestone.

## Manual work that helps both this project and Lucent

### High-value, short tasks

- Write a movement-feel note: describe one issue plainly, then identify likely variables. This practices turning subjective feedback into engineering hypotheses.
- Record a baseline: Unity version, scene, settings, input device, FPS, and a repeatable route. This builds the same profiling discipline useful in Lucent.
- Change one variable at a time: acceleration, deceleration, air control, jump height, camera damping, or FOV. Keep a tiny before/after table.
- Draw the movement update flow: input → desired velocity → motor movement → grounding/state update → camera. This reinforces system separation useful in Lucent.
- Keep a vector/math notebook: explain velocity, acceleration, dot products, ground-plane projection, and interpolation; add pseudocode or a C++ equivalent when relevant to Lucent.
- Use the Unity Profiler to answer one specific question, such as whether a camera effect allocates or which update path costs time.
- Test edge cases: stop/start, reverse direction, walk/run transition, slopes up/down, jump while moving, land and immediately jump, FPS/TPS switch, and gamepad reconnect.
- Maintain a tiny reproduction log: expected result, actual result, steps, and the smallest suspected system.

### Occasional deeper tasks — only when Lucent is not under pressure

- Add one small PlayMode test for a deterministic behavior, such as a settings clamp or state transition.
- Compare keyboard and gamepad response and document where the feel differs.
- Prototype a camera response or input curve in isolation, then write down the transferable idea—not necessarily the Unity implementation.
- Analyze a short reference clip for timing, anticipation, acceleration, and camera response without trying to recreate an entire game.
- Improve one diagnostic or test helper that could inspire a lightweight equivalent in Lucent.

Avoid building a custom editor, general movement framework, full animation system, or large feature just to make this repo feel “complete.” The value is in controlled experiments and what you learn. **Lucent stays the priority; this project should support it, not create a competing deadline.**
