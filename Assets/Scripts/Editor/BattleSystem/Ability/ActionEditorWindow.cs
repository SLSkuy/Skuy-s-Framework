using System;
using System.Collections.Generic;
using System.Linq;
using GamePlay;
using GamePlay.BattleSystem;
using GamePlay.BattleSystem.ActionEffects;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.UIElements;

namespace Editor
{
    /// <summary>
    /// 编辑动作，在独立场景中预览动画、位移和伤害范围
    /// </summary>
    public partial class ActionEditorWindow : EditorWindow
    {
        [SerializeField] private ActionTable table;
        [SerializeField] private ActionConfig selectedAction;
        [SerializeField] private int tickRate = 60;
        [SerializeField] private bool loopPreview;
        [SerializeField] private bool trim;

        private const string LAYOUT_PATH = "Assets/Scripts/Editor/BattleSystem/Ability/ActionEditor.uxml";

        private static readonly int[] HitBoxEdges =
        {
            0, 1, 1, 3, 3, 2, 2, 0,
            4, 5, 5, 7, 7, 6, 6, 4,
            0, 4, 1, 5, 2, 6, 3, 7
        };

        private ActionLibraryView _library;
        private ActionTimelineView _timeline;
        private ActionDetailsView _details;
        private ObjectField _tableField;
        private SerializedObject _tableData;
        private ObjectField _prefabField;
        private Label _title;
        private Label _time;
        private Label _status;
        private Label _dirty;
        private IMGUIContainer _monitor;
        private GameObject _modelPrefab;
        private BattlePreviewViewport _preview;
        private readonly Dictionary<AttackWarningEffect, AttackWarningVFX> _warningViews = new();
        private Vector3 _warningTarget = new(0f, 0f, 3f);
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
        private float _tick;
        private bool _playing;
        private double _lastTime;
        private Animator _animator;
        private PlayableGraph _graph;
        private AnimationClipPlayable _clipPlayable;
        private AnimationClip _previewClip;
        private readonly List<Material> _previewMaterials = new();


        [MenuItem("Tools/BattleSystem/动作编辑器 " + EditorShortcuts.ACTION_EDITOR)]
        public static void Open()
        {
            GetWindow<ActionEditorWindow>("动作编辑器").Focus();
        }

        public static void Open(ActionTable target)
        {
            ActionEditorWindow window = GetWindow<ActionEditorWindow>("动作编辑器");
            window.BindTable(target, window.table == target ? window.selectedAction : null);
            window.Show();
        }

        public static void Open(ActionConfig action)
        {
            ActionEditorWindow window = GetWindow<ActionEditorWindow>("动作编辑器");
            ActionTable target = window.table;
            if (!Contains(target, action))
            {
                target = AssetDatabase.FindAssets("t:ActionTable")
                    .Select(guid => AssetDatabase.LoadAssetAtPath<ActionTable>(AssetDatabase.GUIDToAssetPath(guid)))
                    .FirstOrDefault(candidate => Contains(candidate, action));
            }
            window.Show();
            window.Focus();
            if (target) window.BindTable(target, action);
            else window.ShowNotification(new GUIContent("此配置尚未加入动作表。"));
        }

        [OnOpenAsset]
        private static bool OnOpenAsset(EntityId instanceId, int line)
        {
            if (EditorUtility.EntityIdToObject(instanceId) is not ActionTable asset) return false;
            Open(asset);
            return true;
        }

        private static bool Contains(ActionTable source, ActionConfig action)
        {
            return source && action && source.actions.Contains(action);
        }

        private void OnEnable()
        {
            minSize = new Vector2(1050, 620);
            if (!table)
            {
                EntityTable entities = AssetDatabase.LoadAssetAtPath<EntityTable>(EntityTable.ASSET_PATH);
                if (entities)
                    table = entities.entityResConfigs.FirstOrDefault(entry => entry.config && entry.config.actionTable)?.config.actionTable;
            }
            _preview = new BattlePreviewViewport(studio: true, gridExtent: 20);
            CreateHitRangePreview();
            Undo.undoRedoPerformed += OnUndo;
            EditorApplication.update += OnUpdate;
        }

