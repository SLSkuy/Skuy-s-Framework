using System.Collections.Generic;
using System.Linq;
using Framework;
using GamePlay.BattleSystem;
using UnityEditor;
using UnityEngine;

namespace Editor
{
    /// <summary>只读查看行为图节点及转换，并打开行为编辑器。</summary>
    [CustomEditor(typeof(BehaviourConfig))]
    public sealed class BehaviourGraphConfigEditor : UnityEditor.Editor
    {
        private readonly HashSet<uint> _expandedNodes = new()
        {
            BehaviourConfig.ROOT_NODE_ID,
            BehaviourConfig.JUMP_NODE_ID,
            BehaviourConfig.ROLL_NODE_ID,
            BehaviourConfig.DODGE_NODE_ID,
            BehaviourConfig.INJURED_NODE_ID,
            BehaviourConfig.LAND_NODE_ID,
            BehaviourConfig.DEATH_NODE_ID
        };

        public override void OnInspectorGUI()
        {
            var config = (BehaviourConfig)target;
            using (new EditorGUI.DisabledScope(true))
                EditorGUILayout.ObjectField("技能表", config.skillTable, typeof(SkillTable), false);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField($"节点与转换（{config.nodes.Count} 个技能节点）", EditorStyles.boldLabel);
            DrawNode(config, BehaviourConfig.ROOT_NODE_ID, "连招入口", config.rootTransitions);
            DrawNode(config, BehaviourConfig.JUMP_NODE_ID, "跳跃入口", config.jumpTransitions);
            DrawNode(config, BehaviourConfig.ROLL_NODE_ID, "翻滚入口", config.rollTransitions);
            DrawNode(config, BehaviourConfig.DODGE_NODE_ID, "闪避入口", config.dodgeTransitions);
            DrawNode(config, BehaviourConfig.INJURED_NODE_ID, "受伤入口", config.injuredTransitions);
            DrawNode(config, BehaviourConfig.LAND_NODE_ID, "落地入口", config.landTransitions);
            DrawNode(config, BehaviourConfig.DEATH_NODE_ID, "死亡入口", config.deathTransitions);
            foreach (var node in config.nodes)
                DrawNode(config, node.nodeId, GetNodeLabel(config, node), node.transitions);

            EditorGUILayout.Space();
            if (GUILayout.Button("打开行为编辑器")) BehaviourGraphEditorWindow.Open(config);
        }

        internal static string GetTransitionSummary(BehaviourConfig.TransitionData transition)
        {
            if (transition.conditions.Count == 0) return "无条件";

            ControlCommandTransitionCondition command = transition.conditions
                .OfType<ControlCommandTransitionCondition>().FirstOrDefault(condition => condition.isActive);
            int activeCount = transition.conditions.Count(condition => condition != null && condition.isActive);
            string count = $"{activeCount}/{transition.conditions.Count} 项条件已启用";
            return command == null ? count : $"{GetCommandLabel(command)} · {count}";
        }

        private static string GetCommandLabel(ControlCommandTransitionCondition condition)
        {
            if (condition.inputFlag == InputCommandFlag.None) return "不限输入";
            return $"{condition.inputFlag} · {(condition.inputState == InputCommandState.None ? "活动" : condition.inputState.ToString())}";
        }

        private void DrawNode(BehaviourConfig config, uint id, string label, List<BehaviourConfig.TransitionData> transitions)
        {
            string summary = $"{label}（{transitions.Count} 条转换）";
            if (transitions.Count == 0)
            {
                EditorGUILayout.LabelField(summary);
                return;
            }

            bool expanded = EditorGUILayout.Foldout(_expandedNodes.Contains(id), summary, true);
            if (!expanded)
            {
                _expandedNodes.Remove(id);
                return;
            }
            _expandedNodes.Add(id);

            using (new EditorGUI.IndentLevelScope())
            {
                for (int i = 0; i < transitions.Count; i++)
                    DrawTransition(config, transitions[i], i + 1);
            }
        }

        private static void DrawTransition(BehaviourConfig config, BehaviourConfig.TransitionData transition, int priority)
        {
            var target = config.nodes.Find(node => node.nodeId == transition.targetNodeId);
            string label = target != null ? GetNodeLabel(config, target) : $"缺失节点 {transition.targetNodeId}";
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                EditorGUILayout.LabelField($"转换 {priority}", GetTransitionSummary(transition));
                EditorGUILayout.LabelField("源视图", GetViewLabel(transition.sourceView));
                EditorGUILayout.LabelField("目标节点", $"{label} · {GetViewLabel(transition.targetView)}", EditorStyles.wordWrappedLabel);
                foreach (var condition in transition.conditions)
                {
                    string status = condition?.isActive == false ? "（已停用）" : string.Empty;
                    switch (condition)
                    {
                        case ControlCommandTransitionCondition commandCondition:
                            EditorGUILayout.LabelField($"控制命令{status}", GetCommandLabel(commandCondition));
                            break;
                        case StateTransitionCondition stateCondition:
                            EditorGUILayout.LabelField($"实体状态{status}", $"{stateCondition.allowedStates} · {stateCondition.allowedMode}");
                            break;
                        case JumpCountTransitionCondition jumpCondition:
                            EditorGUILayout.LabelField($"已用跳跃次数{status}", jumpCondition.jumpCount.ToString());
                            break;
                        case null:
                            EditorGUILayout.LabelField("缺失条件");
                            break;
                        default:
                            EditorGUILayout.LabelField($"{condition.GetType().Name}{status}");
                            break;
                    }
                }
            }
        }

        private static string GetNodeLabel(BehaviourConfig config, BehaviourConfig.NodeData node)
        {
            var skill = config.skillTable ? config.skillTable.skills?.FirstOrDefault(item => item && item.skillId == node.skillId) : null;
            string name = skill ? skill.skillName : "缺失技能";
            return $"节点 {node.nodeId} · 技能 {node.skillId} {name}";
        }

        private static string GetViewLabel(int view) => view == 0 ? "主节点" : $"副本 {view}";
    }
}
