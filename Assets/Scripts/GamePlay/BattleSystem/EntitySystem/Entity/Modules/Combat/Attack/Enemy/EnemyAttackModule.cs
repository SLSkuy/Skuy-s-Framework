namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 敌人行为树控制组件，产出行为意图，交由能力组件播放对应能力
    /// </summary>
    public class EnemyAttackModule : BehaviourModule
    {
        #region 属性
        private new EnemyContext Context => (EnemyContext)base.Context;
        #endregion

        private void ResolveBehaviourTree()
        {
            // TODO: 解析行为树，更新Context控制命令，产出行为意图
        }

        public void ResolveAttack()
        {
            BehaviourNodeBase node = Graph.GetEntryNode(EntryNodeType.Combat);
            if (CheckTransitionAndCast(node, SkillInterruptReason.Replace))
            {
            }
        }

        #region 生命周期

        public override void Tick(float deltaTime)
        {
            ResolveBehaviourTree();
        }

        #endregion
    }
}