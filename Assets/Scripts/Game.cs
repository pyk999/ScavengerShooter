// 游戏主控：单例，负责初始化世界、玩家、波次、掉落、祝福门、粒子、结算与联机接口。
// 通过 GameBootstrap 在运行时自动构建整个世界（代码优先，无外部资源依赖）。
using System.Collections.Generic;
using UnityEngine;

namespace Scavenger
{
    public enum GameMode { Single, Host, Client }

    public class Game : MonoBehaviour
    {
        public static Game Instance;

        public GameMode mode = GameMode.Single;
        public bool running;
        public bool paused;
        public bool over;
        public bool waitingForPartner;  // 双人联机：等待第二人加入后才开始
        public bool waitingForRejoin;   // 联机中有队友掉线：本局暂停，等待重连（主机）/可返回房间列表（客机）
        bool disconnectNotified;        // 联机断线处理是否已执行
        public CharacterId selectedCharacter = CharacterId.Lan;  // 单人模式所选角色
        public int startWave = 1;   // 起始波次（关卡选择页可指定从某关开始）

        public System.Random rng = new System.Random(System.DateTime.Now.Millisecond + (int)(System.DateTime.Now.Ticks % 1000000));

        // 玩家
        public readonly List<Player> players = new List<Player>();
        public Player localPlayer;

        // 波次
        public WaveSystem waves = new WaveSystem();
        public int score;
        public int totalKills;   // 本局总击杀
        public int maxCombo;     // 本局最高连击
        int dropCheckFrame;      // 掉落磁吸降频帧计数
        int currentCombo;        // 当前连击（连续击杀不受伤）
        public float runTime;

        // 祝福门
        public BlessingGate gate = new BlessingGate();
        public float gateTimer;

        // 对象池
        public ObjectPool<Arrow> poolArrows;
        public ObjectPool<Enemy> poolEnemies;
        public ObjectPool<Drop> poolDrops;
        public ObjectPool<EnemyProjectile> poolProjectiles;
        public ObjectPool<Particle> poolParticles;

        // 特效
        public FxManager fx;

        // 音效
        public SfxManager sfx;
        public AudioSource bgmSource;
        AudioListener listener;

        // 场景根
        Transform worldRoot;
        Transform enemyRoot;
        Transform dropRoot;
        Transform arrowRoot;
        Transform projectileRoot;
        Transform sceneRoot;   // 背景/装饰的父节点（换关时销毁重建）
        Transform levelBgTransform;  // 关卡背景（每帧按相机视野等比铺满）
        float levelBgW = GameConfig.LogicW, levelBgH = GameConfig.LogicH;   // 背景贴图的世界尺寸（横屏宽图 1536×960）
        Transform darkMask;    // 第4关黑暗视野遮罩
        Transform curseMask;   // 暗影侵蚀诅咒的视野遮罩（视野收缩、屏幕变暗）
        int currentLevel = -1; // 当前已渲染的关卡号

        // 联机
        public NetManager net;

        // 通知（供 UI 显示）
        public string notifyText = "";
        float notifyTimer;

        // 敌人
        public readonly List<Enemy> activeEnemies = new List<Enemy>();
        // 联机（主机权威）：客机上敌人的只读镜像
        readonly Dictionary<int, Enemy> netGhosts = new Dictionary<int, Enemy>();
        readonly HashSet<int> _ghostSeen = new HashSet<int>();
        readonly List<int> _ghostRemove = new List<int>();
        int nextNetEnemyId = 0;
        int nextNetDropId;
        public readonly List<Drop> activeDrops = new List<Drop>();

        // 震屏
        float shakeTimer;
        float waveIdleTimer;   // 安全阀：running=true 但波次既不活跃、也没有祝福门挡着时计时
        float shakeMag;

        bool worldBuilt;
        float netSendTimer;

        void Awake()
        {
            Instance = this;
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
        }

        public void BuildWorldIfNeeded()
        {
            if (!worldBuilt) BuildWorld();
        }

        public void BuildWorld()
        {
            // 相机
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            // 竖屏游戏：固定高度视野 960（宽度随宽高比变化，横屏两侧自然留黑边/背景）
            cam.orthographicSize = GameConfig.LogicH * 0.5f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.12f, 0.09f, 0.06f); // 深棕留白，横屏黑边不刺眼
            camGo.transform.position = new Vector3(0, 0, -100f);
            camGo.AddComponent<AudioListener>();

            // 世界根
            worldRoot = new GameObject("World").transform;
            enemyRoot = new GameObject("Enemies").transform;
            enemyRoot.SetParent(worldRoot);
            dropRoot = new GameObject("Drops").transform;
            dropRoot.SetParent(worldRoot);
            arrowRoot = new GameObject("Arrows").transform;
            arrowRoot.SetParent(worldRoot);
            projectileRoot = new GameObject("Projectiles").transform;
            projectileRoot.SetParent(worldRoot);

            // 程序化场景
            BuildScene();

            // 对象池
            var arrowPrefab = CreateArrowPrefab();
            poolArrows = new ObjectPool<Arrow>(arrowPrefab, 60, arrowRoot);

            var enemyPrefab = CreateEnemyPrefab();
            poolEnemies = new ObjectPool<Enemy>(enemyPrefab, 80, enemyRoot);

            var dropPrefab = CreateDropPrefab();
            poolDrops = new ObjectPool<Drop>(dropPrefab, 60, dropRoot);

            var projPrefab = CreateProjectilePrefab();
            poolProjectiles = new ObjectPool<EnemyProjectile>(projPrefab, 30, projectileRoot);

            var particlePrefab = CreateParticlePrefab();
            poolParticles = new ObjectPool<Particle>(particlePrefab, 120, worldRoot);

            // 特效管理器（14 件像素特效，对象池 + 补间）
            fx = new FxManager(worldRoot);

            // 音频：音效走 SfxManager；BGM 交给 MusicManager（按页面切换，双 AudioSource 交叉淡入淡出）
            var sfxGo = new GameObject("SFX");
            var sfxSrc = sfxGo.AddComponent<AudioSource>();
            sfx = new SfxManager(sfxSrc);
            var mm = sfxGo.AddComponent<MusicManager>();   // Awake 中创建两个 AudioSource
            bgmSource = mm.Primary;                        // 兼容旧引用（设置页 / 音量）

            // 应用上次保存的设置（音乐/音效音量、静音、画质档位）
            GameSettings.Apply();
            GameSettings.ApplyQuality();
            GameSettings.ApplyResolution();

            // 预热视野遮罩贴图：别等拿到「暗影侵蚀」诅咒 / 进黑暗关的那一刻才现场生成
            VisionMaskSprite(110, 0.93f);
            VisionMaskSprite(200, 0.93f);
            worldBuilt = true;
        }

        public void StartRun(GameMode m)
        {
            mode = m;
            // 新开一局必须恢复正常时间流速：之前可能在单机 TAB 面板/旧暂停/祝福门里把 timeScale 留成 0，
            // 导致开局后人物不动，必须按一次 Esc 才恢复（本次修复的根因）。
            Time.timeScale = 1f;
            GameFlow.Enter(GamePhase.Battle, "StartRun");
            disconnectNotified = false;
            waitingForRejoin = false;
            over = false;
            paused = false;
            score = 0;
            totalKills = 0;
            maxCombo = 0;
            currentCombo = 0;
            runTime = 0f;
            waves = new WaveSystem();
            gate = new BlessingGate();
            gateIsMilestone = false;
            pendingWaveAdvance = false;
            lastBlessingDropWave = -99;
            pendingBlessDef = null;
            pendingBlessPlayer = null;
            gateReplaceLeft = GateReplaceChances;
            gateReplaceFromGate = false;
            // 清空场上残留战斗实体（敌人/掉落/投射物/粒子），避免旧局残留
            foreach (var e in activeEnemies)
                if (e != null && e.gameObject.activeSelf) poolEnemies.Release(e);
            activeEnemies.Clear();
            for (int i = activeDrops.Count - 1; i >= 0; i--)
            {
                var d = activeDrops[i];
                if (d != null && d.gameObject.activeSelf) poolDrops.Release(d);
            }
            activeDrops.Clear();
            netGhosts.Clear();
            _ghostSeen.Clear();
            // 清空特效（重新开局不残留残影）
            if (fx != null) fx.ClearAll();
            // 起始波次：关卡选择页指定（第 N 关 = 第 (N-1)*20+1 波）
            int w = Mathf.Max(1, startWave);
            waves.wave = w - 1; // StartWave 会 +1
            // 从某关直接开始（或重开）时，如果 w-1 是 3 的倍数（只有第 4 关：60），
            // 第一次 StartWave 会被当成「第 60 波已清」而开局先弹祝福门、HUD 还显示第 60 波。
            // 这里跳过这一次开局门：直接从第 w 波开始，之后照常每 3 波一门。
            skipNextStartGate = (w - 1) % GameConfig.BlessGateEveryWave == 0;
            currentLevel = -1;
            ApplyLevelTheme(LevelThemes.LevelForWave(w));

            // 联机模式：先等待第二人加入，不立即开始战斗
            waitingForPartner = (mode == GameMode.Host || mode == GameMode.Client);
            if (waitingForPartner)
            {
                running = false;
                // 预创建两名玩家（各自本地控制，等待期间站着不动）
                PrebuildPlayers();
                if (GameUI.Instance != null)
                {
                    GameUI.Instance.ShowWaiting();
                    GameUI.Instance.ShowHud();
                }
                return;
            }

            running = true;
            BuildPlayersAndStart();
        }

        // 预创建双人玩家（联机等待阶段）
        void PrebuildPlayers()
        {
            foreach (var p in players) if (p != null) Destroy(p.gameObject);
            players.Clear();

            // 双人：主机用岚，客户机用梅（各自本地控制，联机场景下颜色区分）
            // 联机：每个玩家用自己选的 selectedCharacter；对方角色通过 hello/welcome 握手里的 c 字段同步
            CharacterId hostId, guestId;
            if (mode == GameMode.Client)
            {
                guestId = selectedCharacter;
                hostId = (net != null && net.remoteCharacterId >= 0) ? (CharacterId)net.remoteCharacterId : CharacterId.Lan;
            }
            else
            {
                hostId = selectedCharacter;
                guestId = (net != null && net.remoteCharacterId >= 0) ? (CharacterId)net.remoteCharacterId : CharacterId.Mei;
            }
            var hostDef = CharacterDef.Get(hostId);
            var guestDef = CharacterDef.Get(guestId);
            SpawnPlayer(0, hostDef, mode != GameMode.Client, new Vector2(-90f, -380f));
            localPlayer = players[0];
            SpawnPlayer(1, guestDef, mode == GameMode.Client, new Vector2(90f, -380f));
            if (mode == GameMode.Client) localPlayer = players[1];
        }

