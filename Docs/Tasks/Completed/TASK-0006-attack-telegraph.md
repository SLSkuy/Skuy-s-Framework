# TASK-0006 技能预警显示

## 状态

Completed，v7 圆形、矩形预警及填充动画已验收。

## v7 技能预警显示

用户负责具体技能编排。通过动作编辑器的「添加效果 → 技能预警」选择圆形或矩形，调整片段时段和尺寸。外框始终标出完整范围，内部按片段进度线性填充。攻击判定和伤害逻辑保持不变。

### 审批记录

- 用户回复“确认 v7 方案，开始执行”，批准 v7 并授权实施。
- 实施中用户要求“不需要椭圆预警范围了，继续，预警范围需要有对应的填充动画效果”。最终仅保留圆形和矩形。椭圆图未导入项目，箭头已移除。

- 用户明确回复「验收通过，提交所有文件」，确认验收并授权提交当前仓库全部改动。

### 已确认方案与实际变更

- [圆形预制体](../../../Assets/Prefabs/VFX/CircleWarning.prefab) 以圆心定位，半径以米为单位。内部圆盘由中心向外展开。[矩形预制体](../../../Assets/Prefabs/VFX/RectangleWarning.prefab) 从近端中点向前延伸，填充保持宽度不变，只增加长度。
- 生图模型生成的[透明外框贴图](../../../Assets/Art/Textures/AttackWarning)、[共享材质](../../../Assets/Art/Materials/AttackWarning)与[圆盘网格](../../../Assets/Art/Meshes/AttackWarning/WarningDisc.asset) 分目录存放。按外框留白调整了贴图比例。填充使用半透明实体面，避免缩放空心轮廓。已移除原有运行时材质创建逻辑及无引用的 v6 着色器。
- [效果与执行器](../../../Assets/Scripts/GamePlay/BattleSystem/EntitySystem/Entity/Implementations/Action/ActionEffect/Warning/) 分为 CircleWarning 和 RectangleWarning 两组，公共逻辑负责定位、跟随、锁定及回收。复用工作区已有的 VFX 收集规则和 InstantiateManager，资源地址为 VFX_CircleWarning、VFX_RectangleWarning。AttackWarningVFX 提供 SetSize、SetPose、SetProgress 和 IPoolable.Reset。
- [时间轴](../../../Assets/Scripts/Editor/BattleSystem/Ability/ActionTimelineView.cs) 统一预警轨道。[详情](../../../Assets/Scripts/Editor/BattleSystem/Ability/ActionDetailsView.cs) 按类型显示半径或宽长，定位默认折叠。切换类型替换效果并保留 ID、区间和公共参数，以原直径或宽度换算新尺寸。
- [动作窗口](../../../Assets/Scripts/Editor/BattleSystem/Ability/ActionEditorWindow.cs) 在独立预览环境使用相同预制体和显示组件，按播放头采样。需要目标时可编辑模拟目标坐标。预览不依赖战斗对象池。显示组件不参与命中判定。

### 文档影响

- 归档时确认预警组件已改名为 AttackWarningVFX，朝向基于 EntityCharacter.MeshRotation。原 v6 材质生成方案已移除。下方历史记录只供追溯。
- 工作区另含 Goblin 1009 的矩形预警 [0, 28) 和 1011 的圆形预警 [0, 37)，后者半径 2.2 米，在第 20 Tick 固定。具体编排由用户负责。旧配置残留的 faceTarget 字段当前代码不读取。
- 本次按用户要求一并提交 WaitTickAction 与公共行为树目录改名，修复 TASK-0005 的子树链接。文档索引按目录组织，无需新增任务条目。

### 进度与验证

