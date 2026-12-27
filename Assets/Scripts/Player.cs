// 玩家角色：WASD / 方向键 四向移动，自动锁定最近的敌人朝它射箭（360° 全方向）、受击、拾取、倒地救助。
using UnityEngine;

namespace Scavenger
{
    public class Player : MonoBehaviour
    {
        public int playerId;
        public string displayName = "岚";
        public PlayerStats stats;
        public BoneRig rig;
        public bool isLocal;
        public bool isAiTeammate; // 双人模式下非本机的队友（由网络驱动）

        Rigidbody2D rb;
        float fireTimer;
        float respawnInvuln;

        // 精英小 Boss 施加的状态：减速 / 灼烧 / 击退
        Vector2 knockVel;
        float slowTimer, slowMult = 1f;
        float burnTimer, burnDps;

        // 联机：本地输入的移动目标（供网络发送）
        public Vector2 inputMove;

        // 救助
        public Player rescuer;

        // ===== 主动技能（Shift 触发，每个角色一套动作模块）=====
        public float skillCd;             // 剩余冷却
        public float skillCdMax = 5f;     // 冷却上限（HUD 显示用）
        float dashTimer;                  // 冲刺剩余时间
        Vector2 dashDir;
        float dashFaceLock;               // 冲刺/瞬步后短时间锁定朝向为冲刺方向（避免烈焰冲刺中松开右键立刻被背后的怪拉反朝向）
        float dashSpeed;
        float skillInvuln;                // 技能无敌时间
        float barrierTimer;               // 砚 · 磐石壁垒：减伤剩余
        float trailSpawnTimer;            // 梅 · 烈焰冲刺：沿路留火的撒点计时
        float facedX = 1f;                // 最近一次瞄准的朝向（没有方向输入时技能沿这个方向放）
        public bool SkillReady { get { return skillCd <= 0f; } }
        float statusFxTimer;             // 身上的祝福/诅咒持续粒子计时
        bool downedVisualApplied;
        float downedFxTimer;

        void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.freezeRotation = true;
            rb.bodyType = RigidbodyType2D.Kinematic;   // 纯运动学，位移即时无物理延迟
            var col = GetComponent<Collider2D>();
            col.isTrigger = false;
        }

        public void Init(int id, string name, bool local, CharacterDef characterDef)
        {
            playerId = id;
            displayName = name;
            isLocal = local;
            stats = new PlayerStats(id, name, characterDef);
            skillCd = 0f; dashTimer = 0f; dashFaceLock = 0f; skillInvuln = 0f; barrierTimer = 0f; trailSpawnTimer = 0f;
            if (characterDef != null) skillCdMax = characterDef.skillCooldown;
            rig = CharacterFactory.BuildArcher(name, characterDef, out var root);
            rig.transform.SetParent(transform, false);
            rig.transform.localPosition = Vector3.zero;

            // 玩家碰撞体
            var col = GetComponent<Collider2D>();
            if (col is CapsuleCollider2D cap) cap.size = new Vector2(36, 56);
            else if (col is BoxCollider2D box) box.size = new Vector2(36, 56);
        }

