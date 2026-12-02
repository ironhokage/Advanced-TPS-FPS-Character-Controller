# Hobby-Year Plan: A Public Movement Playground

## Purpose
This is a small, approachable Unity character-controller and movement-experiment project for learning, playful prototyping, and community contributions—not a promise to deliver a full game or framework.

The existing **PlayerBrainController + Kinematic Character Controller (KCC)** setup is the baseline. Experiments should preserve it unless a deliberate, documented design decision says otherwise.

## A low-pressure year
These are independent ideas, not a schedule or required checklist. Pick one when you have time and curiosity. A session can be 30–90 minutes; taking a month off is completely fine.

### Movement feel experiments
- Compare acceleration, braking, air control, jump buffering, landing response, slope handling, and sprint transitions—one variable at a time.
- Make a compact greybox test route with flat ground, slopes, steps, ledges, and turns.
- Try a small traversal mechanic (such as a vault or mantle) as an isolated prototype before considering integration.
- Compare first-person and third-person behavior, including camera switching and input-device differences.

### Small playable toys
- Create one short traversal course using the existing controller.
- Add an optional time trial, checkpoints, or simple targets if they make testing more fun.
- Keep it to one scene and one core idea. A complete game, elaborate story, custom editor, or broad framework is out of scope unless the project genuinely grows in that direction.

### Learning and investigation
- Keep concise notes on velocity, acceleration, ground-plane projection, dot products, interpolation, and update order.
- Draw the flow from input through desired movement, motor, grounding/state, and camera.
- Use the Unity Profiler to investigate a specific question; record scene, route, settings, and device so results can be repeated.
- Add small tests for deterministic logic where they provide meaningful confidence.
- Record what an experiment taught you, including what did not work.

## Human-owned work: keep these decisions and experiences yours
AI can help explain, brainstorm, draft, or implement a prototype, but it cannot replace the following project work. These are deliberately **manual / human-led tasks**:

1. **Choose the feel.** Decide what “responsive,” “weighty,” “forgiving,” or “believable” means for this controller. Select references and explain what you like or dislike about them.
2. **Playtest in Unity.** Actually move, jump, land, switch cameras, and use different input devices. Judge whether the result feels good; CI and code review cannot answer that.
3. **Design the experiment.** Write the hypothesis, choose the one variable to change, define the route and success criteria, and decide whether the result is worth keeping.
4. **Make the keep/revert decision.** AI may propose options, but the project owner decides what belongs in the controller and what stays experimental.
5. **Own the architecture.** Understand the controller flow and decide whether a change belongs in the motor, input, state, camera, or experiment layer.
6. **Verify and explain changes.** Read the diff, run it, inspect warnings/errors, and be able to describe the behavior and known limitations before merging.
7. **Create original test scenarios.** Design useful edge cases and record observed behavior rather than accepting generated test plans without checking them.
8. **Set project boundaries.** Decide what not to build, when to pause, and whether an experiment is still enjoyable or useful.
9. **Review community contributions.** Check that a PR fits scope, preserves serialized Unity references, and includes evidence of testing.

These tasks are human-owned because they require taste, accountability, direct experience, and project judgment—not because AI cannot help.

## Responsible AI-assisted prototyping
AI-generated code is welcome as a learning aid or prototype, not as an unquestioned source of truth.

- State intended behavior, constraints, and relevant files before requesting code.
- Prefer small, isolated diffs over broad rewrites.
- Ask for explanations of unfamiliar APIs, lifecycle behavior, and trade-offs.
- Review every changed line and test in the Unity Editor.
- Keep unverified experiments isolated; do not present them as stable features.
- Do not merge code you cannot explain well enough to debug.
- Preserve third-party notices and check package/asset licenses before copying or redistributing code or content.
- Contributors should disclose substantial AI assistance in their PR description when it helps reviewers understand how the change was produced and verified.

AI may accelerate boilerplate and explore alternatives; the developer remains responsible for design, review, testing, and the final decision.

## Lightweight session template
- **5 minutes:** write one question and a repeatable test.
- **20–60 minutes:** make one change or prototype.
- **10–20 minutes:** test it in Unity and compare against the baseline.
- **2 minutes:** keep, revert, or park it; record the result.

A note can be as short as: *Question → change → observed result → decision.*

## Public contribution ideas
Good first contributions include:
- Clarifying setup instructions or documenting a reproducible issue.
- Adding a small test route or test checklist.
- Improving a focused validation/error message.
- Adding a narrowly scoped test for pure movement logic.
- Fixing a specific bug with reproduction steps and Editor verification.

Discuss larger changes in an issue before starting. Avoid unrelated formatting sweeps, asset moves, and architecture rewrites.

## Year-end success
Success could mean a more dependable controller, a few fun experiments, a tiny traversal scene, better movement intuition, useful tests or documentation, or simply having enjoyed making something. There is no required release date or feature count.

## CI
The Windows/Linux validation workflow is a basic repository guardrail. Unity player-build jobs require configured Unity license secrets. A green validation run does not prove that the project imports, compiles in the Unity Editor, or feels correct in Play Mode; report exactly what was tested.