        // 真正开始战斗（单人立即调用；联机在第二人加入后调用）
        void BuildPlayersAndStart()
        {
            if (mode != GameMode.Single)
            {
                // 联机：握手完成后按双方最终选择的角色重建两名玩家（等待期间预建的占位角色会被替换）
                PrebuildPlayers();
            }
            else
            {
                foreach (var p in players) if (p != null) Destroy(p.gameObject);
                players.Clear();
                SpawnPlayer(0, CharacterDef.Get(selectedCharacter), true, new Vector2(-90f, -380f));
                localPlayer = players[0];
            }

            running = true;
            waitingForPartner = false;
            StartWave();
            PlayBattleMusic();   // 若 StartWave 直接弹了祝福门则播选择曲，否则播战斗曲
            if (GameUI.Instance != null) GameUI.Instance.HideWaiting();
            Notify("战斗开始！");
        }

        // 战斗上下文音乐：祝福门开着时用选择曲，否则用战斗曲
        public void PlayBattleMusic()
        {
            if (MusicManager.Instance == null) return;
            MusicManager.Instance.Play(gate != null && gate.active ? MusicManager.Gate : MusicManager.Battle);
        }

        void SpawnPlayer(int id, CharacterDef def, bool isLocal, Vector2 pos)
        {
            var go = new GameObject("Player_" + id);
            go.transform.SetParent(worldRoot);
            go.transform.position = pos;
            go.layer = LayerMask.NameToLayer("Player") >= 0 ? LayerMask.NameToLayer("Player") : 0;
            var rb = go.AddComponent<Rigidbody2D>();
            var col = go.AddComponent<CapsuleCollider2D>();
            var pl = go.AddComponent<Player>();
            pl.Init(id, def.name, isLocal, def);
            // 开局药水（商城常驻购买）：本局开局自带 1 瓶生命药水入快捷栏
            if (isLocal && UserPrefs.GetInt("StartPotion", 0) == 1)
                pl.stats.potionCount += 1;
            players.Add(pl);
        }

        void StartWave()
        {
            if (mode == GameMode.Client) return;   // 联机客机：波次/祝福门都由主机驱动，自己不刷波
            bool skipGate = skipNextStartGate;
            skipNextStartGate = false;
            if (!skipGate && waves.wave % GameConfig.BlessGateEveryWave == 0 && waves.wave > 0)
            {
                // 祝福门
                gate.Open(rng, localPlayer != null ? localPlayer.stats : null);
                gateRerollUsed = false;
                running = false; // 暂停战斗（走位选择）
                Time.timeScale = 0f; // 怪物静止
                sfx.Play(sfx.gate);
                gateTimer = 0f;
                if (GameUI.Instance != null) GameUI.Instance.ShowGate();
                SendGateToClient();
            }
            else
            {
                waves.StartWave(waves.wave + 1);
                // 每进入新波次检查是否换关（每 5 波一关）
                int newLevel = LevelThemes.LevelForWave(waves.wave);
                if (newLevel != currentLevel) ApplyLevelTheme(newLevel);
                if (GameUI.Instance != null) GameUI.Instance.HideGate();
            }
        }

        // 新波次开始：局内商店符（攻击符/疾风符）的持续波数 -1，到期自动失效
        public void OnWaveStarted()
        {
            foreach (var p in players)
                if (p != null && p.stats != null) p.stats.TickWaveBuffs();
        }

        public void OnWaveCleared()
        {
            if (over) return;
            // 波末回收：金币/经验碎片/治疗果实全部飞向本地玩家入账；祝福光球与诅咒结晶保留
            CollectAllDrops();
            // 波末回收拾取经验时可能升级并触发 Lv3/5/7 里程碑祝福门（会暂停并弹出门）。
            // 此时不能直接 StartWave：必须等玩家选完祝福后再继续开下一波，否则门会被 HideGate 藏掉且 running=false 卡死。
            if (gate != null && gate.active)
            {
                pendingWaveAdvance = true;
                return;
            }
            StartWave();
        }

        // 波末回收（文档 4.4）：非祝福/诅咒类掉落全部入账
        void CollectAllDrops()
        {
            for (int i = activeDrops.Count - 1; i >= 0; i--)
            {
                var d = activeDrops[i];
                if (d == null || !d.gameObject.activeSelf) { activeDrops.RemoveAt(i); continue; }
                if (d.type == DropType.Blessing || d.type == DropType.Curse) continue; // 祝福/诅咒保留
                var pl = FindNearestAlivePlayer(d.transform.position);
                if (pl != null) d.TryPickup(pl);
            }
        }

        public void ChooseBlessing(int index)
        {
            if (!gate.active) return;
            // 客机：把自己的选择发给主机，等主机回发双方结果（本机保持冻结）
            if (mode == GameMode.Client)
            {
                if (index != 0 && index != 1) return;
                var c0 = index == 0 ? gate.left : gate.right;
                if (c0 == null) return;
                if (net != null) net.SendGatePick(index);
                gate.Close();
                if (GameUI.Instance != null) GameUI.Instance.HideGate();
                running = false; paused = false; Time.timeScale = 0f;
                Notify("已选择「" + c0.name + "」，等待队友选择…");
                return;
            }
            // 主机在线：先记下自己的选择，等客机也选完后由 CompleteOnlineGate 一并结算
            if (mode == GameMode.Host && onlineGate && net != null && net.connected && net.partnerJoined)
            {
                if (index != 0 && index != 1) return;
                if (gateHostPick >= 0) return;
                var c1 = index == 0 ? gate.left : gate.right;
                if (c1 == null) return;
                gateHostPick = index;
                if (GameUI.Instance != null) GameUI.Instance.HideGate();
                running = false; Time.timeScale = 0f;
                if (gateGuestPick >= 0) CompleteOnlineGate();
                else Notify("已选择「" + c1.name + "」，等待队友选择…");
                return;
            }
            var choice = index == 0 ? gate.left : gate.right;
            gate.Close();
            running = true;
            Time.timeScale = 1f;
            if (GameUI.Instance != null) GameUI.Instance.HideGate();
            AdvanceAfterGateChoice();
            // 先关掉祝福门、推进波次，再发放选择 —— 发放祝福时若已满 8 种会弹「替换界面」并暂停，
            // 必须放在状态恢复之后，免得被上面的 running=true / timeScale=1 覆盖掉。
            foreach (var p in players)
            {
                if (p.isLocal && p.stats.Alive)
                {
                    if (choice.isCurse)
                    {
                        p.stats.ApplyCurse(choice);
                        Notify("「" + p.displayName + "」选择了：" + choice.name);
                        PlayPickStatusFx(p, true);
                    }
                    else
                    {
                        GainBlessing(p, choice);
                        PlayPickStatusFx(p, false);
                    }
                }
            }
        }

        // 选完祝福门（选卡 / 替换已有祝福）之后：推进波次
        //  · 里程碑升级门不推进（Boss 未打完不提前进下一波）；「波末回收→升级」弹的里程碑门补开被延后的下一波
        //  · 波次祝福门：waves.wave + 1，并检查换关
        void AdvanceAfterGateChoice()
        {
            if (gateIsMilestone)
            {
                gateIsMilestone = false;
                if (pendingWaveAdvance)
                {
                    pendingWaveAdvance = false;
                    StartWave();
                }
            }
            else
            {
                pendingWaveAdvance = false;
                waves.StartWave(waves.wave + 1);
                int newLevel = LevelThemes.LevelForWave(waves.wave);
                if (newLevel != currentLevel) ApplyLevelTheme(newLevel);
            }
        }

        // 满 8 种祝福后，祝福门上的「替换已有祝福」按钮（每局 GateReplaceChances 次机会）：
        // 随机抽一个未持有的新祝福 → 打开已有的替换界面 → 玩家选一个已有祝福替换（或放弃回到祝福门）。
        public void GateReplace()
        {
            if (gate == null || !gate.active) return;
            if (mode == GameMode.Client) return;   // 客机使用主机的祝福门选项，不单独重roll/替换
            if (pendingBlessDef != null) return;
            var p = localPlayer;
            if (p == null || p.stats == null || !p.stats.Alive) return;
            if (p.stats.OwnedBlessingKinds() < GameConfig.MaxBlessingKinds) return;
            if (gateReplaceLeft <= 0) { Notify("本局替换机会已用完"); return; }
            var nd = BlessingLibrary.RollNewBlessing(rng, p.stats);
            if (nd == null) { Notify("已经没有可替换的新祝福了"); return; }
            pendingBlessDef = nd;
            pendingBlessPlayer = p;
            gateReplaceFromGate = true;
            if (GameUI.Instance != null) GameUI.Instance.ShowBlessReplace(nd, p.stats);
        }

        // 祝福/诅咒选择后的专属像素特效：金色光环+星屑 / 紫黑诅咒环+烟雾+粒子和轻震屏
        void PlayPickStatusFx(Player p, bool curse)
        {
            if (p == null || fx == null) return;
            Vector2 c = (Vector2)p.transform.position;
            if (curse)
            {
                fx.SpawnBurst("fx_curse_ring", c, 0.45f, 2.2f, 0.55f, true);
                fx.SpawnBurst("fx_curse_smoke", c + new Vector2(0f, 6f), 0.6f, 1.6f, 0.8f, false);
                fx.SpawnBurst("fx_shadow_wisp", c + new Vector2(0f, 22f), 0.45f, 1.2f, 0.6f, true);
                SpawnParticles(c, new Color(0.72f, 0.32f, 0.90f, 1f), 14);
                Shake(4f);
            }
            else
            {
                fx.SpawnBurst("fx_bless_ring", c, 0.35f, 2.3f, 0.62f, true);
                fx.SpawnBurst("fx_bless_spark", c + new Vector2(0f, 12f), 0.45f, 1.8f, 0.75f, true);
                fx.SpawnBurst("fx_crit_burst", c, 0.5f, 1.6f, 0.45f, true);
                SpawnParticles(c, new Color(1f, 0.86f, 0.42f, 1f), 16);
            }
        }

