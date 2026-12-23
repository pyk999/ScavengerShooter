// 祝福/诅咒定义（对齐设计说明书表11/表12）：18 条永久祝福 + 4 条限时诅咒。
// 每条词条含 id / 名称 / 描述 / 稀有度 / 抽取权重，效果在 PlayerStats.Recalc 中实现。
using System.Collections.Generic;

namespace Scavenger
{
    public enum BlessingRarity { Common, Rare }

    [System.Serializable]
    public class BlessingDef
    {
        public string id;
        public string name;
        public string desc;
        public BlessingRarity rarity;
        public float weight;   // 抽取权重（普通 > 稀有）
        public bool isCurse;   // 是否诅咒
        public int maxStack = 1;   // 叠加上限（文档「叠加上限」列）
    }

    public static class BlessingLibrary
    {
        public static readonly List<BlessingDef> All = new List<BlessingDef>();

        static BlessingLibrary()
        {
            // ===== 18 条祝福（对齐文档 5.1：名称 / 数值 / 叠加上限 / 稀有度）=====
            Add("sharp_arrow",   "锐箭",       "攻击 +10%",                BlessingRarity.Common, 10f, 3);
            Add("quick_draw",    "疾风拉弓",   "攻速 +8%",                 BlessingRarity.Common, 10f, 3);
            Add("big_arrow",     "箭矢扩大",   "箭矢体积 +15%",             BlessingRarity.Common, 6f, 3);
            Add("magnet",        "磁吸之心",   "拾取范围 +30%",             BlessingRarity.Common, 6f, 3);
            Add("quick_step",    "快步",       "移速 +10%",                BlessingRarity.Common, 6f, 3);
            Add("regen",         "再生",       "每秒回复 1 HP",             BlessingRarity.Common, 6f, 3);
            Add("wealth",        "财富眷顾",   "金币掉落 +15%",             BlessingRarity.Common, 6f, 3);
            Add("lucky_gift",    "幸运馈赠",   "掉落率 +10%",               BlessingRarity.Common, 4f, 3);
            Add("pierce",        "破甲穿透",   "箭矢穿透 +1",               BlessingRarity.Common, 8f, 2);
            Add("rock_hp",       "磐石护佑",   "受到伤害 −8%",             BlessingRarity.Common, 8f, 3);
            Add("multishot",     "多重齐射",   "额外 +1 支箭",              BlessingRarity.Rare, 8f, 2);
            Add("crit",          "致命一击",   "暴击率 +12%",               BlessingRarity.Rare, 8f, 2);
            Add("life_arrow",    "饮血之矢",   "伤害 8% 转化为吸血",         BlessingRarity.Rare, 6f, 2);
            Add("explosive",     "爆裂箭",     "命中后小范围爆炸",           BlessingRarity.Rare, 4f, 2);
            Add("glass_shield",  "琉璃护盾",   "获得 1 层护盾",             BlessingRarity.Rare, 5f, 2);
            Add("slow_time",     "时光减缓",   "敌人移速 −10%",             BlessingRarity.Rare, 4f, 2);
            Add("arrow_echo",    "箭之回响",   "概率追加一支追踪箭",         BlessingRarity.Rare, 3f, 2);
            Add("sober",         "战场清醒",   "清除身上全部诅咒",           BlessingRarity.Rare, 4f, 1);
            Add("wings",         "黄昏之翼",   "可在空中自由飞行（W 升空 / S 下降）", BlessingRarity.Rare, 4f, 1);

            // ===== 4 条诅咒（对齐表12，不入祝福池）=====
            var c1 = new BlessingDef { id = "curse_blood", name = "血怒诅咒", desc = "攻击力 +40%，攻速 +25% | 持续掉血且无法吸血", rarity = BlessingRarity.Common, weight = 0f, isCurse = true };
            var c2 = new BlessingDef { id = "curse_break", name = "破碎护甲", desc = "暴击 +35%，多重箭 +2 | 受伤 +50%，护盾失效", rarity = BlessingRarity.Common, weight = 0f, isCurse = true };
            var c3 = new BlessingDef { id = "curse_rage", name = "狂暴疾行", desc = "移速 +45% | 不受控抖动，拾取范围缩小", rarity = BlessingRarity.Common, weight = 0f, isCurse = true };
            var c4 = new BlessingDef { id = "curse_shadow", name = "暗影侵蚀", desc = "穿透 +3，爆裂翻倍 | 视野收缩、屏幕变暗", rarity = BlessingRarity.Common, weight = 0f, isCurse = true };
            All.Add(c1);
            All.Add(c2);
            All.Add(c3);
            All.Add(c4);
        }

