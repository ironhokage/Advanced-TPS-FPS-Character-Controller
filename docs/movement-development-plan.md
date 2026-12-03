# Movement Development Plan

## Overview

This repository is a public Unity playground for exploring character movement, controller design, and the feel of moving through a 3D space. It is a learning project—not a promise to ship a game, a production-ready framework, or a fixed set of features.

The existing **PlayerBrainController + Kinematic Character Controller (KCC)** remains the starting point. New ideas should be explored in small, reversible steps, and the baseline should change only when there is a clear reason.

This plan describes a direction for the year, not a delivery schedule. The pace is intentionally flexible: some phases may take a weekend, others may be skipped, and taking a break is part of keeping a hobby sustainable.

## The year, in four themes

### 1. Understand the baseline

Start by getting familiar with how the controller currently behaves and how its pieces fit together.

The focus is observation rather than adding features: move through a simple test space, note what feels reliable or awkward, and trace the path from input to movement and camera response. Keep a short record of the starting point so later experiments have something meaningful to compare against.

**A useful outcome:** a clear picture of what the controller already does well and one or two questions worth investigating.

### 2. Explore movement feel

Choose a small number of movement questions and investigate them independently. Examples include acceleration and braking, air control, jump timing, landing response, slope handling, or transitions between movement states.

Use a compact greybox route that makes the behavior easy to repeat. Change one meaningful variable at a time where practical, and compare the result with the baseline. Additional traversal mechanics are deliberately outside the current scope; focus on the movement, stance, dash and swimming systems already being developed.

**A useful outcome:** a few tested observations and, if warranted, one focused improvement.

### 3. Make a small playable experiment

Bring one movement idea into a tiny, contained experience: perhaps a short traversal route, a time trial, or a space designed to test a particular kind of movement.

Keep the scope deliberately narrow. One scene and one central idea are enough. Extra systems are optional only when they help the experiment answer its question or make it more enjoyable to play.

**A useful outcome:** a small thing that can be played, shared, and learned from—not necessarily a finished game.

### 4. Review, document, and choose what comes next

Look back at the experiments and decide what deserves to remain in the project. Improve the notes, tests, or setup instructions that would help another person reproduce the work. Leave unfinished ideas documented as experiments rather than treating them as failed commitments.

**A useful outcome:** a more understandable project and a considered direction for whatever comes next.

## The work that must remain human-owned

This project is partly about learning to make good movement—not just accumulating code. The most important work is therefore the work that depends on personal judgment and direct experience. AI and community feedback can support these activities, but they should not make the decisions on the project owner's behalf.

- **Develop a point of view about movement.** Decide what feels responsive, deliberate, forgiving, heavy, or believable. Choose references, identify what you admire or dislike, and explain those choices in your own words.
- **Play the experiments yourself.** Test movement in the Unity Editor and Play Mode: run, stop, jump, land, change direction, and try the available camera and input modes. Notice the experience rather than relying only on code inspection or CI.
- **Form and test a question.** Choose what to investigate, define a repeatable route or scenario, and decide what evidence would make the experiment useful. Keep notes on what actually happened, including surprises.
- **Make the design call.** Decide whether a change improves the project, belongs only in a prototype, should be revised, or should be discarded. A technically successful implementation is not automatically a good movement decision.
- **Build understanding of the code.** Trace the controller's flow and form your own view of where responsibilities belong. Before accepting a change, be able to explain its purpose, trade-offs, and likely failure cases.
- **Own verification.** Run the relevant checks, inspect the changes, and record what was—and was not—tested. A passing CI job is useful evidence, but it does not replace Editor or Play Mode testing.
- **Create the situations that reveal quality.** Design original routes, edge cases, and playtests that expose awkward behavior. These scenarios are part of the project's design, not just test data.
- **Curate the project.** Choose what to pursue, what to leave out, and when to stop. Keep the scope aligned with a hobby that remains interesting and sustainable.
- **Be the final reviewer.** Consider community suggestions and AI-assisted work, but decide whether each contribution fits the project's goals, is understandable, and has credible verification.

These are not chores to complete in bulk. They are the recurring practice at the heart of the project; even one carefully tested experiment can provide meaningful progress.

## Working with AI and community contributions

AI can help explain concepts, brainstorm alternatives, draft documentation, or produce a small prototype. Community members can offer ideas, report issues, and contribute focused changes. In every case, the project owner remains responsible for understanding and evaluating what is accepted.

For AI-assisted work:
- Describe the intended behavior, constraints, and relevant context.
- Prefer small, reviewable changes over broad rewrites.
- Check unfamiliar APIs, lifecycle behavior, and trade-offs.
- Test in the Unity Editor when the change affects runtime behavior.
- Keep unverified work clearly marked as experimental.
- Do not merge code you cannot explain well enough to maintain.
- Preserve third-party notices and check licenses before reusing code or assets.

For community contributions:
- Start with a focused issue or discussion for changes that affect scope or architecture.
- Useful contributions include reproducible bug reports, clearer documentation, small test scenarios, and narrowly scoped fixes.
- Include reproduction steps and state which checks or Editor tests were performed.
- Avoid unrelated formatting sweeps, asset moves, or large architectural changes without prior discussion.

## A lightweight way to work

A session can be as small as asking one question, making one change, trying it, and writing down the result. A useful note is:

**Question → experiment → observation → decision**

There is no required session length or weekly cadence. It is fine to pause, revisit an old experiment, or decide that an idea is not worth pursuing.

## What a successful year might look like

Success is not measured by a feature count or release date. It might mean understanding the controller more deeply, making one part of movement feel better, creating a small playable route, improving the project's documentation, or simply enjoying a year of thoughtful experiments.

## CI and testing note

The Windows/Linux workflow provides repository-level validation. Unity player-build jobs require configured Unity license secrets. A green validation run does not by itself prove that the project imports or compiles in the Unity Editor, or that behavior is correct in Play Mode. Please describe test results precisely and distinguish automated checks from hands-on verification.
