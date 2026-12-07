using UnityEngine;

namespace GamePlay.BattleSystem
{
    public class AttackAdsorptionEffectExecutor : BaseSkillEffectExecutor
    {
        private readonly TargetLockModule _targetLock;
        private readonly MotionModule _motion;
        private EntityCharacter _target;

        private float _speed;
        private float _desiredDistance;
        
        public AttackAdsorptionEffectExecutor(EntityCharacter character) : base(character)
        {
            _targetLock = character.Context.Get<TargetLockModule>();
            _motion = character.Context.Get<MotionModule>();
        }

        public override void ExecuteSkillEffect(SkillEffect effect)
        {
            if (effect is AttackAdsorptionSkillEffect attackEffect)
            {
                _target = _targetLock.SearchBestTarget(attackEffect.targetLayers, attackEffect.range, attackEffect.halfAngle);
                _desiredDistance = Mathf.Max(0f, attackEffect.desiredDistance);

                _speed = Mathf.Max(0f, attackEffect.stepSpeed);
            }
        }

        public override void Tick(float deltaTime)
        {
            if (!_target) return;
            if (_target.Context.Get<AttributeModule>().IsHealthEmpty)
            {
                StopExecution();
                return;
            }

            Vector3 target = _target.transform.position;
            Vector3 origin = _character.transform.position;

            Vector3 offset = target - origin;
            offset.y = 0f;
            float distance = offset.magnitude;
            float yaw = distance > Mathf.Epsilon
                ? Mathf.Atan2(offset.x, offset.z) * Mathf.Rad2Deg
                : _character.Context.Get<MovementModule>().Rotation.eulerAngles.y;
            float gap = Mathf.Max(0f, distance - _desiredDistance);
            var request = new AttackAdsorptionMotionRequest(yaw, gap, _speed * deltaTime);
            _motion.SubmitAttackAdsorptionMotion(request, MotionPriority.Ability);
        }

        public override void StopExecution()
        {
            _target = null;
        }
    }
}