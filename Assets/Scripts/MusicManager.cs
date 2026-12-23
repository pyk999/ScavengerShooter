// 分页面背景音乐管理器：6 首 CC0 授权 BGM（Resources/Audio/*.mp3），按当前页面切换，
// 双 AudioSource 交叉淡入淡出；音量统一读取 GameSettings.MusicVolume（设置页的音乐音量 / 静音对全部页面生效）。
using UnityEngine;

namespace Scavenger
{
    public class MusicManager : MonoBehaviour
    {
        public static MusicManager Instance { get; private set; }

        // 曲目 key（= Resources/Audio 下的文件名）
        public const string Login = "login";     // 登录 / 注册：黄昏山道主题
        public const string Menu = "menu";       // 主菜单 / 选角 / 选关 / 设置 / 房间 / 等待
        public const string Battle = "battle";   // 战斗
        public const string Gate = "gate";       // 祝福门 / 暂停 / 祝福替换（选择时刻）
        public const string Shop = "shop";       // 商城 / 补给商店
        public const string Result = "result";   // 结算

        AudioSource a, b, cur, other;
        string curKey = "";
        float fade = 1f;                 // 当前曲的淡入进度 0..1
        const float FadeDur = 0.45f;

        public AudioSource Primary { get { return a; } }
        public string CurrentKey { get { return curKey; } }
        public float CurrentVolume { get { return cur != null ? cur.volume : 0f; } }
        public bool IsPlaying { get { return cur != null && cur.isPlaying; } }

        void Awake()
        {
            Instance = this;
            a = gameObject.AddComponent<AudioSource>();
            b = gameObject.AddComponent<AudioSource>();
            Setup(a);
            Setup(b);
            cur = a; other = b;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        static void Setup(AudioSource s)
        {
            s.playOnAwake = false;
            s.loop = true;
            s.spatialBlend = 0f;
            s.volume = 0f;
            s.priority = 0;
        }

        static AudioClip LoadClip(string key)
        {
            var clip = Resources.Load<AudioClip>("Audio/" + key);
            if (clip == null) Debug.LogWarning("[Music] 缺少音频 Resources/Audio/" + key);
            return clip;
        }

        // 切换到某页面的音乐：同一首正在播则不打断；否则旧曲淡出、新曲淡入
        public void Play(string key)
        {
            if (string.IsNullOrEmpty(key) || key == curKey) return;
            var clip = LoadClip(key);
            if (clip == null) return;
            var t = cur; cur = other; other = t;
            cur.clip = clip;
            cur.time = 0f;
            cur.volume = 0f;
            cur.Play();
            fade = 0f;
            curKey = key;
        }

        public void StopAll()
        {
            curKey = "";
            if (cur != null) cur.Stop();
            if (other != null) other.Stop();
        }

        // 设置页改动音乐音量后立即生效（不用等下一帧）
        public void ApplyVolume()
        {
            float v = GameSettings.MusicVolume;
            if (cur != null) cur.volume = v * fade;
            if (other != null) other.volume = v * (1f - fade);
        }

        void Update()
        {
            float v = GameSettings.MusicVolume;
            if (fade < 1f)
            {
                fade = Mathf.Min(1f, fade + Time.unscaledDeltaTime / FadeDur);
                if (fade >= 1f && other != null && other.isPlaying) other.Stop();
            }
            if (cur != null) cur.volume = v * fade;
            if (other != null && fade < 1f) other.volume = v * (1f - fade);
        }
    }
}
