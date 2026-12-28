using System.Collections.Generic;
using System.Linq;
using System.Text;
using static Editor.HandlerGeneratorWindow;

namespace Editor
{
    internal static class HandlerSourceBuilder
    {
        public static string Build(string className, string namespaceName, HandlerSide side, IReadOnlyList<ProtocolField> protocols)
        {
            string dependency = side == HandlerSide.Client ? "NetClient" : side == HandlerSide.Server ? "NetServer" : "RoomManager";
            string field = side == HandlerSide.Client ? "_client" : side == HandlerSide.Server ? "_server" : "_room";
            string idType = side == HandlerSide.Server ? "uint" : "Guid";
            string idName = side == HandlerSide.Server ? "connectionId" : "playerId";
            string idParameter = side == HandlerSide.Client ? "" : idType + " " + idName + ", ";
            string idArgument = side == HandlerSide.Client ? "" : idName + ", ";
            string register = side == HandlerSide.RoomPlayer ? "RegisterPlayerHandler" : "RegisterHandler";
            string unregister = side == HandlerSide.RoomPlayer ? "UnregisterPlayerHandler" : "UnregisterHandler";
            var source = new StringBuilder();
            void Line(string text = "") => source.Append(text).Append("\r\n");
            string MessageType(ProtocolField protocol) => string.IsNullOrEmpty(protocol.messageType)
                ? "IMessage" : "global::" + protocol.messageType.Replace('+', '.');
            Line("using System;");
            Line("using Events;");
            Line("using Framework;");
            Line(side == HandlerSide.RoomPlayer ? "using GamePlay.Room;" : "using Network;");
            if (protocols.Any(protocol => string.IsNullOrEmpty(protocol.messageType))) Line("using Google.Protobuf;");
            Line();
            Line("namespace " + namespaceName);
            Line("{");
            Line("    public sealed class " + className + " : IHandler");
            Line("    {");
            Line($"        private {dependency} {field};");
            Line();
            Line("        #region 事件");
            foreach (ProtocolField protocol in protocols.Where(Receives))
                Line($"        public event Action<{(side == HandlerSide.Client ? "" : idType + ", ")}{MessageType(protocol)}> {protocol.memberName}Received;");
            Line("        #endregion");
            Line();
            Line("        #region 消息绑定");
            Line();
            Line("        public void Bind()");
            Line("        {");
            Line("            Unbind();");
            Line($"            {field} = Global.Get<{dependency}>();");
            foreach (ProtocolField protocol in protocols.Where(Receives))
                Line($"            {field}.{register}<{MessageType(protocol)}>(NetEvent.{protocol.eventId}, Handle{protocol.memberName});");
            Line("        }");
            Line();
            Line("        public void Unbind()");
            Line("        {");
            Line($"            if ({field} == null) return;");
            Line();
            foreach (ProtocolField protocol in protocols.Where(Receives))
                Line($"            {field}.{unregister}<{MessageType(protocol)}>(NetEvent.{protocol.eventId}, Handle{protocol.memberName});");
            Line($"            {field} = null;");
            if (protocols.Any(Receives)) Line();
            foreach (ProtocolField protocol in protocols.Where(Receives)) Line($"            {protocol.memberName}Received = null;");
            Line("        }");
            Line();
            Line("        #endregion");
            Line();
            Line("        #region 发送消息");
            foreach (ProtocolField protocol in protocols.Where(Sends))
            {
                Line();
                Line($"        public void Send{protocol.memberName}({idParameter}{MessageType(protocol)} message)");
                Line("        {");
                Line($"            {field}.{(protocol.reliable ? "SendReliable" : "Send")}({idArgument}NetEvent.{protocol.eventId}, message);");
                Line("        }");
            }
            Line();
            Line("        #endregion");
            Line();
            Line("        #region 接收消息");
            foreach (ProtocolField protocol in protocols.Where(Receives))
            {
                Line();
                Line($"        private void Handle{protocol.memberName}({idParameter}{MessageType(protocol)} message)");
                Line("        {");
                Line($"            {protocol.memberName}Received?.Invoke({idArgument}message);");
                Line("        }");
            }
            Line();
            Line("        #endregion");
            Line("    }");
            Line("}");
            return source.ToString().TrimEnd('\r', '\n');
        }
    }
}