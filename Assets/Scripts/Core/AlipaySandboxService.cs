// 支付宝沙箱支付（真实开放平台签名 + 沙箱收银台 + 查单，虚拟资金，不是真实扣款）
//   · 读取 alipay_sandbox.json（放在 persistentDataPath 或 exe 同目录，绝不会打包进仓库/Release）
//   · 用应用私钥做 RSA2(SHA256withRSA) 签名：
//       alipay.trade.page.pay（电脑网站支付）→ Application.OpenURL 打开沙箱收银台
//       alipay.trade.query（每 2 秒轮询）→ code=10000 & trade_status=TRADE_SUCCESS/TRADE_FINISHED → 支付成功
//   · 校验定单号 + 金额（0.01），不依赖公钥验签（沙箱演示走 HTTPS）
//   · 未配置 alipay_sandbox.json 时 PaymentService 自动回退 MockPaymentProvider，不影响 Release 版用户
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace Scavenger
{
    [Serializable]
    public class AlipayConfig
    {
        public string app_id;
        public string app_private_key;
        public string alipay_public_key;
        public string sandbox_gateway;
    }

    [Serializable]
    class AlipayQueryEnvelope
    {
        public AlipayQueryResponse alipay_trade_query_response;
    }

    [Serializable]
    class AlipayQueryResponse
    {
        public string code, msg, sub_code, sub_msg;
        public string out_trade_no, trade_status, total_amount, trade_no;
        public string buyer_logon_id, receipt_amount;
    }

    public class AlipaySandboxProvider : IPaymentProvider
    {
        public string Name { get { return "支付宝沙箱（alipay.trade.page.pay + alipay.trade.query）"; } }
        public void Pay(PayOrder order, Action<PaymentResult> callback)
        {
            AlipaySandboxService.StartPayment(order, callback);
        }
    }

    // 挂在隐藏的常驻对象上跑协程查单（避免 batchmode 下 UniTask PlayerLoop 问题）
    public class AlipaySandboxDriver : MonoBehaviour
    {
        static AlipaySandboxDriver inst;
        bool running;
        public static AlipaySandboxDriver Ensure()
        {
            if (inst != null) return inst;
            var go = new GameObject("AlipaySandboxDriver");
            DontDestroyOnLoad(go);
            inst = go.AddComponent<AlipaySandboxDriver>();
            return inst;
        }

        public void Begin(PayOrder order, Action<PaymentResult> callback)
        {
            if (running) { running = false; StopAllCoroutines(); }
            running = true;
            StartCoroutine(Poll(order, callback));
        }

        IEnumerator Poll(PayOrder order, Action<PaymentResult> callback)
        {
            float start = Time.realtimeSinceStartup;
            const float maxWait = 300f;
            while (running && Time.realtimeSinceStartup - start < maxWait)
            {
                yield return new WaitForSecondsRealtime(2f);
                if (!running) yield break;
                string url = AlipaySandboxService.BuildQueryUrl(order.orderId);
                if (string.IsNullOrEmpty(url)) { AlipaySandboxService.Status = "支付宝沙箱：签名失败"; running = false; callback(new PaymentResult { success = false, message = AlipaySandboxService.LastError }); yield break; }
                using (var req = UnityWebRequest.Get(url))
                {
                    req.timeout = 20;
                    yield return req.SendWebRequest();
                    string txt = req.downloadHandler != null ? req.downloadHandler.text : null;
                    if (string.IsNullOrEmpty(txt))
                    {
                        AlipaySandboxService.Status = "支付宝沙箱：查单网络错误 " + (req.error ?? "") + "（继续重试）";
                        continue;
                    }
                    AlipaySandboxService.QueryResult qr = AlipaySandboxService.ParseQuery(txt, order);
                    if (qr.success)
                    {
                        running = false;
                        AlipaySandboxService.Status = "支付宝沙箱：支付成功 ¥0.01，订单 " + order.orderId + " 已付款（trade_no=" + qr.tradeNo + "）";
                        CoreLog.Log("AlipaySandbox: 支付成功 " + order.orderId + " trade_no=" + qr.tradeNo);
                        callback(new PaymentResult { success = true, message = AlipaySandboxService.Status });
                        yield break;
                    }
                    if (qr.definitiveFail)
                    {
                        running = false;
                        AlipaySandboxService.Status = "支付宝沙箱：查单失败 " + qr.error;
                        callback(new PaymentResult { success = false, message = AlipaySandboxService.Status });
                        yield break;
                    }
                    AlipaySandboxService.Status = "支付宝沙箱：等待买家在浏览器付款…（已等待 " + Mathf.CeilToInt(Time.realtimeSinceStartup - start) + " 秒 / 最多 5 分钟）";
                }
            }
            if (running)
            {
                running = false;
                AlipaySandboxService.Status = "支付宝沙箱：支付超时（5 分钟未付款），订单未支付";
                callback(new PaymentResult { success = false, message = AlipaySandboxService.Status });
            }
        }
    }

    public static class AlipaySandboxService
    {
        public class QueryResult
        {
            public bool success, definitiveFail;
            public string tradeNo = "", error = "";
        }

        public static readonly AlipaySandboxProvider Provider = new AlipaySandboxProvider();
        public static string Status = "未发起支付";
        public static string LastError = "";
        public static string ConfigPathUsed = "";

        static AlipayConfig cfg;
        static RSAParameters privateKey;
        static bool loaded, hasKey;
        static string Gateway { get { return string.IsNullOrEmpty(cfg.sandbox_gateway) ? "https://openapi-sandbox.dl.alipaydev.com/gateway.do" : cfg.sandbox_gateway; } }

        public static bool IsConfigured { get { EnsureConfig(); return hasKey; } }

        static void EnsureConfig()
        {
            if (loaded) return;
            loaded = true;
            try
            {
                string[] paths =
                {
                    Path.Combine(Application.persistentDataPath, "alipay_sandbox.json"),
                    Path.Combine(Path.GetDirectoryName(Application.dataPath), "alipay_sandbox.json"),
                };
                foreach (var path in paths)
                {
                    if (!File.Exists(path)) continue;
                    var text = File.ReadAllText(path, Encoding.UTF8);
                    cfg = JsonUtility.FromJson<AlipayConfig>(text);
                    if (cfg == null || string.IsNullOrEmpty(cfg.app_id) || string.IsNullOrEmpty(cfg.app_private_key)) continue;
                    if (TryParsePrivateKey(cfg.app_private_key, out privateKey)) { hasKey = true; ConfigPathUsed = path; LastError = ""; break; }
                    LastError = "私钥解析失败（需 RSA2 2048 PKCS8/PKCS1）";
                }
            }
            catch (Exception e) { LastError = e.Message; }
            if (!hasKey) Debug.Log("[AlipaySandbox] 未配置有效 alipay_sandbox.json，支付回退模拟收银台 " + LastError);
            else Debug.Log("[AlipaySandbox] 已加载配置 " + ConfigPathUsed + " app_id=" + cfg.app_id);
        }

        static string EscapeJson(string s)
        {
            if (s == null) return "";
            return s.Replace("\\", "\\\\").Replace("\"", "\\\"");
        }

        // ---------------- RSA2 签名（应用私钥） ----------------
        static string SignRsa2(string content)
        {
            byte[] data = Encoding.UTF8.GetBytes(content);
            using (var rsa = new RSACryptoServiceProvider())
            {
                rsa.PersistKeyInCsp = false;
                rsa.ImportParameters(privateKey);
                byte[] sig = rsa.SignData(data, CryptoConfig.MapNameToOID("SHA256"));
                return Convert.ToBase64String(sig);
            }
        }

        static string BuildUrl(string method, string bizContent, Dictionary<string, string> extra = null)
        {
            if (!IsConfigured) throw new Exception("支付宝沙箱未配置");
            var d = new SortedDictionary<string, string>(StringComparer.Ordinal);
            d["app_id"] = cfg.app_id;
            d["method"] = method;
            d["format"] = "JSON";
            d["charset"] = "utf-8";
            d["sign_type"] = "RSA2";
            d["timestamp"] = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            d["version"] = "1.0";
            d["biz_content"] = bizContent;
            if (extra != null) foreach (var kv in extra) if (!string.IsNullOrEmpty(kv.Value)) d[kv.Key] = kv.Value;
            var sb = new StringBuilder();
            foreach (var kv in d) { if (string.IsNullOrEmpty(kv.Value)) continue; if (sb.Length > 0) sb.Append('&'); sb.Append(kv.Key).Append('=').Append(kv.Value); }
            d["sign"] = SignRsa2(sb.ToString());
            var url = new StringBuilder(Gateway).Append('?');
            bool first = true;
            foreach (var kv in d)
            {
                if (!first) url.Append('&'); first = false;
                url.Append(Uri.EscapeDataString(kv.Key)).Append('=').Append(Uri.EscapeDataString(kv.Value));
            }
            return url.ToString();
        }

        public static string BuildQueryUrl(string orderId)
        {
            try
            {
                if (!IsConfigured) return "";
                string biz = "{\"out_trade_no\":\"" + EscapeJson(orderId) + "\"}";
                return BuildUrl("alipay.trade.query", biz);
            }
            catch (Exception e) { LastError = e.Message; return ""; }
        }

        public static void StartPayment(PayOrder order, Action<PaymentResult> callback)
        {
            try
            {
                if (!IsConfigured) { Status = "支付宝沙箱未配置：" + LastError; if (callback != null) callback(new PaymentResult { success = false, message = Status }); return; }
                string amount = (order.priceFen / 100m).ToString("0.00", CultureInfo.InvariantCulture);
                string biz = "{\"out_trade_no\":\"" + EscapeJson(order.orderId) + "\",\"product_code\":\"FAST_INSTANT_TRADE_PAY\",\"total_amount\":\"" + amount + "\",\"subject\":\"" + EscapeJson("拾荒射手-" + order.productName) + "\"}";
                string payUrl = BuildUrl("alipay.trade.page.pay", biz, new Dictionary<string, string> { { "return_url", "https://example.com/alipay_sandbox_return" } });
                var drv = AlipaySandboxDriver.Ensure();
                drv.Begin(order, callback);
                Application.OpenURL(payUrl);
                Status = "支付宝沙箱：已打开浏览器收银台，请用沙箱买家账号支付 ¥" + amount + "（订单 " + order.orderId + "）";
                CoreLog.Log("AlipaySandbox: 打开沙箱收银台 " + order.orderId + " amount=" + amount);
            }
            catch (Exception e)
            {
                LastError = e.ToString(); Status = "支付宝沙箱发起支付失败：" + e.Message;
                if (callback != null) callback(new PaymentResult { success = false, message = Status });
            }
        }

        public static QueryResult ParseQuery(string text, PayOrder order)
        {
            var qr = new QueryResult();
            try
            {
                AlipayQueryEnvelope env = null;
                try { env = JsonUtility.FromJson<AlipayQueryEnvelope>(text); } catch { }
                var r = env != null ? env.alipay_trade_query_response : null;
                if (r == null)
                {
                    qr.definitiveFail = true; qr.error = "响应缺少 alipay_trade_query_response：" + (text.Length > 160 ? text.Substring(0, 160) : text);
                    return qr;
                }
                if (r.code == "10000")
                {
                    bool paid = r.trade_status == "TRADE_SUCCESS" || r.trade_status == "TRADE_FINISHED";
                    decimal amt;
                    decimal.TryParse(r.total_amount, NumberStyles.Any, CultureInfo.InvariantCulture, out amt);
                    decimal expect = order.priceFen / 100m;
                    if (paid && r.out_trade_no == order.orderId && amt == expect)
                    {
                        qr.success = true; qr.tradeNo = r.trade_no ?? "";
                        return qr;
                    }
                    // 状态不对 / 金额不符 → 不允许当成功；金额不符按失败处理
                    if (paid && amt != expect) { qr.definitiveFail = true; qr.error = "金额不符（应付 " + expect.ToString("0.00", CultureInfo.InvariantCulture) + "，实付 " + r.total_amount + "）"; return qr; }
                    return qr; // 等待付款
                }
                if (r.sub_code == "ACQ.TRADE_NOT_EXIST") return qr; // 用户还没打开收银台，继续等
                qr.definitiveFail = true; qr.error = "code=" + r.code + " " + r.msg + " " + r.sub_code + " " + r.sub_msg;
                return qr;
            }
            catch (Exception e) { qr.definitiveFail = true; qr.error = e.Message; return qr; }
        }

        // ---------------- DER 解析（RSA2 2048 私钥：PKCS#8 / PKCS#1） ----------------
        static byte[] ReadNode(byte[] data, ref int pos, out byte tag)
        {
            tag = data[pos++];
            int len; int b = data[pos++];
            if (b < 128) len = b; else { int n = b & 0x7f; len = 0; for (int i = 0; i < n; i++) len = (len << 8) | data[pos++]; }
            if (len < 0 || pos + len > data.Length) throw new Exception("DER 数据截断");
            var val = new byte[len]; Array.Copy(data, pos, val, 0, len); pos += len;
            return val;
        }

        static byte[] TrimInt(byte[] b)
        {
            int i = 0; while (i < b.Length - 1 && b[i] == 0) i++;
            var o = new byte[b.Length - i]; Array.Copy(b, i, o, 0, o.Length); return o;
        }

        static RSAParameters ParsePkcs1(byte[] seq)
        {
            int p = 0;
            ReadNode(seq, ref p, out byte t0);           // version
            var prm = new RSAParameters();
            prm.Modulus = TrimInt(ReadNode(seq, ref p, out _));
            prm.Exponent = TrimInt(ReadNode(seq, ref p, out _));
            prm.D = TrimInt(ReadNode(seq, ref p, out _));
            prm.P = TrimInt(ReadNode(seq, ref p, out _));
            prm.Q = TrimInt(ReadNode(seq, ref p, out _));
            prm.DP = TrimInt(ReadNode(seq, ref p, out _));
            prm.DQ = TrimInt(ReadNode(seq, ref p, out _));
            prm.InverseQ = TrimInt(ReadNode(seq, ref p, out _));
            return prm;
        }

        static bool TryParsePrivateKey(string keyText, out RSAParameters parms)
        {
            parms = new RSAParameters();
            try
            {
                if (string.IsNullOrEmpty(keyText)) return false;
                var sb = new StringBuilder();
                foreach (var raw in keyText.Split('\n'))
                {
                    var line = raw.Trim();
                    if (line.StartsWith("-----") || line.Length == 0) continue;
                    sb.Append(line);
                }
                byte[] der = Convert.FromBase64String(sb.ToString());
                int p = 0;
                var outer = ReadNode(der, ref p, out byte tag);
                if (tag != 0x30) return false;
                // 先读 version INTEGER（PKCS#1 与 PKCS#8 都以 version 开头），再看第二个节点：
                //   PKCS#1 RSAPrivateKey: version, modulus INTEGER, ...
                //   PKCS#8 PrivateKeyInfo: version, AlgorithmIdentifier SEQUENCE, privateKey OCTET STRING
                int q = 0;
                ReadNode(outer, ref q, out byte t0);        // version
                ReadNode(outer, ref q, out byte t1);        // PKCS#1: modulus INTEGER | PKCS#8: AlgorithmIdentifier SEQUENCE
                if (t1 == 0x02) { parms = ParsePkcs1(outer); return parms.Modulus != null && parms.D != null; }
                if (t1 == 0x30)
                {
                    var oct = ReadNode(outer, ref q, out byte t2);
                    if (t2 != 0x04) return false;
                    int r = 0;
                    var inner = ReadNode(oct, ref r, out byte t3);
                    if (t3 != 0x30) return false;
                    parms = ParsePkcs1(inner); return parms.Modulus != null && parms.D != null;
                }
                return false;
            }
            catch { return false; }
        }
    }
}
