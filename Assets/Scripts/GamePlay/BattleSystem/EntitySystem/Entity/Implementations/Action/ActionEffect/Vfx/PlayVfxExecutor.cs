using Framework;
using UnityEngine;
using YooAsset;

namespace GamePlay.BattleSystem.ActionEffects
{
    /// <summary>
    /// 在效果窗口内生成刀光并按 Tick 播放
    /// </summary>
    public sealed class PlayVfxExecutor : BaseActionEffectExecutor
    {
        private ActionVfx _view;
        private uint _elapsed;
        private uint _length;

        public PlayVfxExecutor(EntityCharacter character) : base(character) { }

        public override void StartEffect(ActionEffect effect, in ActionContext context)
        {
            PlayVfxEffect config = (PlayVfxEffect)effect;
            if (config.effectInterval.IsEmpty || string.IsNullOrEmpty(config.VFXResLocation)) return;

            Pose pose = config.GetPose(_character.transform.position, _character.MeshRotation);
            GameObject instance = Global.InstantiateUnpooled("VFX_" + config.VFXResLocation, new InstantiateOptions(true, pose.position, pose.rotation));
            if (!instance) return;
            
            if (!instance.TryGetComponent(out _view) || !_view.clip)
            {
                Debug.LogWarning($"{config.VFXResLocation} 缺少 ActionVfx 或动画片段");
                Global.Release(instance);
                _view = null;
                return;
            }

            instance.transform.localScale = Vector3.one * config.scale;
            _elapsed = 0;
            _length = config.effectInterval.Length;
            _view.Sample(0f);
        }

        public override void Tick(float deltaTime)
        {
            if (_view) _view.Sample((float)++_elapsed / _length);
        }

        public override void StopEffect()
        {
            if (_view) Global.Release(_view.gameObject);
            _view = null;
        }
    }
}