- 资源、执行器、编辑器和时间轴预览已实现。实现阶段 Unity CLI 编译通过，控制台 0 错误、9 警告。未发现已保存的 v6 预警片段。
- 临时动作窗口同时采样两种预警的 [10, 30) 区间。第 10 步填充隐藏，第 20 步填充一半，第 25 步回拖到第 15 步从 75% 退至 25%。第 30 步两个实例均隐藏。直接调用池重置接口后缩放归一，填充隐藏。
- 离屏渲染确认两种预制体在 0%、50%、100% 的着色面积依次增加。未进入实战验证 YooAsset 加载、对象池重复借还及目标失效，未手动验证编辑器主题、形状切换与撤销。本次归档未对后续工作区调整重新运行 Unity。

<details>
<summary>历史方案 v6（已由 v7 替代）</summary>

## 任务目标

让玩家在地面看清技能提示的范围、方向和时间进度。提供一种可复用的持续预警效果。用户在现有动作时间轴上配置起止事件和显示参数，对应的效果执行器负责让范围出现、更新和消失。

例如，用户放置一个持续 30 个模拟步（Tick）的前向矩形。开始时显示完整轮廓，内部从近端向前填充，结束时移除。若第 10 步动作被打断，矩形立即消失。之后是否接圆圈、何时造成伤害，都由具体技能的编排和战斗逻辑决定。

## 参考文档

- [技能中断与收尾 ADR-0002](../../Decisions/ADR-0002-skill-interruption-ownership.md)、[Goblin 双树](../../Design/goblin-dash-attack.md)、[敌人技能编辑与试放](../../Design/enemy-skill-editor.md)
- [SkillModule](../../../Assets/Scripts/GamePlay/BattleSystem/EntitySystem/Entity/Modules/Combat/Skill/SkillModule.cs)、[ActionModule](../../../Assets/Scripts/GamePlay/BattleSystem/EntitySystem/Entity/Modules/Combat/Action/ActionModule.cs)、[扇形判定](../../../Assets/Scripts/GamePlay/BattleSystem/EntitySystem/Entity/Implementations/Action/ActionEffect/Attack/SectorAttackEffect/SectorAttackExecutor.cs)
- [技能树](../../../Assets/CombatConfigs/CharacterConfigs/Goblin/SkillBehaviours/DashAttack.asset)、[收尾配置](../../../Assets/CombatConfigs/CharacterConfigs/Goblin/ActionConfigs/1011_DashAttackEnd/DashAttackEnd.asset)、[项目约定](../../../.agents/rules/project-conventions.md)
- [动作配置](../../../Assets/Scripts/GamePlay/BattleSystem/EntitySystem/Entity/Modules/Combat/Action/Config/ActionConfig.cs)、[动作执行](../../../Assets/Scripts/GamePlay/BattleSystem/EntitySystem/Entity/Modules/Combat/Action/ActionExecution.cs)、[动作时间轴](../../../Assets/Scripts/GamePlay/BattleSystem/EntitySystem/Entity/Modules/Combat/Action/Track/ActionTrack.cs)、[动作编辑器](../../../Assets/Scripts/Editor/BattleSystem/Ability/ActionEditorWindow.cs)、[编辑器规范](../../../.agents/rules/editor-tools.md)

## 调研与现状分析

[ActionEffect](../../../Assets/Scripts/GamePlay/BattleSystem/EntitySystem/Entity/Modules/Combat/Action/ActionEffectExecutor/ActionEffect.cs) 已有启用状态和效果区间。ActionTrack 根据持续效果的区间生成 Start 和 Stop，同一 Tick 先停旧效果再开新效果。ActionExecution 为每个启用的效果条目创建执行器，派发启停事件，逐步更新活跃效果，重置时停止仍活跃的效果。ActionModule 解绑时也会停止当前动作。

建议复用现有时间轴和[执行器接口](../../../Assets/Scripts/GamePlay/BattleSystem/EntitySystem/Entity/Modules/Combat/Action/ActionEffectExecutor/BaseActionEffectExecutor.cs)。配置一次起止区间即可得到对应事件，无需再填一套时间或事件 ID。整次技能的中断和收尾仍遵循 ADR-0002。

