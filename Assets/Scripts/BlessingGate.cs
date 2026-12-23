// 双卷轴祝福门：每 3 波暂停，走位 + 空格/1/2 选择，含稀有/诅咒权重。
// 双人模式：两名玩家各自独立选择。
using UnityEngine;
using System.Collections.Generic;

namespace Scavenger
{
    public class BlessingGate
    {
        public bool active;
        public BlessingDef left, right;
        public Vector2 gatePos;
        public float timeScale;

        public void Open(System.Random rng)
        {
            Open(rng, null);
        }

        // owner：本地玩家属性。Roll 时避开已叠满的祝福，避免出现「选了也没用」的选项。
        public void Open(System.Random rng, PlayerStats owner)
        {
            active = true;
            gatePos = new Vector2(0f, 60f);
            // 已集满 8 种祝福：两张卷轴只出「已持有的祝福」→ 选择即叠层；
            // 想换新构筑用祝福门上的「替换已有祝福」按钮（每局限 3 次，由 Game.GateReplace 处理）。
            if (owner != null && owner.OwnedBlessingKinds() >= GameConfig.MaxBlessingKinds)
            {
                left = RollOwned(rng, owner, null);
                right = RollOwned(rng, owner, left != null ? left.id : null);
                return;
            }
            left = BlessingLibrary.RollBlessing(rng, owner);
            // 第二卷轴：60% 再随机祝福，30% 稀有，10% 诅咒
            float r = (float)rng.NextDouble();
            if (r < 0.6f) right = BlessingLibrary.RollBlessing(rng, owner);
            else if (r < 0.9f)
            {
                int tries = 0;
                do { right = BlessingLibrary.RollBlessing(rng, owner); }
                while (right.rarity == BlessingRarity.Common && ++tries < 30);
            }
            else
            {
                // 诅咒满 4 个之后就不再出现诅咒卷轴（改为按稀有祝福处理）
                if (owner != null && owner.curses != null && owner.curses.Count >= GameConfig.MaxCurseCount)
                {
                    int tries2 = 0;
                    do { right = BlessingLibrary.RollBlessing(rng, owner); }
                    while (right.rarity == BlessingRarity.Common && ++tries2 < 30);
                }
                else right = BlessingLibrary.RollCurse(rng);
            }
        }

        // 从已持有祝福里随机抽一张（优先避开另一张卷轴已经给出的；只有一种时允许相同）
        static BlessingDef RollOwned(System.Random rng, PlayerStats owner, string excludeId)
        {
            var ids = owner.OwnedBlessingIds();
            if (ids.Count == 0) return BlessingLibrary.RollBlessing(rng);
            var pool = new List<string>();
            foreach (var id in ids) if (id != excludeId) pool.Add(id);
            if (pool.Count == 0) pool = ids;
            return BlessingLibrary.Get(pool[rng.Next(pool.Count)]);
        }

        public void Close()
        {
            active = false;
        }
    }
}
