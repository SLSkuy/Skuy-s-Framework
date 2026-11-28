namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 位移请求优先级
    /// </summary>
    public enum MotionPriority
    {
        /// <summary>
        /// 未知请求
        /// </summary>
        Default = 0,
        
        /// <summary>
        /// 基础移动请求
        /// </summary>
        Locomotion = 100,
        
        /// <summary>
        /// 技能位移请求
        /// </summary>
        Ability = 200,
        
        /// <summary>
        /// 受击位移请求
        /// </summary>
        HitReaction = 300,
        
        /// <summary>
        /// 强制位移请求
        /// </summary>
        Forced = 400
    }
}