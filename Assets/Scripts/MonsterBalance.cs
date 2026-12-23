// 怪物数值平衡表（对齐 monster_balance 数值表：20 小怪 + 5 Boss）
// 按 level（1-5）+ 小怪类型查表；HP/ATK/移速/击退抗性/Exp/Coin/射程/间隔。
using UnityEngine;

namespace Scavenger
{
    public static class MonsterBalance
    {
        public struct Entry
        {
            public float hp, atk, speed, knockbackResist, range, interval, exp, coin;
            public string name;
            public bool ranged;
        }

        // 小怪：level 1-5，每关 4 种（索引 0-3 对应表内顺序）
        // hp/atk/speed(kb)/range/interval/exp/coin
        static readonly Entry[,] Minions = new Entry[5, 4];

        // Boss：level 1-5
        static readonly Entry[] Bosses = new Entry[5];

        // 每 5 波出场的精英小 Boss（每关 3 个，共 15 个；数值来自 mini_bosses.csv）
        public struct MiniBossEntry
        {
            public string name, key, note;
            public float hp, atk, speed, knockbackResist, range, interval;
            public int exp, coin;
        }
        static readonly MiniBossEntry[] MiniBosses = new MiniBossEntry[15];

        static MiniBossEntry Mini(string name, string key, float hp, float atk, float speed, float kb, float range, float interval, int exp, int coin, string note)
        {
            return new MiniBossEntry { name = name, key = key, hp = hp, atk = atk, speed = speed, knockbackResist = kb, range = range, interval = interval, exp = exp, coin = coin, note = note };
        }

        static MonsterBalance()
        {
            // 第 1 关 · 雾隐山道（系数 1.00）
            Minions[0, 0] = Make("雾隐史莱姆", 20, 5, 30, 0.2f, 0, 1.0f, 6, 3);
            Minions[0, 1] = Make("雾隐蝙蝠", 14, 4, 75, 0.1f, 0, 1.4f, 5, 3);
            Minions[0, 2] = Make("雾隐幼狼", 24, 7, 55, 0.2f, 0, 1.1f, 7, 4);
            Minions[0, 3] = Make("雾隐蘑菇怪", 26, 6, 28, 0.3f, 160, 2.2f, 8, 4);

            // 第 2 关 · 灼阳戈壁（HP×1.15 / ATK×1.10）
            Minions[1, 0] = Make("沙漠蜥蜴", 30, 8, 58, 0.2f, 0, 1.1f, 9, 5);
            Minions[1, 1] = Make("沙蝎", 34, 10, 48, 0.3f, 0, 1.3f, 10, 5);
            Minions[1, 2] = Make("戈壁秃鹰", 22, 7, 90, 0.1f, 0, 1.5f, 9, 5);
            Minions[1, 3] = Make("木乃伊小怪", 42, 8, 32, 0.5f, 0, 1.4f, 11, 6);

            // 第 3 关 · 暮焰古墟（HP×1.30 / ATK×1.25）
            Minions[2, 0] = Make("骷髅兵", 38, 10, 50, 0.3f, 0, 1.2f, 12, 6);
            Minions[2, 1] = Make("幽灵", 30, 9, 45, 0.2f, 0, 1.3f, 12, 6);
            Minions[2, 2] = Make("诅咒骑士", 60, 13, 38, 0.6f, 0, 1.6f, 18, 9);
            Minions[2, 3] = Make("火焰小鬼", 26, 9, 40, 0.1f, 180, 2.0f, 11, 6);

            // 第 4 关 · 幽晦深窟（HP×1.45 / ATK×1.35）
            Minions[3, 0] = Make("洞穴史莱姆", 48, 10, 30, 0.3f, 0, 1.0f, 13, 7);
            Minions[3, 1] = Make("岩蛛", 26, 9, 70, 0.1f, 0, 1.0f, 10, 6);
            Minions[3, 2] = Make("水晶蜥蜴", 58, 11, 34, 0.6f, 0, 1.4f, 15, 8);
            Minions[3, 3] = Make("眼蝠", 30, 10, 50, 0.2f, 170, 2.2f, 13, 7);

            // 第 5 关 · 熔火圣殿（HP×1.60 / ATK×1.50）
            Minions[4, 0] = Make("熔岩史莱姆", 56, 12, 32, 0.3f, 0, 1.0f, 16, 8);
            Minions[4, 1] = Make("火山甲壳虫", 64, 11, 30, 0.7f, 0, 1.4f, 16, 8);
            Minions[4, 2] = Make("火焰骷髅", 44, 13, 52, 0.3f, 0, 1.2f, 15, 8);
            Minions[4, 3] = Make("熔岩小鬼", 34, 12, 42, 0.1f, 190, 1.9f, 15, 8);

            // Boss（HP/ATK/移速/击退抗/射程/间隔/Exp/Coin）
            Bosses[0] = Make("山道巨兽", 320, 18, 32, 0.9f, 0, 3.0f, 80, 40);
            Bosses[1] = Make("沙岩巨像", 420, 20, 30, 0.9f, 160, 3.2f, 110, 55);
            Bosses[2] = Make("余烬领主", 500, 22, 45, 0.7f, 0, 2.6f, 140, 70);
            Bosses[3] = Make("深渊窥伺者", 560, 20, 38, 0.6f, 180, 3.0f, 170, 85);
            Bosses[4] = Make("熔火圣殿主", 720, 24, 42, 0.8f, 190, 2.8f, 220, 110);

            // ---- 每 5 波精英小 Boss（每关 3 个：第 5 / 10 / 15 波；第 20 波仍是上面的关底大 Boss）----
            // 第 1 关 · 雾隐山道
            MiniBosses[0] = Mini("雾鬃巨狼", "mini_01_wolf", 90, 15, 70, 0.5f, 0, 1.2f, 28, 14, "扑咬 + 嚎叫加速");
            MiniBosses[1] = Mini("蘑菇王", "mini_02_mushroom", 85, 14, 28, 0.3f, 160, 2.0f, 26, 13, "远程孢子云 + 减速");
            MiniBosses[2] = Mini("蝙蝠王", "mini_03_bat", 80, 15, 85, 0.2f, 0, 1.4f, 26, 13, "俯冲 + 音波推开");
            // 第 2 关 · 灼阳戈壁
            MiniBosses[3] = Mini("沙蝎王", "mini_04_scorpion", 110, 16, 50, 0.6f, 0, 1.3f, 32, 16, "尾刺两段连击 + 厚甲");
            MiniBosses[4] = Mini("秃鹰王", "mini_05_eagle", 100, 15, 95, 0.2f, 0, 1.5f, 30, 15, "编队俯冲 + 召唤小秃鹰");
            MiniBosses[5] = Mini("木乃伊壮汉", "mini_06_mummy", 115, 15, 32, 0.6f, 0, 1.4f, 30, 15, "高血近身缠打");
            // 第 3 关 · 残烬古城
            MiniBosses[6] = Mini("骷髅大将", "mini_07_skeleton", 120, 17, 44, 0.6f, 0, 1.6f, 36, 18, "剑盾格挡 + 召唤骷髅");
            MiniBosses[7] = Mini("幽灵霸主", "mini_08_ghost", 110, 16, 48, 0.3f, 0, 1.3f, 34, 17, "穿透漂浮");
            MiniBosses[8] = Mini("诅咒骑士长", "mini_09_knight", 125, 17, 38, 0.6f, 0, 1.6f, 36, 18, "重甲重斩");
            // 第 4 关 · 幽暗洞窟
            MiniBosses[9] = Mini("水晶岩蛛后", "mini_10_spiderqueen", 115, 16, 58, 0.5f, 120, 1.4f, 36, 18, "吐丝减速 + 小蛛群");
            MiniBosses[10] = Mini("岩蛛母", "mini_11_spidermother", 110, 15, 66, 0.3f, 0, 1.0f, 34, 17, "卵囊孵化小蛛");
            MiniBosses[11] = Mini("洞穴史莱姆王", "mini_12_slime", 120, 15, 30, 0.4f, 0, 1.0f, 34, 17, "接触 + 分裂");
            // 第 5 关 · 熔火圣殿
            MiniBosses[12] = Mini("火山甲壳虫王", "mini_13_beetle", 130, 17, 30, 0.7f, 0, 1.4f, 40, 20, "硬甲撞击");
            MiniBosses[13] = Mini("熔岩炎将", "mini_14_flame", 130, 18, 50, 0.6f, 0, 1.3f, 42, 22, "火刃斩 + 灼烧");
            MiniBosses[14] = Mini("熔岩小鬼王", "mini_15_imp", 115, 17, 42, 0.2f, 190, 1.9f, 38, 19, "远程三连火焰弹");
        }

