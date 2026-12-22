# Repository Guidelines

## Project Structure & Module Organization

This Unity framework uses URP, ECS, HybridCLR, and YooAsset. Runtime C# lives in `Assets/Scripts/`: `Core` and `Framework` provide infrastructure, `GamePlay` implements gameplay, and `Network`, `UI`, `Events`, and `Utils` contain supporting modules. Editor tools belong in `Assets/Scripts/Editor`. `Launch.cs` and `MainEntry.cs` are entry points.

Scenes live in `Assets/Scenes`, including `LaunchScene.unity` and development scenes under `Dev`. Prefabs, art, audio, shaders, and configuration have dedicated folders under `Assets`. Keep vendor code in `Assets/ThirdParty` separate from project changes. Dependencies and editor settings live in `Packages` and `ProjectSettings`.

## Local Project Knowledge Base

- When editing `Assets/Scripts/**/*.cs`, read both [C# Coding Style](.agents/rules/coding-style.md) for naming, formatting, and file layout and [Project Conventions](.agents/rules/project-conventions.md) for implementation scope, execution paths, data ownership, lifecycle contracts, and network Handler responsibilities. Use IDE formatting with the repository's `.editorconfig` settings.
- When adding or changing Unity assets, read [Unity Asset Metadata](.agents/rules/unity-meta.md) for the Editor-generated `.meta` workflow.

## Project Documentation

- Save project documents in the Feishu project library at `汐涵的游戏开发部 → ArkNoNights`. Read project documents from this library unless a local document is explicitly specified.
- Under `方案设计文档` in the project library, create one child document per feature for its design and implementation.
- For minor revisions, update the current document in place. Before a major revision, copy the current document's full contents into a new child document under it to preserve the previous version. Then update the current document in place.
- Name each archived copy with the document title and the version number it preserves, for example `背包系统 v1.0`. If the document has no version number, start with `v1.0` and increment the version number for each subsequent archive.

## Feishu CLI Guidelines

- Use the bot identity (`--as bot`) when accessing, managing, or deleting documents in the Feishu knowledge base.

## Development Workflow

Use Unity CLI for Unity Editor operations. Ordinary C# edits follow the C# Coding Style and Project Conventions linked above.

Code changes do not require writing or running tests. Do not add test execution or coverage requirements to the development workflow.

## Commit & Pull Request Guidelines

Recent commits use concise Chinese descriptions of changes, without a mandatory prefix. Keep commits focused and descriptive. PRs should explain behavior changes, link relevant issues, and include screenshots for visual changes.

Commit Unity-generated `.meta` files with their assets. Exclude generated caches, local IDE files, `HybridCLRData`, and `Bundles`, following `.gitignore`.
