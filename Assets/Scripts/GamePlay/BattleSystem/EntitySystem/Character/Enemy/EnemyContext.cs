using UnityEngine;

namespace GamePlay.BattleSystem
{
    public class EnemyContext : EntityContext
    {
        #region 配置
        public new EnemyEntityConfig Config => (EnemyEntityConfig)base.Config; 
        #endregion

        /// <summary>外部模块提供的世界坐标路径点，为 null 表示没有可用路径点</summary>
        public Vector3? PathPoint { get; set; }
        
        public EnemyContext(EnemyCharacter character, EntityConfig config) : base(character, config) { }
    }
}
