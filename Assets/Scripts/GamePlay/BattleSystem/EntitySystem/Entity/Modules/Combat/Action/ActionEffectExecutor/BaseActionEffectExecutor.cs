namespace GamePlay.BattleSystem.ActionEffects
{
    public abstract class BaseActionEffectExecutor : IActionEffectExecutor
    {
        protected readonly EntityCharacter _character;

        protected BaseActionEffectExecutor(EntityCharacter character) { _character = character; }
        
        public bool CheckEffectActive(ActionEffect actionEffect) => actionEffect.isActive;
        
        /// <summary>
        /// 执行技能效果
        /// </summary>
        public abstract void StartEffect(ActionEffect effect, in ActionContext context);

        /// <summary>
        /// 效果片段正常结束
        /// </summary>
        public abstract void StopEffect();

        /// <summary>
        /// 默认沿用正常结束的清理逻辑
        /// </summary>
        public virtual void InterruptEffect() => StopEffect();
        
        /// <summary>
        /// 能力Tick逻辑
        /// </summary>
        public virtual void Tick(float deltaTime) { }
    }
}