### v6 显示方案（已批准）

| 谁负责 | 具体职责 |
| --- | --- |
| 用户 | 决定哪些动作添加预警、每段起止、组合顺序和参数，负责让提示与实际技能相符。 |
| 预警效果配置 | 只保存起止区间与显示参数。多个片段可使用同一种效果，各自填写样式。 |
| 预警效果执行器 | 持有本段的显示实例，管理创建、更新和回收。保存本次显示需要的位置、朝向与进度。 |
| 显示组件与材质 | 按传入参数绘制地面图形。只响应执行器调用，不监听技能事件，不自行倒计时销毁。 |

#### 可配置的显示参数

- **范围**。圆形填半径，椭圆填两轴全长，矩形和箭头填宽度与长度，单位为米。圆和椭圆以中心定位，矩形和箭头从近端中点向前延伸。
- **位置与朝向**。以施放者或本次锁定目标的脚下为基准，支持局部偏移。方向取施放者前方或指向目标，可加水平旋转偏移。
- **位置更新**。沿用 v5 的开始即固定、持续跟随、跟随后固定。最后一种按片段内的相对 Tick 保存显示位置和朝向。固定只影响画面。
- **样式**。半透明底色、边界颜色和线宽、虚实线、可选进度填充。建议圆和椭圆从中心向外填充，矩形和箭头从近端向远端填充。轮廓始终表示完整范围，填充只表示本段显示进度。

#### 一次预警如何运行

1. **开始**。StartEffect 读取本段配置和动作上下文，解析显示位置，取得独立实例并立即画出轮廓。缺少必需目标、尺寸无效或显示资源不可用时跳过本次显示。
2. **持续**。Tick 根据已走过的模拟步数和片段总步数更新填充比例，按配置更新位置和朝向。需要跟随的目标失效时释放本段显示，不自动换目标。已经固定的图形保持原位。
3. **结束**。StopEffect 统一释放实例，清空引用和本段状态。正常结束、中断和动作重置都走这条路径。提前释放后再次停止也应安全。填充到头不触发攻击，也不另行决定回收时机。

## 审批记录

- v1～v4 未生效。v5 用户回复“确认，暂时不开始，只更新方案状态”，批准原 T1～T3，含 Goblin 编排与锁定圆心判定。
- v6 用户要求“预警范围的生命周期由对应的效果执行器管理”“预警效果的编排由我自行实现”“任务只专注于实现技能预警的显示”。范围已明确，具体显示参数和实现步骤为本轮建议。
- 方案批准：用户回复“确认 v6 方案”，覆盖显示方案和 T1～T3。
- 执行授权：同一条消息明确要求“开始执行”。尚未验收。

## 已确认方案

用户已明确 v6 的职责分工。预警效果配置起止事件和样式等显示参数，执行器管理对应范围，用户自行编排。此前批准的 v5 仅供追溯。

## 修改范围

v6 拟新增持续型 AttackWarningEffect、对应执行器、地面显示组件和必要的材质或着色器资源。在 ActionModule 注册执行器，复用现有动作编辑器的效果发现和字段展示能力。首版面向本地平地。

## 非目标

- 不代为编排或修改 Goblin 等具体技能，不写入动作资源，不指定技能的预警时序或组合。
- 不绑定攻击效果 ID，不共享或改写攻击落点，不调整索敌、吸附、碰撞、伤害、命中时机或次数。显示失败或提前消失不取消攻击。
- 不改技能树、SkillModule、时间轴调度和动画播放。不扩展专用编辑器、预览或攻击关联校验。不做网络同步和复杂地形投射。

## 实现约束

静态配置不持有运行实例。每个执行器只操作自己的图形，同一角色的重叠片段和不同角色的同类预警互不覆盖。复用实例时重置颜色、尺寸、位置和进度。无预警的动作保持原有行为。

