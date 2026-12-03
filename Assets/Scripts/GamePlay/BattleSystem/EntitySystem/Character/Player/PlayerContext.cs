using Framework;
using UnityEngine;

namespace GamePlay.BattleSystem
{
    public class PlayerContext : EntityContext
    {
        #region 配置
        public new PlayerEntityConfig Config => (PlayerEntityConfig)base.Config;
        #endregion
        
        #region 控制命令
        public EntityControlCommand Command;
        
        public override Vector2 MoveInput
        {
            get => Command.move;
            set => Command.move = value;
        }
        
        public override Vector2 AimInput
        {
            get => Command.aim;
            set => Command.aim = value;
        }
        #endregion
        
        #region 移动状态
        public override bool RunRequest => Command.IsPressed(InputCommandFlag.Run);
        #endregion
        
        public PlayerContext(PlayerCharacter character, EntityConfig config) : base(character, config) { }

        #region 生命周期

        protected override void ResetContext()
        {
            Command = default;
            
            DesiredSpeed = 0f;
            JumpCount = 0;
            IsFocus = false;
        }

        #endregion
    }
}