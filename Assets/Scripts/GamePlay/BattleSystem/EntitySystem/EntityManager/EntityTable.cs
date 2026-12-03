using System;
using UnityEngine;

namespace GamePlay.BattleSystem
{
    [Serializable]
    public class EntityResConfig
    {
        public uint id;
        public EntityType type;
        public string resName;
    }
    
    [CreateAssetMenu(fileName = "EntityTable", menuName = "GamePlay/EntityTable")]
    public class EntityTable : ScriptableObject
    {
        public EntityResConfig[] entityResConfigs = Array.Empty<EntityResConfig>();
    }
}