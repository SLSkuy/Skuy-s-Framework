using System;
using System.Collections.Generic;
using Framework;
using GamePlay.BattleSystem.Combo;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 管理玩家本轮连招，只有动作实际启动后才推进图节点
    /// </summary>
    public class PlayerComboModule : PlayerModuleBase
    {
        private readonly Dictionary<Type, ITransitionInterpreter> _interpreters = new();
        
        private ActionModule _action;
        private TargetLockModule _targetLock;
        
        private ComboGraph _graph;
        private ComboActionNode _nextNode;

        #region 属性
        /// <summary>此处连招ID</summary>
        public uint ComboID { get; private set; }
        public ComboActionNode CurrentNode { get; private set; }
        #endregion

        #region 事件
        /// <summary>连招开始</summary>
        public event Action<uint> ComboStarted;
        /// <summary>连招结束</summary>
        public event Action<uint, ActionEndResult> ComboEnded;
        
        /// <summary>当前连招节点开始</summary>
        public event Action<uint, ComboActionNode> ComboNodeStarted;
        /// <summary>当前连招节点结束</summary>
        public event Action<uint, ComboActionNode, ActionEndResult> ComboNodeEnded;
        #endregion

        /// <summary>
        /// 尝试进行普通攻击
        /// </summary>
        public ComboAttackResult TryAttack(InputCommandFlag input)
        {
            // 只把缓存的攻击按键合入本次转换检查，不改写共享命令
            EntityControlCommand command = Context.Command;
            command.flagPressed &= ~(InputCommandFlag.PrimaryAttack | InputCommandFlag.SpecialAttack);
            command.flagPressed |= input;
            
            ComboNode source = (ComboNode)CurrentNode ?? _graph.Entry;

            TransitionCheckResult transition = source.CheckTransition(command, _interpreters);
            if (!transition.IsSuccess)
                return new ComboAttackResult(ComboAttackCode.TransitionFailed, transition);
            
            // 检测派生释放条件是否满足
            ComboActionNode next = (ComboActionNode)transition.Target;
            ActionCheckResult actionResult = _action.CheckCastAction(next.ActionId, ActionType.Attack, ActionInterruptReason.Combo);
            if (!actionResult.IsSuccess) return new ComboAttackResult(ComboAttackCode.ActionCheckFailed, transition, actionResult);
            
            // 释放派生攻击
            _nextNode = next;
            ActionRequest request = new(next.ActionId, ActionType.Attack, ActionInterruptReason.Combo, _targetLock.SelectTarget());
            bool started = _action.TryCastAction(request);
            _nextNode = null;   // 通过Action回调，触发 OnActionEnded 进行节点清理，然后通过 OnActionStarted 设置新的节点
            return new ComboAttackResult(started ? ComboAttackCode.Success : ComboAttackCode.StartFailed,
                transition, actionResult);
        }

        #region 初始化

        private void InitConditionInterpreter()
        {
            _interpreters.Add(typeof(StateCondition), new StateInterpreter(Character));
            _interpreters.Add(typeof(ControlCommandCondition), new ControlCommandInterpreter());
        }

        #endregion

        #region 事件回调

        private void OnActionStarted(ActionContext action)
        {
            if (action.Type != ActionType.Attack) return;   // 非连招行为开始

            bool first = CurrentNode == null;
            CurrentNode = _nextNode;
            CurrentNode.ExecutionId = action.ExecutionId;
            
            if (first)
            {
                ComboID++;  // 更新连招ID
                ComboStarted?.Invoke(ComboID);
            }
            
            ComboNodeStarted?.Invoke(ComboID, CurrentNode);
        }

        private void OnActionEnded(ActionEndResult result)
        {
            if (result.Type != ActionType.Attack) return;   // 非连招行为结束
            if (CurrentNode == null || result.ExecutionId != CurrentNode.ExecutionId) return;

            ComboActionNode ended = CurrentNode;
            if (result.Code != ActionEndCode.Reset) ComboNodeEnded?.Invoke(ComboID, ended, result);
            if (result.Code == ActionEndCode.Replaced && _nextNode != null) return; // 连招派生，不做处理

            // 非派生结束
            CurrentNode = null;
            if (result.Code == ActionEndCode.Reset) return;

            Context.Events.RaiseAttackReset();
            ComboEnded?.Invoke(ComboID, result);
        }

        #endregion

        #region 生命周期

        protected override void OnBound(EntityCharacter target)
        {
            _action = Context.Get<ActionModule>();
            _targetLock = Context.Get<TargetLockModule>();
            
            _action.ActionStarted += OnActionStarted;
            _action.ActionEnded += OnActionEnded;
            
            _graph = Config.comboConfig.CreateRuntimeGraph();

            InitConditionInterpreter();
        }

        protected override void OnUnbound(EntityCharacter oldTarget)
        {
            _action.ActionStarted -= OnActionStarted;
            _action.ActionEnded -= OnActionEnded;
            
            _interpreters.Clear();
            _graph.Dispose();
        }

        public override void Reset()
        {
            CurrentNode = null;
            _nextNode = null;
        }

        #endregion
    }
}