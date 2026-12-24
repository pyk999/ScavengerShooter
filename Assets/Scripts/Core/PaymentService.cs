// 支付功能模块（课程答辩：PlayFab 云后端 + 本地模拟收银台）
//   · IpaymentProvider / MockPaymentProvider：完整走“创建订单→模拟收银台→支付回调→发放金币→记录订单”
//   · PlayFabService：真实调用 Title 111A80 的 Client API（LoginWithCustomID / UpdateUserData），把玩家摘要与订单同步到云端
//   · 不接入真实收款渠道、不真实扣款；接真实支付时替换 IPaymentProvider 并把发奖迁移到 CloudScript/服务器即可
using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

namespace Scavenger
{
    [Serializable]
    public class PayProduct
    {
        public string id, name;
        public int priceFen, coins;
    }

    [Serializable]
    public class PayOrder
    {
        public string orderId, productId, productName, status, createdAt, paidAt, provider, playFabId;
        public int priceFen, coins, bonusCoins;
    }

    [Serializable]
    public class PayOrderLog
    {
        public List<PayOrder> orders = new List<PayOrder>();
    }

    public class PaymentResult
    {
        public bool success;
        public string message;
    }

    public interface IPaymentProvider
    {
        string Name { get; }
        void Pay(PayOrder order, Action<PaymentResult> callback);
    }

    public class MockPaymentProvider : IPaymentProvider
    {
        public string Name { get { return "MockPaymentProvider（模拟收银台）"; } }
        public void Pay(PayOrder order, Action<PaymentResult> callback)
        {
            if (GameUI.Instance == null) { if (callback != null) callback(new PaymentResult { success = false, message = "界面未就绪" }); return; }
            GameUI.Instance.ShowMockCheckout(order, paid => { if (callback != null) callback(new PaymentResult { success = paid, message = paid ? "模拟支付成功" : "已取消支付" }); });
        }
    }

    public class PaymentPanelUpdater : MonoBehaviour
    {
        public Text text;
        void Update()
        {
            if (text == null) return;
            string r = PaymentService.Report();
            if (text.text != r) text.text = r;
        }
    }

    public static class PaymentService
    {
        public static IPaymentProvider Provider = new MockPaymentProvider();
        // 有 alipay_sandbox.json 时走支付宝沙箱（真实签名+收银台+查单）；否则回退模拟收银台
        public static IPaymentProvider ActiveProvider { get { return AlipaySandboxService.IsConfigured ? (IPaymentProvider)AlipaySandboxService.Provider : Provider; } }
        public static bool Busy { get; private set; }
        public static readonly List<PayProduct> Products = new List<PayProduct>
        {
            // 期末课程演示：1 分钱体验包，支付成功固定到账 1000 金币（无首充双倍）
            new PayProduct { id = "pack_1fen", name = "一分钱体验包（1000金币）", priceFen = 1, coins = 1000 },
        };
        public static string OrdersPath { get { return Path.Combine(Application.persistentDataPath, "orders.json"); } }
        static readonly List<PayOrder> orders = new List<PayOrder>();
        static bool loaded;

        static void EnsureLoaded()
        {
            if (loaded) return; loaded = true;
            try
            {
                if (File.Exists(OrdersPath))
                {
                    var log = JsonUtility.FromJson<PayOrderLog>(File.ReadAllText(OrdersPath, Encoding.UTF8));
                    if (log != null && log.orders != null) { orders.Clear(); orders.AddRange(log.orders); }
                }
            }
            catch (Exception e) { Debug.LogWarning("[Payment] 读取订单失败: " + e.Message); }
        }

        public static int PaidCount
        {
            get { EnsureLoaded(); int n = 0; foreach (var o in orders) if (o.status == "已支付") n++; return n; }
        }
        public static int TotalPaidCoins
        {
            get { EnsureLoaded(); int n = 0; foreach (var o in orders) if (o.status == "已支付") n += o.coins + o.bonusCoins; return n; }
        }
        public static PayOrder LastOrder { get { EnsureLoaded(); return orders.Count > 0 ? orders[0] : null; } }

