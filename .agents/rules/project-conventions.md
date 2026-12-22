# Project Conventions

Apply these rules to implementation and review under Assets/Scripts. Use [C# Coding Style](coding-style.md) for formatting, naming, and file layout.

## Preserve Existing Execution Paths

When a request says to build on the existing logic, treat the existing execution path as a constraint. Before editing, trace the normal entry point through the downstream condition checks to the operation that changes state. Identify the current owner of the data, the order of decisions and calls, and the existing success and failure branches.

- Place new checks and state updates at those existing points. If only an operation's input or a success-side update changes, keep its existing call at the same call site. Put the success-side update in the branch that already confirms success.
- Keep state with the feature that owns it. Keep shared contexts, interpreters, and base classes at their current interfaces when the feature can meet the request locally. Before changing a shared interface, identify the concrete requirement that needs the change and the other callers it affects.
- Trace new data to every condition that must see it. Verify that downstream checks receive the intended data as well as the entry point. Restore temporary inputs before control returns to unrelated consumers.
- Reuse the existing operation and its result. Introduce a wrapper, overload, or dispatcher only when it provides a responsibility the existing flow cannot express clearly at its current call sites. Normal failure can justify a TryXxx name for an operation that needs to exist. It does not justify creating a forwarding method around an existing Boolean result.

Before finishing, review the diff against the original path. For each new helper, shared field, or interface change, identify the requirement or invariant it serves. Remove additions that only relay a call, move an existing success branch, or store temporary state outside its owner. Confirm that unchanged decisions still run in their original order and trace the new data through the final consumer.

**Keep changes clean, simple and focused.** Make the smallest complete change that satisfies the task. Reuse existing code where it fits, and avoid unnecessary helpers, unrelated refactors, and formatting churn.

## Entity Module Layout

Under `Assets/Scripts/GamePlay/BattleSystem/EntitySystem/Entity/`, place new modules and derived implementations in `Modules/<Module>/` by default. Keep base classes, interfaces, player and enemy modules, configs, helpers, states and state machines there. Keep behaviour graph nodes in `Modules/Combat/Behaviour/Node/`.

Reserve `Implementations/` for these four categories only. Paths below are relative to that folder.

- **Skill effects** — Keep effects and executors together in `Ability/SkillEffect/<Category>/`. Group each attack effect and executor in a subfolder such as `Attack/HitBoxEffect/`.
- **Ability cast conditions** — Use sibling `Conditions/` and `Interpreters/` folders under `Ability/CastCondition/`.
- **Derived behaviour tree nodes** — Place conditions and tasks in `ConditionNode/` and `TaskNode/` under `Combat/BehaviourTreeNode/`.
- **Behaviour graph transition conditions** — Use sibling `Conditions/` and `Interpreters/` folders under `Combat/BehaviourGraph/Transition/`.

### Entity Type Names and Namespaces

- Use `GamePlay.BattleSystem.Abilities` for skill effects, executors, cast conditions and their interpreters. Use `GamePlay.BattleSystem.GraphTransitions` for behaviour graph transition conditions and their interpreters. Reserve `BehaviourGraph` and `BehaviourGraphTransition` for the existing classes.
- Shorten only concrete skill effect and executor names to `<Name>Effect` and `<Name>Executor`, for example `AnimationEffect : SkillEffect` and `AnimationExecutor : BaseSkillEffectExecutor`. Keep `SkillEffect`, `BaseSkillEffectExecutor` and `ISkillEffectExecutor` unchanged. Retain `SkillEffect` in related names such as `SkillEffectEndPolicy`, `SkillEffectEvent`, `SkillEffectEventType`, `SkillEffectTimelineClip` and `SkillEffectTimelineTrack`.
- In both namespaces, derive concrete `<Name>Condition` classes from the local `ConditionBase`. Name concrete interpreters `<Name>Interpreter`. Use `ICastInterpreter` for ability casts and `ITransitionInterpreter` for graph transitions. Both namespaces can define `StateCondition`. Use qualified names or aliases when a file needs both types.

## Skill Tick Intervals

* Skill effect windows and action interrupt windows use nonempty half-open `IntervalUInt` ranges `[Start, End)`. Include the start tick and exclude the end tick. Set `SetBounds(true, false)` when creating or rewriting these ranges. Instant effects trigger once at `Start`.
* Use `Contains` for tick or range membership, `Intersects` for overlap, `IsEmpty` for emptiness, and `Length` for duration. Read endpoints directly for event scheduling, offsets, ordering, and display.

## Framework Hooks and Regions

* **Framework hooks:** only `_Init()` and `_Destroy()`; do not add other public underscore APIs.
* New code may use only `#region 属性`, `#region 事件`, `#region 生命周期`, `#region 子系统生命周期`, `#region 客户端消息处理`, `#region 服务端消息处理`, `#region DEBUG`. Handler files may also use `#region 消息绑定`, `#region 发送消息`, `#region 接收消息`. Generated UI screen scripts may also use `#region UI回调` for their control callbacks.
* Place Gizmos-only fields, recording helpers, and drawing callbacks at the end of the class inside `#region DEBUG`. Keep editor-only members guarded by `#if UNITY_EDITOR` and record queries at their original call sites.

### Handler Naming and Layout

* **Network handlers:** `Handler` suffix. One transport side: `{Feature}Handler`. Both sides: `{Feature}ClientHandler` / `{Feature}ServerHandler`. File lives in `{Feature}/Handler/`; namespace stays with the feature.
* **Network names:** keep `NetworkObjectIdentity`, `CharacterPresentationAdapter`, `NetClient`, `NetServer`.
* **Network message callbacks:** `Handle` prefix (`HandlePlayerLeaveNotify`, `HandleSpawnNotify`). Put private Handler adapters in `#region 接收消息`. Put feature entry points in `#region 客户端消息处理` when the client receives the message and `#region 服务端消息处理` when the server receives it. C# event subscribers use the `On` prefix.

In feature classes, place these sections after the lifecycle methods in this order.

1. Client Handler-facing API last — `#region 客户端消息处理` (`HandleXxx` that `*ClientHandler` calls: client received the host's message)
2. Server Handler-facing API after that — `#region 服务端消息处理` (`HandleXxx` that `*ServerHandler` calls: host received a client's message)

Handler classes only, in this order:

1. Feature reference and `NetClient` / `NetServer` fields
2. Constructor
3. Bind / Unbind — `#region 消息绑定`
4. Public Send / Broadcast — `#region 发送消息`
5. Private Handle — `#region 接收消息`

Reference: `RoomClientHandler.cs`, `RoomServerHandler.cs`, `ProcedureHandler.cs`. Preserve legacy feature regions in `EntityCharacter.cs`; do not copy them into new files.

## Network Handler

A feature that sends or receives gameplay network messages owns a dedicated Handler class. The Handler owns gameplay message binding and transport calls, with the room player adapter described below. The feature owns business state and exposes `HandleXxx` methods the Handler calls. Those methods sit last in the feature file, split by who received the message:

- `#region 客户端消息处理` — the local client applied a message the host sent
- `#region 服务端消息处理` — the host applied a message a client sent

Omit the region that this type has no `HandleXxx` for. Do not keep a combined `#region 网络消息处理`.

`NetClient` and `NetServer` keep transport-only handlers (ping, pong, heartbeat, debug chat). Gameplay modules do not.

### Split

| Side | Owns | Does not own |
| --- | --- | --- |
| Feature | Admit, roster, join completion, dissolve, simulation | `RegisterHandler`, `SendReliable`, `BroadcastReliable`, payload construction for the wire |
| Handler | Bind / Unbind, `SendXxx` / `BroadcastXxx`, private `HandleXxx` that call the feature | Business rules, long-lived gameplay state |

The feature sends by calling Handler `Send` methods. Incoming messages hit Handler `Handle` methods, which call the feature's business API.

```csharp
// ❌ BAD — feature binds and sends

_client.RegisterHandler<Game_Leave_Notify>(NetEvent.GAME_LEAVE_NOTIFY, HandleGameLeaveNotify);

public void LeaveMatch()
{
    _client.SendReliable(NetEvent.GAME_LEAVE_REQUEST, new Game_Leave_Request());
}

private void HandleGameLeaveNotify(Game_Leave_Notify message)
{
    Dissolve();
}
```

```csharp
// ✅ GOOD — Handler adapts the wire; feature is called

public void SendGameLeaveRequest()
{
    _client.SendReliable(NetEvent.GAME_LEAVE_REQUEST, new Game_Leave_Request());
}

private void HandleGameLeaveNotify(Game_Leave_Notify message)
{
    _room.HandleGameLeaveNotify(message);
}
```

```csharp
// ✅ GOOD — feature only calls Send

_clientHandler.SendGameLeaveRequest();
```

### Bind

`Bind` registers; `Unbind` unregisters the same set and clears the transport reference. The feature calls them at the matching lifetime (start listen / stop host, complete join / stop client). Each Handler registers and unregisters its own concrete messages through these methods. Keep binding separate from Send.

**Room player adapter exception.** `RoomManager.RegisterPlayerHandler` and `RoomManager.UnregisterPlayerHandler` bridge server transport callbacks to player-scoped callbacks. The adapter maps a connection ID to the UUID of a player who has joined the room before forwarding the message. Each Handler still chooses and registers its own message types and callbacks through this adapter in `Bind`, and unregisters them in `Unbind`.

### Handle

Handler `HandleXxx` methods are private adapters. They call the feature's matching `HandleXxx`, then may Send/Broadcast from the result. They do not become a second copy of the feature.

Feature `HandleXxx` methods are the business API for that message. Put them last in the feature type: client-received methods in `#region 客户端消息处理`, host-received methods in `#region 服务端消息处理`. Do not bind or send from those regions.

C# events (`SessionEnded`, `TickPlayerInput`, transport `OnConnected`, …) use `OnXxx` subscribers, not `HandleXxx`.

## Data Flow, Not Defensive Code

Trace **producer → owner/store → consumer** before writing code.

Prefer explicit data flow and established lifecycle contracts over defensive recovery. Assume required dependencies, state, and data are valid when the surrounding architecture guarantees that they have already been established.

Do not add defensive branches merely because a value **could theoretically** be missing, invalid, or uninitialized.

When a required invariant is broken, do not silently recover, skip work, substitute a default, or redirect control flow just to keep execution going. Fix the producer, owner, initialization order, registration, or lifecycle contract instead.

### Forbidden

Do not introduce helpers or branches whose purpose is to hide a broken invariant.

* `EnsureXxx`
* `GuardXxx`
* `XxxIfNeeded`
* `GetOrCreateXxx` when missing state indicates incorrect setup
* `TryGet` / `TryFind` used only to avoid accessing a required dependency
* Null checks that only convert a broken dependency into an early `return`
* Empty checks that only suppress required work
* Default values that hide missing or invalid producer output
* Fallback control flow that conceals incorrect initialization or lifecycle ordering
* Repeated defensive checks on every consumer instead of enforcing the invariant at its owner

```csharp
// ❌ BAD — hides missing initialization

private EntityCharacter EnsureCharacter()
{
    if (_character == null)
        _character = new EntityCharacter();

    return _character;
}
```

```csharp
// ❌ BAD — hides a broken dependency contract

public void Tick()
{
    if (_simulation == null || _registry == null)
        return;

    _simulation.Step(_registry);
}
```

### Expected Runtime Conditions

Defensive handling is appropriate when absence or failure is a **normal and explicitly supported result** of the operation.

Examples include:

* Optional dependencies
* User input that may legitimately be absent
* External or untrusted data
* Network data that may legitimately be delayed, duplicated, or invalid
* Queries whose contract explicitly allows "not found"
* Operations whose API explicitly defines failure as an expected result

Do not use defensive handling merely because an API permits failure if the surrounding code has already established that the operation must succeed.

### `TryXxx`

Use `TryXxx` when failure is part of the operation's normal contract.

Do not use `TryXxx` as a general-purpose replacement for accessing a required dependency.

The existence of a possible failure path in an API does not by itself mean that the caller should silently handle that failure.

### Ownership of Invariants

Enforce invariants at the point where the relevant data or state is created, registered, initialized, or otherwise established.

Consumers should rely on established invariants rather than repeatedly validating them.

If multiple consumers require the same condition, prefer strengthening the producer/owner contract over adding the same defensive check to every consumer.

### Early Returns

An early return is not inherently defensive code.

Use an early return when it represents an intentional and valid control-flow condition.

Do not use an early return to silently terminate required work because an invariant was unexpectedly violated.

### Review Rule

Before adding a null check, `TryXxx`, fallback, default value, or early return, ask:

> **Is this an expected runtime condition, or am I hiding a broken invariant?**

If it is an expected runtime condition, handle it explicitly.

If it is a broken invariant, do not add defensive recovery. Trace the **producer → owner → consumer** chain and fix the source of the invalid state.
