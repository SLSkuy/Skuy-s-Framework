using System;
using UnityEngine;

namespace GamePlay.BattleSystem
{
    /// <summary>在效果启动时将攻击方向和配置交给目标查询模块。</summary>
    public sealed class AttackAssistEffectExecutor : BaseSkillEffectExecutor
    {
        private readonly TargetLockModule _targetLock;
        private readonly MovementModule _movement;
        private readonly ViewModule _view;
        private readonly Action<EntityCharacter> _onTargetSelected;

        public AttackAssistEffectExecutor(EntityContext context, Action<EntityCharacter> onTargetSelected) : base(context)
        {
            _targetLock = context.Get<TargetLockModule>();
            _movement = context.Get<MovementModule>();
            _view = context.Get<ViewModule>();
            _onTargetSelected = onTargetSelected;
        }

        public override void ExecuteSkillEffect(SkillEffect effect)
        {
            AttackAssistSkillEffect assist = (AttackAssistSkillEffect)effect;
            Vector2 move = _context.MoveInput;
            Vector3 direction = move == Vector2.zero ? _movement.Rotation * Vector3.forward 
                : Quaternion.Euler(0f, _view.Yaw, 0f) * new Vector3(move.x, 0f, move.y);

            EntityCharacter target = _targetLock.SearchBestTarget(_movement.Position, direction, 
                assist.targetLayers, assist.targetRange, assist.targetHalfAngle);
            _onTargetSelected(target);
        }

        // 本次施法目标由 SkillInstance 持有，辅助窗口结束后仍可读取
        public override void StopExecution() { }
    }
}
