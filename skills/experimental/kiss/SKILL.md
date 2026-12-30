---
name: kiss
description: Look for simplification opportunities.
argument-hint: "Section of the code or project to look for simplification opportunities."
disable-model-invocation: true
---

Do a pass through the section of the code or project mentioned and look for simplification opportunities. Simpler means a reader has less to hold in their head. Fewer lines usually follow, but they are not the goal.

If no section is given, use the current uncommitted changes.

## 1. Find

Look for:

- Overdefensive validation that is already asserted ahead of time or results in acceptable errors downstream.
- Overly generalized functions and small one-time-use helpers.
- Layers that only rename a value or pass it along.
- Tests that are redundant or not valuable enough.

There may be none. If so, just say so and stop.

## 2. Disprove

Try to disprove each opportunity, and keep only those that survive:

- **Required:** search the ADRs, conventions and architecture tests for a rule that needs the code, and sibling modules for the same pattern. Keep a shared pattern unless the opportunity covers every use of it.
- **Behaviour:** run a small check for any claim about what a library does. Cite the line for any claim about this code.
- **Tests:** for each assertion removed, name the remaining test that would fail instead, or say the coverage is lost.

Sort the survivors into two groups:

- **Deletions:** code goes and nothing replaces it.
- **Reshapes:** other code takes its place. Write the code before and after, and name what is given up, such as a compile-time check or a meaningful name.

## 3. Cross-review

Have one reviewer from the other model family challenge the list, read-only and with fresh context: Codex when you are Claude, Claude Opus when you are Codex. If that reviewer is unavailable, say so in the report and continue without it.

Give the reviewer the section, the definition of simpler above, and every opportunity with its evidence, code before and after, and what is given up. Ask it to:

- Answer agree, amend or disagree for each opportunity, with evidence, after its own attempt at the checks in step 2.
- Judge whether each reshape is easier to read than the code it replaces.
- Name opportunities you missed.

Check each objection and new opportunity against the code yourself, then amend, drop or keep the item.

## 4. Report

List the deletions, then the reshapes with their code before and after and what is given up. Give each item its location, what to remove, and why it is safe. Where you and the reviewer still disagree, give both positions and your recommendation.

Wait for my go-ahead before editing.
