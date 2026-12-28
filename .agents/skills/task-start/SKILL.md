---
name: task-start
description: Research and prepare or update a task plan for substantial work in ArkNoNights. Use when starting a new module, cross-module change, refactor, or work expected to span sessions.
---

# Task Start

Follow the [development workflow](../../../AGENTS.md#development-workflow) and [documentation rules](../../rules/documentation.md).

1. Identify the requested outcome and inspect relevant code, designs, and decisions. Use the [documentation index](../../../Docs/README.md) to locate unfamiliar material. Check active tasks for a record covering the same goal.
2. When a record is needed, reuse it or create `Docs/Tasks/Active/TASK-XXXX-<name>.md` from the [task template](../../../Docs/Templates/task.md). Choose an unused ID across active, completed, and cancelled tasks. Fill the planning sections of the template. Use Draft for a new plan awaiting approval and keep any proposed revision separate from the current approved scope.
3. Present the findings and plan. After explicit approval, use 审批记录 and 已确认方案 to link the user decision to the applicable version and scope. If work is deferred, mark it Approved and indicate that execution is pending. Update the applicable Design or ADR for substantive confirmed changes according to the documentation rules. Link those documents under 参考文档.
4. Return the task path, applicable plan revision, and any pending decision. For a deferred handoff, continue with the [full handoff workflow](../task-checkpoint/SKILL.md#full-handoff) when requested.