        private void OnDisable()
        {
            Undo.undoRedoPerformed -= OnUndo;
            EditorApplication.update -= OnUpdate;
            _tableField?.Unbind();
            _tableData?.Dispose();
            _tableData = null;
            ClearAnimation();
            ClearWarningViews();
            _preview?.Dispose();
            if (_hitRangeMesh) DestroyImmediate(_hitRangeMesh);
            foreach (Material material in _previewMaterials) DestroyImmediate(material);
            _previewMaterials.Clear();
            _timeline = null;
        }

        private void CreateGUI()
        {
            VisualElement root = rootVisualElement;
            root.Clear();
            root.styleSheets.Add(AssetDatabase.LoadAssetAtPath<StyleSheet>(
                "Assets/Scripts/Editor/BattleSystem/Ability/ActionEditor.uss"));
            AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(LAYOUT_PATH).CloneTree(root);
            _tableField = root.Q<ObjectField>("table");
            _prefabField = root.Q<ObjectField>("model");
            _tableField.objectType = typeof(ActionTable);
            _prefabField.objectType = typeof(GameObject);
            _tableField.allowSceneObjects = _prefabField.allowSceneObjects = false;
            _tableField.RegisterValueChangedCallback(evt => BindTable((ActionTable)evt.newValue, null));
            _prefabField.RegisterValueChangedCallback(evt =>
            {
                Undo.RecordObject(table, "绑定预览模型");
                table.previewPrefab = (GameObject)evt.newValue;
                EditorUtility.SetDirty(table);
                RefreshModel();
                _details.BindAction(selectedAction, _modelPrefab);
                UpdateDirty();
            });
            _title = root.Q<Label>("title");
            _time = root.Q<Label>("time");
            _status = root.Q<Label>("status");
            _dirty = root.Q<Label>("dirty");
            root.Q<Button>("save").clicked += Save;
            root.Q<Button>("frame").clicked += FrameModel;
            root.Q<Button>("help").clicked += ShowShortcuts;

            _library = new ActionLibraryView();
            _library.Selected += SelectAction;
            root.Q("library").Add(_library);
            _monitor = new IMGUIContainer(() => DrawPreview(selectedAction)) { focusable = true };
            _monitor.AddToClassList("se-grow");
            VisualElement viewport = root.Q("viewport");
            viewport.Add(_monitor);
            viewport.focusable = true;
            viewport.RegisterCallback<PointerDownEvent>(_ => viewport.Focus(), TrickleDown.TrickleDown);
            BindVfxTools(root);
            BindAxis("axis-x", 0);
            BindAxis("axis-y", 1);
            BindAxis("axis-z", 2);

            void BindAxis(string name, int axis)
            {
                Toggle toggle = root.Q<Toggle>(name);
                _preview.SetAxisVisible(axis, toggle.value);
                toggle.RegisterValueChangedCallback(evt =>
                {
                    _preview.SetAxisVisible(axis, evt.newValue);
                    _monitor.MarkDirtyRepaint();
                });
            }

            _details = new ActionDetailsView { Trim = trim };
            _details.Changed += OnDetailsChanged;
            _details.ClipSelected += (effect, rule, interval) =>
            {
                ActionEffectTimelineClip clip = new(effect, rule, interval);
                _timeline.Select(clip.IsValid(selectedAction) ? clip : null, true);
            };
            root.Q("details").Add(_details);
            _timeline = new ActionTimelineView(tickRate, loopPreview, trim);
            _timeline.Scrubbed += tick => SetPlayback(tick, false);
            _timeline.PlayRequested += TogglePlayback;
            _timeline.LoopChanged += loop => loopPreview = loop;
            _timeline.TrimChanged += value => _details.Trim = trim = value;
            _timeline.RateChanged += rate =>
            {
                tickRate = rate;
                _library.Refresh(table, selectedAction, tickRate);
                SetPlayback(_tick, _playing);
            };
            _timeline.ClipSelected += OnClipSelected;
            _timeline.Edited += OnTimelineEdited;
            _timeline.StatusChanged += message => _status.text = message;
            root.Q("timeline").Add(_timeline);
            root.UnregisterCallback<KeyDownEvent>(OnKeyDown, TrickleDown.TrickleDown);
            root.RegisterCallback<KeyDownEvent>(OnKeyDown, TrickleDown.TrickleDown);
            BindTable(table, selectedAction);
        }

