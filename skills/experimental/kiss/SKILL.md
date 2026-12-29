---
name: kiss
description: Look for simplification opportunities.
argument-hint: "Section of the code or project to look for simplification opportunities."
disable-model-invocation: true
---

Now do a pass through the section of the code or project mentioned and look for any simplification opportunities (result in net less code). We want to avoid overdefensive validations that are already asserted ahead of time or result in acceptable errors downstream. We want to avoid overly generalized functions or small one-time-use helpers. We want to avoid tests that are redundant or not valuable enough. There may be none. If so, just say so.

If no section is given, use the current uncommitted changes.

Report each opportunity with its location, what to remove, and why it is safe. Wait for my go-ahead before editing.
