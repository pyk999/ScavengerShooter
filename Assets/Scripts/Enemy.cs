// 敌人：五类（小怪/冲锋/重甲/远程/Boss），追击、远程攻击与难度曲线。
using UnityEngine;

namespace Scavenger
{
    public enum EnemyType { Grunt, Charger, Heavy, Shaman, Boss, MiniBoss }

    public class Enemy : MonoBehaviour
    {
        public EnemyType type;
        public float maxHp;
        public float hp;
        public float speed;
        public float damage;
        public float contactDamage;

        public int waveIndex;
        public bool isBoss;
        public bool isBigBoss;    // 关底大 Boss（每关第 20 波）；精英小 Boss 为 false
        public int miniKind = -1;  // 精英小 Boss 种类 0..14（其余敌人为 -1）
        public int expReward = 2;    // 击杀经验：来自怪物平衡表的 exp 列
        public int coinReward = 3;   // 金币掉落：来自怪物平衡表的 coin 列

        public float attackCooldown;
        public float knockbackResist;   // 击退抗性 0-1（0 易击退，1 不可击退）
        float attackTimer;
        float fireTimer;

        Rigidbody2D rb;
        public BoneRig rig;
        SpriteRenderer flashRenderer;
        float flashTimer;
        float hitShrinkTimer;   // 受击弹缩
        public bool pooled;

        // 联机（客机）镜像：位置由主机快照驱动，不跑 AI、不造成本地伤害
        public int netId;
        public bool ghost;
        public Vector2 ghostTarget;

        float slowMult = 1f;    // 减速倍率
        float slowTimer;        // 减速剩余时间

        // 当前骨架（rig）是按哪种敌人、哪一关的贴图建出来的（对象池复用时要对比，变了就重建）
        EnemyType rigType;
        int rigLevel = -1;
        int rigMini = -1;

        // Boss 统一调整：血量 ×3，下落（追击）速度 ×0.5
        public const float BossHpMult = 3f;
        public const float BossSpeedMult = 0.6f;
        // 全局怪物移动速度倍率（2026-12-25：玩家反馈怪物太慢，所有小怪/精英/Boss 追击统一 ×1.5）
        public const float MonsterSpeedBoost = 1.5f;
        // 本轮数值调整：小怪血量 ×1.5；Boss / 精英小 Boss 血量再 ×2
        public const float MinionHpMult = 1.5f;
        public const float EliteHpMult = 2f;
        float barrageTimer;      // Boss 弹幕冷却

        // ===== 精英小 Boss 技能状态 =====
        float miniSkillTimer;   // 主技能冷却
        float miniSkill2;       // 副技能冷却（嚎叫 / 召唤 / 格挡 等）
        float miniLunge;        // 扑咬 / 俯冲 / 撞击 剩余时间
        Vector2 miniLungeDir;
        float miniBuff;         // 嚎叫加速剩余
        float miniSting;        // 沙蝎第二段尾刺倒计时
        float miniBlock;        // 骷髅举盾格挡剩余
        float miniPhase;        // 幽灵灵体化剩余
        float miniAnim;         // 攻击动作计时（身体弹一下）
        bool miniHalfSummoned;  // 骷髅半血召唤是否已触发

        Transform target;
        Player targetPlayer;

        // 应用减速（时光减缓）
        public void ApplySlow(float mult, float duration)
        {
            slowMult = Mathf.Min(slowMult, mult);
            slowTimer = Mathf.Max(slowTimer, duration);
        }

        float SpeedMul => slowTimer > 0f ? slowMult : 1f;

        void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.freezeRotation = true;
            var col = GetComponent<Collider2D>();
            col.isTrigger = false;
        }

