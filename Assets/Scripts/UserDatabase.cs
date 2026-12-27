// 本地账号数据库 + 每账号存档：
//   · 注册 / 登录 / 游客进入 / 退出登录
//   · 数据存 Application.persistentDataPath/users.json（JSON 文本数据库，UTF-8）
//   · 密码只存「随机盐 + SHA-256」哈希，不存明文
//   · 管理员账号：用户名 user，默认密码 123456（首次运行自动创建；金币无限、角色/关卡全解锁）
//   · 普通用户：注册即全新存档（金币 0、只解锁第 1 关、只有角色「岚」）
using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace Scavenger
{
    [Serializable]
    public class UserAccount
    {
        public string username;
        public string salt;
        public string passwordHash;
        public bool isAdmin;
        public bool isGuest;
        public int totalCoins;
        public int unlockedLevel = 1;
        public int charUpLevel;
        public int arrowLevel;
        public bool charAllUnlocked;
        public int charUnlockMask;   // 逐个解锁角色的位掩码：1=梅 2=砚 4=影
        public bool startPotion;
        public long createdAt;
    }

    [Serializable]
    class UserDatabaseFile
    {
        public int version = 1;
        public List<UserAccount> users = new List<UserAccount>();
    }

    public static class UserDatabase
    {
        public const string AdminName = "user";
        public const string AdminPassword = "123456";
        public const int AdminCoins = 999999;   // 管理员「无限金币」显示值
        const string FileName = "users.json";

        public static UserAccount Current { get; private set; }
        public static bool IsAdmin { get { return Current != null && Current.isAdmin; } }
        public static bool IsGuest { get { return Current != null && Current.isGuest; } }

        static UserDatabaseFile db;
        static bool loaded;

        public static string FilePath { get { return Path.Combine(Application.persistentDataPath, FileName); } }

        static void EnsureLoaded()
        {
            if (loaded) return;
            loaded = true;
            try
            {
                if (File.Exists(FilePath))
                {
                    string json = File.ReadAllText(FilePath, Encoding.UTF8);
                    db = JsonUtility.FromJson<UserDatabaseFile>(json);
                }
            }
            catch (Exception e) { Debug.LogWarning("[UserDB] 读取账号数据库失败: " + e.Message); }
            if (db == null) db = new UserDatabaseFile();
            if (db.users == null) db.users = new List<UserAccount>();
            db.users.RemoveAll(u => u == null || string.IsNullOrEmpty(u.username));
            EnsureAdmin();
        }

        static void EnsureAdmin()
        {
            if (db.users.Exists(u => u.username == AdminName)) return;
            var a = NewAccount(AdminName, AdminPassword);
            a.isAdmin = true;
            a.unlockedLevel = 1;
            db.users.Add(a);
            SaveToDisk();
            Debug.Log("[UserDB] 已创建管理员账号 " + AdminName + "（默认密码 " + AdminPassword + "）");
        }

        static UserAccount NewAccount(string username, string password)
        {
            var a = new UserAccount();
            a.username = username;
            byte[] saltBytes = new byte[16];
            using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(saltBytes);
            a.salt = ToHex(saltBytes);
            a.passwordHash = HashPassword(password, a.salt);
            a.createdAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            return a;
        }

        static string HashPassword(string password, string salt)
        {
            using (var sha = SHA256.Create())
            {
                byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(salt + ":" + password));
                return ToHex(bytes);
            }
        }

        static string ToHex(byte[] b)
        {
            var sb = new StringBuilder(b.Length * 2);
            foreach (byte x in b) sb.Append(x.ToString("x2"));
            return sb.ToString();
        }

        // 注册：成功即自动登录。普通账号一律全新存档。
        public static bool Register(string username, string password, out string error)
        {
            error = null;
            EnsureLoaded();
            username = (username ?? "").Trim();
            if (username.Length < 2 || username.Length > 16) { error = "账号需为 2~16 个字符"; return false; }
            if (username.IndexOf(' ') >= 0 || username.IndexOf(':') >= 0) { error = "账号不能包含空格或冒号"; return false; }
            if (password == null || password.Length < 4 || password.Length > 20) { error = "密码需为 4~20 个字符"; return false; }
            if (db.users.Exists(u => u.username == username)) { error = "该账号已存在，请直接登录"; return false; }

            var a = NewAccount(username, password);
            a.isAdmin = false;
            a.totalCoins = 0;
            a.unlockedLevel = 1;
            a.charUpLevel = 0;
            a.arrowLevel = 0;
            a.charAllUnlocked = false;
            a.startPotion = false;
            db.users.Add(a);
            Current = a;
            SaveToDisk();
            return true;
        }

        public static bool Login(string username, string password, out string error)
        {
            error = null;
            EnsureLoaded();
            username = (username ?? "").Trim();
            if (username.Length == 0) { error = "请输入账号"; return false; }
            if (string.IsNullOrEmpty(password)) { error = "请输入密码"; return false; }
            var acc = db.users.Find(u => u.username == username);
            if (acc == null) { error = "账号不存在，请先注册"; return false; }
            if (HashPassword(password, acc.salt) != acc.passwordHash) { error = "密码错误，请重试"; return false; }
            Current = acc;
            return true;
        }

        // 游客：不写入数据库的临时存档（每次进入都是全新开局）
        public static void LoginGuest()
        {
            EnsureLoaded();
            Current = new UserAccount { username = "游客", isGuest = true, unlockedLevel = 1 };
        }

        public static void Logout()
        {
            Current = null;
        }

        // ===== 跨电脑账号云同步（PlayFab UserData 私有键 scavAccountV1）=====
        // 导出当前普通账号（含随机盐 + SHA256 哈希，不含明文密码）
        public static string ExportCloudAccountJson()
        {
            if (Current == null || Current.isGuest) return "";
            return JsonUtility.ToJson(Current, false);
        }

        // 本机找不到账号时：验证云端账号的密码哈希后导入本机 users.json
        public static bool ImportCloudAccount(string json, string username, string password, out string error)
        {
            error = null;
            EnsureLoaded();
            username = (username ?? "").Trim();
            if (string.IsNullOrEmpty(json)) { error = "云端没有该账号的存档"; return false; }
            UserAccount acc = null;
            try { acc = JsonUtility.FromJson<UserAccount>(json); } catch { acc = null; }
            if (acc == null || string.IsNullOrEmpty(acc.username)) { error = "云端账号存档损坏"; return false; }
            if (acc.username != username) { error = "云端账号与输入账号不一致"; return false; }
            if (acc.isGuest) { error = "云端存档不能是游客账号"; return false; }
            if (HashPassword(password, acc.salt) != acc.passwordHash) { error = "账号或密码错误（云端账号密码不匹配）"; return false; }
            var local = db.users.Find(u => u.username == username);
            if (local != null)
            {
                // 云账号密码已校验通过：用云端完整账号覆盖本机旧账号（进度/金币/解锁以云端为准），再写回本地
                int idx = db.users.IndexOf(local);
                db.users[idx] = acc;
            }
            else db.users.Add(acc);
            SaveToDisk();
            Current = acc;
            return true;
        }

        // 保存当前账号存档（游客不落盘；未登录直接忽略）
        public static void Save()
        {
            if (Current == null || Current.isGuest) return;
            SaveToDisk();
            PlayFabAccountService.BackupCurrent();   // 进度变动后账号云备份（服务内部有节流/失败不影响本地）
        }

        static void SaveToDisk()
        {
            if (db == null) return;
            // 数据模块：统一走 SaveSystem 原子写入（.tmp → 替换），写入失败也不会破坏原存档
            SaveSystem.AtomicWrite(FilePath, JsonUtility.ToJson(db, true));
        }

        // 从磁盘重新加载账号库（还原备份 / 外部改动后调用），保持当前登录用户名
        public static void ReloadFromDisk()
        {
            string name = Current != null ? Current.username : null;
            bool wasGuest = Current != null && Current.isGuest;
            loaded = false;
            db = null;
            EnsureLoaded();
            if (!string.IsNullOrEmpty(name) && !wasGuest)
            {
                var again = db.users.Find(u => u.username == name);
                Current = again;   // 若还原后的存档里没有该账号，则回到未登录状态，避免继续写已不存在的账号对象
            }
        }

        // 清空当前账号的局外进度（保留账号、密码、昵称，其它账号不受影响）
        public static bool ResetCurrentProgress(out string message)
        {
            EnsureLoaded();
            var c = Current;
            if (c == null || string.IsNullOrEmpty(c.username)) { message = "未登录账号，无法清空进度"; return false; }
            if (c.isGuest) { message = "游客模式不写入磁盘，无需清空"; return false; }
            if (c.isAdmin) { message = "管理员账号全解锁（金币无限），无进度可清空"; return false; }
            c.totalCoins = 0;
            c.unlockedLevel = 1;
            c.charUpLevel = 0;
            c.arrowLevel = 0;
            c.charAllUnlocked = false;
            c.charUnlockMask = 0;
            c.startPotion = false;
            SaveToDisk();
            message = "已清空「" + c.username + "」的局外进度（金币/关卡/角色/强化/开局药水），账号保留";
            return true;
        }

        public static int UserCount
        {
            get { EnsureLoaded(); return db.users.Count; }
        }
    }

    // 原来 PlayerPrefs 的存档读写统一改走这里 → 按当前登录账号隔离。
    // 管理员：金币无限、角色/关卡全部解锁。
    public static class UserPrefs
    {
        static UserAccount C { get { return UserDatabase.Current; } }

        public static int GetInt(string key, int def = 0)
        {
            var c = C;
            if (c == null) return def;
            switch (key)
            {
                case "TotalCoins": return c.isAdmin ? UserDatabase.AdminCoins : c.totalCoins;
                case "UnlockedLevel": return c.isAdmin ? GameConfig.LevelCount : Mathf.Max(1, c.unlockedLevel);
                case "CharAllUnlocked": return (c.isAdmin || c.charAllUnlocked) ? 1 : 0;
                case "CharUnlockMask": return c.isAdmin ? 7 : c.charUnlockMask;
                case "CharUpLevel": return c.charUpLevel;
                case "ArrowLevel": return c.arrowLevel;
                case "StartPotion": return c.startPotion ? 1 : 0;
                default: return def;
            }
        }

        public static void SetInt(string key, int v)
        {
            var c = C;
            if (c == null) return;
            switch (key)
            {
                case "TotalCoins":
                    if (c.isAdmin) return;                 // 管理员金币无限：不做任何扣减
                    c.totalCoins = Mathf.Max(0, v);
                    break;
                case "UnlockedLevel":
                    if (c.isAdmin) return;                 // 管理员全解锁
                    c.unlockedLevel = Mathf.Clamp(v, 1, GameConfig.LevelCount);
                    break;
                case "CharAllUnlocked": c.charAllUnlocked = v != 0; break;
                case "CharUnlockMask": if (c.isAdmin) return; c.charUnlockMask = v & 7; break;
                case "CharUpLevel": c.charUpLevel = Mathf.Clamp(v, 0, 5); break;
                case "ArrowLevel": c.arrowLevel = Mathf.Clamp(v, 0, 5); break;
                case "StartPotion": c.startPotion = v != 0; break;
                default: return;
            }
            Save();
        }

        public static void Save() { UserDatabase.Save(); }
    }
}
