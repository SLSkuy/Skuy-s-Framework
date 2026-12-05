namespace GamePlay.BattleSystem
{
    public enum EntryNodeType
    {
        /// <summary>
        /// 连招入口节点
        /// </summary>
        Combat,
        
        /// <summary>
        /// 闪避入口节点
        /// </summary>
        Dodge,
        
        /// <summary>
        /// 跳跃入口节点
        /// </summary>
        Jump,
        
        /// <summary>
        /// 翻滚入口节点
        /// </summary>
        Roll,
        
        /// <summary>
        /// 受伤入口节点
        /// </summary>
        Injured,

        #region 衔接动画

        /// <summary>
        /// 落地入口节点
        /// </summary>
        Land,

        // /// <summary>
        // /// 停止移动
        // /// </summary>
        // MotionStop,
        
        #endregion

        /// <summary>
        /// 死亡入口节点
        /// </summary>
        Death,
    }
}
