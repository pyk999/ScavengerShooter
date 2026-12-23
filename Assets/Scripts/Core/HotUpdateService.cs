// 热更模块（内容热更，非代码热更）
//   · 启动时异步检查 GitHub Release 的 version.json（UniTask + UnityWebRequest）
//   · 版本较新则下载 hot_<version>.zip → SHA256 校验 → 解压到 persistentDataPath/hot/ → 记录 HotVersion
//   · 加载器优先读取热更目录中的外置 PNG（当前支持主菜单/登录背景 Sprites/v4/*、Sprites/login/*），无覆盖则回退 Resources
//   · 任何网络/校验/解压失败都只记录状态，不影响正常游玩
using System;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

namespace Scavenger
{
    [Serializable]
    public class HotManifest
    {
        public string version;
        public string url;
        public string sha256;
        public string notes;
        public long size;
    }

    public class HotUpdatePanelUpdater : MonoBehaviour
    {
        public Text text;
        void Update()
        {
            if (text == null) return;
            string r = HotUpdateService.Report();
            if (text.text != r) text.text = r;
        }
    }

    public static class HotUpdateService
    {
        // GitHub Release “latest” 固定下载地址：以后发新 Release（附 version.json + hot_x.y.z.zip）即可被旧版客户端发现
        public const string ManifestUrl = "https://github.com/pyk999/ScavengerShooter/releases/latest/download/version.json";
        public const string BaseVersion = "1.0.0";

        public static string Root { get { return Path.Combine(Application.persistentDataPath, "hot"); } }
        public static string DataVersion { get { return PlayerPrefs.GetString("HotVersion", BaseVersion); } }
        public static string LatestVersion = "—";
        public static string Notes = "";
        public static string Status = "尚未检查（启动时会自动检查一次）";
        public static string LastError = "";
        public static string Log = "";
        public static bool Busy { get; private set; }
        public static HotManifest Manifest { get; private set; }

        static bool autoStarted;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoBoot()
        {
            if (autoStarted) return;
            autoStarted = true;
            FireCheck(false);
        }

        // 供 UI 按钮 / 启动自动检查调用（async void 仅用于 fire-and-forget，内部异常已在 CheckAsync 中捕获）
        public static async void FireCheck(bool force)
        {
            try { await CheckAsync(force); } catch (Exception e) { Debug.LogWarning("[HotUpdate] FireCheck: " + e.Message); }
        }

        static void Say(string status, string log = null)
        {
            Status = status;
            if (!string.IsNullOrEmpty(log))
            {
                Log = "[" + DateTime.Now.ToString("HH:mm:ss") + "] " + log;
                CoreLog.Log("HotUpdate: " + log);
            }
            Debug.Log("[HotUpdate] " + Status + (string.IsNullOrEmpty(log) ? "" : " | " + log));
        }

        // 启动自动检查（force=false 时仅打印状态） / 面板“检查更新”强制检查
        public static async UniTask<bool> CheckAsync(bool force = true)
        {
            if (Busy) return false;
            Busy = true;
            LastError = "";
            Say("正在检查更新…", "GET " + ManifestUrl);
            try
            {
                using (var req = UnityWebRequest.Get(ManifestUrl))
                {
                    req.timeout = force ? 20 : 12;
                    await req.SendWebRequest();
                    if (req.result != UnityWebRequest.Result.Success)
                    {
                        LastError = req.error ?? "网络不可用";
                        Say("检查失败（离线或网络受限，不影响单机/联机）", "检查失败：" + LastError);
                        return false;
                    }
                    var m = JsonUtility.FromJson<HotManifest>(req.downloadHandler.text);
                    if (m == null || string.IsNullOrEmpty(m.version))
                    {
                        Say("版本清单格式错误");
                        return false;
                    }
                    Manifest = m;
                    LatestVersion = m.version;
                    Notes = m.notes ?? "";
                    if (!IsNewer(m.version, DataVersion))
                    {
                        Say("已是最新内容 v" + DataVersion, "无需更新（最新=" + m.version + "）");
                        return true;
                    }
                    if (string.IsNullOrEmpty(m.url))
                    {
                        Say("清单缺少更新包 url");
                        return false;
                    }
                    return await DownloadAndApplyAsync(m);
                }
            }
            catch (Exception e)
            {
                LastError = e.ToString();
                Debug.LogException(e);
                Say("热更异常：" + e.Message, "异常：" + e.ToString());
                return false;
            }
            finally { Busy = false; }
        }

