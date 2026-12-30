# TASK-0004 敌人锁定目标时按输入方向移动

## 状态

Completed，2026-12-30 用户验收后归档。

## 任务目标

敌人锁定有效目标后，普通行走和奔跑直接跟随连续输入方向，允许侧移、斜移和后退。模型朝向由 AI 独立控制。

## 参考文档

- [Goblin 冲刺](../../Design/goblin-dash-attack.md)、[敌人锁定移动](../../Design/enemy-locked-movement.md)与 [ADR-0002](../../Decisions/ADR-0002-skill-interruption-ownership.md)
- [敌人输入](../../../Assets/Scripts/GamePlay/BattleSystem/EntitySystem/Character/Enemy/EnemyCharacter.cs)、[运动结算](../../../Assets/Scripts/GamePlay/BattleSystem/EntitySystem/Entity/EntityCharacter.cs)、[位移执行](../../../Assets/Scripts/GamePlay/BattleSystem/EntitySystem/Entity/Modules/Movement/MovementModule.cs)
- [文档规范](../../../.agents/rules/documentation.md)、[Catlike Coding 视角相对移动](https://catlikecoding.com/unity/tutorials/movement/orbit-camera/)

## 调研与现状分析

AI 将路径方向按 -Yaw 转为 MoveInput。EntityBaseState 提交输入幅度和局部前向步长，MotionModule 裁定优先级及移动限制。TickMovement 在没有显式朝向请求且允许转向时按输入转模型，MovementModule.Move 再用 mesh.forward 映射位移。因此即使 FaceTarget 成功，普通移动也会沿模型前方走。

### 候选方案 v2（取代未批准的 v1）

用户提出由 Focus 控制移动方式，复用动画根运动的二维水平请求。撤回 v1 新增 MovementModule 入口的方案。

1. Focus 与待机、走、跑并存。建议目标模块提供只读 IsFocus，经 EntityContext 暴露。默认关闭，敌人暂用有效 LockTarget 推导，玩家软锁不触发。
2. EntityBaseState 在 Focus 时提交 MoveInput × DesiredSpeed × deltaTime，使用 HorizontalMotionRequest(Vector2) 默认幅度 1，避免重复缩放。普通模式保留原请求。
3. Focus 关闭输入引起的被动转身。保留吸附和显式转向优先级。AI 需要持续朝向时逐帧调用 FaceTarget，Focus 自身不生成转向。
4. AI 输入相对视角，Move 按模型局部轴解释位移。TickMovement 对 Focus 的普通水平结果，在本帧转向确定后按输入参考 Yaw 减最终模型偏航角旋转 XZ，再调用原 Move。输入参考角取 Look 更新前的值。
5. 距离吸附读取局部前向 z。吸附接管普通移动时保持原前向步长语义，吸附输出不再转换。动画根运动、技能位移等非基础请求沿用原局部坐标。

已有目标的追击会停止自动转身。未调用 FaceTarget 的行为可能侧身追击。未来玩家可由硬锁定模块提供 Focus 和旋转请求。

## 审批记录

- 方案批准：v2 已确认（2026-12-30 会话消息"确认v2方案，授权开始执行"），含敌人 Focus 由有效 LockTarget 自动触发、玩家默认关闭。验收时用户删除坐标转换与目标有效性检查，确认简化后的实现满足需求。
- 执行授权：2026-12-30 同一消息授权开始执行 T1、T2。
- 验收或取消：2026-12-30 用户消息"我已验收并删除多余代码，现在的逻辑即可实现对应的需求，审查并更新文档"，验收通过。

## 已确认方案

生效方案为 v2 的简化版本：保留 Focus 查询、Focus 二维输入请求和关闭输入被动转身；不做视角偏航与模型偏航的坐标换算，EnemyLockModule 直接以 LockTarget 判断 Focus。当前生效约定见 [敌人锁定移动](../../Design/enemy-locked-movement.md)。

v2 原始约束记录如下：

1. Focus 为只读查询。SearchTargetModule 默认关闭（`IsFocus => false`），EnemyLockModule 覆盖为有效 LockTarget（`BattleSystemUtils.IsTargetValid(Character, LockTarget)`），经 EntityContext 暴露 `IsFocus`。玩家模块不覆盖。
2. EntityBaseState 在 Focus 时提交 `LastMoveInput * DesiredSpeed * deltaTime` 的 `HorizontalMotionRequest(Vector2)`（默认幅度 1）；非 Focus 保留原请求。
3. TickMovement 在 Focus 时关闭输入引起的被动转身，吸附 TargetYaw 与显式 RotateTo 优先级不变。
4. 记录 Look 更新前的输入参考 Yaw。Focus 且水平来源为 `MotionPriority.Locomotion` 时，先按当前模型偏航角把参考坐标转为模型局部坐标，供距离吸附读取局部前向 z；转入完成后按最终模型偏航角用输入参考 Yaw 减模型偏航角旋转 XZ，再调用原 `MovementModule.Move`。
5. 吸附接管（HasDistanceOverride）时直接使用吸附输出的局部前向步长，不再做坐标转换。动画根运动、技能位移等非 Locomotion 请求沿用原局部坐标。

## 修改范围

拟修改 SearchTargetModule、EnemyLockModule、EntityContext、EntityBaseState 和 EntityCharacter.TickMovement。

## 非目标

不改 MovementModule 和 MotionModule。不增加锁定开关、自动面向目标、玩家逻辑、行为树编排、动画或绕敌策略。不拆分八个离散方向。

## 实现约束

仅对普通水平移动（MotionPriority.Locomotion）切换方向。沿用现有吸附覆盖、显式旋转优先级、技能局部位移、移动限制和快照语义。无需更改状态机或 Motion 请求结构。

## 验收标准

- 有效锁定时，模型向前、输入向右则向右平移。反向与斜向输入立即生效，等幅输入等速，非零 Yaw 时仍沿原路径方向。
- 同帧 FaceTarget 只改变朝向。零输入或禁止基础移动时无水平漂移，竖直结算保留。
- 目标失效后恢复原移动逻辑。玩家、技能冲刺和攻击吸附沿用原路径。

## 执行计划

### T1 提供 Focus 查询

- [x] 无依赖。由 SearchTargetModule、EnemyLockModule 和 EntityContext 基于现有目标提供查询。敌人有效目标触发、玩家默认关闭即完成。

### T2 提交并结算定向移动

- [x] 依赖 T1。EntityBaseState 按输入提交水平步长，EntityCharacter.TickMovement 处理被动旋转、坐标转换及吸附兼容。满足上述验收标准且半幅输入为半速即完成。

## 当前进度

已完成、验收并归档。

## 实际变更

- `SearchTargetModule.IsFocus` 新增只读查询，默认 `false`；`EnemyLockModule.IsFocus` 以 `LockTarget` 覆盖；`EntityContext.IsFocus` 转发查询。玩家模块未覆盖。
- `EntityBaseState.Tick` 在 Focus 时提交 `HorizontalMotionRequest(DesiredSpeed * deltaTime * LastMoveInput)`（Value 为输入乘速度乘时间，幅度默认 1），非 Focus 保留原请求。
- `EntityCharacter.TickMovement` 仅在输入引起的被动转身分支增加 `!Context.IsFocus` 条件；吸附、显式转向和 `Move` 流程不变。
- 新增设计文档 `Docs/Design/enemy-locked-movement.md`。

## 阻塞与待确认事项

无。

## 下一步操作

已归档。后续玩家硬锁定或新移动需求另起任务。

## 验证与审查结果

- 用户已在 Unity 中试玩验收（2026-12-30），确认当前逻辑满足需求。
- 审查改动范围：仅 5 个脚本文件与新增设计文档，未修改 MovementModule、MotionModule、状态机或请求结构，玩家与非 Focus 路径保持原逻辑。
- 实现相对 v2 原始方案的差异：删除了输入参考 Yaw 到模型偏航的 XZ 转换、吸附输入转换和私有转换方法；`EnemyLockModule.IsFocus` 直接判断 `LockTarget`。Focus 位移按模型局部轴解释，AI 的 `-Yaw` 换算在模型偏航与视角偏航一致时保持原世界方向，FaceTarget 转动模型后位移轴随模型变化。此行为已由用户验收。
- 审查未在 Unity 中重复运行验证。

## 文档影响

已按验收实现同步 `Docs/Design/enemy-locked-movement.md` 并更新引用；现有技能生命周期决策不变，无需新增 ADR。
