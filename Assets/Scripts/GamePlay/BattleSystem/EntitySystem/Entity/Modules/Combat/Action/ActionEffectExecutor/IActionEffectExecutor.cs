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
        /// 效果片段正常结束
        /// </summary>
        void StopEffect();

        /// <summary>
        /// 动作被打断时中断仍在执行的效果
        /// </summary>
        void InterruptEffect();
        
        /// <summary>
        /// Tick驱动技能效果
        /// </summary>
        void Tick(float deltaTime);
    }
}
