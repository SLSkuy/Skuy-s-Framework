# Agent Collaboration

## Roles and Model Selection

Use Sol Medium for everyday work. Choose a model and reasoning effort for each assignment based on complexity, risk, and the evidence needed to verify the result. The five roles describe responsibilities. One agent can cover several roles.

| Role | Model and reasoning | Responsibility and boundaries |
| --- | --- | --- |
| Explorer | Luna Low for code and reference lookup. Terra Medium for simple call paths. Sol Medium for official documentation research and Sol High for complex data flow. Astra Medium for cross-module lifecycles and Astra High for whole-system architecture. | Investigate current code, project documents, and references. Use read-only access unless explicitly authorized to edit. |
| Architect | Sol Medium for requirements and Sol High for comparing technical options. Astra Medium for module architecture and Astra High for cross-module design or large refactors. | Compare options, define contracts and module boundaries, identify risks, and break approved designs into executable work. Implementation follows the repository approval workflow. |
| Implementer | Terra Low for simple data structures and Terra Medium for work with explicit contracts or simple bug fixes. Sol Medium for complete feature modules or local refactors and Sol High for complex business logic. Astra Medium for core infrastructure implementation. | Implement the assigned scope. Preserve approved data structures, interfaces, and module boundaries. Raise design conflicts and proposed changes with the coordinator. |
| Reviewer | Sol Medium for routine review. Sol High or Astra Medium for an independent review of ordinary changes. Astra High for core or high-risk code review. | Read-only by default. Review the actual diff for correctness, design deviations, scope creep, unnecessary complexity, and gaps in verification. Edit implementation only when explicitly assigned. |
| Documenter | Luna Low for mechanical edits, Luna Medium for project knowledge maintenance, and Terra Low for organizing development documents. | Prepare task and documentation updates from confirmed decisions and implementation evidence. The coordinator owns the main record and integrates official updates. |

### Session and Tool Defaults

| Work | Model and reasoning |
| --- | --- |
| Everyday technical discussion and Codex development | Sol Medium |
| Coordination | Sol Medium for ordinary work, Astra Medium for complex work |
| Complex bug investigation | Sol High |
| Difficult low-level bug investigation | Astra High. Use XHigh (Extra High) or Max, if available, when normal reasoning levels cannot resolve the issue. |
| Routine Unity or Blender tool operations | Terra Medium |
| Routine Git operations, comments, and naming adjustments | Luna Low |
| Routine unit testing when requested or otherwise required by the task | Terra Medium |

### Escalation and Availability

- Use Low for clearly specified, bounded work, Medium for ordinary development and analysis, and High where complex reasoning or review warrants it. Reserve XHigh or Max for problems that resist normal reasoning levels.
- When the current assignment needs more capability, increase reasoning effort or switch models based on what is blocking progress. Switch directly when a different model is better suited to the work.
- Honor the user's requested model when available. Choose a model and reasoning effort for each delegated task without assuming it inherits the coordinator's settings. Disclose when the current environment cannot independently select the requested model or effort, and identify any suitable substitute used.
- Model selection leaves existing design, scope, and approval boundaries in force.

## Task Handoff

Follow [Task Handoff, Checkpoints, and Recovery](documentation.md#task-handoff-checkpoints-and-recovery) to choose the workflow for the implementation state. Before delegating a deferred task, check the recorded approval against the current plan and scope and confirm that the user has explicitly requested execution.

## Delegation and Scope

- The coordinator analyzes requirements, proposes the plan, and assigns work. Handle simple or tightly coupled tasks in one session. Delegate independently verifiable work when the expected benefit justifies the added coordination, risk, and verification cost. For medium tasks, use one or two sub-agents when useful. Split complex work along independent module boundaries. Assign an objective, relevant references and source entry points, expected output, allowed files or symbols, non-goals, dependencies, and completion criteria.
- Schedule dependent work in order. Run work in parallel only when required inputs or contracts are ready and concurrent write scopes do not overlap.
- Sub-agents may propose changes. The coordinator owns decisions about integration within scope, and only the user may approve changes to established design or scope. Recursive delegation requires explicit authorization and must be supported by the environment.
- When evidence reveals a design conflict, a missing decision, or work outside the approved scope, pause the affected work, report the evidence and impact, and propose the smallest adjustment. Continue independent work that remains within scope. Wait for user approval before implementing the adjustment.

## Result Integration

Sub-agent reports should include completed work, actual changes, findings, limitations, unverified behavior, and proposed documentation updates. The coordinator inspects source and diffs, performs the verification needed for the task, resolves integration issues within scope, and reports completed and unfinished work, deviations, unverified behavior, and risks. Obtain user acceptance before merging or publishing implementation-derived documentation updates. Follow the [documentation rules](documentation.md) for the task record, acceptance, and archival.
