namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 实体待机状态
    /// </summary>
    public abstract class EntityIdleState : EntityBaseState
    {
        public override LocomotionState StateKey => LocomotionState.IDLE;

        protected EntityIdleState(EntityContext context) : base(context) { }

        #region 状态控制

        public override void Enter()
        {
            DesiredSpeed = 0;
        }

        #endregion
    }
}