        public void Init(EnemyType t, int wave, float hpScale)
        {
            type = t;
            waveIndex = wave;
            isBoss = t == EnemyType.Boss || t == EnemyType.MiniBoss;
            isBigBoss = t == EnemyType.Boss;
            miniKind = -1;
            miniSkillTimer = 0f; miniSkill2 = 0f; miniLunge = 0f; miniBuff = 0f;
            miniSting = 0f; miniBlock = 0f; miniPhase = 0f; miniAnim = 0f; miniHalfSummoned = false;
            barrageTimer = 0f;
            attackTimer = 0f;
            fireTimer = Random.Range(0.5f, 1.2f);
            flashTimer = 0f;
            // 复用池对象时把上一只怪遗留的状态清掉（受击弹缩 / 减速 / 朝向翻转）
            hitShrinkTimer = 0f;
            slowTimer = 0f;
            slowMult = 1f;
            transform.localScale = Vector3.one;

            // 按关卡查表（level 1-5），小怪索引映射：Grunt=0, Charger=1, Heavy=2, Shaman=3(远程)
            int level = LevelThemes.LevelForWave(wave);
            int waveInLevel = ((wave - 1) % GameConfig.WavesPerLevel) + 1;

            if (t == EnemyType.Boss)
            {
                var b = MonsterBalance.GetBoss(level);
                expReward = Mathf.RoundToInt(b.exp);
                coinReward = Mathf.RoundToInt(b.coin);
                MonsterBalance.WaveGrowth(waveInLevel, out float hg, out float ag);
                maxHp = b.hp * hg * hpScale * BossHpMult * EliteHpMult;
                damage = b.atk * ag;
                speed = b.speed * BossSpeedMult;
                contactDamage = damage; // Boss 接触伤害 = ATK
                barrageTimer = 2.5f;
                attackCooldown = b.interval;
                knockbackResist = b.knockbackResist;
            }
            else if (t == EnemyType.MiniBoss)
            {
                // 本关内第 5 / 10 / 15 波 → 0 / 1 / 2；miniKind 要换算成全局 0..14，
                // 技能 switch / 贴图 / 数值表才对得上（之前只用本关内序号，导致每关第 1 只都按雾鬃巨狼出招）
                int perLevelIdx = ((waveInLevel - 1) / 5) % 3;
                miniKind = (level - 1) * 3 + perLevelIdx;
                var mb = MonsterBalance.GetMiniBoss(level, perLevelIdx);
                expReward = mb.exp;
                coinReward = mb.coin;
                MonsterBalance.WaveGrowth(waveInLevel, out float mhg, out float mag);
                maxHp = mb.hp * mhg * hpScale * BossHpMult * EliteHpMult;
                damage = mb.atk * mag;
                speed = mb.speed * BossSpeedMult;
                contactDamage = damage;
                attackCooldown = mb.interval;
                knockbackResist = mb.knockbackResist;
                miniSkillTimer = 1.2f + (miniKind % 3) * 0.3f;
                miniSkill2 = 3.5f;
                barrageTimer = 2.0f + (miniKind % 3) * 0.5f;
            }
            else
            {
                int idx = t == EnemyType.Grunt ? 0 : t == EnemyType.Charger ? 1 : t == EnemyType.Heavy ? 2 : 3;
                var m = MonsterBalance.GetMinion(level, idx);
                expReward = Mathf.RoundToInt(m.exp);
                coinReward = Mathf.RoundToInt(m.coin);
                MonsterBalance.WaveGrowth(waveInLevel, out float hg, out float ag);
                maxHp = m.hp * hg * hpScale * MinionHpMult;
                damage = m.atk * ag;
                speed = m.speed;
                contactDamage = damage; // 小怪接触伤害 = ATK（按表）
                attackCooldown = m.interval;
                knockbackResist = m.knockbackResist;
            }
            hp = maxHp;

            // 构建骨骼（先构建，以便读取贴图实际尺寸设置碰撞体）
            // 对象池会在不同类型的敌人之间复用同一个 Enemy 实例：若只判断 rig==null，
            // 被复用的 Boss 会继续用上一只小怪的骨架与贴图（例如第 5 波 Boss 显示成史莱姆）。
            // 所以「种类或关卡变了」就必须重建外形，重算碰撞体。
            if (rig == null || rigType != t || rigLevel != level || rigMini != miniKind)
            {
                if (rig != null) Destroy(rig.gameObject);
                rig = CharacterFactory.BuildEnemy(EnemyName(t), t, wave, out var root);
                rig.transform.SetParent(transform, false);
                root.localScale = Vector3.one * ScaleFor(t);
                rigType = t;
                rigLevel = level;
                rigMini = miniKind;
            }
            flashRenderer = rig.bodyRenderer;
            // 动作模块：按「关卡 + 类型」选程序动画风格（精英小 Boss 按 miniKind；大 Boss 15）
            if (t == EnemyType.Boss) rig.animStyle = 15;
            else if (t == EnemyType.MiniBoss) rig.animStyle = AnimStyleForMini(miniKind);
            else rig.animStyle = AnimStyleForMinion(level, t == EnemyType.Grunt ? 0 : t == EnemyType.Charger ? 1 : t == EnemyType.Heavy ? 2 : 3);

            // 受击范围：按贴图实际视觉尺寸（bounds × ScaleFor）设置，覆盖整个图标
            var col = GetComponent<Collider2D>();
            if (col is CapsuleCollider2D cap && rig.bodyRenderer != null && rig.bodyRenderer.sprite != null)
            {
                var bs = rig.bodyRenderer.sprite.bounds.size; // 贴图世界尺寸（PPU 已换算）
                float sf = ScaleFor(t);
                float w = bs.x * sf;
                float h = bs.y * sf;
                // 留一点余量，让边缘也能命中；但不要过大以免误伤相邻怪
                cap.size = new Vector2(w * 1.05f, h * 1.05f);
                // 碰撞体中心对齐贴图中心（body 在 y≈2，阴影在下方，实际视觉中心略上）
                cap.offset = new Vector2(0f, 2f * sf);
            }

            // 出生迷雾特效
            if (Game.Instance != null && Game.Instance.fx != null)
                Game.Instance.fx.SpawnMist("fx_spawn_mist", transform.position, 0.50f);
        }

