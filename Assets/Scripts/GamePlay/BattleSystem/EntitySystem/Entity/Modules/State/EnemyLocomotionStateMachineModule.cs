namespace GamePlay.BattleSystem
{
    public sealed class EnemyLocomotionStateMachineModule : LocomotionStateMachineModule
    {
        protected override void RegisterStates()
        {
            EnemyContext context = (EnemyContext)Context;
            LocomotionFSM.RegisterState(new EnemyLocomotionState(context, LocomotionState.IDLE));
            LocomotionFSM.RegisterState(new EnemyLocomotionState(context, LocomotionState.WALK));
            LocomotionFSM.RegisterState(new EnemyLocomotionState(context, LocomotionState.RUN));
        }
    }
}