        static bool IsNewer(string remote, string local)
        {
            Version r, l;
            if (Version.TryParse(remote, out r) && Version.TryParse(local, out l)) return r > l;
            return !string.Equals(remote, local, StringComparison.OrdinalIgnoreCase);
        }

        static async UniTask<bool> DownloadAndApplyAsync(HotManifest m)
        {
            string zipDir = Path.Combine(Root, "packages");
            Directory.CreateDirectory(zipDir);
            string zipPath = Path.Combine(zipDir, "hot_" + m.version + ".zip");
            bool needDownload = true;
            if (File.Exists(zipPath) && string.Equals(Sha256File(zipPath), (m.sha256 ?? "").ToLowerInvariant(), StringComparison.OrdinalIgnoreCase)) needDownload = false;

            if (needDownload)
            {
                Say("正在下载 v" + m.version + " 热更包…", "下载 " + m.url);
                using (var req = UnityWebRequest.Get(m.url))
                {
                    req.timeout = 240;
                    var op = req.SendWebRequest();
                    Status = "正在下载 v" + m.version + " 热更包…";
                    // 直接 await AsyncOperation：批量无窗口模式下 UniTask.Yield() 的 PlayerLoop 注入可能未初始化，故不使用轮询
                    await op;
                    if (req.result != UnityWebRequest.Result.Success)
                    {
                        LastError = req.error ?? "下载失败";
                        Say("热更包下载失败：" + LastError, "下载失败：" + LastError);
                        return false;
                    }
                    var bytes = req.downloadHandler.data;
                    Debug.Log("[HotUpdate] 下载完成 result=" + req.result + " responseCode=" + req.responseCode + " bytes=" + (bytes == null ? -1 : bytes.Length));
                    if (bytes == null || bytes.Length < 32) { Say("热更包为空，已拒绝应用", "bytes=" + (bytes == null ? -1 : bytes.Length) + " code=" + req.responseCode); return false; }
                    File.WriteAllBytes(zipPath, bytes);
                    Say("下载完成，正在校验 SHA256…", "已写入 " + zipPath + " (" + bytes.Length + " bytes)");
                }
            }
            else Say("发现已下载且校验通过的 v" + m.version + " 热更包，跳过下载");

            string hash = Sha256File(zipPath);
            if (!string.Equals(hash, (m.sha256 ?? "").ToLowerInvariant(), StringComparison.OrdinalIgnoreCase))
            {
                LastError = "期望 " + m.sha256 + " 实际 " + hash;
                Say("SHA256 校验失败，已拒绝应用该热更包", "校验失败：" + LastError);
                return false;
            }
            Say("SHA256 校验通过，正在解压…", "SHA256=" + hash + "，解压 → " + Root);
            try
            {
                string stage = Path.Combine(Root, "_stage");
                if (Directory.Exists(stage)) Directory.Delete(stage, true);
                Directory.CreateDirectory(stage);
                int count = 0;
                using (var z = ZipFile.OpenRead(zipPath))
                {
                    foreach (var e in z.Entries)
                    {
                        if (string.IsNullOrEmpty(e.Name)) continue;                 // 目录项
                        string rel = e.FullName.Replace('\\', '/');
                        if (rel.Contains("..") || Path.IsPathRooted(rel)) continue; // 防目录穿越
                        string dst = Path.GetFullPath(Path.Combine(stage, rel));
                        if (!dst.StartsWith(Path.GetFullPath(stage), StringComparison.OrdinalIgnoreCase)) continue;
                        Directory.CreateDirectory(Path.GetDirectoryName(dst));
                        e.ExtractToFile(dst, true);
                        count++;
                    }
                }
                // 校验全部通过后才覆盖正式热更目录
                foreach (var f in Directory.GetFiles(stage, "*", SearchOption.AllDirectories))
                {
                    string rel = f.Substring(stage.Length).TrimStart('\\', '/');
                    string dst = Path.Combine(Root, rel);
                    Directory.CreateDirectory(Path.GetDirectoryName(dst));
                    File.Copy(f, dst, true);
                }
                try { Directory.Delete(stage, true); } catch { }
                PlayerPrefs.SetString("HotVersion", m.version);
                PlayerPrefs.SetString("HotAppliedAt", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                PlayerPrefs.Save();
                File.WriteAllText(Path.Combine(Root, "applied.json"), JsonUtility.ToJson(m, true), new UTF8Encoding(false));
                Say("热更成功：内容 v" + m.version + " 已应用（重启或重进界面后生效）", "应用成功 v" + m.version + "，解压 " + count + " 个文件");
                return true;
            }
            catch (Exception e)
            {
                LastError = e.Message;
                Say("解压/应用失败：" + e.Message, "应用失败：" + e.Message);
                return false;
            }
        }

        static string Sha256File(string path)
        {
            try
            {
                using (var sha = SHA256.Create())
                using (var fs = File.OpenRead(path))
                {
                    var h = sha.ComputeHash(fs);
                    var sb = new StringBuilder(h.Length * 2);
                    foreach (var b in h) sb.Append(b.ToString("x2"));
                    return sb.ToString();
                }
            }
            catch { return ""; }
        }

        // 外置热更贴图读取：persistentDataPath/hot/<资源相对路径>.png；不存在返回 null → 调用方回退 Resources.Load
        public static Texture2D TryLoadTexture(string resourcePath)
        {
            try
            {
                string p = Path.Combine(Root, resourcePath.Replace('/', Path.DirectorySeparatorChar) + ".png");
                if (!File.Exists(p)) return null;
                var bytes = File.ReadAllBytes(p);
                var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (tex.LoadImage(bytes, false))
                {
                    tex.name = Path.GetFileName(resourcePath) + "@hot";
                    return tex;
                }
            }
            catch (Exception e) { Debug.LogWarning("[HotUpdate] 外置贴图读取失败 " + resourcePath + ": " + e.Message); }
            return null;
        }

        public static string Report()
        {
            var sb = new StringBuilder();
            sb.AppendLine("当前内容版本：v" + DataVersion + "    最新清单版本：v" + LatestVersion + "    基础版本：v" + BaseVersion);
            sb.AppendLine("状态：" + Status);
            if (!string.IsNullOrEmpty(Notes)) sb.AppendLine("更新说明：" + Notes);
            if (!string.IsNullOrEmpty(LastError)) sb.AppendLine("最近错误：" + LastError);
            sb.AppendLine("更新源（version.json）：" + ManifestUrl);
            sb.AppendLine("热更目录：persistentDataPath/hot/    已下载包：packages/hot_<version>.zip");
            sb.AppendLine("流程：GET version.json → 版本对比 → 下载 zip → SHA256 校验 → 安全解压（防目录穿越）→ 写 HotVersion → 外置贴图覆盖");
            sb.AppendLine("支持的外置覆盖：Sprites/v4/*.png（菜单/选角/设置/结算背景）、Sprites/login/*.png（登录背景），找不到文件自动回退 Resources");
            sb.AppendLine("提示：代码仍在 Assembly-CSharp.dll 中，属“资源/配置热更”；若需代码热更需引入 HybridCLR 或走整包更新");
            sb.AppendLine();
            sb.AppendLine("当前热更目录文件：");
            try
            {
                if (Directory.Exists(Root))
                {
                    int n = 0; long bytes = 0;
                    foreach (var f in Directory.GetFiles(Root, "*", SearchOption.AllDirectories)) { n++; bytes += new FileInfo(f).Length; }
                    sb.AppendLine("  hot/ 共 " + n + " 个文件，" + (bytes / 1024f).ToString("0.0") + " KB");
                    string bg = Path.Combine(Root, "Sprites", "v4", "bg_full_menu_wide.png");
                    if (File.Exists(bg)) sb.AppendLine("  已覆盖菜单背景：Sprites/v4/bg_full_menu_wide.png（" + (new FileInfo(bg).Length / 1024f).ToString("0.0") + " KB）");
                    string aj = Path.Combine(Root, "applied.json");
                    if (File.Exists(aj)) sb.AppendLine("  applied.json：" + File.ReadAllText(aj, Encoding.UTF8).Replace("\n", " ").Replace("\r", " "));
                }
                else sb.AppendLine("  （尚无热更内容，使用内置 Resources 资源）");
            }
            catch { }
            sb.AppendLine();
            sb.AppendLine("最近日志：" + (string.IsNullOrEmpty(Log) ? "—" : Log));
            return sb.ToString().TrimEnd();
        }
    }
}