        private void BindTable(ActionTable source, ActionConfig action)
        {
            table = source;
            if (table && !Contains(table, action))
                action = table.actions.FirstOrDefault(item => item);
            selectedAction = table ? action : null;
            if (_timeline == null) return;
            _tableField.Unbind();
            _tableData?.Dispose();
            _tableData = table ? new SerializedObject(table) : null;
            if (table) _tableField.TrackSerializedObjectValue(_tableData, _ => RefreshTable());
            _tableField.SetValueWithoutNotify(table);
            _prefabField.SetEnabled(table);
            rootVisualElement.Q<Button>("save").SetEnabled(table);
            if (!table || _modelPrefab != table.previewPrefab || !_model) RefreshModel();
            SelectAction(selectedAction);
        }

        private void RefreshModel()
        {
            _modelPrefab = table ? table.previewPrefab : null;
            _prefabField.SetValueWithoutNotify(_modelPrefab);
            RebuildModel();
            rootVisualElement.Q("empty-model").style.display = _model ? DisplayStyle.None : DisplayStyle.Flex;
            _monitor.MarkDirtyRepaint();
        }

        private void SelectAction(ActionConfig action)
        {
            ClearWarningViews();
            selectedAction = action;
            _details.BindAction(action, _modelPrefab);
            _details.SelectClip(-1, -1, -1);
            _timeline.BindAction(action, true);
            UpdateHeader();
            SetPlayback(0, false);
        }

        private void UpdateHeader()
        {
            _library.Refresh(table, selectedAction, tickRate);
            _title.text = selectedAction ? selectedAction.actionName : "选择动作";
            _title.tooltip = selectedAction ? AssetDatabase.GetAssetPath(selectedAction) : string.Empty;
            _details.SetEnabled(!EditorApplication.isPlayingOrWillChangePlaymode);
            UpdateDirty();
        }

        private void UpdateDirty()
        {
            bool dirty = table && (EditorUtility.IsDirty(table) ||
                table.actions.Any(item => item && EditorUtility.IsDirty(item)));
            _dirty.text = dirty ? "未保存" : string.Empty;
        }

        private void OnClipSelected(ActionEffectTimelineClip? clip)
        {
            _details.SelectClip(clip?.EffectIndex ?? -1, clip?.RuleIndex ?? -1, clip?.IntervalIndex ?? -1);
        }

        private void OnDetailsChanged()
        {
            if (_vfxUndoGroup >= 0) return;
            ClearVfxViews();
            _timeline.BindAction(selectedAction, false);
            UpdateHeader();
            SetPlayback(_tick, false);
        }

        private void OnTimelineEdited()
        {
            ClearVfxViews();
            _details.BindAction(selectedAction, _modelPrefab);
            UpdateDirty();
            SetPlayback(_tick, false);
        }

        private void OnProjectChange()
        {
            ClearVfxViews();
            if (_timeline != null) RefreshTable();
        }

        private void RefreshTable()
        {
            if (!Contains(table, selectedAction) && (selectedAction || !table || table.actions.Any(a => a)))
            {
                BindTable(table, null);
                return;
            }
            if (table && _modelPrefab != table.previewPrefab)
            {
                RefreshModel();
                _details.BindAction(selectedAction, _modelPrefab);
            }
            UpdateHeader();
        }

