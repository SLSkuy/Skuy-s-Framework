---
name: task-checkpoint
description: Save ArkNoNights task progress or prepare a full handoff to another session, model, or agent before or during implementation.
---

# Task Checkpoint

Follow the [documentation rules](../../rules/documentation.md) and use the [task template](../../../Docs/Templates/task.md). Keep the checkpoint and handoff in the same task record.

1. Locate the active record and update it in place. If work will span sessions and has no record, use the record creation guidance in [task-start](../task-start/SKILL.md). Preserve the actual approval state.
2. Check Git status and relevant diffs, including staged changes and pertinent untracked files. Inspect relevant source where needed to verify what changed. Attribute changes based on available evidence.
3. Record completed and remaining work in 当前进度 and put actual changes, blockers, verification, and the next action in their corresponding sections. If implementation has not started, record that state. Keep pending design choices separate from approved work.
4. For an ordinary checkpoint, check the record against the workspace and report the task path, current status, and next action. When the user requests a handoff, also complete the steps below.

## Full Handoff

1. Match the plan revision and scope to user approval in 审批记录. Keep an unapproved new plan in Draft. Preserve a previously approved revision while recording pending changes under 阻塞与待确认事项.
2. Verify that the applicable approved Design or ADR is current and linked under 参考文档. Capture implementation contracts, allowed scope, subtask inputs and outputs, dependencies, and completion criteria in the existing plan sections. Record the first action and any prerequisites under 下一步操作.
3. For an approved task that has yet to start, record Approved and mark execution as deferred under 审批记录. For work underway, preserve its actual status and remaining work. Preparing a handoff updates documentation only. Follow the [collaboration rules](../../rules/agent-collaboration.md) when recommending an execution configuration.
4. Report the task path, applicable revision, status, blockers, and next action. Give the user a ready-to-use [task-resume](../task-resume/SKILL.md) instruction for the receiving session. If approval is pending, make the instruction request a draft review and approval first. For approved deferred work, the user can send an explicit start request when ready, for example `使用 $task-resume 读取 Docs/Tasks/Active/TASK-XXXX-名称.md，核对当前代码后按已确认方案开始执行。`
