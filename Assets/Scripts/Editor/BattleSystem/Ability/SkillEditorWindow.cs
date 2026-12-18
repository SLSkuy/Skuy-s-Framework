using System;
using System.Collections.Generic;
using System.Linq;
using GamePlay;
using GamePlay.BattleSystem;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditorInternal;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace Editor
{
    /// <summary>编辑技能表中的技能效果，在独立场景中预览动画、位移和伤害范围。</summary>
    public class SkillEditorWindow : EditorWindow
    {
        [SerializeField] private SkillTable table;
        private GameObject _modelPrefab;
        [SerializeField] private int selectedSkill = -1;
        [SerializeField] private int tickRate = 60;
        [SerializeField] private bool loopPreview;
        [SerializeField] private float trackHeight = 240;

        private static readonly int[] HitBoxEdges =
        {
            0, 1, 1, 3, 3, 2, 2, 0,
            4, 5, 5, 7, 7, 6, 6, 4,
            0, 4, 1, 5, 2, 6, 3, 7
        };

        private static readonly string[] LocomotionStateNames = GetConditionOptions(typeof(LocomotionState));
        private static readonly string[] MovementModeNames = GetConditionOptions(typeof(MovementMode));

        private TimelineAsset _timeline;
        private TimelineClip[] _timelineClips = Array.Empty<TimelineClip>();
        private float _resizeMouseY;
        private float _resizeHeight;
        private SerializedObject _serializedSkill;
        private Type[] _effectTypes;
        private Type[] _conditionTypes;
        private BattlePreviewViewport _preview;
        private GameObject _model;
        private Transform _previewActor;
        private Transform _previewFacing;
        private Transform _previewWeaponAnchor;
        private string _weaponWarning;
        private Mesh _hitRangeMesh;
        private readonly List<Vector3> _hitRangeVertices = new();
        private readonly List<int> _hitRangeIndices = new();
        private readonly List<Vector3> _sweepPreviewPoints = new();
        private Transform[] _bones;
        private int[] _animationRootIndices;
        private Vector3[] _positions;
        private Quaternion[] _rotations;
        private Vector3[] _scales;
        private Vector2 _skillScroll;
        private ReorderableList _skillList;
        private Vector2 _effectScroll;
        private Vector2 _trackScroll;
        private float _pixelsPerTick = 8;
        private int _dragTrack = -1;
        private int _selectedTrack = -1;
        private int _dragEdge;
        private int _trackUndoGroup;
        private float _dragMouseX;
        private long _dragStart;
        private long _dragDuration;
        private bool _scrubbing;
        private string _search = "";
        private float _tick;
        private bool _playing;
        private double _lastTime;
        private Animator _animator;
        private PlayableGraph _graph;
        private AnimationClipPlayable _clipPlayable;
        private AnimationClip _previewClip;
        private readonly List<Material> _previewMaterials = new();

        [MenuItem("Tools/BattleSystem/技能编辑器")]
        public static void Open()
        {
            GetWindow<SkillEditorWindow>("技能编辑器").Show();
        }

        public static void Open(SkillTable target)
        {
            var window = GetWindow<SkillEditorWindow>("技能编辑器");
            window.table = target;
            window.BindTable();
            window.Show();
        }

        [OnOpenAsset]
        private static bool OnOpenAsset(EntityId instanceId, int line)
        {
            if (EditorUtility.EntityIdToObject(instanceId) is not SkillTable asset) return false;
            Open(asset);
            return true;
        }

        public static void Open(SkillConfig skill)
        {
            var window = GetWindow<SkillEditorWindow>("技能编辑器");
            SkillTable target = window.table;
            int index = target ? Array.IndexOf(target.skills, skill) : -1;
            if (index < 0)
            {
                foreach (string guid in AssetDatabase.FindAssets("t:SkillTable"))
                {
                    var candidate = AssetDatabase.LoadAssetAtPath<SkillTable>(AssetDatabase.GUIDToAssetPath(guid));
                    index = Array.IndexOf(candidate.skills, skill);
                    if (index < 0) continue;

                    target = candidate;
                    break;
                }
            }

            window.Show();
            window.Focus();
            if (index < 0)
            {
                window.ShowNotification(new GUIContent("此技能配置尚未加入技能表。"));
                return;
            }

            window.table = target;
            window.selectedSkill = index;
            window.BindTable();
            window._search = "";
            window._effectScroll = Vector2.zero;
            window.Repaint();
        }

        private void OnEnable()
        {
            minSize = new Vector2(1000, 600);
            _effectTypes = TypeCache.GetTypesDerivedFrom<SkillEffect>()
                .Where(type => !type.IsAbstract && !type.ContainsGenericParameters && type.IsSerializable &&
                    type.GetConstructor(Type.EmptyTypes) != null).OrderBy(type => type.FullName).ToArray();
            _conditionTypes = TypeCache.GetTypesDerivedFrom<CastConditionBase>()
                .Where(type => type.IsClass && !type.IsAbstract && !type.ContainsGenericParameters && type.IsSerializable &&
                    type.GetConstructor(Type.EmptyTypes) != null).OrderBy(type => type.FullName).ToArray();
            if (!table)
            {
                EntityTable entities = AssetDatabase.LoadAssetAtPath<EntityTable>(EntityTable.ASSET_PATH);
                if (entities)
                    table = entities.entityResConfigs.FirstOrDefault(entry => entry.config && entry.config.skillTable)?.config.skillTable;
            }
            _preview = new BattlePreviewViewport();
            CreateHitRangePreview();
            BindTable();
            Undo.undoRedoPerformed += OnUndo;
            EditorApplication.update += OnUpdate;
        }

        private void OnDisable()
        {
            Undo.undoRedoPerformed -= OnUndo;
            EditorApplication.update -= OnUpdate;
            ClearAnimation();
            ClearTimeline();
            _preview?.Dispose();
            if (_hitRangeMesh) DestroyImmediate(_hitRangeMesh);
            foreach (Material material in _previewMaterials) DestroyImmediate(material);
            _previewMaterials.Clear();
            _serializedSkill?.Dispose();
        }

        private void BindTable(float previewTick = 0f)
        {
            _serializedSkill?.Dispose();
            _serializedSkill = null;
            selectedSkill = table && table.skills != null && table.skills.Length > 0
                ? Mathf.Clamp(selectedSkill, 0, table.skills.Length - 1) : -1;
            _tick = selectedSkill >= 0 && table.skills[selectedSkill]
                ? Mathf.Min(previewTick, table.skills[selectedSkill].durationTicks) : 0f;
            _playing = false;
            GameObject prefab = table ? table.previewPrefab : null;
            if (!table || _modelPrefab != prefab || !_model)
            {
                _modelPrefab = prefab;
                RebuildModel();
            }
        }

        private void OnProjectChange()
        {
            if (table || (_serializedSkill == null && !_model)) return;
            BindTable();
            ClearTimeline();
            Repaint();
        }

        private void OnUndo()
        {
            BindTable(_tick);
            Repaint();
        }

        private void OnUpdate()
        {
            double now = EditorApplication.timeSinceStartup;
            if (_playing && table && selectedSkill >= 0 && selectedSkill < table.skills.Length && table.skills[selectedSkill])
            {
                _tick += (float)(now - _lastTime) * tickRate;
                float end = table.skills[selectedSkill].durationTicks;
                if (_tick >= end)
                {
                    if (loopPreview && end > 0) _tick %= end;
                    else { _tick = end; _playing = false; }
                }
                Repaint();
            }
            _lastTime = now;
        }

        private void OnGUI()
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                EditorGUI.BeginChangeCheck();
                table = (SkillTable)EditorGUILayout.ObjectField(table, typeof(SkillTable), false, GUILayout.Width(280));
                if (EditorGUI.EndChangeCheck()) BindTable();
                if (table)
                {
                    GUILayout.Label("预览模型", GUILayout.Width(60));
                    EditorGUI.BeginChangeCheck();
                    GameObject prefab = (GameObject)EditorGUILayout.ObjectField(table.previewPrefab,
                        typeof(GameObject), false, GUILayout.Width(210));
                    if (EditorGUI.EndChangeCheck())
                    {
                        Undo.RecordObject(table, "绑定预览模型");
                        table.previewPrefab = prefab;
                        EditorUtility.SetDirty(table);
                        _modelPrefab = prefab;
                        RebuildModel();
                    }
                    if (GUILayout.Button("刷新模型", EditorStyles.toolbarButton)) RebuildModel();
                    if (GUILayout.Button("居中", EditorStyles.toolbarButton)) FrameModel();
                }
                GUILayout.FlexibleSpace();
                using (new EditorGUI.DisabledScope(!table))
                    if (GUILayout.Button("保存", EditorStyles.toolbarButton))
                    {
                        AssetDatabase.SaveAssetIfDirty(table);
                        foreach (SkillConfig skill in table.skills)
                            if (skill) AssetDatabase.SaveAssetIfDirty(skill);
                    }
            }
            if (!table) { EditorGUILayout.HelpBox("请选择 SkillTable。", MessageType.Info); return; }
            if (selectedSkill >= table.skills.Length) selectedSkill = -1;
            using (new EditorGUILayout.HorizontalScope())
            {
                DrawSkills();
                SkillConfig skill = selectedSkill >= 0 ? table.skills[selectedSkill] : null;
                if (_serializedSkill?.targetObject != skill)
                {
                    _serializedSkill?.Dispose();
                    _serializedSkill = skill ? new SerializedObject(skill) : null;
                }
                _serializedSkill?.Update();
                using (new EditorGUILayout.VerticalScope(GUILayout.ExpandWidth(true)))
                {
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        using (new EditorGUILayout.VerticalScope(GUILayout.ExpandWidth(true)))
                        {
                            DrawPreview(skill);
                        }
                        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox, GUILayout.Width(330)))
                        {
                            if (skill) DrawEffects(_serializedSkill);
                        }
                    }
                    if (skill) DrawTracks(_serializedSkill);
                }
            }
            if (_serializedSkill != null && SkillAssetUtils.ApplyEffectProperties(_serializedSkill)) Repaint();
        }

        private void DrawSkills()
        {
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox, GUILayout.Width(230)))
            {
                _search = EditorGUILayout.TextField(_search, EditorStyles.toolbarSearchField);
                _skillScroll = EditorGUILayout.BeginScrollView(_skillScroll);
                if (string.IsNullOrEmpty(_search))
                {
                    if (_skillList == null || !((List<SkillConfig>)_skillList.list).SequenceEqual(table.skills))
                        BuildSkillList();
                    _skillList.draggable = !EditorApplication.isPlayingOrWillChangePlaymode;
                    _skillList.index = selectedSkill;
                    _skillList.DoLayoutList();
                }
                else
                {
                    for (int i = 0; i < table.skills.Length; i++)
                    {
                        SkillConfig skill = table.skills[i];
                        string label = skill ? skill.skillName : "缺少技能配置";
                        if (label.IndexOf(_search, StringComparison.OrdinalIgnoreCase) < 0) continue;
                        if (GUILayout.Toggle(selectedSkill == i, label, "Button")) SelectSkill(i);
                    }
                }
                EditorGUILayout.EndScrollView();
                if (GUILayout.Button("新建技能"))
                {
                    SkillConfig skill = SkillAssetUtils.CreateSkill(table, (uint)tickRate);
                    if (!skill) return;
                    SkillConfig[] entries = table.skills;
                    selectedSkill = entries.Length;
                    Array.Resize(ref entries, entries.Length + 1);
                    entries[selectedSkill] = skill;
                    table.skills = entries;
                    EditorUtility.SetDirty(table);
                    AssetDatabase.SaveAssetIfDirty(table);
                    _search = "";
                    _tick = 0;
                    _playing = false;
                }
                using (new EditorGUI.DisabledScope(selectedSkill < 0 || EditorApplication.isPlayingOrWillChangePlaymode))
                    if (GUILayout.Button("删除技能")) DeleteSelectedSkill();
            }
        }

        private void BuildSkillList()
        {
            List<SkillConfig> skills = table.skills.ToList();
            _skillList = SkillAssetUtils.CreateSkillList(skills, true);
            _skillList.onSelectCallback = list => SelectSkill(list.index);
            _skillList.onReorderCallbackWithDetails = (list, from, to) =>
            {
                string error = SkillAssetUtils.ApplySkillOrder(table, skills.ToArray());
                if (error != null)
                {
                    skills.Clear();
                    skills.AddRange(table.skills);
                    list.index = from;
                    EditorUtility.DisplayDialog("技能排序失败", error, "确定");
                }
                SelectSkill(list.index);
            };
        }

        private void SelectSkill(int index)
        {
            if (selectedSkill == index) return;
            selectedSkill = index;
            _tick = 0;
            _playing = false;
        }

        private void DeleteSelectedSkill()
        {
            SkillConfig skill = table.skills[selectedSkill];
            if (skill)
            {
                string message = $"将技能「{skill.skillName}」的整个目录移到回收站，包括技能配置、动画和位移资源。" +
                    "\n同时移除技能表引用及行为图中的对应节点和连线，清空对应的被动行为和行为树技能引用。" +
                    "\n仅重排当前实体的技能序号并同步更新引用。此操作无法通过 Unity 撤销。";
                if (!EditorUtility.DisplayDialog("删除技能", message, "删除", "取消")) return;

                string error = SkillAssetUtils.DeleteSkill(table, skill);
                if (!string.IsNullOrEmpty(error))
                {
                    EditorUtility.DisplayDialog("删除技能失败", error, "确定");
                    return;
                }
            }
            else
            {
                Undo.RecordObject(table, "删除缺失技能条目");
                table.skills = table.skills.Where((_, index) => index != selectedSkill).ToArray();
                EditorUtility.SetDirty(table);
                AssetDatabase.SaveAssetIfDirty(table);
            }

            ClearAnimation();
            ClearTimeline();
            BindTable();
            GUIUtility.ExitGUI();
        }

        private static string[] GetConditionOptions(Type enumType)
        {
            return Enum.GetNames(enumType).Where(name => name != nameof(LocomotionState.None)).ToArray();
        }

        private static void DrawExcludedValues<T>(SerializedProperty values, GUIContent label, string[] options) where T : Enum
        {
            int mask = 0;
            for (int i = 0; i < values.arraySize; i++)
            {
                uint value = values.GetArrayElementAtIndex(i).uintValue;
                string name = Enum.GetName(typeof(T), value);
                int index = Array.IndexOf(options, name);
                if (index >= 0) mask |= 1 << index;
            }

            EditorGUI.BeginChangeCheck();
            int selected = EditorGUILayout.MaskField(label, mask, options);
            if (!EditorGUI.EndChangeCheck()) return;

            values.ClearArray();
            for (int i = 0; i < options.Length; i++)
            {
                if ((selected & (1 << i)) == 0) continue;
                int index = values.arraySize++;
                values.GetArrayElementAtIndex(index).uintValue = Convert.ToUInt32(Enum.Parse(typeof(T), options[i]));
            }
        }

        private static bool DrawMoveButtons(SerializedProperty entries, int index)
        {
            using (new EditorGUI.DisabledScope(index == 0))
            {
                if (GUILayout.Button("↑", GUILayout.Width(24)))
                    return entries.MoveArrayElement(index, index - 1);
            }
            using (new EditorGUI.DisabledScope(index == entries.arraySize - 1))
            {
                if (GUILayout.Button("↓", GUILayout.Width(24)))
                    return entries.MoveArrayElement(index, index + 1);
            }
            return false;
        }

        private void DrawEffects(SerializedObject skill)
        {
            _effectScroll = EditorGUILayout.BeginScrollView(_effectScroll);
            if (SkillAssetUtils.DrawIdentity((SkillConfig)skill.targetObject)) skill.Update();
            EditorGUILayout.PropertyField(skill.FindProperty("cooldown"), new GUIContent("冷却"));
            EditorGUILayout.PropertyField(skill.FindProperty("durationTicks"), new GUIContent("持续 Tick"));
            EditorGUILayout.PropertyField(skill.FindProperty(nameof(SkillConfig.castDirectionSource)),
                new GUIContent("施法方向来源", "选择沿用当前朝向，或在施法时朝移动输入方向转身。"));
            EditorGUILayout.PropertyField(skill.FindProperty("controlPolicy"),
                new GUIContent("控制策略", "技能释放期间的控制策略，可组合选择锁定模型旋转和锁定视角旋转。"));
            SerializedProperty conditions = skill.FindProperty("castConditions");
            EditorGUILayout.LabelField("释放条件", EditorStyles.boldLabel);
            for (int i = 0; i < conditions.arraySize; i++)
            {
                SerializedProperty condition = conditions.GetArrayElementAtIndex(i);
                using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                {
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        string name = condition.managedReferenceValue?.GetType().Name ?? "缺失条件";
                        condition.isExpanded = EditorGUILayout.Foldout(condition.isExpanded, name, true);
                        if (DrawMoveButtons(conditions, i)) break;
                        if (GUILayout.Button("×", GUILayout.Width(24)))
                        { conditions.DeleteArrayElementAtIndex(i); break; }
                    }
                    if (!condition.isExpanded || condition.managedReferenceValue == null) continue;

                    EditorGUILayout.PropertyField(condition.FindPropertyRelative(nameof(CastConditionBase.isActive)),
                        new GUIContent("启用释放条件"));
                    if (condition.managedReferenceValue is StateCastCondition)
                    {
                        DrawExcludedValues<LocomotionState>(
                            condition.FindPropertyRelative(nameof(StateCastCondition.exclusiveStates)),
                            new GUIContent("禁止释放的移动状态"), LocomotionStateNames);
                        DrawExcludedValues<MovementMode>(
                            condition.FindPropertyRelative(nameof(StateCastCondition.exclusiveModes)),
                            new GUIContent("禁止释放的移动模式"), MovementModeNames);
                    }
                    else
                    {
                        SerializedProperty child = condition.Copy();
                        SerializedProperty end = child.GetEndProperty();
                        bool enter = true;
                        while (child.NextVisible(enter) && !SerializedProperty.EqualContents(child, end))
                        {
                            if (child.name != nameof(CastConditionBase.isActive))
                                EditorGUILayout.PropertyField(child, true);
                            enter = false;
                        }
                    }
                }
            }
            EditorGUILayout.Space();
            if (EditorGUILayout.DropdownButton(new GUIContent("添加条件"), FocusType.Keyboard))
            {
                var menu = new GenericMenu();
                var target = (SkillConfig)skill.targetObject;
                foreach (Type type in _conditionTypes)
                    menu.AddItem(new GUIContent(type.Name), false, () => AddCondition(target, type));
                menu.ShowAsContext();
            }
            EditorGUILayout.Space();
            Rect separator = EditorGUILayout.GetControlRect(false, 1);
            EditorGUI.DrawRect(separator, new Color(0.5f, 0.5f, 0.5f, 0.6f));
            EditorGUILayout.Space();
            DrawInterruptRules(skill);
            EditorGUILayout.Space();
            separator = EditorGUILayout.GetControlRect(false, 1);
            EditorGUI.DrawRect(separator, new Color(0.5f, 0.5f, 0.5f, 0.6f));
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("技能效果", EditorStyles.boldLabel);
            SerializedProperty effects = skill.FindProperty("effects");
            for (int i = 0; i < effects.arraySize; i++)
            {
                SerializedProperty effect = effects.GetArrayElementAtIndex(i);
                using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                {
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        string name = GetEffectDisplayName(effect.managedReferenceValue?.GetType());
                        effect.isExpanded = EditorGUILayout.Foldout(effect.isExpanded, name, true);
                        if (DrawMoveButtons(effects, i)) break;
                        if (GUILayout.Button("×", GUILayout.Width(24)))
                        { effects.DeleteArrayElementAtIndex(i); break; }
                    }
                    if (effect.isExpanded)
                    {
                        SerializedProperty child = effect.Copy();
                        SerializedProperty end = child.GetEndProperty();
                        object effectValue = effect.managedReferenceValue;
                        bool enter = true;
                        while (child.NextVisible(enter) && !SerializedProperty.EqualContents(child, end))
                        {
                            if (child.name == nameof(SkillEffect.isActive))
                                EditorGUILayout.PropertyField(child, new GUIContent("启用技能效果"));
                            else if (effectValue is HitBoxSkillEffect) DrawHitBoxField(child);
                            else if (effectValue is SectorAttackSkillEffect) DrawSectorAttackField(child);
                            else if (effectValue is WeaponCapsuleSkillEffect) DrawWeaponCapsuleField(child);
                            else if (effectValue is WeaponAnchorSweepSkillEffect) DrawWeaponAnchorSweepField(child);
                            else if (effectValue is AnimationSkillEffect)
                            {
                                bool useRootMotion = effect.FindPropertyRelative(nameof(AnimationSkillEffect.enableRootMotion)).boolValue;
                                switch (child.name)
                                {
                                    case nameof(AnimationSkillEffect.clip):
                                        SkillAssetUtils.DrawLocalAsset(child, new GUIContent("动画片段"), typeof(AnimationClip));
                                        break;
                                    case nameof(AnimationSkillEffect.enableRootMotion):
                                        EditorGUILayout.Space();
                                        Rect rootMotionSeparator = EditorGUILayout.GetControlRect(false, 1);
                                        EditorGUI.DrawRect(rootMotionSeparator, new Color(0.5f, 0.5f, 0.5f, 0.6f));
                                        EditorGUILayout.Space();
                                        DrawAnimationField(child);
                                        break;
                                    case nameof(AnimationSkillEffect.motionData):
                                        if (useRootMotion)
                                        {
                                            SkillAssetUtils.DrawLocalAsset(child, new GUIContent("根运动数据"), typeof(BakedAnimMotionData));
                                            if (!child.objectReferenceValue)
                                                EditorGUILayout.HelpBox("请为当前动画烘焙或选择根运动数据。", MessageType.Info);
                                        }
                                        break;
                                    case nameof(AnimationSkillEffect.ignoreY):
                                    case nameof(AnimationSkillEffect.collisionPolicy):
                                        if (useRootMotion) DrawAnimationField(child);
                                        break;
                                    default:
                                        DrawAnimationField(child);
                                        break;
                                }
                            }
                            else if (effectValue is VerticalVelocitySkillEffect && child.name == nameof(VerticalVelocitySkillEffect.Speed))
                                EditorGUILayout.PropertyField(child, new GUIContent("垂直速度",
                                    "在起始 Tick 设置一次世界 Y 轴速度，单位为米/秒。正值向上，负值向下，后续由重力处理。"));
                            else EditorGUILayout.PropertyField(child, true);
                            enter = false;
                        }
                        if (effectValue is AnimationSkillEffect)
                        {
                            var clip = (AnimationClip)effect.FindPropertyRelative(nameof(AnimationSkillEffect.clip)).objectReferenceValue;
                            using (new EditorGUI.DisabledScope(!clip))
                                if (GUILayout.Button("烘焙根运动"))
                                    AnimationMotionBakerWindow.Open((SkillConfig)skill.targetObject, _modelPrefab, clip,
                                        effect.FindPropertyRelative(nameof(SkillEffect.effectId)).uintValue);
                        }
                    }
                }
            }
            EditorGUILayout.Space();
            if (EditorGUILayout.DropdownButton(new GUIContent("添加效果"), FocusType.Keyboard))
            {
                var menu = new GenericMenu();
                var target = (SkillConfig)skill.targetObject;
                foreach (Type type in _effectTypes)
                    menu.AddItem(new GUIContent(GetEffectDisplayName(type)), false, () => AddEffect(target, type));
                menu.ShowAsContext();
            }
            EditorGUILayout.EndScrollView();
        }

        private static void DrawHitBoxField(SerializedProperty field)
        {
            switch (field.name)
            {
                case nameof(HitBoxSkillEffect.hitBoxPivot):
                    EditorGUILayout.PropertyField(field, new GUIContent("中心偏移", "相对角色朝向的本地坐标。"));
                    break;
                case nameof(HitBoxSkillEffect.hitBoxRotation):
                    Rect rect = EditorGUILayout.GetControlRect();
                    GUIContent label = new GUIContent("本地旋转", "相对角色朝向的欧拉角，单位为度。");
                    using (var property = new EditorGUI.PropertyScope(rect, label, field))
                    {
                        EditorGUI.BeginChangeCheck();
                        Vector3 angles = EditorGUI.Vector3Field(rect, property.content, field.quaternionValue.eulerAngles);
                        if (EditorGUI.EndChangeCheck()) field.quaternionValue = Quaternion.Euler(angles);
                    }
                    break;
                case nameof(HitBoxSkillEffect.hitBoxSize):
                    EditorGUILayout.PropertyField(field, new GUIContent("盒尺寸", "盒子在各轴上的完整尺寸。"));
                    break;
                default:
                    EditorGUILayout.PropertyField(field, true);
                    break;
            }
        }

        private static void DrawSectorAttackField(SerializedProperty field)
        {
            GUIContent label = field.name switch
            {
                nameof(SkillEffect.startTick) => new GUIContent("起始 Tick"),
                nameof(SkillEffect.durationTicks) => new GUIContent("持续 Tick"),
                nameof(SectorAttackSkillEffect.radius) => new GUIContent("半径", "扇形在底面上的最大检测距离。"),
                nameof(SectorAttackSkillEffect.angle) => new GUIContent("角度", "以检测方向为中线的总张角，单位为度。"),
                nameof(SectorAttackSkillEffect.height) => new GUIContent("检测高度", "从扇形起始点向上延伸的高度。"),
                nameof(SectorAttackSkillEffect.rotationOffset) =>
                    new GUIContent("检测旋转偏移", "以检测起始点为旋转中心，相对角色朝向的本地欧拉角（度）。Y 轴正值向右偏转。"),
                nameof(SectorAttackSkillEffect.originOffset) =>
                    new GUIContent("检测起始点", "扇形底面的圆心，相对角色位置和朝向的本地偏移。受击碰撞体中心落在范围内时命中。"),
                _ => null
            };
            if (label == null) EditorGUILayout.PropertyField(field, true);
            else EditorGUILayout.PropertyField(field, label, true);
        }

        private static void DrawWeaponCapsuleField(SerializedProperty field)
        {
            GUIContent label = field.name switch
            {
                nameof(SkillEffect.startTick) => new GUIContent("起始 Tick"),
                nameof(SkillEffect.durationTicks) => new GUIContent("持续 Tick"),
                nameof(WeaponCapsuleSkillEffect.weaponHeight) =>
                    new GUIContent("胶囊总长", "沿武器挂点局部 +Z 方向延伸，包含两端半球。实际总长至少为两倍半径。"),
                nameof(WeaponCapsuleSkillEffect.weaponRadius) =>
                    new GUIContent("胶囊半径", "武器胶囊查询使用的世界空间半径。"),
                nameof(WeaponCapsuleSkillEffect.hitRate) =>
                    new GUIContent("检测次数", "从窗口首 Tick 开始分布检测。次数最多为窗口 Tick 数的一半，单 Tick 窗口检测一次。"),
                _ => null
            };
            if (label == null) EditorGUILayout.PropertyField(field, true);
            else EditorGUILayout.PropertyField(field, label, true);
        }

        private static void DrawWeaponAnchorSweepField(SerializedProperty field)
        {
            GUIContent label = field.name switch
            {
                nameof(SkillEffect.startTick) => new GUIContent("起始 Tick"),
                nameof(SkillEffect.durationTicks) => new GUIContent("持续 Tick"),
                nameof(WeaponAnchorSweepSkillEffect.samplePoints) =>
                    new GUIContent("采样点", "以武器挂点为原点和朝向的偏移，单位为米。沿武器依次排列，至少配置两个点。"),
                _ => null
            };
            if (label == null) EditorGUILayout.PropertyField(field, true);
            else EditorGUILayout.PropertyField(field, label, true);
        }

        private static void DrawAnimationField(SerializedProperty field)
        {
            GUIContent label = field.name switch
            {
                nameof(AnimationSkillEffect.sampleOffset) =>
                    new GUIContent("采样偏移（Tick）", "动画和根运动的起始采样位置。"),
                nameof(AnimationSkillEffect.enableRootMotion) => new GUIContent("启用根运动"),
                nameof(AnimationSkillEffect.ignoreY) =>
                    new GUIContent("忽略 Y 轴根运动", "勾选后只应用动画的 XZ 位移，运行时由重力驱动 Y 轴。取消勾选后使用动画的 XYZ 位移。"),
                nameof(AnimationSkillEffect.collisionPolicy) => new GUIContent("碰撞策略"),
                nameof(AnimationSkillEffect.blendIn) =>
                    new GUIContent("淡入（秒）", "从移动动画或上一动作切入此动作。设为 0 时立即切换。"),
                nameof(AnimationSkillEffect.blendOut) =>
                    new GUIContent("淡出（秒）", "此动作结束或被打断后过渡回移动动画。设为 0 时立即切换。"),
                _ => null
            };
            if (label == null) EditorGUILayout.PropertyField(field, true);
            else EditorGUILayout.PropertyField(field, label, true);
        }

        private static string GetEffectDisplayName(Type type)
        {
            if (type == typeof(AnimationSkillEffect)) return "动画";
            if (type == typeof(SectorAttackSkillEffect)) return "扇形范围攻击";
            if (type == typeof(WeaponCapsuleSkillEffect)) return "武器胶囊判定";
            if (type == typeof(WeaponAnchorSweepSkillEffect)) return "武器挂点扫掠";
            if (type == typeof(AttackAdsorptionSkillEffect)) return "攻击吸附";
            if (type == typeof(VerticalVelocitySkillEffect)) return "垂直瞬时速度";
            return type?.Name ?? "缺失效果";
        }

        private void DrawInterruptRules(SerializedObject skill)
        {
            EditorGUILayout.LabelField("中断窗口", EditorStyles.boldLabel);
            SerializedProperty rules = skill.FindProperty("interruptRules");
            for (int i = 0; i < rules.arraySize; i++)
            {
                SerializedProperty rule = rules.GetArrayElementAtIndex(i);
                using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                {
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        rule.isExpanded = EditorGUILayout.Foldout(rule.isExpanded, $"中断窗口 {i + 1}", true);
                        if (GUILayout.Button("×", GUILayout.Width(24)))
                        {
                            rules.DeleteArrayElementAtIndex(i);
                            break;
                        }
                    }
                    if (rule.isExpanded)
                    {
                        EditorGUILayout.PropertyField(rule.FindPropertyRelative("reason"), new GUIContent("中断原因"));
                        SerializedProperty start = rule.FindPropertyRelative("startTick");
                        SerializedProperty end = rule.FindPropertyRelative("endTick");
                        EditorGUI.BeginChangeCheck();
                        EditorGUILayout.PropertyField(start, new GUIContent("开始 Tick"));
                        EditorGUILayout.PropertyField(end, new GUIContent("结束 Tick"));
                        if (EditorGUI.EndChangeCheck())
                        {
                            start.intValue = Math.Max(0, start.intValue);
                            end.intValue = Math.Max(start.intValue, end.intValue);
                        }
                    }
                }
            }
            if (GUILayout.Button("添加中断窗口"))
            {
                skill.ApplyModifiedProperties();
                AddInterruptRule((SkillConfig)skill.targetObject);
                skill.Update();
            }
        }

        private void AddInterruptRule(SkillConfig target)
        {
            if (!target) return;
            using (var serialized = new SerializedObject(target))
            {
                SerializedProperty rules = serialized.FindProperty("interruptRules");
                int index = rules.arraySize++;
                SerializedProperty rule = rules.GetArrayElementAtIndex(index);
                rule.FindPropertyRelative("startTick").intValue = 0;
                rule.FindPropertyRelative("endTick").intValue = (int)Math.Min(int.MaxValue,
                    serialized.FindProperty("durationTicks").longValue);
                rule.FindPropertyRelative("reason").enumValueIndex = 0;
                rule.isExpanded = true;
                serialized.ApplyModifiedProperties();
            }
            Repaint();
        }

        private void DrawTracks(SerializedObject skill)
        {
            DrawTrackSplitter();
            SyncTimeline(skill);
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox, GUILayout.Height(Mathf.Clamp(trackHeight, 140, Mathf.Max(140, position.height - 220)))))
            {
                DrawPlaybackControls(skill.FindProperty("durationTicks").longValue);
                using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
                {
                    GUILayout.Label("技能编辑轨道", EditorStyles.miniBoldLabel);
                    GUILayout.FlexibleSpace();
                    using (new EditorGUI.DisabledScope(_dragTrack >= 0))
                        _pixelsPerTick = GUILayout.HorizontalSlider(_pixelsPerTick, 2, 24, GUILayout.Width(100));
                    if (GUILayout.Button("添加轨道", EditorStyles.toolbarDropDown, GUILayout.Width(85)))
                    {
                        var menu = new GenericMenu();
                        var target = (SkillConfig)skill.targetObject;
                        foreach (Type type in _effectTypes)
                            menu.AddItem(new GUIContent("技能效果/" + GetEffectDisplayName(type)), false, () => AddEffect(target, type));
                        menu.AddItem(new GUIContent("中断窗口"), false, () => AddInterruptRule(target));
                        menu.ShowAsContext();
                    }
                }
                SerializedProperty effects = skill.FindProperty("effects");
                SerializedProperty rules = skill.FindProperty("interruptRules");
                int trackCount = effects.arraySize + rules.arraySize;
                long length = Math.Max(1, skill.FindProperty("durationTicks").longValue);
                for (int i = 0; i < rules.arraySize; i++)
                    length = Math.Max(length, rules.GetArrayElementAtIndex(i).FindPropertyRelative("endTick").longValue);
                for (int i = 0; i < effects.arraySize; i++)
                {
                    SerializedProperty effect = effects.GetArrayElementAtIndex(i);
                    if (effect.managedReferenceValue == null) continue;
                    length = Math.Max(length, effect.FindPropertyRelative("startTick").longValue +
                        effect.FindPropertyRelative("durationTicks").longValue);
                }
                Rect viewport = GUILayoutUtility.GetRect(0, 70, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
                Event wheel = Event.current;
                if (wheel.type == EventType.ScrollWheel && wheel.control && viewport.Contains(wheel.mousePosition) && _dragTrack < 0 && !_scrubbing)
                {
                    float anchor = Mathf.Max(0, (wheel.mousePosition.x - viewport.x + _trackScroll.x - 180) / _pixelsPerTick);
                    float previousScale = _pixelsPerTick;
                    _pixelsPerTick = Mathf.Clamp(previousScale * Mathf.Exp(-wheel.delta.y * 0.08f), 2, 24);
                    _trackScroll.x = Mathf.Max(0, _trackScroll.x + anchor * (_pixelsPerTick - previousScale));
                    wheel.Use();
                    Repaint();
                }
                Rect canvas = new Rect(0, 0, Mathf.Max(viewport.width - 16, 180 + length * _pixelsPerTick + 20),
                    Mathf.Max(viewport.height - 16, 28 + trackCount * 38));
                _trackScroll = GUI.BeginScrollView(viewport, _trackScroll, canvas);
                EditorGUI.DrawRect(canvas, new Color(0.13f, 0.13f, 0.13f));
                EditorGUI.DrawRect(new Rect(canvas.x, canvas.y, canvas.width, 24), new Color(0.19f, 0.19f, 0.19f));
                float origin = canvas.x + 180;
                int control = GUIUtility.GetControlID(FocusType.Keyboard);
                Event current = Event.current;
                if (current.type == EventType.KeyDown && current.keyCode == KeyCode.Space &&
                    GUIUtility.keyboardControl == control && !EditorGUIUtility.editingTextField && GUIUtility.hotControl == 0)
                {
                    TogglePlayback(skill.FindProperty("durationTicks").longValue);
                    current.Use();
                }
                Rect ruler = new Rect(origin, canvas.y, canvas.width - 180, 24);
                if (current.type == EventType.MouseDown && current.button == 0 && ruler.Contains(current.mousePosition))
                {
                    GUIUtility.hotControl = control;
                    GUIUtility.keyboardControl = control;
                    EditorGUIUtility.editingTextField = false;
                    _scrubbing = true;
                    _playing = false;
                    _tick = Mathf.Clamp(Mathf.Round((current.mousePosition.x - origin) / _pixelsPerTick), 0,
                        skill.FindProperty("durationTicks").longValue);
                    current.Use();
                    Repaint();
                }
                if (GUIUtility.hotControl == control && _scrubbing)
                {
                    if (current.type == EventType.MouseDrag)
                    {
                        _tick = Mathf.Clamp(Mathf.Round((current.mousePosition.x - origin) / _pixelsPerTick), 0,
                            skill.FindProperty("durationTicks").longValue);
                        current.Use();
                        Repaint();
                    }
                    else if (current.rawType == EventType.MouseUp)
                    {
                        _scrubbing = false;
                        GUIUtility.hotControl = 0;
                        current.Use();
                    }
                }
                int step = Mathf.Max(1, Mathf.CeilToInt(45 / _pixelsPerTick));
                // 仅绘制可见刻度，长技能不会生成与总 Tick 数等量的 GUI 操作。
                long first = Math.Max(0, (long)((_trackScroll.x - 180) / _pixelsPerTick) / step * step);
                long last = Math.Min(length, (long)((_trackScroll.x + position.width) / _pixelsPerTick));
                for (long tick = first; tick <= last; tick += step)
                {
                    float x = origin + tick * _pixelsPerTick;
                    EditorGUI.DrawRect(new Rect(x, canvas.y + 22, 1, canvas.height - 22), new Color(1, 1, 1, 0.08f));
                    GUI.Label(new Rect(x + 2, canvas.y, 55, 20), tick.ToString(), EditorStyles.miniLabel);
                }
                for (int i = 0; i < trackCount; i++)
                {
                    bool isInterrupt = i >= effects.arraySize;
                    SerializedProperty entry = isInterrupt
                        ? rules.GetArrayElementAtIndex(i - effects.arraySize) : effects.GetArrayElementAtIndex(i);
                    if (!isInterrupt && entry.managedReferenceValue == null) continue;
                    long start = entry.FindPropertyRelative("startTick").longValue;
                    long duration = isInterrupt ? entry.FindPropertyRelative("endTick").longValue - start
                        : entry.FindPropertyRelative("durationTicks").longValue;
                    string label = isInterrupt
                        ? $"中断窗口 {i - effects.arraySize + 1} · {(SkillInterruptReason)entry.FindPropertyRelative("reason").enumValueIndex}"
                        : _timelineClips[i].displayName;
                    string tooltip = label;
                    if (!isInterrupt && entry.managedReferenceValue is AnimationSkillEffect)
                    {
                        float blendIn = entry.FindPropertyRelative(nameof(AnimationSkillEffect.blendIn)).floatValue;
                        float blendOut = entry.FindPropertyRelative(nameof(AnimationSkillEffect.blendOut)).floatValue;
                        tooltip = $"{label}\n淡入 {blendIn} 秒\n淡出 {blendOut} 秒";
                    }
                    float y = canvas.y + 28 + i * 38;
                    EditorGUI.DrawRect(new Rect(canvas.x, y - 2, canvas.width, 36), new Color(1, 1, 1, i % 2 == 0 ? 0.025f : 0.055f));
                    EditorGUI.DrawRect(new Rect(canvas.x, y - 2, 178, 36), new Color(0.20f, 0.20f, 0.20f));
                    EditorGUI.DrawRect(new Rect(canvas.x, y - 2, 3, 36), isInterrupt ? new Color(0.85f, 0.55f, 0.25f) : new Color(0.28f, 0.55f, 0.72f));
                    GUI.Label(new Rect(canvas.x + 10, y + 2, 165, 24), new GUIContent(label, tooltip), EditorStyles.miniBoldLabel);
                    Rect bar = new Rect(origin + start * _pixelsPerTick, y, Mathf.Max(12, duration * _pixelsPerTick), 24);
                    EditorGUI.DrawRect(bar, _selectedTrack == i ? new Color(0.28f, 0.52f, 0.68f) : new Color(0.23f, 0.33f, 0.40f));
                    EditorGUI.DrawRect(new Rect(bar.x, bar.y, bar.width, 3), new Color(0.4f, 0.7f, 0.88f));
                    GUI.Label(new Rect(bar.x + 8, bar.y + 2, Mathf.Max(0, bar.width - 16), 20), new GUIContent($"{start} – {start + duration}", tooltip), EditorStyles.whiteMiniLabel);
                    float edgeWidth = Mathf.Min(8, bar.width * 0.5f);
                    Rect left = new Rect(bar.x, bar.y, edgeWidth, bar.height);
                    Rect right = new Rect(bar.xMax - edgeWidth, bar.y, edgeWidth, bar.height);
                    EditorGUI.DrawRect(left, new Color(1, 1, 1, 0.4f));
                    EditorGUI.DrawRect(right, new Color(1, 1, 1, 0.4f));
                    // 光标区域互不重叠，避免整段移动光标覆盖两端的拉伸光标。
                    if (_dragTrack < 0)
                    {
                        Rect middle = new Rect(left.xMax, bar.y, Mathf.Max(0, bar.width - edgeWidth * 2), bar.height);
                        EditorGUIUtility.AddCursorRect(middle, MouseCursor.MoveArrow, control);
                        EditorGUIUtility.AddCursorRect(left, MouseCursor.ResizeHorizontal, control);
                        EditorGUIUtility.AddCursorRect(right, MouseCursor.ResizeHorizontal, control);
                    }
                    if (current.type == EventType.MouseDown && current.button == 0 && bar.Contains(current.mousePosition))
                    {
                        GUIUtility.hotControl = control;
                        GUIUtility.keyboardControl = control;
                        EditorGUIUtility.editingTextField = false;
                        _selectedTrack = i;
                        _dragTrack = i;
                        _dragEdge = left.Contains(current.mousePosition) ? -1 : right.Contains(current.mousePosition) ? 1 : 0;
                        _dragMouseX = current.mousePosition.x;
                        _dragStart = start;
                        _dragDuration = duration;
                        _playing = false;
                        Undo.IncrementCurrentGroup();
                        _trackUndoGroup = Undo.GetCurrentGroup();
                        Undo.SetCurrentGroupName("编辑技能轨道");
                        current.Use();
                    }
                }
                if (GUIUtility.hotControl == control && _dragTrack >= 0)
                {
                    EditorGUIUtility.AddCursorRect(canvas, _dragEdge == 0 ? MouseCursor.MoveArrow : MouseCursor.ResizeHorizontal, control);
                    if (current.type == EventType.MouseDrag)
                    {
                        long delta = (long)Math.Round((current.mousePosition.x - _dragMouseX) / _pixelsPerTick);
                        long end = _dragStart + _dragDuration;
                        long start = _dragStart;
                        long limit = Math.Max(0, skill.FindProperty("durationTicks").longValue);
                        if (_dragEdge < 0) start = Math.Clamp(_dragStart + delta, 0, end);
                        else if (_dragEdge > 0) end = Math.Clamp(end + delta, start, Math.Max(start, limit));
                        else
                        {
                            start = Math.Clamp(_dragStart + delta, 0, Math.Max(0, limit - _dragDuration));
                            end = start + _dragDuration;
                        }
                        bool isInterrupt = _dragTrack >= effects.arraySize;
                        SerializedProperty entry = isInterrupt
                            ? rules.GetArrayElementAtIndex(_dragTrack - effects.arraySize)
                            : effects.GetArrayElementAtIndex(_dragTrack);
                        if (isInterrupt)
                        {
                            start = Math.Min(start, int.MaxValue);
                            end = Math.Min(end, int.MaxValue);
                        }
                        entry.FindPropertyRelative("startTick").longValue = start;
                        entry.FindPropertyRelative(isInterrupt ? "endTick" : "durationTicks").longValue =
                            isInterrupt ? end : end - start;
                        current.Use();
                        Repaint();
                    }
                    else if (current.rawType == EventType.MouseUp)
                    {
                        skill.ApplyModifiedProperties();
                        Undo.CollapseUndoOperations(_trackUndoGroup);
                        _dragTrack = -1;
                        GUIUtility.hotControl = 0;
                        current.Use();
                    }
                }
                if (current.type == EventType.MouseDown && current.button == 0 && canvas.Contains(current.mousePosition))
                {
                    GUIUtility.keyboardControl = control;
                    EditorGUIUtility.editingTextField = false;
                    int row = Mathf.FloorToInt((current.mousePosition.y - canvas.y - 28) / 38);
                    _selectedTrack = row >= 0 && row < trackCount ? row : -1;
                    current.Use();
                    Repaint();
                }
                float playhead = origin + _tick * _pixelsPerTick;
                EditorGUI.DrawRect(new Rect(playhead, canvas.y + 22, 1, canvas.height - 22), new Color(0.9f, 0.9f, 0.9f));
                EditorGUI.DrawRect(new Rect(playhead - 4, canvas.y + 15, 9, 9), new Color(0.4f, 0.7f, 0.88f));
                GUI.EndScrollView();
            }
        }

        private void DrawPlaybackControls(long duration)
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                if (GUILayout.Button(_playing ? "暂停" : "播放", EditorStyles.toolbarButton, GUILayout.Width(45)))
                {
                    TogglePlayback(duration);
                }
                if (GUILayout.Button("停止", EditorStyles.toolbarButton, GUILayout.Width(45)))
                {
                    _playing = false;
                    _tick = 0;
                    Repaint();
                }
                EditorGUI.BeginChangeCheck();
                float tick = EditorGUILayout.Slider(_tick, 0, duration, GUILayout.MinWidth(100));
                if (EditorGUI.EndChangeCheck())
                {
                    _tick = Mathf.Round(tick);
                    _playing = false;
                    Repaint();
                }
                tickRate = Mathf.Max(1, EditorGUILayout.IntField(tickRate, GUILayout.Width(45)));
                GUILayout.Label("Tick/s", GUILayout.Width(40));
                loopPreview = GUILayout.Toggle(loopPreview, "循环", EditorStyles.toolbarButton, GUILayout.Width(45));
            }
        }

        private void TogglePlayback(long duration)
        {
            if (_tick >= duration) _tick = 0;
            _playing = !_playing;
            _lastTime = EditorApplication.timeSinceStartup;
            Repaint();
        }

        private void DrawTrackSplitter()
        {
            Rect rect = GUILayoutUtility.GetRect(0, 6, GUILayout.ExpandWidth(true));
            EditorGUI.DrawRect(rect, new Color(0.1f, 0.1f, 0.1f));
            EditorGUI.DrawRect(new Rect(rect.center.x - 18, rect.y + 2, 36, 2), new Color(0.4f, 0.4f, 0.4f));
            EditorGUIUtility.AddCursorRect(rect, MouseCursor.ResizeVertical);
            int control = GUIUtility.GetControlID(FocusType.Passive);
            Event current = Event.current;
            if (current.type == EventType.MouseDown && current.button == 0 && rect.Contains(current.mousePosition))
            {
                GUIUtility.hotControl = control;
                _resizeMouseY = GUIUtility.GUIToScreenPoint(current.mousePosition).y;
                _resizeHeight = trackHeight;
                current.Use();
            }
            else if (GUIUtility.hotControl == control && current.type == EventType.MouseDrag)
            {
                float delta = GUIUtility.GUIToScreenPoint(current.mousePosition).y - _resizeMouseY;
                trackHeight = Mathf.Clamp(_resizeHeight - delta, 140, Mathf.Max(140, position.height - 220));
                current.Use();
                Repaint();
            }
            else if (GUIUtility.hotControl == control && current.rawType == EventType.MouseUp)
            {
                GUIUtility.hotControl = 0;
                current.Use();
            }
        }

        private void ClearTimeline()
        {
            if (!_timeline) return;
            foreach (TrackAsset track in _timeline.GetOutputTracks().ToArray())
            {
                foreach (TimelineClip clip in track.GetClips())
                    if (clip.asset) DestroyImmediate(clip.asset);
                DestroyImmediate(track);
            }
            DestroyImmediate(_timeline);
            _timelineClips = Array.Empty<TimelineClip>();
        }

        private void SyncTimeline(SerializedObject skill)
        {
            SerializedProperty effects = skill.FindProperty("effects");
            if (!_timeline || _timelineClips.Length != effects.arraySize)
            {
                ClearTimeline();
                _timeline = CreateInstance<TimelineAsset>();
                _timeline.hideFlags = HideFlags.HideAndDontSave;
                _timelineClips = new TimelineClip[effects.arraySize];
                for (int i = 0; i < effects.arraySize; i++)
                {
                    var track = _timeline.CreateTrack<SkillEffectTimelineTrack>();
                    track.hideFlags = HideFlags.HideAndDontSave;
                    _timelineClips[i] = track.CreateClip<SkillEffectTimelineClip>();
                    _timelineClips[i].asset.hideFlags = HideFlags.HideAndDontSave;
                }
            }
            _timeline.editorSettings.frameRate = tickRate;
            for (int i = 0; i < effects.arraySize; i++)
            {
                SerializedProperty effect = effects.GetArrayElementAtIndex(i);
                if (effect.managedReferenceValue == null) continue;
                TimelineClip clip = _timelineClips[i];
                clip.displayName = GetEffectDisplayName(effect.managedReferenceValue.GetType());
                clip.GetParentTrack().name = clip.displayName;
                clip.start = (double)effect.FindPropertyRelative("startTick").longValue / tickRate;
                clip.duration = Math.Max(0.000001, (double)effect.FindPropertyRelative("durationTicks").longValue / tickRate);
            }
        }

        private void AddCondition(SkillConfig target, Type type)
        {
            if (!target) return;
            using (var serialized = new SerializedObject(target))
            {
                SerializedProperty conditions = serialized.FindProperty("castConditions");
                int index = conditions.arraySize++;
                conditions.GetArrayElementAtIndex(index).managedReferenceValue = Activator.CreateInstance(type);
                conditions.GetArrayElementAtIndex(index).isExpanded = true;
                conditions.isExpanded = true;
                serialized.ApplyModifiedProperties();
            }
            Repaint();
        }

        private void AddEffect(SkillConfig target, Type type)
        {
            if (!target) return;
            using (var serialized = new SerializedObject(target))
            {
                SerializedProperty effects = serialized.FindProperty("effects");
                int index = effects.arraySize++;
                SkillEffect value = (SkillEffect)Activator.CreateInstance(type);
                value.isActive = true;
                uint maxId = 0;
                for (int i = 0; i < index; i++)
                    maxId = Math.Max(maxId, (uint)effects.GetArrayElementAtIndex(i).FindPropertyRelative("effectId").longValue);
                value.effectId = maxId + 1;
                value.durationTicks = value is VerticalVelocitySkillEffect or SectorAttackSkillEffect
                    ? 1u
                    : (uint)serialized.FindProperty("durationTicks").longValue;
                if (value is HitBoxSkillEffect hitBox)
                {
                    hitBox.durationTicks = 1;
                    hitBox.hitBoxPivot = new Vector3(0f, 1f, 1f);
                    hitBox.hitBoxSize = Vector3.one;
                }
                else if (value is WeaponCapsuleSkillEffect capsule)
                {
                    capsule.durationTicks = 1;
                    capsule.weaponHeight = 1f;
                    capsule.weaponRadius = 0.1f;
                }
                else if (value is WeaponAnchorSweepSkillEffect sweep)
                {
                    sweep.samplePoints = new[] { Vector3.zero, Vector3.forward };
                }
                effects.GetArrayElementAtIndex(index).managedReferenceValue = value;
                effects.GetArrayElementAtIndex(index).isExpanded = true;
                serialized.ApplyModifiedProperties();
            }
            Repaint();
        }

        private void RebuildModel()
        {
            ClearAnimation();
            if (_model) DestroyImmediate(_model);
            _previewActor = null;
            _previewFacing = null;
            _previewWeaponAnchor = null;
            _weaponWarning = null;
            if (!_modelPrefab) return;
            GameObject holder = new GameObject("Skill Preview");
            holder.SetActive(false);
            _preview.AddSingleGO(holder);
            _model = holder;
            GameObject instance = Instantiate(_modelPrefab, holder.transform);
            _previewActor = instance.transform;
            _previewFacing = _previewActor.Find($"{EntityVisualPresentation.VISUAL_CHILD_NAME}/mesh");
            _animator = instance.GetComponentInChildren<Animator>(true);
            // 预览移除脚本前挂载武器，保留根节点作为判定坐标系。
            if (instance.TryGetComponent(out EntityCharacter character) && character.config)
                _previewWeaponAnchor = WeaponPreviewUtils.Mount(instance, character.config.equipmentConfig.weaponConfig,
                    out _weaponWarning);
            foreach (MonoBehaviour behaviour in instance.GetComponentsInChildren<MonoBehaviour>(true)) DestroyImmediate(behaviour);
            foreach (Animator animator in instance.GetComponentsInChildren<Animator>(true))
            {
                animator.runtimeAnimatorController = null;
                // 与烘焙窗口一致，先从骨骼姿势提取根运动，采样后再恢复 Animator 的初始变换。
                animator.applyRootMotion = true;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            }
            // 手动采样骨骼时必须更新蒙皮包围盒，不能沿用导入时的静态范围。
            foreach (SkinnedMeshRenderer renderer in instance.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                renderer.updateWhenOffscreen = true;
            foreach (Camera camera in instance.GetComponentsInChildren<Camera>(true)) camera.enabled = false;
            _bones = instance.GetComponentsInChildren<Transform>(true);
            _animationRootIndices = instance.GetComponentsInChildren<Animator>(true)
                .Select(animator => Array.IndexOf(_bones, animator.transform)).Append(0).Distinct().ToArray();
            _positions = _bones.Select(bone => bone.localPosition).ToArray();
            _rotations = _bones.Select(bone => bone.localRotation).ToArray();
            _scales = _bones.Select(bone => bone.localScale).ToArray();
            holder.SetActive(true);
            FrameModel();
        }

        private void DrawPreview(SkillConfig skill)
        {
            IEnumerable<SkillEffect> activeEffects = (skill?.effects ?? Array.Empty<SkillEffect>())
                .Where(effect => effect != null && effect.isActive);
            if (_weaponWarning != null) EditorGUILayout.HelpBox(_weaponWarning, MessageType.Warning);
            else if (!_previewWeaponAnchor && activeEffects.Any(effect => effect is WeaponCapsuleSkillEffect or WeaponAnchorSweepSkillEffect))
                EditorGUILayout.HelpBox("当前技能需要武器判定锚点，请检查预览实体的默认武器、挂载点及武器上的 WeaponAnchor，修改后点击刷新模型。", MessageType.Info);
            Rect rect = GUILayoutUtility.GetRect(100, 100, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
            if (Event.current.type != EventType.Repaint || rect.width <= 0 || rect.height <= 0)
            {
                _preview.Draw(rect, this);
                return;
            }
            SamplePreviewPose(activeEffects, _tick, out Vector3 position, out Quaternion facing);
            UpdateHitRangePreview(activeEffects, position, facing);
            _preview.Draw(rect, this, _sweepPreviewPoints);
        }

        private void SamplePreviewPose(IEnumerable<SkillEffect> activeEffects, float tick,
            out Vector3 position, out Quaternion facing)
        {
            if (_model)
            {
                for (int i = 0; i < _bones.Length; i++)
                {
                    _bones[i].localPosition = _positions[i];
                    _bones[i].localRotation = _rotations[i];
                    _bones[i].localScale = _scales[i];
                }
            }
            position = Vector3.up * EvaluateVerticalVelocityPreview(activeEffects, tick);
            bool sampledAnimation = false;
            foreach (SkillEffect effect in activeEffects)
            {
                float elapsedTicks = tick - effect.startTick;
                if (elapsedTicks < 0f) continue;
                elapsedTicks = Mathf.Min(elapsedTicks, effect.durationTicks);
                float elapsed = elapsedTicks / tickRate;
                if (effect is MoveSkillEffect move)
                    position += Vector3.forward * (elapsed * move.speed);
                else if (effect is AnimationSkillEffect animation)
                {
                    if (animation.enableRootMotion && animation.motionData)
                    {
                        BakedAnimMotionData data = animation.motionData;
                        float sampleTime = (animation.sampleOffset + elapsedTicks) / data.sampleRate;
                        Vector3 displacement = data.EvaluatePosition(sampleTime) - data.EvaluatePosition(animation.sampleOffset);
                        if (animation.ignoreY) displacement.y = 0f;
                        position += displacement;
                    }
                    if (_model && animation.clip)
                    {
                        SamplePose(animation.clip, animation.sampleOffset.TicksToSeconds(tickRate) + elapsed);
                        sampledAnimation = true;
                    }
                }
            }
            if (!sampledAnimation) ClearAnimation();
            // Playables 经 Animator 提取根运动；根节点保持初始变换，只有移动效果驱动容器。
            facing = Quaternion.identity;
            if (_model)
            {
                foreach (int index in _animationRootIndices)
                {
                    _bones[index].localPosition = _positions[index];
                    _bones[index].localRotation = _rotations[index];
                }
                _model.transform.position = position;
                position = _previewActor.position;
                facing = _previewFacing ? _previewFacing.rotation : _previewActor.rotation;
            }
        }

        private float EvaluateVerticalVelocityPreview(IEnumerable<SkillEffect> activeEffects, float tick)
        {
            // 以预览原点为地面。同一 Tick 的同优先级请求只采用第一个。
            float height = 0f;
            float speed = 0f;
            float startTick = 0f;
            foreach (VerticalVelocitySkillEffect effect in activeEffects.OfType<VerticalVelocitySkillEffect>()
                         .Where(effect => effect.startTick <= tick)
                         .GroupBy(effect => effect.startTick).OrderBy(group => group.Key).Select(group => group.First()))
            {
                height = AdvanceVerticalPreview(height, speed, (effect.startTick - startTick) / tickRate);
                speed = effect.Speed;
                startTick = effect.startTick;
            }
            return AdvanceVerticalPreview(height, speed, (tick - startTick) / tickRate);
        }

        private static float AdvanceVerticalPreview(float height, float speed, float elapsed)
        {
            float timeToFallLimit = Mathf.Max(0f, (speed + GlobalConst.MAX_FALL_SPEED) / GlobalConst.GRAVITY);
            float gravityTime = Mathf.Min(elapsed, timeToFallLimit);
            float displacement = speed * gravityTime - 0.5f * GlobalConst.GRAVITY * gravityTime * gravityTime;
            displacement -= GlobalConst.MAX_FALL_SPEED * (elapsed - gravityTime);
            return Mathf.Max(0f, height + displacement);
        }

        private void CreateHitRangePreview()
        {
            var previewObject = new GameObject("伤害范围预览");
            _preview.AddSingleGO(previewObject);
            _hitRangeMesh = new Mesh { name = "伤害范围", hideFlags = HideFlags.HideAndDontSave };
            _hitRangeMesh.MarkDynamic();
            previewObject.AddComponent<MeshFilter>().sharedMesh = _hitRangeMesh;
            MeshRenderer renderer = previewObject.AddComponent<MeshRenderer>();
            var material = new Material(Shader.Find("Universal Render Pipeline/Unlit"))
                { hideFlags = HideFlags.HideAndDontSave };
            material.SetColor("_BaseColor", Color.yellow);
            _previewMaterials.Add(material);
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        private void UpdateHitRangePreview(IEnumerable<SkillEffect> activeEffects, Vector3 position, Quaternion facing)
        {
            _hitRangeVertices.Clear();
            _hitRangeIndices.Clear();
            _sweepPreviewPoints.Clear();
            foreach (SkillEffect effect in activeEffects)
            {
                if (effect is WeaponAnchorSweepSkillEffect sweep)
                {
                    if (_previewWeaponAnchor && IsSweepPreviewActive(sweep, _tick))
                        AddSweepPreview(sweep);
                    continue;
                }

                float elapsedTicks = _tick - effect.startTick;
                if (elapsedTicks < 0 || elapsedTicks >= effect.durationTicks) continue;

                if (effect is SectorAttackSkillEffect sector)
                {
                    Vector3 origin = position + facing * sector.originOffset;
                    Quaternion sectorFacing = facing * Quaternion.Euler(sector.rotationOffset);
                    SectorAttackEffectExecutor.DrawWireSector(origin, sectorFacing, sector.radius, sector.angle,
                        sector.height, AddHitRangeLine);
                    continue;
                }

                if (effect is WeaponCapsuleSkillEffect capsule && _previewWeaponAnchor)
                {
                    WeaponCapsuleEffectExecutor.GetCapsuleEndpoints(_previewWeaponAnchor, capsule.weaponHeight,
                        capsule.weaponRadius, out Vector3 start, out Vector3 end);
                    WeaponCapsuleEffectExecutor.DrawWireCapsule(start, end, _previewWeaponAnchor.rotation,
                        capsule.weaponRadius, AddHitRangeLine);
                    continue;
                }

                if (effect is not HitBoxSkillEffect hitBox) continue;

                Vector3 center = position + facing * hitBox.hitBoxPivot;
                Quaternion rotation = facing * hitBox.hitBoxRotation;
                Vector3 halfSize = hitBox.hitBoxSize * 0.5f;
                int firstVertex = _hitRangeVertices.Count;
                for (int corner = 0; corner < 8; corner++)
                {
                    Vector3 offset = new Vector3(
                        (corner & 1) == 0 ? -halfSize.x : halfSize.x,
                        (corner & 2) == 0 ? -halfSize.y : halfSize.y,
                        (corner & 4) == 0 ? -halfSize.z : halfSize.z);
                    _hitRangeVertices.Add(center + rotation * offset);
                }
                foreach (int index in HitBoxEdges) _hitRangeIndices.Add(firstVertex + index);
            }

            _hitRangeMesh.Clear();
            _hitRangeMesh.SetVertices(_hitRangeVertices);
            _hitRangeMesh.SetIndices(_hitRangeIndices, MeshTopology.Lines, 0);
        }

        private static bool IsSweepPreviewActive(WeaponAnchorSweepSkillEffect sweep, float tick)
        {
            float elapsedTicks = tick - sweep.startTick;
            return sweep.durationTicks > 0 && elapsedTicks >= 0f && elapsedTicks <= sweep.durationTicks;
        }

        private void AddSweepPreview(WeaponAnchorSweepSkillEffect sweep)
        {
            Matrix4x4 anchorPose = WeaponAnchorSweepEffectExecutor.GetSampleMatrix(_previewWeaponAnchor);
            Vector3 neighbor = default;
            for (int i = 0; i < sweep.samplePoints.Length; i++)
            {
                Vector3 point = anchorPose.MultiplyPoint3x4(sweep.samplePoints[i]);
                _sweepPreviewPoints.Add(point);
                if (i > 0)
                    AddHitRangeLine(neighbor, point);

                neighbor = point;
            }
        }

        private void AddHitRangeLine(Vector3 start, Vector3 end)
        {
            int firstVertex = _hitRangeVertices.Count;
            _hitRangeVertices.Add(start);
            _hitRangeVertices.Add(end);
            _hitRangeIndices.Add(firstVertex);
            _hitRangeIndices.Add(firstVertex + 1);
        }

        private void ClearAnimation()
        {
            if (_graph.IsValid()) _graph.Destroy();
            _previewClip = null;
        }

        private void SamplePose(AnimationClip clip, float time)
        {
            if (!_animator) return;
            if (_previewClip != clip)
            {
                ClearAnimation();
                _graph = PlayableGraph.Create("Skill Pose Preview");
                _graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                _clipPlayable = AnimationClipPlayable.Create(_graph, clip);
                _clipPlayable.SetApplyFootIK(false);
                _clipPlayable.SetApplyPlayableIK(false);
                AnimationPlayableOutput output = AnimationPlayableOutput.Create(_graph, "Pose", _animator);
                output.SetSourcePlayable(_clipPlayable);
                _graph.Play();
                _previewClip = clip;
            }
            _clipPlayable.SetTime(time);
            _graph.Evaluate(0);
        }

        private void FrameModel()
        {
            Bounds bounds = new Bounds(_model ? _model.transform.position + Vector3.up : Vector3.up, Vector3.one);
            if (_model)
            {
                Renderer[] renderers = _model.GetComponentsInChildren<Renderer>();
                if (renderers.Length > 0)
                {
                    bounds = renderers[0].bounds;
                    foreach (Renderer renderer in renderers) bounds.Encapsulate(renderer.bounds);
                }
            }
            _preview.Frame(bounds);
            Repaint();
        }
    }
}
