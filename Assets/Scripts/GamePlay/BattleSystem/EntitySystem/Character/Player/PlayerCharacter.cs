using Framework;
using GamePlay.DataProxy;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 玩家角色，装配玩家角色特有能力与模块，并托管固定Tick模拟
    /// </summary>
    public class PlayerCharacter : EntityCharacter
    {
        #region 属性

        private PlayerSimulator PlayerSimulator => (PlayerSimulator)_simulator;

        public PlayerContext PlayerContext => (PlayerContext)Context;

        #endregion

        protected override EntityContext InitContext()
        {
            EntityConfig config = Global.GetDataProxy<CharacterConfigProxy>().Config;
            return new PlayerContext(this, config);
        }

        protected override void InitAbility()
        {
            _context.AddAbility<CombatModule>();
        }

        protected override EntitySimulator InitSimulator() => new PlayerSimulator(_context);

        #region 玩家模拟入口

        public void Tick(uint tick, float deltaTime, in EntityControlCommand command)
        {
            PlayerSimulator.Tick(tick, deltaTime, command);
        }

        /// <summary>
        /// 获取快照状态
        /// </summary>
        public PlayerSnapshot CaptureSnapshot()
        {
            return PlayerSimulator.CaptureSnapshot();
        }

        /// <summary>
        /// 写回模拟状态，不改画面采样
        /// </summary>
        public void RestoreSimulation(in PlayerSnapshot state)
        {
            PlayerSimulator.RestoreSnapshot(state);
        }

        #endregion

        #region 画面插值

        /// <summary>
        /// 写回模拟状态并让画面立刻对齐快照，玩家特有方法，用于处理预测/回滚情况
        /// </summary>
        public void RestoreSnapshot(in PlayerSnapshot state)
        {
            RestoreSimulation(state);
            _visualPresentation.SnapToAuthority();
        }

        #endregion
    }
}