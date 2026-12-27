// 局域网联机（主机权威）：UDP 广播找房 + TCP 长连接（按行 JSON 协议）。
//  主机：跑完整战斗模拟（波次/敌人/掉落/伤害/增益）；广播世界状态快照给客机。
//  客机：本地只做“自己的角色移动/开火请求/UI”；敌人、血量、波次由主机快照驱动（只读镜像）。
// 连接流程：主机创建房间 → 客机输入 4 位房间号 → UDP 找到主机 → TCP 连接 → hello/welcome 握手 → 双方同时开始战斗。
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using UnityEngine;

namespace Scavenger
{
    public class NetManager
    {
        public const int DiscoveryPort = 27777;
        public const int TcpPort = 27778;

        public bool isHost;
        public bool connected;        // TCP 已就绪（主机 = 正在监听；客机 = 已连上主机）
        public bool partnerJoined;    // 握手完成：两人都就位，可以开战
        public int remoteCharacterId = -1;   // 对方在握手时选的 CharacterId（-1=未知）
        public string roomCode = "";
        public string status = "";    // 等待页显示的状态文字
        public string lastError = "";

        TcpListener listener;
        TcpClient client;
        NetworkStream stream;
        Thread listenThread, readThread, searchThread;
        UdpClient udpDiscovery;
        volatile bool runningFlag;
        readonly object sendLock = new object();
        readonly ConcurrentQueue<string> inbox = new ConcurrentQueue<string>();

        // ---------------- 本机局域网 IP（等待页展示，便于排查） ----------------
        // 优先选有默认网关的物理网卡（Wi-Fi / 以太网），跳过 VirtualBox / VMware 等虚拟网卡
        public static string LocalIPv4()
        {
            try
            {
                string fallback = "";
                foreach (var ni in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (ni.OperationalStatus != OperationalStatus.Up) continue;
                    if (ni.NetworkInterfaceType != NetworkInterfaceType.Ethernet && ni.NetworkInterfaceType != NetworkInterfaceType.Wireless80211) continue;
                    var props = ni.GetIPProperties();
                    bool hasGw = false;
                    foreach (var gw in props.GatewayAddresses)
                        if (gw.Address != null && gw.Address.AddressFamily == AddressFamily.InterNetwork && !gw.Address.Equals(IPAddress.Any)) { hasGw = true; break; }
                    foreach (var ua in props.UnicastAddresses)
                    {
                        if (ua.Address.AddressFamily != AddressFamily.InterNetwork) continue;
                        string s = ua.Address.ToString();
                        if (s.StartsWith("169.254.")) continue;
                        if (hasGw) return s;
                        if (fallback == "") fallback = s;
                    }
                }
                return fallback == "" ? "127.0.0.1" : fallback;
            }
            catch { return "127.0.0.1"; }
        }

        // ---------------- 主机 ----------------
        public bool StartHost()
        {
            Stop();
            isHost = true;
            lastError = "";
            roomCode = UnityEngine.Random.Range(1000, 10000).ToString();
            try
            {
                listener = new TcpListener(IPAddress.Any, TcpPort);
                listener.Start();
            }
            catch (Exception e)
            {
                lastError = "端口 " + TcpPort + " 不可用（" + e.Message + "）";
                listener = null;
                isHost = false;
                connected = false;
                return false;
            }
            runningFlag = true;
            connected = true;
            partnerJoined = false;
            remoteCharacterId = -1;
            status = "等待好友加入…";
            listenThread = new Thread(ListenLoop) { IsBackground = true };
            listenThread.Start();
            try { StartDiscoveryResponder(); }
            catch (Exception e) { Debug.LogWarning("[Net] UDP 发现服务启动失败：" + e.Message); }
            Debug.Log("[Net] 主机监听 " + TcpPort + "，房间号 " + roomCode + "，本机 IP " + LocalIPv4());
            return true;
        }

