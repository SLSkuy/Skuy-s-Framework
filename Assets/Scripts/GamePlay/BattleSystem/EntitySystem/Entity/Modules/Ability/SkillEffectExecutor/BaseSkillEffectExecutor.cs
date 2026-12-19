namespace GamePlay.BattleSystem.Abilities
{
    public abstract class BaseSkillEffectExecutor : ISkillEffectExecutor
    {
        protected readonly EntityCharacter _character;

        protected BaseSkillEffectExecutor(EntityCharacter character) { _character = character; }
        
        public bool CheckSkillEffectActive(SkillEffect skillEffect) => skillEffect.isActive;
        
        /// <summary>
        /// 执行技能效果
        /// </summary>
        public abstract void ExecuteSkillEffect(SkillEffect effect);

        /// <summary>
        /// 结束/中断技能效果的执行
        /// </summary>
        public abstract void StopExecution();
        
        /// <summary>
        /// 能力Tick逻辑
        /// </summary>
        public virtual void Tick(float deltaTime) { }
    }
}