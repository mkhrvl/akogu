---
name: kiss
description: Look for simplification opportunities.
argument-hint: "Section of the code or project to look for simplification opportunities."
disable-model-invocation: true
---

Do a pass through the section of the code or project mentioned and look for simplification opportunities. Simpler means a reader has less to hold in their head. Fewer lines usually follow, but they are not the goal.

If no section is given, use the current uncommitted changes.

## 1. Find

Two finders search the section independently: you, and one from the other model family with fresh context and read-only access (Codex when you are Claude, Claude Opus when you are Codex). Start the other finder first. Give it only the section, the definition of simpler above, and this list:

- Overdefensive validation that is already asserted ahead of time or results in acceptable errors downstream.
- Overly generalized functions and small one-time-use helpers.
- Layers that only rename a value or pass it along.
- Tests that are redundant or not valuable enough.

Each finder returns every opportunity with its location, what to remove, and why it is safe. When other code takes its place, include the code before and after, and what is given up, such as a compile-time check or a meaningful name.

Finish your own list before reading the other finder's. If the other finder is unavailable, say so in the report and continue alone.

## 2. Merge

Combine the lists, joining duplicates, and mark each opportunity with who found it: Claude, Codex or both. If both lists are empty, say so and stop.

## 3. Disprove

Each opportunity is challenged by the model that did not find it. Send yours to the other finder, and take its opportunities and the shared ones yourself. Without another finder, challenge them all yourself. Keep only those that survive:

- **Required:** search the ADRs, conventions and architecture tests for a rule that needs the code, and sibling modules for the same pattern. Keep a shared pattern unless the opportunity covers every use of it.
- **Behaviour:** run a small check for any claim about what a library does. Cite the line for any claim about this code.
- **Tests:** for each assertion removed, name the remaining test that would fail instead, or say the coverage is lost.
- **Easier to read:** for each reshape, judge whether the new code leaves less to hold than the code it replaces.

Check the other finder's objections against the code yourself, then amend, drop or keep the item.

## 4. Report

Sort the survivors into two groups:

- **Deletions:** code goes and nothing replaces it.
- **Reshapes:** other code takes its place. Show the code before and after, and what is given up.

Give each item its location, what to remove, why it is safe, and who found it. Where you and the other finder still disagree, give both positions and your recommendation.

Then list every dropped opportunity in one line: who found it and what disproved it.

Wait for my go-ahead before editing.
