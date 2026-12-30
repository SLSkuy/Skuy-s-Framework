namespace Editor
{
    /// <summary>
    /// 编辑器菜单快捷键
    /// </summary>
    public static class EditorShortcuts
    {
        // 单键用下划线，例如 _F1。组合键去掉下划线，% 表示 Ctrl（macOS 为 Cmd），# 表示 Shift，& 表示 Alt。
        // 例如 %#F1 表示 Ctrl + Shift + F1。菜单路径和快捷键之间的空格由菜单声明提供。

        /// <summary>实体管理器</summary>
        public const string ENTITY_EDITOR = "%F1";

        /// <summary>动作编辑器</summary>
        public const string ACTION_EDITOR = "%F2";
        
        /// <summary>技能编辑调试器</summary>
        public const string SKILL_EDITOR = "%F3";
        
        /// <summary>Handler代码生成器</summary>
        public const string HANDLER_GENERATOR = "%F6";
        
        /// <summary>网络消息调试器</summary>
        public const string NETWORK_DEBUGGER = "%F7";
    }
}