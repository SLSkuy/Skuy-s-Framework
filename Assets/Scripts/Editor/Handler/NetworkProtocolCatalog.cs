using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Events;
using Google.Protobuf;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Network;
using Unity.Scripting.LifecycleManagement;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEngine;

namespace Editor
{
    /// <summary>
    /// 编辑器在脚本编译后首次需要协议时读取两端的显式绑定和发送调用
    /// </summary>
    [NoAutoStaticsCleanup]
    internal static class NetworkProtocolCatalog
    {
        internal sealed class Entry
        {
            public Type MessageType { get; internal set; }
            public MessageParser Parser { get; internal set; }
            public bool ClientSends { get; internal set; }
            public bool ServerSends { get; internal set; }
            public TransportType Channel { get; internal set; } = TransportType.TCP;
        }

        private static Dictionary<NetEvent, Entry> _protocols;
        private static readonly HashSet<NetEvent> Conflicts = new();

        #region 属性
        public static IReadOnlyDictionary<NetEvent, Entry> Entries => _protocols;
        public static Type[] MessageTypes { get; private set; }
        #endregion

        static NetworkProtocolCatalog()
        {
            Refresh();
        }

        public static void Refresh()
        {
            _protocols = new Dictionary<NetEvent, Entry>();
            Conflicts.Clear();
            HashSet<string> namespaces = ReadProtocolNamespaces();
            MessageTypes = TypeCache.GetTypesDerivedFrom<IMessage>()
                .Where(type => namespaces.Contains(type.Namespace ?? "") && type.IsClass && type.IsVisible && !type.IsAbstract
                    && !type.ContainsGenericParameters && type.GetConstructor(Type.EmptyTypes) != null)
                .OrderBy(type => type.FullName, StringComparer.Ordinal).ToArray();

            foreach (Assembly assembly in CompilationPipeline.GetAssemblies(AssembliesType.Editor))
            {
                if ((assembly.flags & AssemblyFlags.EditorAssembly) != 0) continue;
                CSharpParseOptions options = new CSharpParseOptions(preprocessorSymbols: assembly.defines);
                foreach (string path in assembly.sourceFiles)
                {
                    string fileName = Path.GetFileName(path);
                    if (fileName is not ("NetClient.cs" or "NetServer.cs" or "RoomManager.cs")
                        && !fileName.EndsWith("Handler.cs", StringComparison.Ordinal)) continue;
                    string asset = path.Replace('\\', '/');
                    if (!asset.StartsWith("Assets/", StringComparison.Ordinal)
                        && !asset.StartsWith(Application.dataPath + "/", StringComparison.Ordinal)) continue;
                    if (asset.Contains("/ThirdParty/") || !File.Exists(path)) continue;
                    SyntaxNode root = CSharpSyntaxTree.ParseText(File.ReadAllText(path), options).GetRoot();
                    foreach (ClassDeclarationSyntax owner in root.DescendantNodes().OfType<ClassDeclarationSyntax>())
                        ReadCalls(owner);
                }
            }

            foreach (NetEvent id in _protocols.Keys.ToArray())
            {
                Entry entry = _protocols[id];
                if (entry.MessageType == null || Conflicts.Contains(id))
                {
                    _protocols.Remove(id);
                    continue;
                }
                entry.Parser = ((IMessage)Activator.CreateInstance(entry.MessageType)).Descriptor.Parser;
            }
        }

        public static bool HasConflict(NetEvent id) => Conflicts.Contains(id);

