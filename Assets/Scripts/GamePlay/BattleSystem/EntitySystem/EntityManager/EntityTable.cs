using System;
using UnityEngine;

namespace GamePlay.BattleSystem
{
    [Serializable]
    public class EntityResConfig
    {
        public ushort id;
        public string resName;
#if UNITY_EDITOR
        public EntityConfig config;
#endif

        #region 属性
        public EntityType Type => EntityIdUtils.GetEntityType(id);
        #endregion
    }
    
    [CreateAssetMenu(fileName = "EntityTable", menuName = "GamePlay/EntityTable")]
    public class EntityTable : ScriptableObject
    {
#if UNITY_EDITOR
        public const string ASSET_PATH = "Assets/CombatConfigs/ResConfigs/EntityTable.asset";
#endif

        public EntityResConfig[] entityResConfigs = Array.Empty<EntityResConfig>();
    }
}
