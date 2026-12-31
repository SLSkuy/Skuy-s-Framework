using Framework;
using UnityEngine;
using YooAsset;

namespace GamePlay.BattleSystem.ActionEffects
{
    /// <summary>
    /// 每段预警独立借还一个实例，跟随期间只使用开始时的目标
    /// </summary>
    public abstract class AttackWarningExecutor<T> : BaseActionEffectExecutor where T : AttackWarningEffect
    {
        private T _effect;
        private AttackWarningVFX _vfx;
        private EntityCharacter _target;
        private uint _elapsed;

        protected AttackWarningExecutor(EntityCharacter character) : base(character) { }

        public override void StartEffect(ActionEffect effect, in ActionContext context)
        {
            _effect = (T)effect;
            Vector2 size = _effect.Size;
            
            if (size.x <= 0f || size.y <= 0f || _effect.effectInterval.IsEmpty) return;
            if (_effect.NeedsTarget) _target = _character.Context.Get<SearchTargetModule>().LockTarget;
            
            if (!TrySamplePose(out Pose pose)) return;

            // TODO: 考虑给实体添加专门挂载特效的节点
            // 生成预警范围VFX
            GameObject instance = Global.Instantiate("VFX_" + _effect.VFXResLocation, ResGroup.VFX, new InstantiateOptions(true));
            if (!instance) return;
            
            _vfx = instance.GetComponent<AttackWarningVFX>();
            _vfx.SetPose(pose);
            _vfx.SetSize(size);
            _vfx.SetProgress(0f);
        }

        public override void Tick(float deltaTime)
        {
            if (!_vfx) return;
            if (_elapsed < _effect.FollowTick)
            {
                if (!TrySamplePose(out Pose pose))
                {
                    StopEffect();
                    return;
                }
                _vfx.SetPose(pose);
            }

            _elapsed++;
            _vfx.SetProgress((float)_elapsed / _effect.effectInterval.Length);
        }

        public override void StopEffect()
        {
            if (_vfx) Global.Release(_vfx.gameObject);
            
            _vfx = null;
            _effect = null;
            _target = null;
            _elapsed = 0;
        }

        private bool TrySamplePose(out Pose pose)
        {
            pose = default;
            bool needsTarget = _effect.NeedsTarget;
            if (needsTarget && !BattleSystemUtils.IsTargetValid(_character, _target)) return false;

            Vector3 casterPosition = _character.transform.position;
            Vector3 targetPosition = needsTarget ? _target.transform.position : casterPosition;
            pose = _effect.GetPose(casterPosition, _character.MeshRotation, targetPosition);
            return true;
        }
    }
}
