# Movement Experiments

This folder is the safe playground for optional diagnostics and small movement experiments.

The original `PlayerBrainController`, `MovementDependencies`, and the existing movement managers remain the primary controller. Experiments should observe or extend those systems rather than replacing them with a second competing controller.

## MovementDebugOverlay

`MovementDebugOverlay` is an optional runtime component that displays:

- Current movement state
- Character velocity and speed
- Grounded / ground-found status
- Ground normal
- Approximate frame rate

### Setup

1. Open the player GameObject that contains `PlayerBrainController`.
2. Add the `MovementDebugOverlay` component to that same GameObject.
3. Leave the `Player` reference empty to auto-find the controller, or assign it explicitly.
4. Enter Play Mode and press **F3** to toggle the overlay.

The overlay is a diagnostic aid, not a profiler. Use the Unity Profiler for CPU, GPU, memory, and frame-time investigations.

## Experiment rules

- Keep experiments isolated in this folder until they have been tested.
- Prefer serialized settings over hard-coded tuning constants.
- Record the scene, settings, and reproduction steps for each experiment.
- Do not move or rename existing Unity assets without preserving their `.meta` GUIDs.
- Promote a successful experiment into the main controller only after checking FPS and TPS, keyboard and gamepad input, slopes, jumping, and landings.