        void ListenLoop()
        {
            while (runningFlag && listener != null)
            {
                try
                {
                    var c = listener.AcceptTcpClient();
                    if (client != null)
                    {
                        // 已经有一名玩家了（最多两人）——拒绝后来的连接
                        try { c.Close(); } catch { }
                        continue;
                    }
                    c.NoDelay = true;
                    client = c;
                    stream = c.GetStream();
                    StartReader();
                }
                catch (Exception)
                {
                    if (!runningFlag) break;
                    Thread.Sleep(60);
                }
            }
        }

        // ---------------- 客机 ----------------
        // 返回 true 表示已开始异步搜索/连接（结果看 partnerJoined / status）；房间号格式错误返回 false
        public bool JoinByCode(string code)
        {
            if (string.IsNullOrEmpty(code) || code.Length != 4) return false;
            foreach (char ch in code) if (ch < '0' || ch > '9') return false;
            Stop();
            isHost = false;
            connected = false;
            partnerJoined = false;
            lastError = "";
            status = "正在搜索房间…";
            runningFlag = true;
            searchThread = new Thread(() => DiscoverAndConnect(code)) { IsBackground = true };
            searchThread.Start();
            return true;
        }

        void DiscoverAndConnect(string code)
        {
            IPAddress host = null;
            UdpClient udp = null;
            try
            {
                udp = new UdpClient();
                udp.EnableBroadcast = true;
                udp.Client.ReceiveTimeout = 250;
                var req = Encoding.UTF8.GetBytes("SCAVENGER_FIND:" + code);
                var targets = new List<IPEndPoint>
                {
                    new IPEndPoint(IPAddress.Broadcast, DiscoveryPort),
                    new IPEndPoint(IPAddress.Loopback, DiscoveryPort)
                };
                // 各网卡定向广播（多网卡 / 虚拟机网卡时 255.255.255.255 可能走错网卡，这里补齐）
                try
                {
                    foreach (var ni in NetworkInterface.GetAllNetworkInterfaces())
                    {
                        if (ni.OperationalStatus != OperationalStatus.Up) continue;
                        if (ni.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                        foreach (var ua in ni.GetIPProperties().UnicastAddresses)
                        {
                            if (ua.Address.AddressFamily != AddressFamily.InterNetwork || ua.IPv4Mask == null) continue;
                            var ip = ua.Address.GetAddressBytes();
                            var mk = ua.IPv4Mask.GetAddressBytes();
                            if (ip.Length != 4 || mk.Length != 4) continue;
                            var bc = new byte[4];
                            for (int i = 0; i < 4; i++) bc[i] = (byte)(ip[i] | (~mk[i]));
                            try { targets.Add(new IPEndPoint(new IPAddress(bc), DiscoveryPort)); } catch { }
                        }
                    }
                }
                catch { }

                var deadline = DateTime.UtcNow.AddSeconds(4.0);
                var lastSend = DateTime.MinValue;
                while (runningFlag && host == null && DateTime.UtcNow < deadline)
                {
                    if ((DateTime.UtcNow - lastSend).TotalMilliseconds > 650)
                    {
                        lastSend = DateTime.UtcNow;
                        foreach (var ep in targets)
                        {
                            try { udp.Send(req, req.Length, ep); } catch { }
                        }
                    }
                    try
                    {
                        IPEndPoint remote = new IPEndPoint(IPAddress.Any, 0);
                        var resp = udp.Receive(ref remote);
                        string msg = Encoding.UTF8.GetString(resp);
                        if (msg.StartsWith("SCAVENGER_ROOM:" + code)) { host = remote.Address; break; }
                    }
                    catch (SocketException) { /* ReceiveTimeout，继续等 */ }
                }
            }
            catch (Exception e) { Debug.Log("[Net] 搜索房间异常：" + e.Message); }
            finally { try { udp?.Close(); } catch { } }

            if (!runningFlag) return;
            if (host == null)
            {
                status = "未找到房间，请核对房间号（或检查防火墙 / 是否同一局域网）";
                lastError = "notfound";
                runningFlag = false;
                return;
            }
            if (host.Equals(IPAddress.Any) || host.Equals(IPAddress.IPv6Any)) host = IPAddress.Loopback;
            status = "正在连接主机…";
            ConnectToHost(host);
        }

        void ConnectToHost(IPAddress addr)
        {
            try
            {
                var c = new TcpClient();
                c.NoDelay = true;
                var ar = c.BeginConnect(addr, TcpPort, null, null);
                if (!ar.AsyncWaitHandle.WaitOne(4500))
                {
                    try { c.Close(); } catch { }
                    status = "连接主机超时（请检查主机防火墙是否放行 27778 端口）";
                    lastError = "timeout";
                    runningFlag = false;
                    return;
                }
                c.EndConnect(ar);
                if (!runningFlag) { try { c.Close(); } catch { } return; }
                client = c;
                stream = c.GetStream();
                connected = true;
                StartReader();
                int myChar = Game.Instance != null ? (int)Game.Instance.selectedCharacter : 0;
                Send("{\"type\":\"hello\",\"c\":" + myChar + "}");
                status = "已连接主机，等待开始…";
                Debug.Log("[Net] 已连接主机 " + addr);
            }
            catch (Exception e)
            {
                status = "连接失败：" + e.Message;
                lastError = "connect";
                runningFlag = false;
            }
        }

        // 主机：客机掉线后保留原房间号与端口，重新监听并恢复 UDP 房间广播，让好友能输入同一房间号重新加入
        public void BeginRejoinListen()
        {
            if (!isHost) return;
            runningFlag = false;   // 先让旧的 Accept/读包/UDP 线程自然退出
            try { listener?.Stop(); } catch { }
            try { client?.Close(); } catch { }
            try { stream?.Close(); } catch { }
            try { udpDiscovery?.Close(); } catch { }
            Thread.Sleep(120);
            client = null; stream = null; udpDiscovery = null;
            partnerJoined = false; remoteCharacterId = -1;
            runningFlag = true; connected = true; status = "等待好友重新加入…";
            try
            {
                listener = new TcpListener(IPAddress.Any, TcpPort);
                listener.Start();
            }
            catch (Exception e)
            {
                lastError = e.Message; connected = false; runningFlag = false;
                Debug.LogWarning("[Net] 等待重连监听启动失败：" + e.Message);
                return;
            }
            listenThread = new Thread(ListenLoop) { IsBackground = true };
            listenThread.Start();
            try { StartDiscoveryResponder(); } catch (Exception e) { Debug.LogWarning("[Net] UDP 房间广播重启失败：" + e.Message); }
            Debug.Log("[Net] 房间 " + roomCode + " 等待客机重新加入");
        }

        // ---------------- 公共：收包线程 ----------------
        void StartReader()
        {
            var s = stream;
            if (s == null) return;
            readThread = new Thread(() =>
            {
                var buf = new byte[16384];
                var sb = new StringBuilder();
                try
                {
                    while (runningFlag && s != null)
                    {
                        int n = s.Read(buf, 0, buf.Length);
                        if (n <= 0) break;
                        sb.Append(Encoding.UTF8.GetString(buf, 0, n));
                        int idx;
                        string all = sb.ToString();
                        int start = 0;
                        while ((idx = all.IndexOf('\n', start)) >= 0)
                        {
                            string line = all.Substring(start, idx - start).Trim();
                            if (line.Length > 0) inbox.Enqueue(line);
                            start = idx + 1;
                        }
                        sb.Length = 0;
                        if (start < all.Length) sb.Append(all, start, all.Length - start);
                    }
                }
                catch (Exception) { }
                if (runningFlag)
                {
                    runningFlag = false;
                    connected = false;
                    partnerJoined = false;
                    status = isHost ? "对方已断开连接" : "与主机断开连接";
                }
            }) { IsBackground = true };
            readThread.Start();
        }

        public void Stop()
        {
            runningFlag = false;
            partnerJoined = false;
            connected = false;
            remoteCharacterId = -1;
            try { listener?.Stop(); } catch { }
            try { client?.Close(); } catch { }
            try { stream?.Close(); } catch { }
            try { udpDiscovery?.Close(); } catch { }
            listener = null; client = null; stream = null; udpDiscovery = null;
            string junk;
            while (inbox.TryDequeue(out junk)) { }
        }

        // ---------------- UDP 发现应答（主机） ----------------
        void StartDiscoveryResponder()
        {
            udpDiscovery = new UdpClient(DiscoveryPort);
            udpDiscovery.EnableBroadcast = true;
            var t = new Thread(() =>
            {
                while (runningFlag)
                {
                    try
                    {
                        IPEndPoint any = new IPEndPoint(IPAddress.Any, 0);
                        var bytes = udpDiscovery.Receive(ref any);
                        string msg = Encoding.UTF8.GetString(bytes);
                        bool want = false, find = false;
                        if (msg == "SCAVENGER_DISCOVER") want = true;
                        else if (msg.StartsWith("SCAVENGER_FIND:"))
                        {
                            find = true;
                            want = msg.Substring("SCAVENGER_FIND:".Length).Trim() == roomCode;
                        }
                        if (want)
                        {
                            var resp = Encoding.UTF8.GetBytes((find ? "SCAVENGER_ROOM:" + roomCode : "SCAVENGER_ROOM:" + roomCode + ":拾荒射手房间"));
                            udpDiscovery.Send(resp, resp.Length, new IPEndPoint(any.Address, any.Port));
                        }
                    }
                    catch (Exception) { if (!runningFlag) break; }
                }
            }) { IsBackground = true };
            t.Start();
        }

        // ---------------- 发送 ----------------
        public void Send(string json)
        {
            var s = stream;
            if (s == null) return;
            try
            {
                lock (sendLock)
                {
                    var data = Encoding.UTF8.GetBytes(json + "\n");
                    s.Write(data, 0, data.Length);
                    s.Flush();
                }
            }
            catch (Exception) { }
        }

        static string F1(float v) { return v.ToString("0.#", CultureInfo.InvariantCulture); }

        // 客机：本地玩家位置
        public void SendPlayerPos(Vector2 pos)
        {
            if (!connected || isHost) return;
            Send("{\"type\":\"p\",\"x\":" + F1(pos.x) + ",\"y\":" + F1(pos.y) + "}");
        }

        // 开火请求 / 箭矢表现同步
        public void SendArrow(Vector2 pos, Vector2 dir, float dmg, int pierce, bool crit, int owner)
        {
            if (!connected) return;
            Send("{\"type\":\"arrow\",\"x\":" + F1(pos.x) + ",\"y\":" + F1(pos.y) +
                 ",\"dx\":" + dir.x.ToString("0.###", CultureInfo.InvariantCulture) + ",\"dy\":" + dir.y.ToString("0.###", CultureInfo.InvariantCulture) +
                 ",\"dmg\":" + F1(dmg) + ",\"pierce\":" + pierce +
                 ",\"crit\":" + (crit ? "true" : "false") + ",\"owner\":" + owner + "}");
        }

        // 客机 → 主机：主动技能事件（梅的火区 / 砚的震退需要在主机权威世界里结算，岚/影仅表现）
        public void SendSkill(int characterId, Vector2 dir)
        {
            if (!connected || isHost) return;
            Send("{\"type\":\"skill\",\"c\":" + characterId + ",\"dx\":" + dir.x.ToString("0.###", CultureInfo.InvariantCulture) + ",\"dy\":" + dir.y.ToString("0.###", CultureInfo.InvariantCulture) + "}");
        }

        // 主机：世界快照（波次 / 两名玩家 / 全部存活敌人）
        public void SendSnapshot()
        {
            var g = Game.Instance;
            if (g == null || !isHost || !connected || !partnerJoined || g.waves == null) return;
            var sb = new StringBuilder(1024);
            sb.Append("{\"type\":\"snap\",\"w\":").Append(g.waves.wave > 0 ? g.waves.wave : 1)
              .Append(",\"sc\":").Append(g.score).Append(",\"tk\":").Append(g.totalKills);
            sb.Append(",\"ps\":[");
            bool first = true;
            if (g.players != null)
            {
                foreach (var p in g.players)
                {
                    if (p == null || p.stats == null) continue;
                    if (!first) sb.Append(',');
                    first = false;
                    sb.Append('[').Append(p.playerId)
                      .Append(',').Append(F1(p.stats.hp))
                      .Append(',').Append(F1(p.stats.maxHp))
                      .Append(',').Append(F1(p.stats.shield))
                      .Append(',').Append(F1(p.transform.position.x))
                      .Append(',').Append(F1(p.transform.position.y))
                      .Append(',').Append(p.stats.kills)
                      .Append(',').Append(p.stats.coins)
                      .Append(',').Append(p.stats.expSystem != null ? p.stats.expSystem.level : 1)
                      .Append(',').Append(p.stats.expSystem != null ? p.stats.expSystem.currentExp : 0)
                      .Append(',').Append(p.stats.expSystem != null ? p.stats.expSystem.expToNext : 30)
                      .Append(']');
                }
            }
            sb.Append("],\"l\":[");
            first = true;
            if (g.activeEnemies != null)
            {
                foreach (var e in g.activeEnemies)
                {
                    if (e == null || !e.gameObject.activeSelf) continue;
                    if (!first) sb.Append(',');
                    first = false;
                    Vector3 ep = e.transform.position;
                    sb.Append('[').Append(e.netId).Append(',').Append((int)e.type)
                      .Append(',').Append(F1(ep.x)).Append(',').Append(F1(ep.y))
                      .Append(',').Append(F1(e.hp)).Append(',').Append(F1(e.maxHp))
                      .Append(',').Append(e.waveIndex).Append(']');
                }
            }
            sb.Append("]}");
            Send(sb.ToString());
        }

        // 主机：一次性事件（lvl 关卡完成 / clear 通关 / over 全灭结算）
        public void SendEvent(string k)
        {
            if (!isHost || !connected) return;
            Send("{\"type\":\"ev\",\"k\":\"" + k + "\"}");
        }

        // 主机 → 客机：掉落物生成（客机端为只做表现的 ghost 掉落物，奖励仍由主机结算）
        public void SendDrop(int netId, int type, Vector2 pos, Vector2 vel, int value, string blessId, string curseId)
        {
            if (!isHost || !connected) return;
            Send("{\"type\":\"drop\",\"id\":" + netId + ",\"t\":" + type + ",\"x\":" + F1(pos.x) + ",\"y\":" + F1(pos.y) +
                 ",\"vx\":" + F1(vel.x) + ",\"vy\":" + F1(vel.y) + ",\"val\":" + value + ",\"b\":\"" + (blessId ?? "") + "\",\"c\":\"" + (curseId ?? "") + "\"}");
        }
        // 主机 → 客机：掉落的祝福/诅咒被拾取并生效（客机本地补上对应 stats 与特效）
        public void SendDropBless(int playerId, string blessingId, bool curse)
        {
            if (!isHost || !connected) return;
            Send("{\"type\":\"dropbless\",\"p\":" + playerId + ",\"id\":\"" + blessingId + "\",\"curse\":" + (curse ? 1 : 0) + "}");
        }
        // 主机 → 客机：敌方弹幕（Boss/精英/萨满子弹）在客机端镜像飞行 + 命中特效
        public void SendEnemyProjectile(Vector2 pos, Vector2 dir, float speed, float dmg, string bulletKey)
        {
            if (!isHost || !connected) return;
            Send("{\"type\":\"proj\",\"x\":" + F1(pos.x) + ",\"y\":" + F1(pos.y) + ",\"dx\":" + dir.x.ToString("0.###", CultureInfo.InvariantCulture) + ",\"dy\":" + dir.y.ToString("0.###", CultureInfo.InvariantCulture) +
                 ",\"sp\":" + F1(speed) + ",\"dmg\":" + F1(dmg) + ",\"k\":\"" + (bulletKey ?? "") + "\"}");
        }
        // 主机 → 客机：怪物击杀消散特效（客机镜像怪被快照回收前先播死亡碎点/粒子）
        public void SendDeathFx(Vector2 pos, bool boss)
        {
            if (!isHost || !connected) return;
            Send("{\"type\":\"deathfx\",\"x\":" + F1(pos.x) + ",\"y\":" + F1(pos.y) + ",\"boss\":" + (boss ? 1 : 0) + "}");
        }
        // 主机 → 客机：命中瞬间特效（客机没有本地命中判定，需要这份显式反馈）
        public void SendHitFx(Vector2 pos, bool crit)
        {
            if (!isHost || !connected) return;
            Send("{\"type\":\"hit\",\"x\":" + F1(pos.x) + ",\"y\":" + F1(pos.y) + ",\"crit\":" + (crit ? "true" : "false") + "}");
        }
        // 联机暂停/继续（任一方都可发起，双方同步冻结）
        public void SendPause(bool paused)
        {
            if (!connected) return;
            Send("{\"type\":\"pause\",\"v\":" + (paused ? 1 : 0) + "}");
        }
        // 主机 → 客机：同步祝福门的两个选项（id + 是否里程碑门）
        public void SendGate(string l, string r, bool milestone)
        {
            if (!isHost || !connected) return;
            Send("{\"type\":\"gate\",\"l\":\"" + l + "\",\"r\":\"" + r + "\",\"m\":" + (milestone ? 1 : 0) + "}");
        }
        // 客机 → 主机：我选了哪一个（0=左 1=右）
        public void SendGatePick(int index)
        {
            if (isHost || !connected) return;
            Send("{\"type\":\"gatepick\",\"i\":" + index + "}");
        }
        // 主机 → 客机：双方的选择都已确定，下发各自获得的祝福/诅咒
        public void SendGateApply(string hostBlessingId, string guestBlessingId)
        {
            if (!isHost || !connected) return;
            Send("{\"type\":\"gateapply\",\"h\":\"" + hostBlessingId + "\",\"c\":\"" + guestBlessingId + "\"}");
        }

        // 兼容旧调用（拾取由主机统一结算，不再需要单独通知）
        public void SendPickup(int playerId, string dropType) { }

        // ---------------- 接收处理（主线程 Game.Update 每帧调用） ----------------
        public void ProcessIncoming()
        {
            string line;
            while (inbox.TryDequeue(out line))
            {
                if (string.IsNullOrEmpty(line)) continue;
                try { HandleMessage(line); }
                catch (Exception e) { Debug.LogWarning("[Net] 收到无法解析的消息：" + e.Message); }
            }
        }

        static float ToF(object o) { return o == null ? 0f : Convert.ToSingle(o, CultureInfo.InvariantCulture); }
        static long ToL(object o) { return o == null ? 0L : Convert.ToInt64(o, CultureInfo.InvariantCulture); }

        void HandleMessage(string json)
        {
            var d = MiniJson.Parse(json) as Dictionary<string, object>;
            if (d == null) return;
            string type = d.ContainsKey("type") ? d["type"] as string : "";
            switch (type)
            {
                case "hello":
                    if (isHost && client != null)
                    {
                        int rc = d.ContainsKey("c") ? (int)ToL(d["c"]) : 1;
                        remoteCharacterId = rc >= 0 && rc <= 3 ? rc : 1;
                        partnerJoined = true;
                        status = "好友已加入";
                        int hc = Game.Instance != null ? (int)Game.Instance.selectedCharacter : 0;
                        Send("{\"type\":\"welcome\",\"c\":" + hc + "}");
                        Debug.Log("[Net] 客机握手成功，对方角色=" + remoteCharacterId);
                    }
                    break;
                case "welcome":
                    if (!isHost)
                    {
                        int hc = d.ContainsKey("c") ? (int)ToL(d["c"]) : 0;
                        remoteCharacterId = hc >= 0 && hc <= 3 ? hc : 0;
                        partnerJoined = true;
                        status = "已连接主机";
                    }
                    break;
                case "p":
                    if (isHost) ApplyRemotePos(ToF(d["x"]), ToF(d["y"]));
                    break;
                case "arrow":
                    HandleArrow(d);
                    break;
                case "skill":
                    if (isHost && Game.Instance != null)
                        Game.Instance.HostApplyClientSkill((int)ToL(d["c"]), new Vector2(ToF(d["dx"]), ToF(d["dy"])));
                    break;
                case "snap":
                    if (!isHost && Game.Instance != null) Game.Instance.ApplyHostSnapshot(d);
                    break;
                case "ev":
                    if (!isHost && Game.Instance != null) Game.Instance.OnHostEvent(d.ContainsKey("k") ? d["k"] as string : "");
                    break;
                case "pause":
                    if (Game.Instance != null) Game.Instance.ApplyRemotePause(ToL(d.ContainsKey("v") ? d["v"] : 0) != 0);
                    break;
                case "gate":
                    if (!isHost && Game.Instance != null)
                        Game.Instance.OnRemoteGate(d["l"] as string, d["r"] as string, ToL(d.ContainsKey("m") ? d["m"] : 0) != 0);
                    break;
                case "gatepick":
                    if (isHost && Game.Instance != null) Game.Instance.OnRemoteGatePick((int)ToL(d.ContainsKey("i") ? d["i"] : -1));
                    break;
                case "gateapply":
                    if (!isHost && Game.Instance != null)
                        Game.Instance.OnRemoteGateApply(d["h"] as string, d["c"] as string);
                    break;
                case "hit":
                    if (!isHost && Game.Instance != null)
                        Game.Instance.OnRemoteHitFx(ToF(d["x"]), ToF(d["y"]), d.ContainsKey("crit") && d["crit"] is bool && (bool)d["crit"]);
                    break;
                case "deathfx":
                    if (!isHost && Game.Instance != null)
                        Game.Instance.OnRemoteDeathFx(ToF(d["x"]), ToF(d["y"]), ToL(d.ContainsKey("boss") ? d["boss"] : 0) != 0);
                    break;
                case "drop":
                    if (!isHost && Game.Instance != null)
                        Game.Instance.SpawnNetDrop((int)ToL(d["id"]), (int)ToL(d["t"]), ToF(d["x"]), ToF(d["y"]), ToF(d["vx"]), ToF(d["vy"]), (int)ToL(d["val"]), d["b"] as string, d["c"] as string);
                    break;
                case "dropbless":
                    if (!isHost && Game.Instance != null)
                        Game.Instance.OnRemoteDropBless((int)ToL(d["p"]), d["id"] as string, ToL(d.ContainsKey("curse") ? d["curse"] : 0) != 0);
                    break;
                case "proj":
                    if (!isHost && Game.Instance != null)
                        Game.Instance.SpawnNetProjectile(new Vector2(ToF(d["x"]), ToF(d["y"])), new Vector2(ToF(d["dx"]), ToF(d["dy"])), ToF(d["sp"]), ToF(d["dmg"]), d["k"] as string);
                    break;
            }
        }

        void ApplyRemotePos(float x, float y)
        {
            var g = Game.Instance;
            if (g == null || g.players == null) return;
            Player remote = null;
            foreach (var p in g.players) if (p != null && !p.isLocal) { remote = p; break; }
            if (remote == null) return;
            remote.transform.position = Vector2.Lerp(remote.transform.position, new Vector2(x, y), 0.5f);
        }

        void HandleArrow(Dictionary<string, object> d)
        {
            var g = Game.Instance;
            if (g == null) return;
            Vector2 pos = new Vector2(ToF(d["x"]), ToF(d["y"]));
            Vector2 dir = new Vector2(ToF(d["dx"]), ToF(d["dy"]));
            float dmg = ToF(d["dmg"]);
            int pierce = (int)ToL(d["pierce"]);
            bool crit = d.ContainsKey("crit") && d["crit"] is bool && (bool)d["crit"];
            int owner = (int)ToL(d["owner"]);
            if (isHost && g.mode == GameMode.Host)
            {
                // 客机开火请求：在主机上生成真实箭矢（伤害/击杀/掉落都按主人计算），再回显给客机当画面
                g.SpawnArrow(pos, dir, dmg, pierce, crit, 0f, owner, 0f);
                // 客机已在自己本地立即生成表现箭，主机不再回显 client 的原箭（只回显主机自己的箭），避免重复
            }
            else if (!isHost && g.mode == GameMode.Client)
            {
                // 客机本地：只做表现（敌人都是镜像，不会造成本地伤害）
                g.SpawnArrow(pos, dir, dmg, pierce, crit, 0f, owner, 0f);
            }
        }
    }