## 验收标准

- 通过已有时间轴可配置起止区间和显示参数，无需引用攻击。四种图形的尺寸、基准点、朝向、轮廓与填充符合配置。
- 在区间内显示，结束边界移除。固定、跟随和跟随后固定按配置运行。关闭填充时仍显示完整范围。
- 两段重叠时停止其中一段，另一段继续显示。同一 Tick 切换、动作中断、重置、解绑和再次施放均无残影或旧进度。
- 目标失效和资源缺失仅影响相应显示。验收以显示行为为准，无需完成具体技能编排或命中验证。

## 执行计划

### T1 接入持续预警效果

- [x] 依据 ActionEffect 和现有执行器接口增加静态配置与执行器，在 ActionModule 注册。完成时每个片段都能独立响应开始、更新和停止。

### T2 绘制地面范围

- [x] 依赖 T1 的显示参数。在显示组件和材质资源中实现四种形状、轮廓与填充。完成时给定位置、尺寸、朝向和进度即可绘制，无需读取技能或攻击数据。

### T3 完成显示更新与回收

- [x] 依赖 T1、T2。在预警执行器中接入位置更新、显示进度和统一释放路径。完成时满足上述验收标准，交付可供用户自行编排的预警效果。

## 当前进度

v6 T1～T3 已实现，待用户验收。

## 实际变更

- [AttackWarningEffect](../../../Assets/Scripts/GamePlay/BattleSystem/EntitySystem/Entity/Implementations/Action/ActionEffect/Warning/AttackWarningEffect.cs) 提供显示配置，ActionModule 注册 [AttackWarningExecutor](../../../Assets/Scripts/GamePlay/BattleSystem/EntitySystem/Entity/Implementations/Action/ActionEffect/Warning/AttackWarningExecutor.cs)。
- `AttackWarningView` 使用内置 Quad 和 `AttackWarning.shader` 绘制。每段独立创建材质和无碰撞平面，停止时先隐藏再销毁。平面默认抬高 0.02 米。
- 复用现有编辑器自动生成的字段。未改技能编排、攻击判定、行为树和编辑器。

## 阻塞与待确认事项

无待确认的方案变更。具体技能使用哪些片段由用户自行决定。

## 下一步操作

待验收。可在动作时间轴添加 AttackWarningEffect，设置持续区间和显示参数。实际效果在运行时显示，编辑器不新增预览。

## 验证与审查结果

Unity CLI 已刷新资源并生成元数据，脚本编译通过，当前控制台 0 错误、33 警告。已确认时间轴类型筛选能发现 AttackWarningEffect，内置 Quad 可加载，着色器受支持且无编译错误。四种形状均在离屏绘制中输出像素，圆和椭圆使用相同宽高，未验证非等轴比例。

已静态核对启停和重置路径。未进入 Play Mode，未验证实际编辑器字段布局、战斗视角下的尺寸与配色、跟随锁定、多实例重叠和中断清理。

## 文档影响

仅修订 TASK-0006。现有设计和 ADR 不变。下方历史记录中的技能编号、参数和攻击改动均不构成 v6 要求。

<details>
<summary>历史审批依据 · v5 原方案及修改范围（未实施）</summary>

当前技能表和主树使用技能 1000。技能树先对准，再执行 1009、循环 1010，最后按距离和朝向选择 1011 或 1012。旧设计中的 1018～1021 与资源不一致，本文按资源分析，暂不修改既有设计。

只有 1011 的效果 3 配置了攻击。按 60 Hz 模拟，动作开始约 0.62 秒后进入判定区间 [37, 41)。攻击柱体半径 2.2 米、高 2 米、圆心在角色前方 1.6 米。前段有吸附，动画也会产生位移。判定逐拍使用角色当前位置、旋转和受击盒中心。把起手位置画成最终落点会失真。

