// UI：主菜单、HUD（单/双人生命护盾 buff 层数负面状态倒计时）、祝福门、结算。
// 简约美观设计：圆角面板、渐变按钮、阴影文字、半透明信息条、图标化血条。全部 UGUI 运行时构建。
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.Video;

namespace Scavenger
{
    public class GameUI : MonoBehaviour
    {
        public static GameUI Instance;

        Canvas canvas;
        int btnFxScanTick;
        GameObject menuRoot, hudRoot, gateRoot, resultRoot, waitingRoot, selectRoot, roomRoot, levelCompleteRoot;
        GameObject levelSelectRoot, settingsRoot, confirmRoot, loadingRoot, pauseRoot;
        GameObject shopRoot;      // 局外养成商店（主菜单进入）
        GameObject supplyRoot;    // 局内补给商店（战斗间弹窗）
        static Font uiFont;
        // AI 素材（Resources/Sprites 下，编辑器导入后可用）
        static Texture2D _menuBg;
        static Texture2D MenuBg
        {
            get
            {
                if (_menuBg == null) _menuBg = Resources.Load<Texture2D>("Sprites/menu_bg");
                return _menuBg;
            }
        }

        static readonly string[] PortraitFiles = { "hero_lan", "hero_mei", "hero_yan", "hero_ying" };

        static Texture2D PortraitTex(CharacterId id)
        {
            return Resources.Load<Texture2D>($"Sprites/{PortraitFiles[(int)id]}");
        }

        // UI 透明素材缓存（Resources/Sprites/ui/*）
        static readonly Dictionary<string, Sprite> uiSpriteCache = new Dictionary<string, Sprite>();
        static Sprite UiSprite(string key)
        {
            if (uiSpriteCache.TryGetValue(key, out var s) && s != null) return s;
            var tex = Resources.Load<Texture2D>($"Sprites/ui/{key}");
            if (tex == null) return null;
            s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            uiSpriteCache[key] = s;
            return s;
        }

        // UI2 素材缓存（Resources/Sprites/ui2/*，评审文档生成的新素材）
        static readonly Dictionary<string, Sprite> ui2SpriteCache = new Dictionary<string, Sprite>();
        static Sprite Ui2(string key)
        {
            if (ui2SpriteCache.TryGetValue(key, out var s) && s != null) return s;
            var tex = Resources.Load<Texture2D>($"Sprites/ui2/{key}");
            if (tex == null) return null;
            s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            ui2SpriteCache[key] = s;
            return s;
        }

        // 首页分层背景素材缓存（Resources/Sprites/home/*）
        static readonly Dictionary<string, Sprite> homeSpriteCache = new Dictionary<string, Sprite>();
        static Sprite HomeSprite(string key)
        {
            if (homeSpriteCache.TryGetValue(key, out var s) && s != null) return s;
            var tex = Resources.Load<Texture2D>($"Sprites/home/{key}");
            if (tex == null) return null;
            s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            homeSpriteCache[key] = s;
            return s;
        }

        // 关卡选择素材缓存（Resources/Sprites/level/*，卡片底板带九宫格 border 防拉伸伪影）
        static readonly Dictionary<string, Sprite> levelSpriteCache = new Dictionary<string, Sprite>();
        static Sprite LevelSprite(string key)
        {
            if (levelSpriteCache.TryGetValue(key, out var s) && s != null) return s;
            var tex = Resources.Load<Texture2D>($"Sprites/level/{key}");
            if (tex == null) return null;
            // 卡片底板素材：PPU=2.5（240px→96 世界单位），九宫格 border 避开左缩略图框/右角花
            if (tex.height >= 200f)
            {
                float ppu = tex.height / 96f;
                float bw = tex.width * 0.24f;   // 左右各留 24%（缩略图框 + 角花区）
                float bh = tex.height * 0.30f;  // 上下各 30%
                var border = new Vector4(bw, bh, bw, bh);
                s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), ppu, 0, SpriteMeshType.FullRect, border);
            }
            else
            {
                s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            }
            levelSpriteCache[key] = s;
            return s;
        }

        // 战斗 HUD 素材缓存（Resources/Sprites/hud/*）
        static readonly Dictionary<string, Sprite> hudSpriteCache = new Dictionary<string, Sprite>();
        static Sprite HudSprite(string key)
        {
            if (hudSpriteCache.TryGetValue(key, out var s) && s != null) return s;
            var tex = Resources.Load<Texture2D>($"Sprites/hud/{key}");
            if (tex == null) return null;
            s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            hudSpriteCache[key] = s;
            return s;
        }

        // 商城素材缓存（Resources/Sprites/shop/*）
        static readonly Dictionary<string, Sprite> shopSpriteCache = new Dictionary<string, Sprite>();
        static Sprite ShopSprite(string key)
        {
            if (shopSpriteCache.TryGetValue(key, out var s) && s != null) return s;
            var tex = Resources.Load<Texture2D>($"Sprites/shop/{key}");
            if (tex == null) return null;
            s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            shopSpriteCache[key] = s;
            return s;
        }

        // HUD Tab 素材缓存（Resources/Sprites/hudtab/*）
        static readonly Dictionary<string, Sprite> hudtabCache = new Dictionary<string, Sprite>();
        static Sprite HudTab(string key)
        {
            if (hudtabCache.TryGetValue(key, out var s) && s != null) return s;
            var tex = Resources.Load<Texture2D>($"Sprites/hudtab/{key}");
            if (tex == null) return null;
            s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            hudtabCache[key] = s;
            return s;
        }

        // V4 界面素材缓存（Resources/Sprites/v4/*）
        static readonly Dictionary<string, Sprite> v4Cache = new Dictionary<string, Sprite>();
        static Sprite V4(string key)
        {
            if (v4Cache.TryGetValue(key, out var s) && s != null) return s;
            // 热更覆盖优先：persistentDataPath/hot/Sprites/v4/<key>.png → 没有则回退打包的 Resources
            var tex = HotUpdateService.TryLoadTexture($"Sprites/v4/{key}") ?? Resources.Load<Texture2D>($"Sprites/v4/{key}");
            if (tex == null) return null;
            s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            v4Cache[key] = s;
            return s;
        }

        // V5 角色/关卡素材缓存（Resources/Sprites/v5/*）
        static readonly Dictionary<string, Sprite> v5Cache = new Dictionary<string, Sprite>();
        static Sprite V5(string key)
        {
            if (v5Cache.TryGetValue(key, out var s) && s != null) return s;
            var tex = Resources.Load<Texture2D>($"Sprites/v5/{key}");
            if (tex == null) return null;
            s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            v5Cache[key] = s;
            return s;
        }

        // 联动素材缓存（Resources/Sprites/linkage/*）
        static readonly Dictionary<string, Sprite> linkageSpriteCache = new Dictionary<string, Sprite>();
        static Sprite LinkSprite(string key)
        {
            if (linkageSpriteCache.TryGetValue(key, out var s) && s != null) return s;
            var tex = Resources.Load<Texture2D>($"Sprites/linkage/{key}");
            if (tex == null) return null;
            s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            linkageSpriteCache[key] = s;
            return s;
        }

        // 像素 UI 配色（对齐设计稿：奶油底 + 深棕描边 + 橙色按钮）
        static readonly Color PanelBg = new Color(0.32f, 0.24f, 0.17f, 0.85f);       // 深棕遮罩
        static readonly Color PanelBgLight = new Color(0.32f, 0.24f, 0.17f, 0.85f);
        static readonly Color PanelPaper = new Color(0.95f, 0.91f, 0.83f, 1f);       // 奶油底 #F2E8D5
        static readonly Color PanelBorder = new Color(0.35f, 0.24f, 0.17f, 1f);      // 深棕描边 #5A3E2B
        static readonly Color PanelWhite = new Color(0.99f, 0.97f, 0.93f, 1f);       // 卡片白芯
        static readonly Color BtnOrange = new Color(0.91f, 0.63f, 0.36f, 1f);        // 橙 #E8A15C
        static readonly Color BtnOrangeDark = new Color(0.85f, 0.52f, 0.25f, 1f);    // 深橙（主按钮）
        static readonly Color BtnGray = new Color(0.62f, 0.58f, 0.52f, 1f);          // 灰棕（返回）
        static readonly Color AccentBlue = new Color(0.30f, 0.55f, 0.95f);
        static readonly Color AccentGreen = new Color(0.53f, 0.78f, 0.47f);
        static readonly Color AccentCurse = new Color(0.44f, 0.22f, 0.50f);
        static readonly Color AccentGold = new Color(1f, 0.82f, 0.33f);
        static readonly Color TextPrimary = new Color(0.35f, 0.24f, 0.17f);          // 正文深棕
        static readonly Color TextOnDark = new Color(0.95f, 0.90f, 0.80f);
        static readonly Color TextMuted = new Color(0.55f, 0.45f, 0.35f);

        // 像素字体是 12px 网格设计的：字号取 12 的整数倍才清晰（12 / 24 / 36 / 48），
        // 其他字号（如 20 / 25 / 34）统一吸附到最近的档位，避免半像素模糊。
        public static int SnapFontSize(int size)
        {
            if (size <= 17) return 12;
            if (size <= 29) return 24;
            if (size <= 41) return 36;
            return 48;
        }

        // 字体：优先用像素中文字体 Fusion Pixel 12px（OFL 开源授权，Resources/Fonts/FusionPixel12.ttf），和木牌/像素画风统一；
        // 找不到时回退到系统 CJK 字体。
        static Font GetUIFont()
        {
            if (uiFont != null) return uiFont;
            var pixelFont = Resources.Load<Font>("Fonts/FusionPixel12");
            if (pixelFont != null) { uiFont = pixelFont; return pixelFont; }
            string[] candidates = { "Microsoft YaHei", "微软雅黑", "SimHei", "黑体", "SimSun", "宋体", "Microsoft YaHei UI", "DengXian", "等线" };
            foreach (var name in candidates)
            {
                try
                {
                    var f = UnityEngine.Font.CreateDynamicFontFromOSFont(name, 16);
                    if (f != null) { uiFont = f; return f; }
                }
                catch { }
            }
            uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return uiFont;
        }

        // HUD 元素
        Text waveText, scoreText, coinText, notifyText;
        Image bossBarFill;
        GameObject bossBar;
        readonly List<PlayerHud> playerHuds = new List<PlayerHud>();
        // 变化检测缓存（避免每帧字符串/SetActive 分配）
        int _lastWave = -1, _lastScore = -1, _lastCoins = -1;
        int _lastHpBottom = -1, _lastMaxHpBottom = -1;
        // 经验数值变化检测（用整数比较，避免每帧字符串拼接产生 GC）
        int _lastExpCur = -1, _lastExpNext = -1, _lastExpOvf = -1;
        bool _lastExpMax = false;
        string _lastNotify = "";
        bool _bossBarShown = false;

        // 祝福门
        Text gateTitle;

        // 结果
        Text resultTitle;

        // 等待联机提示
        Text waitingText;

        float hudTextTimer;  // 祝福/诅咒摘要低频更新计时

        class PlayerHud
        {
            public Image hpFill, shieldFill;
            public Text nameText, hpText, buffText, curseText;
            public GameObject panel;
            public GameObject shieldBar;   // 护盾条整体（无护盾隐藏）
            public GameObject buffTag;     // 祝福标签（无祝福隐藏）
            public GameObject debuffTag;   // 负面标签（无负面隐藏）
            // 变化检测缓存（避免每帧字符串/对象分配）
            public bool _shieldOn, _lastAlive;
            public int _lastHp = -1, _lastMaxHp = -1;
        }

        void Awake()
        {
            // 防重入：已有实例时销毁自己（避免两套 UI 叠加，出现双血条）
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            BuildUI();
        }

        void BuildUI()
        {
            canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(GameConfig.LogicW, GameConfig.LogicH);
            scaler.matchWidthOrHeight = 1f; // 按高度缩放：UI 高与世界高（960）一致，任何宽高比下 UI 与游戏画面对齐
            gameObject.AddComponent<GraphicRaycaster>();

            if (UnityEngine.EventSystems.EventSystem.current == null)
            {
                var es = new GameObject("EventSystem");
                es.AddComponent<UnityEngine.EventSystems.EventSystem>();
                es.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
            }

            var font = GetUIFont();

            BuildLogin(font);
            BuildRegister(font);
            BuildMenu(font);
            BuildHud(font);
            BuildGate(font);
            BuildBlessReplace(font);
            BuildResult(font);
            BuildWaiting(font);
            BuildSelect(font);
            BuildRoomList(font);
            BuildLevelComplete(font);
            BuildLevelSelect(font);
            BuildSettings(font);
            BuildConfirm(font);
            BuildPause(font);
            BuildLoading(font);
            BuildShop(font);
            BuildSupply(font);

            ShowLogin();   // 启动先进登录页；登录 / 游客进入 / 注册成功后再进主菜单
        }

        // 像素山峦剪影（bottomY: 山脚相对高度 0~1，用三角拼出山脊）
        void MakeMountains(GameObject parent, float bottomY, Color color, float seedBase)
        {
            var rng = new System.Random((int)(seedBase * 1000));
            for (int i = 0; i < 7; i++)
            {
                var m = new GameObject("Mountain" + i);
                m.transform.SetParent(parent.transform, false);
                var mi = m.AddComponent<Image>();
                mi.sprite = Gfx.Triangle(160, 200, true, color);
                mi.color = color;
                var rt = m.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, 0.5f); rt.anchorMax = new Vector2(0.5f, 0.5f);
                float x = -270f + i * 90f + rng.Next(-20, 21);
                float h = 150f + rng.Next(0, 120);
                rt.anchoredPosition = new Vector2(x, -480f + bottomY * 480f + h * 0.5f - 40f);
                rt.sizeDelta = new Vector2(150f + rng.Next(0, 90), h);
                m.transform.SetAsFirstSibling(); // 山在文字后面
            }
        }

        // ---------- 登录 / 注册（素材：Resources/Sprites/login，布局按《拾荒射手登录界面设计说明》540×960）----------
        static readonly Dictionary<string, Sprite> loginSpriteCache = new Dictionary<string, Sprite>();
        static Sprite LoginSprite(string key)
        {
            if (loginSpriteCache.TryGetValue(key, out var s) && s != null) return s;
            var tex = HotUpdateService.TryLoadTexture($"Sprites/login/{key}") ?? Resources.Load<Texture2D>($"Sprites/login/{key}");
            if (tex == null) return null;
            tex.filterMode = FilterMode.Point;
            s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            loginSpriteCache[key] = s;
            return s;
        }

        GameObject loginRoot, registerRoot;
        InputField loginAccountInput, loginPasswordInput, regAccountInput, regPasswordInput, regConfirmInput;
        Text loginMsg, registerMsg;

        // 登录页按 540 宽设计稿定位（x 距左、y 距顶）；横屏画布变宽后改为相对屏幕水平居中，竖屏时和原来完全一样。
        // designWidth = 所在父容器的设计宽度：登录根节点是 540；牌匾里的字是 360；输入框里的图标是 340。
        static void PlaceTopLeft(RectTransform rt, float x, float y, float w, float h, float designWidth = 540f)
        {
            rt.anchorMin = new Vector2(0.5f, 1f); rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x - designWidth * 0.5f, -y);
            rt.sizeDelta = new Vector2(w, h);
        }

        void AddLoginBackground(GameObject root)
        {
            // 新设计：整张黄昏山景（bg_login_main 540×960：星空 / 落日 / 三层远山 / 松林 / 石径灯火）
            var sp = LoginSprite("bg_login_main_wide");
            if (sp != null)
            {
                var go = new GameObject("BG_login_main");
                go.transform.SetParent(root.transform, false);
                var img = go.AddComponent<Image>();
                img.sprite = sp;
                img.type = Image.Type.Simple;
                img.raycastTarget = false;
                SetFullStretch(go);
                return;
            }
            // 后备：原始分层素材（天空 → 远山 → 近山 → 地面 → 左右秋树 → 飞鸟）
            string[] layers = { "bg_sky_540x960", "bg_ridge_far_540x960", "bg_ridge_near_540x960",
                "bg_ground_540x960", "bg_tree_left_540x960", "bg_tree_right_540x960", "bg_bird_540x960" };
            foreach (var key in layers)
            {
                var go = new GameObject("BG_" + key);
                go.transform.SetParent(root.transform, false);
                var img = go.AddComponent<Image>();
                var s = LoginSprite(key);
                if (s != null) img.sprite = s;
                img.raycastTarget = false;
                SetFullStretch(go);
            }
        }

        void BuildLogin(Font font)
        {
            loginRoot = new GameObject("Login");
            loginRoot.transform.SetParent(canvas.transform, false);
            SetFullStretch(loginRoot);
            loginRoot.AddComponent<Canvas>().overrideSorting = false;
            loginRoot.AddComponent<GraphicRaycaster>();

            AddLoginBackground(loginRoot);

            // 标题牌匾 360×120 @ (90,150)
            var plaque = new GameObject("LoginPlaque");
            plaque.transform.SetParent(loginRoot.transform, false);
            var pImg = plaque.AddComponent<Image>();
            var pSp = LoginSprite("title_plaque_360x120");
            if (pSp != null) { pImg.sprite = pSp; pImg.type = Image.Type.Simple; }
            pImg.raycastTarget = false;
            PlaceTopLeft((RectTransform)plaque.transform, 90, 150, 360, 120);

            var title = MakeText(plaque, "拾荒射手", font, 28, Vector2.zero, TextAnchor.MiddleCenter);
            title.color = new Color32(0x24, 0x13, 0x09, 0xff);
            title.fontStyle = FontStyle.Bold;
            PlaceTopLeft((RectTransform)title.transform, 0, 30, 360, 34, 360f);

            var sub = MakeText(plaque, "黄昏之下，拾荒而行", font, 12, Vector2.zero, TextAnchor.MiddleCenter);
            sub.color = new Color32(0x5A, 0x3A, 0x24, 0xff);
            PlaceTopLeft((RectTransform)sub.transform, 0, 62, 360, 16, 360f);

            // 账号 340×56 @ (100,360) / 密码 340×56 @ (100,432)
            loginAccountInput = MakeLoginInput(loginRoot, "AccountInput", "请输入账号", false, 100, 360, "icon_user_28");
            loginPasswordInput = MakeLoginInput(loginRoot, "PasswordInput", "请输入密码", true, 100, 432, "icon_lock_28");

            // 登录主按钮 340×64 @ (100,524) 暖橙
            MakeLoginButton(loginRoot, "登 录", "btn_login_340x64", 100, 524, 340, 64, OnLoginClick, new Color32(0x24, 0x13, 0x09, 0xff));
            // 游客次按钮 340×52 @ (100,604) 深棕
            MakeLoginButton(loginRoot, "游客进入", "btn_guest_340x52", 100, 604, 340, 52, OnGuestClick, new Color32(0xF6, 0xE4, 0xC4, 0xff));

            // 文字链：注册账号（左） / 忘记密码（右），12 号 #8A6A50
            MakeLinkText(loginRoot, "注册账号", font, 150, 700, 120, TextAnchor.MiddleLeft, ShowRegister);
            MakeLinkText(loginRoot, "忘记密码", font, 280, 700, 110, TextAnchor.MiddleRight, OnForgotClick);

            // 登录页退出游戏按钮（340×46，放在文字链下方 / 版本号上方；点击真正关闭程序）
            MakeLoginButton(loginRoot, "退出游戏", "btn_guest_340x52", 100, 748, 340, 46, OnLoginExitClick, new Color32(0xF6, 0xE4, 0xC4, 0xff));

            loginMsg = MakeText(loginRoot, "", font, 16, Vector2.zero, TextAnchor.MiddleCenter);
            loginMsg.color = new Color32(0xC0, 0x4A, 0x3A, 0xff);
            PlaceTopLeft((RectTransform)loginMsg.transform, 70, 642, 400, 24);

            // 版本号（右下）
            var ver = MakeText(loginRoot, "v1.0.0", font, 12, Vector2.zero, TextAnchor.MiddleRight);
            ver.color = new Color32(0xC0, 0xA8, 0x8C, 0xff);
            PlaceTopLeft((RectTransform)ver.transform, 310, 906, 200, 18);

            loginRoot.SetActive(false);
        }

        void BuildRegister(Font font)
        {
            registerRoot = new GameObject("Register");
            registerRoot.transform.SetParent(canvas.transform, false);
            SetFullStretch(registerRoot);
            registerRoot.AddComponent<Canvas>().overrideSorting = false;
            registerRoot.AddComponent<GraphicRaycaster>();

            AddLoginBackground(registerRoot);

            var plaque = new GameObject("RegisterPlaque");
            plaque.transform.SetParent(registerRoot.transform, false);
            var pImg = plaque.AddComponent<Image>();
            var pSp = LoginSprite("title_plaque_360x120");
            if (pSp != null) { pImg.sprite = pSp; pImg.type = Image.Type.Simple; }
            pImg.raycastTarget = false;
            PlaceTopLeft((RectTransform)plaque.transform, 90, 150, 360, 120);

            var title = MakeText(plaque, "注册账号", font, 28, Vector2.zero, TextAnchor.MiddleCenter);
            title.color = new Color32(0x24, 0x13, 0x09, 0xff);
            title.fontStyle = FontStyle.Bold;
            PlaceTopLeft((RectTransform)title.transform, 0, 30, 360, 34, 360f);

            var sub = MakeText(plaque, "创建账号，开始新的冒险", font, 12, Vector2.zero, TextAnchor.MiddleCenter);
            sub.color = new Color32(0x5A, 0x3A, 0x24, 0xff);
            PlaceTopLeft((RectTransform)sub.transform, 0, 62, 360, 16, 360f);

            regAccountInput = MakeLoginInput(registerRoot, "RegAccount", "请输入账号（2~16 位）", false, 100, 300, "icon_user_28");
            regPasswordInput = MakeLoginInput(registerRoot, "RegPassword", "请输入密码（4~20 位）", true, 100, 372, "icon_lock_28");
            regConfirmInput = MakeLoginInput(registerRoot, "RegConfirm", "请再次输入密码", true, 100, 444, "icon_lock_28");

            MakeLoginButton(registerRoot, "注 册", "btn_login_340x64", 100, 540, 340, 64, OnRegisterClick, new Color32(0x24, 0x13, 0x09, 0xff));
            MakeLinkText(registerRoot, "返回登录", font, 200, 640, 140, TextAnchor.MiddleCenter, ShowLogin);

            registerMsg = MakeText(registerRoot, "", font, 16, Vector2.zero, TextAnchor.MiddleCenter);
            registerMsg.color = new Color32(0xC0, 0x4A, 0x3A, 0xff);
            PlaceTopLeft((RectTransform)registerMsg.transform, 70, 690, 400, 24);

            var ver = MakeText(registerRoot, "v1.0.0", font, 12, Vector2.zero, TextAnchor.MiddleRight);
            ver.color = new Color32(0xC0, 0xA8, 0x8C, 0xff);
            PlaceTopLeft((RectTransform)ver.transform, 310, 906, 200, 18);

            registerRoot.SetActive(false);
        }

        // 输入框：input_frame 底板 + 左侧图标 + InputField；聚焦时叠金色描边 #E9B64C
        InputField MakeLoginInput(GameObject parent, string name, string placeholder, bool isPassword, float x, float y, string iconKey)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent.transform, false);
            var img = go.AddComponent<Image>();
            var sp = LoginSprite("input_frame_340x56");
            if (sp != null) { img.sprite = sp; img.type = Image.Type.Simple; }
            else img.color = new Color(0.93f, 0.87f, 0.76f);
            PlaceTopLeft((RectTransform)go.transform, x, y, 340, 56);

            var iconGo = new GameObject("Icon");
            iconGo.transform.SetParent(go.transform, false);
            var iconImg = iconGo.AddComponent<Image>();
            var iconSp = LoginSprite(iconKey);
            if (iconSp != null) iconImg.sprite = iconSp;
            iconImg.raycastTarget = false;
            PlaceTopLeft((RectTransform)iconGo.transform, 12, 14, 28, 28, 340f);

            var input = go.AddComponent<InputField>();
            input.targetGraphic = img;
            input.transition = Selectable.Transition.None;

            var txt = MakeText(go, "", GetUIFont(), 20, Vector2.zero, TextAnchor.MiddleLeft);
            txt.color = new Color32(0xF6, 0xE4, 0xC4, 0xff);   // 深色输入框上用亮米色文字（原来是深棕，看不清）
            txt.supportRichText = false;
            {
                var rt = (RectTransform)txt.transform;
                rt.anchorMin = new Vector2(0f, 0f); rt.anchorMax = new Vector2(1f, 1f);
                rt.offsetMin = new Vector2(54f, 2f); rt.offsetMax = new Vector2(-12f, -2f);
            }
            input.textComponent = txt;

            var ph = MakeText(go, placeholder, GetUIFont(), 18, Vector2.zero, TextAnchor.MiddleLeft);
            ph.color = new Color32(0xC8, 0xA4, 0x7C, 0xd0);   // 占位提示提亮（原来太暗）
            ph.supportRichText = false;
            {
                var rt = (RectTransform)ph.transform;
                rt.anchorMin = new Vector2(0f, 0f); rt.anchorMax = new Vector2(1f, 1f);
                rt.offsetMin = new Vector2(54f, 2f); rt.offsetMax = new Vector2(-12f, -2f);
            }
            input.placeholder = ph;
            input.lineType = InputField.LineType.SingleLine;
            input.characterLimit = isPassword ? 20 : 16;
            if (isPassword)
            {
                input.contentType = InputField.ContentType.Password;
                input.asteriskChar = '*';
            }
            else input.contentType = InputField.ContentType.Standard;
            input.caretColor = new Color32(0xF6, 0xE4, 0xC4, 0xff);   // 光标也用亮色
            input.selectionColor = new Color(0.914f, 0.714f, 0.298f, 0.28f);
            // 不做「聚焦金框」特效：原来的金色描边是切片拉伸出来的，边缘毛糙不好看 → 直接去掉，
            // 聚焦状态只靠光标和输入文字来体现。

            // 显式点击聚焦：个别编辑器环境下 InputField 自带点击不激活键盘/选中，这里 PointerDown 直接选中并激活输入
            var et = go.AddComponent<UnityEngine.EventSystems.EventTrigger>();
            var down = new UnityEngine.EventSystems.EventTrigger.Entry { eventID = UnityEngine.EventSystems.EventTriggerType.PointerDown };
            down.callback.AddListener(_ =>
            {
                var es = UnityEngine.EventSystems.EventSystem.current;
                if (es != null) es.SetSelectedGameObject(go);
                if (input != null) input.ActivateInputField();
            });
            et.triggers.Add(down);

            return input;
        }

        Button MakeLoginButton(GameObject parent, string label, string spriteKey, float x, float y, float w, float h,
            UnityEngine.Events.UnityAction onClick, Color textColor)
        {
            var go = new GameObject("Btn_" + label);
            go.transform.SetParent(parent.transform, false);
            var img = go.AddComponent<Image>();
            var sp = LoginSprite(spriteKey);
            if (sp != null) { img.sprite = sp; img.type = Image.Type.Simple; }
            else img.color = new Color(0.85f, 0.54f, 0.24f);
            PlaceTopLeft((RectTransform)go.transform, x, y, w, h);
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(onClick);
            var t = MakeText(go, label, GetUIFont(), 25, Vector2.zero, TextAnchor.MiddleCenter);
            t.color = textColor;
            t.fontStyle = FontStyle.Bold;
            var trt = (RectTransform)t.transform;
            trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one; trt.offsetMin = Vector2.zero; trt.offsetMax = Vector2.zero;
            return btn;
        }

        Text MakeLinkText(GameObject parent, string label, Font font, float x, float y, float w, TextAnchor anchor, UnityEngine.Events.UnityAction onClick)
        {
            var t = MakeText(parent, label, font, 13, Vector2.zero, anchor);
            t.color = new Color32(0xE8, 0xC8, 0x96, 0xff);
            t.raycastTarget = true;
            PlaceTopLeft((RectTransform)t.transform, x, y, w, 22);
            var btn = t.gameObject.AddComponent<Button>();
            btn.targetGraphic = t;
            btn.onClick.AddListener(onClick);
            return t;
        }

        // 登录成功 / 游客进入 / 注册成功 → 进主菜单
        void AfterLogin()
        {
            if (loginMsg != null) loginMsg.text = "";
            if (registerMsg != null) registerMsg.text = "";
            if (loginPasswordInput != null) loginPasswordInput.text = "";
            PlayFabAccountService.BackupCurrent();   // 登录/注册后自动把账号备份到云端（游客/管理员跳过）
            ShowMenu();
        }

        // 登录页「退出游戏」：直接保存设置并关闭客户端（编辑器里结束播放模式，方便测试）
        void OnLoginExitClick()
        {
            try { PlayerPrefs.Save(); } catch { }
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        void OnLoginClick()
        {
            if (loginMsg != null) loginMsg.text = "";
            string err;
            if (UserDatabase.Login(loginAccountInput.text, loginPasswordInput.text, out err)) AfterLogin();
            else if (err != null && !err.StartsWith("请输入"))
            {
                // 本机没有账号 / 本机旧密码与云端不一致：都尝试 PlayFab 云端账号（校验云端密码哈希后导入并覆盖本机旧存档）
                string u = loginAccountInput.text, p = loginPasswordInput.text;
                if (loginMsg != null) loginMsg.text = "正在从云端查找并验证账号…";
                PlayFabAccountService.TryCloudLogin(u, p, (ok, msg) =>
                {
                    if (ok) AfterLogin();
                    else if (loginMsg != null) loginMsg.text = msg ?? err;
                });
            }
            else if (loginMsg != null) loginMsg.text = err;
        }

        void OnGuestClick()
        {
            UserDatabase.LoginGuest();
            AfterLogin();
        }

        void OnRegisterClick()
        {
            if (registerMsg != null) registerMsg.text = "";
            if (regAccountInput.text != regAccountInput.text.Trim()) { registerMsg.text = "账号首尾不能有空格"; return; }
            if (regPasswordInput.text != regConfirmInput.text) { registerMsg.text = "两次输入的密码不一致"; return; }
            string err;
            if (UserDatabase.Register(regAccountInput.text, regPasswordInput.text, out err)) AfterLogin();
            else if (registerMsg != null) registerMsg.text = err;
        }

        void OnForgotClick()
        {
            if (loginMsg != null) loginMsg.text = "忘记密码请联系管理员账号 user 重置";
        }

        // 退出当前账号 → 回到登录界面（设置页「退出登录」与主菜单「退出游戏」共用）
        public void LogoutToLogin()
        {
            UserDatabase.Logout();
            ShowLogin();
        }

        // 页面背景音乐统一切换入口（MusicManager 不存在时安全忽略）
        static void PlayMusic(string key)
        {
            if (MusicManager.Instance != null) MusicManager.Instance.Play(key);
        }

        public void ShowLogin()
        {
            GameFlow.Enter(GamePhase.Login, "ShowLogin");
            HideAllPages();
            PlayMusic(MusicManager.Login);
            if (loginRoot == null) return;
            loginRoot.SetActive(true);
            if (loginMsg != null) loginMsg.text = "";
            if (loginPasswordInput != null) loginPasswordInput.text = "";
        }

        public void ShowRegister()
        {
            HideAllPages();
            PlayMusic(MusicManager.Login);
            if (registerRoot == null) return;
            registerRoot.SetActive(true);
            if (registerMsg != null) registerMsg.text = "";
            if (regPasswordInput != null) regPasswordInput.text = "";
            if (regConfirmInput != null) regConfirmInput.text = "";
        }

        // ---------- 祝福替换界面（已持有 8 种祝福后，再拿到新祝福时弹出）----------
        GameObject blessReplaceRoot, blessReplaceGrid;
        Text blessReplaceNewName, blessReplaceNewDesc, blessReplacePrompt;
        Image blessReplaceNewIcon;
        RectTransform blessReplacePlaqueRt, blessReplaceBannerRt, blessReplaceBtnRt;
        CanvasGroup blessReplacePlaqueCg, blessReplaceBannerCg, blessReplacePromptCg, blessReplaceBtnCg;
        Coroutine blessReplaceIntroCo;

        static Sprite _replaceCardNorm, _replaceCardHover;
        // 替换卡底图：常态深棕描边 / 悬停金色描边（九宫格圆角）
        static Sprite ReplaceCardSprite(bool hover)
        {
            if (hover)
                return _replaceCardHover ?? (_replaceCardHover = Gfx.FilledOutlined9(48, 48, new Color(1f, 0.975f, 0.90f), new Color(0.97f, 0.73f, 0.24f), 14, 4));
            return _replaceCardNorm ?? (_replaceCardNorm = Gfx.FilledOutlined9(48, 48, new Color(0.965f, 0.905f, 0.79f), new Color(0.42f, 0.27f, 0.15f), 14, 4));
        }

        void BuildBlessReplace(Font font)
        {
            blessReplaceRoot = new GameObject("BlessReplace");
            blessReplaceRoot.transform.SetParent(canvas.transform, false);
            SetFullStretch(blessReplaceRoot);
            var bg = blessReplaceRoot.AddComponent<Image>();
            bg.color = new Color(0.08f, 0.05f, 0.03f, 0.94f);
            bg.raycastTarget = true;
            blessReplaceRoot.AddComponent<Canvas>().overrideSorting = false;
            blessReplaceRoot.AddComponent<GraphicRaycaster>();

            // ===== 顶部木牌标题（ui2/plaque_title）=====
            var plaque = new GameObject("TitlePlaque");
            plaque.transform.SetParent(blessReplaceRoot.transform, false);
            var pImg = plaque.AddComponent<Image>();
            var pSpr = Ui2("plaque_title");
            if (pSpr != null) { pImg.sprite = pSpr; pImg.type = Image.Type.Simple; }
            else pImg.color = PanelPaper;
            pImg.raycastTarget = false;
            blessReplacePlaqueRt = (RectTransform)plaque.transform;
            blessReplacePlaqueRt.anchorMin = blessReplacePlaqueRt.anchorMax = new Vector2(0.5f, 0.5f);
            blessReplacePlaqueRt.anchoredPosition = new Vector2(0, 398);
            blessReplacePlaqueRt.sizeDelta = new Vector2(330, 108);
            blessReplacePlaqueCg = plaque.AddComponent<CanvasGroup>();
            var title = MakeText(plaque, "祝福已满 8/8", font, 26, Vector2.zero, TextAnchor.MiddleCenter);   // 26 → 吸附 24：像素字体 36 号会顶到木牌两边的叶子
            title.color = new Color(0.23f, 0.13f, 0.06f);
            title.fontStyle = FontStyle.Bold;
            ((RectTransform)title.transform).anchoredPosition = new Vector2(0, 2);

            // ===== 新祝福横幅（金边深色底 + 图标槽）=====
            var banner = new GameObject("NewBlessing");
            banner.transform.SetParent(blessReplaceRoot.transform, false);
            var bImg = banner.AddComponent<Image>();
            bImg.sprite = Gfx.FilledOutlined9(48, 48, new Color(0.17f, 0.11f, 0.06f, 0.96f), new Color(0.95f, 0.77f, 0.36f), 14, 3);
            bImg.type = Image.Type.Sliced;
            bImg.raycastTarget = false;
            blessReplaceBannerRt = (RectTransform)banner.transform;
            blessReplaceBannerRt.anchorMin = blessReplaceBannerRt.anchorMax = new Vector2(0.5f, 0.5f);
            blessReplaceBannerRt.anchoredPosition = new Vector2(0, 288);
            blessReplaceBannerRt.sizeDelta = new Vector2(480, 76);
            blessReplaceBannerCg = banner.AddComponent<CanvasGroup>();

            var slot = new GameObject("NewIconSlot");
            slot.transform.SetParent(banner.transform, false);
            var sImg = slot.AddComponent<Image>();
            var slotSpr = HudTab("slot_buff");
            if (slotSpr != null) { sImg.sprite = slotSpr; sImg.type = Image.Type.Simple; }
            else sImg.color = new Color(0.30f, 0.20f, 0.12f);
            sImg.raycastTarget = false;
            var srt = (RectTransform)slot.transform;
            srt.anchorMin = srt.anchorMax = new Vector2(0.5f, 0.5f);
            srt.anchoredPosition = new Vector2(-196, 0);
            srt.sizeDelta = new Vector2(60, 60);

            var nIconGo = new GameObject("NewIcon");
            nIconGo.transform.SetParent(slot.transform, false);
            blessReplaceNewIcon = nIconGo.AddComponent<Image>();
            blessReplaceNewIcon.preserveAspect = true;
            blessReplaceNewIcon.raycastTarget = false;
            var nirt = (RectTransform)nIconGo.transform;
            nirt.anchorMin = nirt.anchorMax = new Vector2(0.5f, 0.5f);
            nirt.anchoredPosition = Vector2.zero;
            nirt.sizeDelta = new Vector2(46, 46);

            var newTag = MakeText(banner, "新祝福", font, 13, Vector2.zero, TextAnchor.MiddleLeft);
            newTag.color = new Color(0.96f, 0.80f, 0.45f);
            {
                var rt = (RectTransform)newTag.transform;
                rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
                rt.pivot = new Vector2(0f, 0.5f);
                rt.anchoredPosition = new Vector2(92, -18);
                rt.sizeDelta = new Vector2(120, 18);
            }
            blessReplaceNewName = MakeText(banner, "", font, 22, Vector2.zero, TextAnchor.MiddleLeft);
            blessReplaceNewName.color = new Color(1f, 0.90f, 0.62f);
            blessReplaceNewName.fontStyle = FontStyle.Bold;
            {
                var rt = (RectTransform)blessReplaceNewName.transform;
                rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
                rt.pivot = new Vector2(0f, 0.5f);
                rt.anchoredPosition = new Vector2(92, -44);
                rt.sizeDelta = new Vector2(200, 28);
            }
            blessReplaceNewDesc = MakeText(banner, "", font, 16, Vector2.zero, TextAnchor.MiddleLeft);
            blessReplaceNewDesc.color = new Color(0.93f, 0.87f, 0.76f);
            {
                var rt = (RectTransform)blessReplaceNewDesc.transform;
                rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
                rt.pivot = new Vector2(0f, 0.5f);
                rt.anchoredPosition = new Vector2(206, -44);
                rt.sizeDelta = new Vector2(250, 24);
            }

            // ===== 提示 =====
            blessReplacePrompt = MakeText(blessReplaceRoot, "选择一项已有祝福替换它 · 或放弃本次新祝福", font, 14, Vector2.zero, TextAnchor.MiddleCenter);
            blessReplacePrompt.color = new Color(0.80f, 0.67f, 0.50f);
            {
                var rt = (RectTransform)blessReplacePrompt.transform;
                rt.anchoredPosition = new Vector2(0, 228);
                rt.sizeDelta = new Vector2(520, 22);
            }
            blessReplacePromptCg = blessReplacePrompt.gameObject.AddComponent<CanvasGroup>();

            // ===== 8 张已有祝福卡（2 列 × 4 行）=====
            blessReplaceGrid = new GameObject("ReplaceGrid");
            blessReplaceGrid.AddComponent<RectTransform>();
            blessReplaceGrid.transform.SetParent(blessReplaceRoot.transform, false);
            var grt = (RectTransform)blessReplaceGrid.transform;
            grt.anchorMin = grt.anchorMax = new Vector2(0.5f, 0.5f);
            grt.pivot = new Vector2(0.5f, 0.5f);
            grt.anchoredPosition = new Vector2(0, 8);
            grt.sizeDelta = new Vector2(480, 400);

            var giveUp = MakeButton(blessReplaceRoot, "放弃新祝福", font, new Vector2(0, -262), new Vector2(220, 50), BtnGray, () => Game.Instance.CancelBlessingReplace());
            blessReplaceBtnRt = (RectTransform)giveUp.transform;
            blessReplaceBtnCg = giveUp.gameObject.AddComponent<CanvasGroup>();

            var hint = MakeText(blessReplaceRoot, "点击卡片替换 · Esc 放弃", font, 12, Vector2.zero, TextAnchor.MiddleCenter);
            hint.color = new Color(0.74f, 0.62f, 0.48f);
            ((RectTransform)hint.transform).anchoredPosition = new Vector2(0, -316);

            blessReplaceRoot.SetActive(false);
        }

        public void ShowBlessReplace(BlessingDef newDef, PlayerStats s)
        {
            if (blessReplaceRoot == null || newDef == null || s == null) return;
            if (blessReplaceNewName != null) blessReplaceNewName.text = newDef.name;
            if (blessReplaceNewDesc != null) blessReplaceNewDesc.text = newDef.desc;
            if (blessReplaceNewIcon != null)
            {
                var sp = BlessingGateIcon(newDef);
                blessReplaceNewIcon.sprite = sp;
                blessReplaceNewIcon.enabled = sp != null;
            }
            for (int i = blessReplaceGrid.transform.childCount - 1; i >= 0; i--)
            {
                var oldCard = blessReplaceGrid.transform.GetChild(i);
                oldCard.SetParent(null, false);   // 立即移出：Destroy 帧末才生效，否则入场动画会把待销毁的旧卡也算进卡片列表
                Destroy(oldCard.gameObject);
            }
            var ids = s.OwnedBlessingIds();
            Font font = GetUIFont();
            var slotSpr = HudTab("slot_buff");
            for (int i = 0; i < ids.Count && i < 8; i++)
            {
                string id = ids[i];
                var def = BlessingLibrary.Get(id);
                int lv = s.GetLevel(id);
                var card = new GameObject("ReplaceCard" + i);
                card.transform.SetParent(blessReplaceGrid.transform, false);
                var cimg = card.AddComponent<Image>();
                cimg.sprite = ReplaceCardSprite(false);
                cimg.type = Image.Type.Sliced;
                cimg.color = Color.white;
                var crt = (RectTransform)card.transform;
                crt.anchorMin = crt.anchorMax = new Vector2(0.5f, 0.5f);
                crt.anchoredPosition = new Vector2(i % 2 == 0 ? -121f : 121f, 159f - (i / 2) * 102f);
                crt.sizeDelta = new Vector2(232, 94);
                var btn = card.AddComponent<Button>();
                btn.targetGraphic = cimg;
                int captured = i;
                btn.onClick.AddListener(() => Game.Instance.ReplaceBlessing(captured));

                // 悬停：金色描边（UIButtonFx 的放大 / 点击反馈由自动扫描挂上）
                var trig = card.AddComponent<UnityEngine.EventSystems.EventTrigger>();
                var enter = new UnityEngine.EventSystems.EventTrigger.Entry { eventID = UnityEngine.EventSystems.EventTriggerType.PointerEnter };
                enter.callback.AddListener(_ => { cimg.sprite = ReplaceCardSprite(true); });
                trig.triggers.Add(enter);
                var exit = new UnityEngine.EventSystems.EventTrigger.Entry { eventID = UnityEngine.EventSystems.EventTriggerType.PointerExit };
                exit.callback.AddListener(_ => { cimg.sprite = ReplaceCardSprite(false); });
                trig.triggers.Add(exit);

                // 图标槽（hudtab/slot_buff）
                var slotGo = new GameObject("IconSlot");
                slotGo.transform.SetParent(card.transform, false);
                var slotImg = slotGo.AddComponent<Image>();
                if (slotSpr != null) { slotImg.sprite = slotSpr; slotImg.type = Image.Type.Simple; }
                else slotImg.color = new Color(0.30f, 0.20f, 0.12f);
                slotImg.raycastTarget = false;
                var slrt = (RectTransform)slotGo.transform;
                slrt.anchorMin = slrt.anchorMax = new Vector2(0.5f, 0.5f);
                slrt.anchoredPosition = new Vector2(-80, 0);
                slrt.sizeDelta = new Vector2(58, 58);

                var icoGo = new GameObject("Icon");
                icoGo.transform.SetParent(slotGo.transform, false);
                var ico = icoGo.AddComponent<Image>();
                ico.sprite = BlessIconSprite(id);
                ico.preserveAspect = true;
                ico.raycastTarget = false;
                var irt = (RectTransform)icoGo.transform;
                irt.anchorMin = irt.anchorMax = new Vector2(0.5f, 0.5f);
                irt.anchoredPosition = Vector2.zero;
                irt.sizeDelta = new Vector2(44, 44);

                // 名称
                var nt = MakeText(card, def != null ? def.name : id, font, 21, Vector2.zero, TextAnchor.MiddleLeft);
                nt.color = new Color(0.16f, 0.085f, 0.04f);
                nt.fontStyle = FontStyle.Bold;
                nt.horizontalOverflow = HorizontalWrapMode.Overflow;
                var nrt = (RectTransform)nt.transform;
                nrt.anchorMin = nrt.anchorMax = new Vector2(0.5f, 0.5f);
                nrt.pivot = new Vector2(0f, 0.5f);
                nrt.anchoredPosition = new Vector2(-40, 12);
                nrt.sizeDelta = new Vector2(150, 28);

                // 层数
                var lvt = MakeText(card, "×" + lv + " 层", font, 14, Vector2.zero, TextAnchor.MiddleLeft);
                lvt.color = new Color(0.47f, 0.33f, 0.21f);
                var lrt = (RectTransform)lvt.transform;
                lrt.anchorMin = lrt.anchorMax = new Vector2(0.5f, 0.5f);
                lrt.pivot = new Vector2(0f, 0.5f);
                lrt.anchoredPosition = new Vector2(-40, -16);
                lrt.sizeDelta = new Vector2(120, 20);
            }
            blessReplaceRoot.SetActive(true);
            blessReplaceRoot.transform.SetAsLastSibling();
            PlayMusic(MusicManager.Gate);
            PlayBlessReplaceIntro();
        }

        public void HideBlessReplace()
        {
            if (blessReplaceIntroCo != null) { StopCoroutine(blessReplaceIntroCo); blessReplaceIntroCo = null; }
            if (blessReplaceRoot != null) blessReplaceRoot.SetActive(false);
            PlayMusic(MusicManager.Battle);
        }

        // ===== 替换界面出现动画（timeScale=0 也能动：unscaledDeltaTime）=====
        void PlayBlessReplaceIntro()
        {
            if (blessReplaceIntroCo != null) StopCoroutine(blessReplaceIntroCo);
            blessReplaceIntroCo = StartCoroutine(BlessReplaceIntroRoutine());
        }

        System.Collections.IEnumerator BlessReplaceIntroRoutine()
        {
            var cards = new List<RectTransform>();
            var cardCgs = new List<CanvasGroup>();
            var cardBase = new List<Vector2>();
            for (int i = 0; i < blessReplaceGrid.transform.childCount; i++)
            {
                var ct = blessReplaceGrid.transform.GetChild(i) as RectTransform;
                if (ct == null) continue;
                cards.Add(ct);
                cardBase.Add(new Vector2(i % 2 == 0 ? -121f : 121f, 159f - (i / 2) * 102f));
                var cg = ct.GetComponent<CanvasGroup>();
                if (cg == null) cg = ct.gameObject.AddComponent<CanvasGroup>();
                cardCgs.Add(cg);
            }
            Vector2 plaqueBase = new Vector2(0, 398);
            Vector2 bannerBase = new Vector2(0, 288);
            Vector2 btnBase = new Vector2(0, -262);
            if (blessReplacePlaqueCg != null) blessReplacePlaqueCg.alpha = 0f;
            if (blessReplaceBannerCg != null) blessReplaceBannerCg.alpha = 0f;
            if (blessReplacePromptCg != null) blessReplacePromptCg.alpha = 0f;
            if (blessReplaceBtnCg != null) blessReplaceBtnCg.alpha = 0f;
            for (int i = 0; i < cardCgs.Count; i++) cardCgs[i].alpha = 0f;

            const float total = 0.62f;
            float t = 0f;
            while (t < total)
            {
                t += Time.unscaledDeltaTime;
                // 木牌：淡入 + 弹出
                if (blessReplacePlaqueCg != null) blessReplacePlaqueCg.alpha = Mathf.Clamp01(t / 0.16f);
                if (blessReplacePlaqueRt != null) blessReplacePlaqueRt.localScale = Vector3.one * Mathf.Lerp(0.8f, 1f, EaseOutBack(Mathf.Clamp01(t / 0.28f)));
                // 新祝福横幅：下滑淡入
                float kb = EaseOutCubic((t - 0.05f) / 0.26f);
                if (blessReplaceBannerRt != null) blessReplaceBannerRt.anchoredPosition = bannerBase + new Vector2(0f, 22f * (1f - kb));
                if (blessReplaceBannerCg != null) blessReplaceBannerCg.alpha = Mathf.Clamp01((t - 0.05f) / 0.16f);
                if (blessReplacePromptCg != null) blessReplacePromptCg.alpha = Mathf.Clamp01((t - 0.12f) / 0.2f);
                // 8 张卡：依次上滑淡入
                for (int i = 0; i < cards.Count; i++)
                {
                    float d = t - 0.10f - i * 0.035f;
                    float kc = EaseOutCubic(d / 0.26f);
                    cards[i].anchoredPosition = cardBase[i] + new Vector2(0f, -18f * (1f - kc));
                    cardCgs[i].alpha = Mathf.Clamp01(d / 0.14f);
                }
                // 放弃按钮最后出现
                float kbtn = EaseOutCubic((t - 0.30f) / 0.22f);
                if (blessReplaceBtnRt != null) blessReplaceBtnRt.anchoredPosition = btnBase + new Vector2(0f, -12f * (1f - kbtn));
                if (blessReplaceBtnCg != null) blessReplaceBtnCg.alpha = Mathf.Clamp01((t - 0.30f) / 0.18f);
                yield return null;
            }
            // 复位
            if (blessReplacePlaqueCg != null) blessReplacePlaqueCg.alpha = 1f;
            if (blessReplaceBannerCg != null) blessReplaceBannerCg.alpha = 1f;
            if (blessReplacePromptCg != null) blessReplacePromptCg.alpha = 1f;
            if (blessReplaceBtnCg != null) blessReplaceBtnCg.alpha = 1f;
            if (blessReplacePlaqueRt != null) { blessReplacePlaqueRt.localScale = Vector3.one; blessReplacePlaqueRt.anchoredPosition = plaqueBase; }
            if (blessReplaceBannerRt != null) blessReplaceBannerRt.anchoredPosition = bannerBase;
            if (blessReplaceBtnRt != null) blessReplaceBtnRt.anchoredPosition = btnBase;
            for (int i = 0; i < cards.Count; i++) { cards[i].anchoredPosition = cardBase[i]; cardCgs[i].alpha = 1f; }
            blessReplaceIntroCo = null;
        }

        // ---------- 菜单（专属像素风首页，不用游戏背景）----------
        void BuildMenu(Font font)
        {
            menuRoot = new GameObject("Menu");
            menuRoot.transform.SetParent(canvas.transform, false);
            SetFullStretch(menuRoot);
            // 独立子 Canvas：菜单页的 UI 重建不波及全 Canvas（点击高亮等操作不再卡顿）
            var menuCanvas = menuRoot.AddComponent<Canvas>();
            menuCanvas.overrideSorting = false;
            menuRoot.AddComponent<GraphicRaycaster>();

            // ===== 背景：整屏背景图（stretch 铺满任何分辨率，已擦除小屋）=====
            var skySpr = V4("bg_full_menu_wide");
            var skyBg = new GameObject("Sky").AddComponent<Image>();
            skyBg.transform.SetParent(menuRoot.transform, false);
            if (skySpr != null) skyBg.sprite = skySpr;
            else skyBg.color = new Color(0.10f, 0.13f, 0.22f);
            skyBg.raycastTarget = false;
            {
                var rt = (RectTransform)skyBg.transform;
                rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
                rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            }
            // 飞鸟 + 落叶（氛围）
            AddHomeLayer(menuRoot, "bird_glide", new Vector2(0.20f, 0.80f), new Vector2(42, 42), 9);
            AddHomeLayer(menuRoot, "bird_flap", new Vector2(0.80f, 0.82f), new Vector2(42, 42), 9);
            var leafRng = new System.Random(20261203);
            for (int i = 0; i < 3; i++)
            {
                bool left = leafRng.Next(2) == 0;
                float lx = left ? (float)leafRng.NextDouble() * 0.22f : 0.78f + (float)leafRng.NextDouble() * 0.22f;
                float ly = 0.34f + (float)leafRng.NextDouble() * 0.50f;
                var leafGo = AddHomeLayer(menuRoot, "leaf_fall", new Vector2(lx, ly), new Vector2(20, 20), 9);
                var anim = leafGo.AddComponent<MenuLeafFloat>();
                anim.phase = (float)leafRng.NextDouble() * 6.28f;
                anim.speed = 0.5f + (float)leafRng.NextDouble() * 0.8f;
                anim.amp = 3f + (float)leafRng.NextDouble() * 5f;
            }

            // 标题（V4：木牌 400×124，用 plaque_title 专用素材）
            GameObject plaque = null;
            var plaqueSprite = Ui2("plaque_title") ?? UiSprite("title_plaque");
            if (plaqueSprite != null)
            {
                plaque = new GameObject("TitlePlaque");
                plaque.transform.SetParent(menuRoot.transform, false);
                var pi = plaque.AddComponent<Image>();
                pi.sprite = plaqueSprite;
                pi.type = Image.Type.Sliced;
                pi.raycastTarget = false;
                var prt = plaque.GetComponent<RectTransform>();
                prt.anchorMin = new Vector2(0.5f, 1f); prt.anchorMax = new Vector2(0.5f, 1f);
                prt.pivot = new Vector2(0.5f, 1f);
                prt.anchoredPosition = new Vector2(0, -34);
                prt.sizeDelta = new Vector2(400, 124);
            }
            // 标题文字：38 号 #26120A 压米色木牌
            var titleParent = plaque != null ? plaque : menuRoot;
            var title = MakeText(titleParent, Tr("拾荒射手", "Scavenger"), font, 28, Vector2.zero, TextAnchor.MiddleCenter);
            title.color = new Color(0.15f, 0.07f, 0.04f); // #26120A
            title.fontStyle = FontStyle.Bold;
            {
                var trt = (RectTransform)title.transform;
                trt.anchorMin = new Vector2(0.5f, 0.5f); trt.anchorMax = new Vector2(0.5f, 0.5f);
                trt.pivot = new Vector2(0.5f, 0.5f);
                trt.anchoredPosition = new Vector2(0, 4);
                trt.sizeDelta = new Vector2(360, 64);
            }

            var sub = MakeText(menuRoot, Tr("◆ 探索 · 收集 · 成长 ◆", "◆ Explore · Collect · Grow ◆"), font, 12, Vector2.zero, TextAnchor.MiddleCenter);
            sub.color = new Color(1f, 0.84f, 0.65f); // #FFD6A6
            {
                var subRt = (RectTransform)sub.transform;
                subRt.anchorMin = new Vector2(0.5f, 1f); subRt.anchorMax = new Vector2(0.5f, 1f);
                subRt.pivot = new Vector2(0.5f, 1f);
                subRt.anchoredPosition = new Vector2(0, -190);
                subRt.sizeDelta = new Vector2(360, 22);
            }

            // 按钮列（V4：340×64，x=100 居中，y=208 起步进 74；仅开始游戏用亮橙主按钮）
            Color menuBtn = new Color(0.40f, 0.30f, 0.20f); // 暗棕木（次要）
            Color mainBtn = new Color(0.91f, 0.63f, 0.36f); // 亮橙（主要）
            MakeV4Button(menuRoot, Tr("开始游戏", "Start Game"), font, 208, "btn_primary", "icon_bow_arrow", () => ShowSelect());
            MakeV4Button(menuRoot, Tr("选择角色", "Character"), font, 282, "btn_secondary", "icon_adventurer", () => ShowSelect());
            MakeV4Button(menuRoot, Tr("选择关卡", "Levels"), font, 356, "btn_secondary", "icon_flag", () => ShowLevelSelect());
            MakeV4Button(menuRoot, Tr("局域网联机", "LAN Co-op"), font, 430, "btn_secondary", "icon_duo", () => ShowRoomList());
            MakeV4Button(menuRoot, Tr("设置", "Settings"), font, 504, "btn_secondary", "icon_gear", () => ShowSettings());
            MakeV4Button(menuRoot, Tr("旅人商店", "Traveler Shop"), font, 578, "btn_secondary", "icon_shop_sign", () => ShowShop());
            // 退出游戏：确认后退出当前账号并回到登录界面（原来直接 Application.Quit()，编辑器里无效，
            // 确认弹窗把主菜单隐藏后就只剩场景背景图了）
            MakeV4Button(menuRoot, Tr("退出游戏", "Exit to Login"), font, 652, "btn_secondary", "icon_close", () => ShowConfirm("确定退出游戏？", LogoutToLogin));
        }

        // V4 按钮：340×64 统一，x=100 居中，用 v4 按钮素材（主要亮橙/次要暗棕）
        Button MakeV4Button(GameObject parent, string label, Font font, float yFromTop, string spriteKey, string iconKey, UnityEngine.Events.UnityAction onClick)
        {
            var spr = V4(spriteKey);
            var btnGo = new GameObject(label + "_Btn");
            btnGo.transform.SetParent(parent.transform, false);
            var img = btnGo.AddComponent<Image>();
            if (spr != null) { img.sprite = spr; img.type = Image.Type.Simple; } // 按钮素材 340×64 完整图，1:1 直接显示
            else img.color = spriteKey == "btn_primary" ? BtnOrange : new Color(0.40f, 0.30f, 0.20f);
            var btn = btnGo.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(onClick);
            UIButtonFx.Attach(btn, spriteKey == "btn_primary" ? 0.02f : 0f);
            {
                var rt = (RectTransform)btnGo.transform;
                rt.anchorMin = new Vector2(0.5f, 1f); rt.anchorMax = new Vector2(0.5f, 1f);
                rt.pivot = new Vector2(0.5f, 1f);
                rt.anchoredPosition = new Vector2(0, -yFromTop);
                rt.sizeDelta = new Vector2(340, 64);
            }
            // 文案 20 号居中
            var txt = MakeText(btnGo, label, font, 20, Vector2.zero, TextAnchor.MiddleCenter);
            txt.color = new Color(1f, 0.96f, 0.89f); // #FFF6E2
            {
                var trt = (RectTransform)txt.transform;
                trt.anchorMin = new Vector2(0.5f, 0.5f); trt.anchorMax = new Vector2(0.5f, 0.5f);
                trt.anchoredPosition = Vector2.zero;
                trt.sizeDelta = new Vector2(300, 40);
            }
            // 左侧图标（28×28 米色小牌 + 18 图标）
            var iconSprite = Ui2(iconKey) ?? UiSprite(iconKey) ?? ShopSprite(iconKey);
            if (iconSprite != null)
            {
                var iconGo = new GameObject("Icon");
                iconGo.transform.SetParent(btnGo.transform, false);
                var iconImg = iconGo.AddComponent<Image>();
                iconImg.sprite = iconSprite;
                iconImg.raycastTarget = false;
                var irt = iconGo.GetComponent<RectTransform>();
                irt.anchorMin = new Vector2(0f, 0.5f); irt.anchorMax = new Vector2(0f, 0.5f);
                irt.pivot = new Vector2(0f, 0.5f);
                irt.anchoredPosition = new Vector2(24, 0);
                irt.sizeDelta = new Vector2(24, 24);
            }
            return btn;
        }

        // V4 图层（锚左上，横向 stretch 铺满宽屏，纵向固定 pos.y + size.y）
        GameObject AddV4Layer(GameObject parent, string name, Sprite spr, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent.transform, false);
            var img = go.AddComponent<Image>();
            img.sprite = spr;
            img.raycastTarget = false;
            var rt = go.GetComponent<RectTransform>();
            // 横向锚 0~1 铺满（宽屏不留边），纵向顶锚固定 pos.y
            rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.offsetMin = new Vector2(0f, -pos.y - size.y);
            rt.offsetMax = new Vector2(0f, -pos.y);
            return go;
        }

        // 主菜单按钮（锚顶，yFromTop 为距画布顶部距离）
        Button MakeMenuButton(GameObject parent, string label, Font font, float yFromTop, float w, float h, Color color, string iconKey, UnityEngine.Events.UnityAction onClick)
        {
            var btn = MakeButton(parent, label, font, Vector2.zero, new Vector2(w, h), color, onClick);
            var rt = (RectTransform)btn.transform;
            rt.anchorMin = new Vector2(0.5f, 1f); rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0, yFromTop);
            // 图标（如果 MakeButton 内没加，这里补加）
            var iconSprite = Ui2(iconKey) ?? UiSprite(iconKey) ?? ShopSprite(iconKey) ?? LinkSprite(iconKey);
            if (iconSprite != null && btn.transform.Find("Icon") == null)
            {
                var iconGo = new GameObject("Icon");
                iconGo.transform.SetParent(btn.transform, false);
                var iconImg = iconGo.AddComponent<Image>();
                iconImg.sprite = iconSprite;
                iconImg.raycastTarget = false;
                var irt = iconGo.GetComponent<RectTransform>();
                irt.anchorMin = new Vector2(0f, 0.5f); irt.anchorMax = new Vector2(0f, 0.5f);
                irt.pivot = new Vector2(0f, 0.5f);
                irt.anchoredPosition = new Vector2(16, 0);
                irt.sizeDelta = new Vector2(30, 30);
                var text = btn.GetComponentInChildren<Text>();
                if (text != null)
                {
                    var trt = (RectTransform)text.transform;
                    trt.anchoredPosition = new Vector2(14, 0);
                    trt.sizeDelta = new Vector2(w - 60f, h - 12f);
                }
            }
            return btn;
        }

        // ---------- HUD ----------
        void BuildHud(Font font)
        {
            hudRoot = new GameObject("HUD");
            hudRoot.transform.SetParent(canvas.transform, false);
            SetFullStretch(hudRoot);
            // 独立子 Canvas：HUD 每帧血条变化只重建本页网格
            var hudCanvas = hudRoot.AddComponent<Canvas>();
            hudCanvas.overrideSorting = false;
            hudRoot.AddComponent<GraphicRaycaster>();
            hudRoot.SetActive(false);

            // ===== 顶部状态条（hud_top_bar 三段：波次/分数/金币）=====
            var topSpr = HudTab("hud_top_bar");
            var topBar = new GameObject("TopBar");
            topBar.transform.SetParent(hudRoot.transform, false);
            var tbImg = topBar.AddComponent<Image>();
            if (topSpr != null) { tbImg.sprite = topSpr; tbImg.type = Image.Type.Sliced; }
            else tbImg.color = PanelPaper;
            {
                var rt = (RectTransform)topBar.transform;
                rt.anchorMin = new Vector2(0.5f, 1f); rt.anchorMax = new Vector2(0.5f, 1f);
                rt.pivot = new Vector2(0.5f, 1f);
                rt.anchoredPosition = new Vector2(0, -24);
                rt.sizeDelta = new Vector2(492, 88);
            }
            // 段1 波次（106,68）20 号黑色
            waveText = MakeText(topBar, "第 1 波", font, 20, Vector2.zero, TextAnchor.MiddleCenter);
            waveText.color = new Color(0.10f, 0.06f, 0.03f); // 黑色
            waveText.fontStyle = FontStyle.Bold;
            {
                var rt = (RectTransform)waveText.transform;
                rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(0f, 1f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = new Vector2(106, -44);   // 往右移：原来 84 时「第 N 波」贴着木框左缘
                rt.sizeDelta = new Vector2(164, 32);
            }
            // 段2 分数（270,68）16 号黑色（条正中）
            scoreText = MakeText(topBar, "0", font, 16, Vector2.zero, TextAnchor.MiddleCenter);
            scoreText.color = new Color(0.10f, 0.06f, 0.03f); // 黑色
            {
                var rt = (RectTransform)scoreText.transform;
                rt.anchorMin = new Vector2(0.5f, 1f); rt.anchorMax = new Vector2(0.5f, 1f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = new Vector2(0, -44);
                rt.sizeDelta = new Vector2(164, 26);
            }
            // 段3 金币：图标 24 @x=382，数字 16 号黑色 x=414
            var coinIcon = ShopSprite("coin_icon");
            if (coinIcon != null) AddHudIcon(topBar, coinIcon, new Vector2(382, 44), new Vector2(24, 24));
            coinText = MakeText(topBar, "0", font, 16, Vector2.zero, TextAnchor.MiddleCenter);
            coinText.color = new Color(0.10f, 0.06f, 0.03f); // 黑色
            {
                var rt = (RectTransform)coinText.transform;
                rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(0f, 1f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = new Vector2(414, -44);
                rt.sizeDelta = new Vector2(80, 26);
            }

            notifyText = MakeText(hudRoot, "", font, 24, Vector2.zero, TextAnchor.MiddleCenter);
            notifyText.color = AccentGold;
            AddShadow(notifyText);
            {
                var rt = (RectTransform)notifyText.transform;
                rt.anchorMin = new Vector2(0.5f, 1f); rt.anchorMax = new Vector2(0.5f, 1f);
                rt.pivot = new Vector2(0.5f, 1f);
                rt.anchoredPosition = new Vector2(0, -150);
                rt.sizeDelta = new Vector2(520, 36);
            }

            // Boss 血条（锚定顶部，状态条下方）
            bossBar = MakePanel(hudRoot, Vector2.zero, new Vector2(420, 22), new Color(0.16f, 0.05f, 0.06f, 0.85f));
            {
                var bossRect = (RectTransform)bossBar.transform;
                bossRect.anchorMin = new Vector2(0.5f, 1f); bossRect.anchorMax = new Vector2(0.5f, 1f);
                bossRect.pivot = new Vector2(0.5f, 1f);
                bossRect.anchoredPosition = new Vector2(0, -118);
            }
            var fillGo = new GameObject("Fill");
            fillGo.transform.SetParent(bossBar.transform, false);
            bossBarFill = fillGo.AddComponent<Image>();
            bossBarFill.sprite = Gfx.WhitePixel(); // 必须有 sprite，Filled.fillAmount 才生效
            bossBarFill.color = new Color(0.9f, 0.25f, 0.35f);
            bossBarFill.type = Image.Type.Filled;
            bossBarFill.fillMethod = Image.FillMethod.Horizontal;
            bossBarFill.fillOrigin = (int)Image.OriginHorizontal.Left;
            bossBarFill.fillAmount = 1f;
            // 左锚点 + 左 pivot，fillAmount 从左侧缩短（不用 localScale 避免中心缩放）
            var fillRt = fillGo.GetComponent<RectTransform>();
            fillRt.anchorMin = new Vector2(0f, 0f);
            fillRt.anchorMax = new Vector2(1f, 1f);
            fillRt.pivot = new Vector2(0f, 0.5f);
            fillRt.offsetMin = new Vector2(3, 3);
            fillRt.offsetMax = new Vector2(-3, -3);
            bossBar.SetActive(false);

            // ===== 底部血条 + 经验条 + TAB 键帽 =====
            BuildHudBottom(font);
            BuildTabPanel(font);
        }

        // 底部状态带（按《底部状态带与 TAB 提示重设计说明》）：血条 300×18 @(40,864)、经验条 300×12 @(40,892)、TAB 仅文字提示
        void BuildHudBottom(Font font)
        {
            // 血条底板 300×18 @ 左上 (40,900) → 底锚 y = 960-900-18 = 42
            var hpFrame = HudTab("bar_hp_bg_300x18");
            var hpBg = MakePanel(hudRoot, Vector2.zero, new Vector2(300, 18), Color.white);
            {
                var rt = (RectTransform)hpBg.transform;
                rt.anchorMin = new Vector2(0f, 0f); rt.anchorMax = new Vector2(0f, 0f);
                rt.pivot = new Vector2(0f, 0f);
                rt.anchoredPosition = new Vector2(40, 42);
            }
            var hpi = hpBg.GetComponent<Image>();
            if (hpFrame != null) { hpi.sprite = hpFrame; hpi.type = Image.Type.Simple; }
            else hpi.color = new Color(0.4f, 0.28f, 0.18f);
            hudHpFill = MakeFilledBar2(hpBg, new Color(0.784f, 0.271f, 0.235f)); // #C8453C
            // 生命数值 12 号 #F6E4C4 居中
            hudHpText = MakeText(hpBg, "0/0", font, 12, Vector2.zero, TextAnchor.MiddleCenter);
            hudHpText.color = new Color(0.965f, 0.894f, 0.769f); // #F6E4C4
            {
                var rt = (RectTransform)hudHpText.transform;
                rt.anchorMin = new Vector2(0.5f, 0.5f); rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = Vector2.zero;
                rt.sizeDelta = new Vector2(300, 18);
            }

            // 护盾段（灰色）：有护盾时，血条左侧按「护盾值 / 最大生命」的比例变灰，
            // 并在灰色段的中间显示护盾数值（例：护盾 = 1/5 最大生命 → 血条左侧 1/5 变灰）
            hudShieldFill = MakeFilledBar2(hpBg, new Color(0.63f, 0.66f, 0.70f, 0.96f)); // 灰色护盾段
            hudShieldFill.fillAmount = 0f;
            hudShieldFill.transform.SetSiblingIndex(1);   // 血条之上、文字之下（0=hudHpFill）
            hudShieldText = MakeText(hpBg, "", font, 12, Vector2.zero, TextAnchor.MiddleCenter);
            hudShieldText.color = new Color(0.08f, 0.07f, 0.06f, 1f); // 深色字在灰段上
            {
                var rt = (RectTransform)hudShieldText.transform;
                rt.anchorMin = new Vector2(0.5f, 0.5f); rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = Vector2.zero;
                rt.sizeDelta = new Vector2(120, 18);
            }
            hudShieldText.text = "";

            // 经验条底板 300×12 @ 左上 (40,924) → 底锚 y = 960-924-12 = 24
            var expFrame = HudTab("bar_exp_bg_300x12");
            var expBg = MakePanel(hudRoot, Vector2.zero, new Vector2(300, 12), Color.white);
            {
                var rt = (RectTransform)expBg.transform;
                rt.anchorMin = new Vector2(0f, 0f); rt.anchorMax = new Vector2(0f, 0f);
                rt.pivot = new Vector2(0f, 0f);
                rt.anchoredPosition = new Vector2(40, 24);
            }
            var ei = expBg.GetComponent<Image>();
            if (expFrame != null) { ei.sprite = expFrame; ei.type = Image.Type.Simple; }
            else ei.color = new Color(0.4f, 0.28f, 0.18f);
            hudExpFill = MakeFilledBar2(expBg, new Color(0.914f, 0.714f, 0.298f)); // #E9B64C

            // 经验值数值 12 号 白色，置于经验条内居中（同血条样式）；挂到 expBg 下
            hudExpText = MakeText(expBg, "0/30", font, 12, Vector2.zero, TextAnchor.MiddleCenter);
            hudExpText.color = new Color(1f, 1f, 1f); // 白色
            {
                var rt = (RectTransform)hudExpText.transform;
                rt.anchorMin = new Vector2(0.5f, 0.5f); rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = Vector2.zero;
                rt.sizeDelta = new Vector2(300, 12);
            }

            // TAB 按键提示：12 号 #8A6A50 右对齐；横屏后画布变宽，改锚在右下角（离右边 40、离底 30）
            var tabHint = MakeText(hudRoot, "TAB", font, 12, Vector2.zero, TextAnchor.MiddleRight);
            tabHint.color = new Color(0.541f, 0.416f, 0.314f); // #8A6A50
            {
                var rt = (RectTransform)tabHint.transform;
                rt.anchorMin = new Vector2(1f, 0f); rt.anchorMax = new Vector2(1f, 0f);
                rt.pivot = new Vector2(1f, 0.5f);
                rt.anchoredPosition = new Vector2(-40, 30);
                rt.sizeDelta = new Vector2(60, 18);
            }

            // 点击屏幕右上角空白区域也可呼出角色面板（不新增常驻按钮）
            var cornerTap = new GameObject("CornerTap");
            cornerTap.transform.SetParent(hudRoot.transform, false);
            var cti = cornerTap.AddComponent<Image>();
            cti.color = new Color(0, 0, 0, 0); // 透明热区
            cti.raycastTarget = true;
            {
                var rt = (RectTransform)cornerTap.transform;
                rt.anchorMin = new Vector2(1f, 1f); rt.anchorMax = new Vector2(1f, 1f);
                rt.pivot = new Vector2(1f, 1f);
                rt.anchoredPosition = new Vector2(-8, -8);
                rt.sizeDelta = new Vector2(64, 64);
            }
            var ctBtn = cornerTap.AddComponent<Button>();
            ctBtn.transition = Selectable.Transition.None;
            ctBtn.onClick.AddListener(() => ToggleTabPanel());

            // ===== 消耗品快捷栏（生命药水 + 复活）=====
            BuildHudConsumables(font);
        }

        // 消耗品快捷栏：两张 40×40 槽，放在底部双条右侧空白区（不压双条、不压人物）
        // 版面：血条/经验条在 x=40..340（宽 300），右侧 x>360 空；槽位放在底部坐标 (372, 64) 与 (420, 64)
        GameObject potionSlot;
        Image potionIcon, potionVeil;
        Text potionCountText;
        Text skillHintText;
        string _lastSkillHint = "";
        void BuildHudConsumables(Font font)
        {
            var slotSpr = HudTab("quick_slot_40x40");
            var potSpr = HudTab("icon_potion_28") ?? ShopSprite("icon_potion");

            // 槽 1：生命药水（底锚）：血条/经验条占 x=40..340，槽放在右侧空白区 x=386..426、y=62..102
            potionSlot = new GameObject("PotionSlot");
            potionSlot.transform.SetParent(hudRoot.transform, false);
            var pImg = potionSlot.AddComponent<Image>();
            if (slotSpr != null) pImg.sprite = slotSpr;
            else pImg.color = new Color(0.55f, 0.44f, 0.32f);
            pImg.raycastTarget = true;
            {
                var rt = (RectTransform)potionSlot.transform;
                rt.anchorMin = new Vector2(0f, 0f); rt.anchorMax = new Vector2(0f, 0f);
                rt.pivot = new Vector2(0f, 0f);
                rt.anchoredPosition = new Vector2(386, 31);   // 40×40 槽中心 y=51，与血条（y=42..60）垂直居中对齐
                rt.sizeDelta = new Vector2(40, 40);
            }
            // 图标（内缩 5）
            var piGo = new GameObject("Icon");
            piGo.transform.SetParent(potionSlot.transform, false);
            potionIcon = piGo.AddComponent<Image>();
            potionIcon.sprite = potSpr;
            potionIcon.raycastTarget = false;
            {
                var rt = (RectTransform)piGo.transform;
                rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
                rt.offsetMin = new Vector2(5, 5); rt.offsetMax = new Vector2(-5, -5);
            }
            // 冷却/空槽遮罩
            var pvGo = new GameObject("Veil");
            pvGo.transform.SetParent(potionSlot.transform, false);
            potionVeil = pvGo.AddComponent<Image>();
            potionVeil.color = new Color(0.14f, 0.075f, 0.035f, 0.62f);
            potionVeil.raycastTarget = false;
            {
                var rt = (RectTransform)pvGo.transform;
                rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
                rt.offsetMin = new Vector2(3, 3); rt.offsetMax = new Vector2(-3, -3);
            }
            // 数量角标（右下角）
            potionCountText = MakeText(potionSlot, "0", font, 12, Vector2.zero, TextAnchor.MiddleCenter);
            potionCountText.color = new Color(0.965f, 0.894f, 0.769f);
            {
                var rt = (RectTransform)potionCountText.transform;
                rt.anchorMin = new Vector2(1f, 0f); rt.anchorMax = new Vector2(1f, 0f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = new Vector2(-2, 2);
                rt.sizeDelta = new Vector2(22, 20);
            }
            var pBtn = potionSlot.AddComponent<Button>();
            pBtn.targetGraphic = pImg;
            pBtn.transition = Selectable.Transition.None;
            pBtn.onClick.AddListener(() => UsePotionFromHud());

            // 按键提示（槽下方，12 号 #8A6A50，无底板）——放在两槽下方居中
            var hint = MakeText(hudRoot, "1 使用药水", font, 12, Vector2.zero, TextAnchor.MiddleCenter);
            hint.color = new Color(0.541f, 0.416f, 0.314f);
            {
                var rt = (RectTransform)hint.transform;
                rt.anchorMin = new Vector2(0f, 0f); rt.anchorMax = new Vector2(0f, 0f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = new Vector2(470, 51);   // 与药水槽、血条同一中线；文字在槽右侧
                rt.sizeDelta = new Vector2(110, 16);
            }

            // 主动技能提示（Shift）：接着药水提示往右排，就绪/冷却秒数在 RefreshConsumablesHud 里刷新
            skillHintText = MakeText(hudRoot, "Shift", font, 12, Vector2.zero, TextAnchor.MiddleLeft);
            skillHintText.color = new Color(0.541f, 0.416f, 0.314f);
            {
                var rt = (RectTransform)skillHintText.transform;
                rt.anchorMin = new Vector2(0f, 0f); rt.anchorMax = new Vector2(0f, 0f);
                rt.pivot = new Vector2(0f, 0.5f);
                rt.anchoredPosition = new Vector2(540, 51);
                rt.sizeDelta = new Vector2(240, 16);
            }
        }

        // 点击药水槽使用
        void UsePotionFromHud()
        {
            var g = Game.Instance;
            if (g == null) return;
            var lp = g.localPlayer != null ? g.localPlayer : (g.players.Count > 0 ? g.players[0] : null);
            if (lp != null) lp.UsePotion();
        }

        // 每帧刷新快捷栏状态（数量、冷却压暗、复活持有）——全部做变化检测，状态不变不写 UI（避免每帧脏标记/重建）
        int _lastPotionCount = -1;
        bool _lastPotionDim = false;
        void RefreshConsumablesHud()
        {
            var g = Game.Instance;
            if (g == null) return;
            var lp = g.localPlayer != null ? g.localPlayer : (g.players.Count > 0 ? g.players[0] : null);
            if (lp == null || lp.stats == null) return;
            var s = lp.stats;
            if (s.potionCount != _lastPotionCount)
            {
                _lastPotionCount = s.potionCount;
                if (potionCountText != null) potionCountText.text = s.potionCount.ToString();
            }
            // 冷却中压暗（不做数字倒计时）
            bool dim = s.potionCooldown > 0f || s.potionCount <= 0;
            if (dim != _lastPotionDim)
            {
                _lastPotionDim = dim;
                if (potionVeil != null) potionVeil.enabled = dim;
                if (potionIcon != null) potionIcon.color = (s.potionCount > 0 && s.potionCooldown <= 0f) ? Color.white : new Color(0.62f, 0.62f, 0.62f, 0.85f);
            }
            // 主动技能（Shift）冷却提示：显示技能名 + 剩余秒数 / 就绪
            if (skillHintText != null)
            {
                string sname = s.character != null ? s.character.skillName : "";
                string stext = lp.skillCd > 0.05f
                    ? "Shift " + sname + "  " + lp.skillCd.ToString("0.0") + "s"
                    : "Shift " + sname + "  就绪";
                if (stext != _lastSkillHint)
                {
                    _lastSkillHint = stext;
                    skillHintText.text = stext;
                    skillHintText.color = lp.skillCd > 0.05f ? new Color(0.541f, 0.416f, 0.314f) : new Color(0.85f, 0.62f, 0.30f);
                }
            }
        }

        Image hudHpFill, hudExpFill;
        Text hudHpText, hudExpText;
        Image hudShieldFill;
        Text hudShieldText;
        int _lastShieldBottom = -1;
        GameObject tabPanel;
        CanvasGroup tabPanelGroup;

        // TAB 角色面板
        void BuildTabPanel(Font font)
        {
            tabPanel = new GameObject("TabPanel");
            tabPanel.transform.SetParent(hudRoot.transform, false);
            SetFullStretch(tabPanel);
            // 遮罩
            var mask = tabPanel.AddComponent<Image>();
            mask.color = new Color(0.10f, 0.07f, 0.04f, 0.62f);
            mask.raycastTarget = true;
            // 面板底板（屏幕居中：中心锚点，中心 (270,480)）
            var panelSpr = HudTab("panel_character");
            var panel = MakePanel(tabPanel, Vector2.zero, new Vector2(480, 760), Color.white);
            {
                var rt = (RectTransform)panel.transform;
                rt.anchorMin = new Vector2(0.5f, 0.5f); rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = new Vector2(0, -50); // 中心 y=530；面板 480×760，顶边仍在 150（避开顶部状态条），底边 910
                rt.sizeDelta = new Vector2(480, 760);
            }
            var pi = panel.GetComponent<Image>();
            if (panelSpr != null)
            {
                // 原素材 472×620 没有设九宫格边框（spriteBorder=0），直接拉高会把标题木牌也拉长、盖住名字。
                // 用同一张贴图在运行时建一个带边框的九宫格 Sprite：
                // 上 130（标题木牌）、下 78（底部叶子）、左右 32 → 只拉伸中间纸面区域，木牌/叶子保持原样。
                var ptex = panelSpr.texture;
                var sliced = Sprite.Create(ptex, new Rect(0, 0, ptex.width, ptex.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(32, 78, 32, 130));   // ppu=100：UGUI 九宫格边框按 ppu/100 换算，ppu=1 时边框会被放大 100 倍
                pi.sprite = sliced;
                pi.type = Image.Type.Sliced;
            }
            // 关闭钮
            var closeSpr = HudTab("btn_close");
            if (closeSpr != null)
            {
                var cb = new GameObject("Close");
                cb.transform.SetParent(panel.transform, false);
                var ci = cb.AddComponent<Image>(); ci.sprite = closeSpr;
                var cbtn = cb.AddComponent<Button>(); cbtn.targetGraphic = ci;
                cbtn.onClick.AddListener(() => SetTabPanel(false));
                var crt = cb.GetComponent<RectTransform>();
                crt.anchorMin = new Vector2(1f, 1f); crt.anchorMax = new Vector2(1f, 1f);
                crt.pivot = new Vector2(1f, 1f);
                crt.anchoredPosition = new Vector2(-28, -28);
                crt.sizeDelta = new Vector2(48, 48);
            }
            // 标题「角色」
            tabTitleText = MakeText(panel, "角色", font, 20, Vector2.zero, TextAnchor.MiddleCenter);
            tabTitleText.color = new Color(0.95f, 0.89f, 0.75f);
            {
                var rt = (RectTransform)tabTitleText.transform;
                rt.anchorMin = new Vector2(0.5f, 1f); rt.anchorMax = new Vector2(0.5f, 1f);
                rt.pivot = new Vector2(0.5f, 1f);
                rt.anchoredPosition = new Vector2(0, -68);
                rt.sizeDelta = new Vector2(200, 32);
            }
            // 头像框 72×72 @(40,118) + 角色名/等级 + 生命经验两条进度条
            tabAvatar = new GameObject("Avatar");
            tabAvatar.transform.SetParent(panel.transform, false);
            tabAvatarImg = tabAvatar.AddComponent<RawImage>();
            {
                var rt = (RectTransform)tabAvatar.transform;
                rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(0f, 1f);
                rt.pivot = new Vector2(0f, 1f);
                rt.anchoredPosition = new Vector2(40, -118);
                rt.sizeDelta = new Vector2(72, 72);
            }
            tabNameText = MakeText(panel, "", font, 22, Vector2.zero, TextAnchor.MiddleLeft);
            tabNameText.color = new Color(0.23f, 0.13f, 0.09f);
            {
                var rt = (RectTransform)tabNameText.transform;
                rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(0f, 1f);
                rt.pivot = new Vector2(0f, 0.5f);
                rt.anchoredPosition = new Vector2(124, -132);
                rt.sizeDelta = new Vector2(200, 30);
            }
            tabLevelText = MakeText(panel, "", font, 13, Vector2.zero, TextAnchor.MiddleLeft);
            tabLevelText.color = new Color(0.43f, 0.31f, 0.20f);
            {
                var rt = (RectTransform)tabLevelText.transform;
                rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(0f, 1f);
                rt.pivot = new Vector2(0f, 0.5f);
                rt.anchoredPosition = new Vector2(124, -156);
                rt.sizeDelta = new Vector2(200, 20);
            }
            // 生命/经验改为纯文字（去掉迷你进度条）
            tabHpText = MakeText(panel, "", font, 13, Vector2.zero, TextAnchor.MiddleLeft);
            tabHpText.color = new Color(0.23f, 0.13f, 0.09f);
            {
                var rt = (RectTransform)tabHpText.transform;
                rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(0f, 1f);
                rt.pivot = new Vector2(0f, 0.5f);
                rt.anchoredPosition = new Vector2(124, -174);
                rt.sizeDelta = new Vector2(220, 16);
            }
            tabExpText = MakeText(panel, "", font, 13, Vector2.zero, TextAnchor.MiddleLeft);
            tabExpText.color = new Color(0.23f, 0.13f, 0.09f);
            {
                var rt = (RectTransform)tabExpText.transform;
                rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(0f, 1f);
                rt.pivot = new Vector2(0f, 0.5f);
                rt.anchoredPosition = new Vector2(124, -194);
                rt.sizeDelta = new Vector2(220, 16);
            }
            // 属性两列 × 10 行（行距 26）：左列 战斗属性；右列 其他加成 / 诅咒副作用
            tabAttrTexts = new Text[21];
            string[] attrNamesL = { "攻击", "攻速", "暴击", "暴伤", "生命", "护盾", "移速", "穿透", "多重", "吸血" };
            string[] attrNamesR = { "金币掉落", "受伤减免", "拾取范围", "每秒回复", "掉落率", "敌人移速", "箭矢体积", "爆裂箭", "追击箭", "持续掉血", "战场清醒" };
            int idx = 0;
            // 左列 10 行 @(60,210 起 行距 26)
            for (int a = 0; a < attrNamesL.Length; a++)
            {
                float ay = 210 + a * 24;
                var attrLabel = MakeText(panel, attrNamesL[a], font, 12, Vector2.zero, TextAnchor.MiddleLeft);
                attrLabel.color = new Color(0.23f, 0.13f, 0.09f);
                {
                    var rt = (RectTransform)attrLabel.transform;
                    rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(0f, 1f);
                    rt.pivot = new Vector2(0f, 0.5f);
                    rt.anchoredPosition = new Vector2(60, -ay);
                    rt.sizeDelta = new Vector2(60, 18);
                }
                var attrVal = MakeText(panel, "", font, 13, Vector2.zero, TextAnchor.MiddleRight);
                attrVal.color = new Color(0.23f, 0.47f, 0.24f);
                {
                    var rt = (RectTransform)attrVal.transform;
                    rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(0f, 1f);
                    rt.pivot = new Vector2(1f, 0.5f);
                    rt.anchoredPosition = new Vector2(220, -ay);
                    rt.sizeDelta = new Vector2(110, 18);
                }
                tabAttrTexts[idx++] = attrVal;
            }
            // 右列 10 行 @(280,210 起 行距 26)
            for (int a = 0; a < attrNamesR.Length; a++)
            {
                float ay = 210 + a * 24;
                var attrLabel = MakeText(panel, attrNamesR[a], font, 12, Vector2.zero, TextAnchor.MiddleLeft);
                attrLabel.color = new Color(0.23f, 0.13f, 0.09f);
                {
                    var rt = (RectTransform)attrLabel.transform;
                    rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(0f, 1f);
                    rt.pivot = new Vector2(0f, 0.5f);
                    rt.anchoredPosition = new Vector2(280, -ay);
                    rt.sizeDelta = new Vector2(70, 18);
                }
                var attrVal = MakeText(panel, "", font, 13, Vector2.zero, TextAnchor.MiddleRight);
                attrVal.color = new Color(0.23f, 0.47f, 0.24f);
                {
                    var rt = (RectTransform)attrVal.transform;
                    rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(0f, 1f);
                    rt.pivot = new Vector2(1f, 0.5f);
                    rt.anchoredPosition = new Vector2(430, -ay);
                    rt.sizeDelta = new Vector2(110, 18);
                }
                tabAttrTexts[idx++] = attrVal;
            }
            // 祝福区标题 12 号 @(40,468)
            var blessTitle = MakeText(panel, "祝福", font, 12, Vector2.zero, TextAnchor.MiddleLeft);
            blessTitle.color = new Color(0.43f, 0.31f, 0.20f);
            {
                var rt = (RectTransform)blessTitle.transform;
                rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(0f, 1f);
                rt.pivot = new Vector2(0f, 0.5f);
                rt.anchoredPosition = new Vector2(40, -474);
                rt.sizeDelta = new Vector2(60, 20);
            }
            // 祝福格容器（8 格 4×2，cell 52×52，spacing 10,6，@(97,478)）
            blessGridRoot = new GameObject("BlessGrid");
            blessGridRoot.transform.SetParent(panel.transform, false);
            var bgl = blessGridRoot.AddComponent<UnityEngine.UI.GridLayoutGroup>();
            bgl.cellSize = new Vector2(52, 52);
            bgl.spacing = new Vector2(10, 6);
            bgl.constraint = UnityEngine.UI.GridLayoutGroup.Constraint.FixedColumnCount;
            bgl.constraintCount = 4;
            {
                var rt = (RectTransform)blessGridRoot.transform;
                rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(0f, 1f);
                rt.pivot = new Vector2(0f, 1f);
                rt.anchoredPosition = new Vector2(97, -484);
                rt.sizeDelta = new Vector2(238, 110);
            }
            // 诅咒区标题 12 号 @(40,603)
            var curseTitle = MakeText(panel, "诅咒", font, 12, Vector2.zero, TextAnchor.MiddleLeft);
            curseTitle.color = new Color(0.45f, 0.22f, 0.52f);
            {
                var rt = (RectTransform)curseTitle.transform;
                rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(0f, 1f);
                rt.pivot = new Vector2(0f, 0.5f);
                rt.anchoredPosition = new Vector2(40, -606);
                rt.sizeDelta = new Vector2(60, 20);
            }
            // 诅咒格容器（4 格 1×4，cell 42×42，spacing 10,0，@(129,615)）
            curseGridRoot = new GameObject("CurseGrid");
            curseGridRoot.transform.SetParent(panel.transform, false);
            var cgl = curseGridRoot.AddComponent<UnityEngine.UI.GridLayoutGroup>();
            cgl.cellSize = new Vector2(42, 42);
            cgl.spacing = new Vector2(10, 0);
            cgl.constraint = UnityEngine.UI.GridLayoutGroup.Constraint.FixedColumnCount;
            cgl.constraintCount = 4;
            {
                var rt = (RectTransform)curseGridRoot.transform;
                rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(0f, 1f);
                rt.pivot = new Vector2(0f, 1f);
                rt.anchoredPosition = new Vector2(129, -618);
                rt.sizeDelta = new Vector2(198, 42);
            }

            tabPanelGroup = tabPanel.AddComponent<CanvasGroup>();
            tabPanelGroup.alpha = 0f;
            tabPanelGroup.blocksRaycasts = false;
            tabPanel.SetActive(false);
        }

        Text tabTitleText, tabNameText, tabLevelText, tabHpText, tabExpText;
        Text[] tabAttrTexts;
        GameObject tabAvatar, blessGridRoot, curseGridRoot;
        RawImage tabAvatarImg;

        void ToggleTabPanel()
        {
            if (tabPanel == null) return;
            if (!tabPanel.activeSelf)
            {
                // 祝福门 / 祝福替换界面 / 关卡完成 / 结算 等全屏界面开着时，不允许再叠加 TAB 人物面板
                var g = Game.Instance;
                if (g != null && ((g.gate != null && g.gate.active) || g.PendingBlessDef != null)) return;
                if ((levelCompleteRoot != null && levelCompleteRoot.activeSelf) || (resultRoot != null && resultRoot.activeSelf)) return;
            }
            SetTabPanel(!tabPanel.activeSelf);
        }

        void SetTabPanel(bool on)
        {
            if (tabPanel == null) return;
            // 关闭 / 重新打开前先把悬停说明条藏掉：tabPanel.SetActive(false) 时指针的 OnPointerExit 不一定触发，
            // 之前鼠标停在诅咒/祝福图标上再按 TAB，说明条会残留（诅咒过期后还显示旧描述）。
            HideTabTip();
            tabPanel.SetActive(on);
            if (tabPanelGroup != null)
            {
                tabPanelGroup.alpha = on ? 1f : 0f;
                tabPanelGroup.blocksRaycasts = on;
            }
            // 打开 TAB 面板时关闭暂停页（互斥，只显示一种界面）
            if (on && pauseRoot != null && pauseRoot.activeSelf)
            {
                pauseRoot.SetActive(false);
                if (Game.Instance != null) Game.Instance.paused = false;
            }
            // 单机打开时暂停时间（双人不停）
            if (Game.Instance != null && Game.Instance.mode == GameMode.Single)
            {
                Time.timeScale = on ? 0f : 1f;
            }
            if (on) RefreshTabPanel();
        }

        // HUD 内图标（相对父物体，锚顶左）
        void AddHudIcon(GameObject parent, Sprite sp, Vector2 posFromTopLeft, Vector2 size)
        {
            var go = new GameObject("HudIcon");
            go.transform.SetParent(parent.transform, false);
            var img = go.AddComponent<Image>();
            img.sprite = sp;
            img.raycastTarget = false;
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(posFromTopLeft.x, -posFromTopLeft.y);
            rt.sizeDelta = size;
        }

        // ---------- 祝福门（按《选择祝福界面重设计说明》重做）----------
        // 布局：顶部细条 y24~56（左波次 / 右金币），标题 y72~140，两张 240×204 卡 @x=30/270 y=250，
        //       卡内：40×40 图标 + 26 号名称 + 16 号描述，底部 12 号按键文字（无底板）
        void BuildGate(Font font)
        {
            gateRoot = new GameObject("Gate");
            gateRoot.transform.SetParent(canvas.transform, false);
            SetFullStretch(gateRoot);
            gateRoot.AddComponent<Image>().color = new Color(0.16f, 0.11f, 0.07f, 0.78f); // 深棕遮罩（略透出关卡背景）
            gateRoot.SetActive(false);

            // 顶部细条（y24~56，半透明深棕 500×32 居中）
            var strip = new GameObject("TopStrip");
            strip.transform.SetParent(gateRoot.transform, false);
            var stripImg = strip.AddComponent<Image>();
            stripImg.sprite = Gfx.RoundedRect9(32, 32, new Color(0.12f, 0.08f, 0.05f, 0.55f), 6, 0);
            stripImg.type = Image.Type.Sliced;
            stripImg.raycastTarget = false;
            {
                var rt = (RectTransform)strip.transform;
                rt.anchorMin = new Vector2(0.5f, 1f); rt.anchorMax = new Vector2(0.5f, 1f);
                rt.pivot = new Vector2(0.5f, 1f);
                rt.anchoredPosition = new Vector2(0, -24);
                rt.sizeDelta = new Vector2(500, 32);
            }
            // 波次（左对齐 @30,30 → 条内左 10）
            gateWaveText = MakeText(strip, "", font, 16, Vector2.zero, TextAnchor.MiddleLeft);
            gateWaveText.color = new Color(0.93f, 0.86f, 0.72f);
            {
                var rt = (RectTransform)gateWaveText.transform;
                rt.anchorMin = new Vector2(0f, 0.5f); rt.anchorMax = new Vector2(0f, 0.5f);
                rt.pivot = new Vector2(0f, 0.5f);
                rt.anchoredPosition = new Vector2(10, 0);
                rt.sizeDelta = new Vector2(200, 22);
            }
            // 金币（右对齐 @510,30）
            gateCoinText = MakeText(strip, "", font, 16, Vector2.zero, TextAnchor.MiddleRight);
            gateCoinText.color = new Color(0.98f, 0.84f, 0.42f);
            {
                var rt = (RectTransform)gateCoinText.transform;
                rt.anchorMin = new Vector2(1f, 0.5f); rt.anchorMax = new Vector2(1f, 0.5f);
                rt.pivot = new Vector2(1f, 0.5f);
                rt.anchoredPosition = new Vector2(-10, 0);
                rt.sizeDelta = new Vector2(200, 22);
            }

            // 主标题「选择祝福」34 号（文档配色 #241309，但本页覆盖在关卡背景+深棕遮罩上，深字不可见，
            // 故改用米色 #F6E4C4 + 硬阴影，字号与位置仍按文档 34 号 @ y=86）
            gateTitle = MakeText(gateRoot, "选择祝福", font, 34, Vector2.zero, TextAnchor.MiddleCenter);
            gateTitle.color = new Color(0.965f, 0.894f, 0.769f);
            gateTitle.fontStyle = FontStyle.Bold;
            AddShadow(gateTitle);
            gateTitle.fontStyle = FontStyle.Bold;
            {
                var rt = (RectTransform)gateTitle.transform;
                rt.anchorMin = new Vector2(0.5f, 1f); rt.anchorMax = new Vector2(0.5f, 1f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = new Vector2(0, -100);
                rt.sizeDelta = new Vector2(400, 48);
            }
            // 副标题 16 号（文档 #8A6A50 在深色遮罩上偏暗，提亮为 #C8A47C 保持层级）
            var sub = MakeText(gateRoot, "停下脚步，选择力量继续战斗", font, 14, Vector2.zero, TextAnchor.MiddleCenter);
            sub.color = new Color(0.783f, 0.642f, 0.486f);
            gateSubText = sub;
            {
                var rt = (RectTransform)sub.transform;
                rt.anchorMin = new Vector2(0.5f, 1f); rt.anchorMax = new Vector2(0.5f, 1f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = new Vector2(0, -142);
                rt.sizeDelta = new Vector2(420, 24);
            }

            // ===== 两张祝福卡（240×204，x=30 / x=270，y=250，卡间留 6px 间隙）=====
            // 卡片中心 x：左 150-270=-120→取 -123，右 +123（240 宽 → 左右外缘 -243/+243，内边 -3/+3）
            gateCardNorm = V5("card_bless_normal_240x204");
            gateCardSel = V5("card_bless_selected_240x204");
            gateCards = new GameObject[2];
            gateIcons = new Image[2];
            gateNames = new Text[2];
            gateDescs = new Text[2];
            gateTags = new Text[2];
            for (int i = 0; i < 2; i++)
            {
                int idx = i;
                var card = new GameObject("BlessCard" + i);
                card.transform.SetParent(gateRoot.transform, false);
                var cImg = card.AddComponent<Image>();
                if (gateCardNorm != null) { cImg.sprite = gateCardNorm; cImg.type = Image.Type.Simple; }
                else cImg.color = PanelPaper;
                {
                    var rt = (RectTransform)card.transform;
                    rt.anchorMin = new Vector2(0.5f, 1f); rt.anchorMax = new Vector2(0.5f, 1f);
                    rt.pivot = new Vector2(0.5f, 0.5f);
                    rt.anchoredPosition = new Vector2(i == 0 ? -123f : 123f, -352f);
                    rt.sizeDelta = new Vector2(240, 204);
                }
                var cBtn = card.AddComponent<Button>();
                cBtn.targetGraphic = cImg;
                cBtn.onClick.AddListener(() => Game.Instance.ChooseBlessing(idx));
                gateCards[i] = card;
                // 悬停高亮：选中态金框（与文档「选中态」一致）
                AttachGateHover(card, idx);

                // ===== 垂直排版（卡片 204 高，严格分段，互不重叠）=====
                //  图标 40×40: 24..64（中心 -44）
                //  祝福名 30 高: 77..107（中心 -92）
                //  描述 52 高: 112..164（中心 -138，顶部对齐可容纳 2 行）
                //  类别标签 14 高: 底距 11（中心 -186）
                // 图标 40×40（中心 -44）
                var iconGo = new GameObject("Icon");
                iconGo.transform.SetParent(card.transform, false);
                var iconImg = iconGo.AddComponent<Image>();
                iconImg.raycastTarget = false;
                iconImg.preserveAspect = true; // 图标原始宽高比不一，禁止拉伸变形
                {
                    var irt = (RectTransform)iconGo.transform;
                    irt.anchorMin = new Vector2(0.5f, 1f); irt.anchorMax = new Vector2(0.5f, 1f);
                    irt.pivot = new Vector2(0.5f, 0.5f);
                    irt.anchoredPosition = new Vector2(0f, -44f);
                    irt.sizeDelta = new Vector2(56, 56);   // 64×64 方形图标（内容 54）：放大到 56 显示，比例统一且更清楚
                }
                gateIcons[i] = iconImg;

                // 祝福名 26 号（高 30，中心 -92）
                var nameT = MakeText(card, "", font, 26, Vector2.zero, TextAnchor.MiddleCenter);
                nameT.color = new Color(0.14f, 0.075f, 0.035f);
                nameT.fontStyle = FontStyle.Bold;
                nameT.horizontalOverflow = HorizontalWrapMode.Overflow;
                {
                    var nrt = (RectTransform)nameT.transform;
                    nrt.anchorMin = new Vector2(0.5f, 1f); nrt.anchorMax = new Vector2(0.5f, 1f);
                    nrt.pivot = new Vector2(0.5f, 0.5f);
                    nrt.anchoredPosition = new Vector2(0f, -92f);
                    nrt.sizeDelta = new Vector2(212, 30);
                }
                gateNames[i] = nameT;

                // 描述 16 号（高 52，中心 -138，垂直居中在框内 112..164）
                var descT = MakeText(card, "", font, 16, Vector2.zero, TextAnchor.MiddleCenter);
                descT.color = new Color(0.353f, 0.227f, 0.141f);
                descT.alignment = TextAnchor.MiddleCenter;
                descT.horizontalOverflow = HorizontalWrapMode.Wrap;
                descT.verticalOverflow = VerticalWrapMode.Truncate;
                {
                    var drt = (RectTransform)descT.transform;
                    drt.anchorMin = new Vector2(0.5f, 1f); drt.anchorMax = new Vector2(0.5f, 1f);
                    drt.pivot = new Vector2(0.5f, 0.5f);
                    drt.anchoredPosition = new Vector2(0f, -138f);
                    drt.sizeDelta = new Vector2(212, 52);
                }
                gateDescs[i] = descT;

                // 底部类别小标签 12 号：离底 11，不贴边（中心 -186）
                var tagT = MakeText(card, "", font, 12, Vector2.zero, TextAnchor.MiddleCenter);
                tagT.color = new Color(0.541f, 0.416f, 0.314f);
                {
                    var trt = (RectTransform)tagT.transform;
                    trt.anchorMin = new Vector2(0.5f, 1f); trt.anchorMax = new Vector2(0.5f, 1f);
                    trt.pivot = new Vector2(0.5f, 0.5f);
                    trt.anchoredPosition = new Vector2(0f, -186f);
                    trt.sizeDelta = new Vector2(120, 14);
                }
                gateTags[i] = tagT;
            }

            // 底部按键提示 12 号 #8A6A50 @ y=896（居中，无底板无按钮）
            var tip = MakeText(gateRoot, "空格 确认 · 1 / 2 快速选择", font, 12, Vector2.zero, TextAnchor.MiddleCenter);
            tip.color = new Color(0.541f, 0.416f, 0.314f);
            gateTipText = tip;
            {
                var rt = (RectTransform)tip.transform;
                rt.anchorMin = new Vector2(0.5f, 1f); rt.anchorMax = new Vector2(0.5f, 1f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = new Vector2(0, -896);
                rt.sizeDelta = new Vector2(400, 20);
            }

            // 祝福重roll 按钮（文档 6.2：25 金币刷新本次选项，每个祝福门限 1 次）
            var rerollBtn = MakeButton(gateRoot, "重roll · 25 金币", font, Vector2.zero, new Vector2(260, 44), BtnGray, () => Game.Instance.RerollGate());
            gateRerollBtn = rerollBtn.gameObject;
            {
                var rt = (RectTransform)rerollBtn.transform;
                rt.anchorMin = new Vector2(0.5f, 1f); rt.anchorMax = new Vector2(0.5f, 1f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = new Vector2(0f, -560f);
                rt.sizeDelta = new Vector2(260, 44);
            }

            // 「替换已有祝福」按钮：集满 8 种祝福后出现（每局 3 次机会；由 ShowGate 控制显隐与文字）
            var repBtn = MakeButton(gateRoot, "替换已有祝福 · 剩 3 次", font, Vector2.zero, new Vector2(340, 44), BtnGray, () => Game.Instance.GateReplace());
            gateReplaceBtn = repBtn.gameObject;
            gateReplaceText = repBtn.GetComponentInChildren<Text>();
            if (gateReplaceText != null) { gateReplaceText.fontSize = SnapFontSize(20); gateReplaceText.resizeTextForBestFit = false; }
            {
                var rt = (RectTransform)repBtn.transform;
                rt.anchorMin = new Vector2(0.5f, 1f); rt.anchorMax = new Vector2(0.5f, 1f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = new Vector2(0f, -614f);
                rt.sizeDelta = new Vector2(340, 44);
            }
            gateReplaceBtn.SetActive(false);

            // 记录各元素的初始位置（祝福门出现动画的终点）
            gateTitleBase = ((RectTransform)gateTitle.transform).anchoredPosition;
            gateSubBase = ((RectTransform)sub.transform).anchoredPosition;
            gateTipBase = ((RectTransform)tip.transform).anchoredPosition;
            gateRerollBase = ((RectTransform)rerollBtn.transform).anchoredPosition;
            gateCardBase = new Vector2[2];
            for (int i = 0; i < 2; i++) gateCardBase[i] = ((RectTransform)gateCards[i].transform).anchoredPosition;
        }

        GameObject gateRerollBtn;
        GameObject gateReplaceBtn;
        Text gateReplaceText;
        Text gateSubText, gateTipText;
        Vector2 gateTitleBase, gateSubBase, gateTipBase, gateRerollBase;
        Vector2[] gateCardBase;
        Coroutine gateIntroCo;

        Text gateWaveText, gateCoinText, gateTip;
        Sprite gateCardNorm, gateCardSel;
        GameObject[] gateCards;
        Image[] gateIcons;
        Text[] gateNames, gateDescs, gateTags;

        // 祝福卡悬停 → 切换金色选中态底图（不改变透明度，文字不发虚）
        void AttachGateHover(GameObject card, int index)
        {
            var trigger = card.AddComponent<UnityEngine.EventSystems.EventTrigger>();
            var enter = new UnityEngine.EventSystems.EventTrigger.Entry { eventID = UnityEngine.EventSystems.EventTriggerType.PointerEnter };
            enter.callback.AddListener(_ => SetGateCardSelected(index, true));
            trigger.triggers.Add(enter);
            var exit = new UnityEngine.EventSystems.EventTrigger.Entry { eventID = UnityEngine.EventSystems.EventTriggerType.PointerExit };
            exit.callback.AddListener(_ => SetGateCardSelected(index, false));
            trigger.triggers.Add(exit);
        }

        void SetGateCardSelected(int index, bool selected)
        {
            if (gateCards == null || index < 0 || index >= gateCards.Length) return;
            var card = gateCards[index];
            if (card == null) return;
            var img = card.GetComponent<Image>();
            if (img == null) return;
            var target = selected ? gateCardSel : gateCardNorm;
            if (target != null) { img.sprite = target; img.type = Image.Type.Simple; }
        }

        // ---------- 结果（战斗结算） ----------
        void BuildResult(Font font)
        {
            resultRoot = new GameObject("Result");
            resultRoot.transform.SetParent(canvas.transform, false);
            SetFullStretch(resultRoot);
            resultRoot.AddComponent<Image>().color = new Color(0.16f, 0.11f, 0.07f, 0f); // 透明占位
            AddPageBg(resultRoot, 0.52f); // 结算页也使用统一背景（压暗以突出面板）
            resultRoot.SetActive(false);

            // panel_clean 清爽面板（浅棕细框 + 米黄内底，无藤压字）——420×520，全部内容收在框内
            var card = MakePanelBordered(resultRoot, new Vector2(0, 0), new Vector2(420, 520), PanelPaper);
            var clean = HudSprite("panel_clean") ?? Ui2("panel_wood") ?? UiSprite("panel_dialog");
            if (clean != null) { card.GetComponent<Image>().sprite = clean; card.GetComponent<Image>().type = Image.Type.Sliced; }
            card.name = "ResultCard";

            // 顶部左右小红旗
            var pennant = Ui2("decor_pennant");
            if (pennant != null)
            {
                AddDecor(resultRoot, pennant, new Vector2(-150, 224), new Vector2(32, 32), false);
                AddDecor(resultRoot, pennant, new Vector2(150, 224), new Vector2(32, 32), false);
            }

            // 标题"战斗结算"
            resultTitle = MakeText(resultRoot, "战斗结算", font, 40, new Vector2(0, 210), TextAnchor.MiddleCenter);
            resultTitle.color = TextPrimary;
            resultTitle.fontStyle = FontStyle.Bold;

            // 四行统计：图标 + 标签 + 金色数值（居中排布，避开面板装饰）
            AddResultRow(resultRoot, font, "icon_heart", "存活波次", ref statWave, 126);
            AddResultRow(resultRoot, font, "icon_star", "总分数", ref statScore, 81);
            AddResultRow(resultRoot, font, "icon_skull", "击杀数量", ref statKill, 36);
            AddResultRow(resultRoot, font, "icon_flame", "最高连击", ref statCombo, -9);

            // 删去冗余的「到达第 N 波」与「Enter 重新开始」提示，按钮全部排在面板内（宽 220 避开底部叶饰）
            MakeButton(resultRoot, "重新开始", font, new Vector2(0, -80), new Vector2(220, 52), BtnOrange, () => Game.Instance.Restart());
            var resultShopBtn = MakeButton(resultRoot, "旅人商店", font, new Vector2(0, -142), new Vector2(220, 52), BtnGray, () => ShowShop());
            var resultHomeBtn = MakeButton(resultRoot, "返回主菜单", font, new Vector2(0, -204), new Vector2(220, 52), BtnGray, () => Game.Instance.ResignToMenu());
            // 灰底按钮的文字偏浅，压在灰色按钮上不够清楚 → 结算页这两枚按钮的文字加深成深棕
            foreach (var rb in new[] { resultShopBtn, resultHomeBtn })
            {
                var bt = rb.GetComponentInChildren<Text>();
                if (bt != null) bt.color = TextPrimary;
            }
        }

        Text statWave, statScore, statKill, statCombo;

        void AddResultRow(GameObject parent, Font font, string iconKey, string label, ref Text valueText, float y)
        {
            // 三列：图标（中心 -125，占 -143~-107）→ 标签（从 -95 起左对齐）→ 数值（右对齐终点 +110）
            AddStatIcon(parent, iconKey, new Vector2(-125, y));
            var labelText = MakeText(parent, label, font, 20, Vector2.zero, TextAnchor.MiddleLeft);
            labelText.color = TextPrimary;
            {
                var rt = (RectTransform)labelText.transform;
                rt.anchorMin = new Vector2(0.5f, 0.5f); rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0f, 0.5f);
                rt.anchoredPosition = new Vector2(-95, y);
                rt.sizeDelta = new Vector2(140, 32);
            }
            valueText = MakeText(parent, "0", font, 26, Vector2.zero, TextAnchor.MiddleRight);
            valueText.color = new Color(0.56f, 0.29f, 0.08f, 1f);   // 深金棕：原来的亮金色在米色面板上太亮看不清
            {
                var rt = (RectTransform)valueText.transform;
                rt.anchorMin = new Vector2(0.5f, 0.5f); rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(1f, 0.5f);
                rt.anchoredPosition = new Vector2(110, y);
                rt.sizeDelta = new Vector2(100, 36);
            }
        }

        void AddStatIcon(GameObject parent, string iconKey, Vector2 pos)
        {
            var sp = Ui2(iconKey) ?? UiSprite(iconKey) ?? ShopSprite(iconKey) ?? LinkSprite(iconKey);
            if (sp == null) return;
            var go = new GameObject("StatIcon");
            go.transform.SetParent(parent.transform, false);
            var img = go.AddComponent<Image>();
            img.sprite = sp;
            img.raycastTarget = false;
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f); rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(36, 36);
        }

        // 装饰件（ui2 优先），anchorTop 表示锚顶
        void AddDecor(GameObject parent, Sprite sp, Vector2 pos, Vector2 size, bool anchorTop)
        {
            var go = new GameObject("Decor");
            go.transform.SetParent(parent.transform, false);
            var img = go.AddComponent<Image>();
            img.sprite = sp;
            img.raycastTarget = false;
            var rt = go.GetComponent<RectTransform>();
            if (anchorTop)
            {
                rt.anchorMin = new Vector2(0.5f, 1f); rt.anchorMax = new Vector2(0.5f, 1f);
                rt.pivot = new Vector2(0.5f, 1f);
            }
            else
            {
                rt.anchorMin = new Vector2(0.5f, 0.5f); rt.anchorMax = new Vector2(0.5f, 0.5f);
            }
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        // 首页背景分层（anchor 为归一化 0~1 坐标，size 为像素尺寸）
        GameObject AddHomeLayer(GameObject parent, string key, Vector2 anchor, Vector2 size, int order)
        {
            var sp = HomeSprite(key);
            var go = new GameObject("Home_" + key);
            go.transform.SetParent(parent.transform, false);
            var img = go.AddComponent<Image>();
            if (sp != null) img.sprite = sp;
            img.raycastTarget = false;
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchor; rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = size;
            // 用 sibling index 控制层级（先加的在底层）
            go.transform.SetSiblingIndex(order);
            return go;
        }

        // 横铺全屏的背景层（anchor 为垂直位置 0~1，宽度铺满 + 略超出）
        GameObject AddHomeLayerFull(GameObject parent, string key, Vector2 anchor, Vector2 size, int order)
        {
            var sp = HomeSprite(key);
            var go = new GameObject("Home_" + key);
            go.transform.SetParent(parent.transform, false);
            var img = go.AddComponent<Image>();
            if (sp != null) img.sprite = sp;
            img.raycastTarget = false;
            var rt = go.GetComponent<RectTransform>();
            // 横铺：左右锚 0/1 铺满 Canvas 宽（menuRoot 已横向超铺 1200，山也随之铺满两侧）
            // 垂直：锚定 anchor.y，高度用 offset 表达（stretch 锚点下 sizeDelta.y 必须为 0，否则高度翻倍错乱）
            rt.anchorMin = new Vector2(0f, anchor.y); rt.anchorMax = new Vector2(1f, anchor.y);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(0f, -size.y * 0.5f);
            rt.offsetMax = new Vector2(0f, size.y * 0.5f);
            rt.sizeDelta = new Vector2(0f, 0f);
            go.transform.SetSiblingIndex(order);
            return go;
        }

        // ---------- 等待联机 ----------
        void BuildWaiting(Font font)
        {
            waitingRoot = new GameObject("Waiting");
            waitingRoot.transform.SetParent(canvas.transform, false);
            SetFullStretch(waitingRoot);
            waitingRoot.AddComponent<Image>().color = new Color(0.05f, 0.05f, 0.1f, 0f); // 透明占位
            AddPageBg(waitingRoot, 0.42f);
            waitingRoot.SetActive(false);

            waitingText = MakeText(waitingRoot, "", font, 30, new Vector2(0, 40), TextAnchor.MiddleCenter);
            waitingText.color = AccentGold;
            AddShadow(waitingText);

            var sub = MakeText(waitingRoot, "", font, 20, new Vector2(0, -10), TextAnchor.MiddleCenter);
            sub.color = TextMuted;

            var waitingCancelBtn = MakeButton(waitingRoot, "取消等待", font, new Vector2(0, -110), new Vector2(260, 58), new Color(0.35f, 0.38f, 0.45f), OnWaitingCancelClick);
            waitingCancelText = waitingCancelBtn.GetComponentInChildren<Text>();
        }

        Text waitingCancelText;   // 等待页底部按钮文字（初始=取消等待 / 队友掉线=结束游戏 / 客机=返回房间列表）

        void OnWaitingCancelClick()
        {
            var g = Game.Instance;
            if (g == null) return;
            if (g.waitingForRejoin)
            {
                if (g.mode == GameMode.Client)
                {
                    g.waitingForRejoin = false;
                    g.ResignToMenu();
                    ShowRoomList();
                }
                else g.HostEndAfterPartnerLeft();
                return;
            }
            g.ResignToMenu();
        }

        // 主机：队友退出 → 游戏已暂停，显示原房间号等待客机重新加入；底部按钮=结束游戏
        public void ShowRejoinHost()
        {
            if (waitingRoot == null) return;
            waitingRoot.SetActive(true);
            var g = Game.Instance;
            waitingText.text = "队友已退出 · 游戏已暂停";
            string code = g.net != null ? g.net.roomCode : "----";
            SetWaitingSub("等待好友重新加入…\n房间号：" + code + "（好友在主菜单 → 局域网联机 → 输入此房间号重新加入）\n同一 Wi-Fi / 路由器  ·  好友重新加入后自动继续\n或点击下方按钮由房主结束本局");
            if (waitingCancelText != null) waitingCancelText.text = "结束游戏";
        }

        // 客机：连接断开 → 暂停并提示；底部按钮=返回房间列表，可输入原房间号重新加入（如果房主仍在等待）
        public void ShowRejoinClient()
        {
            if (waitingRoot == null) return;
            waitingRoot.SetActive(true);
            waitingText.text = "连接已断开 · 游戏已暂停";
            SetWaitingSub("主机已退出或网络中断。\n点击下方按钮返回房间列表，输入原房间号可重新加入（若房主仍在等待）");
            if (waitingCancelText != null) waitingCancelText.text = "返回房间列表";
        }

        string _lastWaitStatus = "";

        void SetWaitingSub(string text)
        {
            if (waitingRoot == null) return;
            var subT = waitingRoot.transform.Find("Text (1)");
            if (subT == null) return;
            var st = subT.GetComponent<Text>();
            if (st == null) return;
            st.text = text;
            st.horizontalOverflow = HorizontalWrapMode.Wrap;
            st.verticalOverflow = VerticalWrapMode.Overflow;
            var srt = (RectTransform)subT;
            srt.sizeDelta = new Vector2(1000f, 70f);
        }

        public void ShowWaiting()
        {
            if (waitingRoot == null) return;
            waitingRoot.SetActive(true);
            PlayMusic(MusicManager.Menu);
            if (waitingCancelText != null) waitingCancelText.text = "取消等待";
            var g = Game.Instance;
            _lastWaitStatus = "";
            if (g.mode == GameMode.Host)
            {
                // 主机：显示房间号（大字）+ 加入方法与本机 IP（方便排查是否在同一局域网）
                waitingText.text = "房间号：" + g.net.roomCode;
                SetWaitingSub("同一局域网的好友：主菜单 → 局域网联机 → 输入此房间号加入\n本机 IP " + NetManager.LocalIPv4() + "（请确认两台设备连同一个 Wi-Fi / 路由器）\n本机角色：" + CharacterDef.Get(g.selectedCharacter).name);
            }
            else
            {
                waitingText.text = g.net.status != "" ? g.net.status : "正在搜索房间…";
                _lastWaitStatus = g.net.status;
                SetWaitingSub("正在局域网内寻找主机…\n请确认两台设备连的是同一个 Wi-Fi / 路由器\n本机角色：" + CharacterDef.Get(g.selectedCharacter).name);
            }
        }

        public void HideWaiting()
        {
            if (waitingRoot != null) waitingRoot.SetActive(false);
        }

        // ---------- 角色选择 ----------
        void BuildSelect(Font font)
        {
            selectRoot = new GameObject("Select");
            selectRoot.transform.SetParent(canvas.transform, false);
            SetFullStretch(selectRoot);
            var selCanvas = selectRoot.AddComponent<Canvas>();
            selCanvas.overrideSorting = false;
            selectRoot.AddComponent<GraphicRaycaster>();
            // 背景：整屏背景图（stretch 铺满）+ 深棕遮罩
            var selSky = V4("bg_full_menu_wide");
            var selBg = new GameObject("SelBg").AddComponent<Image>();
            selBg.transform.SetParent(selectRoot.transform, false);
            if (selSky != null) selBg.sprite = selSky;
            else selBg.color = new Color(0.10f, 0.13f, 0.22f);
            selBg.raycastTarget = false;
            {
                var rt = (RectTransform)selBg.transform;
                rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
                rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            }
            // 深棕遮罩
            var overlay = new GameObject("Overlay").AddComponent<Image>();
            overlay.transform.SetParent(selectRoot.transform, false);
            overlay.color = new Color(0.16f, 0.11f, 0.07f, 0.55f);
            overlay.raycastTarget = false;
            SetFullStretch(overlay.gameObject);
            selectRoot.SetActive(false);

            // 标题牌匾 320×106 @(110,30)，文字「选择角色」34 号
            var plaqueSpr = Ui2("plaque_title");
            GameObject plaque = null;
            if (plaqueSpr != null)
            {
                plaque = new GameObject("TitlePlaque");
                plaque.transform.SetParent(selectRoot.transform, false);
                var pi = plaque.AddComponent<Image>();
                pi.sprite = plaqueSpr; pi.type = Image.Type.Simple;
                pi.raycastTarget = false;
                var prt = plaque.GetComponent<RectTransform>();
                prt.anchorMin = new Vector2(0.5f, 1f); prt.anchorMax = new Vector2(0.5f, 1f);
                prt.pivot = new Vector2(0.5f, 1f);
                prt.anchoredPosition = new Vector2(0, -30);
                prt.sizeDelta = new Vector2(320, 106);
            }
            var titleParent = plaque != null ? plaque : selectRoot;
            var title = MakeText(titleParent, "选择角色", font, 34, Vector2.zero, TextAnchor.MiddleCenter);
            title.color = new Color(0.14f, 0.07f, 0.035f);
            title.fontStyle = FontStyle.Bold;
            {
                var rt = (RectTransform)title.transform;
                rt.anchorMin = new Vector2(0.5f, 0.5f); rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = Vector2.zero;
                rt.sizeDelta = new Vector2(300, 60);
            }

            // 返回小钮 48×48 @(20,20)
            var backSpr = V5("back_btn") ?? Ui2("icon_arrow_left");
            if (backSpr != null)
            {
                var backGo = new GameObject("BackBtn");
                backGo.transform.SetParent(selectRoot.transform, false);
                var backImg = backGo.AddComponent<Image>();
                backImg.sprite = backSpr;
                var backBtn = backGo.AddComponent<Button>();
                backBtn.targetGraphic = backImg;
                backBtn.onClick.AddListener(() => ShowMenu());
                var brt = backGo.GetComponent<RectTransform>();
                brt.anchorMin = new Vector2(0f, 1f); brt.anchorMax = new Vector2(0f, 1f);
                brt.pivot = new Vector2(0f, 1f);
                brt.anchoredPosition = new Vector2(20, -20);
                brt.sizeDelta = new Vector2(48, 48);
            }

            // 四名角色卡（240×204，水平居中：两卡中心 ±132，y=180/404）
            float[] cardCx = { -132f, 132f };
            float[] cardY = { 180f, 404f };
            selectedCards = new List<GameObject>();
            highlightFrames = new List<GameObject>();
            selectLocks = new List<GameObject>();
            selectPortraits = new List<RawImage>();
            selectNames = new List<Text>();
            selectDescs = new List<Text>();
            selectPassiveIcons = new List<Image>();
            selectSelBadges = new List<GameObject>();
            var charCardSpr = V5("char_card");
            var charCardSelSpr = V5("char_card_selected");
            var lockIconSpr = Ui2("icon_lock");
            for (int i = 0; i < CharacterDef.All.Length; i++)
            {
                var c = CharacterDef.All[i];
                var captured = c;
                var card = new GameObject("Card" + i);
                card.transform.SetParent(selectRoot.transform, false);
                var cardImg = card.AddComponent<Image>();
                if (charCardSpr != null) { cardImg.sprite = charCardSpr; cardImg.type = Image.Type.Simple; }
                else cardImg.color = new Color(0.96f, 0.90f, 0.78f);
                {
                    var crt = (RectTransform)card.transform;
                    // 水平中心锚（宽屏下也居中），垂直顶锚
                    crt.anchorMin = new Vector2(0.5f, 1f); crt.anchorMax = new Vector2(0.5f, 1f);
                    crt.pivot = new Vector2(0.5f, 1f);
                    crt.anchoredPosition = new Vector2(cardCx[i % 2], -cardY[i / 2]);
                    crt.sizeDelta = new Vector2(240, 204);
                }
                selectedCards.Add(card);
                var btn = card.AddComponent<Button>();
                btn.targetGraphic = cardImg;
                // 选中态：换「角色卡_选中」底图（金环）；未解锁角色点击给提示、不可选中
                btn.onClick.AddListener(() => {
                    if (!CharacterUnlocked(captured.id)) {
                        ShowSelectMsg("「" + captured.name + "」尚未解锁 · 请在旅人商店花费金币解锁");
                        return;
                    }
                    pendingCharacter = captured.id;
                    ShowSelectMsg("");
                    HighlightSelectedCard();
                });

                // 立绘 96 高水平居中（去掉凹槽底块，直接显示在卡上）
                var tex = PortraitTex(c.id);
                if (tex != null)
                {
                    var portraitGo = new GameObject("Portrait");
                    portraitGo.transform.SetParent(card.transform, false);
                    var raw = portraitGo.AddComponent<RawImage>();
                    raw.texture = tex;
                    var prt = portraitGo.GetComponent<RectTransform>();
                    prt.anchorMin = new Vector2(0.5f, 1f); prt.anchorMax = new Vector2(0.5f, 1f);
                    prt.pivot = new Vector2(0.5f, 1f);
                    float displayH = 116f;
                    float displayW = displayH * tex.width / tex.height;
                    // 立绘水平微调：岚持弓，弓身向右伸出一大截，人物重心偏左 → 右移让身体正对下方的名字；
                    // 其余三名按头部中线做小幅校正，四个立绘都能对准名字中心。
                    float portraitDx = c.id == CharacterId.Lan ? 19f : c.id == CharacterId.Mei ? 5f : c.id == CharacterId.Yan ? 3f : 3f;
                    prt.anchoredPosition = new Vector2(portraitDx, -10); // 立绘顶部 y=10
                    prt.sizeDelta = new Vector2(displayW, displayH);
                    selectPortraits.Add(raw);
                }
                else selectPortraits.Add(null);

                // 角色名 22 号水平居中（立绘下方 y=140，不与立绘重叠）
                var nameText = MakeText(card, c.name, font, 22, Vector2.zero, TextAnchor.MiddleCenter);
                nameText.color = new Color(0.14f, 0.07f, 0.035f);
                nameText.fontStyle = FontStyle.Bold;
                {
                    var nrt = (RectTransform)nameText.transform;
                    nrt.anchorMin = new Vector2(0.5f, 1f); nrt.anchorMax = new Vector2(0.5f, 1f);
                    nrt.pivot = new Vector2(0.5f, 0.5f);
                    nrt.anchoredPosition = new Vector2(0, -140);
                    nrt.sizeDelta = new Vector2(160, 32);
                }
                selectNames.Add(nameText);

                // 被动徽章 20×20 @(26,176) + 被动文字 12 号 @(52,176)
                string passiveIcon = c.id == CharacterId.Lan ? "icon_bird"
                                   : c.id == CharacterId.Mei ? "icon_flame_badge"
                                   : c.id == CharacterId.Yan ? "icon_shield"
                                   : "icon_gem";
                var pIcon = Ui2(passiveIcon) ?? UiSprite(passiveIcon);
                if (pIcon != null)
                {
                    var pGo = new GameObject("PassiveIcon");
                    pGo.transform.SetParent(card.transform, false);
                    var pImg = pGo.AddComponent<Image>();
                    pImg.sprite = pIcon; pImg.raycastTarget = false;
                    var prt2 = pGo.GetComponent<RectTransform>();
                    prt2.anchorMin = new Vector2(0.5f, 1f); prt2.anchorMax = new Vector2(0.5f, 1f);
                    prt2.pivot = new Vector2(0.5f, 0.5f);
                    prt2.anchoredPosition = new Vector2(-64, -176); // 徽章在文字左侧，整体居中偏左
                    prt2.sizeDelta = new Vector2(20, 20);
                    selectPassiveIcons.Add(pImg);
                }
                else selectPassiveIcons.Add(null);
                string passiveShort = c.id == CharacterId.Lan ? "移速 +12%"
                                    : c.id == CharacterId.Mei ? "箭矢燃烧 · 生命 -15%"
                                    : c.id == CharacterId.Yan ? "减伤 20% · 护盾 +30%"
                                    : "闪避 30% · 护盾归零";
                var descText = MakeText(card, passiveShort, font, 12, Vector2.zero, TextAnchor.MiddleCenter);
                descText.color = new Color(0.35f, 0.23f, 0.14f);
                descText.horizontalOverflow = HorizontalWrapMode.Overflow;
                {
                    var drt = (RectTransform)descText.transform;
                    drt.anchorMin = new Vector2(0.5f, 1f); drt.anchorMax = new Vector2(0.5f, 1f);
                    drt.pivot = new Vector2(0.5f, 0.5f);
                    drt.anchoredPosition = new Vector2(10, -176);
                    drt.sizeDelta = new Vector2(168, 18);
                }
                selectDescs.Add(descText);

                // 「已选择」角标（右上角，选中时显示）
                var badgeGo = new GameObject("SelectedBadge");
                badgeGo.transform.SetParent(card.transform, false);
                var badgeImg = badgeGo.AddComponent<Image>();
                var badgeSpr = Ui2("btn_primary");
                if (badgeSpr != null) { badgeImg.sprite = badgeSpr; badgeImg.type = Image.Type.Sliced; }
                else badgeImg.color = BtnOrange;
                badgeImg.raycastTarget = false;
                {
                    var brt = (RectTransform)badgeGo.transform;
                    brt.anchorMin = new Vector2(1f, 1f); brt.anchorMax = new Vector2(1f, 1f);
                    brt.pivot = new Vector2(1f, 1f);
                    brt.anchoredPosition = new Vector2(-6, -6);
                    brt.sizeDelta = new Vector2(52, 22);
                }
                var badgeText = MakeText(badgeGo, "已选择", font, 11, Vector2.zero, TextAnchor.MiddleCenter);
                badgeText.color = new Color(0.18f, 0.09f, 0.04f);
                badgeText.fontStyle = FontStyle.Bold;
                badgeGo.SetActive(false);
                selectSelBadges.Add(badgeGo);

                // 未解锁遮罩：灰化 + 锁图标 + 提示（盖在卡片内容之上，不拦截点击）
                var lockGo = new GameObject("LockVeil");
                lockGo.transform.SetParent(card.transform, false);
                var lockImg = lockGo.AddComponent<Image>();
                lockImg.color = new Color(0.10f, 0.08f, 0.06f, 0.52f);
                lockImg.raycastTarget = false;
                SetFullStretch(lockGo);
                if (lockIconSpr != null)
                {
                    var liGo = new GameObject("LockIcon");
                    liGo.transform.SetParent(lockGo.transform, false);
                    var liImg = liGo.AddComponent<Image>();
                    liImg.sprite = lockIconSpr;
                    liImg.raycastTarget = false;
                    var lirt = liGo.GetComponent<RectTransform>();
                    lirt.anchorMin = new Vector2(0.5f, 0.5f); lirt.anchorMax = new Vector2(0.5f, 0.5f);
                    lirt.pivot = new Vector2(0.5f, 0.5f);
                    lirt.anchoredPosition = new Vector2(0, 34); // 立绘区中心（卡片中心往上 34）
                    lirt.sizeDelta = new Vector2(40, 40);
                }
                var lkText = MakeText(lockGo, "未解锁", font, 20, Vector2.zero, TextAnchor.MiddleCenter);
                lkText.color = new Color(0.98f, 0.92f, 0.80f);
                lkText.fontStyle = FontStyle.Bold;
                {
                    var lrt = (RectTransform)lkText.transform;
                    lrt.anchorMin = new Vector2(0.5f, 0.5f); lrt.anchorMax = new Vector2(0.5f, 0.5f);
                    lrt.anchoredPosition = new Vector2(0, -30); // 卡片名位置
                    lrt.sizeDelta = new Vector2(200, 28);
                }
                lockGo.SetActive(false);
                selectLocks.Add(lockGo);
            }
            // 初始刷新：锁定态 + 选中高亮（默认岚）
            RefreshSelectStates();

            // 锁定提示信息（按钮下方）
            selectMsgText = MakeText(selectRoot, "", font, 13, Vector2.zero, TextAnchor.MiddleCenter);
            selectMsgText.color = new Color(0.98f, 0.80f, 0.45f);
            {
                var rt = (RectTransform)selectMsgText.transform;
                rt.anchorMin = new Vector2(0.5f, 1f); rt.anchorMax = new Vector2(0.5f, 1f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = new Vector2(0, -728);
                rt.sizeDelta = new Vector2(480, 22);
            }

            // 确认/返回按钮（水平居中：两按钮中心 ±110，y=650）
            var confirmBtn = MakeButton(selectRoot, "确认", font, Vector2.zero, new Vector2(200, 56), BtnOrangeDark, () => OnSelectCharacter(pendingCharacter));
            {
                var rt = (RectTransform)confirmBtn.transform;
                rt.anchorMin = new Vector2(0.5f, 1f); rt.anchorMax = new Vector2(0.5f, 1f);
                rt.pivot = new Vector2(0.5f, 1f);
                rt.anchoredPosition = new Vector2(-110, -650);
            }
            var backBtn2 = MakeButton(selectRoot, "返回", font, Vector2.zero, new Vector2(200, 56), BtnGray, () => ShowMenu());
            {
                var rt = (RectTransform)backBtn2.transform;
                rt.anchorMin = new Vector2(0.5f, 1f); rt.anchorMax = new Vector2(0.5f, 1f);
                rt.pivot = new Vector2(0.5f, 1f);
                rt.anchoredPosition = new Vector2(110, -650);
            }
            // 底部提示 12 号 @(270,790)
            var tipText = MakeText(selectRoot, "未解锁角色可在旅人商店用金币解锁", font, 12, Vector2.zero, TextAnchor.MiddleCenter);
            tipText.color = new Color(0.78f, 0.66f, 0.51f);
            {
                var rt = (RectTransform)tipText.transform;
                rt.anchorMin = new Vector2(0.5f, 1f); rt.anchorMax = new Vector2(0.5f, 1f);
                rt.pivot = new Vector2(0.5f, 1f);
                rt.anchoredPosition = new Vector2(0, -790);
                rt.sizeDelta = new Vector2(400, 20);
            }
        }

        List<GameObject> selectedCards;   // 角色卡对象
        List<GameObject> highlightFrames; // 各卡的选中高亮框（顺序与 selectedCards 一致）
        List<GameObject> selectLocks;     // 未解锁遮罩（顺序与 selectedCards 一致）
        List<RawImage> selectPortraits;   // 立绘（未解锁时灰化）
        List<Text> selectNames;           // 角色名（未解锁时灰化）
        List<Text> selectDescs;           // 被动文字（未解锁时灰化）
        List<Image> selectPassiveIcons;   // 被动图标（未解锁时灰化）
        List<GameObject> selectSelBadges; // 「已选择」角标
        Text selectMsgText;
        CharacterId pendingCharacter = CharacterId.Lan;

        // 角色解锁状态：岚默认解锁；其余在旅人商店每花 500 金币解锁一个（梅→砚→影，CharUnlockMask 位掩码）。
        // 兼容老存档：CharAllUnlocked=1（以前一次解锁全部）或管理员 → 仍视为全部解锁。
        bool CharacterUnlocked(CharacterId id)
        {
            if (id == CharacterId.Lan) return true;
            if (UserPrefs.GetInt("CharAllUnlocked", 0) == 1) return true;
            int bit = id == CharacterId.Mei ? 1 : id == CharacterId.Yan ? 2 : 4;
            return (UserPrefs.GetInt("CharUnlockMask", 0) & bit) != 0;
        }

        // 下一个尚未解锁的角色（梅 → 砚 → 影）；都解锁了返回 Lan
        CharacterId NextLockedCharacter()
        {
            if (!CharacterUnlocked(CharacterId.Mei)) return CharacterId.Mei;
            if (!CharacterUnlocked(CharacterId.Yan)) return CharacterId.Yan;
            if (!CharacterUnlocked(CharacterId.Ying)) return CharacterId.Ying;
            return CharacterId.Lan;
        }
        // 显示角色选择页提示（空串则隐藏）
        void ShowSelectMsg(string msg)
        {
            if (selectMsgText != null) selectMsgText.text = msg;
        }

        // 刷新角色选择页：锁定态灰化 + 选中高亮
        void RefreshSelectStates()
        {
            if (selectedCards == null) return;
            // 若当前选中角色被锁（脏存档），回落到岚
            if (!CharacterUnlocked(pendingCharacter)) pendingCharacter = CharacterId.Lan;
            for (int i = 0; i < selectedCards.Count; i++)
            {
                var c = selectedCards[i];
                if (c == null) continue;
                var def = CharacterDef.All[i];
                bool unlocked = CharacterUnlocked(def.id);
                if (i < selectLocks.Count && selectLocks[i] != null) selectLocks[i].SetActive(!unlocked);
                // 未解锁：立绘/名字/被动图标/文字全部灰化
                Color tint = unlocked ? Color.white : new Color(0.42f, 0.42f, 0.42f, 1f);
                if (i < selectPortraits.Count && selectPortraits[i] != null) selectPortraits[i].color = tint;
                if (i < selectNames.Count && selectNames[i] != null)
                    selectNames[i].color = unlocked ? new Color(0.14f, 0.07f, 0.035f) : new Color(0.45f, 0.43f, 0.40f);
                if (i < selectDescs.Count && selectDescs[i] != null)
                    selectDescs[i].color = unlocked ? new Color(0.35f, 0.23f, 0.14f) : new Color(0.48f, 0.46f, 0.42f);
                if (i < selectPassiveIcons.Count && selectPassiveIcons[i] != null)
                    selectPassiveIcons[i].color = unlocked ? Color.white : new Color(0.55f, 0.55f, 0.55f, 1f);
                // 未解锁卡片整体压暗（背景图也灰）
                var img = c.GetComponent<Image>();
                if (img != null) img.color = unlocked ? Color.white : new Color(0.70f, 0.70f, 0.70f, 1f);
                // 按钮保持可点（点击时给“未解锁”提示，不选中）
            }
            HighlightSelectedCard();
        }

        void HighlightSelectedCard()
        {
            // 选中态：换「角色卡_选中」底图（金环）+ 右上「已选择」角标
            var selSpr = V5("char_card_selected");
            var normSpr = V5("char_card");
            for (int i = 0; i < selectedCards.Count; i++)
            {
                var c = selectedCards[i];
                if (c == null) continue;
                bool isSel = i < CharacterDef.All.Length && CharacterDef.All[i].id == pendingCharacter
                             && CharacterUnlocked(pendingCharacter);
                var img = c.GetComponent<Image>();
                if (img != null)
                {
                    img.sprite = (isSel && selSpr != null) ? selSpr : normSpr;
                    img.type = Image.Type.Simple;
                }
                if (i < selectSelBadges.Count && selectSelBadges[i] != null)
                    selectSelBadges[i].SetActive(isSel);
            }
        }

        void OnSelectCharacter(CharacterId id)
        {
            // 记录所选角色，跳转关卡选择（设计说明：角色选择"确认"→ 关卡选择）
            Game.Instance.selectedCharacter = id;
            Game.Instance.BuildWorldIfNeeded();
            ShowLevelSelect();
        }

        System.Collections.IEnumerator StartAfterLoading(GameMode m)
        {
            yield return new WaitForSecondsRealtime(0.6f);
            Game.Instance.StartRun(m);
            // 彻底清掉可能残留的 TAB 面板/加载页状态，并强制恢复正常 timeScale（无需按 Esc）
            if (tabPanel != null && tabPanel.activeSelf) SetTabPanel(false);
            if (loadingRoot != null) loadingRoot.SetActive(false);
            Time.timeScale = 1f;
            ShowHud();
            Time.timeScale = 1f;
        }

        public void ShowSelect()
        {
            GameFlow.Enter(GamePhase.CharacterSelect, "ShowSelect");
            HideAllPages();
            PlayMusic(MusicManager.Menu);
            selectRoot.SetActive(true);
            // 每次进入都按最新解锁状态刷新（商城解锁后回来立即生效）
            RefreshSelectStates();
            ShowSelectMsg("");
        }
        void BuildLevelSelect(Font font)
        {
            levelSelectRoot = new GameObject("LevelSelect");
            levelSelectRoot.transform.SetParent(canvas.transform, false);
            SetFullStretch(levelSelectRoot);
            // 背景：整屏背景图（stretch 铺满）+ 深棕遮罩
            var lvlSky = V4("bg_full_menu_wide");
            var lvlBg = new GameObject("LvlBg").AddComponent<Image>();
            lvlBg.transform.SetParent(levelSelectRoot.transform, false);
            if (lvlSky != null) lvlBg.sprite = lvlSky;
            else lvlBg.color = new Color(0.10f, 0.07f, 0.05f);
            lvlBg.raycastTarget = false;
            {
                var rt = (RectTransform)lvlBg.transform;
                rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
                rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            }
            var bgMask = new GameObject("BgMask").AddComponent<Image>();
            bgMask.transform.SetParent(levelSelectRoot.transform, false);
            bgMask.color = new Color(0.10f, 0.07f, 0.055f, 0.55f);
            bgMask.raycastTarget = false;
            SetFullStretch(bgMask.gameObject);
            levelSelectRoot.SetActive(false);

            // 主标题牌匾 320×106 @(110,26)，文字「选择关卡」34 号
            var plaqueSpr = Ui2("plaque_title");
            GameObject plaque = null;
            if (plaqueSpr != null)
            {
                plaque = new GameObject("TitlePlaque");
                plaque.transform.SetParent(levelSelectRoot.transform, false);
                var pi = plaque.AddComponent<Image>();
                pi.sprite = plaqueSpr; pi.type = Image.Type.Simple;
                pi.raycastTarget = false;
                var prt = plaque.GetComponent<RectTransform>();
                prt.anchorMin = new Vector2(0.5f, 1f); prt.anchorMax = new Vector2(0.5f, 1f);
                prt.pivot = new Vector2(0.5f, 1f);
                prt.anchoredPosition = new Vector2(0, -26);
                prt.sizeDelta = new Vector2(320, 106);
            }
            var titleParent = plaque != null ? plaque : levelSelectRoot;
            var title = MakeText(titleParent, "选择关卡", font, 34, Vector2.zero, TextAnchor.MiddleCenter);
            title.color = new Color(0.14f, 0.07f, 0.035f);
            title.fontStyle = FontStyle.Bold;
            {
                var rt = (RectTransform)title.transform;
                rt.anchorMin = new Vector2(0.5f, 0.5f); rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = Vector2.zero;
                rt.sizeDelta = new Vector2(300, 60);
            }

            // 普通用户没有「解锁全部」入口：关卡只能按通关进度逐关解锁（管理员账号由 UserPrefs 返回全解锁）

            // 关卡数据
            string[] levelName = { "雾隐山道", "灼阳戈壁", "暮焰古墟", "幽晦深窟", "熔火圣殿" };
            string[] levelDesc = {
                "山道幽深，秋意渐浓，适合新手指引",
                "烈日黄沙，沙暴横行，注意走位",
                "残阳古墟，余烬未熄，火焰敌人出没",
                "黑暗洞窟，视野受限，谨慎前行",
                "熔岩圣殿，高热门槛，强者挑战",
            };
            string[] thumbs = { "thumb_mountain", "thumb_desert", "thumb_ruin", "thumb_cave", "thumb_volcano" };
            int[] stars = { 3, 3, 2, 0, 0 };

            // 解锁状态：按当前登录账号的通关进度（UnlockedLevel）；管理员由 UserPrefs 返回全解锁
            int unlocked = UserPrefs.GetInt("UnlockedLevel", 1);
            if (unlocked < 1) unlocked = 1;
            if (unlocked > GameConfig.LevelCount) unlocked = GameConfig.LevelCount;

            // 5 张 V4 卡片（464×104，x=38，y=176 起步进 116）
            for (int i = 0; i < 5; i++)
            {
                int lv = i + 1;
                bool isUnlocked = lv <= unlocked;
                float topY = -176f - i * 116f;
                var capturedLv = lv;

                // 卡片底板（V4 素材：可进入/锁定换材质）
                var card = MakePanel(levelSelectRoot, Vector2.zero, new Vector2(464, 104), Color.white);
                {
                    var crt = (RectTransform)card.transform;
                    crt.anchorMin = new Vector2(0.5f, 1f); crt.anchorMax = new Vector2(0.5f, 1f);
                    crt.pivot = new Vector2(0.5f, 1f);
                    crt.anchoredPosition = new Vector2(0, topY);
                }
                var cardImg = card.GetComponent<Image>();
                var cardSpr = V5(isUnlocked ? "level_card_open" : "level_card_locked");
                if (cardSpr != null) { cardImg.sprite = cardSpr; cardImg.type = Image.Type.Simple; } // 464×104 完整图，1:1 显示
                else cardImg.color = isUnlocked ? new Color(0.97f, 0.89f, 0.74f) : new Color(0.42f, 0.32f, 0.22f);

                // 缩略图框 84×84 @(10,10)
                var frameSpr = V5("thumb_frame");
                var thumbSpr = LevelSprite(thumbs[i]);
                if (thumbSpr != null)
                {
                    var fGo = new GameObject("ThumbFrame");
                    fGo.transform.SetParent(card.transform, false);
                    var fImg = fGo.AddComponent<Image>();
                    if (frameSpr != null) fImg.sprite = frameSpr;
                    fImg.raycastTarget = false;
                    var frt = fGo.GetComponent<RectTransform>();
                    frt.anchorMin = new Vector2(0f, 1f); frt.anchorMax = new Vector2(0f, 1f);
                    frt.pivot = new Vector2(0f, 1f);
                    frt.anchoredPosition = new Vector2(10, -10);
                    frt.sizeDelta = new Vector2(84, 84);
                    // 缩略图 76×76 @(14,14)
                    var tGo = new GameObject("Thumb");
                    tGo.transform.SetParent(card.transform, false);
                    var tImg = tGo.AddComponent<Image>();
                    tImg.sprite = thumbSpr;
                    tImg.raycastTarget = false;
                    var trt = tGo.GetComponent<RectTransform>();
                    trt.anchorMin = new Vector2(0f, 1f); trt.anchorMax = new Vector2(0f, 1f);
                    trt.pivot = new Vector2(0f, 1f);
                    trt.anchoredPosition = new Vector2(14, -14);
                    trt.sizeDelta = new Vector2(76, 76);
                }

                // 序号牌 42×20 @(10,74)
                var numSpr = V5("num_plaque");
                var badge = new GameObject("NumPlaque");
                badge.transform.SetParent(card.transform, false);
                var bImg = badge.AddComponent<Image>();
                if (numSpr != null) bImg.sprite = numSpr;
                else bImg.color = new Color(0.85f, 0.65f, 0.20f);
                bImg.raycastTarget = false;
                var brt = badge.GetComponent<RectTransform>();
                brt.anchorMin = new Vector2(0f, 1f); brt.anchorMax = new Vector2(0f, 1f);
                brt.pivot = new Vector2(0f, 1f);
                brt.anchoredPosition = new Vector2(10, -74);
                brt.sizeDelta = new Vector2(42, 20);
                var badgeText = MakeText(badge, "1-" + lv, font, 12, Vector2.zero, TextAnchor.MiddleCenter);
                badgeText.color = Color.white;

                // 关卡名 18 号 @(112,18) —— 上移，与缩略图同行
                var nameText = MakeText(card, levelName[i], font, 18, Vector2.zero, TextAnchor.MiddleLeft);
                nameText.color = isUnlocked ? new Color(0.15f, 0.09f, 0.05f) : new Color(0.35f, 0.23f, 0.14f); // #5A3A24
                nameText.fontStyle = FontStyle.Bold;
                {
                    var nrt = (RectTransform)nameText.transform;
                    nrt.anchorMin = new Vector2(0f, 1f); nrt.anchorMax = new Vector2(0f, 1f);
                    nrt.pivot = new Vector2(0f, 1f);
                    nrt.anchoredPosition = new Vector2(112, -18);
                    nrt.sizeDelta = new Vector2(200, 28);
                }

                // 简介 12 号 @(112,54) 宽 300 单行 —— 上移，去掉星星占位
                var descText = MakeText(card, levelDesc[i], font, 12, Vector2.zero, TextAnchor.MiddleLeft);
                descText.color = isUnlocked ? new Color(0.35f, 0.23f, 0.14f) : new Color(0.30f, 0.24f, 0.18f);
                descText.horizontalOverflow = HorizontalWrapMode.Overflow;
                descText.verticalOverflow = VerticalWrapMode.Overflow;
                {
                    var drt = (RectTransform)descText.transform;
                    drt.anchorMin = new Vector2(0f, 1f); drt.anchorMax = new Vector2(0f, 1f);
                    drt.pivot = new Vector2(0f, 1f);
                    drt.anchoredPosition = new Vector2(112, -54);
                    drt.sizeDelta = new Vector2(300, 18);
                }

                if (isUnlocked)
                {
                    var btn = card.AddComponent<Button>();
                    btn.targetGraphic = cardImg;
                    btn.onClick.AddListener(() => {
                        Game.Instance.startWave = (capturedLv - 1) * GameConfig.WavesPerLevel + 1;
                        Game.Instance.BuildWorldIfNeeded();
                        ShowLoading();
                        StartCoroutine(StartAfterLoading(GameMode.Single));
                    });
                }
                else
                {
                    // 挂锁 28×28 @(416,38)
                    var lockSpr = Ui2("icon_lock") ?? LevelSprite("icon_lock");
                    if (lockSpr != null)
                    {
                        var lockGo = new GameObject("Lock");
                        lockGo.transform.SetParent(card.transform, false);
                        var lImg = lockGo.AddComponent<Image>();
                        lImg.sprite = lockSpr;
                        lImg.raycastTarget = false;
                        var lrt = lockGo.GetComponent<RectTransform>();
                        lrt.anchorMin = new Vector2(0f, 1f); lrt.anchorMax = new Vector2(0f, 1f);
                        lrt.pivot = new Vector2(0f, 1f);
                        lrt.anchoredPosition = new Vector2(416, -38);
                        lrt.sizeDelta = new Vector2(28, 28);
                    }
                }
            }

            // 返回按钮 200×56 @(170,828)
            var backBtn = MakeButton(levelSelectRoot, "返回", font, Vector2.zero, new Vector2(200, 56), BtnGray, () => ShowMenu());
            {
                var brt = (RectTransform)backBtn.transform;
                brt.anchorMin = new Vector2(0.5f, 0f); brt.anchorMax = new Vector2(0.5f, 0f);
                brt.pivot = new Vector2(0.5f, 0f);
                brt.anchoredPosition = new Vector2(0, 960f - 828f - 56f);
            }
        }

        // 装饰（锚顶，x 为屏幕坐标）
        void AddDecorAt(GameObject parent, Sprite sp, Vector2 pos, Vector2 size, bool anchorTop)
        {
            var go = new GameObject("Decor");
            go.transform.SetParent(parent.transform, false);
            var img = go.AddComponent<Image>();
            img.sprite = sp;
            img.raycastTarget = false;
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f); rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(pos.x - 270f, -pos.y);
            rt.sizeDelta = size;
        }

        // 卡片内图标（相对卡左上角锚点定位）
        void AddCardIcon(GameObject card, string iconKey, Vector2 posFromTopLeft, Vector2 size)
        {
            var sp = Ui2(iconKey) ?? LevelSprite(iconKey) ?? UiSprite(iconKey);
            if (sp == null) return;
            var go = new GameObject("CardIcon");
            go.transform.SetParent(card.transform, false);
            var img = go.AddComponent<Image>();
            img.sprite = sp;
            img.raycastTarget = false;
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(posFromTopLeft.x, -posFromTopLeft.y);
            rt.sizeDelta = size;
        }

        // 卡片内图标（锚左中：x 从卡左缘起，y 为距卡中心的偏移，向上为正）
        void AddCardIconBottom(GameObject card, string iconKey, Vector2 pos, Vector2 size)
        {
            var sp = Ui2(iconKey) ?? LevelSprite(iconKey) ?? UiSprite(iconKey);
            if (sp == null) return;
            var go = new GameObject("CardIcon");
            go.transform.SetParent(card.transform, false);
            var img = go.AddComponent<Image>();
            img.sprite = sp;
            img.raycastTarget = false;
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 0.5f); rt.anchorMax = new Vector2(0f, 0.5f);
            rt.pivot = new Vector2(0f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        public void ShowLevelSelect()
        {
            GameFlow.Enter(GamePhase.LevelSelect, "ShowLevelSelect");
            // 每次进入都按当前登录账号的进度重建页面（刚解锁的新关卡 / 切换账号后立即生效）
            if (levelSelectRoot != null)
            {
                levelSelectRoot.SetActive(false);
                Destroy(levelSelectRoot);
                levelSelectRoot = null;
            }
            BuildLevelSelect(GetUIFont());
            HideAllPages();
            levelSelectRoot.SetActive(true);
            PlayMusic(MusicManager.Menu);
        }

        // 重建关卡选择页（ShowLevelSelect 已经会按当前账号进度重建）
        void RebuildLevelSelect()
        {
            ShowLevelSelect();
        }

        // ---------- 设置 ----------
        void BuildSettings(Font font)
        {
            settingsRoot = new GameObject("Settings");
            settingsRoot.transform.SetParent(canvas.transform, false);
            SetFullStretch(settingsRoot);
            settingsRoot.AddComponent<Image>().color = new Color(0.16f, 0.11f, 0.07f, 0f); // 透明占位（拦截点击）；背景由 AddPageBg 提供
            AddPageBg(settingsRoot, 0.30f);
            settingsRoot.SetActive(false);

            // 标题（顶锚，y=16）
            var title = MakeText(settingsRoot, Tr("设置", "Settings"), font, 34, Vector2.zero, TextAnchor.MiddleCenter);
            title.color = TextOnDark;
            title.fontStyle = FontStyle.Bold;
            AddShadow(title);
            {
                var rt = (RectTransform)title.transform;
                rt.anchorMin = new Vector2(0.5f, 1f); rt.anchorMax = new Vector2(0.5f, 1f);
                rt.pivot = new Vector2(0.5f, 1f);
                rt.anchoredPosition = new Vector2(0, -16);
                rt.sizeDelta = new Vector2(400, 52);
            }
            // 两侧菱形星饰（顶锚 y=70）
            var diamond = Ui2("decor_diamond");
            if (diamond != null)
            {
                AddDecor(settingsRoot, diamond, new Vector2(-150, -70), new Vector2(26, 26), true);
                AddDecor(settingsRoot, diamond, new Vector2(150, -70), new Vector2(26, 26), true);
            }

            // 五行设置项（顶锚，y 从 110 起步进 88，垂直居中）
            float y0 = 110f;
            float step = 88f;

            // 1. 音乐音量（可点击循环 0~100%，10% 一档，分别作用于 BGM）
            AddSettingRowV2(settingsRoot, font, "icon_note", Tr("音乐音量", "Music"), y0);
            MakeSettingSliderV2(settingsRoot, y0, true);

            // 2. 音效音量（同上，作用于音效 AudioSource）
            AddSettingRowV2(settingsRoot, font, "icon_speaker", Tr("音效音量", "Effects"), y0 + step);
            MakeSettingSliderV2(settingsRoot, y0 + step, false);

            // 3. 画质档位（低/中/高 → 实际 QualitySettings 档位）
            AddSettingRowV2(settingsRoot, font, "icon_gear", Tr("画质档位", "Quality"), y0 + step * 2);
            MakeQualitySegmentV2(settingsRoot, y0 + step * 2);

            // 4. 静音开关
            AddSettingRowV2(settingsRoot, font, "icon_speaker", Tr("静音开关", "Mute"), y0 + step * 3);
            MakeMuteToggleV2(settingsRoot, y0 + step * 3);

            // 5. 语言选项
            AddSettingRowV2(settingsRoot, font, "icon_globe", Tr("语言选项", "Language"), y0 + step * 4);
            MakeLangButtonV2(settingsRoot, y0 + step * 4);

            // 6. 分辨率选项（点击切换：1920×1080 / 1600×900 / 1366×768 / 1280×720 / 1024×768 / 960×540）
            AddSettingRowV2(settingsRoot, font, "icon_gear", Tr("分辨率", "Resolution"), y0 + step * 5);
            MakeResolutionButtonV2(settingsRoot, y0 + step * 5);

            // 7. 存档数据（数据模块演示：查看摘要 / 备份 / 还原 / 清空当前账号进度）
            AddSettingRowV2(settingsRoot, font, "icon_gear", Tr("存档数据", "Save Data"), y0 + step * 6);
            MakeSaveDataButtonV2(settingsRoot, y0 + step * 6);

            // 8. 框架信息（框架模块演示：状态机阶段 / 事件总线 / 模块清单 / 最近流程事件）
            AddSettingRowV2(settingsRoot, font, "icon_gear", Tr("框架信息", "Framework"), y0 + step * 7);
            MakeFrameworkButtonV2(settingsRoot, y0 + step * 7);
            MakeHotUpdateSmallButton(settingsRoot);
            MakeAdSmallButton(settingsRoot);
            MakePaymentSmallButton(settingsRoot);

            // 返回按钮（底部居中）
            var backBtn = MakeButton(settingsRoot, Tr("返回", "Back"), font, Vector2.zero, new Vector2(200, 52), BtnOrange, () => ShowMenu());
            {
                var rt = (RectTransform)backBtn.transform;
                rt.anchorMin = new Vector2(0.5f, 0f); rt.anchorMax = new Vector2(0.5f, 0f);
                rt.pivot = new Vector2(0.5f, 0f);
                rt.anchoredPosition = new Vector2(0, 60);
            }

            // 退出登录 / 切换账号
            var logoutBtn = MakeButton(settingsRoot, Tr("退出登录", "Log out"), font, Vector2.zero, new Vector2(200, 46), BtnGray, LogoutToLogin);
            {
                var rt = (RectTransform)logoutBtn.transform;
                rt.anchorMin = new Vector2(0.5f, 0f); rt.anchorMax = new Vector2(0.5f, 0f);
                rt.pivot = new Vector2(0.5f, 0f);
                rt.anchoredPosition = new Vector2(0, 124);
            }
        }

        // 设置行（顶锚体系：icon + label 从顶部 y 起）
        void AddSettingRowV2(GameObject parent, Font font, string iconKey, string label, float yFromTop)
        {
            var sp = Ui2(iconKey) ?? UiSprite(iconKey);
            if (sp != null)
            {
                var icGo = new GameObject("RowIcon");
                icGo.transform.SetParent(parent.transform, false);
                var icImg = icGo.AddComponent<Image>();
                icImg.sprite = sp; icImg.raycastTarget = false;
                var irt = icGo.GetComponent<RectTransform>();
                irt.anchorMin = new Vector2(0.5f, 1f); irt.anchorMax = new Vector2(0.5f, 1f);
                irt.pivot = new Vector2(0.5f, 0.5f);
                irt.anchoredPosition = new Vector2(-175, -yFromTop);
                irt.sizeDelta = new Vector2(36, 36);
            }
            var lt = MakeText(parent, label, font, 20, Vector2.zero, TextAnchor.MiddleLeft);
            lt.color = TextOnDark;
            AddShadow(lt);
            {
                var rt = (RectTransform)lt.transform;
                rt.anchorMin = new Vector2(0.5f, 1f); rt.anchorMax = new Vector2(0.5f, 1f);
                rt.pivot = new Vector2(0f, 0.5f);
                rt.anchoredPosition = new Vector2(-115, -yFromTop);
                rt.sizeDelta = new Vector2(160, 34);
            }
        }

        // 语言：0 简体中文 / 1 English（目前覆盖主菜单 + 设置页）
        static string Tr(string zh, string en) { return GameSettings.Language == 1 ? en : zh; }

        // 音乐音量 / 音效音量：点击循环 +10%（0%~100%），分别作用在 BGM 与音效的 AudioSource 上并保存
        void MakeSettingSliderV2(GameObject parent, float yFromTop, bool isMusic)
        {
            float initVal = isMusic ? GameSettings.MusicVolume : GameSettings.SfxVolume;
            var btn = MakeButton(parent, Mathf.RoundToInt(initVal * 100) + "%", font(), Vector2.zero, new Vector2(150, 44), new Color(0.96f, 0.92f, 0.82f), () => {});
            {
                var rt = (RectTransform)btn.transform;
                rt.anchorMin = new Vector2(0.5f, 1f); rt.anchorMax = new Vector2(0.5f, 1f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = new Vector2(90, -yFromTop);
            }
            var label = btn.GetComponentInChildren<Text>();
            btn.onClick.AddListener(() => {
                float cur = isMusic ? GameSettings.MusicVolume : GameSettings.SfxVolume;
                int pct = Mathf.RoundToInt(cur * 100f);
                int next = pct >= 100 ? 0 : pct + 10;       // 每次 +10%，满 100% 再点回到 0%
                if (isMusic) GameSettings.SaveMusic(next / 100f); else GameSettings.SaveSfx(next / 100f);
                if (label != null) label.text = next + "%";
            });
        }

        // 画质档位：低/中/高 → QualitySettings 的 Low(1) / High(3) / Ultra(5)；选中项高亮，立即生效并保存
        void MakeQualitySegmentV2(GameObject parent, float yFromTop)
        {
            string[] names = { Tr("低", "Low"), Tr("中", "Mid"), Tr("高", "High") };
            int[] levels = { 1, 3, 5 };
            int cur = GameSettings.Quality;
            int curIdx = cur >= 5 ? 2 : (cur >= 3 ? 1 : 0);
            for (int i = 0; i < 3; i++)
            {
                int captured = i;
                var seg = MakeButton(parent, names[i], font(), Vector2.zero, new Vector2(56, 44),
                    i == curIdx ? BtnOrange : new Color(0.96f, 0.92f, 0.82f),
                    () => { GameSettings.SaveQuality(levels[captured]); RebuildSettings(); });
                var rt = (RectTransform)seg.transform;
                rt.anchorMin = new Vector2(0.5f, 1f); rt.anchorMax = new Vector2(0.5f, 1f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = new Vector2(30 + i * 60, -yFromTop);
            }
        }

        // 静音开关：开 = 全局静音（AudioListener.volume=0），关 = 正常；不影响已保存的音乐/音效百分比
        void MakeMuteToggleV2(GameObject parent, float yFromTop)
        {
            var btn = MakeButton(parent, GameSettings.Muted ? Tr("开", "On") : Tr("关", "Off"), font(), Vector2.zero, new Vector2(100, 44),
                new Color(0.96f, 0.92f, 0.82f), () => {});
            {
                var rt = (RectTransform)btn.transform;
                rt.anchorMin = new Vector2(0.5f, 1f); rt.anchorMax = new Vector2(0.5f, 1f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = new Vector2(90, -yFromTop);
            }
            var label = btn.GetComponentInChildren<Text>();
            btn.onClick.AddListener(() => {
                GameSettings.ToggleMute();
                if (label != null) label.text = GameSettings.Muted ? Tr("开", "On") : Tr("关", "Off");
            });
        }

        // ===== 分辨率下拉框（适配游戏 UI 风格：深棕描边 + 奶油羊皮纸字段，选项用同款木质按钮 BtnOrange / 奶油按钮）=====
        GameObject resDropdown;
        static void AnchorTopCenter(RectTransform rt, float dx, float yFromTop, float w, float h)
        {
            rt.anchorMin = new Vector2(0.5f, 1f); rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(dx, -yFromTop);
            rt.sizeDelta = new Vector2(w, h);
        }

        void MakeResolutionButtonV2(GameObject parent, float yFromTop)
        {
            // 深棕描边外框 + 奶油内芯（与木牌/羊皮纸风格一致）
            var frame = MakePanel(parent, Vector2.zero, new Vector2(204f, 48f), new Color(0.23f, 0.13f, 0.07f, 1f));
            AnchorTopCenter((RectTransform)frame.transform, 82f, yFromTop, 204f, 48f);
            frame.GetComponent<Image>().raycastTarget = false;
            var box = MakePanel(parent, Vector2.zero, new Vector2(192f, 37f), new Color(0.96f, 0.91f, 0.80f, 1f));
            box.name = "ResolutionDropdown";
            AnchorTopCenter((RectTransform)box.transform, 82f, yFromTop, 192f, 37f);
            var img = box.GetComponent<Image>();
            img.raycastTarget = true;
            var btn = box.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(ToggleResolutionDropdown);
            var val = MakeText(box, GameSettings.ResolutionLabel(GameSettings.ResolutionIndex), font(), 17, Vector2.zero, TextAnchor.MiddleLeft);
            val.color = new Color(0.24f, 0.13f, 0.06f);
            val.fontStyle = FontStyle.Bold;
            val.raycastTarget = false;
            {
                var rt = (RectTransform)val.transform;
                rt.anchorMin = new Vector2(0f, 0f); rt.anchorMax = new Vector2(1f, 1f);
                rt.offsetMin = new Vector2(16f, 0f); rt.offsetMax = new Vector2(-32f, 0f);
            }
            var arrow = MakeText(box, "▾", font(), 17, Vector2.zero, TextAnchor.MiddleCenter);
            arrow.color = new Color(0.24f, 0.13f, 0.06f);
            arrow.fontStyle = FontStyle.Bold;
            arrow.raycastTarget = false;
            {
                var rt = (RectTransform)arrow.transform;
                rt.anchorMin = new Vector2(1f, 0f); rt.anchorMax = new Vector2(1f, 1f);
                rt.pivot = new Vector2(1f, 0.5f);
                rt.sizeDelta = new Vector2(26f, 37f);
                rt.anchoredPosition = new Vector2(-8f, 0f);
            }
        }

        void ToggleResolutionDropdown()
        {
            if (resDropdown != null) { Destroy(resDropdown); resDropdown = null; return; }
            OpenResolutionDropdown();
        }

        void CloseResolutionDropdown()
        {
            if (resDropdown != null) { Destroy(resDropdown); resDropdown = null; }
        }

        void OpenResolutionDropdown()
        {
            CloseResolutionDropdown();
            resDropdown = new GameObject("ResDropdown");
            resDropdown.transform.SetParent(settingsRoot.transform, false);
            SetFullStretch(resDropdown);
            var blocker = resDropdown.AddComponent<Image>();
            blocker.color = new Color(0f, 0f, 0f, 0f);
            blocker.raycastTarget = true;
            var bbtn = resDropdown.AddComponent<Button>();
            bbtn.transition = Selectable.Transition.None;
            bbtn.onClick.AddListener(CloseResolutionDropdown);

            int n = GameSettings.ResolutionCount;
            const float rowH = 38f, gap = 5f, pad = 8f, rowW = 186f, listW = 204f;
            float listH = n * rowH + (n - 1) * gap + pad * 2f;
            float rowTopY = 110f + 88f * 5f;
            float listTop = rowTopY + 26f + listH * 0.5f;
            // 深棕外框 + 奶油内板，和字段形成同款“描边卡片”风格
            var outline = MakePanel(resDropdown, Vector2.zero, new Vector2(listW, listH + 8f), new Color(0.23f, 0.13f, 0.07f, 1f));
            AnchorTopCenter((RectTransform)outline.transform, 82f, listTop + 2f, listW, listH + 8f);
            outline.GetComponent<Image>().raycastTarget = true;
            var list = MakePanel(resDropdown, Vector2.zero, new Vector2(listW - 8f, listH), new Color(0.87f, 0.79f, 0.63f, 1f));
            AnchorTopCenter((RectTransform)list.transform, 82f, listTop + 2f, listW - 8f, listH);
            list.GetComponent<Image>().raycastTarget = true;
            int cur = GameSettings.ResolutionIndex;
            for (int i = 0; i < n; i++)
            {
                int idx = i;
                bool sel = i == cur;
                float ry = listH * 0.5f - pad - rowH * 0.5f - i * (rowH + gap);
                // 与设置页其它按钮同一套木质按钮样式：当前项橙色木牌，其它奶油木牌
                var btn = MakeButton(list, GameSettings.ResolutionLabel(i), font(), new Vector2(0f, ry), new Vector2(rowW, rowH),
                    sel ? BtnOrange : new Color(0.96f, 0.91f, 0.80f, 1f),
                    () => { GameSettings.SaveResolution(idx); CloseResolutionDropdown(); RebuildSettings(); });
                var rt = (RectTransform)btn.transform;
                rt.anchorMin = new Vector2(0.5f, 0.5f); rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = new Vector2(0f, ry);
                rt.sizeDelta = new Vector2(rowW, rowH);
            }
        }

        // ===== 存档数据面板（数据模块）：摘要 + 备份 / 还原 / 清空进度 =====
        GameObject savePanel;
        Text saveSummaryText, saveMsgText;

        void MakeSaveDataButtonV2(GameObject parent, float yFromTop)
        {
            var btn = MakeButton(parent, Tr("查看 / 管理", "Manage"), font(), Vector2.zero, new Vector2(150f, 44f), new Color(0.96f, 0.92f, 0.82f, 1f), OpenSavePanel);
            var rt = (RectTransform)btn.transform;
            rt.anchorMin = new Vector2(0.5f, 1f); rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(90f, -yFromTop);
        }

        void CloseSavePanel()
        {
            if (savePanel != null) { Destroy(savePanel); savePanel = null; saveSummaryText = null; saveMsgText = null; }
        }

        Button MakeSaveAction(GameObject parent, string label, float x, float y, Color col, UnityEngine.Events.UnityAction cb)
        {
            var b = MakeButton(parent, label, font(), Vector2.zero, new Vector2(150f, 42f), col, cb);
            var rt = (RectTransform)b.transform;
            rt.anchorMin = new Vector2(0.5f, 0.5f); rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(150f, 42f);
            return b;
        }

        void RefreshSavePanel(string msg)
        {
            if (saveSummaryText != null) saveSummaryText.text = SaveSystem.Summary();
            if (saveMsgText != null) saveMsgText.text = msg;
        }

        void OpenSavePanel()
        {
            CloseSavePanel();
            savePanel = new GameObject("SavePanel");
            savePanel.transform.SetParent(settingsRoot.transform, false);
            SetFullStretch(savePanel);
            var dim = savePanel.AddComponent<Image>();
            dim.color = new Color(0.05f, 0.04f, 0.03f, 0.62f);
            dim.raycastTarget = true;
            const float ow = 700f, oh = 560f;
            var frame = MakePanel(savePanel, Vector2.zero, new Vector2(ow, oh), new Color(0.23f, 0.13f, 0.07f, 1f));
            frame.GetComponent<Image>().raycastTarget = true;
            var body = MakePanel(frame, Vector2.zero, new Vector2(ow - 14f, oh - 14f), new Color(0.955f, 0.905f, 0.79f, 1f));
            var title = MakeText(body, Tr("存档数据", "Save Data"), font(), 26, new Vector2(0f, (oh - 14f) * 0.5f - 42f), TextAnchor.MiddleCenter);
            title.color = new Color(0.24f, 0.13f, 0.06f);
            title.fontStyle = FontStyle.Bold;

            saveSummaryText = MakeText(body, SaveSystem.Summary(), font(), 15, Vector2.zero, TextAnchor.UpperLeft);
            saveSummaryText.color = new Color(0.22f, 0.12f, 0.06f);
            saveSummaryText.horizontalOverflow = HorizontalWrapMode.Wrap;
            saveSummaryText.verticalOverflow = VerticalWrapMode.Overflow;
            saveSummaryText.lineSpacing = 1.12f;
            {
                var rt = (RectTransform)saveSummaryText.transform;
                rt.anchorMin = new Vector2(0.5f, 0.5f); rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0f, 1f);
                rt.anchoredPosition = new Vector2(-(ow - 14f) * 0.5f + 36f, (oh - 14f) * 0.5f - 86f);
                rt.sizeDelta = new Vector2(ow - 14f - 72f, 320f);
            }
            saveMsgText = MakeText(body, "原子写入已启用：备份 → 还原 → 清空当前账号进度", font(), 16, new Vector2(0f, -oh * 0.5f + 136f), TextAnchor.MiddleCenter);
            saveMsgText.color = new Color(0.42f, 0.22f, 0.06f);
            saveMsgText.horizontalOverflow = HorizontalWrapMode.Wrap;
            {
                var rt = (RectTransform)saveMsgText.transform;
                rt.sizeDelta = new Vector2(ow - 70f, 28f);
            }
            float by = -oh * 0.5f + 62f;
            MakeSaveAction(body, Tr("备份存档", "Backup"), -240f, by, new Color(0.96f, 0.92f, 0.82f, 1f), () =>
            {
                string m; SaveSystem.Backup(out m); RefreshSavePanel(m);
            });
            MakeSaveAction(body, Tr("还原备份", "Restore"), -80f, by, new Color(0.96f, 0.92f, 0.82f, 1f), () =>
            {
                string m; SaveSystem.RestoreBackup(out m); RefreshSavePanel(m);
            });
            MakeSaveAction(body, Tr("清空进度", "Reset"), 80f, by, new Color(0.96f, 0.78f, 0.55f, 1f), () =>
            {
                string m; SaveSystem.ResetCurrentProgress(out m); RefreshSavePanel(m);
            });
            MakeSaveAction(body, Tr("关闭", "Close"), 240f, by, new Color(0.96f, 0.92f, 0.82f, 1f), CloseSavePanel);
        }

        // ===== 框架信息面板（框架模块）：实时状态机阶段 + EventBus 计数 + 模块清单 + 最近流程事件 =====
        GameObject frameworkPanel;
        void MakeFrameworkButtonV2(GameObject parent, float yFromTop)
        {
            var btn = MakeButton(parent, Tr("查看架构", "Architecture"), font(), Vector2.zero, new Vector2(150f, 44f), new Color(0.96f, 0.92f, 0.82f, 1f), OpenFrameworkPanel);
            var rt = (RectTransform)btn.transform;
            rt.anchorMin = new Vector2(0.5f, 1f); rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(90f, -yFromTop);
        }

        void CloseFrameworkPanel()
        {
            if (frameworkPanel != null) { Destroy(frameworkPanel); frameworkPanel = null; }
        }

        void OpenFrameworkPanel()
        {
            CloseFrameworkPanel();
            ModuleRegistry.EnsureBooted();
            frameworkPanel = new GameObject("FrameworkPanel");
            frameworkPanel.transform.SetParent(settingsRoot.transform, false);
            SetFullStretch(frameworkPanel);
            var dim = frameworkPanel.AddComponent<Image>();
            dim.color = new Color(0.05f, 0.04f, 0.03f, 0.62f);
            dim.raycastTarget = true;
            const float ow = 820f, oh = 640f;
            var frame = MakePanel(frameworkPanel, Vector2.zero, new Vector2(ow, oh), new Color(0.23f, 0.13f, 0.07f, 1f));
            frame.GetComponent<Image>().raycastTarget = true;
            var body = MakePanel(frame, Vector2.zero, new Vector2(ow - 14f, oh - 14f), new Color(0.955f, 0.905f, 0.79f, 1f));
            var title = MakeText(body, Tr("框架 · 状态机 / 事件总线 / 模块", "Framework: State Machine / Event Bus / Modules"), font(), 24, new Vector2(0f, (oh - 14f) * 0.5f - 38f), TextAnchor.MiddleCenter);
            title.color = new Color(0.24f, 0.13f, 0.06f);
            title.fontStyle = FontStyle.Bold;
            var txt = MakeText(body, ModuleRegistry.Report(), font(), 15, Vector2.zero, TextAnchor.UpperLeft);
            txt.color = new Color(0.22f, 0.12f, 0.06f);
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.lineSpacing = 1.08f;
            {
                var rt = (RectTransform)txt.transform;
                rt.anchorMin = new Vector2(0.5f, 0.5f); rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0f, 1f);
                rt.anchoredPosition = new Vector2(-(ow - 14f) * 0.5f + 34f, (oh - 14f) * 0.5f - 78f);
                rt.sizeDelta = new Vector2(ow - 14f - 68f, 450f);
            }
            var close = MakeButton(body, Tr("关闭", "Close"), font(), new Vector2(0f, -oh * 0.5f + 48f), new Vector2(170f, 42f), new Color(0.96f, 0.92f, 0.82f, 1f), CloseFrameworkPanel);
        }

        // ===== 热更面板（热更模块）：显示内容版本/状态/更新源/热更目录，并提供“检查更新”按钮 =====
        GameObject hotUpdatePanel;
        void MakeHotUpdateSmallButton(GameObject parent)
        {
            // 设置页右上角小入口，不占 8 行设置项的位置
            var btn = MakeButton(parent, Tr("热更新", "Hot Update"), font(), Vector2.zero, new Vector2(150f, 44f), new Color(0.96f, 0.92f, 0.82f, 1f), OpenHotUpdatePanel);
            var rt = (RectTransform)btn.transform;
            rt.anchorMin = new Vector2(0.5f, 1f); rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(302f, -56f);
            rt.sizeDelta = new Vector2(150f, 44f);
        }

        void CloseHotUpdatePanel()
        {
            if (hotUpdatePanel != null) { Destroy(hotUpdatePanel); hotUpdatePanel = null; }
        }

        void OpenHotUpdatePanel()
        {
            CloseHotUpdatePanel();
            hotUpdatePanel = new GameObject("HotUpdatePanel");
            hotUpdatePanel.transform.SetParent(settingsRoot.transform, false);
            SetFullStretch(hotUpdatePanel);
            var dim = hotUpdatePanel.AddComponent<Image>();
            dim.color = new Color(0.05f, 0.04f, 0.03f, 0.62f);
            dim.raycastTarget = true;
            const float ow = 880f, oh = 660f;
            var frame = MakePanel(hotUpdatePanel, Vector2.zero, new Vector2(ow, oh), new Color(0.23f, 0.13f, 0.07f, 1f));
            frame.GetComponent<Image>().raycastTarget = true;
            var body = MakePanel(frame, Vector2.zero, new Vector2(ow - 14f, oh - 14f), new Color(0.955f, 0.905f, 0.79f, 1f));
            var title = MakeText(body, Tr("热更新 · GitHub Release 内容热更", "Hot Update · GitHub Release content patch"), font(), 24, new Vector2(0f, (oh - 14f) * 0.5f - 38f), TextAnchor.MiddleCenter);
            title.color = new Color(0.24f, 0.13f, 0.06f);
            title.fontStyle = FontStyle.Bold;
            var txt = MakeText(body, HotUpdateService.Report(), font(), 15, Vector2.zero, TextAnchor.UpperLeft);
            txt.color = new Color(0.22f, 0.12f, 0.06f);
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.lineSpacing = 1.1f;
            {
                var rt = (RectTransform)txt.transform;
                rt.anchorMin = new Vector2(0.5f, 0.5f); rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0f, 1f);
                rt.anchoredPosition = new Vector2(-(ow - 14f) * 0.5f + 34f, (oh - 14f) * 0.5f - 76f);
                rt.sizeDelta = new Vector2(ow - 14f - 68f, 470f);
            }
            var updater = txt.gameObject.AddComponent<HotUpdatePanelUpdater>();
            updater.text = txt;
            float by = -oh * 0.5f + 50f;
            var check = MakeButton(body, Tr("检查更新", "Check for updates"), font(), new Vector2(-115f, by), new Vector2(210f, 42f), new Color(0.96f, 0.78f, 0.55f, 1f), () => { HotUpdateService.FireCheck(true); });
            var close = MakeButton(body, Tr("关闭", "Close"), font(), new Vector2(115f, by), new Vector2(190f, 42f), new Color(0.96f, 0.92f, 0.82f, 1f), CloseHotUpdatePanel);
        }

        // ===== 广告功能面板（广告模块）：Banner 占位 + 激励视频 / 插屏模拟播放 + 次数与奖励统计 =====
        GameObject adPanel;
        Text adReportText;
        void MakeAdSmallButton(GameObject parent)
        {
            var btn = MakeButton(parent, Tr("广告福利", "Ad Rewards"), font(), Vector2.zero, new Vector2(150f, 44f), new Color(0.96f, 0.92f, 0.82f, 1f), OpenAdPanel);
            var rt = (RectTransform)btn.transform;
            rt.anchorMin = new Vector2(0.5f, 1f); rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(302f, -104f);
            rt.sizeDelta = new Vector2(150f, 44f);
        }

        void CloseAdPanel()
        {
            if (adPanel != null) { Destroy(adPanel); adPanel = null; adReportText = null; }
        }

        void OpenAdPanel()
        {
            CloseAdPanel();
            AdService.RecordBannerImpression();
            adPanel = new GameObject("AdPanel");
            adPanel.transform.SetParent(settingsRoot.transform, false);
            SetFullStretch(adPanel);
            var dim = adPanel.AddComponent<Image>();
            dim.color = new Color(0.05f, 0.04f, 0.03f, 0.62f);
            dim.raycastTarget = true;
            const float ow = 880f, oh = 720f;
            var frame = MakePanel(adPanel, Vector2.zero, new Vector2(ow, oh), new Color(0.23f, 0.13f, 0.07f, 1f));
            frame.GetComponent<Image>().raycastTarget = true;
            var body = MakePanel(frame, Vector2.zero, new Vector2(ow - 14f, oh - 14f), new Color(0.955f, 0.905f, 0.79f, 1f));
            var title = MakeText(body, Tr("广告福利 · 模拟广告 SDK", "Ad Rewards · Mock Ad SDK"), font(), 24, new Vector2(0f, (oh - 14f) * 0.5f - 38f), TextAnchor.MiddleCenter);
            title.color = new Color(0.24f, 0.13f, 0.06f);
            title.fontStyle = FontStyle.Bold;
            adReportText = MakeText(body, AdService.Report(), font(), 15, Vector2.zero, TextAnchor.UpperLeft);
            adReportText.color = new Color(0.22f, 0.12f, 0.06f);
            adReportText.horizontalOverflow = HorizontalWrapMode.Wrap;
            adReportText.verticalOverflow = VerticalWrapMode.Overflow;
            adReportText.lineSpacing = 1.1f;
            {
                var rt = (RectTransform)adReportText.transform;
                rt.anchorMin = new Vector2(0.5f, 0.5f); rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0f, 1f);
                rt.anchoredPosition = new Vector2(-(ow - 14f) * 0.5f + 34f, (oh - 14f) * 0.5f - 76f);
                rt.sizeDelta = new Vector2(ow - 14f - 68f, 420f);
            }
            var updater = adReportText.gameObject.AddComponent<AdPanelUpdater>();
            updater.text = adReportText;
            // 模拟 Banner 占位条
            var banner = MakePanel(body, new Vector2(0f, -oh * 0.5f + 166f), new Vector2(ow - 130f, 56f), new Color(0.24f, 0.17f, 0.11f, 1f));
            var btxt = MakeText(banner, Tr("Banner 广告位（Mock 模拟） · 拾荒射手 · 感谢游玩", "Banner Ad (Mock) · Scavenger Shooter"), font(), 18, Vector2.zero, TextAnchor.MiddleCenter);
            btxt.color = new Color(0.96f, 0.88f, 0.70f);
            var brt = (RectTransform)btxt.transform; brt.anchorMin = Vector2.zero; brt.anchorMax = Vector2.one; brt.offsetMin = Vector2.zero; brt.offsetMax = Vector2.zero;
            float by = -oh * 0.5f + 82f;
            MakeButton(body, Tr("看激励视频 +100", "Rewarded Video +100"), font(), new Vector2(-240f, by), new Vector2(250f, 44f), new Color(0.96f, 0.78f, 0.55f, 1f), () =>
            {
                string reason;
                if (!AdService.CanWatchRewarded(out reason)) { ShowToast(reason); return; }
                PlayMockAd(AdFormat.Rewarded, res => { ShowToast(res.message); });
            });
            MakeButton(body, Tr("播放插屏广告", "Interstitial Ad"), font(), new Vector2(5f, by), new Vector2(210f, 44f), new Color(0.96f, 0.92f, 0.82f, 1f), () =>
            {
                PlayMockAd(AdFormat.Interstitial, res => { ShowToast(res.message); });
            });
            MakeButton(body, Tr("关闭", "Close"), font(), new Vector2(235f, by), new Vector2(180f, 44f), new Color(0.96f, 0.92f, 0.82f, 1f), CloseAdPanel);
        }

        // 模拟广告播放器（由 MockAdProvider.Show 调用）；倒计时结束后领奖或自动关闭
        public void PlayMockAd(AdFormat format, System.Action<AdResult> onClosed)
        {
            var root = new GameObject("MockAdOverlay");
            root.transform.SetParent(settingsRoot.transform, false);
            SetFullStretch(root);
            var dim = root.AddComponent<Image>();
            dim.color = new Color(0.008f, 0.008f, 0.014f, 0.975f);
            dim.raycastTarget = true;

            const float ow = 980f, oh = 760f;
            var frame = MakePanel(root, Vector2.zero, new Vector2(ow, oh), new Color(0.23f, 0.13f, 0.07f, 1f));
            frame.GetComponent<Image>().raycastTarget = true;
            var body = MakePanel(frame, Vector2.zero, new Vector2(ow - 16f, oh - 16f), new Color(0.955f, 0.905f, 0.79f, 1f));
            float halfH = (oh - 16f) * 0.5f, halfW = (ow - 16f) * 0.5f;
            Color dark = new Color(0.24f, 0.13f, 0.06f), muted = new Color(0.42f, 0.26f, 0.11f), cream = new Color(1f, 0.94f, 0.80f), orange = new Color(0.96f, 0.58f, 0.24f);

            // ---------- 广告头部：AD 标签 + 品牌标题 + 赞助标记 ----------
            var badge = MakePanel(body, new Vector2(-halfW + 66f, halfH - 32f), new Vector2(86f, 30f), orange);
            var badgeText = MakeText(badge, "广告 AD", font(), 15, Vector2.zero, TextAnchor.MiddleCenter);
            badgeText.color = new Color(1f, 0.97f, 0.88f); badgeText.fontStyle = FontStyle.Bold;
            var topic = MakeText(body, format == AdFormat.Rewarded ? "SINTEL · 官方预告片 · 激励视频" : "SINTEL · 官方预告片 · 品牌插屏", font(), 24, new Vector2(0f, halfH - 32f), TextAnchor.MiddleCenter);
            topic.color = dark; topic.fontStyle = FontStyle.Bold;
            var sponsor = MakeText(body, "赞助内容 · Sponsored", font(), 14, new Vector2(halfW - 105f, halfH - 32f), TextAnchor.MiddleCenter);
            sponsor.color = muted;

            // ---------- 视频画面 ----------
            const float vw = 620f, vh = 349f, vy = 62f;
            RawImage videoRaw = null; RenderTexture videoRT = null; VideoPlayer videoPlayer = null;
            var clip = Resources.Load<VideoClip>("Ad/ad_clip");
            if (clip != null)
            {
                var vborder = MakePanel(body, new Vector2(0f, vy), new Vector2(vw + 12f, vh + 12f), new Color(0.23f, 0.13f, 0.07f, 1f));
                vborder.GetComponent<Image>().raycastTarget = false;
                videoRT = new RenderTexture(960, 540, 0, RenderTextureFormat.ARGB32);
                videoRT.name = "AdVideoRenderTexture";
                videoRT.Create();
                var rawGo = new GameObject("AdVideoRawImage");
                rawGo.transform.SetParent(body.transform, false);
                videoRaw = rawGo.AddComponent<RawImage>();
                videoRaw.texture = videoRT; videoRaw.raycastTarget = false;
                var rrt = (RectTransform)rawGo.transform;
                rrt.anchorMin = new Vector2(0.5f, 0.5f); rrt.anchorMax = new Vector2(0.5f, 0.5f); rrt.pivot = new Vector2(0.5f, 0.5f);
                rrt.anchoredPosition = new Vector2(0f, vy); rrt.sizeDelta = new Vector2(vw, vh);
                videoPlayer = root.AddComponent<VideoPlayer>();
                videoPlayer.playOnAwake = false; videoPlayer.source = VideoSource.VideoClip; videoPlayer.clip = clip;
                videoPlayer.renderMode = VideoRenderMode.RenderTexture; videoPlayer.targetTexture = videoRT;
                videoPlayer.isLooping = (format == AdFormat.Rewarded);   // 激励视频循环到 15 秒满/跳过；插屏只播 6 秒
                videoPlayer.audioOutputMode = VideoAudioOutputMode.None;
                videoPlayer.skipOnDrop = true;
                videoPlayer.Play();
            }
            else
            {
                var adBox = MakePanel(body, new Vector2(0f, vy), new Vector2(vw, vh), new Color(0.28f, 0.17f, 0.10f, 1f));
                var adTitle = MakeText(adBox, format == AdFormat.Rewarded ? "激励视频广告\n拾荒射手 · 看视频领金币" : "插屏广告\n拾荒射手 · 感谢游玩", font(), 24, Vector2.zero, TextAnchor.MiddleCenter);
                adTitle.color = new Color(1f, 0.90f, 0.72f); adTitle.horizontalOverflow = HorizontalWrapMode.Wrap;
                var art = (RectTransform)adTitle.transform; art.anchorMin = Vector2.zero; art.anchorMax = Vector2.one; art.offsetMin = new Vector2(10f, 0f); art.offsetMax = new Vector2(-10f, 0f);
            }

            // 视频左上角“广告”角标
            var vidBadge = MakePanel(body, new Vector2(-vw * 0.5f + 44f, vy + vh * 0.5f - 25f), new Vector2(68f, 28f), new Color(0.76f, 0.34f, 0.12f, 0.96f));
            vidBadge.GetComponent<Image>().raycastTarget = false;
            var vidBadgeText = MakeText(vidBadge, "广告", font(), 14, Vector2.zero, TextAnchor.MiddleCenter);
            vidBadgeText.color = new Color(1f, 0.95f, 0.82f); vidBadgeText.fontStyle = FontStyle.Bold;

            // 视频内嵌下方品牌条：广告主/片名 + 行动按钮
            float stripY = vy - vh * 0.5f + 30f;
            var strip = MakePanel(body, new Vector2(0f, stripY), new Vector2(vw, 52f), new Color(0.04f, 0.035f, 0.03f, 0.84f));
            strip.GetComponent<Image>().raycastTarget = false;
            var promoText = MakeText(strip, "《Sintel》· 少女与龙的奇幻冒险", font(), 20, new Vector2(-100f, 0f), TextAnchor.MiddleCenter);
            promoText.color = cream; promoText.fontStyle = FontStyle.Bold; promoText.raycastTarget = false;
            { var rt = (RectTransform)promoText.transform; rt.sizeDelta = new Vector2(360f, 44f); }
            var cta = MakeButton(strip, "了解更多", font(), new Vector2(232f, 0f), new Vector2(150f, 38f), new Color(0.96f, 0.78f, 0.55f, 1f), () => ShowToast("广告演示：Sintel 预告片由 Blender Foundation 以 CC-BY 3.0 发布"));
            { var rt = (RectTransform)cta.transform; rt.sizeDelta = new Vector2(150f, 38f); }

            // ---------- 品牌信息 + 进度 + 状态 ----------
            var headline = MakeText(body, "《Sintel》官方预告片 · Blender 开源动画电影", font(), 23, new Vector2(0f, -142f), TextAnchor.MiddleCenter);
            headline.color = dark; headline.fontStyle = FontStyle.Bold;
            var subline = MakeText(body, "少女与龙的山海之旅 · 广告素材仅作课程演示（CC-BY 3.0 Blender Foundation）", font(), 14, new Vector2(0f, -168f), TextAnchor.MiddleCenter);
            subline.color = muted;

            var barBg = MakePanel(body, new Vector2(0f, -200f), new Vector2(660f, 24f), new Color(0.24f, 0.15f, 0.09f, 1f));
            barBg.GetComponent<Image>().raycastTarget = false;
            var fill = MakePanel(body, Vector2.zero, Vector2.zero, orange);
            var frt = (RectTransform)fill.transform;
            frt.anchorMin = new Vector2(0.5f, 0.5f); frt.anchorMax = new Vector2(0.5f, 0.5f); frt.pivot = new Vector2(0f, 0.5f);
            frt.anchoredPosition = new Vector2(-330f, -200f); frt.sizeDelta = new Vector2(0f, 18f);
            fill.GetComponent<Image>().raycastTarget = false;
            var countdown = MakeText(body, "", font(), 18, new Vector2(0f, -232f), TextAnchor.MiddleCenter);
            countdown.color = dark; countdown.fontStyle = FontStyle.Bold;

            var player = root.AddComponent<MockAdPlayer>();
            player.format = format;
            player.duration = format == AdFormat.Rewarded ? AdService.RewardedSeconds : AdService.InterstitialSeconds;
            player.countdownText = countdown;
            player.fillBar = frt; player.fillBarWidth = 660f;
            player.videoPlayer = videoPlayer; player.videoRaw = videoRaw; player.videoRT = videoRT;
            float by = -oh * 0.5f + 80f;
            var claim = MakeButton(body, Tr("领取奖励 +100", "Claim +100"), font(), new Vector2(-135f, by), new Vector2(250f, 44f), new Color(0.96f, 0.78f, 0.55f, 1f), () => player.OnClaim());
            claim.gameObject.SetActive(false);
            var skip = MakeButton(body, Tr("跳过广告", "Skip Ad"), font(), new Vector2(145f, by), new Vector2(180f, 44f), new Color(0.96f, 0.92f, 0.82f, 1f), () => player.OnSkip());
            player.claimButton = claim;
            player.claimLabel = claim.GetComponentInChildren<Text>();
            player.onClosed = raw =>
            {
                var fin = AdService.OnAdClosed(raw);
                if (onClosed != null) onClosed(fin);
            };
        }

        // ===== 充值商店面板（支付模块）：PlayFab 云订单 + 模拟收银台 =====
        GameObject paymentPanel;
        Text paymentReportText;
        void MakePaymentSmallButton(GameObject parent)
        {
            var btn = MakeButton(parent, Tr("充值商店", "Top Up"), font(), Vector2.zero, new Vector2(150f, 44f), new Color(0.96f, 0.92f, 0.82f, 1f), OpenPaymentPanel);
            var rt = (RectTransform)btn.transform;
            rt.anchorMin = new Vector2(0.5f, 1f); rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(302f, -152f);
            rt.sizeDelta = new Vector2(150f, 44f);
        }

        void ClosePaymentPanel()
        {
            if (paymentPanel != null) { Destroy(paymentPanel); paymentPanel = null; paymentReportText = null; }
        }

        void OpenPaymentPanel()
        {
            ClosePaymentPanel();
            PlayFabService.FireLoginAndSync();
            paymentPanel = new GameObject("PaymentPanel");
            paymentPanel.transform.SetParent(settingsRoot.transform, false);
            SetFullStretch(paymentPanel);
            var dim = paymentPanel.AddComponent<Image>();
            dim.color = new Color(0.05f, 0.04f, 0.03f, 0.62f);
            dim.raycastTarget = true;
            const float ow = 920f, oh = 780f;
            var frame = MakePanel(paymentPanel, Vector2.zero, new Vector2(ow, oh), new Color(0.23f, 0.13f, 0.07f, 1f));
            frame.GetComponent<Image>().raycastTarget = true;
            var body = MakePanel(frame, Vector2.zero, new Vector2(ow - 14f, oh - 14f), new Color(0.955f, 0.905f, 0.79f, 1f));
            var title = MakeText(body, Tr("充值商店 · 一分钱体验包（¥0.01 → 1000金币）", "Top Up · ¥0.01 → 1000 coins"), font(), 24, new Vector2(0f, (oh - 14f) * 0.5f - 38f), TextAnchor.MiddleCenter);
            title.color = new Color(0.24f, 0.13f, 0.06f);
            title.fontStyle = FontStyle.Bold;
            paymentReportText = MakeText(body, PaymentService.Report(), font(), 15, Vector2.zero, TextAnchor.UpperLeft);
            paymentReportText.color = new Color(0.22f, 0.12f, 0.06f);
            paymentReportText.horizontalOverflow = HorizontalWrapMode.Wrap;
            paymentReportText.verticalOverflow = VerticalWrapMode.Overflow;
            paymentReportText.lineSpacing = 1.1f;
            {
                var rt = (RectTransform)paymentReportText.transform;
                rt.anchorMin = new Vector2(0.5f, 0.5f); rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0f, 1f);
                rt.anchoredPosition = new Vector2(-(ow - 14f) * 0.5f + 34f, (oh - 14f) * 0.5f - 76f);
                rt.sizeDelta = new Vector2(ow - 14f - 68f, 470f);
            }
            var updater = paymentReportText.gameObject.AddComponent<PaymentPanelUpdater>();
            updater.text = paymentReportText;
            var lb = MakeText(body, (AlipaySandboxService.IsConfigured ? Tr("选择充值档位（支付宝沙箱支付：虚拟资金，不真实扣款）：", "Choose a top-up pack (Alipay Sandbox: virtual funds, no real charge):") : Tr("选择充值档位（模拟支付，不会真实扣款）：", "Choose a top-up pack (mock checkout, no real charge):")), font(), 18, new Vector2(0f, -oh * 0.5f + 228f), TextAnchor.MiddleCenter);
            lb.color = new Color(0.28f, 0.16f, 0.07f);
            lb.fontStyle = FontStyle.Bold;
            for (int i = 0; i < PaymentService.Products.Count; i++)
            {
                var p = PaymentService.Products[i];
                float x = (i - (PaymentService.Products.Count - 1) * 0.5f) * 220f;
                MakeButton(body, "¥" + (p.priceFen / 100f).ToString("0.00") + " / " + p.coins + "币", font(), new Vector2(x, -oh * 0.5f + 174f), new Vector2(220f, 44f), i == 0 ? new Color(0.96f, 0.78f, 0.55f, 1f) : new Color(0.96f, 0.92f, 0.82f, 1f), () => PaymentService.BeginPurchase(p.id));
            }
            float by = -oh * 0.5f + 62f;
            MakeButton(body, Tr("同步到 PlayFab", "Sync to PlayFab"), font(), new Vector2(-200f, by), new Vector2(240f, 42f), new Color(0.96f, 0.92f, 0.82f, 1f), () => { PlayFabService.FireLoginAndSync(); ShowToast("正在登录/同步 PlayFab…"); });
            MakeButton(body, Tr("刷新", "Refresh"), font(), new Vector2(45f, by), new Vector2(160f, 42f), new Color(0.96f, 0.92f, 0.82f, 1f), () => { if (paymentReportText != null) paymentReportText.text = PaymentService.Report(); });
            MakeButton(body, Tr("关闭", "Close"), font(), new Vector2(215f, by), new Vector2(150f, 42f), new Color(0.96f, 0.92f, 0.82f, 1f), ClosePaymentPanel);
        }

        // 模拟收银台（由 MockPaymentProvider.Pay 调用）：点微信/支付宝模拟按钮即视为支付成功；取消不发奖
        public void ShowMockCheckout(PayOrder order, System.Action<bool> onDone)
        {
            var root = new GameObject("MockCheckoutOverlay");
            root.transform.SetParent(settingsRoot.transform, false);
            SetFullStretch(root);
            var dim = root.AddComponent<Image>();
            dim.color = new Color(0.01f, 0.01f, 0.02f, 0.94f);
            dim.raycastTarget = true;
            const float ow = 720f, oh = 480f;
            var frame = MakePanel(root, Vector2.zero, new Vector2(ow, oh), new Color(0.23f, 0.13f, 0.07f, 1f));
            frame.GetComponent<Image>().raycastTarget = true;
            var body = MakePanel(frame, Vector2.zero, new Vector2(ow - 14f, oh - 14f), new Color(0.955f, 0.905f, 0.79f, 1f));
            float halfH = (oh - 14f) * 0.5f;
            var title = MakeText(body, Tr("模拟收银台 · Mock Checkout", "Mock Checkout"), font(), 24, new Vector2(0f, halfH - 36f), TextAnchor.MiddleCenter);
            title.color = new Color(0.24f, 0.13f, 0.06f); title.fontStyle = FontStyle.Bold;
            var note = MakeText(body, Tr("课程答辩演示：这是模拟支付，不会真实扣款", "Course demo: mock payment, no real charge"), font(), 16, new Vector2(0f, halfH - 78f), TextAnchor.MiddleCenter);
            note.color = new Color(0.50f, 0.25f, 0.09f);
            string info = "商品：" + order.productName + "    到账金币：" + order.coins + (order.bonusCoins > 0 ? "（含赠送 +" + order.bonusCoins + "）" : "") +
                "\n应付金额：¥" + (order.priceFen / 100f).ToString("0.00") + "    订单号：" + order.orderId + "    下单时间：" + order.createdAt +
                "\n支付渠道：" + order.provider + "    云端：PlayFab Title " + PlayFabService.TitleId +
                "\n请选择模拟支付方式：点击下面任一支付方式即视为支付成功并发放金币";
            var infoText = MakeText(body, info, font(), 17, new Vector2(0f, 30f), TextAnchor.MiddleCenter);
            infoText.color = new Color(0.22f, 0.12f, 0.06f);
            infoText.horizontalOverflow = HorizontalWrapMode.Wrap;
            infoText.lineSpacing = 1.15f;
            {
                var rt = (RectTransform)infoText.transform;
                rt.sizeDelta = new Vector2(ow - 90f, 190f);
            }
            float by = -oh * 0.5f + 62f;
            MakeButton(body, Tr("微信支付（模拟）", "WeChat Pay (mock)"), font(), new Vector2(-205f, by), new Vector2(210f, 44f), new Color(0.96f, 0.78f, 0.55f, 1f), () => { Destroy(root); if (onDone != null) onDone(true); });
            MakeButton(body, Tr("支付宝（模拟）", "Alipay (mock)"), font(), new Vector2(0f, by), new Vector2(180f, 44f), new Color(0.96f, 0.78f, 0.55f, 1f), () => { Destroy(root); if (onDone != null) onDone(true); });
            MakeButton(body, Tr("取消支付", "Cancel"), font(), new Vector2(195f, by), new Vector2(170f, 44f), new Color(0.96f, 0.92f, 0.82f, 1f), () => { Destroy(root); if (onDone != null) onDone(false); });
        }

        // 语言：简体中文 ⇄ English（主菜单 + 设置页文字立即切换并保存；其他页面暂未翻译）
        void MakeLangButtonV2(GameObject parent, float yFromTop)
        {
            var btn = MakeButton(parent, GameSettings.Language == 1 ? "English" : "简体中文", font(), Vector2.zero, new Vector2(150, 44), new Color(0.96f, 0.92f, 0.82f), () => {
                GameSettings.SaveLanguage(GameSettings.Language == 1 ? 0 : 1);
                RebuildMenu();
                RebuildSettings();
            });
            {
                var rt = (RectTransform)btn.transform;
                rt.anchorMin = new Vector2(0.5f, 1f); rt.anchorMax = new Vector2(0.5f, 1f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = new Vector2(90, -yFromTop);
            }
        }

        // 按当前语言重建主菜单 / 设置页（切换语言、切画质后刷新高亮用）
        void RebuildMenu()
        {
            if (menuRoot != null) { menuRoot.SetActive(false); Destroy(menuRoot); menuRoot = null; }
            BuildMenu(GetUIFont());
        }

        void RebuildSettings()
        {
            if (settingsRoot != null) { settingsRoot.SetActive(false); Destroy(settingsRoot); settingsRoot = null; }
            BuildSettings(GetUIFont());
            HideAllPages();
            settingsRoot.SetActive(true);
        }

        Font font() => GetUIFont();

        string SoundOnText() => AudioListener.volume > 0.5f ? "音效开" : "音效关";
        string MusicOnText() => (Game.Instance != null && Game.Instance.bgmSource != null && Game.Instance.bgmSource.mute) ? "音乐关" : "音乐开";
        string QualityText() => QualitySettings.names[QualitySettings.GetQualityLevel()];

        void RefreshSoundButton() { }
        void RefreshMusicButton() { }
        void RefreshQualityButton() { }

        public void ShowSettings()
        {
            GameFlow.Enter(GamePhase.Settings, "ShowSettings");
            HideAllPages();
            settingsRoot.SetActive(true);
            PlayMusic(MusicManager.Menu);
        }

        // ---------- 二次确认弹窗 ----------
        void BuildConfirm(Font font)
        {
            confirmRoot = new GameObject("Confirm");
            confirmRoot.transform.SetParent(canvas.transform, false);
            SetFullStretch(confirmRoot);
            // 背景与「选择角色」页一致：整屏 bg_full_menu + 深棕遮罩（原来只有一层 78% 的深棕，压在登录页/场景上很突兀）
            var cBg = confirmRoot.AddComponent<Image>();
            var cSpr = V4("bg_full_menu_wide");
            if (cSpr != null) { cBg.sprite = cSpr; cBg.color = Color.white; }
            else cBg.color = new Color(0.16f, 0.11f, 0.07f, 0.78f);
            cBg.raycastTarget = true;
            var cDim = new GameObject("ConfirmDim").AddComponent<Image>();
            cDim.transform.SetParent(confirmRoot.transform, false);
            cDim.color = new Color(0.16f, 0.11f, 0.07f, 0.55f);   // 同选择角色页的遮罩浓度
            cDim.raycastTarget = false;
            SetFullStretch(cDim.gameObject);
            confirmRoot.SetActive(false);

            // panel_wood 木纹面板
            var panel = MakePanelBordered(confirmRoot, new Vector2(0, 20), new Vector2(420, 260), PanelPaper);
            var wood = Ui2("panel_wood");
            if (wood != null) { panel.GetComponent<Image>().sprite = wood; panel.GetComponent<Image>().type = Image.Type.Sliced; }

            // 标题"确认退出？" + 两侧菱形装饰
            confirmTitle = MakeText(confirmRoot, "确认退出？", font, 34, new Vector2(0, 90), TextAnchor.MiddleCenter);
            confirmTitle.color = TextPrimary;
            var diamond = Ui2("decor_diamond");
            if (diamond != null)
            {
                AddDecor(confirmRoot, diamond, new Vector2(-110, 90), new Vector2(28, 28), false);
                AddDecor(confirmRoot, diamond, new Vector2(110, 90), new Vector2(28, 28), false);
            }

            // 提示文字
            confirmText = MakeText(confirmRoot, "", font, 22, new Vector2(0, 20), TextAnchor.MiddleCenter);
            confirmText.color = new Color(0.45f, 0.32f, 0.20f);

            // 底部：确认（橙）+ 取消（灰），左右并排
            MakeButton(confirmRoot, "确认", font, new Vector2(-90, -70), new Vector2(160, 56), BtnOrange, () => { confirmRoot.SetActive(false); if (_confirmCaller != null) _confirmCaller = null; if (confirmAction != null) confirmAction(); });
            MakeButton(confirmRoot, "取消", font, new Vector2(90, -70), new Vector2(160, 56), BtnGray, () => CancelConfirm());
        }

        Text confirmText, confirmTitle;
        System.Action confirmAction;
        GameObject _confirmCaller;  // 打开确认弹窗前的页面（取消时恢复显示）

        public void ShowConfirm(string msg, System.Action onConfirm)
        {
            // 记住当前显示的页面（暂停页等），隐藏它 —— 弹窗独占屏幕
            _confirmCaller = null;
            if (pauseRoot != null && pauseRoot.activeSelf) _confirmCaller = pauseRoot;
            else if (menuRoot != null && menuRoot.activeSelf) _confirmCaller = menuRoot;
            else if (shopRoot != null && shopRoot.activeSelf) _confirmCaller = shopRoot;
            else if (supplyRoot != null && supplyRoot.activeSelf) _confirmCaller = supplyRoot;
            if (_confirmCaller != null) _confirmCaller.SetActive(false);

            confirmTitle.text = msg.Contains("退出") ? "确认退出？" : "确认操作？";
            confirmText.text = "当前进度将不会保存";
            confirmAction = onConfirm;
            confirmRoot.SetActive(true);
            confirmRoot.transform.SetAsLastSibling();
        }

        // 取消：关闭弹窗并恢复之前的页面
        void CancelConfirm()
        {
            confirmRoot.SetActive(false);
            if (_confirmCaller != null) _confirmCaller.SetActive(true);
            _confirmCaller = null;
        }

        // Esc 处理用查询：确认弹窗 / TAB 面板是否打开（Game.Update 统一处理 Esc，避免重复触发）
        public bool IsConfirmOpen() { return confirmRoot != null && confirmRoot.activeSelf; }
        public bool IsTabPanelOpen() { return tabPanel != null && tabPanel.activeSelf; }
        public void CancelConfirmByEsc() { if (confirmRoot != null && confirmRoot.activeSelf) CancelConfirm(); }
        public void CloseTabPanelByEsc() { if (tabPanel != null && tabPanel.activeSelf) SetTabPanel(false); }

        // ===== Esc：返回上一界面（由 Game.Update 统一调用；返回 true 表示已处理）=====
        public bool HandleEscBack()
        {
            // 二次确认弹窗 → 取消
            if (confirmRoot != null && confirmRoot.activeSelf) { CancelConfirmByEsc(); return true; }
            // TAB 角色面板 → 关闭
            if (tabPanel != null && tabPanel.activeSelf) { CloseTabPanelByEsc(); return true; }
            // 祝福替换界面 → 放弃新祝福（等同界面上的「放弃新祝福」）
            if (blessReplaceRoot != null && blessReplaceRoot.activeSelf) { Game.Instance.CancelBlessingReplace(); return true; }
            // 祝福门必须二选一，Esc 不响应
            if (gateRoot != null && gateRoot.activeSelf) return true;
            // 补给商店 → 关闭（回到暂停页 / 战斗）
            if (supplyRoot != null && supplyRoot.activeSelf) { CloseSupply(); return true; }
            // 暂停页 → 继续游戏
            if (pauseRoot != null && pauseRoot.activeSelf) { Game.Instance.TogglePause(); return true; }
            // 结算页 / 过关提示 → 返回主菜单
            if (resultRoot != null && resultRoot.activeSelf) { Game.Instance.ResignToMenu(); return true; }
            if (levelCompleteRoot != null && levelCompleteRoot.activeSelf) { Game.Instance.ResignToMenu(); return true; }
            // 主菜单下的各个子页面 → 回主菜单
            if (settingsRoot != null && settingsRoot.activeSelf) { ShowMenu(); return true; }
            if (shopRoot != null && shopRoot.activeSelf) { ShowMenu(); return true; }
            if (selectRoot != null && selectRoot.activeSelf) { ShowMenu(); return true; }
            if (levelSelectRoot != null && levelSelectRoot.activeSelf) { ShowMenu(); return true; }
            if (roomRoot != null && roomRoot.activeSelf) { ShowMenu(); return true; }
            // 注册页 → 回登录页
            if (registerRoot != null && registerRoot.activeSelf) { ShowLogin(); return true; }
            // 主菜单 / 登录页 / 等待 / 加载等最顶层页面：不处理（战斗里由 Game.Update 继续走「暂停」）
            return false;
        }

        // ---------- 暂停 ----------
        void BuildPause(Font font)
        {
            pauseRoot = new GameObject("Pause");
            pauseRoot.transform.SetParent(canvas.transform, false);
            SetFullStretch(pauseRoot);
            pauseRoot.AddComponent<Image>().color = new Color(0.29f, 0.20f, 0.13f, 0.40f); // 40% 深棕纯色遮罩（不模糊）
            pauseRoot.SetActive(false);

            // panel_clean 清爽面板（400×480 屏幕居中）
            var panel = MakePanelBordered(pauseRoot, new Vector2(0, 0), new Vector2(400, 480), PanelPaper);
            var clean = HudSprite("panel_clean");
            if (clean != null) { panel.GetComponent<Image>().sprite = clean; panel.GetComponent<Image>().type = Image.Type.Sliced; }

            // 标题"暂停"（面板内顶部）
            var title = MakeText(pauseRoot, "暂停", font, 26, new Vector2(0, 196), TextAnchor.MiddleCenter);
            title.color = TextPrimary;
            title.fontStyle = FontStyle.Bold;

            // 6 枚按钮（面板内，y = 116/68/20/-28/-76/-124，高 44 间距 4，全部在框内、避开四角叶饰）
            MakeButtonIcon(pauseRoot, "继续游戏", font, new Vector2(0, 116), new Vector2(320, 44), BtnOrange, "icon_play", () => { Game.Instance.TogglePause(); pauseRoot.SetActive(false); });
            MakeButtonIcon(pauseRoot, "重新开始", font, new Vector2(0, 68), new Vector2(320, 44), BtnGray, "icon_restart", () => { pauseRoot.SetActive(false); Time.timeScale = 1f; Game.Instance.Restart(); });
            MakeButtonIcon(pauseRoot, "补给商店", font, new Vector2(0, 20), new Vector2(320, 44), BtnGray, "icon_supply_stall", () => ShowSupply());
            var soundBtn = MakeButtonIcon(pauseRoot, "音效：开", font, new Vector2(0, -28), new Vector2(320, 44), BtnGray, "icon_speaker_small", () => {
                AudioListener.volume = AudioListener.volume > 0.5f ? 0f : 1f;
                RefreshPauseSoundLabel();   // 点了之后把按钮文字同步成 音效：开 / 音效：关
            });
            pauseSoundLabel = soundBtn.GetComponentInChildren<Text>();
            MakeButtonIcon(pauseRoot, "结束游戏", font, new Vector2(0, -76), new Vector2(320, 44), BtnGray, "icon_flag", () => ShowConfirm("结束本局？将进入战斗结算", () => { Time.timeScale = 1f; Game.Instance.paused = false; Game.Instance.EndGame(); }));
            MakeButtonIcon(pauseRoot, "返回主菜单", font, new Vector2(0, -124), new Vector2(320, 44), BtnGray, "icon_home", () => ShowConfirm("返回主菜单？进度将不保存", () => { Time.timeScale = 1f; Game.Instance.ResignToMenu(); }));
        }

        Text pauseSoundLabel;

        void RefreshPauseSoundLabel()
        {
            if (pauseSoundLabel != null) pauseSoundLabel.text = AudioListener.volume > 0.5f ? "音效：开" : "音效：关";
        }

        public void ShowPause()
        {
            GameFlow.Enter(GamePhase.Paused, "ShowPause");
            // 打开暂停页时关闭 TAB 面板（互斥，只显示一种界面）
            if (tabPanel != null && tabPanel.activeSelf) SetTabPanel(false);
            RefreshPauseSoundLabel();   // 每次打开暂停页都按当前实际音量显示 开 / 关
            pauseRoot.SetActive(true);
            PlayMusic(MusicManager.Gate);
        }
        public void HidePause() { GameFlow.Enter(GamePhase.Battle, "HidePause"); if (pauseRoot != null) pauseRoot.SetActive(false); PlayMusic(MusicManager.Battle); }

        // ---------- 开局加载 ----------
        void BuildLoading(Font font)
        {
            loadingRoot = new GameObject("Loading");
            loadingRoot.transform.SetParent(canvas.transform, false);
            SetFullStretch(loadingRoot);
            loadingRoot.AddComponent<Image>().color = new Color(0.16f, 0.11f, 0.07f, 0f); // 透明占位
            AddPageBg(loadingRoot, 0.35f);
            loadingRoot.SetActive(false);

            var title = MakeText(loadingRoot, "正在进入关卡…", font, 34, new Vector2(0, 80), TextAnchor.MiddleCenter);
            title.color = TextOnDark;
            AddShadow(title);

            // 进度条（真实素材：bar_empty 底 + bar_fill 填充）
            var barBg = new GameObject("BarBg");
            barBg.transform.SetParent(loadingRoot.transform, false);
            var barImg = barBg.AddComponent<Image>();
            var barEmptySprite = UiSprite("bar_empty");
            barImg.sprite = barEmptySprite != null ? barEmptySprite : Gfx.RoundedRect9(32, 32, new Color(0.3f, 0.22f, 0.15f), 4, 0);
            barImg.type = Image.Type.Sliced;
            var barRt = barBg.GetComponent<RectTransform>();
            barRt.anchorMin = new Vector2(0.5f, 0.5f); barRt.anchorMax = new Vector2(0.5f, 0.5f);
            barRt.anchoredPosition = new Vector2(0, 0);
            barRt.sizeDelta = new Vector2(400, 26);

            var fill = new GameObject("Fill");
            fill.transform.SetParent(barBg.transform, false);
            loadingFill = fill.AddComponent<Image>();
            // 填充用程序生成的均匀橙色条（bar_fill 素材自带左橙右渐白渐变，Filled 模式下看着像后半段没颜色）
            loadingFill.sprite = Gfx.RoundedRect9(32, 32, BtnOrange, 4, 0);
            loadingFill.type = Image.Type.Filled;
            loadingFill.fillMethod = Image.FillMethod.Horizontal;
            loadingFill.fillOrigin = (int)Image.OriginHorizontal.Left;
            loadingFill.fillAmount = 0f;
            SetStretch(fill, 4, 4, 4, 4);

            loadingPct = MakeText(loadingRoot, "0%", font, 22, new Vector2(0, -60), TextAnchor.MiddleCenter);
            loadingPct.color = TextOnDark;
        }

        Image loadingFill;
        Text loadingPct;
        float loadingTimer;

        public void ShowLoading()
        {
            HideAllPages();
            loadingRoot.SetActive(true);
            PlayMusic(MusicManager.Menu);
            loadingTimer = 0f;
        }

        void UpdateLoading()
        {
            if (loadingRoot == null || !loadingRoot.activeSelf) return;
            loadingTimer += Time.deltaTime;
            float p = Mathf.Clamp01(loadingTimer / 0.6f); // 0.6 秒加载动画
            if (loadingFill != null) loadingFill.fillAmount = p;
            if (loadingPct != null) loadingPct.text = Mathf.RoundToInt(p * 100) + "%";
        }

        // ---------- 局外养成商店（主菜单进入，全屏） ----------
        void BuildShop(Font font)
        {
            shopRoot = new GameObject("Shop");
            shopRoot.transform.SetParent(canvas.transform, false);
            SetFullStretch(shopRoot);
            shopRoot.AddComponent<Image>().color = new Color(0.16f, 0.11f, 0.07f, 0f); // 透明占位
            AddPageBg(shopRoot, 0.45f);
            shopRoot.SetActive(false);
            // 独立子 Canvas 隔离重建
            shopRoot.AddComponent<Canvas>().overrideSorting = false;
            shopRoot.AddComponent<GraphicRaycaster>();

            // 标题（顶居中，不压金币栏）
            var title = MakeText(shopRoot, "旅人商店", font, 34, Vector2.zero, TextAnchor.MiddleCenter);
            title.color = TextOnDark;
            title.fontStyle = FontStyle.Bold;
            AddShadow(title);
            {
                var rt = (RectTransform)title.transform;
                rt.anchorMin = new Vector2(0.5f, 1f); rt.anchorMax = new Vector2(0.5f, 1f);
                rt.pivot = new Vector2(0.5f, 1f);
                rt.anchoredPosition = new Vector2(0, -14);
                rt.sizeDelta = new Vector2(360, 48);
            }

            // 金币栏（coin_bar 484×72 等比 → 200×30，居中放标题下方，内部槽位等比换算）
            var coinBar = ShopSprite("coin_bar");
            var coinBarGo = new GameObject("CoinBar");
            coinBarGo.transform.SetParent(shopRoot.transform, false);
            var cbImg = coinBarGo.AddComponent<Image>();
            if (coinBar != null) { cbImg.sprite = coinBar; cbImg.type = Image.Type.Simple; }
            else cbImg.color = PanelPaper;
            cbImg.raycastTarget = false;
            {
                var rt = (RectTransform)coinBarGo.transform;
                rt.anchorMin = new Vector2(0.5f, 1f); rt.anchorMax = new Vector2(0.5f, 1f);
                rt.pivot = new Vector2(0.5f, 1f);
                rt.anchoredPosition = new Vector2(0, -72);
                rt.sizeDelta = new Vector2(200, 30);
            }
            // 素材内部换算：金币槽中心原图 (50,37) → (20.7, 15.4)；数字槽中心原图 (359,36) → (148.4, 15)
            const float ck = 200f / 484f;
            var coinIcon = ShopSprite("coin_icon");
            if (coinIcon != null) AddShopIcon(coinBarGo, coinIcon, new Vector2(50f * ck, 15f), new Vector2(19, 19));
            shopCoinText = MakeText(coinBarGo, GameConfig.GetTotalCoins().ToString(), font, 13, Vector2.zero, TextAnchor.MiddleCenter);
            shopCoinText.color = new Color(0.23f, 0.13f, 0.09f);
            {
                var rt = (RectTransform)shopCoinText.transform;
                rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(0f, 1f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = new Vector2(359f * ck, -(36f * ck));
                rt.sizeDelta = new Vector2(174f * ck, 22);
            }

            // 商品列表（纵向行卡，位于金币栏下方）
            BuildShopRows(font);

            // 返回按钮（锚底）
            var back = MakeButton(shopRoot, "返回", font, Vector2.zero, new Vector2(240, 56), BtnGray, () => ShowMenu());
            {
                var rt = (RectTransform)back.transform;
                rt.anchorMin = new Vector2(0.5f, 0f); rt.anchorMax = new Vector2(0.5f, 0f);
                rt.pivot = new Vector2(0.5f, 0f);
                rt.anchoredPosition = new Vector2(0, 20);
            }
        }

        Text shopCoinText, supplyCoinText;

        // 局外商店商品（5 类：角色升级/箭矢/角色解锁/宝箱/开局药水）
        struct ShopItemDef { public string icon, name, desc, price; public System.Action onBuy; }
        List<ShopItemDef> _shopItems;

        void BuildShopRows(Font font)
        {
            int charLv = UserPrefs.GetInt("CharUpLevel", 0);
            int arrowLv = UserPrefs.GetInt("ArrowLevel", 0);
            CharacterId nextLocked = NextLockedCharacter();
            bool allUnlocked = nextLocked == CharacterId.Lan;
            bool startPotion = UserPrefs.GetInt("StartPotion", 0) == 1;

            _shopItems = new List<ShopItemDef>
            {
                new ShopItemDef { icon = "icon_char_up", name = "角色基础升级", desc = "HP/攻 +5%/级", price = charLv >= 5 ? "已满级" : (100 + charLv * 50).ToString(), onBuy = () => BuyCharUpgrade() },
                new ShopItemDef { icon = "icon_arrow_unlock", name = "箭矢解锁强化", desc = "箭伤 +8%/级", price = arrowLv >= 5 ? "已满级" : (150 + arrowLv * 60).ToString(), onBuy = () => BuyArrowUpgrade() },
                new ShopItemDef { icon = "icon_char_unlock", name = "角色解锁", desc = allUnlocked ? "已解锁全部角色" : ("解锁「" + (CharacterDef.Get(nextLocked) != null ? CharacterDef.Get(nextLocked).name : nextLocked.ToString()) + "」"), price = allUnlocked ? "已加入" : "500", onBuy = () => BuyCharUnlock() },
                new ShopItemDef { icon = "icon_start_potion", name = "开局药水", desc = startPotion ? "已常驻生效" : "开局自带药水", price = startPotion ? "已购" : "80", onBuy = () => BuyStartPotion() },
            };

            // 商品容器（便于重建）：顶锚纵向行卡区（5 张 × 138.9 + 4×10 = 734.5）
            if (shopListRoot != null) Destroy(shopListRoot);
            shopListRoot = new GameObject("ShopRows");
            shopListRoot.transform.SetParent(shopRoot.transform, false);
            {
                var lrt = shopListRoot.AddComponent<RectTransform>();
                lrt.anchorMin = new Vector2(0.5f, 1f); lrt.anchorMax = new Vector2(0.5f, 1f);
                lrt.pivot = new Vector2(0.5f, 1f);
                lrt.anchoredPosition = new Vector2(0, -110);
                lrt.sizeDelta = new Vector2(240, 734.5f);
            }

            // 1 列 × 5 行，卡片按 shop_card 原比例 244×150 等比（宽 226 → 高 138.9）
            const float cardW = 226f, cardH = 138.9f, gapY = 10f;
            for (int i = 0; i < _shopItems.Count; i++)
            {
                var item = _shopItems[i];
                // 容器 734.5 高：首行卡片中心距容器中心 367.25-69.45 = 297.8
                float y = (_shopItems.Count - 1) * 0.5f * (cardH + gapY) - i * (cardH + gapY);   // 4 个商品居中排
                var captured = item;
                BuildShopCard(shopListRoot, font, new Vector2(0f, y), cardW, item.icon, item.name, item.desc, item.price, () => TryBuy(captured), 12, 12);
            }
        }

        // ---------- 商品卡（按 shop_card 素材内部槽位等比放置内容）----------
        // 素材 244×150：左图标槽中心(57,55)、右上第一文字槽(x118起,y中心32)、
        // 右下第二文字槽(x118起,y中心73)、底部价格槽(y中心118)
        void BuildShopCard(GameObject parent, Font font, Vector2 pos, float width,
            string iconKey, string name, string desc, string price,
            UnityEngine.Events.UnityAction onClick, int nameSize = 10, int descSize = 9)
        {
            float k = width / 244f;
            float height = 150f * k;
            var card = MakePanel(parent, pos, new Vector2(width, height), Color.white);
            var spr = ShopSprite("shop_card");
            var img = card.GetComponent<Image>();
            if (spr != null) { img.sprite = spr; img.type = Image.Type.Simple; }
            var btn = card.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(onClick);

            // 图标：左图标槽内圈（药水/复活统一用快捷栏同款新图标，不再出现两种药水图标）
            var icon = ConsumableAwareIcon(iconKey);
            if (icon != null)
            {
                var iconGo = new GameObject("ShopIcon");
                iconGo.transform.SetParent(card.transform, false);
                var iconImg = iconGo.AddComponent<Image>();
                iconImg.sprite = icon;
                iconImg.raycastTarget = false;
                var irt = iconGo.GetComponent<RectTransform>();
                irt.anchorMin = new Vector2(0f, 1f); irt.anchorMax = new Vector2(0f, 1f);
                irt.pivot = new Vector2(0.5f, 0.5f);
                irt.anchoredPosition = new Vector2(57f * k, -55f * k);
                irt.sizeDelta = new Vector2(46f * k, 46f * k);
            }
            // 商品名：第一文字槽（左对齐）
            var nt = MakeText(card, name, font, nameSize, Vector2.zero, TextAnchor.MiddleLeft);
            nt.color = TextPrimary;
            nt.fontStyle = FontStyle.Bold;
            nt.horizontalOverflow = HorizontalWrapMode.Overflow;
            {
                var rt = (RectTransform)nt.transform;
                rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(0f, 1f);
                rt.pivot = new Vector2(0f, 0.5f);
                rt.anchoredPosition = new Vector2(118f * k, -32f * k);
                rt.sizeDelta = new Vector2(96f * k, 18f * k);
            }
            // 效果说明：第二文字槽（左对齐）
            var dt = MakeText(card, desc, font, descSize, Vector2.zero, TextAnchor.MiddleLeft);
            dt.color = new Color(0.20f, 0.11f, 0.06f);   // 商品描述加深（原 TextMuted 在米色纸上太淡看不清）
            dt.horizontalOverflow = HorizontalWrapMode.Overflow;
            {
                var rt = (RectTransform)dt.transform;
                rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(0f, 1f);
                rt.pivot = new Vector2(0f, 0.5f);
                rt.anchoredPosition = new Vector2(118f * k, -73f * k);
                rt.sizeDelta = new Vector2(96f * k, 18f * k);
            }
            // 价格：底部价格槽（居中）
            var pt = MakeText(card, price, font, nameSize + 1, Vector2.zero, TextAnchor.MiddleCenter);
            pt.color = new Color(0.23f, 0.13f, 0.09f);
            {
                var rt = (RectTransform)pt.transform;
                rt.anchorMin = new Vector2(0.5f, 1f); rt.anchorMax = new Vector2(0.5f, 1f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = new Vector2(0f, -118f * k);
                rt.sizeDelta = new Vector2(180f * k, 16f * k);
            }
        }

        GameObject shopListRoot;

        // 药水/复活图标统一：商店、补给商店、快捷栏都用同一张 28×28 新图标
        static Sprite ConsumableAwareIcon(string key)
        {
            switch (key)
            {
                case "icon_potion":
                case "icon_start_potion":
                    return HudTab("icon_potion_28") ?? ShopSprite(key);
                case "icon_revive": return HudTab("icon_revive_28") ?? ShopSprite("icon_revive");
                case "buff_12_zhiming":
                case "buff_09_pojia":
                    return BlessSprite(key) ?? ShopSprite("icon_atk_scroll");   // 补给商店：暴击符 / 穿透符 用祝福图标
            }
            return ShopSprite(key);
        }

        void AddShopIcon(GameObject parent, Sprite sp, Vector2 posFromTopLeft, Vector2 size)
        {
            var go = new GameObject("ShopIcon");
            go.transform.SetParent(parent.transform, false);
            var img = go.AddComponent<Image>();
            img.sprite = sp;
            img.raycastTarget = false;
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(posFromTopLeft.x, -posFromTopLeft.y);
            rt.sizeDelta = size;
        }

        void TryBuy(ShopItemDef item)
        {
            // 已满级/已加入/已购状态不可购买 → 也给出否定音 + 提示
            if (item.price == "已满级" || item.price == "已加入" || item.price == "已购")
            {
                if (Game.Instance != null && Game.Instance.sfx != null) Game.Instance.sfx.Play(Game.Instance.sfx.deny);
                ShowToast(item.price == "已满级" ? "已经满级了，不用再买啦" : "已经买过了，无需重复购买");
                return;
            }
            int coins = GameConfig.GetTotalCoins();
            int price = 0;
            int.TryParse(item.price, out price);
            if (coins < price)
            {
                InsufficientCoins(coins, price);
                return;
            }
            GameConfig.AddTotalCoins(-price);
            item.onBuy();
            if (Game.Instance != null && Game.Instance.sfx != null) Game.Instance.sfx.Play(Game.Instance.sfx.buy);   // 购买成功音效
            if (shopCoinText != null) shopCoinText.text = GameConfig.GetTotalCoins().ToString();
            // 刷新商品列表（等级/价格/状态变化）
            BuildShopRows(GetUIFont());
            ShowToast(Game.Instance.notifyText);   // 成功提示也飘一条（商店页里 HUD 的 Notify 看不见）
        }

        // 局外商店购买效果（持久化，简化实现）
        void BuyCharUpgrade()
        {
            int lv = UserPrefs.GetInt("CharUpLevel", 0);
            lv = Mathf.Min(lv + 1, 5);
            UserPrefs.SetInt("CharUpLevel", lv);
            UserPrefs.Save();
            Game.Instance.Notify("角色升级 Lv." + lv + "（HP/攻击 +" + (lv * 5) + "%）");
        }
        void BuyArrowUpgrade()
        {
            int lv = UserPrefs.GetInt("ArrowLevel", 0);
            lv = Mathf.Min(lv + 1, 5);
            UserPrefs.SetInt("ArrowLevel", lv);
            UserPrefs.Save();
            Game.Instance.Notify("箭矢强化 Lv." + lv + "（箭伤 +" + (lv * 8) + "%）");
        }
        void BuyCharUnlock()
        {
            // 每次 500 金币只解锁一个角色：按 梅 → 砚 → 影 的顺序解锁下一个
            CharacterId next = NextLockedCharacter();
            if (next == CharacterId.Lan) { Game.Instance.Notify("已解锁全部角色！"); return; }
            int bit = next == CharacterId.Mei ? 1 : next == CharacterId.Yan ? 2 : 4;
            UserPrefs.SetInt("CharUnlockMask", UserPrefs.GetInt("CharUnlockMask", 0) | bit);
            UserPrefs.Save();
            var def = CharacterDef.Get(next);
            Game.Instance.Notify("已解锁角色：" + (def != null ? def.name : next.ToString()) + "！");
        }
        void BuyChest()
        {
            Game.Instance.Notify("开启宝箱：获得养成材料！");
        }
        void BuyStartPotion()
        {
            UserPrefs.SetInt("StartPotion", 1);
            UserPrefs.Save();
            Game.Instance.Notify("开局自带 1 瓶生命药水");
        }

        public void ShowShop()
        {
            GameFlow.Enter(GamePhase.Shop, "ShowShop");
            HideAllPages();
            PlayMusic(MusicManager.Shop);
            BuildShopRows(GetUIFont());   // 按当前登录账号的存档重刷价格/已购状态
            shopRoot.SetActive(true);
            if (shopCoinText != null) shopCoinText.text = GameConfig.GetTotalCoins().ToString();
        }

        // ---------- 局内补给商店（战斗间弹窗） ----------
        void BuildSupply(Font font)
        {
            supplyRoot = new GameObject("Supply");
            supplyRoot.transform.SetParent(canvas.transform, false);
            SetFullStretch(supplyRoot);
            supplyRoot.AddComponent<Image>().color = new Color(0.29f, 0.20f, 0.13f, 0.40f); // 40% 深棕遮罩
            supplyRoot.SetActive(false);
            supplyRoot.AddComponent<Canvas>().overrideSorting = false;
            supplyRoot.AddComponent<GraphicRaycaster>();

            // 面板：shop_panel 原始 505×620，保持比例（不横向压缩），整体 500×614
            // 原图纸面安全区（避开四角叶子）：x=100..405, y=205..505
            const float panelW = 500f, panelH = 614f;
            var panel = MakePanelBordered(supplyRoot, new Vector2(0, 0), new Vector2(panelW, panelH), PanelPaper);
            var pSpr = ShopSprite("shop_panel");
            if (pSpr != null) { panel.GetComponent<Image>().sprite = pSpr; panel.GetComponent<Image>().type = Image.Type.Simple; }

            // 面板坐标系换算：原图 505×620 → 500×614，等比 k
            float k = panelW / 505f; // 0.9901
            float top = panelH * 0.5f; // 面板顶在中心锚点下的 y

            // 标题：写在标题牌匾内（原图 x112~392, y48~82 → 中心 x=252,y=65）
            // 牌匾是深棕木色，文字用亮米色
            var title = MakeText(panel, "补给商店", font, 24, Vector2.zero, TextAnchor.MiddleCenter);
            title.color = new Color(0.965f, 0.894f, 0.769f); // #F6E4C4
            title.fontStyle = FontStyle.Bold;
            {
                var rt = (RectTransform)title.transform;
                rt.anchorMin = new Vector2(0.5f, 0.5f); rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = new Vector2(0f, top - 65f * k);
                rt.sizeDelta = new Vector2(280f * k, 34f);
            }

            // 金币栏：标题下方、商品网格上方居中，等比 170×25（coin_bar 484×72）
            var coinBar = ShopSprite("coin_bar");
            var coinBarGo = new GameObject("SupplyCoin");
            coinBarGo.transform.SetParent(panel.transform, false);
            var cbImg = coinBarGo.AddComponent<Image>();
            if (coinBar != null) { cbImg.sprite = coinBar; cbImg.type = Image.Type.Simple; }
            else cbImg.color = PanelPaper;
            cbImg.raycastTarget = false;
            {
                var rt = (RectTransform)coinBarGo.transform;
                rt.anchorMin = new Vector2(0.5f, 0.5f); rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = new Vector2(0f, 143.7f);
                rt.sizeDelta = new Vector2(170, 25);
            }
            // 素材内部换算：coin_bar 484×72 → 170×25（系数 0.3512）
            // 金币槽中心原图 (50,37) → (17.6, 13)；数字槽原图 x272..446 中心 359 → x=126
            const float ck = 170f / 484f;
            var coinIcon = ShopSprite("coin_icon");
            if (coinIcon != null) AddShopIcon(coinBarGo, coinIcon, new Vector2(50f * ck, 13f), new Vector2(17, 17));
            supplyCoinText = MakeText(coinBarGo, "0", font, 13, Vector2.zero, TextAnchor.MiddleCenter);
            supplyCoinText.color = new Color(0.23f, 0.13f, 0.09f);
            {
                var rt = (RectTransform)supplyCoinText.transform;
                rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(0f, 1f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = new Vector2(359f * ck, -(36f * ck));
                rt.sizeDelta = new Vector2(174f * ck, 20);
            }

            // 2×3 商品网格（挂在面板内，位于纸面安全区）
            BuildSupplyGrid(font, panel);

            // 返回按钮（面板下沿木框上）
            var back = MakeButton(supplyRoot, "返回", font, new Vector2(0, -262), new Vector2(220, 48), BtnGray, () => CloseSupply());
        }

        void BuildSupplyGrid(Font font, GameObject panel)
        {
            string[] icons = { "icon_potion", "icon_speed_charm", "icon_shield_charm", "icon_atk_scroll", "buff_12_zhiming", "buff_09_pojia" };
            string[] names = { "生命药水", "疾风符", "护盾符", "攻击符", "暴击符", "穿透符" };
            string[] prices = { "30", "35", "40", "50", "45", "45" };
            string[] descs = { "回复 50%HP", "移速 +12%", "护盾 +20", "攻击 +15%", "暴击 +10%", "穿透 +1" };

            // 卡片按原素材比例 244×150 等比：宽 155 高 95.3，2 列 3 行，间距 5
            const float cardW = 155f, cardH = 95.3f, gap = 5f;
            for (int i = 0; i < 6; i++)
            {
                int col = i % 2, row = i / 2;
                float x = col == 0 ? -(cardW * 0.5f + gap * 0.5f) : (cardW * 0.5f + gap * 0.5f);
                float y = 58f - row * (cardH + gap);
                int capturedIdx = i;
                BuildShopCard(panel, font, new Vector2(x, y), cardW,
                    icons[i], names[i], descs[i], prices[i], () => BuySupply(capturedIdx), 10, 11);
            }
        }

        void BuySupply(int idx)
        {
            string[] prices = { "30", "35", "40", "50", "45", "45" };
            int price = 0;
            int.TryParse(prices[idx], out price);
            int coins = 0;
            if (Game.Instance != null)
                foreach (var p in Game.Instance.players) if (p.isLocal) coins += p.stats.coins;
            if (coins < price)
            {
                InsufficientCoins(coins, price);
                return;
            }
            // 扣金币（从本地玩家扣）
            foreach (var p in Game.Instance.players) if (p.isLocal) p.stats.coins -= price;
            // 刷新补给商店金币显示
            if (supplyCoinText != null)
            {
                int remain = 0;
                foreach (var p in Game.Instance.players) if (p.isLocal) remain += p.stats.coins;
                supplyCoinText.text = remain.ToString();
            }
            if (Game.Instance.sfx != null) Game.Instance.sfx.Play(Game.Instance.sfx.buy);   // 购买成功音效
            // 效果
            switch (idx)
            {
                case 0: // 生命药水 → 进入快捷栏槽位
                    foreach (var p in Game.Instance.players) if (p.isLocal) p.stats.potionCount++;
                    Game.Instance.Notify("生命药水：已放入快捷栏（按 1 或点击使用）");
                    break;
                case 1: // 疾风符：移速 +12%，持续 3 波（走 shopSpeedMult，Recalc 时不会丢）
                    foreach (var p in Game.Instance.players) if (p.isLocal) { p.stats.shopSpeedMult *= 1.12f; p.stats.shopSpeedWaves = 3; p.stats.Recalc(); }
                    Game.Instance.Notify("疾风符：移速 +12%，持续 3 波");
                    break;
                case 2: // 护盾符：护盾 +20（具体数值）
                    foreach (var p in Game.Instance.players) if (p.isLocal) { p.stats.shopShieldStacks += 1; p.stats.Recalc(); p.stats.shield = p.stats.shieldMax; }
                    Game.Instance.Notify("护盾符：护盾 +20");
                    break;
                case 3: // 攻击符：攻击 +15%，持续 3 波
                    foreach (var p in Game.Instance.players) if (p.isLocal) { p.stats.shopAtkMult *= 1.15f; p.stats.shopAtkWaves = 3; p.stats.Recalc(); }
                    Game.Instance.Notify("攻击符：攻击 +15%，持续 3 波");
                    break;
                case 4: // 暴击符：暴击率 +10%（本局）
                    foreach (var p in Game.Instance.players) if (p.isLocal) { p.stats.shopCritBonus += 0.10f; p.stats.Recalc(); }
                    Game.Instance.Notify("暴击符：暴击率 +10%（本局有效）");
                    break;
                case 5: // 穿透符：穿透 +1（本局）
                    foreach (var p in Game.Instance.players) if (p.isLocal) { p.stats.shopPierceBonus += 1; p.stats.Recalc(); }
                    Game.Instance.Notify("穿透符：穿透 +1（本局有效）");
                    break;
            }
            ShowToast(Game.Instance.notifyText);
        }

        void CloseSupply()
        {
            if (supplyRoot != null) supplyRoot.SetActive(false);
            if (pauseRoot != null && pauseRoot.activeSelf) PlayMusic(MusicManager.Gate);
            else if (Game.Instance != null && Game.Instance.running) PlayMusic(MusicManager.Battle);
            else PlayMusic(MusicManager.Menu);
        }

        public void ShowSupply()
        {
            GameFlow.Enter(GamePhase.SupplyShop, "ShowSupply");
            if (supplyRoot == null) return;
            PlayMusic(MusicManager.Shop);
            supplyRoot.SetActive(true);
            supplyRoot.transform.SetAsLastSibling();
            int coins = 0;
            if (Game.Instance != null)
                foreach (var p in Game.Instance.players) if (p.isLocal) coins += p.stats.coins;
            if (supplyCoinText != null) supplyCoinText.text = coins.ToString();
        }

        // ===== 商店提示条（Toast）：商店页面里 HUD 的 Notify 被 HideAllPages 藏了，看不见，所以单独做一条置顶提示 =====
        GameObject toastGo;
        Text toastText;
        CanvasGroup toastCg;
        float toastTimer;

        void EnsureToast()
        {
            if (toastGo != null) return;
            toastGo = new GameObject("Toast", typeof(RectTransform));
            toastGo.transform.SetParent(canvas.transform, false);
            var rt = (RectTransform)toastGo.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(0, 350);
            rt.sizeDelta = new Vector2(470, 44);
            toastCg = toastGo.AddComponent<CanvasGroup>();
            toastCg.blocksRaycasts = false;
            toastCg.interactable = false;
            // 只留文字（不要底板）：加阴影 + 深色像素描边，压在商店标题/背景上也看得清
            toastText = MakeText(toastGo, "", GetUIFont(), 22, Vector2.zero, TextAnchor.MiddleCenter);
            toastText.color = new Color(1f, 0.86f, 0.55f);
            toastText.fontStyle = FontStyle.Bold;
            AddShadow(toastText);
            AddPixelOutline(toastText, new Color(0.16f, 0.08f, 0.03f, 0.95f));
            ((RectTransform)toastText.transform).sizeDelta = new Vector2(480, 40);
            toastGo.SetActive(false);
        }

        public void ShowToast(string msg)
        {
            if (string.IsNullOrEmpty(msg)) return;
            EnsureToast();
            toastGo.transform.SetAsLastSibling();
            toastGo.SetActive(true);
            toastText.text = msg;
            toastCg.alpha = 1f;
            toastTimer = 1.6f;
        }

        // 金币不足：低沉否定音 + 置顶提示（显示还差多少）
        void InsufficientCoins(int have, int need)
        {
            if (Game.Instance != null && Game.Instance.sfx != null) Game.Instance.sfx.Play(Game.Instance.sfx.deny);
            ShowToast("金币不足！还差 " + Mathf.Max(0, need - have) + " 金币（需要 " + need + "）");
        }

        // ---------- 房间列表 ----------
        void BuildRoomList(Font font)
        {
            roomRoot = new GameObject("RoomList");
            roomRoot.transform.SetParent(canvas.transform, false);
            SetFullStretch(roomRoot);
            roomRoot.AddComponent<Image>().color = new Color(0.16f, 0.11f, 0.07f, 0f); // 透明占位
            AddPageBg(roomRoot, 0.42f);
            roomRoot.SetActive(false);
            roomRoot.AddComponent<Canvas>().overrideSorting = false;
            roomRoot.AddComponent<GraphicRaycaster>();

            // 标题 + 副标题（顶锚）
            var title = MakeText(roomRoot, "局域网联机", font, 42, Vector2.zero, TextAnchor.MiddleCenter);
            title.color = TextOnDark; title.fontStyle = FontStyle.Bold; AddShadow(title);
            {
                var rt = (RectTransform)title.transform;
                rt.anchorMin = new Vector2(0.5f, 1f); rt.anchorMax = new Vector2(0.5f, 1f);
                rt.pivot = new Vector2(0.5f, 1f);
                rt.anchoredPosition = new Vector2(0f, -22f); rt.sizeDelta = new Vector2(420f, 52f);
            }
            var sub = MakeText(roomRoot, "同一 Wi-Fi 下：主机创建房间，好友输入 4 位房间号加入", font, 16, Vector2.zero, TextAnchor.MiddleCenter);
            sub.color = new Color(0.95f, 0.90f, 0.80f, 0.92f); AddShadow(sub);
            {
                var rt = (RectTransform)sub.transform;
                rt.anchorMin = new Vector2(0.5f, 1f); rt.anchorMax = new Vector2(0.5f, 1f);
                rt.pivot = new Vector2(0.5f, 1f);
                rt.anchoredPosition = new Vector2(0f, -78f); rt.sizeDelta = new Vector2(700f, 24f);
            }

            // 主卡片：深棕外框 + 奶油内板（9 宫格小圆角）
            const float ow = 660f, oh = 690f;
            var frame = MakePanel(roomRoot, Vector2.zero, new Vector2(ow, oh), new Color(0.23f, 0.13f, 0.07f, 1f));
            frame.name = "RoomCardFrame";
            {
                var rt = (RectTransform)frame.transform;
                rt.anchorMin = new Vector2(0.5f, 1f); rt.anchorMax = new Vector2(0.5f, 1f);
                rt.pivot = new Vector2(0.5f, 1f);
                rt.anchoredPosition = new Vector2(0f, -108f); rt.sizeDelta = new Vector2(ow, oh);
            }
            var body = MakePanel(frame, Vector2.zero, new Vector2(ow - 14f, oh - 14f), new Color(0.955f, 0.905f, 0.79f, 1f));
            body.name = "RoomCardBody";
            float halfH = (oh - 14f) * 0.5f;

            // 联机房间里也能选择自己的角色（在点「创建房间」/「加入房间」之前切换，只循环已解锁角色）
            var roomCharBtn = MakeButton(body, "", font, new Vector2(226f, halfH - 28f), new Vector2(176f, 34f), new Color(0.96f, 0.78f, 0.55f, 1f), CycleRoomCharacter);
            roomCharLabel = roomCharBtn.GetComponentInChildren<Text>();
            RefreshRoomCharLabel();

            var joinH = MakeText(body, "加入好友的房间", font, 24, new Vector2(0f, halfH - 38f), TextAnchor.MiddleCenter);
            joinH.color = new Color(0.24f, 0.13f, 0.06f); joinH.fontStyle = FontStyle.Bold;

            // 4 个房间号数字格
            roomDigitTexts = new Text[4];
            for (int i = 0; i < 4; i++)
            {
                float x = -123f + i * 82f;
                var slotFrame = MakePanel(body, new Vector2(x, halfH - 104f), new Vector2(68f, 82f), new Color(0.23f, 0.13f, 0.07f, 1f));
                slotFrame.GetComponent<Image>().raycastTarget = false;
                var slot = MakePanel(slotFrame, Vector2.zero, new Vector2(58f, 72f), new Color(0.985f, 0.955f, 0.87f, 1f));
                slot.GetComponent<Image>().raycastTarget = false;
                var d = MakeText(slot, "·", font, 40, Vector2.zero, TextAnchor.MiddleCenter);
                d.color = new Color(0.66f, 0.56f, 0.43f, 0.8f); d.fontStyle = FontStyle.Bold; d.raycastTarget = false;
                roomDigitTexts[i] = d;
            }
            var hint = MakeText(body, "输入 4 位房间号（点下方数字，或直接用键盘输入）", font, 16, new Vector2(0f, halfH - 165f), TextAnchor.MiddleCenter);
            hint.color = new Color(0.42f, 0.27f, 0.12f);

            // 数字键盘：3 列 × 4 行（1-9 + 退格/0/清空），每个键 96×60、间距 11
            string[,] keys = { { "1", "2", "3" }, { "4", "5", "6" }, { "7", "8", "9" }, { "退格", "0", "清空" } };
            for (int r = 0; r < 4; r++)
            {
                for (int c = 0; c < 3; c++)
                {
                    string label = keys[r, c];
                    float x = -108f + c * 108f;
                    float y = halfH - 228f - r * 71f;
                    if (label == "退格") MakeLobbyKey(body, label, x, y, TypeBackspace, font, true);
                    else if (label == "清空") MakeLobbyKey(body, label, x, y, ClearRoomCode, font, true);
                    else MakeLobbyKey(body, label, x, y, () => TypeDigit(label), font, false);
                }
            }

            var joinBtn = MakeButton(body, "加入房间", font, new Vector2(0f, halfH - 516f), new Vector2(330f, 54f), BtnOrange, OnJoinByCode);
            var sep = MakePanel(body, new Vector2(0f, halfH - 541f), new Vector2(560f, 2f), new Color(0.55f, 0.42f, 0.28f, 0.45f));
            sep.GetComponent<Image>().raycastTarget = false;

            var crH = MakeText(body, "创建新房间", font, 24, new Vector2(0f, halfH - 571f), TextAnchor.MiddleCenter);
            crH.color = new Color(0.24f, 0.13f, 0.06f); crH.fontStyle = FontStyle.Bold;
            var crDesc = MakeText(body, "创建后获得 4 位房间号，把房间号告诉好友即可加入\n好友进入后双方自动开局（需在同一 Wi-Fi 或同一电脑双开）", font, 15, new Vector2(0f, halfH - 606f), TextAnchor.MiddleCenter);
            crDesc.color = new Color(0.40f, 0.25f, 0.11f); crDesc.horizontalOverflow = HorizontalWrapMode.Wrap; crDesc.lineSpacing = 1.05f;
            {
                var rt = (RectTransform)crDesc.transform; rt.sizeDelta = new Vector2(580f, 36f);
            }
            var createBtn = MakeButton(body, "创建房间", font, new Vector2(0f, halfH - 653f), new Vector2(300f, 44f), new Color(0.96f, 0.92f, 0.82f, 1f), OnCreateRoom);
            // 兼容旧逻辑：创建后写入此 Text（隐藏，不占布局）
            roomCodeDisplay = MakeText(roomRoot, "", font, 1, Vector2.zero, TextAnchor.MiddleCenter);
            roomCodeDisplay.gameObject.SetActive(false);

            // 底部返回
            var backBtn = MakeButton(roomRoot, "返回", font, Vector2.zero, new Vector2(220f, 46f), BtnGray, () => ShowMenu());
            {
                var rt = (RectTransform)backBtn.transform;
                rt.anchorMin = new Vector2(0.5f, 0f); rt.anchorMax = new Vector2(0.5f, 0f);
                rt.pivot = new Vector2(0.5f, 0f);
                rt.anchoredPosition = new Vector2(0f, 44f); rt.sizeDelta = new Vector2(220f, 46f);
            }
            RefreshRoomCodeSlots();
        }

        // 深棕描边 + 奶油内芯的像素风数字键
        void MakeLobbyKey(GameObject parent, string label, float x, float y, System.Action onClick, Font font, bool small)
        {
            var frame = MakePanel(parent, new Vector2(x, y), new Vector2(96f, 60f), new Color(0.23f, 0.13f, 0.07f, 1f));
            frame.GetComponent<Image>().raycastTarget = false;
            var inner = MakePanel(frame, Vector2.zero, new Vector2(86f, 50f), small ? new Color(0.90f, 0.82f, 0.68f, 1f) : new Color(0.972f, 0.94f, 0.85f, 1f));
            var img = inner.GetComponent<Image>(); img.raycastTarget = true;
            var b = inner.AddComponent<Button>();
            b.targetGraphic = img; b.transition = Selectable.Transition.None;
            b.onClick.AddListener(() => { if (onClick != null) onClick(); });
            var t = MakeText(inner, label, font, small ? 20 : 29, Vector2.zero, TextAnchor.MiddleCenter);
            t.color = new Color(0.24f, 0.13f, 0.06f); t.fontStyle = FontStyle.Bold; t.raycastTarget = false;
        }

        Text[] roomDigitTexts;
        void RefreshRoomCodeSlots()
        {
            if (roomDigitTexts == null) return;
            for (int i = 0; i < 4; i++)
            {
                var t = roomDigitTexts[i];
                if (t == null) continue;
                bool has = i < typedRoomCode.Length;
                t.text = has ? typedRoomCode[i].ToString() : "·";
                t.color = has ? new Color(0.22f, 0.12f, 0.06f) : new Color(0.66f, 0.56f, 0.43f, 0.8f);
            }
        }
        void ClearRoomCode() { typedRoomCode = ""; RefreshRoomCodeSlots(); }

        // 键盘录入（屏幕按键 + 物理键盘共用）
        void TypeDigit(string d)
        {
            if (typedRoomCode.Length < 4)
            {
                typedRoomCode += d;
                RefreshRoomCodeSlots();
            }
        }
        void TypeBackspace()
        {
            if (typedRoomCode.Length > 0)
            {
                typedRoomCode = typedRoomCode.Substring(0, typedRoomCode.Length - 1);
                RefreshRoomCodeSlots();
            }
        }

        Text roomCodeText;        // 房间号输入显示
        Text roomCodeDisplay;     // 创建后显示的房间号
        Text roomCharLabel;       // 联机房间页：本机选择的角色（可循环切换已拥有角色）
        string typedRoomCode = "";

        CharacterId NextOwnedRoomCharacter(CharacterId cur)
        {
            var all = CharacterDef.All;
            int start = 0;
            for (int i = 0; i < all.Length; i++) if (all[i].id == cur) start = i;
            for (int k = 1; k <= all.Length; k++)
            {
                var id = all[(start + k) % all.Length].id;
                if (CharacterUnlocked(id)) return id;
            }
            return cur;
        }

        // 联机房间页「角色：岚 ▸」按钮：循环切换本机已解锁（已拥有）的角色；主机/客机各自在创建/加入前选
        void CycleRoomCharacter()
        {
            var nxt = NextOwnedRoomCharacter(Game.Instance.selectedCharacter);
            Game.Instance.selectedCharacter = nxt;
            RefreshRoomCharLabel();
            Game.Instance.Notify("已选择角色：" + CharacterDef.Get(nxt).name);
        }

        void RefreshRoomCharLabel()
        {
            if (roomCharLabel == null) return;
            roomCharLabel.text = "角色：" + CharacterDef.Get(Game.Instance.selectedCharacter).name + " ▸";
        }

        void OnCreateRoom()
        {
            Game.Instance.BuildWorldIfNeeded();
            if (!Game.Instance.net.StartHost())
            {
                Game.Instance.Notify("创建房间失败：" + Game.Instance.net.lastError);
                return;
            }
            roomCodeDisplay.text = "房间号：" + Game.Instance.net.roomCode;
            Game.Instance.startWave = 1;
            Game.Instance.StartRun(GameMode.Host);
            ShowWaiting();
        }

        void OnJoinByCode()
        {
            if (string.IsNullOrEmpty(typedRoomCode) || typedRoomCode.Length != 4)
            {
                Game.Instance.Notify("请输入 4 位房间号");
                return;
            }
            Game.Instance.BuildWorldIfNeeded();
            if (Game.Instance.net.JoinByCode(typedRoomCode))
            {
                Game.Instance.startWave = 1;
                Game.Instance.StartRun(GameMode.Client);
                ShowWaiting();
            }
            else
            {
                Game.Instance.Notify("房间号格式不对（4 位数字）");
            }
        }

        void TryFocusInput(InputField f)
        {
            if (f == null || !f.gameObject.activeInHierarchy || f.isFocused) return;
            var rt = (RectTransform)f.transform;
            if (RectTransformUtility.RectangleContainsScreenPoint(rt, Input.mousePosition, null))
            {
                var es = UnityEngine.EventSystems.EventSystem.current;
                if (es != null) es.SetSelectedGameObject(f.gameObject);
                f.ActivateInputField();
            }
        }

        public void ShowRoomList()
        {
            GameFlow.Enter(GamePhase.RoomLobby, "ShowRoomList");
            HideAllPages();
            PlayMusic(MusicManager.Menu);
            RefreshRoomCharLabel();
            roomRoot.SetActive(true);
            typedRoomCode = "";
            RefreshRoomCodeSlots();
            if (roomCodeDisplay != null) roomCodeDisplay.text = "";
        }

        // ---------- 关卡完成 ----------
        void BuildLevelComplete(Font font)
        {
            levelCompleteRoot = new GameObject("LevelComplete");
            levelCompleteRoot.transform.SetParent(canvas.transform, false);
            SetFullStretch(levelCompleteRoot);
            levelCompleteRoot.AddComponent<Image>().color = new Color(0.05f, 0.05f, 0.1f, 0f); // 透明占位
            AddPageBg(levelCompleteRoot, 0.50f);
            levelCompleteRoot.SetActive(false);

            levelCompleteTitle = MakeText(levelCompleteRoot, "关卡完成！", font, 56, new Vector2(0, 160), TextAnchor.MiddleCenter);
            levelCompleteTitle.color = AccentGold;
            AddShadow(levelCompleteTitle);

            levelCompleteDesc = MakeText(levelCompleteRoot, "", font, 26, new Vector2(0, 80), TextAnchor.MiddleCenter);
            levelCompleteDesc.color = TextOnDark;
            AddShadow(levelCompleteDesc);

            var lcNext = MakeButton(levelCompleteRoot, "进入下一关", font, new Vector2(0, -30), new Vector2(300, 64), AccentGreen, () => Game.Instance.ProceedNextLevel());
            levelCompleteNextBtn = lcNext.gameObject;
            MakeButton(levelCompleteRoot, "返回主菜单", font, new Vector2(0, -110), new Vector2(300, 64), new Color(0.35f, 0.38f, 0.45f), () => Game.Instance.ResignToMenu());
        }

        Text levelCompleteTitle, levelCompleteDesc;
        GameObject levelCompleteNextBtn;

        public void ShowLevelComplete(int wave)
        {
            GameFlow.Enter(GamePhase.LevelComplete, "ShowLevelComplete");
            levelCompleteRoot.SetActive(true);
            if (levelCompleteNextBtn != null) levelCompleteNextBtn.SetActive(true);
            int level = LevelThemes.LevelForWave(wave);
            levelCompleteTitle.text = "第 " + level + " 关完成！";
            levelCompleteDesc.text = "已通过 " + wave + " 波，进入下一关";
        }

        // 打完第 5 关的关底大 Boss（第 100 波）：通关结算（复用关卡完成界面，去掉「进入下一关」）
        public void ShowGameCleared(int score, int wave)
        {
            GameFlow.Enter(GamePhase.GameCleared, "ShowGameCleared");
            levelCompleteRoot.SetActive(true);
            if (levelCompleteNextBtn != null) levelCompleteNextBtn.SetActive(false);
            levelCompleteTitle.text = "恭喜通关！";
            levelCompleteDesc.text = "已通过全部 5 关（" + wave + " 波） · 总分 " + score;
        }

        public void HideLevelComplete()
        {
            if (levelCompleteRoot != null) levelCompleteRoot.SetActive(false);
        }

        // ---------- 状态切换 ----------
        // 隐藏所有页面（用于状态切换）
        void HideAllPages()
        {
            if (toastGo != null) { toastGo.SetActive(false); toastTimer = 0f; }
            if (loginRoot != null) loginRoot.SetActive(false);
            if (registerRoot != null) registerRoot.SetActive(false);
            if (blessReplaceRoot != null) blessReplaceRoot.SetActive(false);
            menuRoot.SetActive(false);
            hudRoot.SetActive(false);
            gateRoot.SetActive(false);
            resultRoot.SetActive(false);
            if (waitingRoot != null) waitingRoot.SetActive(false);
            if (selectRoot != null) selectRoot.SetActive(false);
            if (roomRoot != null) roomRoot.SetActive(false);
            if (levelCompleteRoot != null) levelCompleteRoot.SetActive(false);
            if (levelSelectRoot != null) levelSelectRoot.SetActive(false);
            if (settingsRoot != null) settingsRoot.SetActive(false);
            if (confirmRoot != null) confirmRoot.SetActive(false);
            if (pauseRoot != null) pauseRoot.SetActive(false);
            if (loadingRoot != null) loadingRoot.SetActive(false);
            if (shopRoot != null) shopRoot.SetActive(false);
            if (supplyRoot != null) supplyRoot.SetActive(false);
        }

        public void ShowMenu()
        {
            GameFlow.Enter(GamePhase.MainMenu, "ShowMenu");
            HideAllPages();
            menuRoot.SetActive(true);
            PlayMusic(MusicManager.Menu);
        }

        public void ShowHud()
        {
            var g0 = Game.Instance;
            HideAllPages();
            // 残留的 TAB 面板会把它自己的 timeScale=0 留下来；显示 HUD 前先关闭并恢复
            if (tabPanel != null && tabPanel.activeSelf && (g0 == null || g0.mode == GameMode.Single)) SetTabPanel(false);
            hudRoot.SetActive(true);
            if (g0 != null && g0.mode == GameMode.Single && g0.running && !g0.paused && (g0.gate == null || !g0.gate.active)) Time.timeScale = 1f;
            // 若此刻祝福门正开着（例：第 4 关从第 61 波开始，StartRun 里 waves.wave=60 是 3 的倍数 → 先弹门），
            // HideAllPages 会把门一起藏掉，导致 running=false / timeScale=0 卡住（人物不动、也没怪）→ 把门重新显示出来。
            if (Game.Instance != null && Game.Instance.gate != null && Game.Instance.gate.active)
                ShowGate();
            // 玩家卡已移除（改为 TAB 面板），不再 RebuildPlayerHuds
        }

        public void ShowGate()
        {
            GameFlow.Enter(GamePhase.BlessingGate, "ShowGate");
            gateRoot.SetActive(true);
            PlayMusic(MusicManager.Gate);
            var g = Game.Instance.gate;
            // 顶部细条：波次 + 金币
            if (gateWaveText != null) gateWaveText.text = "第 " + (Game.Instance.waves.wave + 1) + " 波";
            int coins = 0;
            if (Game.Instance != null)
                foreach (var p in Game.Instance.players) if (p.isLocal) coins += p.stats.coins;
            if (gateCoinText != null) gateCoinText.text = "金币 " + coins;
            // 两张卡：图标 + 名称 + 描述 + 类别标签（诅咒/祝福区分）
            var defs = new[] { g.left, g.right };
            for (int i = 0; i < 2 && i < gateCards.Length; i++)
            {
                var d = defs[i];
                if (d == null) { gateCards[i].SetActive(false); continue; }
                gateCards[i].SetActive(true);
                if (gateIcons[i] != null)
                {
                    var sp = BlessingGateIcon(d);
                    gateIcons[i].sprite = sp;
                    gateIcons[i].enabled = sp != null;
                }
                if (gateNames[i] != null) gateNames[i].text = d.name;
                if (gateDescs[i] != null) gateDescs[i].text = d.desc;
                if (gateTags[i] != null)
                {
                    int haveLv = (Game.Instance.localPlayer != null && Game.Instance.localPlayer.stats != null) ? Game.Instance.localPlayer.stats.GetLevel(d.id) : 0;
                    if (d.isCurse)
                    {
                        gateTags[i].text = "诅咒 · 限时";
                        gateTags[i].color = new Color(0.55f, 0.28f, 0.42f);
                    }
                    else if (haveLv > 0)
                    {
                        gateTags[i].text = "已有 ×" + haveLv + " → ×" + (haveLv + 1);   // 已持有：选它 = 叠一层
                        gateTags[i].color = new Color(0.60f, 0.36f, 0.12f);
                    }
                    else
                    {
                        gateTags[i].text = IsArrowBlessing(d.id) ? "箭矢" : "被动";
                        gateTags[i].color = new Color(0.541f, 0.416f, 0.314f);
                    }
                }
            }
            // 初始：两张都常态（无选中态），点选后立即结算
            if (gateRerollBtn != null) gateRerollBtn.SetActive(!Game.Instance.gateRerollUsed);
            // 满 8 种后：显示「替换已有祝福」按钮（每局 3 次机会；用完显示为不可点）
            if (gateReplaceBtn != null)
            {
                var lpv = Game.Instance.localPlayer;
                bool kindsFull = lpv != null && lpv.stats != null && lpv.stats.OwnedBlessingKinds() >= GameConfig.MaxBlessingKinds;
                gateReplaceBtn.SetActive(kindsFull);
                if (kindsFull)
                {
                    bool hasLeft = Game.Instance.gateReplaceLeft > 0;
                    var rb = gateReplaceBtn.GetComponent<Button>();
                    if (rb != null) rb.interactable = hasLeft;
                    if (gateReplaceText != null) gateReplaceText.text = hasLeft ? ("替换已有祝福 · 剩 " + Game.Instance.gateReplaceLeft + " 次") : "替换次数已用完";
                }
            }
            PlayGateIntro();   // 出现动画：遮罩淡入 → 标题下落回弹 → 两张卡依次上滑淡入 → 重roll 按钮
        }

        // 祝福/诅咒图标（统一走 BlessingLibrary.IconName，与掉落物 / TAB 面板同一套文件）
        Sprite BlessingGateIcon(BlessingDef d)
        {
            if (d == null) return null;
            return BlessSprite(BlessingLibrary.IconName(d.id));
        }

        static readonly Dictionary<string, Sprite> blessGateCache = new Dictionary<string, Sprite>();
        static Sprite BlessSprite(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            if (blessGateCache.TryGetValue(key, out var s) && s != null) return s;
            var tex = Resources.Load<Texture2D>($"Sprites/blessing/{key}");
            if (tex == null) return null;
            tex.filterMode = FilterMode.Point;   // 像素图标：禁止双线性把边缘糊掉
            s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            blessGateCache[key] = s;
            return s;
        }

        static bool IsArrowBlessing(string id)
        {
            return id == "sharp_arrow" || id == "quick_draw" || id == "big_arrow" || id == "pierce"
                || id == "multishot" || id == "crit" || id == "life_arrow" || id == "explosive"
                || id == "arrow_echo" || id == "slow_time";
        }

        public void HideGate()
        {
            if (gateIntroCo != null) { StopCoroutine(gateIntroCo); gateIntroCo = null; ResetGateIntroState(); }
            gateRoot.SetActive(false);
            PlayMusic(MusicManager.Battle);
        }

        // ===== 祝福门「出现」动画（timeScale=0 时也能动：用 unscaledDeltaTime）=====
        void PlayGateIntro()
        {
            if (gateIntroCo != null) StopCoroutine(gateIntroCo);
            gateIntroCo = StartCoroutine(GateIntroRoutine());
        }

        static float EaseOutCubic(float x) { x = Mathf.Clamp01(x); float y = 1f - x; return 1f - y * y * y; }
        static float EaseOutBack(float x)
        {
            x = Mathf.Clamp01(x);
            const float c1 = 1.70158f, c3 = c1 + 1f;
            float y = x - 1f;
            return 1f + c3 * y * y * y + c1 * y * y;
        }

        static CanvasGroup GetOrAddCanvasGroup(GameObject go)
        {
            if (go == null) return null;
            var cg = go.GetComponent<CanvasGroup>();
            if (cg == null) cg = go.AddComponent<CanvasGroup>();
            return cg;
        }

        void ResetGateIntroState()
        {
            var dim = gateRoot.GetComponent<Image>();
            if (dim != null) dim.color = new Color(dim.color.r, dim.color.g, dim.color.b, 0.78f);
            if (gateTitle != null)
            {
                ((RectTransform)gateTitle.transform).anchoredPosition = gateTitleBase;
                var cg = gateTitle.GetComponent<CanvasGroup>(); if (cg != null) cg.alpha = 1f;
            }
            if (gateSubText != null)
            {
                ((RectTransform)gateSubText.transform).anchoredPosition = gateSubBase;
                var cg = gateSubText.GetComponent<CanvasGroup>(); if (cg != null) cg.alpha = 1f;
            }
            if (gateTipText != null)
            {
                ((RectTransform)gateTipText.transform).anchoredPosition = gateTipBase;
                var cg = gateTipText.GetComponent<CanvasGroup>(); if (cg != null) cg.alpha = 1f;
            }
            if (gateRerollBtn != null)
            {
                ((RectTransform)gateRerollBtn.transform).anchoredPosition = gateRerollBase;
                var cg = gateRerollBtn.GetComponent<CanvasGroup>(); if (cg != null) cg.alpha = 1f;
            }
            if (gateCards != null)
                for (int i = 0; i < gateCards.Length; i++)
                {
                    if (gateCards[i] == null) continue;
                    ((RectTransform)gateCards[i].transform).anchoredPosition = gateCardBase[i];
                    var cg = gateCards[i].GetComponent<CanvasGroup>();
                    if (cg != null) cg.alpha = 1f;
                }
        }

        System.Collections.IEnumerator GateIntroRoutine()
        {
            var dim = gateRoot.GetComponent<Image>();
            Color dimC = dim != null ? dim.color : new Color(0.16f, 0.11f, 0.07f, 0.78f);
            if (dim != null) dim.color = new Color(dimC.r, dimC.g, dimC.b, 0f);

            CanvasGroup titleCg = GetOrAddCanvasGroup(gateTitle != null ? gateTitle.gameObject : null);
            CanvasGroup subCg = GetOrAddCanvasGroup(gateSubText != null ? gateSubText.gameObject : null);
            CanvasGroup tipCg = GetOrAddCanvasGroup(gateTipText != null ? gateTipText.gameObject : null);
            CanvasGroup rerollCg = GetOrAddCanvasGroup(gateRerollBtn);
            CanvasGroup[] cardCgs = new CanvasGroup[gateCards != null ? gateCards.Length : 0];
            for (int i = 0; i < cardCgs.Length; i++)
            {
                cardCgs[i] = GetOrAddCanvasGroup(gateCards[i]);
                if (cardCgs[i] != null) cardCgs[i].alpha = 0f;
            }
            if (titleCg != null) titleCg.alpha = 0f;
            if (subCg != null) subCg.alpha = 0f;
            if (tipCg != null) tipCg.alpha = 0f;
            if (rerollCg != null) rerollCg.alpha = 0f;

            const float total = 0.62f;
            float t = 0f;
            while (t < total)
            {
                t += Time.unscaledDeltaTime;
                // 遮罩：透明 → 0.78（0.18s）
                if (dim != null) dim.color = new Color(dimC.r, dimC.g, dimC.b, Mathf.Lerp(0f, dimC.a, Mathf.Clamp01(t / 0.18f)));
                // 标题：从上方 36px 落下 + 回弹
                float kt = Mathf.Clamp01((t - 0.02f) / 0.34f);
                if (gateTitle != null) ((RectTransform)gateTitle.transform).anchoredPosition = gateTitleBase + new Vector2(0f, 36f * (1f - EaseOutBack(kt)));
                if (titleCg != null) titleCg.alpha = Mathf.Clamp01(t / 0.16f);
                // 副标题：从下方 14px 滑入 + 淡入
                float ks = EaseOutCubic((t - 0.08f) / 0.30f);
                if (gateSubText != null) ((RectTransform)gateSubText.transform).anchoredPosition = gateSubBase + new Vector2(0f, -14f * (1f - ks));
                if (subCg != null) subCg.alpha = Mathf.Clamp01((t - 0.08f) / 0.18f);
                // 两张卡：依次从下方 90px 滑入 + 淡入（间隔 0.10s）
                for (int i = 0; i < cardCgs.Length; i++)
                {
                    if (gateCards[i] == null) continue;
                    float kc = EaseOutCubic((t - 0.12f - i * 0.10f) / 0.32f);
                    ((RectTransform)gateCards[i].transform).anchoredPosition = gateCardBase[i] + new Vector2(0f, -90f * (1f - kc));
                    if (cardCgs[i] != null) cardCgs[i].alpha = Mathf.Clamp01((t - 0.12f - i * 0.10f) / 0.16f);
                }
                // 重roll 按钮：最后淡入 + 上滑
                float kr = EaseOutCubic((t - 0.34f) / 0.26f);
                if (gateRerollBtn != null) ((RectTransform)gateRerollBtn.transform).anchoredPosition = gateRerollBase + new Vector2(0f, -18f * (1f - kr));
                if (rerollCg != null) rerollCg.alpha = Mathf.Clamp01((t - 0.34f) / 0.18f);
                if (tipCg != null) tipCg.alpha = Mathf.Clamp01((t - 0.34f) / 0.2f);
                yield return null;
            }
            ResetGateIntroState();
            gateIntroCo = null;
        }

        public void ShowResult(int score, int wave)
        {
            GameFlow.Enter(GamePhase.Result, "ShowResult");
            HideAllPages();
            PlayMusic(MusicManager.Result);
            resultRoot.SetActive(true);
            resultTitle.text = "战斗结算";
            var g = Game.Instance;
            statWave.text = wave.ToString();
            statScore.text = score.ToString();
            statKill.text = g.totalKills.ToString();
            statCombo.text = g.maxCombo.ToString();
        }

        public void HideResult()
        {
            if (resultRoot != null) resultRoot.SetActive(false);
        }

        void RebuildPlayerHuds()
        {
            foreach (var h in playerHuds)
            {
                if (h.panel != null) Destroy(h.panel.gameObject);
                if (h.nameText != null) Destroy(h.nameText.gameObject);
                if (h.hpText != null) Destroy(h.hpText.gameObject);
                if (h.buffText != null) Destroy(h.buffText.gameObject);
                if (h.curseText != null) Destroy(h.curseText.gameObject);
            }
            playerHuds.Clear();

            var g = Game.Instance;
            var font = GetUIFont();
            foreach (var p in g.players)
            {
                var hud = new PlayerHud();
                // 左下玩家卡底板（card_clean 干净卡，锚左下，距左24距底24，220×150）
                hud.panel = new GameObject("PlayerCard");
                hud.panel.transform.SetParent(hudRoot.transform, false);
                var cardImg = hud.panel.AddComponent<Image>();
                var cardSpr = HudSprite("card_clean") ?? HudSprite("hud_player_card");
                if (cardSpr != null) { cardImg.sprite = cardSpr; cardImg.type = Image.Type.Sliced; }
                else cardImg.color = PanelPaper;
                cardImg.raycastTarget = false;
                {
                    var prt = (RectTransform)hud.panel.transform;
                    prt.anchorMin = new Vector2(0f, 0f); prt.anchorMax = new Vector2(0f, 0f);
                    prt.pivot = new Vector2(0f, 0f);
                    prt.anchoredPosition = new Vector2(24 + (p.playerId * 240f), 24);
                    prt.sizeDelta = new Vector2(220, 150);
                }

                // 护盾条（蓝色，血条上方，默认隐藏，有护盾才显示）
                var shFrame = MakeBarFrame(hud.panel, new Vector2(14, 14), new Vector2(192, 10));
                hud.shieldBar = shFrame;
                hud.shieldFill = MakeFilledBar(shFrame, HudSprite("hud_shield_fill_blue") ?? null, new Color(0.42f, 0.66f, 0.85f));
                shFrame.SetActive(false);

                // 生命血条（深棕外框 + 绿色填充）
                var hpFrame = MakeBarFrame(hud.panel, new Vector2(14, 28), new Vector2(192, 18));
                var frameSpr = HudSprite("hud_hp_bar_frame");
                if (frameSpr != null) { hpFrame.GetComponent<Image>().sprite = frameSpr; hpFrame.GetComponent<Image>().type = Image.Type.Sliced; }
                hud.hpFill = MakeFilledBar(hpFrame, HudSprite("hud_hp_fill_green") ?? null, new Color(0.44f, 0.68f, 0.35f));

                // HP 数值（右对齐压在血条右侧，深棕描边）
                hud.hpText = MakeText(hud.panel, "", font, 13, Vector2.zero, TextAnchor.MiddleRight);
                hud.hpText.color = TextPrimary;
                AddPixelOutline(hud.hpText, new Color(0.97f, 0.89f, 0.73f, 0.9f));
                {
                    var rt = (RectTransform)hud.hpText.transform;
                    rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(0f, 1f);
                    rt.pivot = new Vector2(1f, 0.5f);
                    rt.anchoredPosition = new Vector2(206, -37);
                    rt.sizeDelta = new Vector2(70, 18);
                }

                // 头像小方块 40×40 + 角色名 + 编号牌
                var avatarTex = PortraitTex(p.stats.character != null ? p.stats.character.id : CharacterId.Lan);
                if (avatarTex != null)
                {
                    var avGo = new GameObject("Avatar");
                    avGo.transform.SetParent(hud.panel.transform, false);
                    var avImg = avGo.AddComponent<RawImage>();
                    avImg.texture = avatarTex;
                    var avRt = avGo.GetComponent<RectTransform>();
                    avRt.anchorMin = new Vector2(0f, 1f); avRt.anchorMax = new Vector2(0f, 1f);
                    avRt.pivot = new Vector2(0f, 1f);
                    avRt.anchoredPosition = new Vector2(16, -62);
                    avRt.sizeDelta = new Vector2(40, 40);
                }
                hud.nameText = MakeText(hud.panel, p.displayName, font, 20, Vector2.zero, TextAnchor.MiddleLeft);
                hud.nameText.color = TextPrimary;
                hud.nameText.fontStyle = FontStyle.Bold;
                {
                    var rt = (RectTransform)hud.nameText.transform;
                    rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(0f, 1f);
                    rt.pivot = new Vector2(0f, 0.5f);
                    rt.anchoredPosition = new Vector2(66, -76);
                    rt.sizeDelta = new Vector2(70, 30);
                }
                // 编号牌 P1/P2
                var badgeSpr = HudSprite("hud_p1_badge");
                var badge = new GameObject("Badge");
                badge.transform.SetParent(hud.panel.transform, false);
                var bImg = badge.AddComponent<Image>();
                if (badgeSpr != null) bImg.sprite = badgeSpr;
                else bImg.color = PanelBorder;
                bImg.raycastTarget = false;
                var brt = badge.GetComponent<RectTransform>();
                brt.anchorMin = new Vector2(0f, 1f); brt.anchorMax = new Vector2(0f, 1f);
                brt.pivot = new Vector2(0f, 0.5f);
                brt.anchoredPosition = new Vector2(140, -76);
                brt.sizeDelta = new Vector2(44, 26);
                var bText = MakeText(badge, "P" + (p.playerId + 1), font, 13, Vector2.zero, TextAnchor.MiddleCenter);
                bText.color = new Color(0.97f, 0.89f, 0.73f);

                // 祝福行（绿色标签 + 文字，默认隐藏，有祝福才显示）
                var buffTag = MakeTag(hud.panel, HudSprite("hud_buff_tag"), new Vector2(16, 100), new Vector2(76, 24));
                hud.buffTag = buffTag;
                buffTag.SetActive(false);
                hud.buffText = MakeText(hud.panel, "", font, 13, Vector2.zero, TextAnchor.MiddleLeft);
                hud.buffText.color = new Color(0.30f, 0.50f, 0.26f);
                {
                    var rt = (RectTransform)hud.buffText.transform;
                    rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(0f, 1f);
                    rt.pivot = new Vector2(0f, 0.5f);
                    rt.anchoredPosition = new Vector2(96, -112);
                    rt.sizeDelta = new Vector2(112, 20);
                }

                // 负面行（紫色标签 + 文字，默认隐藏，有负面才显示）
                var debuffTag = MakeTag(hud.panel, HudSprite("hud_debuff_tag"), new Vector2(16, 126), new Vector2(76, 24));
                hud.debuffTag = debuffTag;
                debuffTag.SetActive(false);
                hud.curseText = MakeText(hud.panel, "", font, 13, Vector2.zero, TextAnchor.MiddleLeft);
                hud.curseText.color = new Color(0.50f, 0.34f, 0.62f);
                {
                    var rt = (RectTransform)hud.curseText.transform;
                    rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(0f, 1f);
                    rt.pivot = new Vector2(0f, 0.5f);
                    rt.anchoredPosition = new Vector2(96, -138);
                    rt.sizeDelta = new Vector2(112, 20);
                }

                playerHuds.Add(hud);
            }
        }

        // 血条外框（深棕凹槽）
        GameObject MakeBarFrame(GameObject parent, Vector2 posFromTopLeft, Vector2 size)
        {
            var go = new GameObject("BarFrame");
            go.transform.SetParent(parent.transform, false);
            var img = go.AddComponent<Image>();
            img.color = new Color(0.29f, 0.20f, 0.13f); // 深棕凹槽
            img.raycastTarget = false;
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 0.5f);
            rt.anchoredPosition = new Vector2(posFromTopLeft.x, -posFromTopLeft.y);
            rt.sizeDelta = size;
            return go;
        }

        // 血条填充（绿色/蓝色，九宫格拉伸，Filled 类型）
        Image MakeFilledBar(GameObject frame, Sprite fillSpr, Color fallbackColor)
        {
            var fill = new GameObject("Fill");
            fill.transform.SetParent(frame.transform, false);
            var img = fill.AddComponent<Image>();
            if (fillSpr != null) { img.sprite = fillSpr; img.type = Image.Type.Sliced; }
            else img.color = fallbackColor;
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Horizontal;
            img.fillAmount = 1f;
            img.raycastTarget = false;
            SetStretch(fill, 2, 2, 2, 2);
            return img;
        }

        // 简化版填充条（纯色，用程序 1×1 白图作 sprite 才能让 Filled.fillAmount 生效）
        Image MakeFilledBar2(GameObject frame, Color color)
        {
            var fill = new GameObject("Fill");
            fill.transform.SetParent(frame.transform, false);
            var img = fill.AddComponent<Image>();
            img.sprite = Gfx.WhitePixel();
            img.color = color;
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Horizontal;
            img.fillOrigin = (int)Image.OriginHorizontal.Left;
            img.fillAmount = 1f;
            img.raycastTarget = false;
            // 边距：小条用 4px（18 高血条留 10 高填充、12 高经验条留 4 高填充），需避开底板描边
            SetStretch(fill, 4, 4, 4, 4);
            // fill 排到框描边之下（先渲染填充，后渲染框覆盖）
            fill.transform.SetAsFirstSibling();
            return img;
        }

        // 刷新 TAB 角色面板内容
        // 图标文件名统一用 BlessingLibrary.IconName（与掉落物一致）
        static string BlessIconName(string id)
        {
            return BlessingLibrary.IconName(id);
        }

        static Sprite BlessIconSprite(string id)
        {
            string fn = BlessIconName(id);
            if (string.IsNullOrEmpty(fn)) return null;
            return BlessSprite(fn) ?? HudTab(fn);
        }

        void RefreshTabPanel()
        {
            if (tabPanel == null || !tabPanel.activeSelf) return;
            var g = Game.Instance;
            if (g == null || g.players == null || g.players.Count == 0) return;
            var p = g.localPlayer != null ? g.localPlayer : g.players[0];
            if (p == null || p.stats == null) return;
            var s = p.stats;
            // 头像
            if (tabAvatarImg != null)
            {
                var tex = PortraitTex(s.character != null ? s.character.id : CharacterId.Lan);
                if (tex != null) tabAvatarImg.texture = tex;
            }
            if (tabNameText != null) tabNameText.text = s.displayName;
            if (tabLevelText != null) tabLevelText.text = "Lv." + (s.expSystem != null ? s.expSystem.level : 1) + "  弓手";
            // 生命/经验纯文字（迷你进度条已去掉）
            if (tabHpText != null) tabHpText.text = "生命 " + (int)s.hp + "/" + (int)s.maxHp;
            if (tabExpText != null && s.expSystem != null)
                tabExpText.text = s.expSystem.level >= PlayerExp.MaxLevel
                    ? ("经验 MAX · 溢出 " + (int)s.expSystem.overflowExp + "/100 → 回血")
                    : ("经验 " + s.expSystem.currentExp + "/" + s.expSystem.expToNext);
            // 属性三行：攻击 / 护盾 / 暴击
            if (tabAttrTexts != null && tabAttrTexts.Length >= 21)
            {
                // ===== 左列 10 项：战斗属性（含诅咒加成）=====
                if (tabAttrTexts[0] != null) tabAttrTexts[0].text = ((int)(s.Damage * s.CurseAtkMult())).ToString();
                if (tabAttrTexts[1] != null) tabAttrTexts[1].text = ((int)(s.atkSpeedMult * s.CurseAtkSpeedMult() * 100)) + "%";
                if (tabAttrTexts[2] != null) tabAttrTexts[2].text = ((int)((s.critChance + s.CurseBonusCrit()) * 100)) + "%";
                if (tabAttrTexts[3] != null) tabAttrTexts[3].text = ((int)(s.critMult * 100)) + "%";
                if (tabAttrTexts[4] != null) tabAttrTexts[4].text = ((int)s.maxHp).ToString();
                if (tabAttrTexts[5] != null) tabAttrTexts[5].text = s.ShieldDisabled() ? "失效" : ((int)s.shieldMax).ToString();   // 破碎护甲：护盾失效
                if (tabAttrTexts[6] != null) tabAttrTexts[6].text = ((int)(s.EffectiveMoveSpeedMult() * 100)) + "%";
                if (tabAttrTexts[7] != null) tabAttrTexts[7].text = (s.pierce + s.CurseBonusPierce()).ToString();
                if (tabAttrTexts[8] != null) tabAttrTexts[8].text = (s.multishot + s.CurseBonusMultishot()).ToString();
                if (tabAttrTexts[9] != null) tabAttrTexts[9].text = s.NoLifeSteal() ? "0%" : ((int)(s.lifeSteal * 100)) + "%";   // 血怒：无法吸血

                // ===== 右列 10 项：其他加成（祝福 / 诅咒的剩余数值效果）=====
                if (tabAttrTexts[10] != null) tabAttrTexts[10].text = (s.GetLevel("wealth") * 15) + "%";                             // 财富眷顾：金币掉落 +15%/层
                if (tabAttrTexts[11] != null) tabAttrTexts[11].text = Mathf.RoundToInt((1f - s.IncomingDamageMult()) * 100f) + "%";  // 受伤减免：磐石护佑 8%/层 + 砚被动 20% + 破碎护甲 −50%
                if (tabAttrTexts[12] != null) tabAttrTexts[12].text = Mathf.RoundToInt(s.MagnetRadius / GameConfig.MagnetRadius * 100f) + "%";   // 拾取范围：磁吸之心 +30%/层；狂暴疾行 ×0.6
                if (tabAttrTexts[13] != null) tabAttrTexts[13].text = s.GetLevel("regen") + " HP/s";                                 // 再生：每秒回复 1 HP/层
                if (tabAttrTexts[14] != null) tabAttrTexts[14].text = (s.GetLevel("lucky_gift") * 10) + "%";                        // 幸运馈赠：掉落率 +10%/层
                if (tabAttrTexts[15] != null) tabAttrTexts[15].text = Mathf.RoundToInt(s.EnemySpeedMult * 100f) + "%";              // 时光减缓：敌人移速 −10%/层
                if (tabAttrTexts[16] != null) tabAttrTexts[16].text = Mathf.RoundToInt((1f + 0.15f * s.GetLevel("big_arrow")) * 100f) + "%";   // 箭矢扩大：体积 +15%/层
                if (tabAttrTexts[17] != null) tabAttrTexts[17].text = s.GetLevel("explosive") > 0 ? (s.HasCurse("curse_shadow") ? "已获得 ×2" : "已获得") : "无";   // 爆裂箭（暗影侵蚀：爆裂翻倍）
                if (tabAttrTexts[18] != null) tabAttrTexts[18].text = (s.GetLevel("arrow_echo") * 25) + "%";                        // 箭之回响：25%/层 追击
                if (tabAttrTexts[19] != null) tabAttrTexts[19].text = s.CurseDotPerSecond() > 0f ? ((s.CurseDotPerSecond() / Mathf.Max(1f, s.maxHp) * 100f).ToString("0.#") + "%/s") : "0%/s";   // 血怒诅咒：每秒掉血
                if (tabAttrTexts[20] != null) tabAttrTexts[20].text = s.GetLevel("sober") > 0 ? "已获得" : "无";                 // 战场清醒：即时清除全部诅咒
            }
            // 祝福/诅咒图标格：只在数据变化时重建（否则每帧 Destroy 会打断悬停事件，提示条不消失）
            var sig = new System.Text.StringBuilder();
            if (s.blessings != null)
                foreach (var kv in s.blessings) sig.Append(kv.Key).Append(':').Append(kv.Value).Append('|');
            var csig = new System.Text.StringBuilder();
            if (s.curses != null)
                foreach (var c in s.curses) csig.Append(c.def.id).Append('|');
            string sigStr = sig.ToString() + "#" + csig.ToString();
            if (sigStr != _lastBlessSig)
            {
                _lastBlessSig = sigStr;
                HideTabTip();   // 图标格重建（祝福/诅咒到期或新获得）时，旧的悬停说明条一并收起，避免残留旧描述
                RefillBlessGrid(s);
                RefillCurseGrid(s);
            }
        }

        string _lastBlessSig = "";

        // 悬浮说明条（TAB 面板内底部，显示悬停的祝福/诅咒信息）
        GameObject tabHoverTip;
        Text tabHoverTipText;
        RawImage tabHoverTipIcon;

        void EnsureTabHoverTip(GameObject panel)
        {
            if (tabHoverTip != null) return;
            tabHoverTip = MakePanel(panel, new Vector2(0, 0), new Vector2(384, 48), new Color(0.16f, 0.10f, 0.05f, 0.92f));
            {
                var rt = (RectTransform)tabHoverTip.transform;
                rt.anchorMin = new Vector2(0.5f, 0f); rt.anchorMax = new Vector2(0.5f, 0f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = new Vector2(0, 36);
            }
            var iconGo = new GameObject("TipIcon");
            iconGo.transform.SetParent(tabHoverTip.transform, false);
            tabHoverTipIcon = iconGo.AddComponent<RawImage>();
            {
                var rt = (RectTransform)iconGo.transform;
                rt.anchorMin = new Vector2(0f, 0.5f); rt.anchorMax = new Vector2(0f, 0.5f);
                rt.pivot = new Vector2(0f, 0.5f);
                rt.anchoredPosition = new Vector2(10, 0);
                rt.sizeDelta = new Vector2(32, 32);
            }
            tabHoverTipText = MakeText(tabHoverTip, "", GetUIFont(), 13, Vector2.zero, TextAnchor.MiddleLeft);
            tabHoverTipText.color = new Color(0.96f, 0.89f, 0.75f);
            tabHoverTipText.horizontalOverflow = HorizontalWrapMode.Wrap;
            {
                var rt = (RectTransform)tabHoverTipText.transform;
                rt.anchorMin = new Vector2(0f, 0.5f); rt.anchorMax = new Vector2(1f, 0.5f);
                rt.pivot = new Vector2(0f, 0.5f);
                rt.offsetMin = new Vector2(50, 0);
                rt.offsetMax = new Vector2(-8, 0);
            }
            tabHoverTip.SetActive(false);
        }

        // 显示/隐藏悬浮说明
        void ShowTabTip(BlessingDef def, int layers, bool isCurse)
        {
            if (tabHoverTip == null || def == null) return;
            var iconSp = BlessIconSprite(def.id);
            if (tabHoverTipIcon != null)
            {
                tabHoverTipIcon.texture = iconSp != null ? iconSp.texture : null;
                tabHoverTipIcon.enabled = iconSp != null;
                if (iconSp != null)
                {
                    // RawImage 不随宽高比自适应：用 uvRect 做居中留边（不拉伸图标）
                    var t = iconSp.texture;
                    float tw = t.width, th = t.height;
                    tabHoverTipIcon.uvRect = tw >= th
                        ? new Rect(0f, (1f - th / tw) * 0.5f, 1f, th / tw)
                        : new Rect((1f - tw / th) * 0.5f, 0f, tw / th, 1f);
                }
            }
            string layerInfo = layers > 1 ? " ×" + layers : "";
            string prefix = isCurse ? "【诅咒】" : "";
            tabHoverTipText.text = prefix + def.name + layerInfo + "　" + def.desc;
            tabHoverTip.SetActive(true);
            tabHoverTip.transform.SetAsLastSibling();
        }

        void HideTabTip()
        {
            if (tabHoverTip != null) tabHoverTip.SetActive(false);
        }

        // 给格子挂悬停事件
        void AttachHover(GameObject slot, System.Action onEnter, System.Action onExit)
        {
            var trigger = slot.AddComponent<UnityEngine.EventSystems.EventTrigger>();
            var enter = new UnityEngine.EventSystems.EventTrigger.Entry { eventID = UnityEngine.EventSystems.EventTriggerType.PointerEnter };
            enter.callback.AddListener(_ => onEnter());
            trigger.triggers.Add(enter);
            var exit = new UnityEngine.EventSystems.EventTrigger.Entry { eventID = UnityEngine.EventSystems.EventTriggerType.PointerExit };
            exit.callback.AddListener(_ => onExit());
            trigger.triggers.Add(exit);
        }

        // 填祝福格（8 格固定，按获得顺序，空槽 34% 暗态；悬停显示信息）
        void RefillBlessGrid(PlayerStats s)
        {
            if (blessGridRoot == null) return;
            EnsureTabHoverTip(blessGridRoot.transform.parent.gameObject);
            // 清空旧格子
            for (int i = blessGridRoot.transform.childCount - 1; i >= 0; i--)
                Destroy(blessGridRoot.transform.GetChild(i).gameObject);
            // 收集已获祝福（按获得顺序 = blessings 字典插入顺序）
            var owned = new List<KeyValuePair<string, int>>();
            if (s.blessings != null)
                foreach (var kv in s.blessings) if (kv.Value > 0) owned.Add(kv);
            // 生成 8 格
            for (int i = 0; i < 8; i++)
            {
                var slot = new GameObject("Slot" + i);
                slot.transform.SetParent(blessGridRoot.transform, false);
                var img = slot.AddComponent<Image>();
                img.raycastTarget = false;
                img.preserveAspect = true;
                if (i < owned.Count)
                {
                    var kv = owned[i];
                    var icon = BlessIconSprite(kv.Key);
                    if (icon != null) img.sprite = icon;
                    else img.color = new Color(0.9f, 0.85f, 0.7f, 1f);
                    var def = BlessingLibrary.Get(kv.Key);
                    var capturedDef = def;
                    int capturedLayers = kv.Value;
                    // 悬停显示祝福信息（图标格可接收射线）
                    img.raycastTarget = true;
                    AttachHover(slot,
                        () => ShowTabTip(capturedDef, capturedLayers, false),
                        () => HideTabTip());
                    // 角标层数
                    if (kv.Value > 1)
                    {
                        MakeBadge(slot, kv.Value);
                    }
                }
                else
                {
                    // 空槽：34% 暗态
                    img.color = new Color(0.6f, 0.56f, 0.5f, 0.34f);
                }
            }
        }

        // 填诅咒格（4 格固定，按固定顺序：血怒/破碎/狂暴/暗影；悬停显示信息）
        void RefillCurseGrid(PlayerStats s)
        {
            if (curseGridRoot == null) return;
            EnsureTabHoverTip(curseGridRoot.transform.parent.gameObject);
            for (int i = curseGridRoot.transform.childCount - 1; i >= 0; i--)
                Destroy(curseGridRoot.transform.GetChild(i).gameObject);
            // 按获得顺序从左往右填（原来按固定顺序找槽位，只拿到狂暴疾行时会空出前两格、显示在第 3 格）
            var curseIds = new List<string>();
            if (s.curses != null)
                foreach (var c in s.curses)
                {
                    if (c.def == null) continue;
                    if (!curseIds.Contains(c.def.id)) curseIds.Add(c.def.id);
                }
            for (int i = 0; i < 4; i++)
            {
                var slot = new GameObject("Curse" + i);
                slot.transform.SetParent(curseGridRoot.transform, false);
                var img = slot.AddComponent<Image>();
                img.raycastTarget = false;
                img.preserveAspect = true;
                bool owned = i < curseIds.Count;
                if (owned)
                {
                    string cid = curseIds[i];
                    var icon = BlessIconSprite(cid);
                    if (icon != null) img.sprite = icon;
                    else img.color = new Color(0.5f, 0.32f, 0.58f, 1f);
                    var def = BlessingLibrary.Get(cid);
                    var capturedDef = def;
                    img.raycastTarget = true;
                    AttachHover(slot,
                        () => ShowTabTip(capturedDef, 1, true),
                        () => HideTabTip());
                }
                else
                {
                    img.color = new Color(0.6f, 0.56f, 0.5f, 0.34f);
                }
            }
        }

        GameObject MakeBadge(GameObject parent, int count)
        {
            var badge = new GameObject("Badge");
            badge.transform.SetParent(parent.transform, false);
            var img = badge.AddComponent<Image>();
            img.color = new Color(0.16f, 0.10f, 0.05f, 0.95f);
            var rt = badge.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(1f, 0f); rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(1f, 0f);
            rt.anchoredPosition = new Vector2(2, 2);
            rt.sizeDelta = new Vector2(16, 16);
            var t = MakeText(badge, count.ToString(), GetUIFont(), 10, Vector2.zero, TextAnchor.MiddleCenter);
            t.color = Color.white;
            return badge;
        }

        // 标签牌（祝福/负面）
        GameObject MakeTag(GameObject parent, Sprite tagSpr, Vector2 posFromTopLeft, Vector2 size)
        {
            var go = new GameObject("Tag");
            go.transform.SetParent(parent.transform, false);
            var img = go.AddComponent<Image>();
            if (tagSpr != null) img.sprite = tagSpr;
            else img.color = new Color(0.6f, 0.55f, 0.5f);
            img.raycastTarget = false;
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 0.5f);
            rt.anchoredPosition = new Vector2(posFromTopLeft.x, -posFromTopLeft.y);
            rt.sizeDelta = size;
            return go;
        }

        // 锚定画布底部的辅助（x 偏移、bottomUp 距底高度、宽、高）
        void AnchorToBottom(GameObject go, float x, float bottomUp, float w, float h)
        {
            var rt = (RectTransform)go.transform;
            rt.anchorMin = new Vector2(0.5f, 0f); rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(x, bottomUp);
            rt.sizeDelta = new Vector2(w, h);
        }

        // 给所有按钮自动挂上「悬停放大 / 按下回弹」反馈（每 20 帧扫一次，覆盖动态重建的商店 / 祝福替换卡片等）
        void ScanAndAttachButtonFx()
        {
            if (canvas == null) return;
            foreach (var b in canvas.GetComponentsInChildren<Button>(true))
                if (b.GetComponent<UIButtonFx>() == null) UIButtonFx.Attach(b);
        }

        void Update()
        {
            var g = Game.Instance;
            if (g == null) return;

            // 兜底：鼠标按在登录/注册输入框上时强制选中并聚焦（不依赖 EventSystem 的默认点击行为）
            if (Input.GetMouseButtonDown(0))
            {
                if (loginRoot != null && loginRoot.activeSelf) { TryFocusInput(loginAccountInput); TryFocusInput(loginPasswordInput); }
                if (registerRoot != null && registerRoot.activeSelf) { TryFocusInput(regAccountInput); TryFocusInput(regPasswordInput); TryFocusInput(regConfirmInput); }
            }

            // 联机等待页：客机的搜索/连接状态实时显示（搜索房间 → 连接主机 → 已连接 / 失败原因）
            if (waitingRoot != null && waitingRoot.activeSelf && g.mode == GameMode.Client && g.net != null)
            {
                string st = g.net.partnerJoined ? "已连接主机" : g.net.status;
                if (!string.IsNullOrEmpty(st) && st != _lastWaitStatus)
                {
                    _lastWaitStatus = st;
                    if (waitingText != null) waitingText.text = st;
                }
            }

            if (toastTimer > 0f)
            {
                toastTimer -= Time.unscaledDeltaTime;
                if (toastCg != null) toastCg.alpha = Mathf.Clamp01(toastTimer / 0.35f);
                if (toastTimer <= 0f && toastGo != null) toastGo.SetActive(false);
            }
            if (++btnFxScanTick >= 20) { btnFxScanTick = 0; ScanAndAttachButtonFx(); }

            // 加载动画推进
            UpdateLoading();

            // 房间号数字键盘输入（联机页时）
            if (roomRoot != null && roomRoot.activeSelf)
            {
                for (int k = 0; k <= 9; k++)
                {
                    KeyCode kc = (KeyCode)((int)KeyCode.Alpha0 + k);
                    KeyCode kp = (KeyCode)((int)KeyCode.Keypad0 + k);
                    if (Input.GetKeyDown(kc) || Input.GetKeyDown(kp))
                    {
                        if (typedRoomCode.Length < 4)
                        {
                            typedRoomCode += k.ToString();
                            RefreshRoomCodeSlots();
                        }
                    }
                }
                if (Input.GetKeyDown(KeyCode.Backspace) && typedRoomCode.Length > 0)
                {
                    typedRoomCode = typedRoomCode.Substring(0, typedRoomCode.Length - 1);
                    RefreshRoomCodeSlots();
                }
            }

            // 祝福门输入（替换界面打开时屏蔽，避免空格/1/2 误触底下的祝福门）
            if (g.gate.active && gateRoot.activeSelf && g.PendingBlessDef == null)
            {
                if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1)) g.ChooseBlessing(0);
                else if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2)) g.ChooseBlessing(1);
            }

            // 消耗品快捷栏刷新（HUD 显示时）
            if (hudRoot.activeSelf) RefreshConsumablesHud();

            if (!hudRoot.activeSelf) return;

            // 数字键 1：使用生命药水（祝福门打开时优先给门用，见上；暂停/面板打开时不响应）
            if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1))
            {
                bool blocked = (g.gate != null && g.gate.active)
                               || (pauseRoot != null && pauseRoot.activeSelf)
                               || (confirmRoot != null && confirmRoot.activeSelf);
                if (!blocked) UsePotionFromHud();
            }

            // TAB 键：打开/关闭角色面板（暂停页打开时不响应，互斥）
            if (Input.GetKeyDown(KeyCode.Tab))
            {
                if (pauseRoot == null || !pauseRoot.activeSelf)
                {
                    ToggleTabPanel();
                }
            }
            // Esc 关闭 TAB 面板统一由 Game.Update 处理（避免与暂停切换重复触发）

            // 仅当值变化时更新文本，避免每帧字符串分配造成 GC 卡顿
            int w = g.waves.wave > 0 ? g.waves.wave : 1;
            if (w != _lastWave) { _lastWave = w; waveText.text = "第 " + w + " 波"; }
            if (g.score != _lastScore) { _lastScore = g.score; scoreText.text = g.score.ToString(); }
            int coins = 0;
            foreach (var p in g.players) coins += p.stats.coins;
            if (coins != _lastCoins) { _lastCoins = coins; coinText.text = coins.ToString(); }

            if (g.notifyText != _lastNotify) { _lastNotify = g.notifyText; notifyText.text = g.notifyText; }

            // 本地玩家血条/经验条（底部双条）
            var lp = g.localPlayer != null ? g.localPlayer : (g.players.Count > 0 ? g.players[0] : null);
            if (lp != null && lp.stats != null)
            {
                var s = lp.stats;
                if (hudHpFill != null) hudHpFill.fillAmount = s.maxHp > 0 ? s.hp / s.maxHp : 0f;
                // 护盾段：宽度 = 护盾 / 最大生命（最多铺满），数字显示在灰段的中间
                if (hudShieldFill != null && hudShieldText != null)
                {
                    float sh = Mathf.Max(0f, s.shield);
                    float sr = s.maxHp > 0f ? Mathf.Clamp01(sh / s.maxHp) : 0f;
                    hudShieldFill.fillAmount = sr;
                    // 血条填充区域宽 292（300 底板左右各留 4px），左缘在 x=-146（相对血条中心）
                    float cx = -146f + 292f * sr * 0.5f;
                    ((RectTransform)hudShieldText.transform).anchoredPosition = new Vector2(sr > 0f ? cx : -146f, 0f);
                    int shInt = Mathf.CeilToInt(sh);
                    if (shInt != _lastShieldBottom)
                    {
                        _lastShieldBottom = shInt;
                        hudShieldText.text = shInt > 0 ? shInt.ToString() : "";
                    }
                }
                if (hudExpFill != null && s.expSystem != null)
                {
                    bool isMaxLv = s.expSystem.level >= PlayerExp.MaxLevel;
                    // 满级后经验条改为显示「溢出经验 → 回血」的进度（每 100 点回 2% 最大生命）
                    hudExpFill.fillAmount = isMaxLv ? Mathf.Clamp01(s.expSystem.overflowExp / PlayerExp.OverflowHealEvery)
                                                    : (s.expSystem.expToNext > 0 ? (float)s.expSystem.currentExp / s.expSystem.expToNext : 1f);
                }
                if (hudExpText != null && s.expSystem != null)
                {
                    bool isMax = s.expSystem.level >= PlayerExp.MaxLevel;
                    int curExp = s.expSystem.currentExp, nextExp = s.expSystem.expToNext;
                    int ovf = isMax ? (int)s.expSystem.overflowExp : 0;
                    if (isMax != _lastExpMax || curExp != _lastExpCur || nextExp != _lastExpNext || ovf != _lastExpOvf)
                    {
                        _lastExpMax = isMax; _lastExpCur = curExp; _lastExpNext = nextExp; _lastExpOvf = ovf;
                        hudExpText.text = isMax ? ("MAX · 回血 " + ovf + "/100") : curExp + "/" + nextExp;
                    }
                }
                if (hudHpText != null)
                {
                    int hpInt = (int)s.hp;
                    if (hpInt != _lastHpBottom || (int)s.maxHp != _lastMaxHpBottom)
                    {
                        _lastHpBottom = hpInt; _lastMaxHpBottom = (int)s.maxHp;
                        hudHpText.text = hpInt + "/" + (int)s.maxHp;
                    }
                }
                // TAB 面板打开时刷新内容
                if (tabPanel != null && tabPanel.activeSelf) RefreshTabPanel();
            }

            Enemy boss = null;
            foreach (var e in g.activeEnemies) if (e.isBoss) { boss = e; break; }
            if (boss != null)
            {
                if (!_bossBarShown) { _bossBarShown = true; bossBar.SetActive(true); }
                float ratio = boss.maxHp > 0 ? Mathf.Clamp01(boss.hp / boss.maxHp) : 0f;
                if (bossBarFill != null) bossBarFill.fillAmount = ratio;
            }
            else if (_bossBarShown) { _bossBarShown = false; bossBar.SetActive(false); }

            for (int i = 0; i < playerHuds.Count && i < g.players.Count; i++)
            {
                var h = playerHuds[i];
                var p = g.players[i];
                var s = p.stats;
                h.hpFill.fillAmount = s.maxHp > 0 ? s.hp / s.maxHp : 0f;
                h.shieldFill.fillAmount = s.shieldMax > 0 ? s.shield / s.shieldMax : 0f;
                // 护盾条：有护盾才显示（变化时才 SetActive）
                bool shOn = s.shield > 0f;
                if (shOn != h._shieldOn) { h._shieldOn = shOn; if (h.shieldBar != null) h.shieldBar.SetActive(shOn); }
                int hpInt = (int)s.hp;
                if (hpInt != h._lastHp || (int)s.maxHp != h._lastMaxHp)
                {
                    h._lastHp = hpInt; h._lastMaxHp = (int)s.maxHp;
                    h.hpText.text = hpInt + "/" + (int)s.maxHp + (s.shield > 0 ? " 盾" + (int)s.shield : "");
                }
                bool alive = s.Alive;
                if (alive != h._lastAlive)
                {
                    h._lastAlive = alive;
                    h.nameText.color = alive ? TextPrimary : new Color(1f, 0.4f, 0.4f);
                    if (!alive) h.hpText.text = "倒地 · 队友靠近按 E";
                }
            }

            // 祝福/诅咒摘要低频更新（每 0.2 秒），避免每帧 List/字符串分配造成 GC 卡顿
            hudTextTimer -= Time.deltaTime;
            if (hudTextTimer <= 0f)
            {
                hudTextTimer = 0.2f;
                for (int i = 0; i < playerHuds.Count && i < g.players.Count; i++)
                {
                    var h = playerHuds[i];
                    var p = g.players[i];
                    var s = p.stats;
                    bool hasBuff = s.blessings != null && HasAnyBlessing(s);
                    bool hasCurse = s.curses != null && s.curses.Count > 0;
                    // 无祝福：隐藏绿标签，只显示灰字「无」
                    if (h.buffTag != null) h.buffTag.SetActive(hasBuff);
                    h.buffText.text = hasBuff ? BlessingSummary(s) : "无";
                    h.buffText.color = hasBuff ? new Color(0.30f, 0.50f, 0.26f) : new Color(0.60f, 0.54f, 0.48f);
                    // 无负面：隐藏紫标签，只显示灰字「无」
                    if (h.debuffTag != null) h.debuffTag.SetActive(hasCurse);
                    h.curseText.text = hasCurse ? CurseSummary(s) : "无";
                    h.curseText.color = hasCurse ? new Color(0.50f, 0.34f, 0.62f) : new Color(0.60f, 0.54f, 0.48f);
                }
            }
        }

        bool HasAnyBlessing(PlayerStats s)
        {
            if (s.blessings == null) return false;
            foreach (var kv in s.blessings)
                if (kv.Value > 0) return true;
            return false;
        }

        string BlessingSummary(PlayerStats s)
        {
            var parts = new List<string>();
            foreach (var kv in s.blessings)
                if (kv.Value > 0) parts.Add(BlessingLibrary.Get(kv.Key).name + "×" + kv.Value);
            return parts.Count == 0 ? "无" : string.Join(" ", parts);
        }

        string CurseSummary(PlayerStats s)
        {
            var parts = new List<string>();
            foreach (var c in s.curses)
                parts.Add(c.def.name + "(" + (int)c.remaining + "s)");
            return parts.Count == 0 ? "无" : string.Join(" ", parts);
        }

        // ---------- 构建工具 ----------
        // 非战斗页面统一背景：选择角色页同款整屏背景图 + 深棕压暗（stretch 铺满任意比例）
        void AddPageBg(GameObject root, float dim = 0.55f)
        {
            var sp = V4("bg_full_menu_wide");
            var bgGo = new GameObject("PageBg");
            bgGo.transform.SetParent(root.transform, false);
            var img = bgGo.AddComponent<Image>();
            if (sp != null) img.sprite = sp;
            else img.color = new Color(0.10f, 0.13f, 0.22f);
            img.raycastTarget = false;
            SetFullStretch(bgGo);
            bgGo.transform.SetAsFirstSibling();
            if (dim <= 0f) return;
            var ov = new GameObject("PageDim");
            ov.transform.SetParent(root.transform, false);
            var o = ov.AddComponent<Image>();
            o.color = new Color(0.16f, 0.11f, 0.07f, dim);
            o.raycastTarget = false;
            SetFullStretch(ov);
            ov.transform.SetSiblingIndex(1); // 压在背景之上、内容之下
        }

        void SetFullStretch(GameObject go)
        {
            var rt = go.GetComponent<RectTransform>();
            if (rt == null) rt = go.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        // 菜单页背景铺满（横向超出 Canvas 边界各 1200，覆盖宽屏两侧区域；仅用于不透出战斗世界的页面）
        void SetMenuStretch(GameObject go)
        {
            var rt = go.GetComponent<RectTransform>();
            if (rt == null) rt = go.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(-1200f, 0f);
            rt.offsetMax = new Vector2(1200f, 0f);
        }

        void SetStretch(GameObject go, float l, float r, float t, float b)
        {
            var rt = go.GetComponent<RectTransform>();
            if (rt == null) rt = go.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(l, b);
            rt.offsetMax = new Vector2(-r, -t);
        }

        GameObject MakePanel(GameObject parent, Vector2 pos, Vector2 size, Color color)
        {
            var go = new GameObject("Panel");
            go.transform.SetParent(parent.transform, false);
            var img = go.AddComponent<Image>();
            img.color = color;
            img.sprite = Gfx.RoundedRect9(48, 48, Color.white, 7, 18); // 9 宫格：必须有 border=18，四角才不会被整张拉伸成模糊大圆角 blob
            img.type = Image.Type.Sliced;
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return go;
        }

        // 带深棕描边的面板（描边+填充一体，单 Image 不遮挡子内容）
        GameObject MakePanelBordered(GameObject parent, Vector2 pos, Vector2 size, Color fill)
        {
            var go = MakePanel(parent, pos, size, fill);
            var img = go.GetComponent<Image>();
            img.sprite = Gfx.FilledOutlined9(48, 48, Color.white, PanelBorder, 12, 5);
            img.type = Image.Type.Sliced;
            return go;
        }

        Image MakeBarFill(GameObject barPanel, Color color)
        {
            var fill = new GameObject("Fill");
            fill.transform.SetParent(barPanel.transform, false);
            var img = fill.AddComponent<Image>();
            img.color = color;
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Horizontal;
            img.fillAmount = 1f;
            SetStretch(fill, 2, 2, 2, 2);
            return img;
        }

        void MakeDivider(GameObject parent, Vector2 pos, float width)
        {
            var go = new GameObject("Divider");
            go.transform.SetParent(parent.transform, false);
            var img = go.AddComponent<Image>();
            img.color = new Color(1f, 1f, 1f, 0.15f);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(width, 2);
        }

        Text MakeText(GameObject parent, string content, Font font, int size, Vector2 anchoredPos, TextAnchor anchor)
        {
            var go = new GameObject("Text");
            go.transform.SetParent(parent.transform, false);
            var t = go.AddComponent<Text>();
            t.font = font;
            t.fontSize = SnapFontSize(size);
            t.text = content;
            t.alignment = anchor;
            t.color = TextPrimary;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false; // 文字不拦截点击（保证按钮可点、避免遮挡判定）
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = new Vector2(540, SnapFontSize(size) + 14);
            return t;
        }

        void AddShadow(Text t)
        {
            var shadow = t.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.35f);
            shadow.effectDistance = new Vector2(2f, -2f); // 硬边阴影（像素风）
        }

        // 硬边像素描边（Outline，1px，模拟像素描边字）
        void AddPixelOutline(Text t, Color color)
        {
            var outline = t.gameObject.AddComponent<Outline>();
            outline.effectColor = color;
            outline.effectDistance = new Vector2(2f, -2f);
        }

        // 按钮（使用 ui2 素材：btn_primary 主 / btn_secondary 次 / btn_pressed 按下）
        Button MakeButton(GameObject parent, string label, Font font, Vector2 pos, Vector2 size, Color color, UnityEngine.Events.UnityAction onClick)
        {
            var go = MakePanel(parent, pos, size, Color.white);
            go.name = "Button";
            var img = go.GetComponent<Image>();

            bool isPrimary = color.r > 0.7f && color.g > 0.4f && color.b < 0.5f; // 橙/暖=主按钮
            Sprite normalSprite = Ui2(isPrimary ? "btn_primary" : "btn_secondary");
            if (normalSprite == null) normalSprite = UiSprite(isPrimary ? "btn_orange" : "btn_gray");
            if (normalSprite == null) normalSprite = Gfx.FilledOutlined9(48, 48, Color.white, PanelBorder, 12, 5);
            img.sprite = normalSprite;
            img.type = Image.Type.Sliced;

            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(0.96f, 0.94f, 0.90f);
            colors.pressedColor = new Color(0.82f, 0.78f, 0.72f);
            colors.fadeDuration = 0.05f;
            btn.colors = colors;
            btn.onClick.AddListener(onClick);
            UIButtonFx.Attach(btn, isPrimary ? 0.02f : 0f);   // 悬停/按压反馈；主按钮带待机呼吸

            var t = MakeText(go, label, font, 25, Vector2.zero, TextAnchor.MiddleCenter);
            t.color = isPrimary ? new Color(1f, 0.95f, 0.85f) : new Color(0.42f, 0.36f, 0.30f);
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = 14;
            t.resizeTextMaxSize = 25;
            var trt = (RectTransform)t.transform;
            trt.sizeDelta = new Vector2(size.x - 28f, size.y - 12f);
            return btn;
        }

        // 带左侧图标的按钮（图标优先用 ui2 素材，回退 ui 素材）
        Button MakeButtonIcon(GameObject parent, string label, Font font, Vector2 pos, Vector2 size, Color color, string iconKey, UnityEngine.Events.UnityAction onClick)
        {
            var btn = MakeButton(parent, label, font, pos, size, color, onClick);
            var iconSprite = Ui2(iconKey) ?? UiSprite(iconKey) ?? ShopSprite(iconKey) ?? LinkSprite(iconKey);
            if (iconSprite != null)
            {
                var iconGo = new GameObject("Icon");
                iconGo.transform.SetParent(btn.transform, false);
                var iconImg = iconGo.AddComponent<Image>();
                iconImg.sprite = iconSprite;
                iconImg.raycastTarget = false;
                var irt = iconGo.GetComponent<RectTransform>();
                irt.anchorMin = new Vector2(0f, 0.5f); irt.anchorMax = new Vector2(0f, 0.5f);
                irt.pivot = new Vector2(0f, 0.5f);
                irt.anchoredPosition = new Vector2(16, 0);
                irt.sizeDelta = new Vector2(30, 30);
                var text = btn.GetComponentInChildren<Text>();
                if (text != null)
                {
                    var trt = (RectTransform)text.transform;
                    trt.anchoredPosition = new Vector2(14, 0);
                    trt.sizeDelta = new Vector2(size.x - 60f, size.y - 12f);
                }
            }
            return btn;
        }
    }

    // 按钮动态反馈：悬停放大、按下缩小、松开回弹；主按钮带轻微待机呼吸。
    // 用 unscaledDeltaTime（暂停 / 祝福门 timeScale=0 时也能动）；按下时播放 UI 点击音效。
    public class UIButtonFx : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        public float hoverScale = 1.06f;
        public float pressScale = 0.92f;
        public float idleAmp = 0f;
        public float idleSpeed = 2.6f;

        Button btn;
        RectTransform rt;
        Vector3 baseScale = Vector3.one;
        bool hover, down;
        float cur = 1f;
        float idleT;

        void Awake()
        {
            btn = GetComponent<Button>();
            rt = (RectTransform)transform;
            baseScale = rt.localScale;
            idleT = Random.value * 6.28f;
        }

        public static void Attach(Button b, float idleAmp = 0f)
        {
            if (b == null) return;
            var fx = b.GetComponent<UIButtonFx>();
            if (fx == null) fx = b.gameObject.AddComponent<UIButtonFx>();
            if (idleAmp > fx.idleAmp) fx.idleAmp = idleAmp;
        }

        bool Usable() { return btn == null || btn.interactable; }

        public void OnPointerEnter(PointerEventData e) { if (Usable()) hover = true; }
        public void OnPointerExit(PointerEventData e) { hover = false; down = false; }
        public void OnPointerDown(PointerEventData e)
        {
            if (!Usable()) return;
            down = true;
            if (e.button == PointerEventData.InputButton.Left && Game.Instance != null && Game.Instance.sfx != null && Game.Instance.sfx.click != null)
                Game.Instance.sfx.Play(Game.Instance.sfx.click);
        }
        public void OnPointerUp(PointerEventData e) { down = false; }

        void OnDisable()
        {
            hover = false; down = false; cur = 1f;
            if (rt != null) rt.localScale = baseScale;
        }

        void Update()
        {
            if (rt == null) return;
            float target = !Usable() ? 1f : down ? pressScale : (hover ? hoverScale : 1f);
            float k = 1f - Mathf.Exp(-18f * Time.unscaledDeltaTime);
            cur = Mathf.Lerp(cur, target, k);
            float s = cur;
            if (idleAmp > 0f && !hover && !down && Usable())
            {
                idleT += Time.unscaledDeltaTime * idleSpeed;
                s += Mathf.Sin(idleT) * idleAmp;
            }
            rt.localScale = baseScale * s;
        }
    }

    // 首页落叶飘动组件（像素风装饰，正弦浮动）
    public class MenuLeafFloat : MonoBehaviour
    {
        public float phase;
        public float speed;
        public float amp;
        RectTransform rt;
        Vector2 basePos;
        int frameSkip;  // 帧率节流：每 3 帧更新一次，降低 UI 重建频率

        void Start()
        {
            rt = (RectTransform)transform;
            basePos = rt.anchoredPosition;
            frameSkip = Random.Range(0, 3);
        }

        void Update()
        {
            if (rt == null) return;
            // 每 3 帧更新一次（约 20fps），大幅降低 Canvas 网格重建频率
            if (++frameSkip < 3) return;
            frameSkip = 0;
            phase += Time.deltaTime * speed * 3f;
            rt.anchoredPosition = basePos + new Vector2(Mathf.Sin(phase) * amp, -Mathf.Abs(Mathf.Sin(phase * 0.7f)) * 8f);
        }
    }
}
