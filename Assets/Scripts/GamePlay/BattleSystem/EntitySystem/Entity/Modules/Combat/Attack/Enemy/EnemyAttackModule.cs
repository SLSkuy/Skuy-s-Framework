using Opsive.BehaviorDesigner.Runtime;
using Opsive.BehaviorDesigner.Runtime.Components;
using Utils;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 敌人行为树控制组件，产出行为意图，交由能力组件播放对应能力
    /// </summary>
    public class EnemyAttackModule : EntityModuleBase, IEnemyModule
    {
        private BehaviorTree _behaviorTree;
        private AbilityModule _ability;
        
        #region 属性
        public new EnemyCharacter Character => (EnemyCharacter)base.Character;
        public new EnemyContext Context => (EnemyContext)base.Context;
        public new EnemyEntityConfig Config => Context.Config;
        #endregion

        #region 条件节点

        /// <summary>判断当前锁定目标是否有效</summary>
        public bool IsTargetValid()
        {
            return true;
        }

        /// <summary>判断目标当前是否在可视范围内</summary>
        public bool IsTargetInRange()
        {
            return true;
        }

        /// <summary>判断当前是否朝向目标</summary>
        public bool IsFacingTarget()
        {
            return true;
        }

        /// <summary>判断当前是否能够行动</summary>
        public bool CanMove()
        {
            return true;
        }

        /// <summary>判断当前是否能够执行目标技能</summary>
        public bool CanCastAction(uint skillId)
        {
            SkillExecutionCheckResult result = _ability.CheckCast(skillId, SkillInterruptReason.Replace);
            return result.IsSuccess;
        }

        #endregion

        #region 执行接口

        public void FindTarget()
        {
            
        }

        public void ClearTarget()
        {
            
        }

        public void MoveToTarget()
        {
            
        }

        public void MoveToPosition()
        {
            
        }

        public void StopMove()
        {
            
        }

        public void FaceTarget()
        {
            
        }

        /// <summary>
        /// 执行单个攻击动作
        /// </summary>
        public void CastAction(uint skillId)
        {
            _ability.CastSkill(skillId, SkillInterruptReason.Replace);
        }

        #endregion

        #region 行为树调度

        private void InitBehaviourTree()
        {
            _behaviorTree = Character.GetOrAddComponent<BehaviorTree>();
            _behaviorTree.StartWhenEnabled = false;
            _behaviorTree.UpdateMode = UpdateMode.Manual;
        }
        
        private void ResolveBehaviourTree()
        {
            // TODO: 解析行为树，更新Context控制命令，产出行为意图
        }

        #endregion

        #region 生命周期

        protected override void OnBound(EntityCharacter target)
        {
            _ability = Context.Get<AbilityModule>();
            
            InitBehaviourTree();
        }

        public override void Tick(float deltaTime)
        {
            ResolveBehaviourTree();
        }

        #endregion
    }
}