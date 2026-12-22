---
name: implement-spec
description: "Implement the result of /to-spec and /to-tickets in code."
disable-model-invocation: true
---

You have been provided a spec. This spec should have tickets associated with it, describing how to implement the spec.

The issue tracker should have been provided to you. If not, tell the user to run `/setup-matt-pocock-skills`.

The goal is the entire spec implemented on a single **integration branch**, with every ticket resolved the way the issue tracker closes work.

The tickets are not a list of steps. They are a **task graph** with blocking relationships between them. This means there is always a **frontier** of tickets which are ready to be grabbed.

Delegate all hands-on work, including debugging, to subagents, each started with a fresh context window.

Communication to and from subagents should be sparse. Communicate primarily through **context pointers**: to the spec, tickets, research notes, and previous commits. Don't duplicate information already available via pointers.

**Implementer subagents** should be run in the background where possible for maximum concurrency.

Run exploration, implementer and merger subagents on a lower-cost model at medium effort (Claude Code: `model: sonnet`, `effort: medium`). Keep the coordinator and code reviewers on the session's model. If an implementer fails its ticket's tests twice, hand the ticket to a fresh implementer on the session's model.

## Steps

1. Read the spec and tickets to understand the task graph.

2. (optional) When several tickets need the same unfamiliar context, use an **exploration subagent** to gather it - relevant codebase files or external documentation. Ensure the exploration subagent can save files - it should save its markdown notes in a directory outside the repo, accessible by all future subagents. This lets **implementer subagents** focus on implementation rather than exploration.

3. Create the integration branch and run the repo's fast checks (the ones its pre-push hook or CI build runs) on it before starting any ticket. If they fail, have a fresh **implementer subagent** fix the cause in its own commit first, so every ticket starts from a passing branch. If the issue tracker closes work through PRs, or the user asks for one, open a draft PR after the first merge in step 5 (a branch with no commits ahead of main can't open one), marked as closing the spec and tickets.

4. Use a fresh **implementer subagent** for each ticket, each in its own worktree on its own branch. Create each worktree from the integration branch with `git -C <repo> worktree add`; automatic worktree isolation can pick the wrong repo or branch. Each implementer subagent:
   - confirms its worktree is based on the integration branch before starting, and resets onto it if not;
   - calls the Skill tool with `testing` to build the ticket test-first;
   - merges the integration branch tip into its own branch before reporting done, then runs the fast checks and the integration tests its ticket affects. The full suite waits for step 8. Integration runs go through the repo's own script, in the background, so parallel tickets queue instead of overlapping

5. Once an **implementer subagent** completes, squash its work into **one commit** on the integration branch with a **merger subagent**. The commit message names the ticket, so the user can review the branch ticket by ticket. Land tickets in the order they finish, not in ticket-number order, so the remaining implementers merge and test against them.

6. If this changes the **frontier** of available tickets, kick off more **implementer subagents** to work on the new tickets. This allows for maximum concurrency.

7. Once all tickets are complete, call the Skill tool with `code-review` on the integration branch. Fix all issues raised by the code review in a single fresh **implementer subagent**, in commits separate from the ticket commits.

8. Run the repo's full verification once on the finished integration branch, without asking, following its testing guide for the command and for what must be pushed first. Fix failures in a fresh **implementer subagent** and run it again until it passes.

9. If a draft PR exists, rewrite its body (keeping the closing references), comment the code review's reports on it and mark it ready for review. Otherwise, resolve each ticket the way the issue tracker closes work, and report the integration branch.

10. Clean up all **implementer subagent** worktrees.
