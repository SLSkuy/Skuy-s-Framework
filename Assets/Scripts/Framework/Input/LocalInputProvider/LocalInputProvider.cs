using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Framework
{
    /// <summary>
    /// 本地原生输入封装
    /// </summary>
    public class LocalInputProvider : MonoBehaviour, IInputProvider
    {
        private PlayerInputActions _inputActions;
        private PlayerInputActions.PlayerActions _playerActions;
        private PlayerInputActions.UIActions _uiActions;

        /// <summary>
        /// 当前启用的ActionMap
        /// </summary>
        public LocalInputType currentInputMap = LocalInputType.Player;
        private Dictionary<LocalInputType, InputActionMap> _actionMap;

        private void Init()
        {
            _actionMap = new Dictionary<LocalInputType, InputActionMap>();
            _inputActions = new PlayerInputActions();
            _playerActions = _inputActions.Player;
            _uiActions = _inputActions.UI;
            
            RegisterInputAction(LocalInputType.Player, _playerActions);
            RegisterInputAction(LocalInputType.UI, _uiActions);
        }

        public void RegisterInputAction(LocalInputType type, InputActionMap action)
        {
            if(action != null)
                _actionMap[type] = action;
        }

        public void UnregisterInputAction(LocalInputType type)
        {
            _actionMap.Remove(type);
        }

        /// <summary>
        /// 切换ActionMap
        /// </summary>
        /// <param name="type">ActionMap类型</param>
        public void SwitchInputMap(LocalInputType type)
        {
            if (_actionMap.ContainsKey(type))
            {
                _actionMap[currentInputMap].Disable();
                _actionMap[type].Enable();
                currentInputMap = type;
            }
        }

        /// <summary>
        /// 禁用某一ActionMap一段时间
        /// </summary>
        /// <param name="type">需要禁用的ActionMap类型</param>
        /// <param name="sec">时间</param>
        public void DisableActionForSec(LocalInputType type, float sec)
        {
            DisableActionForSec(_actionMap[type], sec);
        }

        /// <summary>
        /// 禁用某一ActionMap一段时间
        /// </summary>
        /// <param name="actionMap">需要禁用的行为</param>
        /// <param name="sec">时间</param>
        public void DisableActionForSec(InputActionMap actionMap, float sec)
        {
            StartCoroutine(DisableAction(actionMap, sec));
        }

        private IEnumerator DisableAction(InputActionMap actionMap, float sec)
        {
            actionMap.Disable();
            yield return new WaitForSeconds(sec);
            actionMap.Enable();
        }
        
        public InputCommand GetInputCommand()
        {
            InputCommandFlag flag = InputCommandFlag.None;
            
            // 基础操作
            if (_playerActions.Move.IsPressed()) flag |= InputCommandFlag.Locomotion;
            if (_playerActions.Run.IsPressed()) flag |= InputCommandFlag.Run;
            if (_playerActions.Jump.IsPressed()) flag |= InputCommandFlag.Jump;
            
            // 交互操作
            if (_playerActions.Interact.IsPressed()) flag |= InputCommandFlag.Interact;
            if (_playerActions.Lock.IsPressed()) flag |= InputCommandFlag.Lock;
            
            // 战斗操作
            if (_playerActions.PrimaryAttack.IsPressed()) flag |= InputCommandFlag.PrimaryAttack;
            if (_playerActions.SpecialAttack.IsPressed()) flag |= InputCommandFlag.SpecialAttack;
            if (_playerActions.SpecialAction.IsPressed()) flag |= InputCommandFlag.SpecialAction;
            if (_playerActions.Roll.IsPressed()) flag |= InputCommandFlag.Roll;
            if (_playerActions.SkillQ.IsPressed()) flag |= InputCommandFlag.SkillQ;
            if (_playerActions.SkillE.IsPressed()) flag |= InputCommandFlag.SkillE;
            if (_playerActions.SkillX.IsPressed()) flag |= InputCommandFlag.SkillX;

            return new InputCommand
            {
                MoveInput = _playerActions.Move.ReadValue<Vector2>(),
                AimInput = _playerActions.Aim.ReadValue<Vector2>(),
                FlagHeld = flag
            };
        }

        #region 生命周期

        private void Awake()
        {
            Init();
        }

        private void OnEnable()
        {
            _actionMap[currentInputMap].Enable();
        }

        private void OnDisable()
        {
            _actionMap[currentInputMap].Disable();
        }
        

        #endregion
    }
}