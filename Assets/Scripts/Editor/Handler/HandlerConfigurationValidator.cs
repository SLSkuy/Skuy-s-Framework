using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Events;
using Unity.Scripting.LifecycleManagement;
using static Editor.HandlerGeneratorWindow;

namespace Editor
{
    /// <summary>
    /// 按配置字段和协议行定位 Handler 生成前需要修正的问题
    /// </summary>
    [NoAutoStaticsCleanup]
    internal static class HandlerConfigurationValidator
    {
        public readonly struct Issue
        {
            #region 属性
            /// <summary>协议行从 0 开始，全局配置为 -1</summary>
            public int Index { get; }
            public string Field { get; }
            public string Message { get; }
            #endregion

            public Issue(int index, string field, string message)
            {
                Index = index;
                Field = field;
                Message = message;
            }
        }

        private static readonly HashSet<string> Keywords = new(
            ("abstract as base bool break byte case catch char checked class const continue decimal default delegate " +
             "do double else enum event explicit extern false finally fixed float for foreach goto if implicit in int " +
             "interface internal is lock long namespace new null object operator out override params private protected " +
             "public readonly ref return sbyte sealed short sizeof stackalloc static string struct switch this throw " +
             "true try typeof uint ulong unchecked unsafe ushort using virtual void volatile while").Split(' '));

        private static readonly char[] InvalidPathCharacters = { ':', '*', '?', '"', '<', '>', '|' };

        /// <summary>
        /// 检查生成配置、消息绑定及将要生成的成员名，重名时标记所有相关行
        /// </summary>
        public static List<Issue> Validate(string className, string namespaceName, string outputPath, HandlerSide side,
            IReadOnlyList<ProtocolField> protocols, Func<NetEvent, Type> getKnownType, IReadOnlyDictionary<string, Type> messageLookup)
        {
            List<Issue> issues = new();
            if (!IsIdentifier(className) || !className.EndsWith("Handler", StringComparison.Ordinal))
                issues.Add(new Issue(-1, nameof(className), "类名须为合法的 C# 标识符，并以 Handler 结尾。"));
            if (string.IsNullOrWhiteSpace(namespaceName) || !namespaceName.Split('.').All(IsIdentifier))
                issues.Add(new Issue(-1, nameof(namespaceName), "请输入合法的命名空间。"));
            if (!Enum.IsDefined(typeof(HandlerSide), side))
                issues.Add(new Issue(-1, nameof(side), "请选择有效的处理端。"));
            if (string.IsNullOrWhiteSpace(outputPath))
                issues.Add(new Issue(-1, nameof(outputPath), "请选择输出目录。"));
            else if (!IsOutputPath(outputPath))
                issues.Add(new Issue(-1, nameof(outputPath), "请选择 Assets 下的目录，不能包含 Editor、相对跳转或非法字符。"));
            if (protocols.Count == 0)
            {
                issues.Add(new Issue(-1, nameof(protocols), "请至少添加一条协议。"));
                return issues;
            }

            Dictionary<NetEvent, int> events = new();
            Dictionary<string, int> members = new(StringComparer.Ordinal);
            HashSet<int> duplicateMembers = new();
            for (int i = 0; i < protocols.Count; i++)
            {
                ProtocolField protocol = protocols[i];
                bool validDirection = Enum.IsDefined(typeof(ProtocolDirection), protocol.direction);
                if (!validDirection) issues.Add(new Issue(i, nameof(protocol.direction), "请选择有效的收发方向。"));
                NetEvent id = protocol.eventId;
                if (id == NetEvent.ERROR || !Enum.IsDefined(typeof(NetEvent), id))
                {
                    issues.Add(new Issue(i, nameof(protocol.eventId), "请选择有效的 NetEvent。"));
                    continue;
                }

                if (!events.TryAdd(id, i))
                {
                    string message = $"{id} 重复，双向协议请选择“接收与发送”。";
                    int first = events[id];
                    if (first >= 0)
                    {
                        issues.Add(new Issue(first, nameof(protocol.eventId), message));
                        events[id] = -1;
                    }
                    issues.Add(new Issue(i, nameof(protocol.eventId), message));
                }

                if (NetworkProtocolCatalog.HasConflict(id))
                    issues.Add(new Issue(i, nameof(protocol.eventId), $"{id} 绑定了多个消息类型，请先修正源码。"));
                else if (string.IsNullOrEmpty(protocol.messageType) || !messageLookup.TryGetValue(protocol.messageType, out Type type))
                    issues.Add(new Issue(i, nameof(protocol.messageType), "请选择有效的消息类型。"));
                else
                {
                    Type knownType = getKnownType(id);
                    if (knownType != null && knownType != type)
                        issues.Add(new Issue(i, nameof(protocol.messageType), $"{id} 已绑定 {knownType.FullName}。"));
                    else if (NetworkProtocolCatalog.Entries.TryGetValue(id, out NetworkProtocolCatalog.Entry entry)
                        && entry.MessageType != type)
                        issues.Add(new Issue(i, nameof(protocol.messageType), $"{id} 在源码中已绑定 {entry.MessageType.FullName}。"));
                }

                if (!IsIdentifier(protocol.memberName))
                {
                    if (!string.IsNullOrEmpty(protocol.messageType) || !string.IsNullOrEmpty(protocol.memberName))
                        issues.Add(new Issue(i, nameof(protocol.memberName), "成员名须为合法的 C# 标识符。"));
                    continue;
                }
                if (!validDirection) continue;
                if (Receives(protocol))
                {
                    CheckMember(i, protocol.memberName + "Received");
                    CheckMember(i, "Handle" + protocol.memberName);
                }
                if (Sends(protocol)) CheckMember(i, "Send" + protocol.memberName);
            }
            if (issues.Count > 1) issues.Sort((left, right) => left.Index.CompareTo(right.Index));
            return issues;

            void CheckMember(int index, string name)
            {
                if (name == className || name is "Bind" or "Unbind" or "_client" or "_server" or "_room")
                {
                    if (name == className && duplicateMembers.Add(-1))
                        issues.Add(new Issue(-1, nameof(className), $"类名与生成的成员 {name} 重名。"));
                    if (duplicateMembers.Add(index))
                        issues.Add(new Issue(index, nameof(ProtocolField.memberName), $"生成的成员 {name} 与类名或固定成员重名。"));
                    return;
                }

                if (members.TryAdd(name, index)) return;
                int first = members[name];
                string message = $"生成的成员 {name} 重名，请修改成员名。";
                if (duplicateMembers.Add(first)) issues.Add(new Issue(first, nameof(ProtocolField.memberName), message));
                if (duplicateMembers.Add(index)) issues.Add(new Issue(index, nameof(ProtocolField.memberName), message));
            }
        }

        private static bool IsIdentifier(string value) => !string.IsNullOrEmpty(value)
            && Regex.IsMatch(value, @"^[\p{L}_][\p{L}\p{Nd}_]*$") && !Keywords.Contains(value);

        private static bool IsOutputPath(string outputPath)
        {
            string path = outputPath.Replace('\\', '/');
            return path.StartsWith("Assets/", StringComparison.Ordinal) && path.IndexOfAny(InvalidPathCharacters) < 0
                && !path.Split('/').Any(part => part == ".." || part == "." || part.Equals("Editor", StringComparison.OrdinalIgnoreCase));
        }
    }
}