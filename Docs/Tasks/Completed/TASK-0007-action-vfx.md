# TASK-0007 Action 刀光播放

## 状态

Completed，用户已验收，已归档。

## 任务目标

仅在 Action 的效果窗口内播放刀光，并在动作预览区拖动修改所选刀光的位置和旋转。

## 参考文档

- [刀光设计](../../Design/action-vfx.md)
- [运行时](../../../Assets/Scripts/GamePlay/BattleSystem/EntitySystem/Entity/Implementations/Action/ActionEffect/Vfx/)、[动作编辑器](../../../Assets/Scripts/Editor/BattleSystem/Ability/)、[实例管理](../../../Assets/Scripts/Framework/SubSystems/Instantiation/)

## 调研与现状分析

ActionExecution 已管理窗口，项目支持不进池的实例。单段刀光可以去掉装备、独立计时和池化复位。

### v5 已批准方案

BattlePreviewViewport 已用右键、Alt 加左键、中键和滚轮控制相机。普通左键可用于操纵选中片段的手柄。动作预览在片段起点采样角色位姿，刀光实例随后固定。

- 选中播放特效片段后在预览区提供移动和旋转工具，预览聚焦时支持 W、E。启用工具时暂停，播放头在区间外时定位到片段中点。保留现有相机操作。
- 优先使用 Unity Handles 的位置轴和旋转环。普通左键拖动只编辑当前选中片段。按起点角色位姿逆变换得到 localOffset、localEuler，实时更新预览和详情。一次拖动对应一步撤销，沿用现有保存流程。
- 仅改动作编辑器及必要的预览视口接入，其他窗口保持原样。不改运行时、动画 Clip 或预制体，不增加缩放工具。
- 核对重叠片段选择、移动角色的起点坐标、撤销重做、回拖及保存后重开。

## 审批记录

- 第一轮答复确认武器跟随、独立预制体、释放区间、中断清理和多种表现资源。
- 第二轮答复确认脱离后不受后续中断影响，超时仅编辑器提示，图和单段动画由预制体配置总时长，可混用粒子。要求三类预览及独立刀光、武器火焰示例。
- 方案批准：用户回复“确认 v3 方案，开始实施”，覆盖 v3 全部 T1 至 T3。
- 执行授权：同一回复明确立即执行。
- v3.1：用户要求“给原本的效果执行器添加中断方法”并明确“直接执行”。替换 v3 第 3 项的可选接口方案，其他范围不变。
- v4：用户要求“收敛到只播放动画Clip”“只在Effect中配置的窗口进行播放”，随后明确“直接执行”。替代 v3.1 特效范围，保留公共中断方法。
- v5：用户在收到预览移动和旋转手柄方案后回复“执行”，批准并授权实施。
- 验收或取消：用户回复“验收通过，提交所有文件”（2026-12-31，`/task-close` 请求），确认验收并授权提交全部任务文件。

## 已确认方案

当前生效 v5，在 [v4 播放设计](../../Design/action-vfx.md) 上增加预览编辑，运行时保持不变。

## 修改范围

运行时、动作编辑器、刀光示例及文档。

## 非目标

不处理武器、跟随、独立生命周期、粒子或 VFX Graph。不修改现有角色动作编排。

## 实现约束

保持公共中断方法及其他效果行为。

## 验收标准

窗口起点生成，正常结束和打断后无残留，回拖至相同时间时姿势一致。选中特效后能在预览区移动、旋转，修改仅作用于选中片段，支持撤销和保存。

## 执行计划

### T1 运行时

- [x] 简化 PlayVfxEffect、PlayVfxExecutor 和 ActionVfx。

### T2 动作编辑器

- [x] 按 T1 的片段进度预览，保留预制体选择与变换配置。

### T3 示例与核对

- [x] 更新动画绑定并清理额外资源，核对预览与运行时。

### T4 预览编辑

- [x] 在动作窗口绑定移动和旋转手柄。复用预览相机，窗口起点的角色位姿用于局部坐标换算，沿用动作资源的撤销及保存路径。

## 当前进度

已验收并归档，全部改动随本次提交入库。

## 实际变更

v5 只改编辑器。ActionTimelineView 提供当前选中效果，BattlePreviewViewport 提供预览相机。ActionEditorWindow 与布局增加工具按钮、快捷键、手柄绘制和局部坐标写回。

保留 [CrescentSlash](../../../Assets/Prefabs/VFX/CrescentSlash.prefab)、弧面、材质、着色器和动画。移除 WeaponFlame、WeaponFlameGraph、FlameWisp、Flecks 和额外的生命周期逻辑。

验收核对：运行时位于 `ActionEffect/Vfx/`（ActionVfx、PlayVfxEffect、PlayVfxExecutor），`BaseActionEffectExecutor` 与 `IActionEffectExecutor` 增加默认转调 StopEffect 的 InterruptEffect，`ActionExecution.Stop(ActionEndCode)` 和 `ActionModule.OnUnbound` 按中断路径清理。动作编辑器改动集中在 `ActionEditorWindow.Vfx.cs`、`ActionEditorWindow.cs`、`ActionTimelineView.cs`、`ActionDetailsView.cs`、`ActionClipUtils.cs`、`ActionEditor.uxml` 与 `BattlePreviewViewport.cs`。示例动作 1000_NormalAttack1、1002_NormalAttack3 各新增一个 PlayVfxEffect 片段。`MainScene.unity` 另含一行 Unity 自动补写的 RectTransform `serializedVersion: 2`，与功能无关。

## 阻塞与待确认事项

无。

## 下一步操作

无，任务已归档。后续如要调整特效范围或新增表现类型，另建任务。

## 验证与审查结果

验收时核对工作区 diff：运行时中断改为按 ActionEndCode 分派并保留默认清理，编辑器预览编辑只作用于选中片段且不新增缩放工具，资源仅保留 CrescentSlash 相关文件。未发现超出批准范围的改动。临时窗口与播放模式验证记录如下。

v5 Unity CLI 编译通过。临时窗口验证 [3,17) 区间外启用工具跳到第 10 Tick，W/E 切换、左键拖动位置和旋转、重叠片段隔离、位置撤销及重做。带位移的临时动作在特效起点 Z 为 0.5 米，沿 Y 拖动后保存并重新载入，局部偏移保留。临时资产已删除。未核对浅色主题。控制台另有 BeginImportAsyncTask called while OndemandScheduler was stopped，来源未确认。

Unity CLI 编译通过。临时动作 [3,17) 在第 3 Tick 生成，第 17 Tick 清空，两次采样第 10 Tick 的旋转一致。播放模式检查初始定位、移动后位置固定、正常销毁和中断销毁，均符合预期。未验证正式战斗连招。

## 文档影响

已同步 [刀光设计](../../Design/action-vfx.md)，验收后状态改为已验收。未新增知识文档。
