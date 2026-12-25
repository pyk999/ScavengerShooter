// 广告功能模块（课程答辩用的本地模拟广告 SDK）
//   · AdService + IAdProvider + MockAdProvider：提供 Banner / Interstitial / RewardedVideo 三种广告位接口
//   · 真实 SDK（Unity Ads / AdMob / LevelPlay）只需实现 IAdProvider 并替换 AdService.Provider 即可
//   · Mock 实现：完整执行“展示→倒计时→回调→发奖励→次数记录”，但没有真实广告网络与收益
using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

namespace Scavenger
{
    public enum AdFormat { Banner, Interstitial, Rewarded }

    public class AdResult
    {
        public AdFormat format;
        public bool completed;     // 激励视频看完 / 插屏完整展示
        public string message;
    }

    public interface IAdProvider
    {
        string Name { get; }
        bool IsReady(AdFormat format);
        void Show(AdFormat format, Action<AdResult> onClosed);
    }

    // 模拟广告供应商：把展示/倒计时交给 UI 层 MockAdPlayer，倒计时/领取/跳过逻辑与真实 SDK 回调一致
    public class MockAdProvider : IAdProvider
    {
        public string Name { get { return "MockAdProvider（本地模拟）"; } }
        public bool IsReady(AdFormat format) { return true; }
        public void Show(AdFormat format, Action<AdResult> onClosed)
        {
            if (GameUI.Instance == null) { if (onClosed != null) onClosed(new AdResult { format = format, completed = false, message = "界面未就绪" }); return; }
            GameUI.Instance.PlayMockAd(format, onClosed);
        }
    }

    public static class AdService
    {
        public const int RewardCoins = 100;
        public const float RewardedSeconds = 15f;
        public const float InterstitialSeconds = 6f;
        public const int DailyRewardLimit = 5;
        public static IAdProvider Provider = new MockAdProvider();

        public static int RewardedCount { get { return PlayerPrefs.GetInt("Ad_RewardedCount", 0); } }
        public static int InterstitialCount { get { return PlayerPrefs.GetInt("Ad_InterstitialCount", 0); } }
        public static int BannerCount { get { return PlayerPrefs.GetInt("Ad_BannerCount", 0); } }
        public static int CoinsGiven { get { return PlayerPrefs.GetInt("Ad_CoinsGiven", 0); } }

        static string Today { get { return DateTime.Now.ToString("yyyyMMdd"); } }
        static void EnsureDaily()
        {
            if (PlayerPrefs.GetString("Ad_DailyDate", "") != Today)
            {
                PlayerPrefs.SetString("Ad_DailyDate", Today);
                PlayerPrefs.SetInt("Ad_DailyCount", 0);
                PlayerPrefs.Save();
            }
        }
        public static int DailyCount { get { EnsureDaily(); return PlayerPrefs.GetInt("Ad_DailyCount", 0); } }
        public static bool CanWatchRewarded(out string reason)
        {
            EnsureDaily();
            if (DailyCount >= DailyRewardLimit) { reason = "今日激励视频次数已用完（" + DailyRewardLimit + "/" + DailyRewardLimit + "），明天再来"; return false; }
            reason = ""; return true;
        }

        public static void RecordBannerImpression()
        {
            PlayerPrefs.SetInt("Ad_BannerCount", BannerCount + 1);
            PlayerPrefs.Save();
        }

        // 广告播放完成（UI 倒计时结束后回调）：统一在这里发奖励并记录
        public static AdResult OnAdClosed(AdResult raw)
        {
            if (raw == null) raw = new AdResult();
            var res = new AdResult { format = raw.format, completed = raw.completed };
            if (raw.format == AdFormat.Rewarded && raw.completed)
            {
                EnsureDaily();
                PlayerPrefs.SetInt("Ad_DailyCount", PlayerPrefs.GetInt("Ad_DailyCount", 0) + 1);
                PlayerPrefs.SetInt("Ad_RewardedCount", RewardedCount + 1);
                PlayerPrefs.SetInt("Ad_CoinsGiven", CoinsGiven + RewardCoins);
                PlayerPrefs.Save();
                var c = UserDatabase.Current;
                if (c != null && !c.isAdmin)
                {
                    UserPrefs.SetInt("TotalCoins", UserPrefs.GetInt("TotalCoins", 0) + RewardCoins);
                    res.message = "激励视频完成：+ " + RewardCoins + " 金币已到账（今日 " + DailyCount + "/" + DailyRewardLimit + "）";
                }
                else res.message = "激励视频完成：奖励 +" + RewardCoins + " 金币已记录（管理员金币无限）";
            }
            else if (raw.format == AdFormat.Interstitial && raw.completed)
            {
                PlayerPrefs.SetInt("Ad_InterstitialCount", InterstitialCount + 1);
                PlayerPrefs.Save();
                res.message = "插屏广告已完整展示（累计 " + InterstitialCount + " 次）";
            }
            else
            {
                res.message = raw.format == AdFormat.Rewarded ? "未看完激励视频，本次不发放奖励" : "已跳过广告，本次不计展示";
            }
            return res;
        }