        void Update()
        {
            if (!Game.Instance || !Game.Instance.running) return;
            if (!stats.Alive) { HandleDowned(); return; }
            if (downedVisualApplied) RestoreDownedVisual();

            stats.TickCurses(Time.deltaTime);
            stats.TickConsumables(Time.deltaTime);
            // 精英小 Boss 的状态：减速计时 / 灼烧持续掉血
            if (slowTimer > 0f) { slowTimer -= Time.deltaTime; if (slowTimer <= 0f) slowMult = 1f; }
            if (burnTimer > 0f)
            {
                burnTimer -= Time.deltaTime;
                stats.TakeDamage(burnDps * Time.deltaTime, out bool burnDied);
                if (burnDied) { OnDeath(); return; }
            }
            // 血怒诅咒持续掉血
            float dot = stats.CurseDotPerSecond();
            if (dot > 0f)
            {
                stats.hp = Mathf.Max(0.1f, stats.hp - dot * Time.deltaTime);
                if (stats.hp <= 0.1f && stats.shield <= 0f) { stats.hp = 0f; }
            }
            // 再生祝福：持续回血
            float regen = stats.GetLevel("regen") * 1f; // 再生：每层每秒 1 HP（上限3层）
            if (regen > 0f && stats.hp > 0f) stats.Heal(regen * Time.deltaTime);
            UpdateStatusAuraFx();

            if (respawnInvuln > 0f) respawnInvuln -= Time.deltaTime;
            if (dashFaceLock > 0f) dashFaceLock -= Time.deltaTime;
            if (skillCd > 0f) skillCd -= Time.deltaTime;
            if (skillInvuln > 0f) skillInvuln -= Time.deltaTime;
            if (barrierTimer > 0f) barrierTimer -= Time.deltaTime;

            if (isLocal)
            {
                ReadInput();
                // 主动技能：Shift（左右 Shift 都行）
                if ((Input.GetKeyDown(KeyCode.LeftShift) || Input.GetKeyDown(KeyCode.RightShift)) && skillCd <= 0f)
                    TryUseSkill();
                // 射击（攻速含血怒诅咒加成）——仅当最近敌人在开火触发距离内才开火
                float interval = stats.FireInterval / stats.CurseAtkSpeedMult();
                fireTimer -= Time.deltaTime;
                if (fireTimer <= 0f)
                {
                    var target = FindFireTarget();
                    if (target != null)
                    {
                        Fire(target);
                        fireTimer = interval;
                    }
                    else
                    {
                        fireTimer = Mathf.Max(0.05f, fireTimer); // 无目标时短暂冷却，避免一进范围立即连发
                    }
                }
            }

            // 移动
            float speed = stats.MoveSpeed * stats.EffectiveMoveSpeedMult();
            if (slowTimer > 0f) speed *= slowMult;   // 吐丝 / 孢子云减速
            Vector2 vel = inputMove * speed;
            bool dashing = false;
            if (dashTimer > 0f)
            {
                // 主动技能冲刺：速度由技能给定，方向固定为释放瞬间的方向
                dashing = true;
                dashTimer -= Time.deltaTime;
                vel = dashDir * dashSpeed;
                // 梅 · 烈焰冲刺：沿路留下火焰地带
                if (stats.character != null && stats.character.id == CharacterId.Mei)
                {
                    trailSpawnTimer -= Time.deltaTime;
                    if (trailSpawnTimer <= 0f) { trailSpawnTimer = 0.055f; SpawnFireZone(transform.position); }
                }
            }
            // 狂暴疾行：不受控抖动
            if (stats.HasWobble())
            {
                vel.x += Mathf.Sin(Time.time * 30f) * 60f;
            }
            // 直接位移（零延迟；本游戏无需物理碰撞推动，敌人接触用碰撞器事件即可）
            Vector2 nextPos = (Vector2)transform.position + vel * Time.deltaTime;
            if (dashing) nextPos = ClampToArena(nextPos);   // 冲刺也不冲出可活动范围
            transform.position = nextPos;
            // 被音波 / 重斩 / 撞击击退
            if (knockVel.sqrMagnitude > 1f)
            {
                transform.position += (Vector3)(knockVel * Time.deltaTime);
                knockVel = Vector2.Lerp(knockVel, Vector2.zero, Time.deltaTime * 8f);
            }

            // 骨骼动画驱动
            bool moving = inputMove.sqrMagnitude > 0.01f || dashTimer > 0f;
            var poseTarget = FindFireTarget();
            // 转向：冲刺/瞬步中及刚结束的短时间内，严格朝向冲刺方向（否则松开方向键后会被背后的敌人拉成反向，烈焰冲刺看起来“往右冲却朝左”）；其余按住方向键朝移动方向，站定不动时才瞄准目标
            float aimX;
            if (dashTimer > 0f || dashFaceLock > 0f)
                aimX = Mathf.Abs(dashDir.x) > 0.01f ? dashDir.x : facedX;
            else
                aimX = Mathf.Abs(inputMove.x) > 0.01f ? inputMove.x
                       : (poseTarget != null ? ((Vector2)poseTarget.transform.position - (Vector2)transform.position).x : inputMove.x);
            if (Mathf.Abs(aimX) > 0.01f) facedX = Mathf.Sign(aimX);
            // 只有射程内有目标、且快要射出时才抬弓拉弦（无目标时保持收弓待机姿态）
            bool drawingNow = poseTarget != null && fireTimer < stats.FireInterval * 0.35f;
            rig.SetPose(inputMove, moving, drawingNow, aimX);
            rig.ShowWings = stats.HasWings;
            rig.WingFlying = stats.HasWings && (Mathf.Abs(inputMove.y) > 0.01f || transform.position.y > -(Camera.main != null ? Camera.main.orthographicSize : 480f) + 190f);
        }

