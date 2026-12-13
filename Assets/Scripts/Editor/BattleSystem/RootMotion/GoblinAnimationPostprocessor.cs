using UnityEditor;
using UnityEngine;

namespace Editor
{
    internal sealed class GoblinAnimationPostprocessor : AssetPostprocessor
    {
        private void OnPostprocessAnimation(GameObject root, AnimationClip clip)
        {
            if (assetPath != "Assets/Art/Meshes/Enemy/Goblin/Goblin.fbx" || !clip.hasMotionCurves) return;

            // GroundMotion 的平移已提取到 MotionT，保留骨骼曲线会让模型再次偏离角色原点。
            foreach (EditorCurveBinding binding in AnimationUtility.GetCurveBindings(clip))
            {
                if (binding.path == "GroundMotion" && binding.propertyName.StartsWith("m_LocalPosition."))
                {
                    AnimationUtility.SetEditorCurve(clip, binding, null);
                }
            }
        }
    }
}
