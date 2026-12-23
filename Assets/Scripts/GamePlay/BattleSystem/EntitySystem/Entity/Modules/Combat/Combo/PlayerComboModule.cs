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
        #endregion

        /// <summary>
        /// 尝试进行普通攻击
        /// </summary>
        public ComboCheckResult TryAttack(InputCommandFlag input)
        {
            // 只把缓存的攻击按键合入本次转换检查，不改写共享命令
            EntityControlCommand command = Context.Command;
            command.flagPressed &= ~(InputCommandFlag.PrimaryAttack | InputCommandFlag.SpecialAttack);
            command.flagPressed |= input;
            
            ComboNode source = (ComboNode)CurrentNode ?? _graph.Entry;

            // 检测连招派生是否满足
            TransitionCheckResult transition = source.CheckTransition(command, _interpreters);
            if (!transition.IsSuccess) return new ComboCheckResult(ComboCheckCode.TransitionFailed, transition);
            
            // 检测派生释放条件是否满足
            ComboActionNode next = (ComboActionNode)transition.Target;
            ActionRequest request = new ActionRequest(next.ActionId, ActionType.Attack, ActionInterruptReason.Combo);
            
            // 检测派生动作释放
            ActionCheckResult actionResult = _action.CheckCastAction(request);
            if (!actionResult.IsSuccess) return new ComboCheckResult(ComboCheckCode.ActionCheckFailed, transition, actionResult);
            
            _nextNode = next;
            _action.CastAction(request);
            return new ComboCheckResult(ComboCheckCode.Success, transition, actionResult);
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
            _nextNode = null;
            CurrentNode.ExecutionId = action.ExecutionId;
            
            if (first)
            {
                ComboID++;  // 更新连招ID
                ComboStarted?.Invoke(ComboID);
            }
        }

        private void OnActionEnded(ActionEndResult result)
        {
            if (result.Type != ActionType.Attack) return;   // 非连招行为结束
            if (CurrentNode == null || result.ExecutionId != CurrentNode.ExecutionId) return;
            
            if (result.ActionId == CurrentNode.ActionId && _nextNode != null) return; // 连招派生，不做处理

            // 非派生结束
            CurrentNode = null;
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