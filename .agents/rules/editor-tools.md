# Unity Editor Tools

## Implementation

Keep tool-specific logic in Editor code under `Assets/Scripts/Editor`. Use existing runtime APIs and serialized data where possible. Avoid adding fields, methods, or conditional compilation branches to runtime code solely for Editor tools. If a runtime change is necessary, keep it to the smallest change the tool needs.

## UI

Apply these UI rules to custom windows, inspectors, and property drawers.

- **Keep controls relevant.** Add only the controls the tool's task needs. Do not add unrelated convenience buttons such as 定位资源, 打开文件夹, or 复制路径; Unity's Project window and built-in menus already cover these actions.
- **Match Unity's active theme.** Follow the default Editor palette, including selection and hover colors. Reuse built-in controls, styles, spacing, and typography wherever possible. Keep custom colors consistent with both light and dark themes.
- **Keep headers and footers clear.** Reserve persistent space for controls and status information needed for the current task. Avoid unrelated statistics, repeated instructions, and always-visible shortcut lists.
- **Show shortcut help on demand.** When useful, add a compact 快捷键 button in the upper-right corner. Clicking it opens a dismissible popup listing each shortcut alongside its action. Keep the popup closed by default.
- **Show each item's full extent.** For lists and side-by-side controls, check whether each item has clear boundaries at rest. Where native controls leave the edges unclear, use dividers, borders, or distinct background fills. For example, separate adjacent options such as 胶囊体, 搜索范围, and 俯仰角 at the edges of their clickable areas. For a multi-line list item, group all its fields and actions within the same visible bounds.
- **Make group backgrounds distinct.** Choose a theme-compatible fill that clearly differs from the surrounding panel. Keep text and controls legible. If the edges blend into the panel, increase the lightness difference and add a thin border if needed.

Check both themes with nothing selected and the pointer outside the group. Each item's start and end should be visible without hovering or clicking.