        private static void ReadCalls(ClassDeclarationSyntax owner)
        {
            Dictionary<string, string> receivers = new();
            foreach (FieldDeclarationSyntax field in owner.Members.OfType<FieldDeclarationSyntax>())
            {
                foreach (VariableDeclaratorSyntax variable in field.Declaration.Variables)
                    receivers[variable.Identifier.ValueText] = field.Declaration.Type.ToString().Split('.').Last();
            }

            foreach (MethodDeclarationSyntax method in owner.Members.OfType<MethodDeclarationSyntax>())
            {
                foreach (InvocationExpressionSyntax call in method.DescendantNodes().OfType<InvocationExpressionSyntax>())
                {
                    MemberAccessExpressionSyntax access = call.Expression as MemberAccessExpressionSyntax;
                    SimpleNameSyntax name = access?.Name ?? call.Expression as SimpleNameSyntax;
                    if (name == null) continue;
                    string receiver = owner.Identifier.ValueText;
                    if (access != null && access.Expression is not ThisExpressionSyntax)
                    {
                        string target = access.Expression.ToString();
                        if (target == "NetUtils") receiver = target;
                        else if (!receivers.TryGetValue(target, out receiver)) continue;
                    }
                    if (receiver is not ("NetClient" or "NetServer" or "RoomManager" or "NetUtils" or "MessageProcessor")) continue;

                    SeparatedSyntaxList<ArgumentSyntax> arguments = call.ArgumentList.Arguments;
                    for (int i = 0; i < arguments.Count; i++)
                    {
                        if (arguments[i].Expression is not MemberAccessExpressionSyntax evt || evt.Expression.ToString() != "NetEvent"
                            || !Enum.TryParse(evt.Name.Identifier.ValueText, out NetEvent id) || id == NetEvent.ERROR) continue;
                        string operation = name.Identifier.ValueText;
                        if (name is GenericNameSyntax generic && generic.Arity == 1 && i == 0
                            && operation is "RegisterHandler" or "RegisterPlayerHandler" or "RegisterParser" or "RegisterHandshake")
                        {
                            bool clientReceives = receiver == "NetClient" || (receiver == "NetUtils" && owner.Identifier.ValueText == "NetClient");
                            Record(id, generic.TypeArgumentList.Arguments[0], !clientReceives, null);
                        }
                        else if (i + 1 < arguments.Count && operation is "Send" or "SendReliable" or "SendGroup"
                            or "SendGroupWithout" or "SendGroupReliable" or "SendGroupReliableWithout" or "Broadcast" or "BroadcastReliable")
                        {
                            // 仅发送的生成代码直接传入强类型方法参数，已有业务代码也可能现场构造消息。
                            TypeSyntax payload = arguments[i + 1].Expression switch
                            {
                                ObjectCreationExpressionSyntax creation => creation.Type,
                                IdentifierNameSyntax value => method.ParameterList.Parameters
                                    .FirstOrDefault(parameter => parameter.Identifier.ValueText == value.Identifier.ValueText)?.Type,
                                _ => null
                            };
                            Record(id, payload, receiver == "NetClient", operation.Contains("Reliable") ? TransportType.TCP : TransportType.KCP);
                        }
                    }
                }
            }
        }

        private static void Record(NetEvent id, TypeSyntax payload, bool clientSends, TransportType? channel)
        {
            if (!_protocols.TryGetValue(id, out Entry entry)) _protocols.Add(id, entry = new Entry());
            entry.ClientSends |= clientSends;
            entry.ServerSends |= !clientSends;
            if (channel.HasValue) entry.Channel = channel.Value;
            if (payload == null) return;

            string name = payload.ToString().Replace("global::", "");
            Type[] matches = MessageTypes.Where(type => type.FullName.Replace('+', '.') == name || type.Name == name).ToArray();
            if (matches.Length != 1) return;
            if (entry.MessageType != null && entry.MessageType != matches[0])
            {
                if (Conflicts.Add(id)) Debug.LogError($"协议 {id} 对应多个消息类型：{entry.MessageType}、{matches[0]}");
                return;
            }
            entry.MessageType = matches[0];
        }

        /// <summary>只使用项目 proto 声明的命名空间，不包含依赖包中的内置协议。</summary>
        private static HashSet<string> ReadProtocolNamespaces()
        {
            var namespaces = new HashSet<string>(StringComparer.Ordinal);
            foreach (string path in Directory.EnumerateFiles(Application.dataPath, "*.proto", SearchOption.AllDirectories))
            {
                string relativePath = path.Substring(Application.dataPath.Length).Replace('\\', '/');
                if (relativePath.StartsWith("/ThirdParty/", StringComparison.OrdinalIgnoreCase)) continue;

                string source = File.ReadAllText(path);
                // 保留字符串字面量，避免把字符串中的 // 或 /* 当作注释。
                source = Regex.Replace(source, @"""(?:\\.|[^""\\])*""|//[^\r\n]*|/\*[\s\S]*?\*/",
                    match => match.Value.StartsWith("\"", StringComparison.Ordinal) ? match.Value : " ");
                Match explicitNamespace = Regex.Match(source, @"\boption\s+csharp_namespace\s*=\s*""([^""]*)""\s*;");
                if (explicitNamespace.Success)
                {
                    namespaces.Add(explicitNamespace.Groups[1].Value);
                    continue;
                }

                Match package = Regex.Match(source, @"\bpackage\s+([A-Za-z_][A-Za-z0-9_.]*)\s*;");
                namespaces.Add(package.Success ? GetPackageNamespace(package.Groups[1].Value) : "");
            }
            return namespaces;
        }

        private static string GetPackageNamespace(string package)
        {
            // protoc 未指定 csharp_namespace 时，将 package 的各段转为 PascalCase。
            return string.Join(".", package.Split('.').Select(segment =>
            {
                var name = new StringBuilder();
                bool capitalize = true;
                foreach (char character in segment)
                {
                    if (character == '_')
                    {
                        capitalize = true;
                        continue;
                    }
                    name.Append(capitalize ? char.ToUpperInvariant(character) : character);
                    capitalize = char.IsDigit(character);
                }
                return name.ToString();
            }));
        }
    }
}