        private void OnUndo()
        {
            ClearVfxViews();
            if (_timeline == null) return;
            if (!Contains(table, selectedAction))
            {
                BindTable(table, null);
                return;
            }
            // 撤销重排或删除后，原来的数组位置可能已属于另一个片段。
            uint? id = _timeline.SelectedEffectId;
            if (_modelPrefab != table.previewPrefab) RefreshModel();
            _details.BindAction(selectedAction, _modelPrefab);
            OnDetailsChanged();
            int index = id.HasValue ? Array.FindIndex(selectedAction.effects, effect => effect?.effectId == id) : -1;
            _timeline.Select(index < 0 ? null : new ActionEffectTimelineClip(index), false);
            _details.SelectClip(index, -1, -1);
        }

        private void Save()
        {
            if (!table) return;
            _timeline.Focus();
            AssetDatabase.SaveAssetIfDirty(table);
            foreach (ActionConfig action in table.actions)
                if (action) AssetDatabase.SaveAssetIfDirty(action);
            UpdateDirty();
            _status.text = _dirty.text.Length == 0 ? $"已保存  {table.name}" : "部分配置未保存，请检查控制台";
        }

        private void TogglePlayback()
        {
            if (!selectedAction || selectedAction.durationTicks == 0) return;
            SetPlayback(_tick >= selectedAction.durationTicks ? 0 : _tick, !_playing);
        }

        private void SetPlayback(float tick, bool playing)
        {
            _playing = playing;
            _tick = selectedAction ? Mathf.Clamp(tick, 0, selectedAction.durationTicks) : 0f;
            _details.Tick = (long)_tick;
            _time.text = $"{_tick / tickRate:0.000} s";
            _timeline.SetTime(_tick, playing);
            _monitor.MarkDirtyRepaint();
        }

        private void OnUpdate()
        {
            RefreshVfxTools();
            double now = EditorApplication.timeSinceStartup;
            if (_playing && selectedAction && _timeline != null)
            {
                float tick = _tick + (float)(now - _lastTime) * tickRate * _timeline.Speed;
                float end = selectedAction.durationTicks;
                if (tick < end) SetPlayback(tick, true);
                else if (loopPreview && end > 0) SetPlayback(tick % end, true);
                else SetPlayback(end, false);
            }
            _lastTime = now;
        }

        private void OnKeyDown(KeyDownEvent evt)
        {
            if (evt.actionKey && evt.keyCode == KeyCode.S) Save();
            else if (evt.actionKey && evt.keyCode == KeyCode.F) _library.FocusSearch();
            else
            {
                VisualElement target = evt.target as VisualElement;
                if (EditorGUIUtility.editingTextField || target == null ||
                    _library.Contains(target) || _details.Contains(target) ||
                    target.GetFirstAncestorOfType<IntegerField>() != null ||
                    target.GetFirstAncestorOfType<LongField>() != null) return;
                if (target == _monitor.parent && evt.modifiers == EventModifiers.None &&
                    evt.keyCode is KeyCode.W or KeyCode.E && _timeline.SelectedEffect is PlayVfxEffect)
                    SetVfxTool(evt.keyCode == KeyCode.W ? Tool.Move : Tool.Rotate);
                else if (!selectedAction || !_timeline.HandleKey(evt)) return;
            }
            evt.StopImmediatePropagation();
        }

        private static void ShowShortcuts()
        {
            EditorUtility.DisplayDialog("动作编辑器  ·  快捷键",
                "播放     空格 播放 / 暂停     Home / End 起止     ← → 逐 Tick（Shift × 10）\n" +
                "定位     ↑ ↓ 上一处 / 下一处边界     双击片段跳至起点\n" +
                "视图     F 适配全长     + / − 缩放     Ctrl + 滚轮 指针缩放\n" +
                "平移     中键拖动 或 Shift + 滚轮     普通滚轮上下滚动\n\n" +
                "剪辑     拖动片段或两端     S 吸附     Alt 临时关闭吸附\n" +
                "编辑     Ctrl + K 分割     Ctrl + D 复制到播放头     Delete 删除\n" +
                "微调     Alt + ← → 移动片段     Esc 取消拖动 / 取消选择\n" +
                "资源     Ctrl + F 搜索     Ctrl + S 保存     Ctrl + Z 撤销\n\n" +
                "特效     预览聚焦时 W 移动 / E 旋转     左键拖动手柄\n" +
                "预览     Alt + 左键 环绕     中键 平移     滚轮 缩放", "关闭");
        }

