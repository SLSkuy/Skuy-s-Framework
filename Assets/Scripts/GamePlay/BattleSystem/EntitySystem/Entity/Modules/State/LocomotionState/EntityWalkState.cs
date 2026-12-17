namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 实体行走状态
    /// </summary>
    public abstract class EntityWalkState : EntityBaseState
    {
        public override LocomotionState StateKey => LocomotionState.WALK;

        protected EntityWalkState(EntityContext context) : base(context) { }

        #region 状态控制

        public override void Enter()
        {
            DesiredSpeed = Config.walkSpeed;
        }

        #endregion
    }
}
