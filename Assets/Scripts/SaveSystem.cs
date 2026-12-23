// 数据模块：统一存档服务
//   · 原子写入：先写 .tmp 临时文件，再替换正式文件（users.json），防止写一半崩溃损坏存档
//   · 手动备份 / 还原：users_backup.json
//   · 存档摘要：账号、金币、关卡解锁、角色解锁、商店强化、设置、文件大小/路径
//   · 清空当前账号进度（保留账号与密码，不影响其它账号）
using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace Scavenger
{
    public static class SaveSystem
    {
        public const int SaveVersion = 2;
        public static string DataDir { get { return Application.persistentDataPath; } }
        public static string UsersPath { get { return Path.Combine(DataDir, "users.json"); } }
        public static string BackupPath { get { return Path.Combine(DataDir, "users_backup.json"); } }
        // UniTask 自动备份（每 60 秒 + 失焦/暂停时触发；独立于手动备份槽，不会覆盖用户手动备份）
        public static string AutoBackupPath { get { return Path.Combine(DataDir, "users_autobackup.json"); } }

        // ---------- 原子写入 ----------
        public static bool AtomicWrite(string path, string content)
        {
            try
            {
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
                string tmp = path + ".tmp";
                File.WriteAllText(tmp, content, new UTF8Encoding(false));
                if (File.Exists(path))
                {
                    string old = path + ".old";
                    try { if (File.Exists(old)) File.Delete(old); File.Move(path, old); File.Move(tmp, path); if (File.Exists(old)) File.Delete(old); }
                    catch { File.Copy(tmp, path, true); File.Delete(tmp); }
                }
                else File.Move(tmp, path);
                return true;
            }
            catch (Exception e) { Debug.LogWarning("[SaveSystem] 原子写入失败: " + e.Message); return false; }
        }

        // ---------- 备份 / 还原 ----------
        public static bool Backup(out string message)
        {
            try
            {
                if (!File.Exists(UsersPath)) { message = "还没有可备份的账号存档（users.json 不存在）"; return false; }
                File.Copy(UsersPath, BackupPath, true);
                message = "已备份存档 → users_backup.json（" + SizeText(BackupPath) + "）";
                return true;
            }
            catch (Exception e) { message = "备份失败：" + e.Message; return false; }
        }

        public static bool RestoreBackup(out string message)
        {
            try
            {
                if (!File.Exists(BackupPath)) { message = "还没有备份文件，请先点『备份存档』"; return false; }
                string json = File.ReadAllText(BackupPath, Encoding.UTF8);
                if (!AtomicWrite(UsersPath, json)) { message = "还原失败：写入存档出错"; return false; }
                UserDatabase.ReloadFromDisk();
                message = "已从备份还原存档（" + SizeText(UsersPath) + "）";
                return true;
            }
            catch (Exception e) { message = "还原失败：" + e.Message; return false; }
        }

        public static bool ResetCurrentProgress(out string message)
        {
            return UserDatabase.ResetCurrentProgress(out message);
        }

        public static string SizeText(string path)
        {
            try
            {
                if (!File.Exists(path)) return "无";
                long n = new FileInfo(path).Length;
                return n >= 1024 ? (n / 1024f).ToString("0.0") + " KB" : n + " B";
            }
            catch { return "?"; }
        }

        // ---------- 存档摘要（设置页存档面板/答辩演示用） ----------
        public static string Summary()
        {
            var sb = new StringBuilder();
            sb.AppendLine("存档版本：v" + SaveVersion + "    存储位置：persistentDataPath");
            var c = UserDatabase.Current;
            if (c == null || string.IsNullOrEmpty(c.username)) sb.AppendLine("当前账号：（未登录）");
            else sb.AppendLine("当前账号：" + c.username + (c.isAdmin ? "（管理员）" : c.isGuest ? "（游客·不落盘）" : "") + "    金币：" + GameConfig.GetTotalCoins());
            if (c != null && !c.isGuest)
            {
                sb.AppendLine("关卡解锁：" + c.unlockedLevel + " / " + GameConfig.LevelCount + "    角色解锁掩码：" + c.charUnlockMask + (c.charAllUnlocked ? "（已全解锁）" : ""));
                sb.AppendLine("商店强化：角色 Lv" + c.charUpLevel + " / 箭矢 Lv" + c.arrowLevel + "    开局药水：" + (c.startPotion ? "已购买" : "未购买"));
            }
            sb.AppendLine("设置：音乐 " + Mathf.RoundToInt(GameSettings.MusicVolume * 100) + "% · 音效 " + Mathf.RoundToInt(GameSettings.SfxVolume * 100) + "% · " + (GameSettings.Muted ? "静音" : "有声") + " · 画质 " + GameSettings.Quality + " · 分辨率 " + GameSettings.ResolutionLabel(GameSettings.ResolutionIndex));
            try
            {
                sb.AppendLine("存档文件：users.json  " + SizeText(UsersPath) + (File.Exists(UsersPath) ? "（" + File.GetLastWriteTime(UsersPath).ToString("MM-dd HH:mm") + "）" : "（未创建）"));
                sb.AppendLine("手动备份：users_backup.json  " + SizeText(BackupPath) + "    自动备份(UniTask)：users_autobackup.json  " + SizeText(AutoBackupPath));
                sb.AppendLine("目录：" + DataDir);
            }
            catch { }
            return sb.ToString().TrimEnd();
        }
    }
}
