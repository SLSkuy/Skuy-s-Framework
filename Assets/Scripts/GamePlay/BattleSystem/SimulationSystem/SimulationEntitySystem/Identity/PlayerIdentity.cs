using System;
using Framework;
using GamePlay.DataProxy;
using UnityEngine;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 玩家对象身份识别器
    /// </summary>
    [DisallowMultipleComponent]
    public class PlayerIdentity : EntityIdentity
    {
        #region 属性
        public Guid PlayerID { get; private set; }
        public bool IsLocalPlayer { get; private set; }
        #endregion

        public void BindPlayerID(Guid uuid)
        {
            PlayerID = uuid;
            IsLocalPlayer = Global.GetDataProxy<PlayerInfoDataProxy>().UUID == uuid;
        }

        public override void Reset()
        {
            base.Reset();
            PlayerID = Guid.Empty;
        }
    }
}