    // 极简 JSON 解析器（避免依赖外部库）
    public static class MiniJson
    {
        public static object Parse(string json)
        {
            int i = 0;
            return ParseValue(json, ref i);
        }

        static void SkipWs(string s, ref int i) { while (i < s.Length && char.IsWhiteSpace(s[i])) i++; }

        static object ParseValue(string s, ref int i)
        {
            SkipWs(s, ref i);
            if (i >= s.Length) return null;
            char c = s[i];
            if (c == '{') return ParseObject(s, ref i);
            if (c == '[') return ParseArray(s, ref i);
            if (c == '"') return ParseString(s, ref i);
            if (c == 't') { i += 4; return true; }
            if (c == 'f') { i += 5; return false; }
            if (c == 'n') { i += 4; return null; }
            return ParseNumber(s, ref i);
        }

        static Dictionary<string, object> ParseObject(string s, ref int i)
        {
            var dict = new Dictionary<string, object>();
            i++; // {
            SkipWs(s, ref i);
            while (i < s.Length && s[i] != '}')
            {
                string key = ParseString(s, ref i);
                SkipWs(s, ref i);
                i++; // :
                var val = ParseValue(s, ref i);
                dict[key] = val;
                SkipWs(s, ref i);
                if (i < s.Length && s[i] == ',') i++;
                SkipWs(s, ref i);
            }
            i++; // }
            return dict;
        }

