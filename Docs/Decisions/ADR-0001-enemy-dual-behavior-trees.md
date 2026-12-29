# ADR-0001 敌人决策和技能各用一棵行为树

## 状态

Superseded，由 [ADR-0002](ADR-0002-skill-interruption-ownership.md) 接续。用户在 TASK-0002 v2 确认可开始实现 Goblin 的 DashAttack。

## 背景

Goblin 在追击中进入释放距离后，需要执行带起手、冲刺和收尾的 DashAttack，再恢复决策。

## 候选方案

- 主树直接展开每个技能的动作分支。现有 DashAttack 就包含这种编排。
- 主树固定运行，第二个组件按技能 ID 装载对应的外部树。SkillModule 管理每次技能执行。

## 最终决策

采用双树。两棵树由敌人模拟 Tick 手动推进。SkillModule 监听 ActionModule 的开始和结束事件，并通知主树的释放节点。动作节点继续通过 ActionModule 发出请求。

## 决策原因

主树可以用同一个节点等待技能结果，现有动作时间轴和 DashAttack 内部编排可以继续使用。把技能终态归到 SkillModule，可以同时处理自然完成和外部中断。

## 影响与代价

预制体需要明确绑定两个 BehaviorTree。SkillModule 需要区分技能内部换段和外部中断，并在单次技能完成后释放第二棵树。

## 关联文档

- [Goblin 双树与 DashAttack](../Design/goblin-dash-attack.md)
- [TASK-0002](../Tasks/Completed/TASK-0002-enemy-dual-behavior-trees.md)

## 替代关系

后续方案保留双树，更新了主树组件的装配要求和技能中断规则。见 [ADR-0002](ADR-0002-skill-interruption-ownership.md)。