        static void SaveOrders()
        {
            var log = new PayOrderLog(); log.orders.AddRange(orders);
            SaveSystem.AtomicWrite(OrdersPath, JsonUtility.ToJson(log, true));
        }

        // 供 PlayFab 同步用的订单摘要（最近 10 条，控制大小）
        public static string OrdersJson()
        {
            EnsureLoaded();
            var log = new PayOrderLog();
            for (int i = 0; i < orders.Count && i < 10; i++) log.orders.Add(orders[i]);
            return JsonUtility.ToJson(log);
        }

        public static void BeginPurchase(string productId)
        {
            var c = UserDatabase.Current;
            if (c == null || string.IsNullOrEmpty(c.username)) { GameUI.Instance.ShowToast("请先登录账号再充值"); return; }
            if (c.isGuest) { GameUI.Instance.ShowToast("游客模式不落盘，请用正式账号登录后充值"); return; }
            if (Busy) return;
            PayProduct p = Products.Find(x => x.id == productId);
            if (p == null) return;
            EnsureLoaded();
            var o = new PayOrder
            {
                orderId = "SC" + DateTime.Now.ToString("yyyyMMddHHmmss") + UnityEngine.Random.Range(100, 999),
                productId = p.id, productName = p.name, priceFen = p.priceFen, coins = p.coins,
                bonusCoins = 0,   // 不再做首充双倍：固定 +1000 金币
                status = "待支付", createdAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                provider = ActiveProvider.Name, playFabId = PlayFabService.PlayFabId ?? ""
            };
            Busy = true;
            // 同步尝试登录 PlayFab（失败也不阻塞本地模拟支付）
            PlayFabService.FireLoginAndSync();
            orders.Insert(0, o);
            SaveOrders();
            ActiveProvider.Pay(o, res =>
            {
                Busy = false;
                if (res != null && res.success)
                {
                    o.status = "已支付"; o.paidAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
                    o.playFabId = PlayFabService.PlayFabId ?? "";
                    // 发放金币（管理员金币无限由 UserPrefs 自动忽略；普通账号落盘）
                    int cur = UserPrefs.GetInt("TotalCoins", 0);
                    UserPrefs.SetInt("TotalCoins", cur + o.coins + o.bonusCoins);
                    SaveOrders();
                    CoreLog.Log("Payment 订单 " + o.orderId + " 已支付 +" + (o.coins + o.bonusCoins) + "金币");
                    PlayFabService.FireLoginAndSync();   // 支付成功后把摘要与订单推送到 PlayFab
                    if (GameUI.Instance != null) GameUI.Instance.ShowToast((o.status == "已支付" ? "支付成功（模拟）：+" : "支付成功：+") + (o.coins + o.bonusCoins) + " 金币");
                }
                else
                {
                    o.status = "已取消"; o.paidAt = "";
                    SaveOrders();
                    if (GameUI.Instance != null) GameUI.Instance.ShowToast("已取消支付，未扣款、未发放金币");
                }
            });
        }

