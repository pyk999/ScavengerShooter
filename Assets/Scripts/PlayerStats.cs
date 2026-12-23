// 玩家属性：生命/护盾/金币/经验，以及祝福/诅咒叠加与派生属性重算。
using System.Collections.Generic;
using UnityEngine;

namespace Scavenger
{
    [System.Serializable]
    public class CurseState
    {
        public BlessingDef def;
        public float remaining;
    }

    public class PlayerStats
    {
        public int playerId;
        public string displayName;
        public CharacterDef character;   // 所选角色（含被动）

        // 基础
        public float maxHp = GameConfig.PlayerBaseHp;
        public float hp = GameConfig.PlayerBaseHp;
        public float shield = GameConfig.PlayerBaseShield;
        public float shieldMax = 0f;

        public int coins = 0;
        public int kills = 0;

        // ===== 消耗品（战斗 HUD 快捷栏）=====
        // 生命药水：主动使用，回复 50% HP，使用后 10 秒冷却
        public int potionCount = 0;
        public float potionCooldown = 0f;
        // 复活：被动持有，死亡时自动触发回 60% HP，触发后清零
        public bool hasRevive = false;
        public const float PotionCooldownTime = 10f;

        // 冷却计时（每帧由 Player 调用）
        public void TickConsumables(float dt)
        {
            if (potionCooldown > 0f) potionCooldown = Mathf.Max(0f, potionCooldown - dt);
        }

        // 局内等级攻击加成（PlayerExp 每级 +2）
        public float levelAtkBonus = 0f;
        // 局内升级成长：由 PlayerExp 写入，Recalc 时叠加（以前直接改 maxHp / atkSpeedMult 会被 Recalc 重置掉）
        public float levelHpBonus = 0f;        // 每级 +8 最大生命
        public float levelAtkSpeedBonus = 0f;  // 里程碑 Lv3/5/7 各 +4% 攻速

        // 经验系统（由 PlayerExp 管理）
        public PlayerExp expSystem;

        // 祝福叠加层数
        public readonly Dictionary<string, int> blessings = new Dictionary<string, int>();
        // 当前负面状态
        public readonly List<CurseState> curses = new List<CurseState>();

        // 派生属性（重算）
        public float atkMult = 1f;
        public float atkSpeedMult = 1f;
        public int multishot = 1;
        public int pierce = 0;
        public float critChance;
        public float critMult;
        public float lifeSteal;
        public float moveSpeedMult = 1f;
        public float magnetMult = 1f;

        public float FireInterval => GameConfig.PlayerBaseFireInterval / atkSpeedMult;
        public float Damage => (GameConfig.BaseDamage + levelAtkBonus) * atkMult * ShopArrowMult(); // 箭伤 × 局内等级 + 商城箭矢强化
        public float MoveSpeed => GameConfig.PlayerMoveSpeed * moveSpeedMult;
        // 磁吸半径：祝福「磁吸之心」加成；诅咒「狂暴疾行」的「拾取范围缩小」→ ×0.6（之前描述里有、代码漏了）
        public float MagnetRadius => GameConfig.MagnetRadius * magnetMult * (HasCurse("curse_rage") ? 0.6f : 1f);
        public bool Alive => hp > 0f;
        public bool HasWings => GetLevel("wings") > 0;   // 黄昏之翼：只有拿到该祝福才能升空飞行

        // 射程 / 开火触发距离（文档表4：岚360/420 梅320/380 砚96/96 影200/240）
        public float fireRange = 360f;   // 开火触发距离
        public float arrowRange = 420f;  // 箭矢最大射程

        public PlayerStats(int id, string name, CharacterDef characterDef = null)
        {
            playerId = id;
            displayName = name;
            character = characterDef ?? CharacterDef.Get(CharacterId.Lan);
            float hpMult = character.maxHpMult <= 0f ? 1.0f : character.maxHpMult; // 防御：0 视为 1
            // 商城持久化加成：角色升级 HP/攻击永久小幅提升
            int charUp = UserPrefs.GetInt("CharUpLevel", 0);
            float growthMult = 1f + charUp * 0.05f; // 每级 +5%
            maxHp = GameConfig.PlayerBaseHp * hpMult * growthMult;
            hp = maxHp;
            critChance = GameConfig.BaseCritChance;
            critMult = GameConfig.BaseCritMult;
            lifeSteal = GameConfig.BaseLifeSteal;
            // 射程/开火距离按角色（文档表4）
            SetWeaponRange(character.id);
            ApplyCharacterPassives();
            // 经验系统
            expSystem = new PlayerExp(this);
        }

