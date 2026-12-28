---
name: task-close
description: Review an ArkNoNights task for acceptance, archive it after explicit acceptance, or archive it after an explicit cancellation.
---

# Task Close

Follow the [documentation rules](../../rules/documentation.md).

1. Locate the task record by ID or scope. Check both archive directories if the task is already closed. Reuse the archived record and report its status if the requested outcome matches. If it does not match, report the discrepancy and leave the archive in place.
2. For acceptance, compare actual changes with approved scope and acceptance criteria. Inspect the relevant diff, staged and pertinent untracked files, or relevant commits as needed. Record observations in the verification and related sections of the [task template](../../../Docs/Templates/task.md). If acceptance is pending, report readiness and leave the task active.
3. After explicit acceptance, record the user decision under 审批记录 and set Completed. Use 文档影响 to synchronize verified implementation facts and reusable findings. Flag any design discrepancy requiring separate approval. Archive the existing task in `Docs/Tasks/Completed/`.
4. For explicit cancellation, inspect and record the current task state using the same template. Record the user's decision, known reason, any retained changes, and remaining work. Set Cancelled and archive the existing task in `Docs/Tasks/Cancelled/`. Leave workspace changes in place and preserve the distinction between approved design and incomplete implementation.
5. For either archive path, preserve the filename and check for a conflicting destination before moving the task. Repair links affected by the move, including links within the task and the [documentation index](../../../Docs/README.md) if needed. Report the outcome, archive path, and open follow-ups. For work with no task record, report the outcome and skip the archive step.
