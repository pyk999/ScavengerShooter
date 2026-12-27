// 掉落物：金币、经验、祝福光球、诅咒结晶、治疗果实。磁吸、悬停、拾取归属。
using UnityEngine;
using System.Collections.Generic;

namespace Scavenger
{
    public enum DropType { Coin, Xp, Blessing, Curse, Heal }

    public class Drop : MonoBehaviour
    {
        public DropType type;
        public int value;
        public float lifetime = 30f;
        public bool magnetic;
        public bool ghost;          // 客机：只做表现（奖励由主机权威结算/快照回传）
        public int netId;
        public float hoverPhase;
        float settleTimer;   // 圈外静止计时：0.5 秒后起飞
        float flySpeed;      // 飞行速度（加速度累加）

        SpriteRenderer sr;
        Rigidbody2D rb;
        Vector2 spawnVel;

        void Awake()
        {
            sr = GetComponent<SpriteRenderer>();
            if (sr == null) sr = gameObject.AddComponent<SpriteRenderer>();
            rb = GetComponent<Rigidbody2D>();
            if (rb == null) rb = gameObject.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.freezeRotation = true;
            var col = GetComponent<Collider2D>();
            if (col == null) col = gameObject.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
        }

        public void Init(DropType t, Vector2 pos, Vector2 vel)
        {
            type = t;
            ghost = false;
            transform.position = pos;
            lifetime = 30f;
            magnetic = false;
            hoverPhase = Random.Range(0f, 6.28f);
            settleTimer = 0.5f;  // 0.5 秒静止后起飞（V2.0）
            spawnVel = vel;
            rb.velocity = vel;

            // 外观：真实图标（金币/经验碎片/治疗果实/祝福/诅咒）
            switch (t)
            {
                case DropType.Coin:
                    sr.sprite = DropIcon("coin_icon") ?? Gfx.Circle(20, new Color(1f, 0.85f, 0.2f), new Color(0.75f, 0.55f, 0.05f), 3);
                    value = Random.Range(3, 9);   // 文档 6.1：小怪金币掉落 3~8（击杀时按怪物表 coin 列覆盖）
                    break;
                case DropType.Xp:
                    sr.sprite = DropIcon("icon_exp_shard") ?? Gfx.Circle(16, new Color(0.4f, 0.9f, 1f), new Color(0.15f, 0.5f, 0.7f), 2);
                    value = 15; // 经验石一次性 +15
                    break;
                case DropType.Blessing:
                    // 预 roll 祝福并显示对应图标（统一走 BlessingLibrary.IconName，与 TAB 面板同一套）
                    blessingId = BlessingLibrary.RollBlessing(Game.Instance.rng).id;
                    sr.sprite = BlessingIcon(BlessingLibrary.IconName(blessingId)) ?? Gfx.Circle(24, new Color(0.3f, 1f, 0.45f), new Color(0.1f, 0.55f, 0.25f), 3);
                    value = 1;
                    break;
                case DropType.Curse:
                    curseId = BlessingLibrary.RollCurse(Game.Instance.rng).id;
                    sr.sprite = BlessingIcon(BlessingLibrary.IconName(curseId)) ?? Gfx.Circle(24, new Color(0.7f, 0.2f, 0.9f), new Color(0.4f, 0.05f, 0.55f), 3);
                    value = 1;
                    break;
                case DropType.Heal:
                    sr.sprite = DropIcon("icon_fruit_heal") ?? Gfx.Circle(22, new Color(1f, 0.4f, 0.4f), new Color(0.7f, 0.15f, 0.15f), 3);
                    value = 1;
                    break;
            }
        }

        // 祝福/诅咒掉落的具体 id（Init 时预 roll，拾取时使用）
        public string blessingId;
        public string curseId;

        // 客机：应用主机同步来的祝福/诅咒 id，并换成对应图标
        public void ApplyNetIds(string bId, string cId)
        {
            if (!string.IsNullOrEmpty(bId)) { blessingId = bId; var s = BlessingIcon(BlessingLibrary.IconName(bId)); if (s != null) sr.sprite = s; }
            if (!string.IsNullOrEmpty(cId)) { curseId = cId; var s = BlessingIcon(BlessingLibrary.IconName(cId)); if (s != null) sr.sprite = s; }
        }

