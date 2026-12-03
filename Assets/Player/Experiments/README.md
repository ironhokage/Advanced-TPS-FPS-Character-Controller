# Movement Experiments

This folder is the safe playground for optional diagnostics and small movement experiments.

The original `PlayerBrainController`, `MovementDependencies`, and existing movement managers remain the primary controller. Experiments should observe or extend those systems rather than replacing them with a second competing controller.

## MovementDebugOverlay

`MovementDebugOverlay` is an optional runtime component that displays:

- Current movement state
- Total, horizontal and vertical character speed
- Character velocity
- Grounded / ground-found status
- Ground normal
- Approximate frame rate

It can also draw selected-object Scene-view gizmos while playing:

- Cyan: current velocity vector
- Yellow: detected ground normal

### Setup

1. Open the player GameObject that contains `PlayerBrainController`.
2. Add the `MovementDebugOverlay` component to that same GameObject.
3. Leave the `Player` reference empty to auto-find the controller, or assign it explicitly.
4. Enter Play Mode and press **F3** to toggle the overlay.
5. Select the player GameObject to see the velocity and ground-normal gizmos in the Scene view.

The overlay is a diagnostic aid, not a profiler. Add MovementPerformanceMonitor beside the overlay to sample supported CPU/GPU/memory counters. Use the Unity Profiler for authoritative CPU, GPU, memory, GC allocations and frame-time investigations.

## Experiment rules

- Keep experiments isolated in this folder until they have been tested.
- Prefer serialized settings over hard-coded tuning constants.
- Record the scene, settings, reproduction steps and observations for each experiment.
- Use `docs/movement-test-matrix.md` for repeatable baseline checks.
- Do not move or rename existing Unity assets without preserving their `.meta` GUIDs.
- Promote a successful experiment into the main controller only after checking FPS and TPS, keyboard and gamepad input, slopes, jumping, landings and moving platforms.
