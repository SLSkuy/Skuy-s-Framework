using System;
using System.Collections.Generic;
using UnityEngine;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 行为图资产,转换保存在各节点内，运行时创建角色独立实例
    /// 视图副本仅用于编辑器布局
    /// </summary>
    [CreateAssetMenu(fileName = "BehaviourGraphConfig", menuName = "GamePlay/BehaviourGraphConfig")]
    public class BehaviourConfig : ScriptableObject
    {
        public const uint ROOT_NODE_ID = 0;
        public const uint DEATH_NODE_ID = uint.MaxValue - 5;
        public const uint LAND_NODE_ID = uint.MaxValue - 4;
        public const uint INJURED_NODE_ID = uint.MaxValue - 3;
        public const uint JUMP_NODE_ID = uint.MaxValue - 2;
        public const uint ROLL_NODE_ID = uint.MaxValue - 1;
        public const uint DODGE_NODE_ID = uint.MaxValue;

        public Vector2 rootPosition = new Vector2(40, 100); public List<TransitionData> rootTransitions = new();
        public Vector2 jumpPosition = new Vector2(40, 240); public List<TransitionData> jumpTransitions = new();
        public Vector2 rollPosition = new Vector2(40, 380); public List<TransitionData> rollTransitions = new();
        public Vector2 dodgePosition = new Vector2(40, 520); public List<TransitionData> dodgeTransitions = new();
        public Vector2 injuredPosition = new Vector2(40, 660); public List<TransitionData> injuredTransitions = new();
        public Vector2 landPosition = new Vector2(40, 800); public List<TransitionData> landTransitions = new();
        public Vector2 deathPosition = new Vector2(40, 940);
        public List<TransitionData> deathTransitions = new();
        public List<NodeData> nodes = new();
        
        public SkillTable skillTable;
        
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
            public uint targetNodeId;
            [SerializeReference] public List<TransitionConditionBase> conditions = new();
            public int sourceView;
            public int targetView;
        }
        
        public BehaviourGraph CreateRuntimeGraph()
        {
            var graph = new BehaviourGraph
            {
                nodes = new BehaviourAbilityNode[nodes.Count]
            };
            var targets = new Dictionary<uint, BehaviourAbilityNode>();
            for (int i = 0; i < nodes.Count; i++)
            {
                var data = nodes[i];
                if (data.nodeId == ROOT_NODE_ID || data.nodeId >= DEATH_NODE_ID)
                    throw new InvalidOperationException($"技能节点使用了保留 ID {data.nodeId}");
                var node = new BehaviourAbilityNode(data.nodeId, data.skillId);
                graph.nodes[i] = node;
                targets.Add(data.nodeId, node);
            }

            AddEntryNode(ROOT_NODE_ID, EntryNodeType.Combat, rootTransitions);
            AddEntryNode(JUMP_NODE_ID, EntryNodeType.Jump, jumpTransitions);
            AddEntryNode(ROLL_NODE_ID, EntryNodeType.Roll, rollTransitions);
            AddEntryNode(DODGE_NODE_ID, EntryNodeType.Dodge, dodgeTransitions);
            AddEntryNode(INJURED_NODE_ID, EntryNodeType.Injured, injuredTransitions);
            AddEntryNode(LAND_NODE_ID, EntryNodeType.Land, landTransitions);
            AddEntryNode(DEATH_NODE_ID, EntryNodeType.Death, deathTransitions);
            foreach (var data in nodes) Bind(targets[data.nodeId], data.transitions);
            return graph;

            void AddEntryNode(uint id, EntryNodeType type, List<TransitionData> transitions)
            {
                var node = new BehaviourEntryNode(id, type);
                Bind(node, transitions);
                graph.entryNodes.Add(type, node);
            }

            void Bind(BehaviourNodeBase source, List<TransitionData> transitions)
            {
                foreach (var data in transitions)
                {
                    source.AddTransition(new BehaviourGraphTransition
                    {
                        targetNode = targets[data.targetNodeId],
                        conditions = data.conditions.ToArray()
                    });
                }
            }
        }
    }
}