        // ================= 统一的「获得祝福」入口 =================
        //  · 已有同种祝福        → 叠加一层（层数可一直叠）
        //  · 不同种类 < 8 种     → 直接获得
        //  · 不同种类已满 8 种   → 弹出「祝福替换界面」，暂停游戏，让玩家选一个已有祝福替换，或放弃新祝福
        public void GainBlessing(Player p, BlessingDef b)
        {
            if (p == null || p.stats == null || b == null || b.isCurse) return;
            var s = p.stats;
            if (s.GetLevel(b.id) > 0)
            {
                s.AddBlessing(b);
                Notify("「" + p.displayName + "」" + b.name + " 叠加到 ×" + s.GetLevel(b.id));
                return;
            }
            if (s.OwnedBlessingKinds() < GameConfig.MaxBlessingKinds)
            {
                s.AddBlessing(b);
                Notify("「" + p.displayName + "」获得祝福：" + b.name);
                return;
            }
            pendingBlessDef = b;
            pendingBlessPlayer = p;
            running = false;
            Time.timeScale = 0f;
            notifyText = "";            // 清掉 HUD 顶部的公告，避免压在替换界面的文字上
            notifyTimer = 0f;
            if (GameUI.Instance != null) GameUI.Instance.ShowBlessReplace(b, s);
        }

        // 替换界面：用新祝福替换掉第 ownedIndex 个已有祝福
        public void ReplaceBlessing(int ownedIndex)
        {
            if (pendingBlessDef == null || pendingBlessPlayer == null || pendingBlessPlayer.stats == null) return;
            var s = pendingBlessPlayer.stats;
            var ids = s.OwnedBlessingIds();
            if (ownedIndex < 0 || ownedIndex >= ids.Count) return;
            string oldId = ids[ownedIndex];
            var oldDef = BlessingLibrary.Get(oldId);
            s.blessings.Remove(oldId);
            s.AddBlessing(pendingBlessDef);
            PlayPickStatusFx(pendingBlessPlayer, false);
            Notify("「" + pendingBlessPlayer.displayName + "」用 " + pendingBlessDef.name + " 替换了 " + (oldDef != null ? oldDef.name : oldId));
            FinishBlessingReplace(true);
        }

        // 替换界面：放弃这个新祝福
        public void CancelBlessingReplace()
        {
            if (pendingBlessDef == null) return;
            Notify("已放弃新的祝福：" + pendingBlessDef.name);
            FinishBlessingReplace(false);
        }

        void FinishBlessingReplace(bool replaced)
        {
            pendingBlessDef = null;
            pendingBlessPlayer = null;
            if (GameUI.Instance != null) GameUI.Instance.HideBlessReplace();
            if (gateReplaceFromGate)
            {
                gateReplaceFromGate = false;
                if (replaced)
                {
                    // 来自祝福门「替换已有祝福」：消耗 1 次机会，并当作选完了 —— 关掉祝福门、推进波次
                    if (gateReplaceLeft > 0) gateReplaceLeft--;
                    gate.Close();
                    running = true;
                    Time.timeScale = 1f;
                    if (GameUI.Instance != null) GameUI.Instance.HideGate();
                    AdvanceAfterGateChoice();
                }
                else
                {
                    // 放弃替换：回到祝福门继续选（不消耗次数，可继续叠层或再替换）
                    if (GameUI.Instance != null) GameUI.Instance.ShowGate();
                }
                return;
            }
            if (!over)
            {
                running = true;
                Time.timeScale = 1f;
            }
        }

        // 敌人刷新位置：只从 上 / 左 / 右 三边（屏幕外一点）走进来，不再从屏幕底边（玩家脚底下）钻出
        public Vector2 RandomSpawnPos()
        {
            float halfH = Camera.main != null ? Camera.main.orthographicSize : GameConfig.LogicH * 0.5f;
            float halfW = Camera.main != null ? halfH * Camera.main.aspect : GameConfig.LogicW * 0.5f;
            const float margin = 50f;
            int side = rng.Next(3);   // 0 上 / 1 左 / 2 右
            int hw = Mathf.Max(60, (int)halfW - 50);
            int hh = Mathf.Max(60, (int)halfH - 60);
            if (side == 0) return new Vector2(rng.Next(-hw, hw), halfH + margin);     // 上
            // 左右两侧：纵向只取地面带以上（离底边 +130），避免贴着/低于玩家脚底的高度钻出来
            int yLow = Mathf.Max(-hh, -(int)halfH + 130);
            if (side == 1) return new Vector2(-halfW - margin, rng.Next(yLow, hh));    // 左
            return new Vector2(halfW + margin, rng.Next(yLow, hh));                     // 右
        }

        // 里程碑等级（Lv3/5/7）升级时触发祝福三选一（不推进波次）
        bool gateIsMilestone;
        bool skipNextStartGate;   // StartRun 后第一次 StartWave 不开祝福门（第 4 关直接开始时避免开局弹门 + HUD 显示第 60 波）
        bool pendingWaveAdvance;   // 波末回收→升级弹门时，本波已清空但下一波尚未开始，选完祝福后继续

        // ===== 祝福 / 诅咒新规则 =====
        int lastBlessingDropWave = -99;    // 上一次掉落祝福的波次：每 2 波最多 1 个祝福
        BlessingDef pendingBlessDef;       // 祝福已满 8 种时拿到的新祝福（等待玩家在替换界面做选择）
        Player pendingBlessPlayer;
        public BlessingDef PendingBlessDef { get { return pendingBlessDef; } }
        public Player PendingBlessPlayer { get { return pendingBlessPlayer; } }
        public bool gateRerollUsed;      // 本次祝福门是否已重 roll（每门限 1 次）
        public const int GateRerollCost = 25;

        // 满 8 种祝福后：每局可用的「替换已有祝福」次数（祝福门上的按钮，每次换 1 个已有祝福）
        public const int GateReplaceChances = 3;
        public int gateReplaceLeft;
        bool gateReplaceFromGate;   // 当前替换界面是否由祝福门的「替换已有祝福」按钮打开
        // ===== 联机同步祝福门（双人各自选择，两个都选完才继续）=====
        bool onlineGate;
        int gateHostPick = -1, gateGuestPick = -1;

        // 祝福重roll（文档 6.2）：25 金币刷新本次祝福门两个选项，每个祝福门限 1 次
        public void RerollGate()
        {
            if (gate == null || !gate.active) return;
            if (mode == GameMode.Client) return;   // 联机时重roll由主机统一执行并广播给客机
            if (gateRerollUsed) { Notify("本次祝福门已刷新过一次"); return; }
            if (localPlayer == null || localPlayer.stats == null) return;
            if (localPlayer.stats.coins < GateRerollCost) { Notify("金币不足（刷新需 25 金币）"); return; }
            localPlayer.stats.coins -= GateRerollCost;
            gateRerollUsed = true;
            gate.Open(rng, localPlayer.stats);
            if (sfx != null) sfx.Play(sfx.buy);   // 花金币重 roll 也算一次购买
            if (GameUI.Instance != null) GameUI.Instance.ShowGate();
            SendGateToClient();
            Notify("祝福已刷新（-25 金币）");
        }
        public void TriggerMilestoneBlessing()
        {
            gateIsMilestone = true;
            gate.Open(rng, localPlayer != null ? localPlayer.stats : null);
            gateRerollUsed = false;
            running = false;
            Time.timeScale = 0f;
            sfx.Play(sfx.gate);
            if (GameUI.Instance != null) GameUI.Instance.ShowGate();
            SendGateToClient();
        }

        public Transform FindNearestPlayer(Vector2 pos, out Player p)
        {
            Player best = null;
            float bd = float.MaxValue;
            foreach (var pl in players)
            {
                if (!pl.stats.Alive) continue;
                float d = Vector2.Distance(pos, pl.transform.position);
                if (d < bd) { bd = d; best = pl; }
            }
            p = best;
            return best != null ? best.transform : null;
        }

        public Player FindNearestAlivePlayer(Vector2 pos)
        {
            FindNearestPlayer(pos, out var p);
            return p;
        }

        // ---- 对象生成 ----
        public void SpawnArrow(Vector2 pos, Vector2 dir, float dmg, int pierce, bool crit, float steal, int owner, float range, string arrowKey = null,
            bool explosive = false, bool slowHit = false, int echoLv = 0, float sizeMult = 1f, Enemy homingTarget = null)
        {
            var a = poolArrows.Get();
            a.Launch(pos, dir, GameConfig.ArrowSpeed, dmg, pierce, crit, steal, owner, range, arrowKey, explosive, slowHit, echoLv, sizeMult, homingTarget);
        }

        public void SpawnEnemy(EnemyType t, Vector2 pos, int wave)
        {
            var e = poolEnemies.Get();
            if (e.ghost)
            {
                // 之前做过客机镜像的敌人在对象池里复用：恢复碰撞体，清除镜像标记
                e.ghost = false;
                foreach (var c in e.GetComponentsInChildren<Collider2D>(true)) c.enabled = true;
            }
            e.transform.position = pos;
            e.transform.SetParent(enemyRoot, true);
            try
            {
                e.Init(t, wave, 1f);
            }
            catch (System.Exception ex)
            {
                // 初始化失败：释放并继续刷怪，避免波次卡死不刷
                Debug.LogError("[SpawnEnemy] Init failed: " + ex.Message);
                poolEnemies.Release(e);
                if (waves != null && waves.enemiesAlive > 0) waves.enemiesAlive--;
                return;
            }
            e.pooled = true;
            e.netId = ++nextNetEnemyId;
            activeEnemies.Add(e);
        }

        public void SpawnEnemyProjectile(Vector2 pos, Vector2 dir, float dmg, string bulletKey = null)
        {
            var p = poolProjectiles.Get();
            Vector2 vdir = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector2.right;
            p.Launch(pos, vdir, 320f, dmg, bulletKey);
            if (mode == GameMode.Host && net != null && net.connected && net.partnerJoined)
                net.SendEnemyProjectile(pos, vdir, 320f, dmg, bulletKey);
        }

        // 客机：主机广播来的敌方弹幕 → 本地只做表现的 ghost 弹（穿过玩家时播对应命中特效并回收，不扣血）
        public void SpawnNetProjectile(Vector2 pos, Vector2 dir, float speed, float dmg, string bulletKey)
        {
            if (mode != GameMode.Client) return;
            var p = poolProjectiles.Get();
            p.Launch(pos, dir, speed, dmg, bulletKey);
            p.ghost = true;
        }

