# A Low-Pressure Hobby Year

## Priority rule

**Lucent is the main project.** This Unity controller is a hobby playground for curiosity, movement feel, and occasional fun—not a competing roadmap. If Lucent has a milestone, school is busy, or the Unity project stops being enjoyable, pause it without guilt.

Aim for one optional session every few weeks, usually **30–90 minutes**. There is no requirement to work on it every week or to finish every idea.

## What to do over the next year

Pick only the ideas that sound fun. This is a menu, not a checklist.

### Tiny movement experiments
- Tune one thing at a time: acceleration, deceleration, air steering, jump buffering, landing response, slope handling, sprint transitions, or camera damping.
- Make a small test route with a ramp, steps, a gap, and a few turns; use it to compare changes.
- Try a different movement feel for one session, then keep it, revert it, or leave it as an experiment.
- Add a small interaction only if it naturally fits the controller (for example, a simple mantle/vault prototype); keep it separate until it proves fun and reliable.

### Camera and feel
- Explore first-person/third-person transitions, FOV response, camera lag, landing feedback, and head/camera motion.
- Make a short “feel reference” note from a game or clip: what the motion communicates, not how to copy its implementation.
- Compare keyboard and gamepad response and note any differences.

### Playable little toys
- Build a tiny greybox course or movement challenge using the existing controller.
- Make a short first-person traversal scene with a clear start, route, and finish.
- Add simple targets, checkpoints, or a timer only if they make testing more enjoyable.
- Keep scope to one scene and one core idea. No need for a full game, story, inventory, or elaborate art pipeline.

### Learning tasks that transfer to Lucent
- Keep a one-page movement/math notebook: velocity, acceleration, ground-plane projection, dot products, interpolation, and update order.
- Draw the data flow from input to desired motion, motor movement, grounding/state update, and camera.
- Capture a repeatable performance baseline and use the Unity Profiler to investigate one specific question.
- Write tiny tests for deterministic logic when useful; record what the test proves and what it does not.
- After an experiment, write 3–5 lines: what changed, what you observed, and whether the idea transfers to Lucent. Transfer the concept, not necessarily Unity code.

## AI / “vibe coding” rules

It is fine to use AI heavily for this hobby project, especially for prototypes and boilerplate. Keep it a learning sandbox rather than blindly accepting generated code:

1. Describe the behavior and constraints before asking for code.
2. Ask for a small, isolated change—not a broad rewrite.
3. Read the diff and ask for explanations of unfamiliar parts.
4. Run it in the Unity Editor and test the behavior yourself; CI alone does not prove gameplay feels right.
5. Keep experiments in a separate folder/branch until tested.
6. If you cannot explain or debug a change, treat it as a prototype: simplify it, ask questions, or revert it.
7. Do not spend hours polishing AI-generated code just to make the hobby project look professional.

**Suggested division:** use AI as a fast prototyping partner in Unity; for Lucent, write the implementation yourself and use AI for discussion, review, test ideas, and design-document feedback. That preserves Lucent as the place where you deliberately build your own engineering ability.

## Lightweight session template

- **5 min:** choose one question.
- **20–60 min:** make one experiment.
- **10–20 min:** playtest, compare, and record observations.
- **2 min:** keep, revert, or park it.

A useful note can be as short as: *Question → change → observed result → next decision.*

## Year-end success

Success is not “finished a game.” It could be:
- a controller that feels better,
- a few fun movement experiments,
- one tiny traversal scene,
- better intuition about movement and camera systems,
- useful notes or profiling habits for Lucent,
- or simply having enjoyed making something without pressure.

## CI note

The repository's existing Windows/Linux CI validation is a useful basic guardrail. Unity player-build jobs require configured Unity license secrets, and passing CI does **not** replace opening the project, entering Play Mode, and checking movement manually. Keep the existing CI workflow; do not add more automation unless it answers a real recurring need.
