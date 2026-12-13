namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 敌人行为树控制组件，产出行为意图，交由能力组件播放对应能力
    /// </summary>
    public class EnemyAttackModule : EntityModuleBase, IEnemyModule
    {
        #region 属性
        public new EnemyCharacter Character => (EnemyCharacter)base.Character;
        public new EnemyContext Context => (EnemyContext)base.Context;
        public new EnemyEntityConfig Config => Context.Config;
        #endregion

        private void ResolveBehaviourTree()
        {
            // TODO: 解析行为树，更新Context控制命令，产出行为意图
        }

        #region 生命周期

        public override void Tick(float deltaTime)
        {
            ResolveBehaviourTree();
        }

        #endregion
    }
}