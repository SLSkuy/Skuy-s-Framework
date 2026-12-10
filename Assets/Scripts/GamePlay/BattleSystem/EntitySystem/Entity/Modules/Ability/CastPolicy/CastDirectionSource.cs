using UnityEngine;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 技能开始时采用的朝向来源。
    /// </summary>
    public enum CastDirectionSource
    {
        [InspectorName("当前朝向")] CurrentFacing = 0,
        [InspectorName("移动输入")] MoveInput = 1,
    }
}