        // 祝福/诅咒图标缓存（图集 image48-69）
        static readonly Dictionary<string, Sprite> blessIconCache = new Dictionary<string, Sprite>();
        static Sprite BlessingIcon(string key)
        {
            if (blessIconCache.TryGetValue(key, out var s) && s != null) return s;
            var tex = Resources.Load<Texture2D>($"Sprites/blessing/{key}");
            if (tex == null) return null;
            tex.filterMode = FilterMode.Point;   // 像素图标：保持锐利
            // 比例统一：最长边缩放到 44 像素（原图有横有竖、统一按高度会显得忽大忽小）
            float ppu = Mathf.Max(tex.width, tex.height) / 44f;
            s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), ppu);
            blessIconCache[key] = s;
            return s;
        }

        // 掉落物图标缓存（从 UI 素材包加载，真实像素图标）
        static readonly Dictionary<string, Sprite> dropIconCache = new Dictionary<string, Sprite>();
        static Sprite DropIcon(string key)
        {
            if (dropIconCache.TryGetValue(key, out var s) && s != null) return s;
            Sprite sp = null;
            string[] paths = { $"Sprites/shop/{key}", $"Sprites/linkage/{key}" };
            foreach (var p in paths)
            {
                var tex = Resources.Load<Texture2D>(p);
                if (tex == null) continue;
                sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), tex.height / 36f);
                break;
            }
            dropIconCache[key] = sp;
            return sp;
        }

        void Update()
        {
            lifetime -= Time.deltaTime;
            if (lifetime <= 0f) { Game.Instance.activeDrops.Remove(this); Game.Instance.poolDrops.Release(this); return; }

            // 圈外回收（V2.0）：0.5 秒静止后直接起飞飞向玩家（初速 620、加速 900、上限 1000）
            if (!magnetic)
            {
                settleTimer -= Time.deltaTime;
                if (settleTimer <= 0f)
                {
                    // 起飞：无条件飞向最近玩家
                    var pl = Game.Instance.FindNearestAlivePlayer(transform.position);
                    if (pl != null)
                    {
                        magnetic = true;
                        flySpeed = 620f;
                    }
                }
            }

            // 悬停
            hoverPhase += Time.deltaTime * 4f;
            if (!magnetic)
            {
                var p = transform.position;
                p.y += Mathf.Sin(hoverPhase) * 0.4f * Time.deltaTime * 30f;
                rb.velocity *= 0.96f;
            }
            else
            {
                // 飞向玩家：加速至上限
                var pl = Game.Instance.FindNearestAlivePlayer(transform.position);
                if (pl != null)
                {
                    Vector2 dir = (pl.transform.position - transform.position).normalized;
                    flySpeed = Mathf.Min(1000f, flySpeed + 900f * Time.deltaTime);
                    rb.velocity = dir * flySpeed;
                }
            }
        }

        public void TryPickup(Player p)
        {
            if (ghost)
            {
                // 客机表现用掉落物：本地只播放拾取音并回收，不结算奖励、不发网络包
                if (Game.Instance.sfx != null) Game.Instance.sfx.Play(Game.Instance.sfx.pickup);
                Game.Instance.activeDrops.Remove(this);
                Game.Instance.poolDrops.Release(this);
                return;
            }
            // 同步拾取事件（双人模式下由拾取方同步给对方）
            if (Game.Instance.net != null && Game.Instance.net.connected && p.isLocal)
                Game.Instance.net.SendPickup(p.playerId, type.ToString().ToLowerInvariant());

            switch (type)
            {
                case DropType.Coin:
                    // 财富眷顾：金币掉落 +15%/层
                    int gain = value;
                    int wealthLv = p.stats.GetLevel("wealth");
                    if (wealthLv > 0) gain = Mathf.RoundToInt(gain * (1f + 0.15f * wealthLv));
                    p.stats.coins += gain;
                    Game.Instance.sfx.Play(Game.Instance.sfx.pickup);
                    break;
                case DropType.Xp:
                    // 经验石 +15（走 AddExp 结算，可连续升级）
                    p.stats.AddExp(value > 0 ? value : 15);
                    Game.Instance.sfx.Play(Game.Instance.sfx.pickup);
                    break;
                case DropType.Blessing:
                    // 用 Init 时预 roll 的祝福（图标与内容一致）
                    var b = BlessingLibrary.Get(string.IsNullOrEmpty(blessingId) ? "sharp_arrow" : blessingId);
                    if (b == null) b = BlessingLibrary.RollBlessing(Game.Instance.rng);
                    Game.Instance.GainBlessing(p, b);   // 同种叠层 / 满 8 种时弹替换界面
                    Game.Instance.sfx.Play(Game.Instance.sfx.bless);
                    if (Game.Instance.mode == GameMode.Host && Game.Instance.net != null && Game.Instance.net.connected)
                        Game.Instance.net.SendDropBless(p.playerId, b.id, false);
                    break;
                case DropType.Curse:
                    var c = BlessingLibrary.Get(string.IsNullOrEmpty(curseId) ? "curse_blood" : curseId);
                    if (c == null) c = BlessingLibrary.RollCurse(Game.Instance.rng);
                    p.stats.ApplyCurse(c);
                    Game.Instance.Notify("「" + p.displayName + "」中了诅咒：" + c.name);
                    Game.Instance.sfx.Play(Game.Instance.sfx.curse);
                    if (Game.Instance.mode == GameMode.Host && Game.Instance.net != null && Game.Instance.net.connected)
                        Game.Instance.net.SendDropBless(p.playerId, c.id, true);
                    break;
                case DropType.Heal:
                    p.stats.Heal(p.stats.maxHp * 0.25f);
                    Game.Instance.sfx.Play(Game.Instance.sfx.pickup);
                    break;
            }
            Game.Instance.activeDrops.Remove(this);
            Game.Instance.poolDrops.Release(this);
        }
    }
}