        public void SpawnDrop(DropType t, Vector2 pos, int value = -1)
        {
            var d = poolDrops.Get();
            Vector2 vel = new Vector2(rng.Next(-80, 81), rng.Next(20, 120));
            d.Init(t, pos, vel);
            if (value > 0) d.value = value;   // 金币量按怪物平衡表的 coin 列传入
            if (!activeDrops.Contains(d)) activeDrops.Add(d);
            if (mode == GameMode.Host && net != null && net.connected && net.partnerJoined)
            {
                d.netId = ++nextNetDropId;
                net.SendDrop(d.netId, (int)t, pos, vel, d.value, d.blessingId, d.curseId);
            }
        }

        // 客机：按主机广播生成表现用掉落物（ghost 不被本地结算；磁吸/拾取/音效由本地表现，奖励看快照）
        public void SpawnNetDrop(int id, int type, float x, float y, float vx, float vy, int value, string blessId, string curseId)
        {
            if (mode != GameMode.Client) return;
            var d = poolDrops.Get();
            d.Init((DropType)type, new Vector2(x, y), new Vector2(vx, vy));
            d.netId = id;
            if (value > 0) d.value = value;
            d.ApplyNetIds(blessId, curseId);
            d.ghost = true;
            if (!activeDrops.Contains(d)) activeDrops.Add(d);
        }

        // 客机：主机掉落的祝福/诅咒被拾取并结算完成 → 客机本地同步 stats 与特效
        public void OnRemoteDropBless(int playerId, string blessingId, bool curse)
        {
            if (mode != GameMode.Client) return;
            var def = BlessingLibrary.Get(blessingId);
            if (def == null) return;
            foreach (var p in players)
            {
                if (p == null || p.stats == null || p.playerId != playerId) continue;
                if (curse) p.stats.ApplyCurse(def); else p.stats.AddBlessing(def);
                PlayPickStatusFx(p, curse);
                Notify("「" + p.displayName + "」" + (curse ? "中了诅咒：" : "获得祝福：") + def.name);
            }
        }

        public void OnEnemyKilled(Enemy e, int attackerId, float lifeSteal, bool crit)
        {
            activeEnemies.Remove(e);
            if (waves != null) waves.enemiesAlive = Mathf.Max(0, waves.enemiesAlive - 1);

            // 吸血归属
            var attacker = players.Find(p => p.playerId == attackerId);
            if (attacker != null && attacker.stats.Alive && lifeSteal > 0f)
            {
                attacker.stats.Heal(e.maxHp * lifeSteal);
            }

            // 分数与击杀 + 击杀经验（按怪物平衡表的 exp 列：小怪 5~18，Boss 80~220）
            if (attacker != null)
            {
                attacker.stats.kills++;
                attacker.stats.AddExp(Mathf.Max(1, e.expReward));
            }
            score += e.isBigBoss ? 500 : (e.isBoss ? 250 : 50);   // 关底大 Boss 500 / 精英小 Boss 250 / 小怪 50
            totalKills++;
            currentCombo++;
            if (currentCombo > maxCombo) maxCombo = currentCombo;

            // 掉落（落点向下偏移 50 像素，缩短与角色的距离，符合"掉落"直觉）
            // 祝福：每 2 波最多掉落 1 个（lastBlessingDropWave 记录上次掉的波次）
            // 诅咒：不设频率上限，但身上已经满 4 个诅咒后就不再生成
            float lucky = attacker != null ? attacker.stats.GetLevel("lucky_gift") : 0f;
            bool canBless = (waves.wave - lastBlessingDropWave) >= GameConfig.BlessingDropEveryWaves;
            bool canCurse = attacker == null || attacker.stats.curses == null || attacker.stats.curses.Count < GameConfig.MaxCurseCount;
            float r = (float)rng.NextDouble();
            float blessChance = canBless ? GameConfig.BlessingChance * (1f + 0.10f * lucky) : 0f;  // 幸运馈赠：掉落率 +10%/层
            float curseChance = canCurse ? GameConfig.CurseChance : 0f;
            Vector2 pos = (Vector2)e.transform.position + new Vector2(0f, -50f);
            if (e.isBoss) SpawnDrop(DropType.Heal, pos + new Vector2(-20, 0));
            // Boss 必掉金币（表 coin 列 40~110），小怪掉 3~8（随 Coin 分支按表值掉）
            if (e.isBoss) SpawnDrop(DropType.Coin, pos + new Vector2(20, 0), e.coinReward);
            if (r < blessChance) { SpawnDrop(DropType.Blessing, pos); lastBlessingDropWave = waves.wave; }
            else if (r < blessChance + curseChance) SpawnDrop(DropType.Curse, pos);
            else if (r < blessChance + curseChance + GameConfig.HealChance) SpawnDrop(DropType.Heal, pos);
            else if (r < blessChance + curseChance + GameConfig.HealChance + GameConfig.CoinChance) SpawnDrop(DropType.Coin, pos, e.coinReward);
            else SpawnDrop(DropType.Xp, pos);

            // 特效：怪物死亡消散（碎点上扬）；联机主机同步给客机播同样死亡特效
            if (fx != null) fx.SpawnDeath("fx_monster_death", (Vector2)e.transform.position);
            if (mode == GameMode.Host && net != null && net.connected && net.partnerJoined)
                net.SendDeathFx((Vector2)e.transform.position, e.isBoss);

            // 粒子 + 音效
            SpawnParticles(pos, Color.white, 6);
            sfx.Play(sfx.hit);

            if (e.isBoss)
            {
                waves.bossAlive = false;
                Notify(e.isBigBoss ? "Boss 已击败！" : "精英 Boss 已击败！");
                // 打完一整关（20 波的 Boss）：提示进入下一关
                if (waves.wave % GameConfig.WavesPerLevel == 0)
                {
                    if (waves.wave >= GameConfig.WavesPerLevel * GameConfig.LevelCount) OnGameCleared();   // 第 5 关关底 Boss → 通关
                    else OnLevelComplete();
                }
            }

            // 洞穴史莱姆王（mini_12）：死亡后分裂成两只小史莱姆
            if (e.miniKind == 11)
            {
                Vector2 sp = e.transform.position;
                if (fx != null) fx.SpawnBurst("fx_spore_puff", sp, 1f, 1.3f, 0.35f, false);   // 史莱姆分裂的孢子雾
                for (int k = -1; k <= 1; k += 2)
                {
                    SpawnEnemy(EnemyType.Grunt, sp + new Vector2(k * 46f, 0f), e.waveIndex);
                    var sm = activeEnemies.Count > 0 ? activeEnemies[activeEnemies.Count - 1] : null;
                    if (sm != null) { sm.maxHp = Mathf.Max(1f, sm.maxHp * 0.35f); sm.hp = sm.maxHp; }
                    if (waves != null) waves.enemiesAlive++;
                }
                Notify("洞穴史莱姆王 分裂成两只小史莱姆！");
            }

            poolEnemies.Release(e);
        }

        // 范围伤害（爆裂箭）：对落点半径内所有存活敌人造成伤害
        public void AreaDamage(Vector2 center, float radius, float dmg, int attackerId)
        {
            for (int i = activeEnemies.Count - 1; i >= 0; i--)
            {
                var e = activeEnemies[i];
                if (e == null || !e.gameObject.activeSelf || e.ghost || e.hp <= 0f) continue;
                if (Vector2.Distance(center, e.transform.position) > radius) continue;
                e.TakeHit(dmg, false, attackerId, 0f, out bool died);
            }
        }

        // 敌人减速（时光减缓）：给落点半径内存活敌人加 0.5 秒减速
        public void AreaSlow(Vector2 center, float radius, float mult, float duration)
        {
            for (int i = activeEnemies.Count - 1; i >= 0; i--)
            {
                var e = activeEnemies[i];
                if (e == null || !e.gameObject.activeSelf || e.ghost || e.hp <= 0f) continue;
                if (Vector2.Distance(center, e.transform.position) > radius) continue;
                e.ApplySlow(mult, duration);
            }
        }

        // 打完一整关：弹「进入下一关」提示（由 UI 显示，玩家确认后继续）
        void OnLevelComplete()
        {
            running = false;
            over = false;
            // 通关解锁下一关
            int clearedLevel = LevelThemes.LevelForWave(waves.wave);
            int nextLevel = clearedLevel + 1;
            int unlocked = UserPrefs.GetInt("UnlockedLevel", 1);
            if (nextLevel > unlocked && nextLevel <= GameConfig.LevelCount)
            {
                UserPrefs.SetInt("UnlockedLevel", nextLevel);   // 只写当前登录账号的存档
            }
            if (GameUI.Instance != null) GameUI.Instance.ShowLevelComplete(waves.wave);
            if (mode == GameMode.Host && net != null) net.SendEvent("lvl");
        }

        // 打完第 5 关的关底大 Boss（第 100 波）：通关，不再无限刷第 101 波
        void OnGameCleared()
        {
            running = false;
            over = false;
            if (GameUI.Instance != null) GameUI.Instance.ShowGameCleared(score, waves.wave);
            if (mode == GameMode.Host && net != null) net.SendEvent("clear");
        }

        // 进入下一关（由 UI 按钮调用）
        public void ProceedNextLevel()
        {
            if (GameUI.Instance != null) GameUI.Instance.HideLevelComplete();
            running = true;
            StartWave(); // 进入第 21/41/61/81 波
        }

        public void OnPlayerDowned(Player p)
        {
            if (mode == GameMode.Single)
            {
                // 单人：立即结算
                EndGame();
            }
            else
            {
                // 双人：倒地，等待救助
                Notify("「" + p.displayName + "」倒下了，靠近可救助（按 E）");
                CheckAllDowned();
            }
        }

        public void OnPlayerRescued(Player p)
        {
            Notify("「" + p.displayName + "」被救起！");
        }

        void CheckAllDowned()
        {
            bool anyAlive = false;
            foreach (var p in players) if (p.stats.Alive) anyAlive = true;
            if (!anyAlive) EndGame();
        }

        public void EndGame()
        {
            if (over) return;
            over = true;
            running = false;
            paused = false;
            Time.timeScale = 1f;
            if (MusicManager.Instance != null) MusicManager.Instance.Play(MusicManager.Result);
            sfx.Play(sfx.death);
            // 局内金币累加到持久化金币（局外养成商店使用）
            int earned = 0;
            foreach (var p in players) earned += p.stats.coins;
            GameConfig.AddTotalCoins(earned);
            GameUI.Instance.ShowResult(score, waves.wave);
            if (mode == GameMode.Host && net != null) net.SendEvent("over");
        }