        private void RebuildModel()
        {
            ClearVfxViews();
            ClearAnimation();
            if (_model) DestroyImmediate(_model);
            _previewActor = null;
            _previewFacing = null;
            _previewWeaponAnchor = null;
            _weaponWarning = null;
            if (!_modelPrefab) return;
            GameObject holder = new GameObject("Action Preview");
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

        private void ClearWarningViews()
        {
            ClearVfxViews();
            foreach (AttackWarningVFX view in _warningViews.Values)
                if (view) DestroyImmediate(view.gameObject);
            _warningViews.Clear();
        }

        private void PreviewWarnings(IEnumerable<ActionEffect> effects)
        {
            foreach (AttackWarningEffect warning in _warningViews.Keys.Where(w => !effects.Contains(w)).ToArray())
            {
                DestroyImmediate(_warningViews[warning].gameObject);
                _warningViews.Remove(warning);
            }

            foreach (AttackWarningEffect warning in effects.OfType<AttackWarningEffect>())
            {
                bool visible = warning.effectInterval.Contains((uint)_tick) && warning.Size.x > 0 && warning.Size.y > 0;
                if (!_warningViews.TryGetValue(warning, out AttackWarningVFX view))
                {
                    if (!visible) continue;
                    GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                        $"Assets/Prefabs/VFX/{warning.VFXResLocation}.prefab");
                    if (!prefab) continue;
                    GameObject instance = Instantiate(prefab);
                    _preview.AddSingleGO(instance);
                    view = instance.GetComponent<AttackWarningVFX>();
                    _warningViews.Add(warning, view);
                }

                view.gameObject.SetActive(visible);
                if (!visible) continue;
                float elapsed = _tick - warning.effectInterval.Start;
                float sample = warning.effectInterval.Start + Mathf.Min(elapsed, warning.FollowTick);
                SamplePreviewPose(effects, sample, out Vector3 position, out Quaternion facing);
                view.SetPose(warning.GetPose(position, facing, _warningTarget));
                view.SetSize(warning.Size);
                view.SetProgress(elapsed / warning.effectInterval.Length);
            }
        }

        private void DrawPreview(ActionConfig action)
        {
            IEnumerable<ActionEffect> activeEffects = (action?.effects ?? Array.Empty<ActionEffect>())
                .Where(effect => effect != null && effect.isActive);
            if (activeEffects.OfType<AttackWarningEffect>().Any(w => w.NeedsTarget))
                _warningTarget = EditorGUILayout.Vector3Field("预警模拟目标（米）", _warningTarget);
            if (_weaponWarning != null) EditorGUILayout.HelpBox(_weaponWarning, MessageType.Warning);
            else if (!_previewWeaponAnchor && activeEffects.Any(effect => effect is WeaponCapsuleEffect or WeaponAnchorSweepEffect))
                EditorGUILayout.HelpBox("当前动作需要武器判定锚点，请检查预览实体的默认武器、挂载点及武器上的 WeaponAnchor。", MessageType.Info);
            Rect rect = GUILayoutUtility.GetRect(100, 100, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
            if (Event.current.type != EventType.Repaint || rect.width <= 0 || rect.height <= 0)
            {
                _preview.Draw(rect, this);
                DrawVfxHandle(rect);
                return;
            }
            // 锁定位置可能来自更早的姿势，最后恢复播放头处的角色姿势。
            PreviewWarnings(activeEffects);
            PreviewVfx(activeEffects);
            SamplePreviewPose(activeEffects, _tick, out Vector3 position, out Quaternion facing);
            UpdateHitRangePreview(activeEffects, position, facing);
            _preview.Draw(rect, this, _sweepPreviewPoints);
            DrawVfxHandle(rect);
        }

        private void SamplePreviewPose(IEnumerable<ActionEffect> activeEffects, float tick,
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
            // 单一 Animator 只采样一次，优先最近开始的活动动画，空档停在最近的结束姿势。
            AnimationEffect pose = null;
            float poseTime = 0f;
            long posePriority = -1;
            foreach (ActionEffect effect in activeEffects)
            {
                float elapsedTicks = tick - effect.effectInterval.Start;
                if (elapsedTicks < 0f) continue;
                elapsedTicks = Mathf.Min(elapsedTicks, effect.effectInterval.Length);
                float elapsed = elapsedTicks / tickRate;
                if (effect is MoveEffect move)
                    position += Vector3.forward * (elapsed * move.speed);
                else if (effect is AnimationEffect animation)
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
                        long priority = animation.effectInterval.Contains((uint)tick)
                            ? (long)uint.MaxValue + animation.effectInterval.Start
                            : animation.effectInterval.End;
                        if (priority < posePriority) continue;
                        pose = animation;
                        posePriority = priority;
                        poseTime = animation.sampleOffset.TicksToSeconds(tickRate) + elapsed;
                    }
                }
            }
            if (pose != null) SamplePose(pose.clip, poseTime);
            else ClearAnimation();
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

