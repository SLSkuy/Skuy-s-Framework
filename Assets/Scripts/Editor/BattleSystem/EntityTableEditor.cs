using GamePlay.BattleSystem;
using UnityEditor;
using UnityEngine;

namespace Editor
{
    /// <summary>
    /// 战局实体表的增删和 ID 分配由实体管理器统一处理
    /// </summary>
    [CustomEditor(typeof(EntityTable))]
    internal sealed class EntityTableEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            bool battleTable = AssetDatabase.GetAssetPath(target) == EntityTable.ASSET_PATH;
            if (battleTable && GUILayout.Button("打开实体管理器"))
                EntityTableEditorWindow.Open(null);
            using (new EditorGUI.DisabledScope(battleTable))
                DrawDefaultInspector();
        }
    }
}