        void SetWeaponRange(CharacterId cid)
        {
            // 攻击距离统一 ×1.7（用户要求）
            const float k = 1.7f;
            switch (cid)
            {
                case CharacterId.Lan: fireRange = 360f * k; arrowRange = 420f * k; break;
                case CharacterId.Mei: fireRange = 320f * k; arrowRange = 380f * k; break;
                case CharacterId.Yan: fireRange = 150f * k; arrowRange = 180f * k; break;
                case CharacterId.Ying: fireRange = 200f * k; arrowRange = 240f * k; break;
                default: fireRange = 360f * k; arrowRange = 420f * k; break;
            }
        }

        // 商城持久化加成：角色升级（HP/攻击）与箭矢强化（箭伤）
        public static float ShopGrowthMult()
        {
            int charUp = UserPrefs.GetInt("CharUpLevel", 0);
            return 1f + charUp * 0.05f;
        }
        public static float ShopArrowMult()
        {
            int arrowLv = UserPrefs.GetInt("ArrowLevel", 0);
            return 1f + arrowLv * 0.08f;
        }

        // 应用角色被动到基础值
        void ApplyCharacterPassives()
        {
            if (character == null) character = CharacterDef.Get(CharacterId.Lan);
            // 护盾上限：砚 +30%，影归零
            if (character.shieldDisabled) shieldMax = 0f;
            else shieldMax = 0f * (1f + character.shieldBonus);
            // 移速
            moveSpeedMult = 1f + character.moveSpeedBonus;
            // 攻速（砚 -10%）
            atkSpeedMult = 1f + character.atkSpeedBonus;
        }

        public void Recalc()
        {
            if (character == null) character = CharacterDef.Get(CharacterId.Lan);
            atkMult = 1f * ShopGrowthMult();      // 商城角色升级：攻击永久提升
            atkSpeedMult = 1f + character.atkSpeedBonus + levelAtkSpeedBonus;   // 角色被动攻速 + 升级里程碑攻速
            multishot = 1;
            pierce = 0;
            critChance = GameConfig.BaseCritChance;
            critMult = GameConfig.BaseCritMult;
            lifeSteal = GameConfig.BaseLifeSteal;
            moveSpeedMult = 1f + character.moveSpeedBonus; // 角色被动移速
            magnetMult = 1f;

            // 最大生命：基础 × 角色系数 × 商城成长，再加祝福 hp 加成
            float hpMult = character.maxHpMult <= 0f ? 1.0f : character.maxHpMult;
            float baseMaxHp = GameConfig.PlayerBaseHp * hpMult * ShopGrowthMult();
            maxHp = baseMaxHp + levelHpBonus;   // 加上局内升级的 +8/级
            // 护盾上限：砚 +30%，影归零
            shieldMax = character.shieldDisabled ? 0f : (0f * (1f + character.shieldBonus));

            foreach (var kv in blessings)
            {
                string id = kv.Key;
                int lv = kv.Value;
                if (lv <= 0) continue;
                switch (id)
                {
                    case "sharp_arrow": atkMult += 0.10f * lv; break;                 // 攻击 +10%/层（上限3）
                    case "quick_draw": atkSpeedMult += 0.08f * lv; break;             // 攻速 +8%/层（上限3）
                    case "multishot": multishot += 1 * lv; break;                      // 额外 +1 支箭/层（上限2）
                    case "pierce": pierce += 1 * lv; break;                           // 穿透 +1/层（上限2）
                    case "crit": critChance += 0.12f * lv; break;                     // 暴击率 +12%/层（上限2）
                    case "life_arrow": lifeSteal += 0.08f * lv; break;               // 伤害 8% 转化吸血/层（上限2）
                    case "big_arrow": break;                                          // 箭矢体积：见 Player.Fire → Arrow.Launch 的 sizeMult
                    case "magnet": magnetMult += 0.30f * lv; break;                   // 拾取范围 +30%/层（上限3）
                    case "rock_hp": break;                                            // 受伤减免：见 IncomingDamageMult
                    case "glass_shield": shieldMax += 20f * lv; break;                // 每层 20 点护盾（上限2）
                    case "quick_step": moveSpeedMult += 0.10f * lv; break;            // 移速 +10%/层（上限3）
                    case "wealth": break;                                             // 金币掉落：见 Drop.TryPickup
                    case "slow_time": break;                                          // 敌人移速：见 PlayerStats.EnemySpeedMult / Enemy.Update
                    case "explosive": break;                                          // 爆裂箭：见 Arrow.OnTriggerEnter2D
                    case "regen": break;                                              // 再生：见 Player.Update（1 HP/s/层）
                    case "lucky_gift": break;                                         // 掉落率：见 Game.OnEnemyKilled
                    case "arrow_echo": break;                                         // 追击箭：见 Arrow.OnTriggerEnter2D
                    case "sober": break;                                              // 清除诅咒：见 AddBlessing
                }
            }
            // 局内商店符（攻击符 / 疾风符 / 护盾符）——不能被 Recalc 重置掉
            atkMult *= shopAtkMult;
            moveSpeedMult *= shopSpeedMult;
            shieldMax += 20f * shopShieldStacks;
            critChance += shopCritBonus;
            pierce += shopPierceBonus;
            hp = Mathf.Min(hp, maxHp);
        }