        // 主机在「队友已退出·等待重连」界面点击「结束游戏」：关闭房间并进入本局结算
        public void HostEndAfterPartnerLeft()
        {
            waitingForRejoin = false;
            if (net != null) net.Stop();
            if (GameUI.Instance != null) GameUI.Instance.HideWaiting();
            if (over) return;
            EndGame();
        }

        public void Restart()
        {
            Time.timeScale = 1f;
            if (GameUI.Instance != null) GameUI.Instance.HideResult();
            // 重新开始要从「当前所在关卡的第一波」起，而不是回到最初选择的那一关：
            // 例：从第 1 关一路推进到第 2 关（第 21 波起），在第 23 波失败后重新开始 → 从第 21 波开始；
            // 第 3 关 → 41、第 4 关 → 61、第 5 关 → 81。
            int lv = LevelThemes.LevelForWave(Mathf.Max(1, waves.wave));
            startWave = (lv - 1) * GameConfig.WavesPerLevel + 1;
            StartRun(mode);
            if (GameUI.Instance != null) GameUI.Instance.ShowHud();
        }

        public void TogglePause()
        {
            if (over) return;
            bool nv = !paused;
            ApplyPauseState(nv);
            // 联机暂停/继续：通知另一端一起冻结或恢复
            if (net != null && net.connected && (mode == GameMode.Host || mode == GameMode.Client)) net.SendPause(nv);
        }

        // 联机收到对方暂停/继续：只在本机应用状态，不再回发
        public void ApplyRemotePause(bool p)
        {
            if (over) return;
            if (paused == p && running == !p && Time.timeScale == (p ? 0f : 1f)) return;
            ApplyPauseState(p);
        }

        void ApplyPauseState(bool p)
        {
            paused = p;
            GameFlow.Enter(paused ? GamePhase.Paused : GamePhase.Battle, "TogglePause");
            running = !paused; // 暂停时停止战斗逻辑
            Time.timeScale = paused ? 0f : 1f;
            Notify(paused ? "已暂停" : "继续");
            if (GameUI.Instance != null)
            {
                if (paused) GameUI.Instance.ShowPause();
                else GameUI.Instance.HidePause();
            }
        }

        // ================= 联机祝福门同步 =================
        void SendGateToClient()
        {
            if (mode != GameMode.Host || net == null || !net.connected || !net.partnerJoined) return;
            if (gate == null || !gate.active || gate.left == null || gate.right == null) return;
            onlineGate = true; gateHostPick = -1; gateGuestPick = -1;
            net.SendGate(gate.left.id, gate.right.id, gateIsMilestone);
        }

        // 客机：收到主机广播的祝福门 → 显示同样的两张卷轴，自己选择
        public void OnRemoteGate(string leftId, string rightId, bool milestone)
        {
            if (mode != GameMode.Client) return;
            var l = BlessingLibrary.Get(leftId); var r = BlessingLibrary.Get(rightId);
            if (l == null || r == null) return;
            gate.left = l; gate.right = r; gate.active = true; gateIsMilestone = milestone; gateRerollUsed = false;
            running = false; paused = false; Time.timeScale = 0f;
            if (GameUI.Instance != null) GameUI.Instance.ShowGate();
            if (sfx != null) sfx.Play(sfx.gate);
        }

        // 主机：收到客机的选择；两人都选完才结算
        public void OnRemoteGatePick(int index)
        {
            if (mode != GameMode.Host || !onlineGate || index < 0 || index > 1) return;
            gateGuestPick = index;
            if (gateHostPick >= 0) CompleteOnlineGate();
            else Notify("队友已选好，等你选择祝福…");
        }

        void CompleteOnlineGate()
        {
            if (mode != GameMode.Host || !onlineGate || gate == null || !gate.active) return;
            if (gateHostPick < 0 || gateGuestPick < 0) return;
            var hostChoice = gateHostPick == 0 ? gate.left : gate.right;
            var guestChoice = gateGuestPick == 0 ? gate.left : gate.right;
            if (hostChoice == null || guestChoice == null) return;
            onlineGate = false; gate.Close();
            running = true; Time.timeScale = 1f;
            if (GameUI.Instance != null) GameUI.Instance.HideGate();
            var p0 = players.Count > 0 ? players[0] : null;
            var p1 = players.Count > 1 ? players[1] : null;
            ApplyOnlineGateChoice(p0, hostChoice);
            ApplyOnlineGateChoice(p1, guestChoice);
            if (net != null) net.SendGateApply(hostChoice.id, guestChoice.id);
            Notify("双方已选择：「" + hostChoice.name + "」/「" + guestChoice.name + "」");
            AdvanceAfterGateChoice();
        }

        void ApplyOnlineGateChoice(Player p, BlessingDef b)
        {
            if (p == null || p.stats == null || b == null) return;
            if (b.isCurse) p.stats.ApplyCurse(b); else p.stats.AddBlessing(b);
            PlayPickStatusFx(p, b.isCurse);
        }

        // 客机：收到主机下发的双方最终选择 → 应用到本地/镜像玩家并恢复战斗
        public void OnRemoteGateApply(string hostId, string guestId)
        {
            if (mode != GameMode.Client) return;
            var hb = BlessingLibrary.Get(hostId); var gb = BlessingLibrary.Get(guestId);
            var p0 = players.Count > 0 ? players[0] : null;
            var p1 = players.Count > 1 ? players[1] : null;
            ApplyOnlineGateChoice(p0, hb);
            ApplyOnlineGateChoice(p1, gb);
            if (gate != null) gate.Close();
            if (GameUI.Instance != null) GameUI.Instance.HideGate();
            running = true; paused = false; Time.timeScale = 1f;
            Notify("祝福已生效：" + (gb != null ? gb.name : "?") + (gb != null && gb.isCurse ? "（诅咒）" : ""));
        }

        public void ResignToMenu()
        {
            GameFlow.Enter(GamePhase.MainMenu, "ResignToMenu");
            running = false;
            over = true;
            paused = false;
            waitingForPartner = false;
            Time.timeScale = 1f;
            if (MusicManager.Instance != null) MusicManager.Instance.Play(MusicManager.Menu);
            if (net != null) net.Stop();
            // 清空场上所有战斗实体（敌人/掉落），避免残留在菜单背景里
            foreach (var e in activeEnemies)
                if (e != null && e.gameObject.activeSelf) poolEnemies.Release(e);
            activeEnemies.Clear();
            netGhosts.Clear();
            _ghostSeen.Clear();
            for (int i = activeDrops.Count - 1; i >= 0; i--)
            {
                var d = activeDrops[i];
                if (d != null && d.gameObject.activeSelf) poolDrops.Release(d);
            }
            activeDrops.Clear();
            // 清空特效（避免残留残影）
            if (fx != null) fx.ClearAll();
            GameUI.Instance.ShowMenu();
        }

        // ---- 场景 ----
        void BuildScene()
        {
            sceneRoot = new GameObject("Scene").transform;
            sceneRoot.SetParent(worldRoot);
            ApplyLevelTheme(1); // 初始第 1 关
        }

        // 按关卡主题渲染背景（换关时销毁旧场景重建）
        void ApplyLevelTheme(int level)
        {
            if (sceneRoot == null) return;
            if (level == currentLevel) return;
            currentLevel = level;

            // 清空旧场景
            for (int i = sceneRoot.childCount - 1; i >= 0; i--)
                Destroy(sceneRoot.GetChild(i).gameObject);

            var t = LevelThemes.ThemeForWave((level - 1) * GameConfig.WavesPerLevel + 1);

            // 背景：优先使用 AI 像素风背景贴图（level_bg_1~5），按相机实际视野铺满（宽固定540，高自适应）
            // 横屏宽图（1536×960，两侧由原画镜像延展，比例不变、不拉伸）；没有则回退到竖屏旧图
            var bgTex = Resources.Load<Texture2D>($"Sprites/level_bg_{level}_wide");
            if (bgTex == null) bgTex = Resources.Load<Texture2D>($"Sprites/level_bg_{level}");
            if (bgTex != null)
            {
                var bg = new GameObject("Background");
                bg.transform.SetParent(sceneRoot, false);
                var bsr = bg.AddComponent<SpriteRenderer>();
                bool wide = bgTex.width > 800;
                // 宽图 1 像素 = 1 世界单位（1536×960）；旧的竖屏图仍按 540 宽换算
                float ppu = wide ? 1f : bgTex.width / GameConfig.LogicW;
                bsr.sprite = Sprite.Create(bgTex, new Rect(0, 0, bgTex.width, bgTex.height),
                    new Vector2(0.5f, 0.5f), ppu);
                bg.transform.position = Vector3.zero;
                bsr.sortingOrder = -5;
                levelBgTransform = bg.transform;
                levelBgW = bsr.sprite.bounds.size.x;
                levelBgH = bsr.sprite.bounds.size.y;
            }
            else
            {
                // 后备：程序生成背景（渐变 + 石板道 + 装饰）
                BuildFallbackScene(t);
            }

            // 氛围光点（范围跟着当前视野走，宽屏也铺得到处都是）
            float viewH = Camera.main != null ? Camera.main.orthographicSize : GameConfig.LogicH * 0.5f;
            float viewW = Camera.main != null ? viewH * Camera.main.aspect : GameConfig.LogicW * 0.5f;
            for (int i = 0; i < 16; i++)
            {
                var f = new GameObject("Firefly");
                f.transform.SetParent(sceneRoot, false);
                f.transform.position = new Vector3(rng.Next(-(int)viewW + 20, (int)viewW - 20), rng.Next(-(int)viewH + 20, (int)viewH - 20), 0);
                var sr = f.AddComponent<SpriteRenderer>();
                sr.sprite = Gfx.Circle(7, t.firefly);
                sr.sortingOrder = 1;
                var fc = t.firefly;
                fc.a = t.dark ? 0.6f : 0.45f;
                sr.color = fc;
            }

            // 更新相机清屏底色，随主题变化
            if (Camera.main != null) Camera.main.backgroundColor = t.bgBottom;

            // 黑暗关（幽晦深窟）：显示跟随角色的视野遮罩
            EnsureDarkMask(t.dark);

            // 换关公告
            Notify("第 " + level + " 关 · " + t.name + (t.dark ? "（暗夜）" : ""));
        }