        // ===== 动作模块风格编号（对应 BoneRig.animStyle）=====
        static int AnimStyleForMinion(int level, int idx)
        {
            switch (level)
            {
                case 1: return idx == 0 ? 1 : idx == 1 ? 2 : idx == 2 ? 3 : 4;      // 史莱姆 / 蝙蝠 / 幼狼 / 蘑菇怪
                case 2: return idx == 0 ? 5 : idx == 1 ? 6 : idx == 2 ? 7 : 8;      // 沙漠蜥蜴 / 沙蝎 / 秃鹰 / 木乃伊
                case 3: return idx == 0 ? 9 : idx == 1 ? 10 : idx == 2 ? 11 : 12;   // 骷髅兵 / 幽灵 / 诅咒骑士 / 火焰小鬼
                case 4: return idx == 0 ? 1 : idx == 1 ? 13 : idx == 2 ? 5 : 2;     // 洞穴史莱姆 / 岩蛛 / 水晶蜥蜴 / 眼蝠
                default: return idx == 0 ? 1 : idx == 1 ? 14 : idx == 2 ? 9 : 12;   // 熔岩史莱姆 / 火山甲壳虫 / 火焰骷髅 / 熔岩小鬼
            }
        }

        static int AnimStyleForMini(int kind)
        {
            switch (kind)
            {
                case 0: return 3;   // 雾鬃巨狼
                case 1: return 4;   // 蘑菇王
                case 2: return 2;   // 蝙蝠王
                case 3: return 6;   // 沙蝎王
                case 4: return 7;   // 秃鹰王
                case 5: return 8;   // 木乃伊壮汉
                case 6: return 9;   // 骷髅大将
                case 7: return 10;  // 幽灵霸主
                case 8: return 11;  // 诅咒骑士长
                case 9: return 13;  // 水晶岩蛛后
                case 10: return 13; // 岩蛛母
                case 11: return 1;  // 洞穴史莱姆王
                case 12: return 14; // 火山甲壳虫王
                case 13: return 12; // 熔岩炎将
                case 14: return 12; // 熔岩小鬼王
                default: return 15;
            }
        }

        public static string EnemyName(EnemyType t)
        {
            switch (t)
            {
                case EnemyType.Grunt: return "红皮小怪";
                case EnemyType.Charger: return "冲锋兵";
                case EnemyType.Heavy: return "重甲兵";
                case EnemyType.Shaman: return "萨满";
                case EnemyType.Boss: return "雾隐统领";
                case EnemyType.MiniBoss: return "精英小Boss";
            }
            return "敌人";
        }

