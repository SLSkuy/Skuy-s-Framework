using System.Collections.Generic;
using System.Linq;
using Framework;
using GamePlay.BattleSystem;
using UnityEditor;
using UnityEngine;

namespace Editor
{
    /// <summary>只读查看行为图节点及转换，并打开行为编辑器。</summary>
    [CustomEditor(typeof(CombatGraphConfig))]
    public sealed class CombatGraphConfigEditor : UnityEditor.Editor
    {
        private readonly HashSet<uint> _expandedNodes = new()
        {
            CombatGraphConfig.ROOT_NODE_ID,
            CombatGraphConfig.JUMP_NODE_ID,
            CombatGraphConfig.ROLL_NODE_ID,
            CombatGraphConfig.DODGE_NODE_ID,
            CombatGraphConfig.INJURED_NODE_ID,
            CombatGraphConfig.LAND_NODE_ID
        };

        public override void OnInspectorGUI()
        {
            var config = (CombatGraphConfig)target;
            using (new EditorGUI.DisabledScope(true))
                EditorGUILayout.ObjectField("技能表", config.skillTable, typeof(SkillTable), false);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField($"节点与转换（{config.nodes.Count} 个技能节点）", EditorStyles.boldLabel);
            DrawNode(config, CombatGraphConfig.ROOT_NODE_ID, "连招入口", config.rootTransitions);
            DrawNode(config, CombatGraphConfig.JUMP_NODE_ID, "跳跃入口", config.jumpTransitions);
            DrawNode(config, CombatGraphConfig.ROLL_NODE_ID, "翻滚入口", config.rollTransitions);
            DrawNode(config, CombatGraphConfig.DODGE_NODE_ID, "闪避入口", config.dodgeTransitions);
            DrawNode(config, CombatGraphConfig.INJURED_NODE_ID, "受伤入口", config.injuredTransitions);
            DrawNode(config, CombatGraphConfig.LAND_NODE_ID, "落地入口", config.landTransitions);
            foreach (var node in config.nodes)
                DrawNode(config, node.nodeId, GetNodeLabel(config, node), node.transitions);

            EditorGUILayout.Space();
            if (GUILayout.Button("打开行为编辑器")) CombatGraphEditorWindow.Open(config);
        }

        internal static string GetTransitionSummary(CombatGraphConfig.TransitionData transition)
        {
            if (transition.conditions.Count == 0) return "无条件";

            var command = transition.conditions.OfType<ControlCommandCondition>().FirstOrDefault();
            string count = $"{transition.conditions.Count} 项条件";
            return command == null ? count : $"{GetCommandLabel(command)} · {count}";
        }

        private static string GetCommandLabel(ControlCommandCondition condition)
        {
            if (condition.inputFlag == InputCommandFlag.None) return "不限输入";
            return $"{condition.inputFlag} · {(condition.inputState == InputCommandState.None ? "活动" : condition.inputState.ToString())}";
        }

        private void DrawNode(CombatGraphConfig config, uint id, string label, List<CombatGraphConfig.TransitionData> transitions)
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

        private static void DrawTransition(CombatGraphConfig config, CombatGraphConfig.TransitionData transition, int priority)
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
                    switch (condition)
                    {
                        case ControlCommandCondition commandCondition:
                            EditorGUILayout.LabelField("控制命令", GetCommandLabel(commandCondition));
                            break;
                        case EntityStateTransitionCondition stateCondition:
                            EditorGUILayout.LabelField("实体状态", $"{stateCondition.allowedStates} · {stateCondition.allowedMode}");
                            break;
                        case JumpCountTransitionCondition jumpCondition:
                            EditorGUILayout.LabelField("已用跳跃次数", jumpCondition.jumpCount.ToString());
                            break;
                    }
                }
            }
        }

        private static string GetNodeLabel(CombatGraphConfig config, CombatGraphConfig.NodeData node)
        {
            var skill = config.skillTable ? config.skillTable.skills?.FirstOrDefault(item => item && item.skillId == node.skillId) : null;
            string name = skill ? skill.skillName : "缺失技能";
            return $"节点 {node.nodeId} · 技能 {node.skillId} {name}";
        }

        private static string GetViewLabel(int view) => view == 0 ? "主节点" : $"副本 {view}";
    }
}
