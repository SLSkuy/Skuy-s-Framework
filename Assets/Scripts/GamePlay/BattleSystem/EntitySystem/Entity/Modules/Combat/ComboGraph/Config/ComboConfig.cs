using System;
using System.Collections.Generic;
using UnityEngine;

namespace GamePlay.BattleSystem.Combo
{
    /// <summary>
    /// 连招图资产,转换保存在各节点内，运行时创建角色独立实例
    /// 视图副本仅用于编辑器布局
    /// </summary>
    [CreateAssetMenu(fileName = "BehaviourGraphConfig", menuName = "GamePlay/BehaviourGraphConfig")]
    public class ComboConfig : ScriptableObject
    {
        public const uint ROOT_NODE_ID = 0;
        
        public ActionTable actionTable;
        
        public List<TransitionData> rootTransitions = new();
        public List<NodeData> nodes = new();
        
        public Vector2 rootPosition = new Vector2(40, 100);

#if UNITY_EDITOR
        [HideInInspector]
        public GameObject previewPrefab;
#endif
        
        [Serializable]
        public sealed class NodeData
        {
            public uint nodeId;
            public uint skillId;
            public bool isFinisher;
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
        
        public ComboGraph CreateRuntimeGraph()
        {
            ComboGraph graph = new()
            {
                nodes = new ComboActionNode[nodes.Count]
            };
            Dictionary<uint, ComboActionNode> targets = new();
            for (int i = 0; i < nodes.Count; i++)
            {
                NodeData data = nodes[i];
                if (data.nodeId == ROOT_NODE_ID)
                    throw new InvalidOperationException($"连招节点使用了保留 ID {data.nodeId}");
                ComboActionNode node = new(data.nodeId, data.skillId) { IsTail = data.isFinisher };
                graph.nodes[i] = node;
                targets.Add(data.nodeId, node);
            }

            Bind(graph.Entry, rootTransitions);
            foreach (NodeData data in nodes) Bind(targets[data.nodeId], data.transitions);
            return graph;

            void Bind(ComboNode source, List<TransitionData> transitions)
            {
                foreach (TransitionData data in transitions)
                {
                    source.AddTransition(new ComboTransition
                    {
                        targetNode = targets[data.targetNodeId],
                        conditions = data.conditions.ToArray()
                    });
                }
            }
        }
    }
}