        static Color ColorFor(EnemyType t)
        {
            switch (t)
            {
                case EnemyType.Grunt: return new Color(0.88f, 0.30f, 0.28f);
                case EnemyType.Charger: return new Color(0.95f, 0.62f, 0.20f);
                case EnemyType.Heavy: return new Color(0.42f, 0.52f, 0.66f);
                case EnemyType.Shaman: return new Color(0.60f, 0.34f, 0.80f);
                case EnemyType.Boss: return new Color(0.62f, 0.12f, 0.50f);
                case EnemyType.MiniBoss: return new Color(0.90f, 0.55f, 0.20f);
            }
            return Color.red;
        }

        static float ScaleFor(EnemyType t)
        {
            switch (t)
            {
                case EnemyType.Grunt: return 1.2f;
                case EnemyType.Charger: return 1.25f;
                case EnemyType.Heavy: return 1.5f;
                case EnemyType.Shaman: return 1.25f;
                case EnemyType.Boss: return 1.6f;  // AI 贴图已较大，缩小倍率
                case EnemyType.MiniBoss: return 1.25f;  // 精英小 Boss：介于小怪与关底大 Boss 之间
            }
            return 1f;
        }

        void Update()
        {
            if (!Game.Instance || !Game.Instance.running) return;

            if (ghost)
            {
                // 客机镜像怪：平滑跟随主机快照位置，只做行走表现
                Vector2 gp = ghostTarget;
                Vector2 gd = gp - (Vector2)transform.position;
                transform.position = Vector2.Lerp(transform.position, gp, Mathf.Clamp01(Time.deltaTime * 18f));
                if (rig != null) rig.SetPose(Vector2.zero, gd.sqrMagnitude > 0.01f, false, gd.x);
                return;
            }

            // 减速计时
            if (slowTimer > 0f)
            {
                slowTimer -= Time.deltaTime;
                if (slowTimer <= 0f) slowMult = 1f;
            }

            if (flashTimer > 0f)
            {
                flashTimer -= Time.deltaTime;
                flashRenderer.color = Color.Lerp(Color.white, Color.red, flashTimer / 0.12f);
            }
            else if (flashRenderer != null)
            {
                flashRenderer.color = Color.white;
            }

            // 受击弹缩动画：短暂缩小再弹回
            if (hitShrinkTimer > 0f)
            {
                hitShrinkTimer -= Time.deltaTime;
                float k = Mathf.Abs(Mathf.Sin(hitShrinkTimer * 20f)); // 快速弹缩
                if (rig != null)
                {
                    float s = 1f - k * 0.15f;
                    rig.transform.localScale = Vector3.one * (s * ScaleFor(type));
                }
            }
            else if (rig != null && Mathf.Abs(rig.transform.localScale.x - ScaleFor(type)) > 0.001f)
            {
                rig.transform.localScale = Vector3.one * ScaleFor(type);
            }

            // 选择目标：最近的存活玩家
            target = Game.Instance.FindNearestPlayer(transform.position, out targetPlayer);
            if (target == null) { rb.velocity = Vector2.zero; return; }

            Vector2 dir = (target.position - transform.position).normalized;
            float sp = speed * SpeedMul * MonsterSpeedBoost;
            // 时光减缓（文档 5.1）：全体敌人移速 −10%/层
            if (Game.Instance.localPlayer != null && Game.Instance.localPlayer.stats != null)
                sp *= Game.Instance.localPlayer.stats.EnemySpeedMult;

            if (type == EnemyType.Shaman)
            {
                // 远程：保持距离并射击
                float dist = Vector2.Distance(transform.position, target.position);
                if (dist > 180f) rb.velocity = dir * sp;
                else if (dist < 120f) rb.velocity = -dir * sp;
                else rb.velocity = Vector2.zero;

                fireTimer -= Time.deltaTime;
                if (fireTimer <= 0f)
                {
                    fireTimer = 1.6f;
                    // 按关卡选弹种：1 孢子、2 岩块、3 火焰、4 眼光束、5 火焰
                    int level = LevelThemes.LevelForWave(waveIndex);
                    string bullet = level == 1 ? "bullet_spore"
                                  : level == 2 ? "bullet_rock"
                                  : level == 4 ? "bullet_eye_beam"
                                  : "bullet_fire";
                    Game.Instance.SpawnEnemyProjectile(transform.position, dir, damage, bullet);
                }
            }
            else if (type == EnemyType.Charger)
            {
                // 冲锋：周期性加速冲刺
                attackTimer -= Time.deltaTime;
                if (attackTimer <= 0f && Vector2.Distance(transform.position, target.position) < 260f)
                {
                    attackTimer = 1.8f;
                    rb.velocity = dir * sp * 2.6f;
                }
                else
                {
                    rb.velocity = dir * sp;
                }
            }
            else if (type == EnemyType.Boss)
            {
                // Boss：追击玩家并周期锤击预警
                rb.velocity = dir * sp;
                attackTimer -= Time.deltaTime;
                if (attackTimer <= 0f)
                {
                    attackTimer = 3.0f;
                    // 岩崩落点预警（贴地面，持续到落点结算）
                    if (Game.Instance != null && Game.Instance.fx != null)
                        Game.Instance.fx.SpawnBurst("fx_rock_warn", target.position, 1f, 1f, 0.8f, false);
                }
                // Boss 弹幕：周期向四周发射一圈主题粒子（新素材 proj_*_32）
                barrageTimer -= Time.deltaTime;
                if (barrageTimer <= 0f)
                {
                    barrageTimer = 4.2f;
                    FireBarrage(8, 0.5f);
                }
            }
            else if (type == EnemyType.MiniBoss)
            {
                UpdateMiniBoss(dir, target, sp);
            }
            else
            {
                rb.velocity = dir * sp;
            }

            // 骨骼朝向
            float aimX = dir.x;
            if (Mathf.Abs(aimX) > 0.01f)
            {
                float sx = Mathf.Sign(aimX);
                transform.localScale = new Vector3(sx * Mathf.Abs(transform.localScale.x), transform.localScale.y, 1f);
            }
            rig.SetPose(Vector2.zero, rb.velocity.sqrMagnitude > 1f, false, aimX);

            // 出招动作交给 BoneRig（attackTimer > 0 时压扁弹起）；平时身体动作由 animStyle 驱动
            if (rig != null) rig.attackTimer = miniAnim;
        }