        private float EvaluateVerticalVelocityPreview(IEnumerable<ActionEffect> activeEffects, float tick)
        {
            // 以预览原点为地面。同一 Tick 的同优先级请求只采用第一个。
            float height = 0f;
            float speed = 0f;
            float startTick = 0f;
            foreach (VerticalVelocityEffect effect in activeEffects.OfType<VerticalVelocityEffect>()
                         .Where(effect => effect.effectInterval.Start <= tick)
                         .GroupBy(effect => effect.effectInterval.Start).OrderBy(group => group.Key).Select(group => group.First()))
            {
                height = AdvanceVerticalPreview(height, speed, (effect.effectInterval.Start - startTick) / tickRate);
                speed = effect.Speed;
                startTick = effect.effectInterval.Start;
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

        private void UpdateHitRangePreview(IEnumerable<ActionEffect> activeEffects, Vector3 position, Quaternion facing)
        {
            _hitRangeVertices.Clear();
            _hitRangeIndices.Clear();
            _sweepPreviewPoints.Clear();
            uint tick = (uint)_tick;
            foreach (ActionEffect effect in activeEffects)
            {
                if (!effect.effectInterval.Contains(tick)) continue;
                if (effect is WeaponAnchorSweepEffect sweep)
                {
                    if (_previewWeaponAnchor) AddSweepPreview(sweep);
                    continue;
                }

                if (effect is SectorAttackEffect sector)
                {
                    Vector3 origin = position + facing * sector.originOffset;
                    Quaternion sectorFacing = facing * Quaternion.Euler(sector.rotationOffset);
                    SectorAttackExecutor.DrawWireSector(origin, sectorFacing, sector.radius, sector.angle,
                        sector.height, AddHitRangeLine);
                    continue;
                }

                if (effect is WeaponCapsuleEffect capsule && _previewWeaponAnchor)
                {
                    WeaponCapsuleExecutor.GetCapsuleEndpoints(_previewWeaponAnchor, capsule.weaponHeight,
                        capsule.weaponRadius, out Vector3 start, out Vector3 end);
                    WeaponCapsuleExecutor.DrawWireCapsule(start, end, _previewWeaponAnchor.rotation,
                        capsule.weaponRadius, AddHitRangeLine);
                    continue;
                }

                if (effect is not HitBoxEffect hitBox) continue;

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

        private void AddSweepPreview(WeaponAnchorSweepEffect sweep)
        {
            Matrix4x4 anchorPose = WeaponAnchorSweepExecutor.GetSampleMatrix(_previewWeaponAnchor);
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
                _graph = PlayableGraph.Create("Action Pose Preview");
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
