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
            public uint actionId;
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
            if (!actionTable) throw new InvalidOperationException($"{name} 缺少动作表");
            HashSet<uint> ids = new();
            foreach (ActionConfig action in actionTable.actions)
                if (action) ids.Add(action.actionId);
            Dictionary<uint, ComboActionNode> targets = new();
            for (int i = 0; i < nodes.Count; i++)
            {
                NodeData data = nodes[i];
                if (data.nodeId == ROOT_NODE_ID)
                    throw new InvalidOperationException($"连招节点使用了保留 ID {data.nodeId}");
                if (!ids.Contains(data.actionId)) throw new InvalidOperationException($"{name} 节点 {data.nodeId} 缺少动作 {data.actionId}");
                ComboActionNode node = new(data.nodeId, data.actionId) { IsTail = data.isFinisher };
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
                    if (!targets.ContainsKey(data.targetNodeId) || data.conditions.Contains(null))
                        throw new InvalidOperationException($"{name} 到节点 {data.targetNodeId} 的转换缺少引用");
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