        // 查精英小 Boss：level 1-5，idx 0-2（对应第 5 / 10 / 15 波）
        public static MiniBossEntry GetMiniBoss(int level, int idx)
        {
            level = Mathf.Clamp(level, 1, 5);
            idx = Mathf.Clamp(idx, 0, 2);
            return MiniBosses[(level - 1) * 3 + idx];
        }

        public static string MiniBossKey(int level, int idx)
        {
            return GetMiniBoss(level, idx).key;
        }

        static Entry Make(string name, float hp, float atk, float speed, float kb, float range, float interval, float exp, float coin)
        {
            return new Entry
            {
                name = name, hp = hp, atk = atk, speed = speed,
                knockbackResist = kb, range = range, interval = interval, exp = exp, coin = coin,
                ranged = range > 0f
            };
        }

        // 查小怪：level 1-5，typeIdx 0-3
        public static Entry GetMinion(int level, int typeIdx)
        {
            level = Mathf.Clamp(level, 1, 5);
            typeIdx = Mathf.Clamp(typeIdx, 0, 3);
            return Minions[level - 1, typeIdx];
        }

        // 查 Boss：level 1-5
        public static Entry GetBoss(int level)
        {
            level = Mathf.Clamp(level, 1, 5);
            return Bosses[level - 1];
        }

        // 波次成长系数：HP ×(1+0.06(n-1)) 封顶1.30；ATK ×(1+0.03(n-1)) 封顶1.15
        public static void WaveGrowth(int waveInLevel, out float hpMult, out float atkMult)
        {
            int n = Mathf.Max(1, waveInLevel);
            hpMult = Mathf.Min(1.30f, 1f + 0.06f * (n - 1));
            atkMult = Mathf.Min(1.15f, 1f + 0.03f * (n - 1));
        }
    }
}
