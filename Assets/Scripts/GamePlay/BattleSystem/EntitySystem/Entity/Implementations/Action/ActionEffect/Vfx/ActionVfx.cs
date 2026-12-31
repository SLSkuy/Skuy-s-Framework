using UnityEngine;

namespace GamePlay.BattleSystem.ActionEffects
{
    /// <summary>
    /// 按效果窗口的进度采样刀光动画
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ActionVfx : MonoBehaviour
    {
        public AnimationClip clip;

        public void Sample(float progress)
        {
            clip.SampleAnimation(gameObject, clip.length * Mathf.Clamp01(progress));
        }
    }
}