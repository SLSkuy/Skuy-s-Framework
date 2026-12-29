using System;
using System.Reflection;
using BehaviorDesigner.Runtime;
using Framework;
using GamePlay.BattleSystem;
using GamePlay.DataProxy;
using GamePlay.Room;

namespace Editor
{
    /// <summary>
    /// 使用 GameRoot 建立的服务，跳过正式入场中的玩家生成、输入绑定及网络广播
    /// </summary>
    internal static class SkillPreviewBattle
    {
        internal static Simulator Start()
        {
            FieldInfo simulator = BattleField("_simulator", typeof(ISimulationKernel));
            FieldInfo entities = BattleField("_entityManager", typeof(BattleEntityManager));

            Global.HideUI("MainScenePanel");
            // 测试场景内即使本机没有初始存档，也不落盘初始化数据。
            Global.GetDataProxy<PlayerInfoDataProxy>().MarkDataSaved();
            Global.GetDataProxy<GameSaveDataProxy>().MarkDataSaved();
            RoomDataProxy rooms = Global.GetDataProxy<RoomDataProxy>();
            RoomConfig local = rooms.GetDefaultConfig();
            local.acceptRemoteJoin = false;
            rooms.UpdateConfig(local);

            Behavior.CreateBehaviorManager().UpdateInterval = UpdateIntervalType.Manual;
            Global.RegisterHandler<BattleServerHandler>();
            BattleManager battle = Global.Register<BattleManager>();
            HostSimulationKernel host = new();
            simulator.SetValue(battle, host);
            entities.SetValue(battle, new BattleEntityManager(host));
            host.StartSession();
            return host.Kernel;
        }

        private static FieldInfo BattleField(string name, Type expected)
        {
            FieldInfo field = typeof(BattleManager).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            if (field?.FieldType != expected)
                throw new InvalidOperationException($"BattleManager.{name} 已变化，请更新技能预览的战局接入。");
            return field;
        }
    }
}