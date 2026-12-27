// 箭矢：直线飞行，命中判定（穿透/暴击/吸血/多重箭由发射方属性决定）。
using System.Collections.Generic;
using UnityEngine;

namespace Scavenger
{
    public class Arrow : MonoBehaviour
    {
        public Vector2 velocity;
        public float damage;
        public int pierceRemaining;
        public bool isCrit;
        public float lifeSteal;
        public int ownerId;
        public float lifetime = 3f;

        public int ownerPlayerId;
        public string arrowKey;   // 箭矢外观 key（仅用于显示，不代表效果）
        // 效果标记（由发射方根据已获祝福独立传入，与外观 key 解耦：
        // 同时拥有多个稀有祝福时外观只会显示一个，但每个祝福的效果都必须生效）
        public bool explosive;    // 爆裂箭：命中范围爆炸
        public bool slowHit;      // 时光减缓：命中减速
        public int echoLevel;     // 箭之回响：命中时按层数概率追加追踪箭（0 = 无）
        public Enemy homingTarget;  // 多重箭/回响追踪：飞行中持续朝锁定目标修正方向（不切割、纯弹道追踪）
        public float homingTurnRate = 720f;

        readonly HashSet<int> hitSet = new HashSet<int>();
        SpriteRenderer sr;
        static readonly Dictionary<string, Sprite> arrowCache = new Dictionary<string, Sprite>();
        float trailTimer;

        void Awake()
        {
            sr = GetComponent<SpriteRenderer>();
            if (sr == null) sr = gameObject.AddComponent<SpriteRenderer>();
        }

