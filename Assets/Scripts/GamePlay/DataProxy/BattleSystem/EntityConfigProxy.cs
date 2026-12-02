using Framework;
using GamePlay.BattleSystem;
using YooAsset;

namespace GamePlay.DataProxy
{
    /// <summary>
    /// 实体角色配置数据代理
    /// TODO: 完善指定实体配置查询功能
    /// </summary>
    public class EntityConfigProxy : BaseDataProxy
    {
        public override string DataPath => "FrameworkConfig_EntityConfig";
        public override bool IsNeedSaveToLocal => false;
        
        // private AssetHandle _asset;

        // #region 属性
        // public EntityConfig Config;
        // #endregion
        //
        // public override void Load()
        // {
        //     _asset = Global.Load<EntityConfig>(DataPath);
        //     Config = _asset.AssetObject as EntityConfig;
        // }
        //
        // public override void Destroy()
        // {
        //     _asset.Dispose();
        // }
    }
}