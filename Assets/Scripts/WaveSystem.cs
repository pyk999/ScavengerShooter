// 波次系统：敌人分波刷新、每 3 波祝福门、每 5 波 Boss、难度曲线。
using UnityEngine;

namespace Scavenger
{
    public class WaveSystem
    {
        public int wave = 0;
        public int enemiesAlive;
        public int enemiesTotal;
        public int spawned;
        public float spawnTimer;
        public float spawnInterval = 0.8f;
        public bool waveActive;
        public bool bossAlive;
        public float stallTimer;  // 卡死保护计时
        float countMismatchTimer;  // enemiesAlive 与实际存活数不一致的持续时间

        public void StartWave(int w)
        {
            wave = w;
            bool boss = (w % GameConfig.BossEveryWave) == 0;
            enemiesTotal = boss ? 1 : Mathf.CeilToInt(GameConfig.WaveEnemyBase + (w - 1) * GameConfig.WaveEnemyPerWave);
            enemiesTotal = boss ? 1 : Mathf.Min(enemiesTotal, (int)GameConfig.WaveEnemyCap);
            enemiesAlive = 0;
            spawned = 0;
            spawnTimer = 0f;
            stallTimer = 0f;
            countMismatchTimer = 0f;
            spawnInterval = boss ? 0.01f : Mathf.Max(0.25f, 0.8f - w * 0.02f);
            waveActive = true;
            bossAlive = false;
            Game.Instance.Notify(boss ? "⚠ Boss 来袭！" : "第 " + w + " 波来袭");
            Game.Instance.sfx.Play(boss ? Game.Instance.sfx.boss : Game.Instance.sfx.wave);
            Game.Instance.OnWaveStarted();
        }

        public void Tick(float dt)
        {
            if (!waveActive) return;
            // 计数自检：enemiesAlive 应与场上实际存活的敌人数一致；不一致持续 0.6 秒就按实际数校正，
            // 避免漏记 / 多记后出现「计数还有怪但场上没怪，也不再刷怪」的卡死。
            if (Game.Instance != null && Game.Instance.activeEnemies != null)
            {
                int actual = 0;
                for (int i = 0; i < Game.Instance.activeEnemies.Count; i++)
                {
                    var ae = Game.Instance.activeEnemies[i];
                    if (ae != null && ae.gameObject.activeSelf) actual++;
                }
                if (actual != enemiesAlive)
                {
                    countMismatchTimer += dt;
                    if (countMismatchTimer > 0.6f) { enemiesAlive = actual; countMismatchTimer = 0f; }
                }
                else countMismatchTimer = 0f;
            }
            if (spawned < enemiesTotal)
            {
                spawnTimer -= dt;
                if (spawnTimer <= 0f)
                {
                    spawnTimer = spawnInterval;
                    SpawnEnemy();
                }
                // 卡死保护：30 秒仍未刷满（生成异常等），强制重置本波重新刷
                stallTimer += dt;
                if (stallTimer > 30f && enemiesAlive == 0)
                {
                    spawned = 0;
                    enemiesAlive = 0;
                    stallTimer = 0f;
                    Game.Instance.Notify("波次重置");
                }
            }
            else if (enemiesAlive <= 0 && !bossAlive)
            {
                // 本波清空
                waveActive = false;
                stallTimer = 0f;
                Game.Instance.OnWaveCleared();
            }
        }

        void SpawnEnemy()
        {
            bool boss = (wave % GameConfig.BossEveryWave) == 0;
            EnemyType t;
            if (boss)
            {
                // 每关第 20 波是关底大 Boss（原 boss_Lx 贴图）；其余每 5 波（5/10/15）是精英小 Boss（mini_xx）
                bool levelEnd = (wave % GameConfig.WavesPerLevel) == 0;
                t = levelEnd ? EnemyType.Boss : EnemyType.MiniBoss;
            }
            else
            {
                // 按波次解锁类型
                float r = (float)Game.Instance.rng.NextDouble();
                if (wave >= 4 && r < 0.15f) t = EnemyType.Shaman;
                else if (wave >= 3 && r < 0.35f) t = EnemyType.Heavy;
                else if (wave >= 2 && r < 0.55f) t = EnemyType.Charger;
                else t = EnemyType.Grunt;
            }

            Vector2 pos = Game.Instance.RandomSpawnPos();
            Game.Instance.SpawnEnemy(t, pos, wave);
            spawned++;
            enemiesAlive++;
            if (boss) bossAlive = true;
        }
    }
}