        // ===== 精英小 Boss 技能（按怪物特点：见 mini_bosses.csv 的 attack_type / note）=====
        void UpdateMiniBoss(Vector2 dir, Transform target, float sp)
        {
            // Boss 弹幕：每 5 秒向四周发射一圈主题粒子
            barrageTimer -= Time.deltaTime;
            if (barrageTimer <= 0f)
            {
                barrageTimer = 5.0f;
                FireBarrage(6, 0.45f);
            }

            miniSkillTimer -= Time.deltaTime;
            miniSkill2 -= Time.deltaTime;
            if (miniLunge > 0f) miniLunge -= Time.deltaTime;
            if (miniBuff > 0f) miniBuff -= Time.deltaTime;
            if (miniBlock > 0f) miniBlock -= Time.deltaTime;
            if (miniPhase > 0f) miniPhase -= Time.deltaTime;
            if (miniAnim > 0f) miniAnim -= Time.deltaTime;

            var g = Game.Instance;
            Vector2 pos = transform.position;
            Vector2 toT = (Vector2)target.position - pos;
            float dist = toT.magnitude;
            Vector2 n = dist > 0.01f ? toT / dist : Vector2.down;
            float move = sp * (miniBuff > 0f ? 1.55f : 1f);

            // 沙蝎王：尾刺第二段（0.22 秒后追加上伤害）
            if (miniKind == 3 && miniSting > 0f)
            {
                miniSting -= Time.deltaTime;
                if (miniSting <= 0f && targetPlayer != null && targetPlayer.stats.Alive && Vector2.Distance(transform.position, target.position) < 130f)
                {
                    targetPlayer.OnHit(damage * 0.7f, -1, out _);
                    miniAnim = 0.25f;
                }
            }

            // 骷髅大将：半血召唤骷髅兵（一次）
            if (miniKind == 6 && !miniHalfSummoned && hp <= maxHp * 0.5f)
            {
                miniHalfSummoned = true;
                SummonMinions(EnemyType.Grunt, 3);
                g.Notify("骷髅大将召唤骷髅兵！");
            }

            switch (miniKind)
            {
                case 0: // 雾鬃巨狼：嚎叫加速 + 扑咬
                    rb.velocity = miniLunge > 0f ? miniLungeDir * sp * 3.2f : dir * move;
                    if (miniSkillTimer <= 0f && dist < 320f) { miniLungeDir = n; miniLunge = 0.32f; miniAnim = 0.25f; miniSkillTimer = 2.4f; }
                    if (miniSkill2 <= 0f) { miniBuff = 2.5f; miniSkill2 = 6.5f; miniAnim = 0.25f; g.Notify("雾鬃巨狼 嚎叫——提速！"); }
                    break;
                case 1: // 蘑菇王：孢子云（扇形三发，命中减速）
                    rb.velocity = dist > 180f ? dir * move : (dist < 120f ? -dir * move : Vector2.zero);
                    if (miniSkillTimer <= 0f)
                    {
                        miniSkillTimer = 2.0f; miniAnim = 0.25f;
                        for (int k = -1; k <= 1; k++) g.SpawnEnemyProjectile(pos, Rot(n, k * 16f), damage * 0.75f, "bullet_spore");
                        if (g.fx != null) g.fx.SpawnBurst("fx_spore_puff", pos, 1f, 1.15f, 0.30f, false);   // 孢子雾
                    }
                    break;
                case 2: // 蝙蝠王：俯冲 + 音波推开
                    rb.velocity = miniLunge > 0f ? miniLungeDir * sp * 3.4f : dir * move;
                    if (miniSkillTimer <= 0f && dist < 300f) { miniLungeDir = n; miniLunge = 0.30f; miniSkillTimer = 1.6f; miniAnim = 0.25f; }
                    if (miniSkill2 <= 0f && dist < 220f)
                    {
                        miniSkill2 = 5.0f;
                        if (targetPlayer != null && targetPlayer.stats.Alive) targetPlayer.ApplyKnockback(n, 420f);
                        g.Notify("蝙蝠王 音波推开！");
                    }
                    break;
                case 3: // 沙蝎王：尾刺两段连击
                    rb.velocity = dir * move;
                    if (miniSkillTimer <= 0f && dist < 120f)
                    {
                        miniSkillTimer = 1.3f; miniAnim = 0.25f;
                        if (targetPlayer != null && targetPlayer.stats.Alive) targetPlayer.OnHit(damage * 0.65f, -1, out _);
                        miniSting = 0.22f;
                    }
                    break;
                case 4: // 秃鹰王：俯冲 + 召唤小秃鹰
                    rb.velocity = miniLunge > 0f ? miniLungeDir * sp * 3.2f : dir * move;
                    if (miniSkillTimer <= 0f && dist < 320f) { miniLungeDir = n; miniLunge = 0.32f; miniSkillTimer = 2.0f; miniAnim = 0.25f; }
                    // 第 2 关的「戈壁秃鹰」是 Heavy 类型（Grunt 是沙漠蜥蜴）；之前写成了 Grunt → 召唤出蜥蜴，和「小秃鹰」名字不符
                    if (miniSkill2 <= 0f) { miniSkill2 = 8f; SummonMinions(EnemyType.Heavy, 2); g.Notify("秃鹰王 召唤小秃鹰！"); }
                    break;
                case 5: // 木乃伊壮汉：高血慢速近身缠打
                    rb.velocity = dir * move;
                    break;
                case 6: // 骷髅大将：剑盾格挡 + 半血召唤
                    rb.velocity = dir * move;
                    if (miniSkill2 <= 0f) { miniBlock = 1.5f; miniSkill2 = 5.5f; miniAnim = 0.25f; g.Notify("骷髅大将 举盾格挡！"); }
                    break;
                case 7: // 幽灵霸主：穿透漂浮（灵体化时受伤减半）
                    rb.velocity = dir * move * 0.8f;
                    if (miniSkill2 <= 0f) { miniPhase = 1.2f; miniSkill2 = 4.5f; }
                    break;
                case 8: // 诅咒骑士长：重甲重斩
                    rb.velocity = dir * move;
                    if (miniSkillTimer <= 0f && dist < 140f)
                    {
                        miniSkillTimer = 2.6f; miniAnim = 0.25f;
                        if (targetPlayer != null && targetPlayer.stats.Alive) { targetPlayer.OnHit(damage * 1.25f, -1, out _); targetPlayer.ApplyKnockback(n, 520f); }
                        g.Notify("诅咒骑士长 重斩！");
                    }
                    break;
                case 9: // 水晶岩蛛后：吐丝减速 + 小蛛群
                    rb.velocity = dist > 170f ? dir * move : (dist < 110f ? -dir * move : Vector2.zero);
                    if (miniSkillTimer <= 0f) { miniSkillTimer = 1.6f; miniAnim = 0.25f; g.SpawnEnemyProjectile(pos, n, damage * 0.8f, "bullet_spore"); }
                    if (miniSkill2 <= 0f) { miniSkill2 = 6.5f; SummonMinions(EnemyType.Charger, 2); g.Notify("水晶岩蛛后 放出小岩蛛！"); }
                    break;
                case 10: // 岩蛛母：卵囊孵化小蛛
                    rb.velocity = dir * move;
                    if (miniSkill2 <= 0f) { miniSkill2 = 5.0f; SummonMinions(EnemyType.Charger, 2); g.Notify("岩蛛母 孵化小岩蛛！"); }
                    break;
                case 11: // 洞穴史莱姆王：接触 + 死亡分裂（见 Game.OnEnemyKilled）
                    rb.velocity = dir * move;
                    break;
                case 12: // 火山甲壳虫王：硬甲撞击
                    rb.velocity = miniLunge > 0f ? miniLungeDir * sp * 2.9f : dir * move;
                    if (miniSkillTimer <= 0f && dist < 300f) { miniLungeDir = n; miniLunge = 0.5f; miniSkillTimer = 3.0f; miniAnim = 0.25f; }
                    break;
                case 13: // 熔岩炎将：火刃斩 + 灼烧
                    rb.velocity = dir * move;
                    if (miniSkillTimer <= 0f && dist < 130f)
                    {
                        miniSkillTimer = 2.4f; miniAnim = 0.25f;
                        if (targetPlayer != null && targetPlayer.stats.Alive) { targetPlayer.OnHit(damage * 0.9f, -1, out _); targetPlayer.ApplyBurn(2f, 2f); }
                        if (g.fx != null) g.fx.SpawnBurst("fx_flame_puff", (Vector2)target.position, 1f, 1.15f, 0.35f, true);   // 火刃烟焰
                    }
                    break;
                case 14: // 熔岩小鬼王：三连火焰弹
                    rb.velocity = dist > 200f ? dir * move : (dist < 140f ? -dir * move : Vector2.zero);
                    if (miniSkillTimer <= 0f)
                    {
                        miniSkillTimer = 1.9f; miniAnim = 0.25f;
                        for (int k = -1; k <= 1; k++) g.SpawnEnemyProjectile(pos, Rot(n, k * 12f), damage * 0.65f, "bullet_fire");
                    }
                    break;
            }
        }

