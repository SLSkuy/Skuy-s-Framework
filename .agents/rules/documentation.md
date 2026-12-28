# Documentation Management

## Purpose

Maintain a concise, reliable, and version-controlled project knowledge base that supports development, task continuity, and collaboration across agents and sessions.

Documentation maintenance follows development events. Ordinary code edits and commits require documentation updates only when project knowledge, task state, or approved design changes.

Keep only lasting repository-wide rules in `AGENTS.md`. Before adding a rule, check for overlap and merge it into the relevant section when possible. Keep progress updates, debugging notes, and tentative conclusions in the relevant task or feature document.

## Documentation Structure

- `AGENTS.md`: repository-wide instructions and entry points.
- `.agents/rules/`: persistent development and documentation rules.
- `.agents/skills/`: reusable operational workflows.
- `Docs/README.md`: project documentation index.
- `Docs/Templates/`: source templates for new project documents.
- `Docs/Architecture/`: current system architecture and module relationships.
- `Docs/Design/`: approved module designs and implementation constraints.
- `Docs/Decisions/`: significant architectural decision records (ADRs).
- `Docs/Tasks/Active/`: ongoing task plans and development checkpoints.
- `Docs/Tasks/Completed/`: accepted and archived task records.
- `Docs/Tasks/Cancelled/`: cancelled and archived task records.
- `Docs/Knowledge/`: reusable technical knowledge and verified findings.

Create directories and documents only when needed. Reuse existing documentation instead of creating duplicate knowledge sources.

## Document Templates

When creating a module design, task record, ADR, or technical knowledge document, start from the matching template listed in the [documentation index](../../Docs/README.md#新文档的位置). Create the new document in its designated directory and keep the template's section structure. Replace sample text with task-specific content and mark sections as pending or not applicable when appropriate. Choose the actual status for task records and ADRs.

Update existing documents in place as work progresses. Keep the task's existing document when checking progress, resuming work, or archiving it.

## Sources of Truth

- Source code describes the actual implementation.
- Approved design documents describe the intended implementation.
- Accepted ADRs record approved technical decisions.
- Active task documents describe current development scope and progress.
- Knowledge documents contain reusable findings with appropriate evidence and applicability.

Report inconsistencies between code and approved designs. Do not modify design documents merely to justify implementation deviations.

Unapproved proposals, assumptions, and tentative conclusions must not be presented as established project knowledge.

## Context Retrieval

- Read the [documentation index](../../Docs/README.md) when relevant project context is unknown.
- Load only documents relevant to the current task.
- Read applicable module designs and architectural decisions before proposing implementation changes.
- Inspect current source code before relying on existing documentation.
- Do not load or summarize the entire knowledge base unnecessarily.

## Task Documentation

Create a task document for substantial features, cross-module changes, architectural refactoring, multi-agent work, or tasks expected to span multiple sessions.

Small fixes and informational requests do not require separate task documents. Reuse the same task document across iterations. Record candidate approaches and open questions as pending until the user confirms them.

Use the [task template](../../Docs/Templates/task.md) as the source for task fields and how to fill them. Match the current implementation plan and its scope to a specific approved revision and user approval record. Preserve the approved revision while a proposed change is pending. Record approval of the plan separately from permission to start a deferred task.

Update the task document when:

- The task plan is approved or revised.
- A meaningful implementation milestone is reached.
- A blocker or design conflict is discovered.
- Development is interrupted or handed over.
- The task is accepted, cancelled, or archived.

Do not record routine tool calls or every individual code edit.

## Design and Architecture

Update design and architecture documents only when their substantive content changes. Keep them current and use Git to retain earlier versions.

Obtain explicit user approval before changing established designs, architectural boundaries, public contracts, or approved implementation scope.

When the user confirms a substantive design change, create or update the applicable Design and, for a significant decision, its ADR. Do this when the design is confirmed, including at handoff if the approved change has not yet been recorded. Link the authoritative documents from the task record. For local work that does not warrant a separate Design or ADR, the approved task plan can define the intended change.

Distinguish approved designs from implemented behavior and clearly identify unimplemented portions. If the active task, Design, or ADR disagrees about the approved decision, resolve the discrepancy from user approval evidence or flag it for confirmation before proceeding with affected work. After acceptance, synchronize only implementation facts and affected documentation. A substantive design change still requires explicit approval.

Do not duplicate source code or maintain unnecessary descriptions of private implementation details.

## Architectural Decisions

Use ADRs for significant decisions involving module boundaries, architectural approaches, public contracts, technology choices, or costly-to-reverse changes.

Record the context, alternatives, decision, rationale, consequences, and status. Mark a decision as Accepted only after explicit user approval.

Do not overwrite accepted historical decisions. Create a replacement ADR and mark the previous decision as superseded when appropriate.

## Knowledge Maintenance

Record reusable findings rather than chronological development logs.

Check existing knowledge before creating new entries. Merge overlapping content and preserve relevant applicability constraints.

Distinguish verified findings from hypotheses. Include supporting evidence when available.

## Task Handoff, Checkpoints, and Recovery

- Use [task-checkpoint](../skills/task-checkpoint/SKILL.md) to save progress or prepare a full handoff before or during implementation. Update the existing task record. Record plan approval and authorization to start deferred work separately.
- Use [task-resume](../skills/task-resume/SKILL.md) to read the active task record first and its checkpoint if present. Read the relevant approved design and decisions, then compare the recorded state with current source code and Git changes before continuing. Archived tasks are a source of historical context.

## Task Completion

Before reporting completion:

- Compare actual changes with the approved scope and acceptance criteria.
- Report deviations, unfinished work, and unverified behavior.
- Identify affected documentation.

After explicit user acceptance:

- Synchronize affected architecture, design, decision, and knowledge documents.
- Move the accepted task from `Docs/Tasks/Active/` to `Docs/Tasks/Completed/` and retain its verification results and open follow-ups.
- Repair affected references and update the documentation index when necessary.

When the user explicitly cancels a task, record the cancellation in the existing task document and use [task-close](../skills/task-close/SKILL.md) to move it from `Docs/Tasks/Active/` to `Docs/Tasks/Cancelled/`. Preserve the reason when known, observed changes, remaining work, and verification results. Cancellation does not authorize a rollback or acceptance of the implementation. Repair affected references as for completed tasks.

Do not introduce mandatory test creation, test execution, or coverage requirements.

Do not commit changes unless requested or otherwise authorized.

## Multi-Agent Collaboration

Follow the [collaboration rules](agent-collaboration.md) for delegation, handoff, and integration. The coordinating agent maintains the main task record and owns documentation updates and archival under this policy.

## Documentation Review

Review relevant documentation when a module or the project reaches a development milestone, or when inconsistencies are discovered.

Remove redundant content, repair invalid references, and identify outdated information.

Do not perform repository-wide documentation rewrites without explicit user approval.

Keep documentation concise, factual, and focused on information that cannot be easily recovered from source code or Git history.
