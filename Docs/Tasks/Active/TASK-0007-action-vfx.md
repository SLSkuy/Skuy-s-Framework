# TASK-0007 Action 瞬时特效播放

## 状态

Draft，v3 待整版批准。汇总前两轮需求答复，替代未获批的 v1、v2。

## 任务目标

同一次 Action 可在多个时间点从施放者本体触发刀光、震地等一次性视觉效果，同一时刻允许叠加。瞬时指只触发一次，画面可持续多帧。

## 参考文档

- [Action 调度与注册](../../../Assets/Scripts/GamePlay/BattleSystem/EntitySystem/Entity/Modules/Combat/Action/)、[攻击预警实现](../../../Assets/Scripts/GamePlay/BattleSystem/EntitySystem/Entity/Implementations/Action/ActionEffect/Warning/)、[动作编辑器](../../../Assets/Scripts/Editor/BattleSystem/Ability/)
- [实例池](../../../Assets/Scripts/Framework/SubSystems/Instantiation/)、[预警任务](../Completed/TASK-0006-attack-telegraph.md)、[技能中断归属](../../Decisions/ADR-0002-skill-interruption-ownership.md)
- [UE 动画通知](https://dev.epicgames.com/documentation/en-us/unreal-engine/animation-notifies-in-unreal-engine)、Unity [IsAlive](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/ParticleSystem.IsAlive.html) 和 [Simulate](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/ParticleSystem.Simulate.html)

## 调研与现状分析

ActionTrack 支持瞬时和区间事件。IsInstant 不会收到结束通知，无法在释放期间响应打断。ActionExecution 对片段到期与动作重置都调用 StopEffect()，现有 endPolicy 仅展示和保存。WeaponAnchor 和编辑器预览武器挂点可复用。ResGroup.VFX 要求 IPoolable。

项目已安装 Visual Effect Graph 17.7.0。Unity 的 [aliveParticleCount](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/VFX.VisualEffect-aliveParticleCount.html) 可能因 GPU 回读延迟而滞后，不能用单帧零粒子判断结束。包内 VisualEffectControlTrackMixerBehaviour 通过重置和[步进模拟](https://docs.unity3d.com/cn/6000.0/ScriptReference/VFX.VisualEffect.Simulate.html)处理时间轴采样。项目动作窗口已有 AnimationClipPlayable 采样用例。

### v3 候选方案

1. PlayVfxEffect 使用已有区间 [开始, 结束)，起点只播放一次，区间控制跟随与中断。每条记录一个 VFX 预制体，允许同 Tick 多条。总寿命从开始播放时算起，片段结束不重播、不重新计时。
2. 参考 UE 动画通知，选择角色根位置配 MeshRotation 或当前 WeaponAnchor，叠加局部位置、旋转和等比缩放。可选仅生成时采样或区间内跟随。武器火焰跟随武器，独立刀光可跟随角色或固定，震地可固定。武器缺失跳过，跟随期间换武器则清理对应实例。武器位姿在动画更新后同步。
3. 在 ActionExecution 区分轨道 Stop 事件与提前 Reset。拟增可选结束通知接口，旧执行器沿用原调用。区间内打断或重置一律回收。自然到达右边界时，WithSkill 在本类型显示为“随片段结束”并回收，Independent 解除跟随，冻结最后世界位姿，自行播完。此处不订阅整棵技能树的结束事件。
4. 例如区间 [8,14)，实例总寿命 10 Tick。第 11 Tick 打断立即清理。正常到第 14 Tick 时同步策略清理，独立策略剩余 4 Tick，第 16 Tick 打断不影响已脱离实例。若第 12 Tick 已自行播完，后续结束通知不得影响复用同一池对象的新实例。用每次借用的有效标识防止重复回收。
5. 复用 ResGroup.VFX 和 Global.Release。预制体根组件 ActionVfx 管理播放、结束与池化复位。纯非循环粒子默认用 IsAlive 检查所有子系统。含 VFX Graph、单段 AnimationClip 或二者与粒子的组合时，在预制体指定总时长（秒），覆盖全部尾效。回池清空粒子、重置图和动画、解除绑定。资源错误只跳过当前条目并提示。
6. 动作编辑器沿用独立预览场景，按开始 Tick 换算已播秒数，前进增量采样，回拖重建。涉及移动发射轨迹时逐步采样挂点，独立尾段保持脱离位姿。支持 ParticleSystem、VFX Graph、AnimationClip 和组合预览。
7. 独立实例可跨越 Action 结束，运行时继续播完。编辑器不延长动作轴。若起点时间加预制体总时长超过动作时长，提示对应片段及超出时间。自动寿命粒子按预览模拟到动作末尾时是否仍存活提示。随片段结束的实例不报此提示。
8. 拟用单段 AnimationClip 驱动独立弧形刀光，搭配粒子火星，按角色局部位姿生成并独立消散。武器火焰拟用 VFX Graph，跟随 WeaponAnchor 并随片段结束。两个示例共同覆盖三类表现，提供可选预制体，不写入现有 Action。

## 审批记录

- 第一轮答复确认武器跟随、独立预制体、释放区间、中断清理和多种表现资源。
- 第二轮答复确认脱离后不受后续中断影响，超时仅编辑器提示，图和单段动画由预制体配置总时长，可混用粒子。要求三类预览及独立刀光、武器火焰示例。
- 方案批准：v3 待确认。
- 执行授权：待确认。
- 验收或取消：无。

## 已确认方案

两轮需求选择已记录，v3 整体方案尚未批准。

## 修改范围

拟新增 ActionEffect、执行器、可选结束通知及池化播放组件。修改 ActionModule 注册、ActionExecution 结束分派与动作编辑器。新增独立刀光和武器火焰预制体及配套美术资源。

## 非目标

Buff、持续开关、远程弹道、目标命中特效、沿武器轨迹实时生成拖尾、伤害判定、技能树及网络同步。不改现有角色动作编排。

## 实现约束

复用 ActionTrack、资源收集与实例池。保持预警及技能中断职责不变。实现时遵循项目 [C# 风格](../../../.agents/rules/coding-style.md)、[项目约定](../../../.agents/rules/project-conventions.md)、[编辑器规范](../../../.agents/rules/editor-tools.md)和[资源规范](../../../.agents/rules/unity-meta.md)。

## 验收标准

- 起点、同 Tick 多条、连续两次执行均按配置各播一次，禁用项不播。
- 角色和武器挂点正确。按 v3 第 4 项核对提前播完、区间内打断、自然到期和脱离后打断，旧预警行为不变。
- 子粒子尾部完整，重复借用无残留，缺失资源不阻断其他效果。
- 三类表现均可预览，前后拖动无重复或残留。两个示例可在动作窗口选择，独立刀光可调位置和朝向，武器火焰紧随武器。
- 独立余效跨越动作末尾时有编辑器提示，运行时完整播完。

## 执行计划

### T1 运行时

- [ ] 依赖方案批准和执行授权。修改 ActionExecution 和 ActionEffectExecutor 下的结束通知，在 ActionEffect 目录添加配置、执行器和实例组件，在 ActionModule 注册。完成条件为三类表现可按规则独立触发、定位和回收。

### T2 动作编辑器

- [ ] 依赖 T1 配置接口。修改 Ability 下的片段展示、详情和预览，完成资源选择、错误提示和按时间采样。

### T3 示例与核对

- [ ] 依赖 T1，预览核对依赖 T2。在 Assets/Prefabs/VFX 及对应美术目录制作独立刀光、武器火焰和配套资源，核对上述验收项并记录未验证内容。

## 当前进度

调研完成，尚未实施。

## 实际变更

仅新增本任务草案。

## 阻塞与待确认事项

需求问题已答复。T1 至 T3 待 v3 整版批准与执行授权。

## 下一步操作

获批后记录批准范围与执行授权，同步设计文档并按授权开始 T1。

## 验证与审查结果

已静态核对调度、预警、池化要求和编辑器。未运行 Unity，未验证视觉效果。

## 文档影响

确认后补充 Action 特效设计及预制体制作约定，并回链本任务。