        static void Add(string id, string name, string desc, BlessingRarity rarity, float weight, int maxStack)
        {
            All.Add(new BlessingDef { id = id, name = name, desc = desc, rarity = rarity, weight = weight, isCurse = false, maxStack = maxStack });
        }

        // 某条祝福的叠加上限（找不到视为 1）
        public static int MaxStackOf(string id)
        {
            var d = Get(id);
            return d != null && d.maxStack > 0 ? d.maxStack : 1;
        }

        // 重载保留：祝福可无限叠加（同种再抽到也有用 → 层数 +1），不再需要避开已持有 / 已满层的
        public static BlessingDef RollBlessing(System.Random rng, PlayerStats owner)
        {
            return RollBlessing(rng);
        }

        // 抽取一个非诅咒祝福（可重复叠加）
        public static BlessingDef RollBlessing(System.Random rng)
        {
            float total = 0f;
            foreach (var b in All) if (!b.isCurse) total += b.weight;
            float roll = (float)rng.NextDouble() * total;
            foreach (var b in All)
            {
                if (b.isCurse) continue;
                roll -= b.weight;
                if (roll <= 0f) return b;
            }
            return All[0];
        }

        // 满 8 种后「替换已有祝福」专用：只抽未持有的祝福（按权重）；18 种全持有则返回 null
        public static BlessingDef RollNewBlessing(System.Random rng, PlayerStats owner)
        {
            float total = 0f;
            foreach (var b in All)
                if (!b.isCurse && (owner == null || owner.GetLevel(b.id) <= 0)) total += b.weight;
            if (total <= 0f) return null;
            float roll = (float)rng.NextDouble() * total;
            foreach (var b in All)
            {
                if (b.isCurse) continue;
                if (owner != null && owner.GetLevel(b.id) > 0) continue;
                roll -= b.weight;
                if (roll <= 0f) return b;
            }
            return null;
        }

        public static BlessingDef RollCurse(System.Random rng)
        {
            var curses = All.FindAll(b => b.isCurse);
            return curses[rng.Next(curses.Count)];
        }

        public static BlessingDef Get(string id)
        {
            return All.Find(b => b.id == id);
        }

        // 祝福/诅咒 id → 统一图标文件名（《角色面板祝福诅咒图标化改造说明》表5）
        // 掉落物 / 祝福门 / TAB 面板 / 悬停提示 全部走这一张表，避免各处图标对不上
        public static string IconName(string id)
        {
            switch (id)
            {
                case "sharp_arrow": return "buff_01_ruijian";
                case "quick_draw": return "buff_02_jifeng";
                case "big_arrow": return "buff_03_kuoda";
                case "magnet": return "buff_04_cixin";
                case "quick_step": return "buff_05_kuaibu";
                case "regen": return "buff_06_zaisheng";
                case "wealth": return "buff_07_caifu";
                case "lucky_gift": return "buff_08_xingyun";
                case "pierce": return "buff_09_pojia";
                case "rock_hp": return "buff_10_panshi";
                case "multishot": return "buff_11_duochong";
                case "crit": return "buff_12_zhiming";
                case "life_arrow": return "buff_13_yinxue";
                case "explosive": return "buff_14_baolie";
                case "glass_shield": return "buff_15_liuli";
                case "slow_time": return "buff_16_shiguang";
                case "arrow_echo": return "buff_17_huisheng";
                case "sober": return "buff_18_qingxing";
                case "wings": return "buff_19_huanghun";
                case "curse_blood": return "curse_01_xuenu";
                case "curse_break": return "curse_02_posui";
                case "curse_rage": return "curse_03_kuangbao";
                case "curse_shadow": return "curse_04_anying";
                default: return null;
            }
        }
    }
}