        // 获得一层祝福：同种祝福可以一直叠加（层数无上限；8 种不同祝福的上限由 Game.GainBlessing 管理）
        public bool AddBlessing(BlessingDef b)
        {
            if (b == null) return false;
            int cur = GetLevel(b.id);
            // 即时生效类祝福
            if (b.id == "glass_shield")
            {
                blessings[b.id] = cur + 1;
                Recalc();
                shield = shieldMax;
                return true;
            }
            blessings[b.id] = cur + 1;
            if (b.id == "sober")
            {
                // 战场清醒：立刻清除身上全部诅咒
                curses.Clear();
            }
            Recalc();
            return true;
        }

        // 已持有的不同祝福种类数与有序 id 列表（TAB 面板 / 祝福替换界面共用）
        public int OwnedBlessingKinds()
        {
            int n = 0;
            if (blessings != null) foreach (var kv in blessings) if (kv.Value > 0) n++;
            return n;
        }

        public List<string> OwnedBlessingIds()
        {
            var list = new List<string>();
            if (blessings != null) foreach (var kv in blessings) if (kv.Value > 0) list.Add(kv.Key);
            return list;
        }

        // ===== 局内商店符（限时波数）=====
        public float shopAtkMult = 1f;    // 攻击符：攻击 ×1.15，持续 3 波
        public int shopAtkWaves = 0;
        public float shopSpeedMult = 1f;  // 疾风符：移速 ×1.12，持续 3 波
        public int shopSpeedWaves = 0;
        public int shopShieldStacks = 0;  // 护盾符：1 层 = 20 点护盾（同琉璃护盾）
        public float shopCritBonus = 0f;  // 暴击符：暴击率 +10%/次（本局有效）
        public int shopPierceBonus = 0;    // 穿透符：穿透 +1/次（本局有效）
        public bool reviveBought = false; // 复活：每局限购 1 次

        public void TickWaveBuffs()
        {
            bool changed = false;
            if (shopAtkWaves > 0 && --shopAtkWaves == 0) { shopAtkMult = 1f; changed = true; }
            if (shopSpeedWaves > 0 && --shopSpeedWaves == 0) { shopSpeedMult = 1f; changed = true; }
            if (changed) Recalc();
        }

        // 时光减缓：敌人移速 −10%/层（上限2）
        public float EnemySpeedMult => Mathf.Max(0.4f, 1f - 0.10f * GetLevel("slow_time"));

        public void ApplyCurse(BlessingDef c)
        {
            if (c == null || !c.isCurse) return;
            float dur = (8f + Random.Range(0f, 2f));
            float cdMult = (character != null && character.curseDurMult > 0f) ? character.curseDurMult : 1.0f;
            dur *= cdMult; // 影：-40%
            curses.Add(new CurseState { def = c, remaining = dur });
            Recalc();
        }

        public int GetLevel(string id)
        {
            blessings.TryGetValue(id, out int v);
            return v;
        }

