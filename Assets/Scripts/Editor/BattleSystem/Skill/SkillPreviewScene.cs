using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace Editor
{
    /// <summary>
    /// 只接管工具发起的这一次播放，跨域重载保留原启动场景
    /// </summary>
    [InitializeOnLoad]
    internal static class SkillPreviewScene
    {
        private const string PATH = "Assets/Scenes/Dev/SkillPreview.unity";
        private const string ACTIVE = "SkillPreview.Active";
        private const string ORIGINAL = "SkillPreview.Original";

        internal static bool OwnsPlayMode => SessionState.GetBool(ACTIVE, false);
        internal static bool IsReady => OwnsPlayMode && EditorApplication.isPlaying &&
            SceneManager.GetActiveScene().path == PATH && Core.AppCore.IsReady;

        static SkillPreviewScene()
        {
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
            EditorApplication.delayCall += RestoreIfCancelled;
        }

        internal static void Start()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
            SceneAsset scene = AssetDatabase.LoadAssetAtPath<SceneAsset>(PATH);
            if (!scene) throw new InvalidOperationException("找不到技能测试场景。");

            SessionState.SetString(ORIGINAL, AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene));
            SessionState.SetBool(ACTIVE, true);
            EditorSceneManager.playModeStartScene = scene;
            EditorApplication.EnterPlaymode();
            EditorApplication.delayCall += RestoreIfCancelled;
        }

        internal static void Stop()
        {
            if (OwnsPlayMode) EditorApplication.ExitPlaymode();
        }

        private static void RestoreIfCancelled()
        {
            if (!EditorApplication.isPlayingOrWillChangePlaymode)
                OnPlayModeChanged(PlayModeStateChange.EnteredEditMode);
        }

        private static void OnPlayModeChanged(PlayModeStateChange state)
        {
            if (!OwnsPlayMode) return;
            if (state != PlayModeStateChange.EnteredEditMode && state != PlayModeStateChange.EnteredPlayMode) return;
            if (AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene) == PATH)
            {
                string path = SessionState.GetString(ORIGINAL, "");
                EditorSceneManager.playModeStartScene = path.Length == 0 ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(path);
            }
            if (state == PlayModeStateChange.EnteredEditMode || SceneManager.GetActiveScene().path != PATH)
            {
                SessionState.EraseBool(ACTIVE);
                SessionState.EraseString(ORIGINAL);
            }
        }
    }
}