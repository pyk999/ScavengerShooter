// 框架模块：轻量核心框架
//   · GameFlow   ：游戏阶段状态机（Boot→Login→MainMenu→...→Battle/Paused/BlessingGate/Result），阶段切换写日志并发布事件
//   · EventBus   ：泛型强类型事件总线（Subscribe / Unsubscribe / Publish，单个处理器异常不影响其它订阅者）
//   · ModuleRegistry：模块清单（已实现/计划中的评分模块及设计模式说明），供设置页“框架信息”面板展示
//   · CoreLog    ：最近流程事件环形日志
using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Scavenger
{
    public enum GamePhase
    {
        Boot, Login, MainMenu, CharacterSelect, LevelSelect, Settings, Shop, RoomLobby,
        Battle, Paused, BlessingGate, SupplyShop, LevelComplete, GameCleared, Result
    }

    public sealed class PhaseChangedEvent
    {
        public GamePhase from, to;
        public string reason;
        public string at;
    }

    public static class EventBus
    {
        static readonly Dictionary<Type, Delegate> handlers = new Dictionary<Type, Delegate>();
        public static int PublishCount { get; private set; }

        public static void Subscribe<T>(Action<T> handler)
        {
            if (handler == null) return;
            Delegate cur;
            handlers.TryGetValue(typeof(T), out cur);
            handlers[typeof(T)] = Delegate.Combine(cur, handler);
        }

        public static void Unsubscribe<T>(Action<T> handler)
        {
            if (handler == null) return;
            Delegate cur;
            if (!handlers.TryGetValue(typeof(T), out cur)) return;
            var left = Delegate.Remove(cur, handler);
            if (left == null) handlers.Remove(typeof(T)); else handlers[typeof(T)] = left;
        }

        public static void Publish<T>(T evt)
        {
            PublishCount++;
            Delegate d;
            if (!handlers.TryGetValue(typeof(T), out d) || d == null) return;
            // 快照遍历：处理器内再订阅/取消不影响本轮派发
            foreach (var one in d.GetInvocationList())
            {
                try { ((Action<T>)one)(evt); }
                catch (Exception e) { Debug.LogWarning("[EventBus] 处理器异常已隔离: " + e.Message); }
            }
        }

        public static int HandlerCount<T>()
        {
            Delegate d;
            return handlers.TryGetValue(typeof(T), out d) && d != null ? d.GetInvocationList().Length : 0;
        }
    }

    public static class CoreLog
    {
        static readonly List<string> entries = new List<string>(32);
        public static void Log(string text)
        {
            entries.Add("[" + DateTime.Now.ToString("HH:mm:ss") + "] " + text);
            if (entries.Count > 8) entries.RemoveAt(0);
        }
        public static string Recent()
        {
            return entries.Count == 0 ? "（暂无事件）" : string.Join("\n", entries.ToArray());
        }
    }

    public static class GameFlow
    {
        public static GamePhase Phase { get; private set; }
        public static string LastReason { get; private set; }
        static GameFlow() { Phase = GamePhase.Boot; LastReason = "启动"; }

        // 由各真实入口调用；同阶段不重复触发，阶段变化时统一记日志 + 发布 PhaseChangedEvent
        public static void Enter(GamePhase next, string reason)
        {
            if (next == Phase) return;
            var from = Phase;
            Phase = next;
            LastReason = reason;
            CoreLog.Log("Flow: " + from + " → " + next + "  (" + reason + ")");
            EventBus.Publish(new PhaseChangedEvent { from = from, to = next, reason = reason, at = DateTime.Now.ToString("HH:mm:ss") });
        }
    }

    public class ModuleInfo
    {
        public string title, desc;
        public bool done;
        public ModuleInfo(string title, string desc, bool done) { this.title = title; this.desc = desc; this.done = done; }
    }

    public static class ModuleRegistry
    {
        static bool booted;
        static int phaseEvents;
        public static readonly List<ModuleInfo> Modules = new List<ModuleInfo>
        {
            new ModuleInfo("网络模块", "NetManager：UDP 27777 找房 + TCP 27778 长连接 + 主机权威 20Hz 快照 + 客机位置/开火/技能请求", true),
            new ModuleInfo("数据模块", "UserDatabase + UserPrefs + SaveSystem：users.json 原子写入、手动备份/还原、清空进度、摘要；UniTask 自动备份", true),
            new ModuleInfo("常用插件", "Cysharp UniTask 2.5.12（MIT，嵌入 Packages）：UniTaskAutoSave 60 秒异步备份循环 + 失焦/暂停备份 + CancellationToken", true),
            new ModuleInfo("框架模块", "GameFlow 状态机 + EventBus 事件总线 + ModuleRegistry + CoreLog（本面板）", true),
            new ModuleInfo("游戏发布", "GitHub Public 仓库 + Release v1.0.0（Windows x64 zip）+ GitHub Actions 工作流", true),
            new ModuleInfo("热更模块", "计划：version.json + zip 资源热更 + SHA256 校验 + persistentDataPath 外置覆盖", false),
            new ModuleInfo("广告功能", "计划：IAdProvider + Mock 激励视频 / 插屏 / Banner", false),
            new ModuleInfo("支付功能", "PaymentService：一分钱体验包 ¥0.01 → +1000 金币；AlipaySandboxService：支付宝沙箱真实 RSA2 签名 + alipay.trade.page.pay 收银台 + alipay.trade.query 查单（有配置时启用，否则回退 Mock 模拟收银台）；订单 orders.json 原子写；PlayFab Title 111A80 同步 profile + orders", true),
            new ModuleInfo("玩法核心", "CharacterFactory 工厂 + BoneRig 程序动画 + FxManager 对象池 + CharacterDef/BlessingDef 数据驱动策略", true),
        };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoBoot() { EnsureBooted(); }

        public static void EnsureBooted()
        {
            if (booted) return;
            booted = true;
            EventBus.Subscribe<PhaseChangedEvent>(e => { phaseEvents++; });
            CoreLog.Log("Framework 初始化：9 个模块已登记，EventBus 已订阅 PhaseChangedEvent");
        }

        public static string Report()
        {
            EnsureBooted();
            var sb = new StringBuilder();
            sb.AppendLine("当前阶段：" + GameFlow.Phase + "    最近转移原因：" + GameFlow.LastReason);
            sb.AppendLine("事件总线：Publish " + EventBus.PublishCount + " 次 · PhaseChangedEvent 订阅者 " + EventBus.HandlerCount<PhaseChangedEvent>() + " · 已处理阶段事件 " + phaseEvents + " 次");
            sb.AppendLine("设计模式：单例(Singleton) / 状态机(State) / 事件总线(Observer) / 对象池(ObjectPool) / 工厂(Factory) / 策略(Strategy)");
            sb.AppendLine();
            foreach (var m in Modules)
                sb.AppendLine("[" + (m.done ? "已完成" : "计划中") + "] " + m.title + "：" + m.desc);
            sb.AppendLine();
            sb.AppendLine("最近流程事件（状态机驱动 UI 与战斗）：");
            sb.Append(CoreLog.Recent());
            return sb.ToString();
        }
    }
}
