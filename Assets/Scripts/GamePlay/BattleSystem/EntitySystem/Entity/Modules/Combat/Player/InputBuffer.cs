using Framework;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 保存最近一次战斗操作的按下指令，直到施放成功或超过有效期
    /// </summary>
    internal sealed class InputBuffer
    {
        private const uint VALID_TICKS = 9; // 约150ms缓冲时间

        private InputCommandFlag _command;
        private uint _pressedTick;

        /// <summary>
        /// 用新按下的操作覆盖当前槽位
        /// </summary>
        public void Record(InputCommandFlag command, uint tick)
        {
            _command = command;
            _pressedTick = tick;
        }

        /// <summary>
        /// 查询有效指令，过期时清空槽位
        /// </summary>
        public InputCommandFlag Peek(uint tick)
        {
            if (unchecked(tick - _pressedTick) >= VALID_TICKS)
            {
                Clear();
            }

            return _command;
        }

        /// <summary>
        /// 清空待执行指令
        /// </summary>
        public void Clear()
        {
            _command = InputCommandFlag.None;
        }
    }
}
