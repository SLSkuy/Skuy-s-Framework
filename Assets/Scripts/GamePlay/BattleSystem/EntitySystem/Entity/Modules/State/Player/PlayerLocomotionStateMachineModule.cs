namespace GamePlay.BattleSystem
{
    public sealed class PlayerLocomotionStateMachineModule : LocomotionStateMachineModule
    {
        protected override void RegisterStates()
        {
            PlayerContext context = (PlayerContext)Context;
            LocomotionFSM.RegisterState(new PlayerIdleState(context));
            LocomotionFSM.RegisterState(new PlayerWalkState(context));
            LocomotionFSM.RegisterState(new PlayerRunState(context));
        }
    }
}