        public static string Report()
        {
            EnsureLoaded();
            var sb = new StringBuilder();
            sb.AppendLine("支付渠道：" + ActiveProvider.Name + "    订单文件：" + OrdersPath);
            sb.AppendLine("PlayFab 云后端：" + PlayFabService.Status);
            sb.AppendLine("商品档位（一分钱体验包，支付成功固定到账 1000 金币）：");
            foreach (var p in Products) sb.AppendLine("  ¥" + (p.priceFen / 100f).ToString("0.00") + " → " + p.coins + " 金币  ·  " + p.name);
            sb.AppendLine("已支付订单：" + PaidCount + " 笔，累计发放 " + TotalPaidCoins + " 金币；订单总数：" + orders.Count);
            if (orders.Count > 0)
            {
                int n = 0;
                foreach (var o in orders)
                {
                    if (n >= 4) break;
                    sb.AppendLine("  " + o.orderId + " | " + o.productName + " ¥" + (o.priceFen / 100f).ToString("0.00") + " | " + o.status + " | +" + o.coins + (o.bonusCoins > 0 ? "+" + o.bonusCoins : "") + " 币 | " + o.createdAt);
                    n++;
                }
            }
            sb.AppendLine("流程：选择档位 → CreateOrder（待支付）→ 模拟收银台 → 回调成功 → 发放金币 → 写 orders.json（原子写）→ 同步到 PlayFab UserData(profile/orders)");
            if (AlipaySandboxService.IsConfigured)
            {
                sb.AppendLine("支付宝沙箱状态：" + AlipaySandboxService.Status);
                sb.AppendLine("支付宝沙箱流程：应用私钥 RSA2 签名 → alipay.trade.page.pay 打开浏览器沙箱收银台 → 每 2 秒 alipay.trade.query 查单 → 校验 out_trade_no+金额+TRADE_SUCCESS → 订单已支付 +1000 金币。沙箱为虚拟资金，不真实扣款。");
                sb.AppendLine("配置：" + AlipaySandboxService.ConfigPathUsed + "（应用私钥只在本地配置文件，不打包进仓库/Release）");
            }
            else sb.AppendLine("说明：模拟支付，不接入真实收款、不真实扣款；PlayFab 使用 Title 111A80 Client API（LoginWithCustomID / UpdateUserData），客户端不保存 Secret Key。");
            return sb.ToString().TrimEnd();
        }
    }

    [Serializable] public class PfProfile
    {
        public string game, updatedAt, lastOrder;
        public int coins, unlockedLevel, charUnlockMask;
    }
    [Serializable] class PfLoginResponse { public int code; public string status, errorMessage; public int errorCode; public PfLoginData data; }
    [Serializable] class PfLoginData { public string PlayFabId, SessionTicket; public bool NewlyCreated; }
    [Serializable] class PfUpdateResponse { public int code; public string status, errorMessage; }

    // PlayFab 客户端接入：Title 111A80 的真实 Client API（REST + UnityWebRequest + UniTask）
    public static class PlayFabService
    {
        public const string TitleId = "111A80";
        public const string ApiBase = "https://111A80.playfabapi.com/Client/";
        public static bool LoggedIn { get; private set; }
        public static string PlayFabId = "";
        public static string Status = "未连接（首次同步或支付时自动登录）";
        public static string LastSync = "";
        public static string LastError = "";
        static string ticket = "";
        static string lastUser = "";
        static bool busy;

        static string Quote(string s)
        {
            if (s == null) return "\"\"";
            var sb = new StringBuilder("\"");
            foreach (char c in s)
            {
                switch (c)
                {
                    case '\\': sb.Append("\\\\"); break;
                    case '"': sb.Append("\\\""); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default: if (c < 32) sb.Append(" "); else sb.Append(c); break;
                }
            }
            sb.Append("\""); return sb.ToString();
        }

        static string Sha1Hex(string s)
        {
            using (var sha = SHA1.Create())
            {
                var h = sha.ComputeHash(Encoding.UTF8.GetBytes(s));
                var sb = new StringBuilder();
                foreach (var b in h) sb.Append(b.ToString("x2"));
                return sb.ToString();
            }
        }

