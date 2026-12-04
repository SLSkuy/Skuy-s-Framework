using System;
using UnityEngine;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 连招图入口节点
    /// </summary>
    [Serializable]
    public class BehaviourEntryNode : BehaviourNodeBase
    {
        [Header("入口节点类型")]
        [SerializeField] private EntryNodeType type;

        #region 属性
        public EntryNodeType Type => type;
        #endregion

        public BehaviourEntryNode(uint id, EntryNodeType entryType) : base(id)
        {
            type = entryType;
        }
    }
}
