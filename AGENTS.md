# Repository Guidelines

## Communication

- Use concise, everyday Chinese in conversation. Explain unfamiliar terms in a sentence and use a concrete example or analogy when the idea is hard to picture.
- Check each report against the actual work. State what changed, what you did not do or verify, and what remains unfinished. Distinguish confirmed facts from assumptions.

## Project Structure & Module Organization

This Unity framework uses URP, ECS, HybridCLR, and YooAsset. Runtime C# lives in `Assets/Scripts/`: `Core` and `Framework` provide infrastructure, `GamePlay` implements gameplay, and `Network`, `UI`, `Events`, and `Utils` contain supporting modules. Editor tools belong in `Assets/Scripts/Editor`. `Launch.cs` and `MainEntry.cs` are entry points.

Scenes live in `Assets/Scenes`, including `LaunchScene.unity` and development scenes under `Dev`. Prefabs, art, audio, shaders, and configuration have dedicated folders under `Assets`. Keep vendor code in `Assets/ThirdParty` separate from project changes. Dependencies and editor settings live in `Packages` and `ProjectSettings`.

## Local Project Knowledge Base

- When editing `Assets/Scripts/**/*.cs`, read both [C# Coding Style](.agents/rules/coding-style.md) for naming, formatting, member order, and file organization and [Project Conventions](.agents/rules/project-conventions.md) for implementation rules, module layout, lifecycle, networking, and data flow. Use IDE formatting with the repository's `.editorconfig` settings.
- When creating or changing Unity Editor UI, follow [Unity Editor Tool UI](.agents/rules/editor-tools.md).
- When adding or changing Unity assets, read [Unity Asset Metadata](.agents/rules/unity-meta.md) for the Editor-generated `.meta` workflow.

## Project Documentation

- Follow [Documentation Management](.agents/rules/documentation.md) for project knowledge retrieval, documentation updates, task continuity, and archival.

## Development Workflow

1. Research before proposing a solution. For new features, review existing solutions and community practices, especially for visual work. Study any named reference project and explain which details apply here. When troubleshooting, check the evidence and look for proven approaches before trying a fix.
2. For initial development and every subsequent iteration, present the findings, recommended approach, scope, and likely impact. When the work needs a separate plan, record it in a project document.
3. Wait for explicit user approval of the plan before editing code or starting large-scale changes. Work within the approved scope. If the approach or scope needs to change, explain why and get approval for the revised plan before proceeding.

Follow [Agent Collaboration](.agents/rules/agent-collaboration.md) when handing off work or delegating to sub-agents.

Use Unity CLI for Unity Editor operations.

Code changes do not require writing or running tests. Do not add test execution or coverage requirements to the development workflow.

## Commit & Pull Request Guidelines

Recent commits use concise Chinese descriptions of changes, without a mandatory prefix. Keep commits focused and descriptive. PRs should explain behavior changes, link relevant issues, and include screenshots for visual changes.

Commit Unity-generated `.meta` files with their assets. Exclude generated caches, local IDE files, `HybridCLRData`, and `Bundles`, following `.gitignore`.