        void ReadInput()
        {
            float h = 0f, v = 0f;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) h -= 1f;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) h += 1f;
            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) v -= 1f;
            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) v += 1f;
            Vector2 mv = new Vector2(h, v);
            if (mv.sqrMagnitude > 1f) mv.Normalize();   // 斜着走不加速
            inputMove = mv;

            // 边界钳制（按相机实际视野，横屏后左右变宽，上下仍按视野高度）
            var p = transform.position;
            float camH = Camera.main != null ? Camera.main.orthographicSize : GameConfig.LogicH * 0.5f;
            float camW = Camera.main != null ? camH * Camera.main.aspect : GameConfig.LogicW * 0.5f;
            float halfW = camW - 30f;
            float halfH = camH - 40f;
            // 底部限制：脚底不进入底部状态带/快捷栏区（快捷栏顶距底 102 + 12 空隙 = 114）
            float bottomSafe = -(camH - 114f);
            p.x = Mathf.Clamp(p.x, -halfW, halfW);
            if (stats.HasWings)
                p.y = Mathf.Clamp(p.y, Mathf.Max(-halfH, bottomSafe), halfH);   // 黄昏之翼：全屏自由飞行（W 升空 / S 下降）
            else
                p.y = Mathf.Clamp(p.y, bottomSafe, bottomSafe + 55f);            // 没有翅膀：只能贴着地面一带活动，不能升空
            transform.position = p;
        }

        // 找射程内最近的敌人（360° 任意方向，不再只打上方）
        Enemy FindFireTarget()
        {
            float best = float.MaxValue;
            Enemy found = null;
            foreach (var e in Game.Instance.activeEnemies)
            {
                if (e == null || !e.gameObject.activeSelf || e.hp <= 0f) continue;
                Vector2 d = (Vector2)e.transform.position - (Vector2)transform.position;
                float dist = d.magnitude;
                if (dist < best) { best = dist; found = e; }
            }
            return (found != null && best <= stats.fireRange) ? found : null;
        }

        // 身上携带的祝福/诅咒：持续小粒子（有诅咒→紫黑烟；只有祝福→金色星屑），让状态看得见
        void UpdateStatusAuraFx()
        {
            var g = Game.Instance;
            if (g == null || g.fx == null || stats == null) return;
            bool cursed = stats.curses != null && stats.curses.Count > 0;
            bool blessed = stats.OwnedBlessingKinds() > 0;
            bool mei = stats.character != null && stats.character.id == CharacterId.Mei;
            if (!cursed && !blessed && !mei) { statusFxTimer = 0f; return; }
            statusFxTimer -= Time.deltaTime;
            if (statusFxTimer > 0f) return;
            statusFxTimer = cursed ? 0.62f : (blessed ? 0.95f : 0.24f);
            Vector2 pos = (Vector2)transform.position + new Vector2(UnityEngine.Random.Range(-18f, 18f), UnityEngine.Random.Range(-8f, 16f));
            if (cursed) g.fx.SpawnBurst("fx_shadow_wisp", pos, 0.22f, 0.62f, 0.8f, false);
            else if (mei && !blessed) g.fx.SpawnBurst("fx_flame_puff", pos + new Vector2(0f, 6f), 0.14f, 0.42f, 0.3f, true);   // 梅：身边常燃小火苗/火星
            else g.fx.SpawnBurst("fx_bless_spark", pos + new Vector2(0f, 8f), 0.16f, 0.5f, 0.7f, true);
        }

        void Fire(Enemy target)
        {
            int multi = stats.multishot + stats.CurseBonusMultishot();
            float atkMult = stats.atkMult * stats.CurseAtkMult();
            float critChance = stats.critChance + stats.CurseBonusCrit();
            int pierce = stats.pierce + stats.CurseBonusPierce();
            string arrowKey = ArrowSpriteKey();
            // 祝福效果标记（与外观解耦：同时持有多个稀有祝福时，每个效果都必须生效）
            bool explosive = stats.GetLevel("explosive") > 0;
            bool slowHit = stats.GetLevel("slow_time") > 0;
            int echoLv = stats.GetLevel("arrow_echo");                          // 箭之回响：概率追击
            float sizeMult = 1f + 0.15f * stats.GetLevel("big_arrow");          // 箭矢扩大：体积 +15%/层
            // ===== 多重箭：不再 ±18° 扇形散开（会从猎物两侧漏过）=====
            // 1) 按距离选多个目标（不够则循环锁定同一只）2) 每支箭出生即对准自己的目标 3) 飞行中持续朝目标转向修正
            System.Collections.Generic.List<Enemy> multiTargets = null;
            if (multi > 1)
            {
                multiTargets = new System.Collections.Generic.List<Enemy>();
                foreach (var e in Game.Instance.activeEnemies)
                {
                    if (e == null || !e.gameObject.activeSelf || e.hp <= 0f || e.ghost) continue;
                    Vector2 dd = (Vector2)e.transform.position - (Vector2)transform.position;
                    if (dd.sqrMagnitude <= stats.fireRange * stats.fireRange) multiTargets.Add(e);
                }
                multiTargets.Sort((x, y) =>
                {
                    float dx = ((Vector2)x.transform.position - (Vector2)transform.position).sqrMagnitude;
                    float dy = ((Vector2)y.transform.position - (Vector2)transform.position).sqrMagnitude;
                    return dx.CompareTo(dy);
                });
            }
            for (int i = 0; i < multi; i++)
            {
                Enemy arrowTarget = target;
                if (multiTargets != null && multiTargets.Count > 0) arrowTarget = multiTargets[i % multiTargets.Count];
                Vector2 aimPoint = arrowTarget != null ? (Vector2)arrowTarget.transform.position : (Vector2)target.transform.position;
                Vector2 toTarget = aimPoint - (Vector2)transform.position;
                float aimAngle = Mathf.Atan2(toTarget.y, toTarget.x) * Mathf.Rad2Deg - 90f;   // 精灵朝上（+Y）为 0°
                Vector2 dir = Quaternion.Euler(0, 0, aimAngle) * Vector2.up;
                Vector3 spawnPos = transform.position + (Vector3)(dir * 32f);
                bool crit = Random.value < critChance;
                float dmg = stats.Damage * atkMult * (crit ? stats.critMult : 1f);
                float steal = stats.NoLifeSteal() ? 0f : stats.lifeSteal; // 血怒禁吸血
                if (Game.Instance.mode == GameMode.Client)
                {
                    // 联机客机：命中判定归主机，本地只发「开火请求」；主机回显箭矢后再做表现
                    if (Game.Instance.net != null && Game.Instance.net.connected)
                        Game.Instance.net.SendArrow(spawnPos, dir, dmg, pierce, crit, playerId);
                    // 客机本地立即生成“只做表现”的箭（ghost 怪不参与本地命中，不会重复结算）；
                    // 这样即使主机回显延迟/丢包，客机也一定看得到自己的箭矢、拖尾与不同祝福箭外观。
                    Game.Instance.SpawnArrow(spawnPos, dir, dmg, pierce, crit, steal, playerId, stats.arrowRange, arrowKey,
                        explosive, slowHit, echoLv, sizeMult, null);
                }
                else
                {
                    // 多重箭 / 回响：把锁定的敌人传给箭矢做弹道追踪（主机权威命中）；单发箭也传目标只作轻微追踪
                    Game.Instance.SpawnArrow(spawnPos, dir, dmg, pierce, crit, steal, playerId, stats.arrowRange, arrowKey,
                        explosive, slowHit, echoLv, sizeMult, arrowTarget);
                    if (Game.Instance.net != null && Game.Instance.net.connected && Game.Instance.net.partnerJoined)
                        Game.Instance.net.SendArrow(spawnPos, dir, dmg, pierce, crit, playerId);
                }
            }
            rig.TriggerShoot();
            Game.Instance.sfx.Play(Game.Instance.sfx.shoot);
        }

        // 输出祝福 → 改型箭外观表（静态表，避免每次射击都 new Dictionary 产生 GC 抖动）
        static readonly System.Collections.Generic.Dictionary<string, (string key, bool rare)> ArrowBuffKeyMap =
            new System.Collections.Generic.Dictionary<string, (string key, bool rare)>
            {
                {"sharp_arrow", ("buff_ruijian", false)},
                {"quick_draw", ("buff_jifeng", false)},
                {"big_arrow", ("buff_kuoda", false)},
                {"pierce", ("buff_pojia", false)},
                {"multishot", ("buff_duochong", true)},
                {"crit", ("buff_zhiming", true)},
                {"life_arrow", ("buff_yinxue", false)},
                {"explosive", ("buff_baolie", true)},
                {"arrow_echo", ("buff_huisheng", true)},
                {"slow_time", ("buff_shiguang", true)},
            };
        static readonly string[] ArrowCharKeys = { "char_lan", "char_mei", "char_yan", "char_ying" };

        // 计算箭矢外观 key：角色基础箭 + 最高稀有度输出祝福改型镞头
        // （诅咒为限时状态：破坏护甲/暗影侵蚀命中期间也改写箭矢外观，诅咒结束后自动回退到祝福/基础箭）
        string ArrowSpriteKey()
        {
            string charKey = stats.character != null ? ArrowCharKeys[(int)stats.character.id] : "char_lan";
            // 诅咒优先：暗影侵蚀 → 紫黑残影箭；破碎护甲 → 锯齿箭；血怒 → 血箭
            string curseKey = null;
            if (stats.curses != null)
            {
                foreach (var c in stats.curses)
                {
                    if (c.def == null) continue;
                    if (c.def.id == "curse_shadow") { curseKey = "buff_huisheng"; break; }
                    if (c.def.id == "curse_break") { curseKey = "buff_pojia"; break; }
                    if (c.def.id == "curse_blood") { curseKey = "buff_yinxue"; break; }
                }
            }
            if (curseKey != null) return curseKey;

            // 输出祝福 → 改型箭（稀有覆盖普通）
            string buffKey = null;
            bool rare = false;
            foreach (var kv in stats.blessings)
            {
                if (kv.Value <= 0) continue;
                if (ArrowBuffKeyMap.TryGetValue(kv.Key, out var v))
                {
                    // 稀有覆盖普通；同稀有保留先获者
                    if (buffKey == null || (v.rare && !rare)) { buffKey = v.key; rare = v.rare; }
                }
            }
            return buffKey ?? charKey;
        }

        // ================= 主动技能（Shift）=================
        void TryUseSkill()
        {
            if (stats == null || stats.character == null) return;
            var c = stats.character;
            Vector2 dir = inputMove.sqrMagnitude > 0.01f ? inputMove.normalized : new Vector2(facedX, 0f);
            switch (c.id)
            {
                case CharacterId.Lan:      // 疾风步：朝方向瞬步冲刺 + 短无敌
                    dashDir = dir; dashSpeed = Mathf.Max(760f, stats.MoveSpeed * 3.2f); dashTimer = 0.22f; skillInvuln = 0.30f; dashFaceLock = 0.38f;
                    break;
                case CharacterId.Mei:      // 烈焰冲刺：冲刺 + 沿路火焰地带
                    dashDir = dir; dashSpeed = Mathf.Max(700f, stats.MoveSpeed * 2.8f); dashTimer = 0.24f; skillInvuln = 0.22f; trailSpawnTimer = 0f; dashFaceLock = 0.42f;
                    break;
                case CharacterId.Yan:      // 磐石壁垒：1.2 秒减伤 60% + 震退周围敌人
                    barrierTimer = 1.2f; skillInvuln = 0.25f;
                    BreakNova();
                    break;
                case CharacterId.Ying:     // 影遁：朝方向瞬移 170 + 短无敌
                    transform.position = ClampToArena((Vector2)transform.position + dir * 170f);
                    skillInvuln = 0.32f;
                    break;
            }
            skillCd = skillCdMax = c.skillCooldown;
            if (rig != null) rig.TriggerSkill((int)c.id, dir);
            // 联机客机：把技能事件报给主机（主机侧据此结算火区/震退，岚/影位移靠位置同步）
            if (Game.Instance != null && Game.Instance.mode == GameMode.Client && Game.Instance.net != null && Game.Instance.net.connected)
                Game.Instance.net.SendSkill((int)c.id, dir);
            if (Game.Instance != null)
            {
                // 每个角色技能释放瞬间的专属像素特效
                if (Game.Instance.fx != null)
                {
                    Vector2 fp = transform.position;
                    switch (c.id)
                    {
                        case CharacterId.Lan:  Game.Instance.fx.SpawnBurst("fx_roll_wind", fp, 0.9f, 1.9f, 0.38f, true); break;   // 岚：翻滚疾风旋弧
                        case CharacterId.Mei:  Game.Instance.fx.SpawnBurst("fx_flame_puff", fp, 1.3f, 2.4f, 0.42f, true); break;  // 梅：烈焰回旋爆燃
                        case CharacterId.Yan:  Game.Instance.fx.SpawnBurst("fx_shockwave", fp, 0.8f, 3.0f, 0.45f, true); break;  // 砚：震地金橙冲击环
                        case CharacterId.Ying: Game.Instance.fx.SpawnBurst("fx_shadow_wisp", fp, 0.9f, 2.0f, 0.42f, true); break; // 影：紫黑暗影烟
                    }
                }
                if (Game.Instance.sfx != null) Game.Instance.sfx.Play(Game.Instance.sfx.gate);
                Game.Instance.Notify(displayName + " · " + c.skillName);
            }
        }

        // 砚 · 磐石壁垒：把 150 范围内的敌人往外震开
        void BreakNova()
        {
            var g = Game.Instance;
            if (g == null) return;
            Vector2 my = transform.position;
            for (int i = g.activeEnemies.Count - 1; i >= 0; i--)
            {
                var e = g.activeEnemies[i];
                if (e == null || !e.gameObject.activeSelf) continue;
                Vector2 d = (Vector2)e.transform.position - my;
                if (d.magnitude <= 150f)
                    e.ApplyKnockback(d.sqrMagnitude > 0.0001f ? d.normalized : Vector2.right, 520f);
            }
            if (g.fx != null) g.fx.SpawnBurst("fx_crit_burst", my, 0.9f, 2.0f, 0.4f, true);
            g.Shake(4f);
        }

        // 梅 · 烈焰冲刺：在脚下留一块火焰地带
        public void SpawnFireZone(Vector2 pos)
        {
            var go = new GameObject("MeltFire");
            go.transform.position = pos;
            var sr = go.AddComponent<SpriteRenderer>();
            // 像素风燃烧地面火环贴图（fx_fire_zone）代替原来的纯圆片；找不到素材时再回退圆片
            var fsp = (Game.Instance != null && Game.Instance.fx != null) ? Game.Instance.fx.SpriteByKey("fx_fire_zone") : null;
            if (fsp != null) { sr.sprite = fsp; sr.transform.localScale = new Vector3(1.75f, 1.55f, 1f); }
            else sr.sprite = Gfx.Circle(50, new Color(1f, 0.55f, 0.18f, 0.30f), new Color(1f, 0.80f, 0.35f, 0.55f), 3);
            sr.sortingOrder = 2;
            var z = go.AddComponent<SkillFireZone>();
            z.Init(playerId);
            if (Game.Instance != null && Game.Instance.fx != null)
                Game.Instance.fx.SpawnBurst("fx_flame_puff", pos, 0.9f, 1.5f, 0.40f, true);
        }

        // 把坐标钳到可活动范围内（和 ReadInput 的边界一致）
        Vector2 ClampToArena(Vector2 p)
        {
            float camH = Camera.main != null ? Camera.main.orthographicSize : GameConfig.LogicH * 0.5f;
            float camW = Camera.main != null ? camH * Camera.main.aspect : GameConfig.LogicW * 0.5f;
            float halfW = camW - 30f;
            float halfH = camH - 40f;
            float bottomSafe = -(camH - 114f);
            p.x = Mathf.Clamp(p.x, -halfW, halfW);
            p.y = Mathf.Clamp(p.y, Mathf.Max(-halfH, bottomSafe), halfH);
            return p;
        }

        // 倒地表现：整体侧倒 + 压低 + 压扁，配血花/冲击环/暗影烟；被救起（stats.Alive 恢复）后自动还原
        void HandleDowned()
        {
            rb.velocity = Vector2.zero;
            float dir = facedX >= 0f ? -1f : 1f;
            if (!downedVisualApplied)
            {
                downedVisualApplied = true;
                downedFxTimer = 0f;
                if (rig != null)
                {
                    rig.transform.localRotation = Quaternion.Euler(0f, 0f, dir * 78f);
                    rig.transform.localPosition = new Vector3(0f, -26f, 0f);
                    rig.transform.localScale = new Vector3(1.04f, 0.84f, 1f);
                }
                var g = Game.Instance;
                if (g != null && g.fx != null)
                {
                    Vector3 c = transform.position;
                    g.fx.SpawnBurst("fx_blood_splash", c + new Vector3(0f, -10f, 0f), 0.5f, 1.3f, 0.45f, false);
                    g.fx.SpawnBurst("fx_shockwave", c, 0.35f, 1.2f, 0.4f, true);
                    g.fx.SpawnHitFlash("fx_monster_hit", c, 0.12f);
                    g.SpawnParticles(c, new Color(0.78f, 0.22f, 0.2f, 1f), 10);
                }
            }
            if (rig != null)
                rig.transform.localRotation = Quaternion.Euler(0f, 0f, dir * (78f + Mathf.Sin(Time.unscaledTime * 2.1f) * 2.2f));
            downedFxTimer -= Time.unscaledDeltaTime;
            if (downedFxTimer <= 0f)
            {
                downedFxTimer = 1.05f;
                var g = Game.Instance;
                if (g != null && g.fx != null)
                    g.fx.SpawnBurst("fx_shadow_wisp", (Vector2)transform.position + new Vector2(0f, -22f), 0.3f, 0.72f, 0.9f, false);
            }
        }

        void RestoreDownedVisual()
        {
            downedVisualApplied = false;
            if (rig != null)
            {
                rig.transform.localRotation = Quaternion.identity;
                rig.transform.localPosition = Vector3.zero;
                rig.transform.localScale = Vector3.one;
            }
            var g = Game.Instance;
            if (g != null && g.fx != null)
                g.fx.SpawnBurst("fx_bless_spark", (Vector2)transform.position + new Vector2(0f, 8f), 0.35f, 1.25f, 0.6f, true);
        }

        // ===== 精英小 Boss 的状态效果 =====
        public void ApplySlow(float mult, float duration)
        {
            slowMult = Mathf.Min(slowMult, mult);
            slowTimer = Mathf.Max(slowTimer, duration);
        }

        public void ApplyBurn(float dps, float duration)
        {
            burnDps = Mathf.Max(burnDps, dps);
            burnTimer = Mathf.Max(burnTimer, duration);
        }

        public void ApplyKnockback(Vector2 dir, float force)
        {
            if (dir.sqrMagnitude < 0.0001f) return;
            knockVel = dir.normalized * force;
        }

        public void OnHit(float rawDamage, int attackerId, out bool died)
        {
            died = false;
            if (respawnInvuln > 0f) return;
            if (skillInvuln > 0f) return;   // 技能无敌（疾风步 / 烈焰冲刺 / 磐石壁垒 / 影遁）
            // 影：闪避
            if (stats.TryDodge())
            {
                Game.Instance.sfx.Play(Game.Instance.sfx.hurt);
                return;
            }
            if (barrierTimer > 0f) rawDamage *= 0.4f;   // 砚 · 磐石壁垒：减伤 60%
            stats.TakeDamage(rawDamage, out died);
            rig.TriggerHit();
            Game.Instance.sfx.Play(Game.Instance.sfx.hurt);
            if (died) OnDeath();
        }

        void OnDeath()
        {
            // 复活（被动）：持有复活时自动触发，回复 60% 生命，消耗复活
            if (stats != null && stats.hasRevive)
            {
                stats.hasRevive = false;
                stats.hp = stats.maxHp * 0.6f;
                stats.shield = 0f;
                respawnInvuln = 1.5f;
                slowTimer = 0f; slowMult = 1f; burnTimer = 0f; knockVel = Vector2.zero;
                Game.Instance.Notify("「" + displayName + "」复活触发：回复 60% HP");
                return;
            }
            // 双人模式：进入倒地救助；单人模式：直接结算
            Game.Instance.OnPlayerDowned(this);
        }

        // 使用生命药水（点击快捷槽 / 按数字键 1）：回复 50% HP，进 10 秒冷却
        public bool UsePotion()
        {
            if (stats == null || !stats.Alive) return false;
            if (stats.potionCount <= 0) { if (Game.Instance != null) Game.Instance.Notify("没有生命药水"); return false; }
            if (stats.potionCooldown > 0f) return false;
            stats.potionCount--;
            stats.potionCooldown = PlayerStats.PotionCooldownTime;
            stats.Heal(stats.maxHp * 0.5f);
            if (Game.Instance != null) Game.Instance.Notify("生命药水：回复 50% HP");
            return true;
        }

        // 队友救助
        public void Rescue()
        {
            stats.hp = stats.maxHp * 0.5f;
            stats.shield = 0f;
            respawnInvuln = 1.5f;
            Game.Instance.OnPlayerRescued(this);
        }

        void OnTriggerStay2D(Collider2D other)
        {
            var drop = other.GetComponent<Drop>();
            if (drop != null && stats.Alive) drop.TryPickup(this);
        }
    }

    // 梅 · 烈焰冲刺留下的火焰地带：每 0.25 秒灼烧范围内的敌人，2 秒后消失
    public class SkillFireZone : MonoBehaviour
    {
        public int ownerId;
        public float life = 2.0f;
        public float radius = 62f;
        float tick;
        float fade;

        public void Init(int owner) { ownerId = owner; life = 2.0f; tick = 0f; fade = 0f; }

        void Update()
        {
            life -= Time.deltaTime;
            if (life <= 0f) { Destroy(gameObject); return; }
            fade -= Time.deltaTime;
            // 火焰底图：轻微脉动缩放 + 摇曳旋转，退场前 0.5 秒渐隐
            var sr = GetComponent<SpriteRenderer>();
            if (sr != null && sr.sprite != null)
            {
                float pulse = 1f + 0.07f * Mathf.Sin(Time.time * 11f + transform.position.x);
                float baseSx = sr.sprite.name != null && sr.sprite.texture != null && sr.sprite.texture.width == 64 ? 1.75f : 1f;
                sr.transform.localScale = new Vector3(baseSx * pulse, 1.55f * (2f - pulse), 1f);
                sr.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 6f + transform.position.x) * 4f);
                float a = Mathf.Clamp01(life / 0.5f);
                sr.color = new Color(1f, 1f - 0.15f * (1f - a), 1f - 0.25f * (1f - a), a);
            }
            tick -= Time.deltaTime;
            if (tick <= 0f)
            {
                tick = 0.22f;
                var g = Game.Instance;
                if (g == null) return;
                Vector2 c = transform.position;
                for (int i = g.activeEnemies.Count - 1; i >= 0; i--)
                {
                    var e = g.activeEnemies[i];
                    if (e == null || !e.gameObject.activeSelf || e.hp <= 0f) continue;
                    if (Vector2.Distance(e.transform.position, c) <= radius)
                        e.TakeHit(4f, false, ownerId, 0f, out _);   // 每跳 4 点，2 秒共约 32 点
                }
                if (g.fx != null)
                {
                    g.fx.SpawnBurst("fx_flame_puff", c, 0.7f, 1.2f, 0.35f, true);
                    Vector2 off = new Vector2(Mathf.Sin(Time.time * 13f) * 26f, Mathf.Abs(Mathf.Cos(Time.time * 9f)) * 10f + 4f);
                    g.fx.SpawnBurst("fx_flame_puff", c + off, 0.45f, 0.95f, 0.30f, true);
                    g.fx.SpawnBurst("fx_hit_spark", c + new Vector2(-off.x, off.y), 0.35f, 0.6f, 0.22f, true);
                }
            }
        }
    }
}
