using System;
using System.Collections.Generic;
using Framework;
using UnityEngine;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 行为图资产。转换保存在各节点内，运行时创建角色独立实例
    /// 视图副本仅用于编辑器布局。
    /// </summary>
    [CreateAssetMenu(menuName = "GamePlay/CombatGraphConfig")]
    public sealed class CombatGraphConfig : ScriptableObject
    {
        public const uint ROOT_NODE_ID = 0;
        public const uint JUMP_NODE_ID = uint.MaxValue - 2;
        public const uint ROLL_NODE_ID = uint.MaxValue - 1;
        public const uint DODGE_NODE_ID = uint.MaxValue;

        public SkillTable skillTable;
        public Vector2 rootPosition = new Vector2(40, 100);
        public List<TransitionData> rootTransitions = new();
        public Vector2 jumpPosition = new Vector2(40, 240);
        public List<TransitionData> jumpTransitions = new();
        public Vector2 rollPosition = new Vector2(40, 380);
        public List<TransitionData> rollTransitions = new();
        public Vector2 dodgePosition = new Vector2(40, 520);
        public List<TransitionData> dodgeTransitions = new();
        public List<NodeData> nodes = new();

        [Serializable]
        public sealed class NodeData
        {
            public uint nodeId;
            public uint skillId;
            public Vector2 position;
            public List<Vector2> copies = new();
            public List<TransitionData> transitions = new();
        }

        [Serializable]
        public sealed class TransitionData
        {
            public InputCommandFlags command;
            public uint targetNodeId;
            public InputCommandState commandState = InputCommandState.Pressed;
            public List<EntityStateTransitionCondition> stateConditions = new();
            public int sourceView;
            public int targetView;
        }

        /// <summary>验证配置并生成角色独立的运行时图。</summary>
        public CombatGraph CreateGraph()
        {
            var graph = new CombatGraph
            {
                rootNode = new CombatGraphRootNode(),
                jumpNode = new CombatGraphJumpNode(),
                rollNode = new CombatGraphRollNode(),
                dodgeNode = new CombatGraphDodgeNode(),
                nodes = new CombatGraphNode[nodes.Count]
            };
            graph.rootNode.InitializeId(ROOT_NODE_ID);
            graph.jumpNode.InitializeId(JUMP_NODE_ID);
            graph.rollNode.InitializeId(ROLL_NODE_ID);
            graph.dodgeNode.InitializeId(DODGE_NODE_ID);
            var targets = new Dictionary<uint, CombatGraphNode>();
            for (int i = 0; i < nodes.Count; i++)
            {
                var data = nodes[i];
                if (data.nodeId == ROOT_NODE_ID || data.nodeId >= JUMP_NODE_ID)
                    throw new InvalidOperationException($"技能节点使用了保留 ID {data.nodeId}");
                var node = new CombatGraphNode();
                node.InitializeId(data.nodeId);
                node.InitializeSkill(data.skillId);
                graph.nodes[i] = node;
                targets.Add(data.nodeId, node);
            }
            Bind(graph.rootNode, rootTransitions);
            Bind(graph.jumpNode, jumpTransitions);
            Bind(graph.rollNode, rollTransitions);
            Bind(graph.dodgeNode, dodgeTransitions);
            foreach (var data in nodes) Bind(targets[data.nodeId], data.transitions);
            return graph;

            void Bind(ICombatGraphNode source, List<TransitionData> transitions)
            {
                foreach (var data in transitions)
                {
                    source.AddTransition(new CombatGraphTransition
                    {
                        targetNode = targets[data.targetNodeId],
                        commandFlag = data.command,
                        commandState = data.commandState,
                        conditions = data.stateConditions.ConvertAll<ITransitionCondition>(condition =>
                            new EntityStateTransitionCondition
                            {
                                allowedStates = condition.allowedStates,
                                allowedMode = condition.allowedMode
                            }).ToArray()
                    });
                }
            }
        }
    }
}