- [Epic Gameplay Cues](https://dev.epicgames.com/documentation/unreal-engine/gameplay-attributes-and-gameplay-effects-for-the-gameplay-ability-system-in-unreal-engine?application_version=5.2) 将持续表现的启用、维持和移除分开。这里沿用技能已有的生命周期，不另建全局调度。
- [Riot 的战斗可读性原则](https://www.leagueoflegends.com/en-us/news/dev/clarity-in-league/) 强调显示范围与判定相符，提示强度匹配威胁。冲刺路径没有攻击判定，避免整条涂成伤害区。
- [激战 2 的定时炸弹](https://wiki.guildwars2.com/wiki/Sabetha) 用跟随玩家的范围和逐渐填满的圆区分位置与倒计时。可借鉴外轮廓表达范围、内部变化表达时间的做法。

### 方案 v5（已批准，尚未实施）

用户已验证现有编辑器能在一个动作中重复播放动画，取消嵌套方案。现有 [ActionTimelineView](../../../Assets/Scripts/Editor/BattleSystem/Ability/ActionTimelineView.cs) 会查找可序列化且提供无参构造的 ActionEffect 类型。ActionExecution 已按 Tick 启停效果，并在动作中断时停止活跃效果。建议添加一种 AttackWarningEffect，在 ActionModule 注册执行器，复用时间轴片段和已有收尾路径。独立显示组件只负责画图和回收，行为树与 SkillModule 不增设预警逻辑。

#### 编辑配置

| 配置 | 规则 |
| --- | --- |
| 显示时段 | 拖动片段设置起止 Tick。复用动作进度，避免另设计时器。 |
| 形状 | 圆形用半径，椭圆用长短轴尺寸，矩形和箭头用长宽，可选取起始目标距离作为长度。只显示相关字段。 |
| 位置 | 施放者脚下或本次锁定目标脚下，可设置局部偏移。圆和椭圆以中心定位，矩形和箭头从近端中点向前延伸。 |
| 朝向 | 施放者前方或指向目标，可设置水平旋转偏移。圆形无需配置朝向。 |
| 更新 | 开始即固定、持续跟随、跟随后锁定。锁定时间相对预警片段开始计算，锁定时保存世界位置与朝向。 |
| 表现 | 半透明底色、清晰边界、按时间填充。锁定时轮廓从虚线变为实线。 |
| 对应攻击 | 可选同动作的攻击效果 ID。首版仅对接 Goblin 所用的 360° 扇形攻击，读取其半径和判定时段。纯提示无需绑定。 |

#### 预警与命中

- 在本次动作中按执行编号和效果 ID 关联落点。战斗逻辑采样并保存位置，绘制和对应攻击共享同一圆心。即使显示资源缺失也应正常判定。既有未绑定攻击维持原规则。
- 关联的 1011 效果 3 使用锁定位置替换原有前向偏移。目标在锁定前失效则取消本圈和对应判定，锁定后不再换人或追踪。编辑器提示无效引用、锁定晚于判定和显示时段未覆盖判定等错误。
- 椭圆、箭头和冲刺矩形仅做提示。首版不增加新伤害形状。

#### Goblin 单人原型

| 阶段 | 行为 |
| --- | --- |
| 1009 起手 [0, 23) | 对准后沿起手朝向显示固定矩形，宽暂定 2 米，长度取起手到目标的水平距离。沿冲刺方向填充，表示冲刺意图，路径不造成伤害。 |
| 1009 第 23 Tick 至 1010 结束 | 首次前移前移除矩形。保留原动画和循环逻辑，冲刺中不重播。 |
| 1011 [0, 12) | 半径 2.2 米的圆圈跟随本次锁定玩家脚底，显示虚线边框。 |
| 1011 第 12 Tick | 采样一次玩家脚下的世界坐标并锁定。边框变实，内部填充到首次攻击判定。 |
| 1011 [37, 41) | 在同一固定圆心按原攻击高度、半径和时段判定。每个目标最多命中一次，窗口结束后无论命中与否均移除圆圈。 |
| 1012 落空 | 不产生圆圈和攻击判定。 |

[起手动画位移](../../../Assets/CombatConfigs/CharacterConfigs/Goblin/ActionConfigs/1009_DashAttackStart/Goblin_Ani_Attack_05_Start_Motion.asset) 在采样 22 时后移约 0.34 米，采样 23 开始前移，到采样 43 已累计向前约 2.44 米。矩形按前移时机收起，不等到 1010。冲刺可提前转收尾，矩形远端不承诺实际停点。

默认保留原攻击半径和伤害时机。以 60 Hz 计，跟随 0.20 秒，锁定后约 0.42 秒首次判定。[桃金娘配置](../../../Assets/CombatConfigs/CharacterConfigs/桃金娘/MyrtleEntitiyConfig.asset) 跑速为 4.25 米/秒，理想情况下这段时间能跑约 1.77 米，普通跑步从圆心出不去。建议原型先用闪避躲圈。若希望只靠跑步躲开，可将该攻击半径改为 1.4 米，保留相同节奏。参数均为试调建议。

#### 审批记录

- 需求澄清：用户要求仅做攻击预警，纳入 ActionEffect 时间轴，支持多种形状、施放者脚下和当前锁定目标，取消动作嵌套。沿用上文单人 Goblin 两阶段需求。
- 方案批准：用户在 v5 审批问题中回复“确认，暂时不开始，只更新方案状态”。批准范围为本文 v5 的 T1～T3，包括 1011 按锁定圆心判定。
- 执行授权：用户明确暂不开始，等待另行通知。
- 验收或取消：未发生。

#### 已确认方案

v5 原方案。使用单一 AttackWarningEffect 编排四种形状、两种位置来源和三种跟随方式。Goblin 起手显示矩形，收尾圆圈跟随玩家 0.2 秒后固定，实际攻击使用同一圆心。其他试调参数沿用上文建议，用户未单独指定半径。

#### 修改范围

动作预警配置与执行器、范围显示和材质、现有动作编辑器的字段与预览、圆形攻击落点、Goblin 1009 和 1011。先覆盖本地平地。

#### 非目标

不改动画重复播放、动作嵌套、技能表、SkillModule、行为树、1010 循环、吸附及伤害数值。不做多人、远端同步、复杂地形投射、通用技能范围编辑器或新增攻击形状。

#### 实现约束

- 动作配置只存静态参数，运行状态限于本次动作。中断、禁用、复位和再次施放时清理旧状态。
- 只改变明确绑定的攻击落点，不由表现对象触发伤害。普通动作无预警时维持现有逻辑。

#### 验收标准

- 时间轴可添加、移动和调整预警片段，切换四种形状、两种位置来源及三种跟随方式。预览可辨认形状和尺寸，真实目标跟随在试放中核对。
- Goblin 起手出现一次矩形，前移前消失。1011 圆圈先跟随玩家再固定，锁定后圈外躲开，圈内最多命中一次。判定结束无论命中与否均清理，1012 无圈。
- 中断、复位、目标失效和连续施放不留残影或旧落点。未绑定攻击不受影响。

#### 执行计划

### T1 动作内预警与落点

- [ ] 依赖方案批准。依据现有 ActionEffect 生命周期，增加配置、执行器与动作内落点，接入指定圆形攻击。完成时锁定位置独立于表现，并随动作清理。

### T2 显示与编辑器

- [ ] 依赖 T1 的配置约定。实现四种形状及进度显示，在现有动作编辑器增加中文字段、校验与形状预览。完成时可直接在时间轴配置和调整预警。

### T3 Goblin 接入

- [ ] 依赖 T1、T2。配置 1009、1011，核对冲刺、跟随、锁定、伤害与中断，记录可观察结果和限制。

</details>

</details>
