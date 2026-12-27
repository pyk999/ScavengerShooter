// 跨电脑账号云同步（PlayFab Client API）
//   · 普通账号注册/登录后：把 UserAccount（含随机盐+SHA256密码哈希，不含明文）备份到 PlayFab UserData 的私有键 scavAccountV1
//   · 本机登录时若“账号不存在”：用 用户名哈希 → CustomId 登录 PlayFab，读回云端账号，验证密码哈希，导入本机 users.json 后登录
//   · 与支付/订单使用同一个 PlayFab 云玩家（CustomId = "scav_" + sha1(username.ToLower())[:20]）
using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

namespace Scavenger
{
    public static class PlayFabAccountService
    {
        const string ApiBase = "https://111A80.playfabapi.com/Client/";
        public static string Status = "尚未同步";
        static bool busy, pending;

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
                    default: if (c < 32) sb.Append(' '); else sb.Append(c); break;
                }
            }
            sb.Append("\""); return sb.ToString();
        }

        static string AccountKey(string username)
        {
            string lower = (username ?? "").Trim().ToLowerInvariant();
            using (var sha = SHA1.Create())
            {
                var h = sha.ComputeHash(Encoding.UTF8.GetBytes(lower));
                var sb = new StringBuilder();
                foreach (var b in h) sb.Append(b.ToString("x2"));
                return "scav_" + sb.ToString().Substring(0, 20);
            }
        }

        static async UniTask<string> Post(string method, string json, string auth)
        {
            using (var req = new UnityWebRequest(ApiBase + method, "POST"))
            {
                req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json));
                req.downloadHandler = new DownloadHandlerBuffer();
                req.SetRequestHeader("Content-Type", "application/json");
                if (!string.IsNullOrEmpty(auth)) req.SetRequestHeader("X-Authorization", auth);
                req.timeout = 20;
                await req.SendWebRequest();
                if (req.result != UnityWebRequest.Result.Success && string.IsNullOrEmpty(req.downloadHandler.text))
                    return "{\"code\":0,\"errorMessage\":" + Quote(req.error ?? "网络错误") + "}";
                return req.downloadHandler.text ?? "";
            }
        }

        static Dictionary<string, object> GetDict(Dictionary<string, object> d, string k)
        {
            object v;
            if (d == null || !d.TryGetValue(k, out v)) return null;
            return v as Dictionary<string, object>;
        }

        static string GetUserDataValue(string response, string key)
        {
            var root = MiniJson.Parse(response) as Dictionary<string, object>;
            var data = GetDict(root, "data");
            var all = GetDict(data, "Data");
            var rec = GetDict(all, key);
            if (rec == null) return null;
            object v;
            return rec.TryGetValue("Value", out v) ? v as string : null;
        }

        // 登录/注册后自动调用（有延迟节流）；进度保存时 UserDatabase.Save() 也会调用
        public static async void BackupCurrent()
        {
            if (Application.isBatchMode) return;
            var c = UserDatabase.Current;
            if (c == null || c.isGuest) return;
            if (busy) { pending = true; return; }
            busy = true;
            try
            {
                do
                {
                    pending = false;
                    c = UserDatabase.Current;
                    if (c == null || c.isGuest) break;
                    string accountJson = UserDatabase.ExportCloudAccountJson();
                    if (string.IsNullOrEmpty(accountJson)) break;
                    string key = AccountKey(c.username);
                    string loginBody = "{\"TitleId\":\"111A80\",\"CustomId\":" + Quote(key) + ",\"CreateAccount\":true}";
                    var lr = JsonUtility.FromJson<PfLoginResponse>(await Post("LoginWithCustomID", loginBody, null));
                    if (lr == null || lr.code != 200 || lr.data == null || string.IsNullOrEmpty(lr.data.SessionTicket))
                    {
                        Status = "账号云备份失败（未登录 PlayFab：" + (lr != null ? lr.errorMessage : "?") + "）";
                        break;
                    }
                    string ticket = lr.data.SessionTicket;
                    string body = "{\"Data\":{\"scavAccountV1\":" + Quote(accountJson) + "},\"Permission\":\"Private\"}";   // Client API: Data 的 value 是字符串，Permission 在顶层
                    var ur = JsonUtility.FromJson<PfUpdateResponse>(await Post("UpdateUserData", body, ticket));
                    if (ur != null && ur.code == 200)
                    {
                        Status = "账号云备份成功 " + DateTime.Now.ToString("HH:mm:ss") + "（" + c.username + "）";
                        CoreLog.Log("Account cloud backup: " + c.username);
                    }
                    else
                    {
                        Status = "账号云备份失败：" + (ur != null ? ur.errorMessage : "?");
                        Debug.LogWarning("[PlayFabAccount] " + Status);
                    }
                    await UniTask.Delay(900, ignoreTimeScale: true);   // 节流：合并短时间内的多次保存
                } while (pending);
            }
            catch (Exception e) { pending = false; Status = "账号云备份异常：" + e.Message; Debug.LogWarning("[PlayFabAccount] " + e.Message); }
            finally { busy = false; }
        }

        // 本机找不到账号时的云端登录：读回账号存档、验证密码、导入本机
        public static async void TryCloudLogin(string username, string password, Action<bool, string> done)
        {
            username = (username ?? "").Trim();
            if (done == null) return;
            try
            {
                if (username.Length < 2 || string.IsNullOrEmpty(password)) { done(false, "账号不存在，请先注册"); return; }
                string key = AccountKey(username);
                string loginBody = "{\"TitleId\":\"111A80\",\"CustomId\":" + Quote(key) + ",\"CreateAccount\":false}";
                var lr = JsonUtility.FromJson<PfLoginResponse>(await Post("LoginWithCustomID", loginBody, null));
                if (lr == null || lr.code != 200 || lr.data == null || string.IsNullOrEmpty(lr.data.SessionTicket))
                {
                    done(false, "本机没有这个账号，云端也没有查到（请确认原电脑已联网登录/注册过该账号）");
                    return;
                }
                string ticket = lr.data.SessionTicket;
                string response = await Post("GetUserData", "{\"Keys\":[\"scavAccountV1\"]}", ticket);
                string accountJson = GetUserDataValue(response, "scavAccountV1");
                if (string.IsNullOrEmpty(accountJson))
                {
                    done(false, "云端没有该账号的存档（请确认原电脑注册后联网同步过）");
                    return;
                }
                string err;
                if (UserDatabase.ImportCloudAccount(accountJson, username, password, out err))
                {
                    Status = "已从云端登录：" + username + " " + DateTime.Now.ToString("HH:mm:ss");
                    done(true, null);
                }
                else done(false, err);
            }
            catch (Exception e) { done(false, "云端登录异常：" + e.Message); }
        }
    }
}
