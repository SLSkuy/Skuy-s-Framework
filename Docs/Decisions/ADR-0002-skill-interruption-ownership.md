# ADR-0002 SkillModule 负责整次技能的中断与收尾

## 状态

Accepted。用户确认按当前 Goblin 实现验收。运行验证状态见任务记录。

## 背景

Goblin 的技能树在冲刺后用收尾 Action 接替 1010。ActionModule 会先通知旧 Action 中断，再通知新 Action 开始。主树等待一次技能结果。

编号说明：本 ADR 原按旧资源编号编写。现行动作编号为起手 `1009`、冲刺循环 `1010`、收尾 `1011`/`1012`，技能 ID 为 `1000`；历史资料中的 1018～1021 与现行资源不符，决策内容不受影响。

## 候选方案

- 在推进技能树时识别该树发起的 Action，延后到技能 Tick 处理外部中断。主树等待节点退出时发起取消。
- 由 SkillModule 监听当前实体的 Action 事件，按执行编号和中断原因处理。主树等待节点退出时解除订阅。

## 最终决策

保留普通版双树和手动 Tick。敌人通过预制体显式绑定主树，配置技能树的敌人通过第二个组件按 SkillID 加载外部资源。Goblin 保留取反的 15 米释放条件，具体分支见设计。

SkillModule 按执行编号跟踪 `ActionType.Skill`。收到匹配的 Action 结束时，`Interrupted/Skill` 允许树继续推进，其他中断原因立即收尾。整树成功或失败也走统一收尾。技能结束事件给主树等待节点，模块同时保存最近一次技能结果。动作等待节点处理 Action 的结束，释放等待节点只请求技能、接收结果并管理订阅。

## 决策原因

Action 的结束可以推进树内下一段，技能模块负责解释整次技能的终态。技能代码复用 ActionModule 的事件和执行编号。

## 影响与代价

- 现行代码把 `Skill` 作为动作内部接替的标记。这依赖当前原型内该原因的使用约定。
- 等待节点退出后，技能是否继续由 SkillModule 的终止路径决定。当前路径包括匹配 Action 的外部中断、整树终态、模块禁用及重置。
- 所有共用 EnemyAttackModule 的敌人预制体需要显式设置主树引用。Talulah 的绑定留待其专属行为树工作。

## 关联文档

- [Goblin 双树与 DashAttack](../Design/goblin-dash-attack.md)
- [TASK-0002](../Tasks/Completed/TASK-0002-enemy-dual-behavior-trees.md)

## 替代关系

接续 [ADR-0001 敌人决策和技能各用一棵行为树](ADR-0001-enemy-dual-behavior-trees.md)。
