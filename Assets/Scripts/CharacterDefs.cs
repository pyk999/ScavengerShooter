// 四名可玩角色定义（对齐设计说明书表3）：
// 岚（风之迅捷）、梅（焚蚀）、砚（铁壁）、影（暗影规避）。
// 每名角色含名称、主色、次色、专属被动参数。
using UnityEngine;

namespace Scavenger
{
    public enum CharacterId { Lan, Mei, Yan, Ying }

    public class CharacterDef
    {
        public CharacterId id;
        public string name;
        public string title;        // 称号/被动名
        public string passiveDesc;  // 被动描述
        public Color primary;       // 主色（衣服）
        public Color secondary;     // 次色（腰带/披风/弓）

        // 被动参数（乘区字段默认 1.0，加区字段默认 0）
        public float moveSpeedBonus;   // 岚：+12% 移速
        public float maxHpMult = 1.0f;  // 梅：-15% 生命
        public float damageReduce;      // 砚：-20% 受伤
        public float shieldBonus;       // 砚：+30% 护盾上限
        public float atkSpeedBonus;     // 砚：-10% 攻速
        public float dodgeChance;       // 影：30% 闪避
        public float curseDurMult = 1.0f; // 影：-40% 诅咒时长
        public bool shieldDisabled;     // 影：护盾上限归零
        public bool burnOnHit;          // 梅：箭矢附加燃烧

        // 燃烧参数（梅）
        public float burnDps;
        public float burnDuration;

        // 主动技能（按 Shift 释放）：每个角色一套动作模块 + 冷却
        public string skillName;
        public string skillDesc;
        public float skillCooldown;

        public static readonly CharacterDef[] All = new CharacterDef[]
        {
            new CharacterDef {
                id = CharacterId.Lan, name = "岚", title = "风之迅捷",
                passiveDesc = "基础移速 +12%；祝福门 20% 概率多 1 个选项",
                primary = new Color(0.25f, 0.62f, 1.0f), secondary = new Color(0.85f, 0.94f, 1.0f),
                moveSpeedBonus = 0.12f,
                skillName = "疾风步", skillDesc = "Shift：朝移动方向瞬步冲刺，冲刺中无敌", skillCooldown = 4.5f,
            },
            new CharacterDef {
                id = CharacterId.Mei, name = "梅", title = "焚蚀",
                passiveDesc = "箭矢附加燃烧伤害；自身最大生命 −15%",
                primary = new Color(0.90f, 0.34f, 0.26f), secondary = new Color(1.0f, 0.60f, 0.30f),
                maxHpMult = 0.85f, burnOnHit = true, burnDps = 6f, burnDuration = 3f,
                skillName = "烈焰冲刺", skillDesc = "Shift：冲刺并沿路留下灼烧敌人的火焰", skillCooldown = 6.5f,
            },
            new CharacterDef {
                id = CharacterId.Yan, name = "砚", title = "铁壁",
                passiveDesc = "受到伤害 −20%；护盾上限 +30%；攻速 −10%",
                primary = new Color(0.45f, 0.58f, 0.55f), secondary = new Color(0.30f, 0.40f, 0.38f),
                damageReduce = 0.20f, shieldBonus = 0.30f, atkSpeedBonus = -0.10f,
                skillName = "磐石壁垒", skillDesc = "Shift：1.2 秒内减伤 60%，并震退周围敌人", skillCooldown = 8f,
            },
            new CharacterDef {
                id = CharacterId.Ying, name = "影", title = "暗影规避",
                passiveDesc = "30% 概率闪避；诅咒时长 −40%；护盾上限归零",
                primary = new Color(0.30f, 0.28f, 0.38f), secondary = new Color(0.55f, 0.35f, 0.60f),
                dodgeChance = 0.30f, curseDurMult = 0.60f, shieldDisabled = true,
                skillName = "影遁", skillDesc = "Shift：朝移动方向瞬移 170 格，瞬移后短暂无敌", skillCooldown = 5.5f,
            },
        };

        public static CharacterDef Get(CharacterId id)
        {
            foreach (var c in All) if (c.id == id) return c;
            return All[0];
        }
    }
}
