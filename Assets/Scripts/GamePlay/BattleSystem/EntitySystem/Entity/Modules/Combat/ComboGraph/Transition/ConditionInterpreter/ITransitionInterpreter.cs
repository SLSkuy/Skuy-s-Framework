namespace GamePlay.BattleSystem.Combo
{
    public interface ITransitionInterpreter
    {
        /// <summary>
        /// 判断转换条件是否符合
        /// </summary>
        bool Evaluate(ConditionBase transitionCondition, in EntityControlCommand command);
    }
}