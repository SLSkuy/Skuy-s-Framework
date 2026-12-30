# 敌人锁定移动

## 模块概述

敌人锁定目标后进入 Focus 移动模式：待机、行走和奔跑的基础移动直接跟随连续输入方向，允许侧移、斜移和后退；模型朝向由 AI 独立控制。

## 设计状态

用户已验收当前实现并归档任务，v2 方案经验收时简化后生效。实现与验收记录见 [TASK-0004](../Tasks/Completed/TASK-0004-enemy-locked-movement.md)。

## 模块边界

- SearchTargetModule 提供只读 `IsFocus` 查询，默认关闭；EnemyLockModule 持有 Focus 开关并提供 `SetFocus(bool)`；EntityContext 暴露该查询。
- EnemyCharacter 汇总行为树接口：`SetFocus(bool)` 设置开关，`IsFocus()` 查询状态；`SetFocusAction` 与 `IsFocusCondition` 分别对应行为树动作和条件节点。
- EntityBaseState 负责按 Focus 提交不同形式的水平移动请求。
- EntityCharacter.TickMovement 负责在 Focus 时关闭输入引起的被动转身，其余转向与吸附流程不变。
- 不负责锁定切换、自动面向目标、玩家硬锁定逻辑、行为树编排、动画和绕敌策略。

## 核心设计

- Focus 与待机、走、跑并存。Focus 初始关闭，由行为树通过 `SetFocusAction` 显式设置 true/false（例如靠近玩家后进入徘徊移动）；清空目标、目标死亡或重置时自动关闭。行为树可用 `IsFocusCondition` 判断当前状态。玩家模块不提供开关，保持关闭。
- Focus 提交 `DesiredSpeed * deltaTime * MoveInput` 的二维水平请求（幅度默认 1），x 为模型右侧、y 为模型前方，输入幅度即速度比例。
- MovementModule.Move 按当前模型局部轴解释水平位移：右向和前方取模型水平朝向，竖直位移照常结算。
- Focus 关闭输入引起的被动转身；吸附朝向与显式转向（FaceTarget）保持原优先级。
- 请求不做视角偏航到模型偏航的坐标换算。动画根运动、技能位移和移动限制沿用原逻辑，距离吸附直接读取请求中的局部前向 z。

## 数据流

行为树通过 `SetFocusAction` 调用 `EnemyCharacter.SetFocus` 设置开关 → EntityBaseState 读取 `Context.IsFocus` 按 Focus 提交二维水平请求 → MotionModule 裁定优先级（技能、受击、强制位移仍可覆盖基础移动）→ TickMovement 处理吸附、视角和转向（Focus 跳过输入被动转身）→ MovementModule.Move 按模型局部轴应用位移。

## 设计约束

- 仅对基础移动切换请求形式；不修改 MovementModule、MotionModule、状态机和 Motion 请求结构。
- 沿用现有吸附覆盖、显式旋转优先级、技能局部位移、移动限制和快照语义。
- 不拆分八个离散方向。

## 关联决策

- [TASK-0004](../Tasks/Completed/TASK-0004-enemy-locked-movement.md)
- 技能生命周期仍按 [ADR-0002](../Decisions/ADR-0002-skill-interruption-ownership.md) 执行。

## 已知限制

- 位移按模型局部轴解释。AI 生成输入时使用的 `-Yaw` 与模型偏航一致时沿原世界方向移动；FaceTarget 单独转动模型后，位移轴随模型旋转，输入按模型朝向理解。
- Focus 初始关闭，行为树未调用 `SetFocus(true)` 时敌人保持原有的向前移动逻辑。
- 锁定后的追击不再自动转身，需要朝向前 AI 必须调用 FaceTarget，否则可能侧身追击。
- 玩家 Focus 尚未开放，未来可由硬锁定模块提供 Focus 与旋转请求。
