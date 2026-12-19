namespace GamePlay.BattleSystem.Abilities
{
    public interface ISkillEffectExecutor
    {
        bool CheckSkillEffectActive(SkillEffect skillEffect);
        void ExecuteSkillEffect(SkillEffect effect);
        void StopExecution();
        
        void Tick(float deltaTime);
    }
}