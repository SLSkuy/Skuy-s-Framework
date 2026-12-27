using System.Collections.Generic;
using GamePlay.BattleSystem;
using GamePlay.BattleSystem.Combo;
using UnityEditor;
using UnityEngine;

namespace Editor
{
    /// <summary>实体配置 Inspector 和编辑窗口共用的分组布局。</summary>
    [CustomEditor(typeof(EntityConfig), true)]
    public sealed class EntityConfigEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            DrawModules(serializedObject);
            serializedObject.ApplyModifiedProperties();

            if (GUILayout.Button("打开实体管理器"))
                EntityTableEditorWindow.Open((EntityConfig)target);
        }

        internal static void DrawModules(SerializedObject data, int group = -1)
        {
            bool player = data.targetObject is PlayerEntityConfig;
            if (group < 0 || group == 0)
            {
                using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                {
                    GUILayout.Label(player ? "玩家 · Player" : "敌人 · Enemy", EditorStyles.boldLabel);
                    Field("previewPrefab", "预览预制体");
                    AssetField<ActionTable>("actionTable", "动作表");
                    if (player)
                    {
                        AssetField<ComboConfig>("comboConfig", "连招图");
                        DrawPlayerActions(data);
                    }
                }

                using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                {
                    GUILayout.Label("基础实体属性", EditorStyles.boldLabel);
                    Field("attributeConfig.hp", "生命值");
                    Field("attributeConfig.mp", "法力值");
                    Field("attributeConfig.atk", "攻击力");
                    Field("attributeConfig.def", "防御力");
                }

                using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                {
                    GUILayout.Label("装备配置", EditorStyles.boldLabel);
                    SerializedProperty property = data.FindProperty("equipmentConfig.weaponConfig");
                    EditorGUILayout.PropertyField(property, new GUIContent("默认武器", "留空表示无手持武器"));
                    WeaponConfig weapon = (WeaponConfig)property.objectReferenceValue;
                    if (!weapon || weapon.weaponType == WeaponType.Unarmed)
                    {
                        EditorGUILayout.LabelField("武器类型", "无手持武器");
                    }
                    else
                    {
                        EditorGUILayout.LabelField("武器类型", "近战武器");
                        GameObject prefab = WeaponPreviewUtils.Resolve(weapon.resLocation, out string warning);
                        EditorGUILayout.LabelField("资源地址", weapon.resLocation);
                        using (new EditorGUI.DisabledScope(true))
                            EditorGUILayout.ObjectField("武器模型", prefab, typeof(GameObject), false);
                        if (warning != null) EditorGUILayout.HelpBox(warning, MessageType.Warning);
                    }
                }
            }

            if (group < 0 || group == 1)
            {
                using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                {
                    GUILayout.Label("移动属性", EditorStyles.boldLabel);
                    SerializedProperty walkSpeed = data.FindProperty("movementConfig.walkSpeed");
                    walkSpeed.floatValue = EditorGUILayout.FloatField("行走速度", walkSpeed.floatValue);
                    Field("movementConfig.runSpeed", "奔跑速度");
                    Field("movementConfig.jumpCount", "跳跃次数");
                    Field("movementConfig.radius", "胶囊半径");
                    Field("movementConfig.height", "胶囊高度");
                    Field("movementConfig.meshTurnSpeed", "模型转向速度");
                }

                using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                {
                    GUILayout.Label("视角控制属性", EditorStyles.boldLabel);
                    Field("viewConfig.aimHorizontalSpeed", "水平瞄准速度");
                    Field("viewConfig.aimVerticalSpeed", "垂直瞄准速度");
                    Field("viewConfig.minAimPitch", "最小俯仰角");
                    Field("viewConfig.maxAimPitch", "最大俯仰角");
                }

                using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                {
                    GUILayout.Label("动画属性", EditorStyles.boldLabel);
                    Field("animationConfig.animatorController", "动画控制器");
                    Field("animationConfig.animSpeedSmoothTime", "速度平滑时间");
                    Field("animationConfig.animTurnSmoothTime", "转向平滑时间");
                }
            }

            if (group < 0 || group == 2)
            {
                using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                {
                    GUILayout.Label("战斗属性", EditorStyles.boldLabel);
                    Field("attackConfig.targetLayerMask", "攻击目标层级");
                    Field("attackConfig.searchRange", "目标搜索范围");
                    Field("attackConfig.searchHalfAngle", "目标搜索半角");
                    if (data.targetObject is EnemyEntityConfig)
                    {
                        Field("attackConfig.walkRange", "近距离步行范围");
                        Field("attackConfig.loseTargetRange", "脱战距离");
                    }
                    Field("attackConfig.desiredDistance", "吸附间隔距离");
                    Field("attackConfig.stepSpeed", "吸附移动速度");
                }

                using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                {
                    GUILayout.Label("被动行为属性", EditorStyles.boldLabel);
                    ActionTable table = (ActionTable)data.FindProperty("actionTable").objectReferenceValue;
                    DrawReactions(data.FindProperty("reactionConfig"), table, player);
                }
            }

            // 窗口已有分组标题，Inspector 仍由 PropertyField 绘制原始 Header。
            void AssetField<T>(string path, string label) where T : ScriptableObject
            {
                if (group < 0)
                {
                    Field(path, label);
                    return;
                }

                SerializedProperty property = data.FindProperty(path);
                EditorGUI.BeginChangeCheck();
                Object asset = EditorGUILayout.ObjectField(label, property.objectReferenceValue, typeof(T), false);
                if (EditorGUI.EndChangeCheck()) property.objectReferenceValue = asset;
            }

            void Field(string path, string label)
            {
                EditorGUILayout.PropertyField(data.FindProperty(path), new GUIContent(label));
            }
        }

        private static void DrawPlayerActions(SerializedObject data)
        {
            ActionTable table = (ActionTable)data.FindProperty("actionTable").objectReferenceValue;
            if (!table) return;

            List<uint> ids = new() { 0 };
            List<string> names = new() { "0 · 未配置" };
            foreach (ActionConfig action in table.actions)
            {
                if (!action) continue;
                ids.Add(action.actionId);
                names.Add($"{action.actionId} · {action.actionName}");
            }

            string[] actions = names.ToArray();
            DrawSlot("jumpAction", "跳跃动作", actions);
            DrawSlot("dodgeAction", "闪避动作", actions);

            void DrawSlot(string path, string label, string[] options)
            {
                SerializedProperty property = data.FindProperty(path);
                int index = ids.IndexOf(property.uintValue);
                if (index < 0) label += $"（缺失 ID {property.uintValue}）";
                int selected = EditorGUILayout.Popup(label, index, options);
                if (selected >= 0 && selected != index) property.uintValue = ids[selected];
            }
        }

        private static void DrawReactions(SerializedProperty reactions, ActionTable table, bool player)
        {
            List<uint> ids = new() { 0 };
            List<string> names = new() { "0 · 未配置" };
            if (table)
            {
                foreach (ActionConfig action in table.actions)
                {
                    if (!action) continue;
                    ids.Add(action.actionId);
                    names.Add($"{action.actionId} · {action.actionName}");
                }
            }

            if (ids.Count == 1)
                EditorGUILayout.HelpBox("请指定包含动作的动作表。", MessageType.Info);

            string[] options = names.ToArray();
            Skill(nameof(ReactionConfig.born), "出生");
            Skill("death", "死亡");
            Skill("hurtFront", "正面受击");
            Skill("hurtBack", "背面受击");
            Skill("hurtLeft", "左侧受击");
            Skill("hurtRight", "右侧受击");
            Skill("launchFront", "正面击飞");
            Skill("launchBack", "背面击飞");
            Skill("launchLeft", "左侧击飞");
            Skill("launchRight", "右侧击飞");
            if (player)
            {
                Skill("lightLand", "轻落地");
                Skill("heavyLand", "重落地");
                Skill("launchLand", "击飞落地");
            }

            void Skill(string name, string label)
            {
                SerializedProperty property = reactions.FindPropertyRelative(name);
                int index = ids.IndexOf(property.uintValue);
                if (index < 0)
                    label += $"（缺失 ID {property.uintValue}）";
                int selected = EditorGUILayout.Popup(label, index, options);
                if (selected >= 0 && selected != index)
                    property.uintValue = ids[selected];
            }
        }
    }
}