        static async UniTask<string> PostAsync(string method, string json, bool auth)
        {
            using (var req = new UnityWebRequest(ApiBase + method, "POST"))
            {
                req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json));
                req.downloadHandler = new DownloadHandlerBuffer();
                req.SetRequestHeader("Content-Type", "application/json");
                if (auth && !string.IsNullOrEmpty(ticket)) req.SetRequestHeader("X-Authorization", ticket);
                req.timeout = 30;
                await req.SendWebRequest();
                if (req.result != UnityWebRequest.Result.Success && string.IsNullOrEmpty(req.downloadHandler.text)) return "{\"code\":0,\"errorMessage\":" + Quote(req.error ?? "网络错误") + "}";
                return req.downloadHandler.text ?? "";
            }
        }

        // 供 UI 直接调用
        public static async void FireLoginAndSync()
        {
            try { await LoginAndSyncAsync(); }
            catch (Exception e) { LastError = e.Message; Status = "PlayFab 异常：" + e.Message; Debug.LogWarning("[PlayFab] Fire: " + e.Message); }
        }

        public static async UniTask<bool> LoginAndSyncAsync()
        {
            if (busy) return false;
            busy = true;
            try
            {
                var c = UserDatabase.Current;
                if (c == null || string.IsNullOrEmpty(c.username) || c.isGuest) { Status = "未登录正式账号，无法同步 PlayFab"; return false; }
                if (lastUser != c.username) { lastUser = c.username; LoggedIn = false; ticket = ""; PlayFabId = ""; }
                if (!LoggedIn)
                {
                    Status = "正在登录 PlayFab…";
                    string customId = "scav_" + Sha1Hex(c.username.ToLowerInvariant()).Substring(0, 20);
                    string body = "{\"TitleId\":\"" + TitleId + "\",\"CustomId\":" + Quote(customId) + ",\"CreateAccount\":true,\"InfoRequestParameters\":{\"GetUserData\":true}}";
                    string text = await PostAsync("LoginWithCustomID", body, false);
                    PfLoginResponse j = null;
                    try { j = JsonUtility.FromJson<PfLoginResponse>(text); } catch { }
                    if (j == null || j.code != 200 || j.data == null || string.IsNullOrEmpty(j.data.SessionTicket))
                    {
                        LastError = j != null ? (j.errorMessage ?? ("code=" + j.code)) : text.Substring(0, Math.Min(200, text.Length));
                        Status = "PlayFab 登录失败：" + LastError;
                        CoreLog.Log("PlayFab 登录失败：" + LastError);
                        return false;
                    }
                    ticket = j.data.SessionTicket;
                    PlayFabId = j.data.PlayFabId;
                    LoggedIn = true;
                    Status = "PlayFab 已连接 · PlayFabId " + PlayFabId + (j.data.NewlyCreated ? "（新建云端玩家）" : "");
                    CoreLog.Log("PlayFab 登录成功：" + PlayFabId);
                }
                return await PushAsync();
            }
            catch (Exception e)
            {
                LastError = e.Message; Status = "PlayFab 异常：" + e.Message;
                return false;
            }
            finally { busy = false; }
        }

        static async UniTask<bool> PushAsync()
        {
            var c = UserDatabase.Current;
            if (c == null || c.isGuest || !LoggedIn) return false;
            var last = PaymentService.LastOrder;
            var prof = new PfProfile
            {
                game = "ScavengerShooter", updatedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                coins = UserPrefs.GetInt("TotalCoins", 0), unlockedLevel = UserPrefs.GetInt("UnlockedLevel", 1),
                charUnlockMask = UserPrefs.GetInt("CharUnlockMask", 0), lastOrder = last != null ? last.orderId + ":" + last.status : ""
            };
            string profileJson = JsonUtility.ToJson(prof);
            string ordersJson = PaymentService.OrdersJson();
            string body = "{\"Data\":{\"profile\":{\"Value\":" + Quote(profileJson) + ",\"Permission\":\"Public\"},\"orders\":{\"Value\":" + Quote(ordersJson) + ",\"Permission\":\"Private\"}}}";
            string text = await PostAsync("UpdateUserData", body, true);
            PfUpdateResponse j = null;
            try { j = JsonUtility.FromJson<PfUpdateResponse>(text); } catch { }
            if (j == null || j.code != 200)
            {
                LastError = j != null ? (j.errorMessage ?? ("code=" + j.code)) : text.Substring(0, Math.Min(200, text.Length));
                Status = "云端同步失败：" + LastError;
                CoreLog.Log("PlayFab 同步失败：" + LastError);
                return false;
            }
            LastSync = DateTime.Now.ToString("HH:mm:ss");
            Status = "PlayFab 已连接 · PlayFabId " + PlayFabId + " · 最近同步 " + LastSync;
            CoreLog.Log("PlayFab 同步成功：" + LastSync + "（profile + orders）");
            return true;
        }
    }
}
