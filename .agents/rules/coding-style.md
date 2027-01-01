# C# Coding Style

C# naming, formatting, member order, and file organization.

Use 4-space indentation and put braces on their own line. Types/methods: `PascalCase`. Locals/parameters: `camelCase`. Update existing XML summaries and comments in place; keep banner comments on their field groups.

**Preserve comments, delete dead code.** Remove replaced implementations; do not comment them out or wrap in `#if false`. Keep compatibility code only when requested, and mark it as legacy.

## Types

* **Classes/structs/enums:** `PascalCase`.
* **Interfaces:** `I` prefix (`IState`, `ISubSystem`, `IClientTransport`, `IDataProxy`).
* **Abstract bases:** `Base` suffix (`SubSystemBase`, `EnumStateBase`). Keep generic parameters on generic bases.
* **Managers:** `Manager` suffix (`GameStateManager`, `DataProxyManager`).
* **Static utilities:** `Utils` suffix, `static class` (`MathUtils`, `NetUtils`).
* **Concrete states:** `State` suffix (`EntityIdleState`, `LoadingState`).

## Fields and Properties

```csharp
// ❌ BAD

private int ClientId;

[SerializeField] private int _entityId;

// ✅ GOOD

private int _clientId;

[SerializeField] private int entityId;
```

* **Serialized fields:** `camelCase`, with no underscore prefix, regardless of access modifier. This includes fields Unity serializes by default and fields marked `[SerializeField]` or `[SerializeReference]`.
* **Constants:** Member `const` uses `UPPER_SNAKE_CASE` (`MAX_TICK_RATE`). Local `const` uses `camelCase` (`maxTickRate`).
* **Private fields:** `_camelCase` for non-serialized, non-constant fields (including private static: `_config`, `_instance`, `_fsm`), with the `static readonly` exception below.
* **Public fields:** `camelCase`; prefer properties when there is logic (`public bool tickDrive;`).
* **`protected readonly`:** `PascalCase` (`protected readonly EntityContext Context;`).
* **Private `static readonly` collections/locks:** `PascalCase` (`Lock`, `SubSystems`).
* **Properties:** `PascalCase` (`Instance`, `EntityId`, `IsRunning`); expression-bodied getters for simple accessors.

## Methods

* **Public / `protected virtual`:** `PascalCase` (`Move`, `Init`, `Tick`, `CheckStateChange`).
* **Unity lifecycle:** keep Unity names (`Awake`, `Update`, `OnDestroy`, …).
* **Event callbacks:** `On` prefix (`OnSessionEnded`, `OnPlayerInputTick`). Subscribe with `eventName += OnXxx`.
* **Async:** `Async` suffix (`LoadResourceAsync`).
* **Parameter wrap:** wrap at line width, several parameters per line, continuation indent 4 spaces. Do not put one parameter per line.
* **Ternary expressions:** put short expressions on one line. When the line width requires wrapping, `?` and `:` may share a continuation line or sit on separate lines, whichever reads better for the branch lengths.

```csharp
// ❌ BAD

return Context.CurrentTick - _startTick >= waitTicks
    ? TaskStatus.Success
    : TaskStatus.Running;

// ✅ GOOD

return Context.CurrentTick - _startTick >= waitTicks ? TaskStatus.Success : TaskStatus.Running;

// ✅ GOOD — condition is long, so wrap and keep `?` and `:` together

return _exitElapsed >= exitDelay.Value || Mathf.Approximately(_exitElapsed, exitDelay.Value)
    ? TaskStatus.Success : TaskStatus.Running;
```

```csharp
// ❌ BAD

public static void Step(

    IEntitySimulation simulation,

    EntityInputCommandBuilder commandBuilder,

    uint tick,

    float deltaTime,

    in InputState input)

// ✅ GOOD

public static void Step(IEntitySimulation simulation, EntityInputCommandBuilder commandBuilder,
    uint tick, float deltaTime, in InputState input)
```

## Member Order

Keep related fields together. Region names and allowed uses: [Framework Hooks and Regions](project-conventions.md#framework-hooks-and-regions).

1. Serialized / Inspector-visible fields (`[Header]` / `[Tooltip]`)
2. Class-reference fields (`_config`, `_context`, `_fsm`)
3. Primitive/value fields (`int`, `float`, `bool`, enums); keep useful banners
4. Properties — `#region 属性`
5. Events — `#region 事件`
6. Methods — public API first, private helpers after; do not region ordinary methods
7. Lifecycle — `#region 生命周期` (MonoBehaviour) or `#region 子系统生命周期` (`SubSystemBase`)

Feature classes add Handler-facing API last, after the lifecycle methods, in this order. Omit a region when the type has no `HandleXxx` for it; do not keep a combined `#region 网络消息处理`.

1. `#region 客户端消息处理` — `HandleXxx` called by `*ClientHandler`: the local client applied a message the host sent
2. `#region 服务端消息处理` — `HandleXxx` called by `*ServerHandler`: the host applied a message a client sent

Handler classes only, in this order:

1. Feature reference and `NetClient` / `NetServer` fields
2. Constructor
3. Bind / Unbind — `#region 消息绑定`
4. Public Send / Broadcast — `#region 发送消息`
5. Private Handle — `#region 接收消息`

Reference: `RoomClientHandler.cs`, `RoomServerHandler.cs`, `ProcedureHandler.cs`. Preserve legacy feature regions in `EntityCharacter.cs`; do not copy them into new files.

## XML Documentation Comments

Add summaries for public types, public methods, and non-obvious `protected virtual` methods when useful. When adding or updating `///` XML documentation comments:

* **Classes and methods:** Write `<summary>`, the description, and `</summary>` on three separate `///` lines.
* **Properties and member fields:** Write the complete `/// <summary>Description</summary>` on a single line.
* Do not include the Chinese full stop `。` in XML documentation comments.

```csharp
/// <summary>
/// 管理玩家状态
/// </summary>
public class PlayerState
{
    /// <summary>玩家标识</summary>
    private int _playerId;

    /// <summary>玩家标识</summary>
    public int PlayerId => _playerId;

    /// <summary>
    /// 更新玩家状态
    /// </summary>
    public void Tick()
    {
    }
}
```

## File Organization

* One primary type per file; file name matches the type.
* Use `[Header]`, `[Tooltip]`, `[SerializeField]`, `[RequireComponent]`, `[DisallowMultipleComponent]` where they fit.
* **Generated code:** Preserve existing `#region` / `#endregion` blocks when changing a generator or regenerating its output. Change region structure only when the task calls for it.
* **Local variable declarations:** Prefer explicit types, including in `foreach` loops. Use `var` when the type cannot be written explicitly, such as for an anonymous type.
* Match the surrounding file for expression-bodied members.
