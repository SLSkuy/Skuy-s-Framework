# Goblin 双树与 DashAttack

## 模块概述

Goblin 主树按距离分支尝试释放 DashAttack，技能结束后继续决策。目标有效时，释放分支的距离条件在水平距离大于 15 米时通过。

## 设计状态

用户已确认当前实现并归档任务。此前的播放模式结果对应更新前的实现，见 [TASK-0002](../Tasks/Completed/TASK-0002-enemy-dual-behavior-trees.md)。

## 模块边界

- 主树 `SearchAndFaceTarget` 负责索敌、转向、追击和触发技能。释放节点发出 SkillID 请求，受理后订阅技能结束事件，节点退出时解除订阅。
- SkillModule 从敌人配置查找 SkillID，装载并启停第二个 BehaviorTree，根据 Action 事件和整树状态决定技能结果。
- 技能树 `DashAttack` 单次执行。动作节点向 ActionModule 请求动作，请求被拒返回 `Failure`，收到同一执行编号的结束事件时返回 `Success`。ActionModule 负责动作、时间轴和动作事件。

## 核心设计

敌人主树引用由预制体显式提供。Goblin 主树释放分支使用 `Inverter(IsTargetWithinDistance(15))`。技能树组件初始为空，技能配置把 ID `1000` 映射到 `DashAttack`。起手 `1009` 后循环冲刺 `1010`，可在进入 6 米时转向收尾，`1011` 分支同时要求目标在 6 米内且朝向偏差符合 30 度条件，否则走 `1012` 分支。

## 数据流

敌人每个模拟 Tick 依次推进主树、运行中的技能树和 Action。SkillModule 监听本实体 `ActionType.Skill` 的开始事件，以执行编号匹配结束事件。匹配动作被非 `Skill` 原因中断时立即收尾。整树成功或失败也进入收尾。模块保存 `LastSkillEndResult` 并发出 `SkillEnded`。主树释放节点等待时返回 `Running`，技能完成返回 `Success`，拒绝、失败或中断返回 `Failure`。

## 设计约束

每只 Goblin 同时运行一次技能。`Interrupted/Skill` 继续推进，例如 `1010` 被收尾动作接替。收尾按记录的执行编号清理仍在运行的残留 Action，停用并清空技能树。技能树关闭自动启动和自动重启。

## 关联决策

[ADR-0002 SkillModule 负责整次技能的中断与收尾](../Decisions/ADR-0002-skill-interruption-ownership.md)

## 已知限制

- 当前模块只保存最近一次技能的 ID 和结束原因。Action 结束事件即时处理，结束时的模拟 Tick 未持久记录。主树退出等待只会退订。
- 技能配置当前只用于 Goblin。条件解释器尚未注册，Goblin 的配置为空条件列表。
- Talulah 通过 `@Enemy_Template.prefab` 继承默认的空主树和技能树组件，仅完成绑定，专属行为编排尚未实现。
