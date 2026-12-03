using System;
using System.Text;
using Framework;
using UnityEngine;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 实体控制命令抽象
    /// </summary>
    [Serializable]
    public struct EntityControlCommand
    {
        public Vector2 move;
        public Vector2 aim;
        [Tooltip("持续按住的命令按键集合")] public InputCommandFlag flagHeld;
        [Tooltip("当前Tick按下的命令按键集合")] public InputCommandFlag flagPressed;
        [Tooltip("当前Tick释放的命令按键集合")] public InputCommandFlag flagReleased;

        /// <summary>
        /// 判断当前控制命令有哪些持续按住的按键
        /// </summary>
        public readonly bool IsHeld(InputCommandFlag flag) => (flagHeld & flag) != 0;
        
        /// <summary>
        /// 判断当前控制命令在当前Tick有哪些按下的按键
        /// </summary>
        public readonly bool IsPressed(InputCommandFlag flag) => (flagPressed & flag) != 0;
        
        /// <summary>
        /// 判断当前控制命令在当前Tick有哪些释放的按键
        /// </summary>
        public readonly bool IsReleased(InputCommandFlag flag) => (flagReleased & flag) != 0;
        
        /// <summary>
        /// 判断某一个按键是否有输入
        /// </summary>
        public readonly bool IsActive(InputCommandFlag flag) => GetCommandState(flag) != InputCommandState.None;

        /// <summary>
        /// 获取指定输入命令的按键状态
        /// </summary>
        public readonly InputCommandState GetCommandState(InputCommandFlag commandFlag)
        {
            if (IsPressed(commandFlag)) return InputCommandState.Pressed;
            if (IsHeld(commandFlag)) return InputCommandState.Held;
            if (IsReleased(commandFlag)) return InputCommandState.Released;
            
            return InputCommandState.None;
        }

#if UNITY_EDITOR
        public readonly override string ToString()
        {
            StringBuilder builder = new StringBuilder();

            builder.AppendLine("===== 实体控制输入 =====");
            builder.AppendLine($"MoveInput: {move}");
            builder.AppendLine($"AimInput: {aim}");
            foreach (InputCommandFlag commandFlag in Enum.GetValues(typeof(InputCommandFlag)))
            {
                if (commandFlag == InputCommandFlag.None) continue;
                builder.AppendLine($"{commandFlag}: {GetCommandState(commandFlag)}");
            }
            builder.AppendLine();
            return builder.ToString();
        }
#endif
    }
}