        public static string Report()
        {
            return "广告供应商：" + Provider.Name +
                "\n广告 SDK 接口：IAdProvider（IsReady / Show） → MockAdProvider；换真实 SDK 只需替换 AdService.Provider" +
                "\n广告位：Banner（模拟横幅） · Interstitial（插屏 " + InterstitialSeconds + " 秒） · RewardedVideo（激励视频 " + RewardedSeconds + " 秒）" +
                "\n统计：激励视频成功 " + RewardedCount + " 次 · 插屏展示 " + InterstitialCount + " 次 · Banner " + BannerCount + " 次 · 累计发放 " + CoinsGiven + " 金币" +
                "\n今日激励视频：" + DailyCount + " / " + DailyRewardLimit + " 次（每天 0 点重置）" +
                "\n规则：激励视频看完 " + RewardedSeconds + " 秒后点「领取奖励」+100 金币；中途跳过不发奖；插屏展示 " + InterstitialSeconds + " 秒自动关闭；" +
                "\nBanner 每次打开广告面板记一次模拟曝光。" +
                "\n说明：本地模拟广告，无真实广告网络与收益；展示、倒计时、回调、奖励发放、次数记录全部真实执行。";
        }
    }

    // 模拟广告播放器（15 秒激励视频倒计时 / 6 秒插屏自动结束）
    public class MockAdPlayer : MonoBehaviour
    {
        public AdFormat format;
        public float duration;
        public Action<AdResult> onClosed;
        public Text countdownText;
        public RectTransform fillBar;
        public float fillBarWidth = 460f;
        public Button claimButton;
        public Text claimLabel;
        // 视频广告：RawImage + RenderTexture + VideoPlayer
        public VideoPlayer videoPlayer;
        public RawImage videoRaw;
        public RenderTexture videoRT;
        float elapsed;
        bool ready, finished;

        void Update()
        {
            if (finished) return;
            elapsed += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, duration));
            if (fillBar != null) fillBar.sizeDelta = new Vector2(fillBarWidth * k, 18f);
            if (!ready)
            {
                float left = Mathf.Max(0f, duration - elapsed);
                if (countdownText != null) countdownText.text = format == AdFormat.Rewarded ? ("广告播放中… 看完可领 +" + AdService.RewardCoins + " 金币（剩余 " + Mathf.CeilToInt(left) + " 秒）") : ("品牌插屏广告展示中… " + Mathf.CeilToInt(left) + " 秒后自动关闭");
                if (left <= 0f)
                {
                    ready = true;
                    if (format != AdFormat.Rewarded) { Finish(true); return; }
                    if (claimButton != null) claimButton.gameObject.SetActive(true);
                    if (claimLabel != null) claimLabel.text = "领取奖励 +" + AdService.RewardCoins;
                    if (countdownText != null) countdownText.text = "广告已看完！点击「领取奖励」发放 +" + AdService.RewardCoins + " 金币";
                }
            }
        }

        public void OnClaim()
        {
            if (!ready || finished) return;
            Finish(true);
        }

        public void OnSkip() { Finish(false); }

        void StopVideo()
        {
            try
            {
                if (videoPlayer != null) { videoPlayer.Stop(); videoPlayer.targetTexture = null; videoPlayer.clip = null; }
                if (videoRaw != null) videoRaw.texture = null;
                if (videoRT != null) { videoRT.Release(); Destroy(videoRT); videoRT = null; }
            }
            catch { }
        }

        void Finish(bool completed)
        {
            if (finished) return;
            finished = true;
            StopVideo();
            var cb = onClosed;
            string msg = format == AdFormat.Rewarded ? (completed ? "奖励已发放" : "已跳过激励视频，不发放奖励") : (completed ? "插屏广告展示完成" : "已跳过插屏广告");
            if (cb != null) cb(new AdResult { format = format, completed = completed, message = msg });
            Destroy(gameObject);
        }
    }

    public class AdPanelUpdater : MonoBehaviour
    {
        public Text text;
        void Update()
        {
            if (text == null) return;
            string r = AdService.Report();
            if (text.text != r) text.text = r;
        }
    }
}
