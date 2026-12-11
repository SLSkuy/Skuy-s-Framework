using Framework;

namespace GamePlay.DataProxy
{
    /// <summary>
    /// 预留给后续按实体加载技能配置资源。
    /// </summary>
    public class AbilityConfigProxy : BaseDataProxy
    {
        public override string DataPath => string.Empty;
        public override bool IsNeedSaveToLocal => false;
    }
}