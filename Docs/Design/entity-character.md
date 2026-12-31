# 实体角色

## 模块概述

EntityCharacter 是场景中的可模拟角色实体，装配能力模块与状态机。预制体把位移、模型朝向和视角拆到根节点与 visual 下的 mesh、orientation 节点，避免移动与朝向互相污染。

## 设计状态

现行实现整理，无待实现部分。

## 模块边界

- EntityCharacter：初始化并绑定各能力模块，托管模拟 Tick、快照和只读属性转发。
- MovementModule：根节点位置和模型朝向。提供 `Position`、`Teleport`、`Move` 与 `Rotation`、`Rotate`、`RotateTo`。
- ViewModule：视角节点朝向。提供 `Orientation`、`Yaw`、`Pitch`、`ViewRotation`、`Look`、`Restore`。
- EntityVisualPresentation：两拍快照的画面插值，不持有逻辑权威。
- 不负责：动画骨骼、运动优先级裁决、目标锁定、网络同步，分别由 AnimationModule、MotionModule、SearchTargetModule 及同步层负责。

## 核心设计

### 节点层级

预制体根节点挂 EntityCharacter 和 CharacterController；其下是画面节点 `visual`，再下是 `mesh` 和 `orientation`。三项逻辑权威为根位置、`mesh` 世界旋转和 `orientation` 世界旋转，`visual` 只用于画面插值。

### 根节点

根只负责移动，不参与旋转，旋转保持为单位四元数。运行期位移由 `CharacterController.Move` 和 `Teleport` 写入根位置。

### 模型旋转

`mesh.rotation` 是模型在世界空间的朝向，由 MovementModule 持有。`Rotate` 按移动输入和视角偏航逐步转向，`RotateTo` 立即设置目标偏航。EntityCharacter 暴露 `MeshRotation` 和 `MeshForward`。

### 视角

`orientation.rotation` 是视角在世界空间的朝向，由 ViewModule 按瞄准增量推进偏航与俯仰。EntityCharacter 暴露 `Yaw` 和 `OrientationForward`，不转发 `Pitch` 和 `ViewRotation`。

### 暴露属性

| EntityCharacter 属性 | 来源 | 含义 |
| --- | --- | --- |
| `MeshRotation` | `MovementModule.Rotation` | 模型世界旋转，无模型时为单位四元数 |
| `MeshForward` | `MeshRotation * Vector3.forward` | 模型世界前向 |
| `Yaw` | `ViewModule.Yaw` | 视角偏航角 |
| `OrientationForward` | `ViewModule.Orientation.forward` | 视角节点前向 |

### 画面插值

EntityVisualPresentation 记录根位置、`mesh` 旋转和 `orientation` 旋转两拍。模拟步进前把 `visual` 局部归零并恢复权威旋转，步进后按残差写回画面位姿。逻辑阶段读取的是权威值，渲染阶段 `mesh` 和 `orientation` 上可能是插值后的画面值。

## 数据流

TickMovement 先通过 MotionModule 裁定位移与朝向请求，并处理攻击吸附；有吸附朝向或显式转向时调用 `MovementModule.RotateTo`，否则在非 Focus 且允许转向时调用 `MovementModule.Rotate`；最后由 `MovementModule.Move` 按模型局部轴把位移写到根节点。视角由 `ViewModule.Look` 写入 `orientation`。

模拟帧依次执行 PrepareSimulationTick、实体逻辑步进、CaptureAuthorityAfterTick 和 PresentVisualPose，最后按插值系数写出画面根位置与节点旋转。

## 设计约束

- 根旋转始终为单位四元数，不用旋转根节点的方式表达模型或视角朝向。
- 模型朝向的唯一权威是 `mesh.rotation`，由 MovementModule 维护；视角朝向的唯一权威是 `orientation.rotation`，由 ViewModule 维护。调用方通过 EntityCharacter 暴露属性读取，不直接写这些节点。
- EntityCharacter 只暴露只读属性，不公开模块或节点的可变入口。
- 生成边界：`BattleEntityManager.InstantiateEntity` 把 `EntitySpawnRequest.position` 和 `EntitySpawnRequest.rotation` 传给实例化选项，这是唯一会在运行期设置根节点旋转的入口。调用方须传 `Quaternion.identity`，朝向交给 `mesh` 和 `orientation`。当前玩家本地生成与远端快照生成显式传单位四元数，`EntitySpawnRequest` 默认构造也是单位四元数；传入非单位旋转会让根带旋转，破坏上述不变量。

## 关联决策

暂无独立 ADR。相关设计：

- [敌人锁定移动](enemy-locked-movement.md)：Focus 下 `MovementModule.Move` 按模型局部轴解释位移，`TickMovement` 跳过输入引起的被动转身。
- [Action 刀光](action-vfx.md)：以根位置和 `MeshRotation` 作为特效起点。

## 已知限制

- EntityCharacter 未转发 `Pitch` 与 `ViewRotation`，需要时再补只读属性。
- 根旋转不变量依赖生成请求传单位四元数，初始化流程不会强制归零根旋转。
- 渲染阶段直接读 `mesh.rotation` 或 `orientation.rotation` 会拿到插值画面值，不是逻辑权威。