        // 后备程序化背景（无 AI 背景贴图时使用）
        void BuildFallbackScene(LevelTheme t)
        {
            // 垂直渐变
            var bg = new GameObject("Background");
            bg.transform.SetParent(sceneRoot, false);
            var bsr = bg.AddComponent<SpriteRenderer>();
            bsr.sprite = Gfx.VGradient((int)GameConfig.LogicW, (int)GameConfig.LogicH, t.bgTop, t.bgBottom);
            bg.transform.position = Vector3.zero;
            bsr.sortingOrder = -5;

            // 中央石板道
            var road = new GameObject("Road");
            road.transform.SetParent(sceneRoot, false);
            var rsr = road.AddComponent<SpriteRenderer>();
            rsr.sprite = Gfx.RoundedRect(210, (int)GameConfig.LogicH, t.road, t.roadEdge, 3, 8);
            road.transform.position = new Vector3(0, 0, 0);
            rsr.sortingOrder = -4;

            // 石板纹理
            for (int i = 0; i < 10; i++)
            {
                var line = new GameObject("RoadSeam");
                line.transform.SetParent(sceneRoot, false);
                line.transform.position = new Vector3(0, -430 + i * 96, 0);
                var lsr = line.AddComponent<SpriteRenderer>();
                Color seam = Color.Lerp(t.road, t.roadEdge, 0.5f);
                seam.a = 0.6f;
                lsr.sprite = Gfx.RoundedRect(180, 3, seam, radius: 1);
                lsr.sortingOrder = -3;
            }

            // 装饰
            for (int i = 0; i < 22; i++)
            {
                bool left = rng.Next(2) == 0;
                float x = left ? rng.Next(-265, -115) : rng.Next(115, 265);
                float y = rng.Next(-460, 460);
                int kind = rng.Next(3);
                float s = rng.Next(16, 42);
                var obj = new GameObject("Prop");
                obj.transform.SetParent(sceneRoot, false);
                obj.transform.position = new Vector3(x, y, 0);
                var sr = obj.AddComponent<SpriteRenderer>();
                if (kind == 0) sr.sprite = Gfx.Circle((int)s, t.tree, Shade(t.tree, 0.7f), 3);
                else if (kind == 1) sr.sprite = Gfx.RoundedRect((int)s, (int)(s * 0.8f), t.rock, Shade(t.rock, 0.7f), 3, 8);
                else sr.sprite = Gfx.Circle((int)(s * 0.8f), Shade(t.tree, 0.9f), Shade(t.tree, 0.6f), 2);
                sr.sortingOrder = -2;
            }
        }

        // 视野遮罩贴图的边长：世界 2000×2000 由 transform.localScale 放大得到。
        // 原来是 2000×2000 = 400 万像素逐像素 Mathf.Sqrt 现场生成（约 100~300ms）→ 拿到「暗影侵蚀」诅咒 / 第一次进黑暗关的瞬间会卡一下。
        // 改为 640×640（40 万像素）+ 放大 3.125 倍 + Bilinear，观感一致。
        const int VisionMaskTex = 800;
        const float VisionMaskWorld = 4800f;   // 遮罩世界边长：横屏/超宽屏下玩家站在边缘也盖满整个画面（半宽 2400 > 16:9 视野半宽 853 + 玩家活动半宽 823）
        const float VisionMaskScale = VisionMaskWorld / VisionMaskTex;   // 6 世界单位/像素

        Sprite VisionMaskSprite(int holeWorld, float edgeAlpha)
        {
            int holePx = Mathf.RoundToInt(holeWorld / VisionMaskScale);
            int bandPx = Mathf.Max(2, Mathf.RoundToInt(24f / VisionMaskScale));   // 过渡带仍是 24 世界单位
            var sp = Gfx.DarkMask(VisionMaskTex, VisionMaskTex, holePx, edgeAlpha, bandPx);
            if (sp != null && sp.texture != null) sp.texture.filterMode = FilterMode.Bilinear;
            return sp;
        }

        // 黑暗视野遮罩（仅黑暗关显示）
        void EnsureDarkMask(bool show)
        {
            if (show)
            {
                if (darkMask == null)
                {
                    var go = new GameObject("DarkMask");
                    go.transform.SetParent(worldRoot, false);
                    var sr = go.AddComponent<SpriteRenderer>();
                    // 遮罩远大于任何视野（2000×2000 世界单位），中心开洞约 200 世界单位，避免边界露出
                    sr.sprite = VisionMaskSprite(200, 0.93f);
                    go.transform.localScale = Vector3.one * VisionMaskScale;
                    sr.sortingOrder = 20; // 盖在角色之上
                    darkMask = go.transform;
                }
                darkMask.gameObject.SetActive(true);
            }
            else if (darkMask != null)
            {
                darkMask.gameObject.SetActive(false);
            }
        }

        // 暗影侵蚀（curse_shadow）的副作用：视野收缩 + 屏幕变暗。
        // 用一张跟随本地玩家的暗影遮罩：中心开一个比暗夜关（200）更小的洞（110），四周压到 0.93 的深色。
        // 诅咒到期 / 死亡后自动隐藏。
        void UpdateCurseVision()
        {
            var lp = localPlayer;
            bool on = lp != null && lp.stats != null && lp.stats.Alive && lp.stats.HasCurse("curse_shadow");
            if (on)
            {
                if (curseMask == null)
                {
                    var go = new GameObject("CurseVisionMask");
                    go.transform.SetParent(worldRoot, false);
                    var sr = go.AddComponent<SpriteRenderer>();
                    sr.sprite = VisionMaskSprite(110, 0.93f);
                    go.transform.localScale = Vector3.one * VisionMaskScale;
                    sr.sortingOrder = 21;   // 在关卡暗夜遮罩（20）之上
                    curseMask = go.transform;
                }
                if (!curseMask.gameObject.activeSelf) curseMask.gameObject.SetActive(true);
                curseMask.position = lp.transform.position;
            }
            else if (curseMask != null && curseMask.gameObject.activeSelf)
            {
                curseMask.gameObject.SetActive(false);
            }
        }

        static Color Shade(Color c, float mul)
        {
            return new Color(c.r * mul, c.g * mul, c.b * mul, c.a);
        }

        Arrow CreateArrowPrefab()
        {
            var go = new GameObject("ArrowPrefab");
            var sr = go.AddComponent<SpriteRenderer>();
            // 纯程序合成像素箭（透明背景，无贴图残留）：深棕箭杆 + 亮橙箭头 + 白尾羽
            sr.sprite = Gfx.ArrowSprite(14, 48, new Color(0.45f, 0.28f, 0.12f), new Color(1f, 0.62f, 0.15f), new Color(0.95f, 0.95f, 0.98f));
            sr.sortingOrder = 8;
            var col = go.AddComponent<CapsuleCollider2D>();
            col.size = new Vector2(8, 26);  // 命中判定盒 8×26（文档：纵向长条降低穿透漏判）
            col.isTrigger = true;
            var rb = go.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.bodyType = RigidbodyType2D.Kinematic;
            var a = go.AddComponent<Arrow>();
            go.SetActive(false);
            return a;
        }

        Enemy CreateEnemyPrefab()
        {
            var go = new GameObject("EnemyPrefab");
            var rb = go.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.freezeRotation = true;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            var col = go.AddComponent<CapsuleCollider2D>();
            col.size = new Vector2(36, 52);
            var e = go.AddComponent<Enemy>();
            go.SetActive(false);
            return e;
        }

        Drop CreateDropPrefab()
        {
            var go = new GameObject("DropPrefab");
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 6;
            var rb = go.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.freezeRotation = true;
            var col = go.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 14f;
            var d = go.AddComponent<Drop>();
            go.SetActive(false);
            return d;
        }

        EnemyProjectile CreateProjectilePrefab()
        {
            var go = new GameObject("ProjectilePrefab");
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Gfx.Circle(14, new Color(0.85f, 0.45f, 0.95f), new Color(0.5f, 0.15f, 0.6f), 3);
            sr.sortingOrder = 7;
            var col = go.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 15f;   // 敌人弹幕粒子碰撞半径 10 → 15（1.5 倍）
            var rb = go.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.bodyType = RigidbodyType2D.Kinematic;
            var p = go.AddComponent<EnemyProjectile>();
            go.SetActive(false);
            return p;
        }

        public void SpawnParticles(Vector2 pos, Color c, int count)
        {
            for (int i = 0; i < count; i++)
            {
                var pp = poolParticles.Get();
                pp.transform.position = pos;
                pp.Init(new Vector2(rng.Next(-120, 121), rng.Next(-120, 121)) * 0.5f, 0.6f, c);
            }
        }

        Particle CreateParticlePrefab()
        {
            var p = new GameObject("ParticlePrefab");
            var sr = p.AddComponent<SpriteRenderer>();
            sr.sprite = Gfx.Circle(6, Color.white);
            sr.sortingOrder = 9;
            var pp = p.AddComponent<Particle>();
            p.SetActive(false);
            return pp;
        }

        public void Shake(float mag)
        {
            // 暂停 / 祝福门（timeScale=0）/ 结算时不震：否则计时器被冻住，画面会一直抖
            if (over || paused || Time.timeScale <= 0f || (gate != null && gate.active)) return;
            shakeMag = Mathf.Max(shakeMag, mag);
            shakeTimer = 0.25f;
        }

        public void Notify(string msg)
        {
            notifyText = msg;
            notifyTimer = 2.5f;
        }

