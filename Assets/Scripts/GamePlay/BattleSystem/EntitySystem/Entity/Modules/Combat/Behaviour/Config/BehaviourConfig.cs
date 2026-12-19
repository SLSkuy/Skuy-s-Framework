using System;
using System.Collections.Generic;
using GamePlay.BattleSystem.GraphTransitions;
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
        public const uint JUMP_NODE_ID = uint.MaxValue - 2;
        public const uint ROLL_NODE_ID = uint.MaxValue - 1;
        public const uint DODGE_NODE_ID = uint.MaxValue;

        public Vector2 rootPosition = new Vector2(40, 100); public List<TransitionData> rootTransitions = new();
        public Vector2 jumpPosition = new Vector2(40, 240); public List<TransitionData> jumpTransitions = new();
        public Vector2 dodgePosition = new Vector2(40, 520); public List<TransitionData> dodgeTransitions = new();
        public List<NodeData> nodes = new();
        
        public SkillTable skillTable;

#if UNITY_EDITOR
        [HideInInspector]
        public GameObject previewPrefab;
#endif
        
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
            [SerializeReference] public List<ConditionBase> conditions = new();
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
                if (data.nodeId == ROOT_NODE_ID || data.nodeId >= JUMP_NODE_ID)
                    throw new InvalidOperationException($"技能节点使用了保留 ID {data.nodeId}");
                var node = new BehaviourAbilityNode(data.nodeId, data.skillId);
                graph.nodes[i] = node;
                targets.Add(data.nodeId, node);
            }

            AddEntryNode(ROOT_NODE_ID, EntryNodeType.Combat, rootTransitions);
            AddEntryNode(JUMP_NODE_ID, EntryNodeType.Jump, jumpTransitions);
            AddEntryNode(DODGE_NODE_ID, EntryNodeType.Dodge, dodgeTransitions);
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
