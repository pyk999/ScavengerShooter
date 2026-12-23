// 全局配置：逻辑分辨率、波次、祝福等所有可调参数集中于此。
namespace Scavenger
{
    public static class GameConfig
    {
        // 逻辑分辨率（竖屏 540×960）
        public const float LogicW = 540f;
        public const float LogicH = 960f;

        // 玩家
        public const float PlayerMoveSpeed = 260f;
        public const float PlayerBaseHp = 100f;
        public const float PlayerBaseShield = 0f;
        public const float PlayerBaseFireInterval = 0.55f;
        public const float ArrowSpeed = 1000f;  // 文档：1000 像素/秒，满屏约 0.8 秒
        public const float BaseDamage = 10f;
        public const float BaseCritChance = 0.05f;
        public const float BaseCritMult = 1.8f;
        public const float BaseLifeSteal = 0f;
        public const float BasePierce = 0f;
        public const float BaseMultishot = 1f;
        public const float MagnetRadius = 90f;

        // 敌人
        public const float EnemyContactDamage = 12f;

        // 波次
        public const float WaveEnemyBase = 8f;
        public const float WaveEnemyPerWave = 2f;
        public const float WaveEnemyCap = 15f;  // 同屏敌人上限（降低骨骼动画负担，保证流畅）

        // 祝福门：每 3 波一次，每 5 波 Boss
        public const int BlessGateEveryWave = 3;
        public const int BossEveryWave = 5;
        public const int WavesPerLevel = 20;   // 每关 20 波
        public const int LevelCount = 5;       // 共 5 关

        // 掉落概率（祝福/诅咒再降低，金币经验为主）
        public const float CoinChance = 0.50f;
        public const float BlessingChance = 0.08f;
        public const float CurseChance = 0.03f;
        public const float HealChance = 0.06f;
        public const float XpChance = 0.33f; // 剩余 33% 经验

        // 祝福 / 诅咒 的新规则（2026-12 调整）
        public const int MaxBlessingKinds = 8;   // 最多同时持有 8 种不同祝福（同种可叠层）
        public const int MaxCurseCount = 4;       // 身上诅咒达到 4 个后不再生成新的诅咒
        public const int BlessingDropEveryWaves = 2; // 每 2 波最多掉落 1 个祝福

        // 持久化金币（局外养成商店使用，跨局累计）
        public static int GetTotalCoins()
        {
            return UserPrefs.GetInt("TotalCoins", 0);   // 按当前登录账号读取（管理员 = 无限金币）
        }
        public static void SetTotalCoins(int v)
        {
            UserPrefs.SetInt("TotalCoins", v);
        }
        public static void AddTotalCoins(int delta)
        {
            SetTotalCoins(GetTotalCoins() + delta);
        }
    }
}
