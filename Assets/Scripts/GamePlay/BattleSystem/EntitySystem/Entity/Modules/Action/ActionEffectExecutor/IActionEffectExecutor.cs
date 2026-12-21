namespace GamePlay.BattleSystem.ActionEffects
{
    public interface IActionEffectExecutor
    {
        /// <summary>
        /// 检测技能效果是否启用
        /// </summary>
        bool CheckEffectActive(ActionEffect actionEffect);
        
        /// <summary>
        /// 开始启用技能效果
        /// </summary>
        void StartEffect(ActionEffect effect, in ActionContext context);
        
        /// <summary>
        /// 结束技能效果
        /// </summary>
        void StopEffect();
        
        /// <summary>
        /// Tick驱动技能效果
        /// </summary>
        void Tick(float deltaTime);
    }
}