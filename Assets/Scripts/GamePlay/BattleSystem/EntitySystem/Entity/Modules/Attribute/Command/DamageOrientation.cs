namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 攻击者相对受击者的水平方位。
    /// </summary>
    public struct DamageOrientation
    {
        /// <summary>受击方向</summary>
        public DamageDir dir;

        /// <summary>受击角度（度），正前方为 0，左负右正，范围 [-180, 180]</summary>
        public float angle;
    }
}