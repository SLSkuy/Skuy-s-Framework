using System;
using UnityEngine;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 连招图入口节点
    /// </summary>
    [Serializable]
    public class CombatGraphEntryNode : CombatGraphBaseNode
    {
        [Header("入口节点类型")]
        [SerializeField] private EntryNodeType type;

        #region 属性
        public EntryNodeType Type => type;
        #endregion

        public CombatGraphEntryNode(EntryNodeType type)
        {
            this.type = type;
        }
    }
}
