# TASK-0003 敌人技能编辑与试放

## 状态

Completed，v2 已验收归档。

## 任务目标

从现有实体配置中选择敌人，编辑技能表，在专用 Play Mode 场景对一组无输入的玩家靶子单次试放所选技能，观察技能树执行与实际受击。

## 参考文档

- [技能编辑器设计](../../Design/enemy-skill-editor.md)
- [Goblin 双树设计](../../Design/goblin-dash-attack.md)、[技能中断与收尾](../../Decisions/ADR-0002-skill-interruption-ownership.md)
- [编辑器界面规范](../../../.agents/rules/editor-tools.md)、[Unity 资源规范](../../../.agents/rules/unity-meta.md)
- [动作编辑器](../../../Assets/Scripts/Editor/BattleSystem/Ability/ActionEditorWindow.cs)、[实体表](../../../Assets/CombatConfigs/ResConfigs/EntityTable.asset)、[技能模块](../../../Assets/Scripts/GamePlay/BattleSystem/EntitySystem/Entity/Modules/Combat/Skill/SkillModule.cs)、[战斗管理](../../../Assets/Scripts/GamePlay/BattleSystem/BattleManager.cs)
- [Unity 启动场景](https://docs.unity.com/en-us/engine/6000.7/script-reference/unityeditor/scenemanagement/editorscenemanager/playmodestartscene)、[Behavior Designer 调试](https://opsive.com/support/documentation/behavior-designer/debugging/)

## 调研与现状分析

- 实体表已有 Goblin、Talulah 和玩家 Myrtle。Goblin 的主树和技能表当前都引用技能 1000，DashAttack 使用动作 1007、1008、1009 或 1010。旧设计中的 1018 等编号已与资源不符。Talulah 技能表为空，预制体未见明确的双树绑定。
- 敌人出生后自动启动主树，模拟依次推进主树、技能树和动作。技能在绑定时注册，运行中仅修改表不会重建注册。技能条件解释器尚未注册。普通战局依赖房间和网络，生成玩家会绑定输入。
- Behavior Designer 已有节点执行路径和断点。窗口补充每次请求跨技能与动作的结果，Game 视图展示实体。动作等待节点目前仅将拒绝转为失败，需保留拒绝码用于调试。

### 方案 v1

1. 在 Tools/BattleSystem/技能编辑器 增加与动作编辑器一致的 UI Toolkit 窗口。按实体表列出敌人，显示技能列表和详情，支持增删、修改 ID、名称、冷却和外部树引用。树内部仍用 Behavior Designer 编辑。
2. 窗口维护独立草稿，进入播放时带入，修改后提示尚未应用。空闲时“重新加载”用草稿快照重建预览实体及技能注册，重置站位、血量和冷却，保留本次会话记录。“保存到技能表”明确确认并支持撤销。切换实体或关闭时提示未保存改动。检查重复 ID、无效冷却、空树、未支持的启用条件与组件缺失。保留未编辑字段，改 ID 或删除时提示外部引用风险。
3. 临时设置 playModeStartScene 启动专用场景，恢复原启动设置，停止仅作用于本工具会话。场景含地面、灯光、观察相机和独立启动入口。复用框架资源、时间和 Simulator，跳过正常房间、联网、自动玩家与存档流程。测试入口只在编辑器生效。
4. 在出生前禁止测试敌人启动决策主树。保留技能树、动作、移动、受击和模拟更新。添加或移除一个真实玩家靶子，不绑定输入或相机跟随。按敌人朝向调整距离和方位，一键复位双方状态。释放时重新调用 SearchAndLockTarget，搜不到就显示失败，搜到后调用 TryCastSkill。保留技能自身条件与冷却，不套用主树释放分支。
5. 每次尝试单独记录技能、起始和当前目标距离、动作顺序、拒绝码、中断原因及技能终态。以执行编号匹配动作，区分内部接替与整次中断。使用实际事件，无法归因的树失败仅显示失败。

### 方案 v2

- 恢复 ActionModule 到本任务前的内容，其他非编辑器脚本不改。使用 Unity CLI 将主场景 [GameRoot] 复制到测试场景，保留 AppCore、GameCore 初始化与战斗数据，隔离调试快捷键并隐藏主菜单，保留测试地面和相机。主场景和已有角色资源不改。
- 正式 InitBattle 会生成本机玩家、注册输入并发出入场广播。离线时 RoomManager.SendGroupReliable 缺少服务端实例。预览跳过默认入场，集中在 Editor 内通过反射接入 BattleManager 的私有模拟和实体管理字段。复用 HostSimulationKernel 和 BattleEntityManager，一套模拟驱动所有角色，禁止远端加入，不开监听，不写测试玩家存档。
- 预设按敌人水平朝向计算。单靶沿用距离与方位。扇形从正前开始依次向左右展开。环绕以敌人为圆心等角分布。直线纵队沿指定方向依次排开。支持调整人数和相应的距离、角度或间距。检查重叠，复位还原整组，镜头覆盖所有角色。
- 每靶独立玩家 ID，不注册输入。沿用敌人真实索敌，等距时不强制选中间目标。记录实际锁定编号、距离与技能结果，不做逐靶伤害统计，不推断动作拒绝码。
- 清空已结束记录，保留执行中条目、事件订阅、技能冷却与战局。

## 审批记录

- 需求确认：本次对话两轮选项答复，确认技能编辑范围、单次释放、单靶、真实索敌、临时配置与执行记录。
- 方案批准：本次会话用户选择“批准 v1，现在开始实现”，覆盖 v1 全部五项。
- 执行授权：同次答复明确立即开始。用户随后补充“尽可能不要侵入非编辑器代码，继续”，工具逻辑集中在 Editor 目录。
- v2 批准与执行：本轮用户选择“批准 v2，按这个方案继续”，明确四个站位预设、简化记录、仅编辑器反射接入，撤回 v1 的 ActionModule 改动。
- 2026-12-30，用户在本次会话调用 `task-close`，确认“验收通过，归档并提交全部文件”。验收范围为 TASK-0003 v2。

## 已确认方案

v2 生效。未变的技能表草稿、启停、单次试放与无输入等约束沿用 v1，详见上文及[技能编辑器设计](../../Design/enemy-skill-editor.md)。

## 修改范围

窗口与试放逻辑位于 Assets/Scripts/Editor/BattleSystem/Skill，场景及网格材质位于 Assets/Scenes/Dev。运行时目录无改动。

## 非目标

不重做节点编辑器，不运行自主决策，不扩展条件解释器，不修改现有角色资源、技能编号、主树引用、正式场景或联机规则。技能表草稿只隔离表字段，外部树资产的独立编辑仍由 Behavior Designer 管理。

## 实现约束

保留 ADR-0002 的手动推进与收尾语义。正式对局不启用调试分支。只通过 Unity CLI 操作编辑器，资源元数据交由 Unity 生成。

## 验收标准

- 启停不替换用户的编辑场景或遗留启动覆盖，普通 Play Mode 不受工具接管。
- 编辑与播放期间均可调表，重载后新配置实际生效。未确认保存不改原表，保存只针对目标技能表。
- 主树不自主运行，靶子无输入，受击走原流程。能调站位、复位并重复试放，未搜到目标时不启动技能。
- 记录显示实际锁定、距离、技能拒绝和终态。清空已结束记录不打断本次试放。支持四个站位预设，运行时脚本无差异。

## 执行计划

### T1 编辑窗口与草稿

- [x] 参照实体表和动作编辑器新增窗口、校验和保存流程。无前置依赖。以能编辑并隔离临时改动为完成条件。

### T2 独立场景与模拟

- [x] 根据 T1 选项创建专用场景和调试入口，接入战斗管理与实体注册。以启动、关闭、主树隔离、单靶和复位可用为完成条件。

### T3 试放与记录

- [x] 依赖 T1、T2，在窗口和必要的战斗模块接入重载、索敌、释放、动作与技能事件。以验收标准中的执行反馈可观察为完成条件。

### T4 本地战局接入

- [x] 基于 T2 和主场景根节点，恢复 ActionModule，修改测试场景和 Editor 适配层。正式脚本无差异，无网络监听、无自动玩家。

### T5 多靶站位

- [x] 基于 T4，在工具内实现四个预设、整组复位、无输入玩家注册、相机取景与实际锁定展示。

### T6 简化记录与清空

- [x] 基于 T3、T5，在记录区保留实际锁定与技能结果，清空已结束条目不影响正在释放的技能。

## 当前进度

T1 至 T6 已完成并通过验收。v2 用四种站位预设和技能级记录取代 v1 的单靶限制和动作级记录。

## 实际变更

- [技能编辑器](../../../Assets/Scripts/Editor/BattleSystem/Skill/SkillEditorWindow.cs) 负责 UI Toolkit 界面、草稿校验、重新加载和确认保存。[场景控制](../../../Assets/Scripts/Editor/BattleSystem/Skill/SkillPreviewScene.cs) 管理一次 Play Mode 启停。
- [本地模拟](../../../Assets/Scripts/Editor/BattleSystem/Skill/SkillPreviewKernel.cs) 使用 Simulator、独立实体和自动取景相机。通过现有接口禁用敌人决策，靶子不注册输入。复位或重载时重建实例。
- [执行记录](../../../Assets/Scripts/Editor/BattleSystem/Skill/SkillPreviewHistory.cs) 按实际锁定对象保存编号、距离和技能结果，支持清空已结束记录。
- [预览战局](../../../Assets/Scripts/Editor/BattleSystem/Skill/SkillPreviewBattle.cs) 通过反射装配 BattleManager，复用主场景的 AppCore 和 GameCore。ActionModule 已恢复。
- [站位](../../../Assets/Scripts/Editor/BattleSystem/Skill/SkillTargetLayout.cs) 支持单目标、扇形、环绕和纵队。[靶子编号](../../../Assets/Scripts/Editor/BattleSystem/Skill/SkillTargetLabels.cs) 在多靶场景标识序号及实际锁定。

## 阻塞与待确认事项

暂无。

## 下一步操作

本任务无待办。后续如修改主场景根组件或 BattleManager 的模拟与实体管理字段，需同步检查测试场景副本和编辑器适配层。

## 验证与审查结果

### v2

- 归档复核了启动场景恢复、草稿重载和确认保存、真实索敌、靶子注册与清空记录逻辑。Git 对比确认运行时脚本、主场景和正式技能表均无改动。以下结果来自实现阶段的 Play Mode 验证。
- Unity 6000.7.1f1 编译通过。测试场景复用了主场景根节点，正式脚本无差异。实际运行时 BattleManager 以 60 Hz 推进，房间禁止远端加入，无主控玩家和靶子输入源。
- 单目标、5 人扇形、8 人环绕、6 人纵队均实际摆放。扇形 12 米、角间隔 18°，中心向左、右交替展开，真实索敌锁定 3 号。环绕半径 8 米，相邻相差 45°。纵队从 5 米开始、间隔 2.5 米，锁定 1 号，前两名均扣血 500。切回单靶只剩敌人和一名玩家。
- 试放过程中清空，保留进行中的一条。技能结束后再清空，列表为空。多次启停返回 MainScene。未做全部人数、方位与技能组合的穷举验证。

### v1 历史结果

- Unity 6000.7.1f1 通过编译。通过 Unity CLI 实际启动、停止并再次启动。停止后恢复 MainScene，启动场景覆盖已解除。最终一轮无新增错误，退出时 YooAsset 报下载调度停止警告。
- Goblin 默认靶距 18.00 米，待机时两树停用，靶子未绑定输入。手动释放 1000，记录 1007 → 1008 → 1008 → 换段 → 1009，技能完成，靶子 HP 从 50000 到 49500，复位后为 50000。
- 验证 23 米无法索敌、同帧移除靶子后拒绝、重新添加、调整方位、受击打断、临时改 ID 为 9099 并设 30 秒冷却后重新加载及冷却拒绝。用临时资产验证保存与草稿隔离，已移除该临时资产。正式技能表未改。
- Talulah 目前缺少主树和技能树绑定，窗口会提示。未验证所有树分支、致死伤害、正式联机对局及浅色主题。

## 文档影响

已同步[技能编辑器设计](../../Design/enemy-skill-editor.md)的验收状态和归档链接。既有技能生命周期决策未改。旧设计编号差异按当前资产说明，不自动迁移数据。
