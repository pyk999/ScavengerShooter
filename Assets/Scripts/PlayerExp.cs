// 局内经验系统：Lv1–10，升级回血+属性提升，里程碑祝福三选一；满级后溢出经验转为小额回血。
// 对外只提供 AddExp 入口，事件驱动 UI 刷新（经验条）。
using System;
using UnityEngine;

namespace Scavenger
{
    public class PlayerExp
    {
        public int level = 1;
        public int currentExp = 0;
        public int expToNext = 30; // 本级升到下一级所需经验

        public PlayerStats stats;

        // 事件：当前经验、本级需求；升级：新等级
        public event Action<int, int> OnExpChanged;
        public event Action<int> OnLevelUp;

        // 每级所需经验（表1，1→2 到 9→10）
        static readonly int[] ExpReqs = { 30, 55, 90, 130, 180, 240, 310, 390, 480 };

        public const int MaxLevel = 10;

        // ===== 满级后的溢出经验 → 回血 =====
        // 数值依据：整局 100 波的经验供给约 2.4 万，而 Lv1→10 只要 1905（约 12.7 倍）。
        // 若靠「提高等级上限」消化，需要再加约 12 级（每级 +2 攻 / +8 生命）才能吃完，后期数值会被打穿；
        // 金币本来就很富余（一局约 4700，补给 25~50），转金币意义也不大；
        // 所以满级后把经验转为持续小额回血：每累计 100 点溢出经验 → 回复 2% 最大生命。
        public const int OverflowHealEvery = 100;
        public const float OverflowHealPercent = 0.02f;
        public float overflowExp = 0f;    // 当前档累计的溢出经验（0..99）
        public int overflowHealCount = 0; // 累计触发回血次数（统计用）

        public PlayerExp(PlayerStats s)
        {
            stats = s;
        }

        public int ExpToNext(int lv)
        {
            if (lv < 1 || lv > 9) return ExpReqs[8]; // 满级占位
            return ExpReqs[lv - 1];
        }

        void AddOverflowExp(int amount)
        {
            if (amount <= 0) return;
            overflowExp += amount;
            while (overflowExp >= OverflowHealEvery)
            {
                overflowExp -= OverflowHealEvery;
                if (stats != null && stats.Alive)
                {
                    stats.Heal(stats.maxHp * OverflowHealPercent);
                    overflowHealCount++;
                }
            }
        }

        // 唯一经验入口：累加 + 循环结算升级；满级后溢出经验转为回血
        public void AddExp(int amount)
        {
            if (amount <= 0) return;
            if (level >= MaxLevel)
            {
                AddOverflowExp(amount);   // 满级：不再升级，溢出经验 → 回血
                OnExpChanged?.Invoke(currentExp, expToNext);
                return;
            }

            currentExp += amount;

            // 循环升级（结余正确带入下一级）
            while (level < MaxLevel && currentExp >= expToNext)
            {
                currentExp -= expToNext;
                level++;
                expToNext = ExpToNext(level);
                OnLevelUpInternal(level);
            }
            // 刚好升到满级时剩下的那截经验也转成溢出经验
            if (level >= MaxLevel)
            {
                int leftover = Math.Max(0, currentExp);
                currentExp = expToNext;
                if (leftover > 0) AddOverflowExp(leftover);
            }

            OnExpChanged?.Invoke(currentExp, expToNext);
        }

        // 升级：回血 30% + 属性提升 + 里程碑祝福
        void OnLevelUpInternal(int newLevel)
        {
            // 固定属性奖励：HP +8、攻击 +2
            // 注意：HP/攻速加成必须写进 levelHpBonus / levelAtkSpeedBonus 让 Recalc 叠加上去。
            // 以前直接改 stats.maxHp / stats.atkSpeedMult，会被随后的 stats.Recalc() 重置掉 → 升级成长实际没生效。
            stats.levelHpBonus += 8f;
            stats.maxHp += 8f;
            stats.hp = Math.Min(stats.maxHp, stats.hp + stats.maxHp * 0.30f); // 立即回血 30%
            // 攻击 +2：通过商城外的局内基础攻击加成（用 atkMult 之外单独字段）
            stats.levelAtkBonus += 2f;

            // 里程碑等级 Lv3/5/7：机动加成 + 祝福三选一
            if (newLevel == 3 || newLevel == 5 || newLevel == 7)
            {
                // 攻速 +4%
                stats.levelAtkSpeedBonus += 0.04f;
                // 触发祝福三选一（由 Game 层弹出祝福门）
                if (Game.Instance != null)
                {
                    Game.Instance.TriggerMilestoneBlessing();
                }
            }

            stats.Recalc();
            OnLevelUp?.Invoke(newLevel);
        }
    }
}
