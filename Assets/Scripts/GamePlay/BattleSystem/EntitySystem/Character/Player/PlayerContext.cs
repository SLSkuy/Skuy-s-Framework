using Framework;
using UnityEngine;

namespace GamePlay.BattleSystem
{
    public class PlayerContext : EntityContext
    {
        // #region 配置
        // public PlayerEntityConfig PlayerConfig => (PlayerEntityConfig)Config;
        // #endregion
        //
        // #region 控制命令
        // public EntityControlCommand Command;
        //
        // public Vector2 LastMoveInput
        // {
        //     get => Command.move;
        //     set => Command.move = value;
        // }
        //
        // public Vector2 LastAimInput
        // {
        //     get => Command.aim;
        //     set => Command.aim = value;
        // }
        // #endregion
        //
        // #region 移动状态
        // /// <summary>奔跑状态请求</summary>
        // public bool RunRequest => Command.IsPressed(InputCommandFlag.Run);
        // /// <summary>期望速度</summary>
        // public float DesiredSpeed;
        // /// <summary>已跳跃的次数</summary>
        // public int JumpCount;
        // /// <summary>是否处于瞄准敌人状态</summary>
        // public bool IsFocus;    // TODO: 考虑移动到状态机
        // #endregion
        
        public PlayerContext(PlayerCharacter character, EntityConfig config) : base(character, config) { }
    }
}