        public void TickCurses(float dt)
        {
            for (int i = curses.Count - 1; i >= 0; i--)
            {
                curses[i].remaining -= dt;
                if (curses[i].remaining <= 0f) curses.RemoveAt(i);
            }
        }

        // 是否持有某条诅咒（暗影侵蚀的「视野收缩、屏幕变暗」等副作用用）
        public bool HasCurse(string id)
        {
            foreach (var c in curses) if (c.def != null && c.def.id == id) return true;
            return false;
        }

        // 诅咒造成的每秒效果（血怒诅咒持续掉血）
        public float CurseDotPerSecond()
        {
            float dot = 0f;
            foreach (var c in curses)
            {
                if (c.def.id == "curse_blood") dot += maxHp * 0.02f; // 每秒 2%
            }
            return dot;
        }

        public bool NoLifeSteal() // 血怒期间禁吸血
        {
            foreach (var c in curses) if (c.def.id == "curse_blood") return true;
            return false;
        }

        public float IncomingDamageMult()
        {
            float m = 1f;
            if (character != null) m *= (1f - character.damageReduce); // 砚：-20%
            m *= Mathf.Max(0.1f, 1f - 0.08f * GetLevel("rock_hp"));    // 磐石护佑：每层受伤 −8%（上限3）
            foreach (var c in curses)
            {
                if (c.def.id == "curse_break") m *= 1.5f; // 破碎护甲 +50%
            }
            return m;
        }

        // 破碎护甲：护盾失效
        public bool ShieldDisabled()
        {
            foreach (var c in curses) if (c.def.id == "curse_break") return true;
            return false;
        }

        // 闪避判定（影：30%）
        public bool TryDodge()
        {
            if (character != null && character.dodgeChance > 0f)
            {
                return Random.value < character.dodgeChance;
            }
            return false;
        }

        public float EffectiveMoveSpeedMult()
        {
            float m = moveSpeedMult;
            foreach (var c in curses)
            {
                if (c.def.id == "curse_rage") m *= 1.45f; // 狂暴疾行 +45%
            }
            return m;
        }

        // 狂暴疾行：不受控抖动
        public bool HasWobble()
        {
            foreach (var c in curses) if (c.def.id == "curse_rage") return true;
            return false;
        }

        public float CurseAtkMult()
        {
            float m = 1f;
            foreach (var c in curses)
            {
                if (c.def.id == "curse_blood") m *= 1.4f; // 血怒 +40% 攻
            }
            return m;
        }

        public float CurseAtkSpeedMult()
        {
            float m = 1f;
            foreach (var c in curses)
            {
                if (c.def.id == "curse_blood") m *= 1.25f; // 血怒 +25% 攻速
            }
            return m;
        }

        public int CurseBonusMultishot()
        {
            int extra = 0;
            foreach (var c in curses) if (c.def.id == "curse_break") extra += 2; // 破碎护甲 +2
            return extra;
        }

        public float CurseBonusCrit()
        {
            float bonus = 0f;
            foreach (var c in curses) if (c.def.id == "curse_break") bonus += 0.35f; // +35% 暴击
            return bonus;
        }

        public int CurseBonusPierce()
        {
            int extra = 0;
            foreach (var c in curses) if (c.def.id == "curse_shadow") extra += 3; // 暗影侵蚀 +3
            return extra;
        }

        // 受击：先扣护盾
        public void TakeDamage(float raw, out bool died)
        {
            float dmg = raw * IncomingDamageMult();
            // 破碎护甲诅咒：护盾失效
            if (shield > 0f && !ShieldDisabled())
            {
                float absorbed = Mathf.Min(shield, dmg);
                shield -= absorbed;
                dmg -= absorbed;
            }
            hp -= dmg;
            if (hp <= 0f) hp = 0f;
            died = !Alive;
        }

        public void Heal(float amount)
        {
            hp = Mathf.Min(maxHp, hp + amount);
        }

        // 获得经验：委托给 PlayerExp 系统
        public void AddExp(int amount)
        {
            if (expSystem != null) expSystem.AddExp(amount);
        }

        public void AddShield(float amount)
        {
            shield = Mathf.Max(shield, Mathf.Min(shieldMax, shield + amount));
        }
    }
}