        void Update()
        {
            // 背景动态适配：任何窗口宽高比下铺满相机视野（resize 时自动更新）
            if (levelBgTransform != null && Camera.main != null)
            {
                float camH = Camera.main.orthographicSize * 2f;
                float camW = camH * Camera.main.aspect;
                // 等比 cover：取宽高要放大的较大者，再放大 6% 留出震屏余量（不再是单向拉伸）
                float s = Mathf.Max(camW / levelBgW, camH / levelBgH) * 1.06f;
                if (Mathf.Abs(levelBgTransform.localScale.x - s) > 0.01f)
                    levelBgTransform.localScale = new Vector3(s, s, 1f);
            }

            // 特效补间更新
            if (fx != null) fx.Tick(Time.deltaTime);

            // 联机：收消息 + 定时同步（主机→客机 20Hz 世界快照；客机→主机 20Hz 位置）
            if (net != null)
            {
                net.ProcessIncoming();
                if (net.connected)
                {
                    netSendTimer -= Time.deltaTime;
                    if (netSendTimer <= 0f)
                    {
                        netSendTimer = 1f / 20f;
                        if (mode == GameMode.Client)
                        {
                            if (running && !waitingForPartner && localPlayer != null && localPlayer.stats.Alive)
                                net.SendPlayerPos(localPlayer.transform.position);
                        }
                        else if (mode == GameMode.Host && net.partnerJoined)
                        {
                            net.SendSnapshot();
                        }
                    }
                }
            }

            // 震屏：只抖当前背景图（背景已放大 6% 留余量，不会露出相机底色/橙色边；角色与 UI 不动）。
            // 用 unscaledDeltaTime：即使中途进入祝福门（timeScale=0）也能按时结束，不会一直抖。
            if (shakeTimer > 0f)
            {
                shakeTimer -= Time.unscaledDeltaTime;
                if (shakeTimer <= 0f)
                {
                    shakeTimer = 0f; shakeMag = 0f;
                    if (levelBgTransform != null) levelBgTransform.localPosition = Vector3.zero;
                }
                else if (levelBgTransform != null)
                {
                    levelBgTransform.localPosition = (Vector3)(Random.insideUnitCircle * shakeMag);
                }
            }

            // 黑暗遮罩跟随本地玩家（幽晦深窟）
            if (darkMask != null && darkMask.gameObject.activeSelf && localPlayer != null)
            {
                darkMask.position = localPlayer.transform.position;
            }
            // 暗影侵蚀诅咒：视野收缩、屏幕变暗
            UpdateCurseVision();

            if (notifyTimer > 0f)
            {
                notifyTimer -= Time.deltaTime;
                if (notifyTimer <= 0f) notifyText = "";
            }

            // 联机等待：第二人加入后自动开始
            if (waitingForPartner && net != null && net.partnerJoined)
            {
                BuildPlayersAndStart();
            }
            // 主机等待掉线队友重新加入成功：恢复本局（若当时正在祝福门，则重新广播同一扇门）
            if (waitingForRejoin && net != null && net.partnerJoined)
            {
                waitingForRejoin = false; disconnectNotified = false;
                if (GameUI.Instance != null) GameUI.Instance.HideWaiting();
                if (over) return;
                if (gate != null && gate.active && gate.left != null && gate.right != null)
                {
                    gateHostPick = -1; gateGuestPick = -1; onlineGate = true;
                    if (net.connected) net.SendGate(gate.left.id, gate.right.id, gateIsMilestone);
                    running = false; paused = false; Time.timeScale = 0f;
                    if (GameUI.Instance != null) GameUI.Instance.ShowGate();
                    Notify("队友已重新加入，继续选择祝福");
                }
                else
                {
                    running = true; paused = false; Time.timeScale = 1f;
                    Notify("队友已重新加入，游戏继续！");
                }
            }
            // 联机断线：暂停并显示“有人退出”；主机保留房间等待重连（也可结束本局），客机可返回房间列表重新加入
            if (net != null && (mode == GameMode.Host || mode == GameMode.Client) && !waitingForPartner && !over && runTime > 0.3f && !net.connected && !disconnectNotified)
            {
                disconnectNotified = true;
                running = false; paused = true; Time.timeScale = 0f;
                if (mode == GameMode.Host)
                {
                    waitingForRejoin = true;
                    net.BeginRejoinListen();
                    if (GameUI.Instance != null) GameUI.Instance.ShowRejoinHost();
                    Notify("队友已退出，游戏已暂停，等待重新加入…");
                }
                else if (mode == GameMode.Client)
                {
                    waitingForRejoin = true;
                    if (net != null) net.Stop();
                    if (GameUI.Instance != null) GameUI.Instance.ShowRejoinClient();
                    Notify("主机已退出或连接断开，游戏已暂停");
                }
            }

            // 全局输入：Esc 统一在此处理（只处理一次，避免与 GameUI 重复触发）
            // 先交给 GameUI.HandleEscBack()：确认弹窗→取消、TAB→关、替换界面→放弃、补给商店→关、
            // 暂停→继续、结算/过关→主菜单、设置/商店/选角/选关/房间→主菜单、注册→登录；
            // 都没命中（战斗中）再走「暂停/恢复」。
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                var ui = GameUI.Instance;
                bool handled = ui != null && ui.HandleEscBack();
                if (!handled && !over && (running || paused)) TogglePause();
            }
            if (Input.GetKeyDown(KeyCode.Return) && over)
            {
                Restart();
            }

            if (!running || over) return;

            // 安全阀：战斗中 running=true 但波次既不活跃、又没有祝福门 / 替换界面挡着（异常状态），
            // 1.5 秒后自动续上下一波，避免「没有怪也不结束」的卡死。
            if (mode != GameMode.Client && waves != null && !waves.waveActive && !(gate != null && gate.active) && pendingBlessDef == null && !waitingForPartner)
            {
                waveIdleTimer += Time.unscaledDeltaTime;
                if (waveIdleTimer > 1.5f) { waveIdleTimer = 0f; StartWave(); }
            }
            else waveIdleTimer = 0f;

            runTime += Time.deltaTime;
            if (mode != GameMode.Client) waves.Tick(Time.deltaTime);   // 客机的波次进度由主机快照给出

            // 救助检测（由主机判定并广播客机血量）
            if (mode == GameMode.Host)
            {
                HandleRescue();
            }

