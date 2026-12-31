using Framework;
using UnityEngine;

namespace GamePlay.BattleSystem.ActionEffects
{
    /// <summary>
    /// 攻击预警特效实体控制组件
    /// </summary>
    public sealed class AttackWarningVFX : MonoBehaviour, IPoolable
    {
        [SerializeField] private Transform fill;
        [SerializeField] private bool forwardFill;
        [SerializeField] private float groundOffset = 0.02f;

        public void SetPose(Pose pose)
        {
            transform.SetPositionAndRotation(pose.position + Vector3.up * groundOffset, pose.rotation);
        }

        public void SetSize(Vector2 size)
        {
            transform.localScale = new Vector3(size.x, 1f, size.y);
        }

        public void SetProgress(float progress)
        {
            float t = Mathf.Clamp01(progress);
            fill.localScale = new Vector3(forwardFill ? 1f : t, 1f, t);
            fill.gameObject.SetActive(t > 0f);
        }

        void IPoolable.Reset()
        {
            transform.localScale = Vector3.one;
            transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            SetProgress(0f);
        }
    }
}
