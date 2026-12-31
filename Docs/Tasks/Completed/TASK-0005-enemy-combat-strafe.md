# TASK-0005 敌人近身徘徊

## 状态

Completed

## 任务目标

Goblin 在约 2 米处开始面朝玩家徘徊，可以左右前后移动。贴近时强制后退，持续超距后交还主树。其他敌人可引用同一棵外部子树。

## 参考文档

- [敌人锁定移动](../../Design/enemy-locked-movement.md)、[技能中断](../../Decisions/ADR-0002-skill-interruption-ownership.md)
- [主树](../../../Assets/CombatConfigs/CharacterConfigs/Goblin/SkillBehaviours/SearchAndFaceTarget.asset)、[敌人移动接口](../../../Assets/Scripts/GamePlay/BattleSystem/EntitySystem/Character/Enemy/EnemyCharacter.cs)
- [项目流程](../../../AGENTS.md)、[资源规则](../../../.agents/rules/unity-meta.md)

## 调研与现状分析

开发前主树在 1 米处结束追击。Focus 已支持朝向和移动分离。Goblin 的 FBX 包含四向步行动画，原控制器只按 Speed 混合。主树和技能表使用技能 ID 1000，与旧设计的 1018 不一致，本次沿用资源。

参考 [Emerald AI 战斗侧移](https://black-horizon-studios.gitbook.io/emerald-ai-wiki/emerald-profiles-and-objects/combat-action-object/strafe-combat-action) 将徘徊作为独立战斗行为。参考 [Behavior Designer 外部树](https://opsive.com/wp-content/themes/opsive/assets/documentation-pdf/behavior-designer.pdf#page=49) 用引用传入参数。固定左右往返容易出现规律，环形选点更适合需要寻路和站位的场景。

### v2 历史方案（距离和权重以后续修订为准）

- 分段循环，允许绕圈，以局部往返为主。连续同向移动越久，下一段越倾向反向，不设固定折返点。

- 主树在 2 米内优先于普通追击进入子树，追击停止距离共用该阈值。超过 3 米退出并恢复追击，保留高优先级技能。两个阈值避免边界反复切换。
- 步行并持续面向目标。按段选择方向，侧移为主，穿插斜进、斜退和短停。每段 0.7～1.4 秒，偏向换向，偶尔停 0.15～0.4 秒。按模拟时间推进，每个实例独立计时。
- 距离不超过 1.5 米立即取消后退，只侧移或停步。超过 2.4 米偏向斜进。转向明显滞后时先转身。持续受阻时换向，两侧都受阻时短停再选。
- 退出或中断时停止移动并恢复原有 Focus，丢失目标保持关闭。距离、节奏和方向权重可按引用配置。

## 审批记录

- 用户在本轮问答中明确朝向、移动方向、约 2 米进入及贴近不退。
- 后续用户确认局部往返为主、允许绕圈及由动画组件读取 Context 驱动双参数，提出独立 Focus 层。用户明确回复“同意，保留Base Layer的Speed，新增Focus Layer使用MoveX和MoveY，按照v2方案开始实现”，批准 v2 并授权立即执行。

- 用户明确同意 v3 并授权立即在 Goblin 主树中覆盖三个变量，保留通用子树默认值。

- 用户明确同意 v4 并授权开始实现，初始权重为静止 50%、左右 36%、前后 14%。

- 用户要求去除徘徊节点的 Face 逻辑，在行为树调用 FaceTargetAction 并直接实现，批准 v5。

- 用户明确批准并授权实施 v6，1.5 米触发后退、2.5 米结束，连续超距 2 秒退出，返回即取消。

- 用户在 task-close 问答中明确选择“确认验收，归档并提交”，并确认“保留当前资源的 3 秒，同步归档记录”。此决定替代 v6 最初的 2 秒退出延时。

## 已确认方案

以 v6 及验收时确认的 3 秒退出延时为准，保留 v5 独立转向和四向移动，保留基础层 Speed，加入 Focus 双参数覆盖层。

## 修改范围

敌人移动接口、行为树节点、通用外部树和 Goblin 主树。包含 Goblin 四向动画接入，限定于 Focus 步行。

## 非目标

不增加攻击、群体包围、寻路系统或其他敌人的实际接入。

## 实现约束

保留双树职责、手动 Tick 和运动优先级。通过 Behavior Tree Reference 引用，不增加运行组件。

## 验收标准

玩家站定时可见变向和停顿。距离不超过 1.5 米时只后退，达到 2.5 米后恢复决策。超过 8 米连续 3 秒返回主树，期间回到范围内取消退出。丢失目标或被技能打断时无残留输入。不同引用可独立调参。

## 执行计划

### T1 通用徘徊行为

- [x] 基于锁定移动接口和现有节点基类，补充 EnemyCharacter 局部移动接口、通用动作节点及外部树。无前置开发依赖。完成时支持独立参数、分段移动和中断清理。

### T2 Goblin 接入

- [x] 依赖 T1。在 SearchAndFaceTarget 中引用子树并统一追击停止距离。完成时满足距离切换和技能优先级要求。

### T3 Focus 步行动画

- [x] 可与 T1 独立准备。Goblin.controller 保留 Base Layer 的 Speed，新增全身 Override 层 Focus。用 MoveX、MoveY 作为 2D Simple Directional 参数，中心待机，四向步行混合出斜向。核对并按现有资源流程准备左、右、后片段。参考 [Unity 二维混合](https://docs.unity3d.com/6000.0/Documentation/Manual/BlendTree-2DBlending.html) 和 [动画层](https://docs.unity3d.com/6000.0/Documentation/Manual/AnimationLayers.html)。
- AnimationModule 通过 Context.IsFocus、MoveInput 和步态驱动局部左右、前后参数及层权重，使用现有 AnimatorControllerPlayable。只对支持该层与参数的控制器启用，退出、禁用和重置后清理。保留上层动作混合和其他控制器。完成时方向与步伐匹配，进入退出平滑，普通追击和技能正常。

## 当前进度

T1～T3 和后续调整已完成，用户已确认验收。

## 实际变更

- [CombatStrafe 子树](../../../Assets/CombatConfigs/@CommonBehaviours/CombatStrafe.asset) 先检查目标，再运行 [CombatStrafeAction](../../../Assets/Scripts/GamePlay/BattleSystem/EntitySystem/Entity/Implementations/Combat/BehaviourTreeNode/TaskNode/CombatStrafeAction.cs)。当前节点从 Global.Get<BattleManager>().TickDeltaTime 获取模拟步长，EnemyCharacter 提供局部步行输入。每次停顿后重新设置 WALK，避免待机状态下无法起步。
- 主树 MoveToTargetAction 的 stoppingDistance 统一作为进入距离，Goblin 设为 2 米。抵达后接 Behavior Tree Reference。子树最终暴露 11 个 Strafe 前缀共享变量，其他主树可覆盖距离、移动和暂停时长、暂停及转向概率、前后倾向。
- [Goblin.controller](../../../Assets/CombatConfigs/CharacterConfigs/Goblin/Goblin.controller) 新增 Focus 层和 MoveX、MoveY。左、右、后移使用从 FBX 提取的独立循环片段。[AnimationModule](../../../Assets/Scripts/GamePlay/BattleSystem/EntitySystem/Entity/Modules/Animation/AnimationModule.cs) 在模拟评估前更新参数和权重。

### v3 Goblin 主树覆盖（已实现）

用户反馈每段移动太短、变化过快。仅在 Goblin 主树用同名同类型变量覆盖 StrafeMoveDuration 为 (1.8, 2.8)、StrafeReverseChance 为 0.55、StrafePauseChance 为 0.2，保留共享树默认值。步速 1 米/秒时无阻挡每段约 1.8～2.8 米。受阻提前换向、距离修正和技能打断保持原逻辑。当前工作区已直接读取 BattleManager 步长。

### v4 四向徘徊（已实现）

仅在徘徊逻辑中限制为前后左右四向或静止。进入和每段结束时选择一次，Goblin 常规距离下静止 50%、左右各 18%、前进 8%、后退 6%。静止和侧移均为 1.8～2.8 秒，前后动作限于 1.5～2.4 米范围，到边界停止并观察。贴近不退，拉远时正向靠近至 2 米，超过 3 米恢复追击。静止时持续朝向玩家，距离变化和打断仍即时处理。保留同向连续移动后偏向折返的机制。复用现有共享参数，暂停概率改为每次决策时的静止概率，前后概率按移动条件计算。只调整通用动作节点和 Goblin 主树覆盖，保留通用树资源默认值和 Animator。

主树覆盖 StrafePauseChance 为 0.5、StrafePauseDuration 为 (1.8, 2.8)，在已选择移动的前提下 StrafeForwardChance 为 0.16、StrafeBackwardChance 为 0.12。沿用 v3 的移动时长和侧移反向概率。

### v5 转向分支（已实现）

通用子树校验目标后用 ParallelComplete 并行运行 CombatStrafeAction 和 UntilFailure 下的 FaceTargetAction。转向沿用主树的 0 度容差，关闭 Instant，避免对准后在同一 Tick 内重复执行。移除原先 35 度停步判断，转身不暂停徘徊计时。主树和所有共享变量保持不变。

### v6 距离控制（已实现）

近身仅后退，受阻停 0.3 秒后重试，不侧移。StrafeCloseDistance 为 1.5 米，StrafeRetreatEndDistance 为 2.5 米，StrafeExitDelay 最终为 3 秒。超出 8 米停步观察，连续 3 秒后成功退出，回到范围内清零。目标失效立即失败。保留技能和跟踪范围的中断。将步态判断与追击放入同一顺序节点，限制步态中断范围。

## 阻塞与待确认事项

暂无。

## 下一步操作

无待实现事项。后续实战可观察贴身、受阻、技能打断与超距折返时的移动和脚步。

## 验证与审查结果

归档核对了移动接口、动画层、徘徊节点、主树引用及三个循环动画的资源引用和元数据。Goblin 当前未覆盖子树变量。共享树的 StrafeExitDelay 和节点绑定值均为 3 秒，新建动作的代码初值为 2 秒。此前 v3 和 v4 的主树覆盖及抽样结果仅代表当时版本。未以最终 3 秒配置重跑计时或实战。

v6 初版编译通过。Unity 回读共享变量，确认后退在 1.5 米触发，2.49 米仍保持，2.5 米解除。退出计时方法在 30、60、120 Hz 分别用 60、120、240 步。临时预览使用主树追击分支副本并替换为可控条件和等待节点，重现并排除 5 米步态判断中断徘徊。返回清零已检查代码，未实战验证碰撞、技能中断及超距折返。


v5 Unity 编译通过，已回读并行分支和转向设置，未进入战斗验证。


v4 编译通过。按回读参数对 ChooseSegment 分别抽样 10 万次，2 米处静止 49967、左右 36150、前后 13883 次，1.4 米处只有静止与侧移，无斜向。仅验证决策分布，未在战斗中验证实际时间占比或中断。通用子树文件哈希未变，主树仅变量有变化。

v3 已通过 Unity CLI 回读主树的三项覆盖值，共享子树文件哈希未变，默认值仍为 (0.7, 1.4)、0.7、0.3。控制台无新增错误或警告。未进入播放模式验证实战节奏。

Unity 编译通过。回读主树引用和子树共享变量，临时预览场景中验证待机、四个正方向及四个斜方向的片段权重，斜向各为 0.5。未进入战斗播放模式，实战节奏、足部滑动和运行中断尚未验证。

## 文档影响

已同步敌人锁定移动设计、最终退出时长与归档链接。
