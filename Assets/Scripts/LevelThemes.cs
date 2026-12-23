// 5 关主题背景（对齐设计说明书）：每关独立配色，第四关「幽晦深窟」为黑暗冷调关卡。
// 关卡由波次决定：每 5 波 = 1 关。
using UnityEngine;

namespace Scavenger
{
    public struct LevelTheme
    {
        public string name;
        public string bossName;
        public Color bgTop;      // 背景渐变顶部
        public Color bgBottom;   // 背景渐变底部
        public Color road;       // 石板道
        public Color roadEdge;   // 石板道描边
        public Color tree;       // 装饰主色
        public Color rock;       // 岩石/第二装饰色
        public Color firefly;    // 氛围光点/粒子
        public bool dark;        // 是否黑暗风
    }

    public static class LevelThemes
    {
        // 5 关（对齐设计说明书表5）
        public static readonly LevelTheme[] All = new LevelTheme[]
        {
            // 第 1 关：雾隐山道 —— 暖秋森林，暖黄与土棕
            new LevelTheme {
                name = "雾隐山道", bossName = "山道巨兽",
                bgTop = new Color(0.95f, 0.86f, 0.66f), bgBottom = new Color(0.82f, 0.70f, 0.48f),
                road = new Color(0.62f, 0.55f, 0.42f), roadEdge = new Color(0.46f, 0.40f, 0.30f),
                tree = new Color(0.75f, 0.55f, 0.25f), rock = new Color(0.55f, 0.50f, 0.42f), firefly = new Color(1f, 0.85f, 0.45f),
                dark = false
            },
            // 第 2 关：灼阳戈壁 —— 荒漠日晒，暖橙与土黄
            new LevelTheme {
                name = "灼阳戈壁", bossName = "沙岩巨像",
                bgTop = new Color(1f, 0.78f, 0.55f), bgBottom = new Color(0.88f, 0.62f, 0.40f),
                road = new Color(0.82f, 0.68f, 0.48f), roadEdge = new Color(0.62f, 0.50f, 0.34f),
                tree = new Color(0.55f, 0.60f, 0.35f), rock = new Color(0.72f, 0.62f, 0.48f), firefly = new Color(1f, 0.92f, 0.6f),
                dark = false
            },
            // 第 3 关：暮焰古墟 —— 废弃村落残阳，暖红与暗红
            new LevelTheme {
                name = "暮焰古墟", bossName = "余烬领主",
                bgTop = new Color(0.78f, 0.42f, 0.36f), bgBottom = new Color(0.48f, 0.22f, 0.22f),
                road = new Color(0.42f, 0.32f, 0.30f), roadEdge = new Color(0.28f, 0.20f, 0.20f),
                tree = new Color(0.38f, 0.24f, 0.22f), rock = new Color(0.42f, 0.34f, 0.32f), firefly = new Color(1f, 0.55f, 0.3f),
                dark = false
            },
            // 第 4 关：幽晦深窟 —— 黑暗洞窟，冷青微光（唯一冷调/黑暗关卡）
            new LevelTheme {
                name = "幽晦深窟", bossName = "深渊窥伺者",
                bgTop = new Color(0.06f, 0.08f, 0.12f), bgBottom = new Color(0.04f, 0.05f, 0.09f),
                road = new Color(0.12f, 0.14f, 0.18f), roadEdge = new Color(0.05f, 0.06f, 0.09f),
                tree = new Color(0.10f, 0.16f, 0.20f), rock = new Color(0.14f, 0.18f, 0.24f), firefly = new Color(0.45f, 0.75f, 0.85f),
                dark = true
            },
            // 第 5 关：熔火圣殿 —— 火山神殿，高饱和暖红与金橙
            new LevelTheme {
                name = "熔火圣殿", bossName = "熔火圣殿主",
                bgTop = new Color(1f, 0.55f, 0.30f), bgBottom = new Color(0.60f, 0.18f, 0.16f),
                road = new Color(0.45f, 0.28f, 0.22f), roadEdge = new Color(0.30f, 0.16f, 0.14f),
                tree = new Color(0.60f, 0.35f, 0.22f), rock = new Color(0.55f, 0.30f, 0.20f), firefly = new Color(1f, 0.75f, 0.35f),
                dark = false
            },
        };

        public static LevelTheme ThemeForWave(int wave)
        {
            int level = Mathf.Clamp((wave - 1) / GameConfig.WavesPerLevel, 0, All.Length - 1);
            return All[level];
        }

        public static int LevelForWave(int wave)
        {
            return Mathf.Clamp((wave - 1) / GameConfig.WavesPerLevel + 1, 1, GameConfig.LevelCount);
        }
    }
}
