namespace GamePlay.BattleSystem
{
    public abstract class EntityRunState : EntityBaseState
    {
        public override LocomotionState StateKey => LocomotionState.RUN;

        protected EntityRunState(EntityContext context) : base(context) { }

        #region 状态控制

        public override void Enter()
        {
            DesiredSpeed = Config.runSpeed;
        }

        #endregion
    }
}
