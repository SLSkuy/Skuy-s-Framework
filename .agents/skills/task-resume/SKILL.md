---
name: task-resume
description: Recover an active ArkNoNights task from its handoff record or implementation checkpoint and check it against the current repository before continuing.
---

# Task Resume

Follow the [documentation rules](../../rules/documentation.md) and [collaboration rules](../../rules/agent-collaboration.md).

1. Find and read the active task record first, including its approval information. Read 当前进度 for a checkpoint if work has started. A deferred handoff can be read directly from the plan. If the only matching record is Completed or Cancelled, report its status and use it as historical context. Any new execution follows [task-start](../task-start/SKILL.md). If several active records fit and the choice affects the work, ask which one to resume.
2. Read the applicable Design and ADR from 参考文档. Verify that 审批记录 covers the current 已确认方案 and 修改范围. If the approval cannot be verified or the approved sources disagree, record the discrepancy and leave affected work pending.
3. Compare the task record and any checkpoint with current code and relevant Git changes. Preserve workspace edits and correct stale progress where the evidence is clear.
4. Report the recovered state and next action. Continue within the approved scope. For a deferred handoff, start only after an explicit request to execute and record that request separately in 审批记录. If the approach or scope needs to change, seek approval for the revision before editing affected code.
