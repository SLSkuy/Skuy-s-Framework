using System;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace Editor
{
    /// <summary>
    /// 单条消息的只读预览，保留完整文本供复制或编辑发送
    /// </summary>
    internal sealed class NetworkPacketView : VisualElement
    {
        private const int PREVIEW_LIMIT = 24000;

        private readonly Label _title = new() { name = "packet-name" };
        private readonly Label _meta = new() { name = "packet-meta" };
        private readonly Label _notice = new() { enableRichText = false };
        private readonly TextField _preview = new() { name = "preview", multiline = true, isReadOnly = true };
        private readonly ToolbarToggle _formatted = new() { text = "JSON" };
        private readonly ToolbarToggle _hex = new() { text = "十六进制" };
        private readonly Button _load;
        private readonly Button _copy;
        private NetworkPacket _packet;
        private string _json;
        private string _error;
        private string _text;

        public NetworkPacketView(Action<NetworkPacket, string> load)
        {
            name = "details";
            AddToClassList("pane");
            _title.AddToClassList("wrap");
            _meta.AddToClassList("wrap");
            _notice.AddToClassList("wrap");
            Add(_title);
            Add(_meta);
            Toolbar tools = new Toolbar();
            tools.Add(_formatted);
            tools.Add(_hex);
            _formatted.RegisterValueChangedCallback(_ => UpdatePreview(false));
            _hex.RegisterValueChangedCallback(_ => UpdatePreview(true));
            tools.Add(new ToolbarSpacer { flex = true });
            _copy = new ToolbarButton(() => EditorGUIUtility.systemCopyBuffer = _text) { text = "复制全文" };
            tools.Add(_copy);
            Add(tools);
            _preview.verticalScrollerVisibility = ScrollerVisibility.Auto;
            Add(_preview);
            Add(_notice);
            _load = new Button(() => load(_packet, _json)) { text = "载入发送面板", tooltip = "填入协议、通道和正文，不会自动发送" };
            Add(_load);
        }

        public void Show(NetworkPacket packet)
        {
            _packet = packet;
            _error = null;
            _json = packet?.Json(out _error);
            _title.text = packet == null ? "选择一条消息查看详情" : packet.Name;
            _meta.text = packet == null ? string.Empty :
                $"{packet.Time:HH:mm:ss.fff}   {(packet.IsServer ? "主机" : "客户端")} · {(packet.IsSend ? "发送" : "接收")}   {packet.Channel}   {packet.Size} B\n" +
                $"消息 ID {packet.Id?.ToString() ?? "—"}    客户端 {packet.Peer}" +
                (packet.SessionId != 0 ? $"    会话 {packet.SessionId}" : string.Empty);
            _formatted.SetEnabled(_json != null);
            _hex.SetEnabled(packet?.HasBytes == true);
            _load.SetEnabled(_json != null && packet?.HasBytes == true);
            UpdatePreview(_json == null && packet?.HasBytes == true);
        }

        private void UpdatePreview(bool hex)
        {
            _formatted.SetValueWithoutNotify(!hex && _json != null);
            _hex.SetValueWithoutNotify(hex);
            _text = hex ? _packet.Hex() : _json;
            _copy.SetEnabled(!string.IsNullOrEmpty(_text));
            bool truncated = _text?.Length > PREVIEW_LIMIT;
            _preview.value = truncated ? _text.Substring(0, PREVIEW_LIMIT) + "\n…" : _text ?? string.Empty;
            _preview.SelectRange(0, 0);
            _notice.text = _error ?? (_packet?.HasBytes == false ? "握手令牌已隐藏，禁止手动发送。" :
                truncated ? "预览已截断，可复制全文或导出。" : string.Empty);
            _notice.style.display = _notice.text.Length > 0 ? DisplayStyle.Flex : DisplayStyle.None;
        }
    }
}