        static List<object> ParseArray(string s, ref int i)
        {
            var list = new List<object>();
            i++; // [
            SkipWs(s, ref i);
            while (i < s.Length && s[i] != ']')
            {
                list.Add(ParseValue(s, ref i));
                SkipWs(s, ref i);
                if (i < s.Length && s[i] == ',') i++;
                SkipWs(s, ref i);
            }
            i++; // ]
            return list;
        }

        static string ParseString(string s, ref int i)
        {
            i++; // "
            var sb = new StringBuilder();
            while (i < s.Length && s[i] != '"')
            {
                if (s[i] == '\\') { i++; if (i < s.Length) sb.Append(s[i]); }
                else sb.Append(s[i]);
                i++;
            }
            i++; // "
            return sb.ToString();
        }

        static object ParseNumber(string s, ref int i)
        {
            int start = i;
            while (i < s.Length && (char.IsDigit(s[i]) || s[i] == '-' || s[i] == '.' || s[i] == 'e' || s[i] == 'E' || s[i] == '+')) i++;
            string num = s.Substring(start, i - start);
            if (num.Contains(".") || num.Contains("e") || num.Contains("E"))
                return double.Parse(num, CultureInfo.InvariantCulture);
            return long.Parse(num, CultureInfo.InvariantCulture);
        }
    }
}
