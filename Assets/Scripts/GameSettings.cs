// 全局设置（音乐音量 / 音效音量 / 静音 / 画质档位 / 语言）：存在 PlayerPrefs，设备级，不分账号。
using UnityEngine;

namespace Scavenger
{
    public static class GameSettings
    {
        public const float DefaultMusic = 0.5f;
        public const float DefaultSfx = 0.6f;

        public static float MusicVolume { get { return PlayerPrefs.GetFloat("SetMusicVol", DefaultMusic); } }
        public static float SfxVolume { get { return PlayerPrefs.GetFloat("SetSfxVol", DefaultSfx); } }
        public static bool Muted { get { return PlayerPrefs.GetInt("SetMuted", 0) == 1; } }
        public static int Language { get { return PlayerPrefs.GetInt("SetLang", 0); } }
        // 画质：0..5 对应工程里的 6 个 QualitySettings 档位（Very Low .. Ultra）
        public static int Quality { get { return PlayerPrefs.GetInt("SetQuality", QualitySettings.GetQualityLevel()); } }
        // 画质三档：低=0（SetQuality 1）、中=1（SetQuality 3）、高=2（SetQuality 5）
        public static int QualityTier { get { int q = Quality; return q >= 5 ? 2 : (q >= 3 ? 1 : 0); } }

        public static void SaveMusic(float v) { PlayerPrefs.SetFloat("SetMusicVol", Mathf.Clamp01(v)); PlayerPrefs.Save(); Apply(); }
        public static void SaveSfx(float v) { PlayerPrefs.SetFloat("SetSfxVol", Mathf.Clamp01(v)); PlayerPrefs.Save(); Apply(); }
        public static void ToggleMute() { PlayerPrefs.SetInt("SetMuted", Muted ? 0 : 1); PlayerPrefs.Save(); Apply(); }

        public static void SaveQuality(int level)
        {
            PlayerPrefs.SetInt("SetQuality", Mathf.Clamp(level, 0, 5));
            PlayerPrefs.Save();
            ApplyQuality();
        }

        public static void ApplyQuality()
        {
            int q = Mathf.Clamp(Quality, 0, 5);
            if (QualitySettings.GetQualityLevel() != q) QualitySettings.SetQualityLevel(q, true);
            int tier = QualityTier;
            // 真正可见的画质差异：
            //  高：环境光尘 42 颗 + 箭矢拖尾/残影 100%；中：16 颗 + 60%；低：无环境光尘 + 25% 拖尾
            FxManager.Density = tier == 2 ? 1f : (tier == 1 ? 0.6f : 0.25f);
            QualitySettings.antiAliasing = tier == 2 ? 4 : (tier == 1 ? 2 : 0);
            QualityAmbient.ForceRefresh();
        }

        // ===== 分辨率选项：0 = 全屏（原生）；1..6 = 窗口模式，直接改整个窗口的客户区大小 =====
        public static readonly int[,] Resolutions = new int[,]
        {
            { 0, 0 }, { 1920, 1080 }, { 1600, 900 }, { 1366, 768 }, { 1280, 720 }, { 1024, 768 }, { 960, 540 }
        };
        public static int ResolutionCount { get { return Resolutions.GetLength(0); } }
        public const int DefaultWindowResIndex = 2;   // 默认 1600×900 窗口模式（不是全屏）
        public static int ResolutionIndex { get { return Mathf.Clamp(PlayerPrefs.GetInt("SetRes", DefaultWindowResIndex), 0, ResolutionCount - 1); } }
        public static string ResolutionLabel(int idx)
        {
            idx = Mathf.Clamp(idx, 0, ResolutionCount - 1);
            if (idx == 0) return "全屏";
            return Resolutions[idx, 0] + "×" + Resolutions[idx, 1];
        }
        public static void SaveResolution(int idx)
        {
            PlayerPrefs.SetInt("SetRes", Mathf.Clamp(idx, 0, ResolutionCount - 1));
            PlayerPrefs.Save();
            ApplyResolution();
        }
        public static void ApplyResolution()
        {
            if (Application.isEditor) return;
            // 旧版默认 SetRes=0（全屏）；升级后首次启动自动切回 1600×900 窗口模式一次，之后仍允许玩家手动选全屏
            if (PlayerPrefs.GetInt("SetResWindowDefaultV1", 0) == 0)
            {
                if (PlayerPrefs.GetInt("SetRes", DefaultWindowResIndex) == 0) PlayerPrefs.SetInt("SetRes", DefaultWindowResIndex);
                PlayerPrefs.SetInt("SetResWindowDefaultV1", 1);
                PlayerPrefs.Save();
            }
            int idx = ResolutionIndex;
            if (idx == 0)
            {
                int sw = Display.main.systemWidth, sh = Display.main.systemHeight;
                if (sw <= 0 || sh <= 0) { sw = 1920; sh = 1080; }
                if (Screen.fullScreenMode != FullScreenMode.FullScreenWindow || Screen.width != sw || Screen.height != sh)
                    Screen.SetResolution(sw, sh, FullScreenMode.FullScreenWindow);
                return;
            }
            int w = Resolutions[idx, 0], h = Resolutions[idx, 1];
            if (Screen.fullScreenMode != FullScreenMode.Windowed || Screen.width != w || Screen.height != h)
            {
                Screen.SetResolution(w, h, FullScreenMode.Windowed);
                try { Screen.MoveMainWindowTo(Screen.mainWindowDisplayInfo, new Vector2Int(Mathf.Max(0, (Display.main.systemWidth - w) / 2), Mathf.Max(0, (Display.main.systemHeight - h) / 2))); } catch { }
            }
        }

        public static void SaveLanguage(int lang)
        {
            PlayerPrefs.SetInt("SetLang", lang == 1 ? 1 : 0);
            PlayerPrefs.Save();
        }

        // 把设置应用到实际音频：静音走 AudioListener.volume；音乐 / 音效分别控制各自的 AudioSource.volume
        public static void Apply()
        {
            AudioListener.volume = Muted ? 0f : 1f;
            if (Game.Instance != null)
            {
                if (MusicManager.Instance != null) MusicManager.Instance.ApplyVolume();
                else if (Game.Instance.bgmSource != null) Game.Instance.bgmSource.volume = MusicVolume;
                if (Game.Instance.sfx != null && Game.Instance.sfx.src != null) Game.Instance.sfx.src.volume = SfxVolume;
            }
        }
    }
}
