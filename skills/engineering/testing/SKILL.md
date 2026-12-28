---
name: testing
description: Use when adding, changing, debugging, reviewing, or running tests, working test-first (TDD), or establishing or updating a repository's testing conventions.
---

# Testing

Repository testing guidance and existing tests take precedence over this skill.

## What to run

- Unit and architecture tests: the whole project, every time.
- Integration tests: only the affected classes.
- E2E: only when requested, required by the repository, or when no narrower test can prove the behavior.

When a test fails, classify it first: implementation bug, missed dependency, stale test, environment, or existing breakage. Broaden expensive runs only when the failure reveals another affected area. Full regression runs belong to CI unless the repository says otherwise.

## What to write

- Put each behavior at the cheapest level that reliably catches its failure. Repeat it at a higher level only when that boundary adds a new way to fail.
- Check results through the interface callers use. Query storage directly only when persistence is what you are testing.
- Take expected values from requirements or worked examples, never by repeating the production calculation.
- Replace external or nondeterministic dependencies, not internal collaborators.

## Test-first

Use TDD when a failing test defines the contract or reproduces a bug, not for every change. Work one behavior at a time, and confirm each test fails for the intended reason.

## Testing guide

Update the repository's existing testing guide rather than adding another, and only when conventions are missing, outdated, or changed by this task.

## Done when

The changed behavior is validated or its gap is documented, and required tests and static checks pass. Report what was tested, skipped, or left uncovered.
