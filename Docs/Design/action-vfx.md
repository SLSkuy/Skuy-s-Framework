# Action 刀光

## 模块概述

一个 PlayVfxEffect 片段对应一个刀光预制体。

## 设计状态

[TASK-0007 v5](../Tasks/Completed/TASK-0007-action-vfx.md) 已验收归档。

## 模块边界

ActionExecution 调度片段，PlayVfxExecutor 创建与销毁实例，ActionVfx 仅持有一个 AnimationClip 并按进度采样。

## 核心设计

起点按根节点位置和模型朝向（见 [实体角色](entity-character.md)）应用局部变换，随后固定在世界中。窗口进度映射到整段 Clip，窗口长度决定播放速度。例如 [3,17) 在第 3 Tick 生成，第 10 Tick 播到一半，第 17 Tick 销毁。

## 数据流

在动作编辑器添加“播放特效”，选择 [CrescentSlash](../../Assets/Prefabs/VFX/CrescentSlash.prefab)。运行时通过 Global.InstantiateUnpooled 加载 VFX_ 加预制体名，StopEffect 调用 Global.Release 销毁。中断沿用基类 InterruptEffect 的清理路径。

## 设计约束

选中刀光片段后在预览工具栏选择移动或旋转，预览聚焦时可按 W 或 E。工具暂停播放，播放头在片段外时定位到中点。左键操作手柄，只修改选中片段。相对片段起点的角色位姿写回局部位置或旋转，单次拖动合并为一步撤销。

预制体根节点挂 ActionVfx，Clip 曲线相对根节点绑定。根变换留给执行器定位。

## 关联决策

沿用 [ADR-0002](../Decisions/ADR-0002-skill-interruption-ownership.md) 的技能中断职责。

## 已知限制

只支持单段动画，无武器挂点、跟随、粒子、图特效或独立尾效。