        public void Launch(Vector2 pos, Vector2 dir, float speed, float dmg, int pierce, bool crit, float steal, int owner, float range = 0f, string arrowKey = null,
            bool explosive = false, bool slowHit = false, int echoLv = 0, float sizeMult = 1f, Enemy homingTarget = null)
        {
            this.homingTarget = homingTarget;
            transform.position = pos;
            velocity = dir * speed;
            damage = dmg;
            pierceRemaining = pierce;
            isCrit = crit;
            lifeSteal = steal;
            ownerId = owner;
            ownerPlayerId = owner;
            this.arrowKey = arrowKey;
            this.explosive = explosive;
            this.slowHit = slowHit;
            this.echoLevel = echoLv;
            transform.localScale = Vector3.one * Mathf.Max(0.5f, sizeMult);   // 箭矢扩大：体积 +15%/层
            // 射程限制：lifetime = range / speed（range=0 表示不限制，用默认 3s）
            lifetime = range > 0f ? range / speed : 3f;
            hitSet.Clear();
            // 箭矢外观：按角色/祝福加载素材（32×64 → 显示 24×48）
            if (!string.IsNullOrEmpty(arrowKey))
            {
                if (!arrowCache.TryGetValue(arrowKey, out var sp) || sp == null)
                {
                    var tex = Resources.Load<Texture2D>($"Sprites/arrow/{arrowKey}");
                    if (tex != null)
                    {
                        sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), tex.width / 24f);
                        arrowCache[arrowKey] = sp;
                    }
                }
                if (sp != null) sr.sprite = sp;
            }
            // 箭矢精灵为竖直绘制（箭头朝 +Y），旋转角 = 方向角 - 90°
            transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f);
        }

        void Update()
        {
            // ---- 多重箭/追踪箭：锁定目标后每帧向目标方向修正（MoveTowardsAngle），不再从两根箭的空隙漏过 ----
            if (homingTarget != null && (!homingTarget.gameObject.activeSelf || homingTarget.hp <= 0f)) homingTarget = null;
            if (homingTarget != null && velocity.sqrMagnitude > 1f)
            {
                Vector2 toT = (Vector2)homingTarget.transform.position - (Vector2)transform.position;
                if (toT.sqrMagnitude > 1f)
                {
                    float cur = Mathf.Atan2(velocity.y, velocity.x) * Mathf.Rad2Deg;
                    float want = Mathf.Atan2(toT.y, toT.x) * Mathf.Rad2Deg;
                    float next = Mathf.MoveTowardsAngle(cur, want, homingTurnRate * Time.deltaTime);
                    velocity = Quaternion.Euler(0f, 0f, next - cur) * velocity;
                    transform.rotation = Quaternion.Euler(0f, 0f, next - 90f);   // 箭矢贴图朝上，对齐弹道
                }
            }
            Vector3 p = transform.position;
            p += (Vector3)velocity * Time.deltaTime;
            transform.position = p;
            lifetime -= Time.deltaTime;

            // 客机本地表现箭：ghost 敌人的碰撞体被禁用了，用距离检测补打击特效（不扣血、不结算，扣血仍由主机权威）
            var gcl = Game.Instance;
            if (gcl != null && gcl.mode == GameMode.Client)
            {
                Vector2 pp = p; float hitR2 = 28f * 28f;
                for (int gi = 0; gi < gcl.activeEnemies.Count; gi++)
                {
                    var ge = gcl.activeEnemies[gi];
                    if (ge == null || !ge.ghost || !ge.gameObject.activeSelf || ge.hp <= 0f) continue;
                    int gid = ge.GetInstanceID();
                    if (hitSet.Contains(gid)) continue;
                    Vector2 ep = (Vector2)ge.transform.position;
                    if ((ep - pp).sqrMagnitude > hitR2) continue;
                    hitSet.Add(gid);
                    if (gcl.fx != null)
                    {
                        gcl.fx.SpawnHitFlash("fx_monster_hit", ep, 0.10f);
                        gcl.fx.SpawnBurst(isCrit ? "fx_crit_burst" : "fx_hit_spark", ep, 0.55f, 1.15f, 0.25f, true);
                    }
                    ge.PlayGhostHitVisual(isCrit);
                    if (pierceRemaining <= 0) { lifetime = 0f; break; }
                }
            }

            // 拖尾特效（挂在箭尾，跟随箭矢，低频生成避免刷屏）
            var g = Game.Instance;
            if (g != null && g.fx != null)
            {
                trailTimer -= Time.deltaTime;
                if (trailTimer <= 0f)
                {
                    trailTimer = 0.055f;
                    g.fx.SpawnGhost("fx_arrow_trail", p, velocity, 0.16f, false, 0.45f);
                }
            }

            if (lifetime <= 0f)
            {
                Game.Instance.poolArrows.Release(this);
            }
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            var enemy = other.GetComponent<Enemy>();
            if (enemy == null || enemy.ghost || hitSet.Contains(enemy.GetInstanceID())) return;   // 客机镜像怪不参与本地命中
            hitSet.Add(enemy.GetInstanceID());
            if (enemy == homingTarget) homingTarget = null;   // 命中后若还有穿透次数，剩余飞行不再绕圈追同一目标

            Vector2 hitPos = transform.position;
            enemy.TakeHit(damage, isCrit, ownerId, lifeSteal, out bool died);
            // 主机命中后立刻通知客机播命中特效（客机没有本地碰撞判定）
            var gg = Game.Instance;
            if (gg != null && gg.mode == GameMode.Host && gg.net != null && gg.net.connected && gg.net.partnerJoined)
                gg.net.SendHitFx((Vector2)enemy.transform.position, isCrit);
            enemy.ApplyKnockback(velocity, 60f);  // 击退（按敌人抗性缩放）

            var g = Game.Instance;
            if (g != null && g.fx != null)
            {
                // 爆裂箭：命中后小范围爆开（用效果标记判断，不用外观 key）
                if (explosive)
                {
                    // 爆炸特效（放大到 0.9→2.2 倍、0.45 秒）：主爆炸 + 橙色烟火 + 碎粒 + 轻微震屏 + 爆炸声
                    g.fx.SpawnBurst("fx_explosion", hitPos, 0.9f, 2.2f, 0.45f, true);
                    g.fx.SpawnBurst("fx_flame_puff", hitPos, 0.8f, 1.7f, 0.35f, true);
                    g.SpawnParticles(hitPos, new Color(1f, 0.78f, 0.3f), 10);
                    g.Shake(5f);
                    if (g.sfx != null && g.sfx.explode != null) g.sfx.Play(g.sfx.explode);
                    // 范围伤害（小范围）；暗影侵蚀诅咒：爆裂翻倍（伤害 ×2、范围 ×2）
                    float exMul = 0.5f, exRad = 60f;
                    var ownerP = g.players != null ? g.players.Find(pp => pp != null && pp.playerId == ownerId) : null;
                    if (ownerP != null && ownerP.stats != null && ownerP.stats.HasCurse("curse_shadow")) { exMul *= 2f; exRad *= 2f; }
                    g.AreaDamage(hitPos, exRad, damage * exMul, ownerId);
                }
                // 普通命中/暴击
                if (isCrit) g.fx.SpawnBurst("fx_crit_burst", hitPos, 0.6f, 1.2f, 0.35f, true);
                else g.fx.SpawnBurst("fx_hit_spark", hitPos, 0.6f, 1.2f, 0.25f, true);
                // 吸血 → 血溅
                if (lifeSteal > 0f) g.fx.SpawnBurst("fx_blood_splash", hitPos, 1f, 1.15f, 0.30f, false);
                // 时光减缓 → 冰雾 + 减速被命中敌人
                if (slowHit)
                {
                    g.fx.SpawnMist("fx_frost_mist", (Vector2)enemy.transform.position, 0.50f, true);
                    enemy.ApplySlow(0.85f, 2f);
                }
                // 箭之回响：命中时有概率追加一支追踪箭（每层 25%），不再连锁触发回响
                if (echoLevel > 0)
                {
                    g.fx.SpawnGhost("fx_echo_ghost", hitPos - (Vector2)velocity.normalized * 18f, velocity.normalized, 0.30f, false, 0.55f);
                    if (Random.value < 0.25f * echoLevel) SpawnEchoArrow(g, hitPos, enemy);
                }
            }

            if (pierceRemaining > 0)
            {
                pierceRemaining--;
                // 穿透残影（穿过敌人身后）
                if (g != null && g.fx != null)
                    g.fx.SpawnGhost("fx_pierce_ghost", hitPos + (Vector2)velocity.normalized * 20f, velocity.normalized, 0.30f);
            }
            else
            {
                Game.Instance.poolArrows.Release(this);
            }
        }

        // 箭之回响：找最近的其它敌人，追加一支 60% 伤害的追踪箭（echoLevel=0，不连锁触发回响）
        void SpawnEchoArrow(Game g, Vector2 from, Enemy exclude)
        {
            Enemy best = null;
            float bd = float.MaxValue;
            foreach (var e in g.activeEnemies)
            {
                if (e == null || e == exclude || !e.gameObject.activeSelf || e.hp <= 0f) continue;
                float d = ((Vector2)e.transform.position - from).sqrMagnitude;
                if (d < bd) { bd = d; best = e; }
            }
            if (best == null) return;
            Vector2 dir = ((Vector2)best.transform.position - from).normalized;
            g.SpawnArrow(from, dir, damage * 0.6f, 0, false, lifeSteal, ownerId, 420f, arrowKey, false, slowHit, 0, 1f, best);
        }
    }
}