            // 磁吸：椭圆判定（水平170、向上560、向下40）+ 拾取核（半径48）
            // 拾取核每帧检测（保手感），椭圆磁吸每 3 帧检测一次（降频省开销）
            dropCheckFrame++;
            bool doEllipse = (dropCheckFrame % 3) == 0;
            for (int di = activeDrops.Count - 1; di >= 0; di--)
            {
                var d = activeDrops[di];
                if (d == null || !d.gameObject.activeSelf)
                {
                    activeDrops.RemoveAt(di);
                    continue;
                }
                if (d.magnetic) continue;
                foreach (var pl in players)
                {
                    if (!pl.stats.Alive) continue;
                    Vector2 delta = d.transform.position - pl.transform.position;
                    float dist = delta.magnitude;
                    if (dist < 48f)
                    {
                        d.TryPickup(pl); // 移除并 release，倒序遍历安全
                        break;
                    }
                    if (!doEllipse) continue; // 椭圆磁吸降频
                    float a = 170f * pl.stats.MagnetRadius / GameConfig.MagnetRadius;
                    float bUp = 560f * pl.stats.MagnetRadius / GameConfig.MagnetRadius;
                    float b = delta.y >= 0f ? bUp : 40f;
                    float ell = (delta.x * delta.x) / (a * a) + (delta.y * delta.y) / (b * b);
                    if (ell <= 1f)
                    {
                        d.magnetic = true;
                        break;
                    }
                }
            }
        }

        void HandleRescue()
        {
            foreach (var p in players)
            {
                if (p.stats.Alive) continue;
                // 找附近存活队友
                foreach (var other in players)
                {
                    if (other == p || !other.stats.Alive) continue;
                    float d = Vector2.Distance(p.transform.position, other.transform.position);
                    if (d < 50f && other.isLocal && Input.GetKeyDown(KeyCode.E))
                    {
                        p.Rescue();
                        break;
                    }
                }
            }
        }

        // ================= 联机（主机）：代客机结算主动技能 =================
        // 客机本地已完成位移/动画；主机按收到的技能事件，在权威世界中对客机角色（playerId=1）的位置结算效果
        public void HostApplyClientSkill(int characterId, Vector2 dir)
        {
            if (mode != GameMode.Host || players == null) return;
            Player p1 = null;
            foreach (var p in players) if (p != null && p.playerId == 1) { p1 = p; break; }
            if (p1 == null || p1.stats == null || !p1.stats.Alive) return;
            Vector2 start = p1.transform.position;
            if (dir.sqrMagnitude < 0.0001f) dir = Vector2.right;
            dir.Normalize();
            if (characterId == (int)CharacterId.Mei)
            {
                // 客机烈焰冲刺：沿冲刺方向补 4 处火焰地带（每跳 4 点、归属客机 playerId=1、可正常击杀掉落）
                for (int i = 0; i < 4; i++) p1.SpawnFireZone(start + dir * (i * 46f));
                if (fx != null) fx.SpawnBurst("fx_flame_puff", start, 1.3f, 2.4f, 0.42f, true);
            }
            else if (characterId == (int)CharacterId.Yan)
            {
                // 客机磐石壁垒：150 范围内敌人震退 520 + 冲击环
                for (int i = activeEnemies.Count - 1; i >= 0; i--)
                {
                    var e = activeEnemies[i];
                    if (e == null || !e.gameObject.activeSelf || e.ghost) continue;
                    Vector2 dd = (Vector2)e.transform.position - start;
                    if (dd.magnitude <= 150f) e.ApplyKnockback(dd.sqrMagnitude > 0.0001f ? dd.normalized : dir, 520f);
                }
                if (fx != null) fx.SpawnBurst("fx_shockwave", start, 0.8f, 3.0f, 0.45f, true);
                Shake(4f);
            }
            else if (fx != null)
            {
                fx.SpawnBurst(characterId == (int)CharacterId.Lan ? "fx_roll_wind" : "fx_shadow_wisp", start, 0.9f, 1.9f, 0.38f, true);
            }
        }

        // ================= 联机（客机）：应用主机快照 =================
        static int SnapI(object o) { return System.Convert.ToInt32(o, System.Globalization.CultureInfo.InvariantCulture); }
        static float SnapF(object o) { return System.Convert.ToSingle(o, System.Globalization.CultureInfo.InvariantCulture); }

        public void ApplyHostSnapshot(Dictionary<string, object> d)
        {
            if (mode != GameMode.Client || waitingForPartner) return;
            int w = d.ContainsKey("w") ? SnapI(d["w"]) : 0;
            if (d.ContainsKey("sc")) score = SnapI(d["sc"]);
            if (d.ContainsKey("tk")) totalKills = SnapI(d["tk"]);
            if (w > 0 && waves != null)
            {
                waves.wave = w;
                int lv = LevelThemes.LevelForWave(w);
                if (lv != currentLevel) ApplyLevelTheme(lv);
            }
            // ---- 玩家：血量/护盾以主机为准；远端玩家位置做插值 ----
            if (d.ContainsKey("ps") && d["ps"] is List<object> psList)
            {
                foreach (var rowObj in psList)
                {
                    var row = rowObj as List<object>;
                    if (row == null || row.Count < 6) continue;
                    int pid = SnapI(row[0]);
                    float hp = SnapF(row[1]);
                    float mhp = SnapF(row[2]);
                    float sh = SnapF(row[3]);
                    float px = SnapF(row[4]);
                    float py = SnapF(row[5]);
                    Player pl = null;
                    foreach (var q in players) if (q != null && q.playerId == pid) { pl = q; break; }
                    if (pl == null || pl.stats == null) continue;
                    pl.stats.maxHp = Mathf.Max(1f, mhp);
                    // 分数/击杀/个人击杀金币经验从主机快照同步（客机不再显示 0 分 0 金币 / 不升级）
                    if (row.Count >= 11)
                    {
                        pl.stats.kills = SnapI(row[6]);
                        pl.stats.coins = SnapI(row[7]);
                        if (pl.stats.expSystem != null)
                        {
                            pl.stats.expSystem.level = Mathf.Clamp(SnapI(row[8]), 1, PlayerExp.MaxLevel);
                            pl.stats.expSystem.currentExp = Mathf.Max(0, SnapI(row[9]));
                            pl.stats.expSystem.expToNext = Mathf.Max(1, SnapI(row[10]));
                        }
                    }
                    if (pl.isLocal)
                    {
                        float oldHp = pl.stats.hp;
                        pl.stats.hp = Mathf.Clamp(hp, 0f, pl.stats.maxHp);   // 本地血量由主机说了算（倒地/被救都会同步过来）
                        pl.stats.shield = sh;
                        if (hp < oldHp - 0.5f && hp > 0f)
                        {
                            if (pl.rig != null) pl.rig.TriggerHit();
                            if (sfx != null) sfx.Play(sfx.hurt);
                        }
                    }
                    else
                    {
                        pl.transform.position = Vector2.Lerp(pl.transform.position, new Vector2(px, py), 0.4f);
                        pl.stats.hp = hp;
                        pl.stats.shield = sh;
                    }
                }
            }
            // ---- 敌人：主机快照 → 客机只读镜像 ----
            _ghostSeen.Clear();
            if (d.ContainsKey("l") && d["l"] is List<object> list)
            {
                foreach (var rowObj in list)
                {
                    var row = rowObj as List<object>;
                    if (row == null || row.Count < 7) continue;
                    int id = SnapI(row[0]);
                    EnemyType t = (EnemyType)SnapI(row[1]);
                    float ex = SnapF(row[2]);
                    float ey = SnapF(row[3]);
                    float ehp = SnapF(row[4]);
                    float emhp = SnapF(row[5]);
                    int ewave = SnapI(row[6]);
                    _ghostSeen.Add(id);
                    Enemy e;
                    if (netGhosts.TryGetValue(id, out e) && e != null)
                    {
                        e.ghostTarget = new Vector2(ex, ey);
                        if (ehp < e.hp - 0.01f) e.PlayGhostHitVisual(false);   // 客机镜像怪掉血时补打击反馈（闪白+火花）
                        e.hp = ehp;
                        e.maxHp = emhp;
                    }
                    else
                    {
                        int before = activeEnemies.Count;
                        SpawnEnemy(t, new Vector2(ex, ey), Mathf.Max(1, ewave));
                        e = activeEnemies.Count > before ? activeEnemies[activeEnemies.Count - 1] : null;
                        if (e == null) continue;
                        e.ghost = true;
                        e.ghostTarget = new Vector2(ex, ey);
                        e.hp = ehp;
                        e.maxHp = emhp;
                        foreach (var c in e.GetComponentsInChildren<Collider2D>(true)) c.enabled = false;
                        netGhosts[id] = e;
                    }
                }
            }
            // 主机那边已经死掉的敌人：直接回收（不给本地经验/掉落）
            if (netGhosts.Count > 0)
            {
                _ghostRemove.Clear();
                foreach (var kv in netGhosts)
                    if (kv.Value == null || !_ghostSeen.Contains(kv.Key)) _ghostRemove.Add(kv.Key);
                for (int i = 0; i < _ghostRemove.Count; i++)
                {
                    int id = _ghostRemove[i];
                    Enemy e;
                    if (netGhosts.TryGetValue(id, out e) && e != null)
                    {
                        activeEnemies.Remove(e);
                        poolEnemies.Release(e);
                    }
                    netGhosts.Remove(id);
                }
            }
        }

        // 客机收到主机同步的怪物死亡特效：死亡碎点 + 白色粒子 + 音效
        public void OnRemoteDeathFx(float x, float y, bool boss)
        {
            if (mode != GameMode.Client) return;
            Vector2 p = new Vector2(x, y);
            if (fx != null) fx.SpawnDeath("fx_monster_death", p);
            SpawnParticles(p, Color.white, boss ? 12 : 6);
            if (sfx != null) sfx.Play(sfx.hit);
        }

        // 客机收到主机命中特效：受击爆点 + 火花（暴击则爆星），让客机也能看到自己/队友的命中反馈
        public void OnRemoteHitFx(float x, float y, bool crit)
        {
            if (mode != GameMode.Client || fx == null) return;
            Vector2 p = new Vector2(x, y);
            fx.SpawnHitFlash("fx_monster_hit", p, 0.10f);
            fx.SpawnBurst(crit ? "fx_crit_burst" : "fx_hit_spark", p, 0.55f, 1.15f, 0.25f, true);
            // 顺带让最近的镜像怪闪白/弹缩
            Enemy best = null; float bd = 80f * 80f;
            foreach (var e in activeEnemies)
            {
                if (e == null || !e.gameObject.activeSelf) continue;
                float d = ((Vector2)e.transform.position - p).sqrMagnitude;
                if (d < bd) { bd = d; best = e; }
            }
            if (best != null && best.ghost) best.PlayGhostHitVisual(crit);
        }

        // 主机一次性事件：关卡完成 / 通关 / 全员倒地结算
        public void OnHostEvent(string k)
        {
            if (mode != GameMode.Client) return;
            switch (k)
            {
                case "lvl":
                    running = false;
                    if (GameUI.Instance != null) GameUI.Instance.ShowLevelComplete(Mathf.Max(1, waves.wave));
                    break;
                case "clear":
                    running = false;
                    if (GameUI.Instance != null) GameUI.Instance.ShowGameCleared(score, waves.wave);
                    break;
                case "over":
                    if (!over)
                    {
                        over = true;
                        running = false;
                        paused = false;
                        Time.timeScale = 1f;
                        if (sfx != null) sfx.Play(sfx.death);
                        if (GameUI.Instance != null) GameUI.Instance.ShowResult(score, waves.wave);
                    }
                    break;
            }
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }
    }

    // 敌弹
    public class EnemyProjectile : MonoBehaviour
    {
        public Vector2 velocity;
        public float damage;
        public bool ghost;      // 客机表现弹
        float lifetime = 4f;
        SpriteRenderer sr;
        string currentKey;
        static readonly Dictionary<string, Sprite> bulletCache = new Dictionary<string, Sprite>();

        public void Launch(Vector2 pos, Vector2 dir, float speed, float dmg, string bulletKey = null)
        {
            transform.position = pos;
            ghost = false;
            velocity = dir * speed;
            damage = dmg;
            lifetime = 4f;
            currentKey = bulletKey;
            // 按怪物类型换弹种贴图（24×24 显示，素材 32×32 → PPU=32/24）
            if (sr == null) sr = GetComponent<SpriteRenderer>();
            if (!string.IsNullOrEmpty(bulletKey))
            {
                if (!bulletCache.TryGetValue(bulletKey, out var sp) || sp == null)
                {
                    var tex = Resources.Load<Texture2D>($"Sprites/projectile/{bulletKey}");
                    if (tex != null)
                    {
                        sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), tex.width / 36f);   // 敌人弹幕粒子显示 36px（原 24px 的 1.5 倍）
                        bulletCache[bulletKey] = sp;
                    }
                }
                if (sp != null) sr.sprite = sp;
            }
            // 按弹道方向旋转
            transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
        }

        void Update()
        {
            transform.position += (Vector3)velocity * Time.deltaTime;
            lifetime -= Time.deltaTime;
            if (lifetime <= 0f) Game.Instance.poolProjectiles.Release(this);
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            var pl = other.GetComponent<Player>();
            if (ghost)
            {
                if (pl != null && pl.stats.Alive)
                {
                    var gg = Game.Instance;
                    if (gg != null && gg.fx != null)
                    {
                        if (currentKey == "bullet_spore") gg.fx.SpawnBurst("fx_spore_puff", transform.position, 1f, 1.15f, 0.30f, false);
                        else if (currentKey == "bullet_fire" || currentKey == "bullet_ember") gg.fx.SpawnBurst("fx_flame_puff", transform.position, 1f, 1.15f, 0.35f, true);
                        else if (currentKey == "bullet_rock") gg.fx.SpawnBurst("fx_rock_warn", transform.position, 0.5f, 1.0f, 0.3f, false);
                        else gg.fx.SpawnBurst("fx_hit_spark", transform.position, 0.6f, 1.1f, 0.25f, true);
                    }
                    Game.Instance.poolProjectiles.Release(this);
                }
                return;
            }
            if (pl != null && pl.stats.Alive)
            {
                pl.OnHit(damage, -1, out _);
                if (currentKey == "bullet_spore") pl.ApplySlow(0.6f, 2f);   // 孢子云 / 蛛丝：命中减速
                // 弹着点特效：火焰弹 → 火焰烟焰；孢子弹 → 孢子雾
                var g = Game.Instance;
                if (g != null && g.fx != null)
                {
                    if (currentKey == "bullet_spore") g.fx.SpawnBurst("fx_spore_puff", transform.position, 1f, 1.15f, 0.30f, false);
                    else if (currentKey == "bullet_fire" || currentKey == "bullet_ember") g.fx.SpawnBurst("fx_flame_puff", transform.position, 1f, 1.15f, 0.35f, true);
                }
                Game.Instance.poolProjectiles.Release(this);
            }
        }
    }

    // 粒子（对象池管理）
    public class Particle : MonoBehaviour
    {
        Vector2 vel;
        float life;
        float maxLife;
        SpriteRenderer sr;
        Color baseColor = Color.white;

        public void Init(Vector2 v, float lifetime, Color color)
        {
            vel = v;
            life = lifetime;
            maxLife = lifetime;
            if (sr == null) sr = GetComponent<SpriteRenderer>();
            baseColor = color;
            sr.color = color;
        }

        void Update()
        {
            life -= Time.deltaTime;
            transform.position += (Vector3)vel * Time.deltaTime;
            vel *= 0.9f;
            float k = maxLife > 0f ? life / maxLife : 0f;
            if (sr) sr.color = new Color(baseColor.r, baseColor.g, baseColor.b, baseColor.a * k);
            if (life <= 0f && Game.Instance != null) Game.Instance.poolParticles.Release(this);
        }
    }
}