        // 关卡主题弹幕粒子 key（新素材：Resources/Sprites/projectile/proj_*_32）
        static string BarrageBulletKey(int level)
        {
            switch (level)
            {
                case 1: return "proj_mist_32";
                case 2: return "proj_sand_32";
                case 3: return "proj_ghostfire_32";
                case 4: return "proj_crystal_32";
                default: return "proj_lava_32";
            }
        }

        // 第二套关卡主题弹幕粒子（与 BarrageBulletKey 的搭配：雾弹+林砾 / 沙团+烈日 / 幽火+骨片 / 水晶+窟眼 / 熔岩+火星）
        static string BarrageBulletKey2(int level)
        {
            switch (level)
            {
                case 1: return "proj_gravel_32";
                case 2: return "proj_sun_32";
                case 3: return "proj_bone_32";
                case 4: return "proj_caveeye_32";
                default: return "proj_ember_mote_32";
            }
        }

        // Boss 弹幕：以自身为中心，向四周均匀发射 count 枚主题粒子子弹；两种粒子交替发射
        void FireBarrage(int count, float dmgMul)
        {
            var g = Game.Instance;
            if (g == null) return;
            int lv = LevelThemes.LevelForWave(waveIndex);
            string keyA = BarrageBulletKey(lv);
            string keyB = BarrageBulletKey2(lv);
            Vector2 pos = transform.position;
            float baseAng = Random.Range(0f, 360f);
            for (int i = 0; i < count; i++)
            {
                float a = baseAng + 360f * i / count;
                Vector2 d = new Vector2(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad));
                g.SpawnEnemyProjectile(pos, d, damage * dmgMul, i % 2 == 0 ? keyA : keyB);
            }
            miniAnim = 0.25f;
        }

        static Vector2 Rot(Vector2 v, float deg)
        {
            float r = deg * Mathf.Deg2Rad;
            float c = Mathf.Cos(r), s = Mathf.Sin(r);
            return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c);
        }

        // 召唤小怪：同时计入本波存活数（否则清完小怪会提前结算本波）
        void SummonMinions(EnemyType t, int count)
        {
            var g = Game.Instance;
            if (g == null) return;
            for (int i = 0; i < count; i++)
            {
                Vector2 p = (Vector2)transform.position + new Vector2((i % 2 == 0 ? -1 : 1) * (60f + 20f * i), 40f + 20f * i);
                p.x = Mathf.Clamp(p.x, -240f, 240f);
                g.SpawnEnemy(t, p, waveIndex);
                if (g.waves != null) g.waves.enemiesAlive++;
            }
        }

        // 联机客机的只读镜像怪：主机快照显示掉血时由客机本地播受击闪白/火花（不扣血、不结算）
        public void PlayGhostHitVisual(bool crit)
        {
            flashTimer = 0.12f;
            hitShrinkTimer = 0.15f;
            var g = Game.Instance;
            if (g != null && g.fx != null)
            {
                g.fx.SpawnHitFlash("fx_monster_hit", transform.position, 0.10f);
                g.fx.SpawnBurst(crit ? "fx_crit_burst" : "fx_hit_spark", transform.position, 0.55f, 1.15f, 0.25f, true);
            }
        }

        public void TakeHit(float damage, bool crit, int attackerId, float lifeSteal, out bool died)
        {
            // 已经死掉的怪（同帧被第二支箭 / 爆炸再次命中）不再重复结算：否则分数会多算、enemiesAlive 会被多减导致波次计数错乱
            if (hp <= 0f || !gameObject.activeSelf) { died = false; return; }
            if (miniKind == 6 && miniBlock > 0f) damage *= 0.25f;   // 骷髅大将：举盾格挡
            if (miniKind == 7 && miniPhase > 0f) damage *= 0.5f;    // 幽灵霸主：灵体化
            hp -= damage;
            flashTimer = 0.12f;      // 受击闪白
            hitShrinkTimer = 0.15f;  // 受击弹缩
            // 受击特效（硬直帧闪白）
            if (Game.Instance != null && Game.Instance.fx != null)
                Game.Instance.fx.SpawnHitFlash("fx_monster_hit", transform.position, 0.10f);
            died = hp <= 0f;
            if (died)
            {
                Game.Instance.OnEnemyKilled(this, attackerId, lifeSteal, crit);
            }
        }

        // 受击击退：按击退抗性缩放（0=全退 1=不退）
        public void ApplyKnockback(Vector2 dir, float force)
        {
            if (rb == null) return;
            float mult = Mathf.Clamp01(1f - knockbackResist);
            rb.velocity += dir.normalized * force * mult;
        }

        void OnCollisionStay2D(Collision2D col)
        {
            if (ghost) return;
            var pl = col.gameObject.GetComponent<Player>();
            if (pl != null && pl.stats.Alive)
            {
                attackTimer -= Time.deltaTime;
                if (attackTimer <= 0f)
                {
                    attackTimer = attackCooldown;
                    pl.OnHit(contactDamage, -1, out _);
                }
            }
        }
    }
}
