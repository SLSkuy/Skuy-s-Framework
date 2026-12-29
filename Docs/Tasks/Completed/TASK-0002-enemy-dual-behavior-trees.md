# TASK-0002 Goblin 双行为树释放 DashAttack

## 状态

Completed，按用户确认的现行 Goblin 双树实现验收归档。

## 任务目标

Goblin 使用 `SearchAndFaceTarget` 索敌和追击，按主树的距离分支请求 DashAttack。SkillModule 按 SkillID 为第二个 BehaviorTree 装载现有技能树，通过 Action 事件和整树结果处理技能结束，并通知主树释放节点。

## 参考文档

- [Goblin 双树与 DashAttack](../../Design/goblin-dash-attack.md)、[当前决策 ADR-0002](../../Decisions/ADR-0002-skill-interruption-ownership.md)、[历史决策 ADR-0001](../../Decisions/ADR-0001-enemy-dual-behavior-trees.md)。
- [Unity 行为树方案评估](chatgpt-conversation://6b3250f9-65dc-83ea-be90-5d937b0f2ee9)，以用户最新指定的 Goblin 单技能范围为准。
- [Enemy_Goblin](../../../Assets/Prefabs/Entity/Enemy_Goblin.prefab)、[SearchAndFaceTarget](../../../Assets/CombatConfigs/CharacterConfigs/Goblin/SkillBehaviours/SearchAndFaceTarget.asset)、[DashAttack](../../../Assets/CombatConfigs/CharacterConfigs/Goblin/SkillBehaviours/DashAttack.asset)。
- [EnemyCharacter](../../../Assets/Scripts/GamePlay/BattleSystem/EntitySystem/Character/Enemy/EnemyCharacter.cs)、[EnemyAttackModule](../../../Assets/Scripts/GamePlay/BattleSystem/EntitySystem/Entity/Modules/Combat/Attack/EnemyAttackModule.cs)。
- [SkillModule](../../../Assets/Scripts/GamePlay/BattleSystem/EntitySystem/Entity/Modules/Combat/Skill/SkillModule.cs)、[ActionModule](../../../Assets/Scripts/GamePlay/BattleSystem/EntitySystem/Entity/Modules/Combat/Action/ActionModule.cs)、[CastActionAndWaitAction](../../../Assets/Scripts/GamePlay/BattleSystem/EntitySystem/Entity/Implementations/Combat/BehaviourTreeNode/TaskNode/CastActionAndWaitAction.cs)。
- [Opsive 手动 Tick](https://opsive.com/support/documentation/behavior-designer/behavior-manager/)、[Opsive 外部行为树](https://opsive.com/support/documentation/behavior-designer/external-behavior-trees/)。

## 调研与现状分析

- Goblin 预制体显式绑定两棵树。主树先索敌和转向，再选择释放或追击。追击继续按距离切换走跑，停止距离为 1 米，搜索范围 20 米，失去目标阈值 25 米。
- 技能 ID `1018` 绑定单次执行的 DashAttack，动作顺序包含起手 1018、冲刺 1019 和收尾 1020/1021。当前资源在 1020 分支增加了 6 米距离条件，再判断朝向。ActionModule 先发旧动作结束事件，再发新动作开始事件。
- `BattleManager` 使用 Manual，`EnemyCharacter.Tick` 推进主树、技能树和 Action。现行 SkillModule 通过动作类型、执行编号和中断原因处理动作事件。技能结束时保存结果并通知主树节点。

## 审批记录

- 方案方向与需求：用户已确定普通版双行为树，并将原型明确限定为 Goblin 的 15 米 DashAttack 循环。
- 方案批准与执行授权：用户在本会话回复「确认 v2，开始做」，明确只做 Goblin 的 15 米 DashAttack 循环及 Action 结果回传。v1 未获批准，已由 v2 取代。
- 文档基准：用户要求仅审查并以更新后的实现同步文档。
- 验收：用户调用 `task-close`，确认 Goblin 距离分支及其余审查所列实现均为有意设计，Talulah 留到专属行为树工作处理。以此口径归档；此前 v2 的 15 米内触发属于历史方案。

## 已确认方案

最终范围为 Goblin 单技能。接受现有取反距离条件、组件装配和技能收尾规则。见 [Goblin 设计](../../Design/goblin-dash-attack.md) 和 [ADR-0002](../../Decisions/ADR-0002-skill-interruption-ownership.md)。

## 修改范围

Goblin 预制体及实体技能配置、现有 `SearchAndFaceTarget` 和 `DashAttack` 资源、敌人的显式树引用和模拟入口、SkillModule 的最小注册与执行、一个按配置 SkillID 发起并等待的释放节点，以及现有 Action 等待节点在技能树内的结果回传。

## 非目标

Talulah、其他技能、多目标落雷、选技节点、玩家技能、插件迁移与源码修改、动作时间轴及网络重构、新的技能编辑器。

## 实现约束

- 一只 Goblin 显式绑定两个 BehaviorTree。主树固定为 `SearchAndFaceTarget`，沿用出生结束后启动。技能树初始无资源，受理 SkillID 后装入注册的 `ExternalBehavior`。复用同一个技能树组件，每次释放从起手开始。两棵树使用现有手动模拟入口，顺序为主树、运行中的技能树、ActionModule。
- 主树在高优先级释放分支使用取反的 15 米水平距离条件。目标有效时，距离大于 15 米满足该条件，15 米以内及边界处走后续判断。
- 释放节点每次进入发一次请求，受理后等待 `SkillEnded`。结束结果映射为完成 `Success`、拒绝或失败或中断 `Failure`，等待时为 `Running`。节点退出时解除订阅。
- SkillModule 直接订阅 ActionModule。匹配执行编号的 `Interrupted/Skill` 继续推进，其他中断原因立即停树收尾。收尾后保留最近一次技能结果，重置会清理运行状态和冷却。动作记录和模拟 Tick 未保留。
- 终止时仅对仍匹配模块记录的执行编号的动作调用中断。模块禁用、解绑和重置可以结束当前技能。

## 验收标准

- Goblin 主树使用用户确认的取反距离条件；释放节点在每次进入时只发一次请求。
- SkillModule 通过配置的 SkillID 装载现有技能树，1018、1019 和对应收尾保留。1019 的正常衔接不会将技能判为中断，最终由整树结果决定释放节点状态。
- 正常结束或收到匹配动作的非 `Skill` 原因中断时，SkillModule 收尾并发出结果；主树按结果恢复决策。

## 执行计划

### T1 Goblin 两棵树与 15 米分支

- [x] 双树已绑定，距离分支按现有资源验收
- 输入为 Goblin 预制体、两棵现有树、现有距离条件和手动 Tick。
- 输出为两棵明确绑定的组件、从追击切入释放的 15 米条件，以及 DashAttack 单次执行的树结构。
- 依赖无。改动限于 Goblin 资源、敌人树引用和调度。T2 接通前，仅检查绑定、树结构和条件配置。

### T2 按 SkillID 执行并回传结果

- [x] 已接入
- 输入为 T1、现有 SkillConfig、SkillModule、Action 请求和结束结果。
- 输出为单技能配置注册、技能树按 ID 启停、动作归属与事件回传、释放等待节点。复用现有技能和动作类型，补齐缺失的业务状态。
- 依赖 T1。验收范围为当前整树终态和按 Action 中断原因收尾的实现。

### T3 在场景中跑通 DashAttack 循环

- [x] 保留旧实现实测记录；现行版本以静态审查和用户确认为归档依据
- 输入为 T2 和现有可生成 Goblin 的战斗场景。
- 输出为对追击触发、冲刺衔接、结束后再次释放、外部中断的实际核对。通过 Unity CLI 操作 Editor，按现有流程保存资源和生成 `.meta`。
- 依赖 T2。完成时记录实际表现，以及本地插件读到整树终态的位置。

## 当前进度

双树装配、技能注册与执行、Action 事件处理和技能结果通知均已接入。当前实现经用户确认归档。

## 实际变更

- 主树显式绑定 `SearchAndFaceTarget`，15 米条件外套 `Inverter`。技能树按 `1018` 装载 `DashAttack`，1020 收尾增加 6 米距离条件。
- `SkillModule` 按执行编号和中断原因处理 Action，发布 `SkillEnded` 并保存 `LastSkillEndResult`。`CastSkillAndWaitAction.OnEnd` 只退订，`CastActionAndWaitAction` 收到匹配结束事件时仍返回成功。

## 阻塞与待确认事项

本任务无待确认事项。Talulah 的主树绑定和行为编排留待其专属行为树工作。

## 下一步操作

本任务已归档。Talulah 专属行为树另行安排。

## 验证与审查结果

静态核对了当前双树绑定、距离分支和技能结束链路。用户确认保留当前行为。更新后的实现未重新编译或进入播放模式。以下为更新前的实测记录。

- Unity CLI 编译通过。在实际本地对局入口生成 Goblin，起始距离 18.00 米，观察到追击至 15.06 米并在 15.00 米（四舍五入）发起 1018。
- 首次执行经过 1018 → 1019 → 1020。1019 的 `Interrupted/Skill` 是收尾接替，1020 完成后 SkillModule 回传 `Completed`。
- 第二次起手时主动注入 Action 中断，SkillModule 记录 `Interrupted/Hurt` 和模拟 Tick，回传 `Interrupted`，主树随后第三次发起 1018。本轮未单独复现 1021 落空及致死伤害。
- 本地房间初始化时，现有 `RoomManager.SendGroupReliable` 抛出一次空引用，后续本地模拟仍推进并完成上述核对。房间代码未改动。

## 文档影响

设计与 ADR-0002 已同步验收口径。任务迁入 Completed，旧运行记录注明适用版本。
