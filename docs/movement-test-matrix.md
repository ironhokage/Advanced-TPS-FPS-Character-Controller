# Movement Test Matrix

This document defines repeatable manual checks for the existing PlayerBrainController + Kinematic Character Controller setup. It is a test procedure, not a claim that the scenarios have already passed.

## Before testing

- Use a disposable test scene with the same player prefab, camera setup, Addressables groups and input actions as the intended project scene.
- Record the Unity Editor version, target platform, frame-rate setting and active input device.
- Keep the F3 MovementDebugOverlay enabled.
- Record the relevant WalkSettings, RunSettings, JumpSettings and InAirMovementSettings values before changing them.
- Run each scenario in both FPS and TPS modes where camera behavior is relevant.

## Ground movement

- [ ] Start from rest and move forward, backward and diagonally.
- [ ] Release input from walking and running; observe braking and residual drift.
- [ ] Change direction while stationary and while moving at speed.
- [ ] Move along a slope, uphill and downhill, then cross the slope.
- [ ] Traverse stairs and a short step obstacle.
- [ ] Confirm the character does not gain unexplained speed when below the configured speed cap.

## Jumping and landing

- [ ] Jump from stable ground and confirm one takeoff per press.
- [ ] Press jump shortly before landing and verify the configured jump buffer.
- [ ] Walk off a ledge and press jump inside the configured coyote-time window.
- [ ] Walk off a ledge and press jump after the coyote-time window; it should not trigger a mid-air jump.
- [ ] Land while holding movement input and while releasing movement input.
- [ ] Repeat at different frame rates and with keyboard and gamepad.
- [ ] Verify grounded/airborne state transitions and inspect vertical speed in the overlay.

## Air movement

- [ ] Steer in each direction while airborne.
- [ ] Release movement input in the air and observe gravity/drag without steering acceleration.
- [ ] Try to gain additional horizontal speed while already above the configured air-speed cap.
- [ ] Compare air control with the same input sequence from a repeatable starting point.

## Moving platforms

- [ ] Stand still on a translating KCC PhysicsMover platform.
- [ ] Walk and jump while the platform is moving.
- [ ] Test a rotating platform if the scene includes one.
- [ ] Step off the platform and confirm the character's inherited motion is understandable and repeatable.
- [ ] Repeat with FPS and TPS cameras.

## Camera and input lifecycle

- [ ] Switch FPS/TPS repeatedly while moving and while stationary.
- [ ] Test zoom and dynamic FOV together; check for cumulative FOV drift.
- [ ] Disconnect and reconnect a gamepad while the controller is enabled.
- [ ] Disable and re-enable the controller; verify input does not remain stuck.
- [ ] Destroy the player during or after asynchronous initialization and check for errors or leaked Addressables handles.

## Performance and observations

- [ ] Capture a Unity Profiler baseline in the same scene before tuning.
- [ ] Record CPU frame time, GPU frame time, memory and GC allocations where available.
- [ ] Compare the same route and settings after each optimization.
- [ ] Record unexpected behavior, reproduction steps, expected result and actual result.

## Result log

For each run, record:

| Field | Value |
|---|---|
| Date / Unity version | |
| Platform / device | |
| Scene and route | |
| Input device | |
| Settings asset values | |
| Expected behavior | |
| Actual behavior | |
| Console errors / warnings | |
| Profiler observations | |
| Follow-up decision | |
