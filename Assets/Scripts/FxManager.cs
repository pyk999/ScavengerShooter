// 特效系统：14 件像素特效，对象池 + 代码补间动画（缩放/透明度），不参与碰撞。
// 触发映射见设计文档 3.6 节；爆开类 Additive，血雾/迷雾/残影 Normal 半透。
using System.Collections.Generic;
using UnityEngine;

namespace Scavenger
{
    public class FxInstance
    {
        public GameObject go;
        public SpriteRenderer sr;
        public float life;
        public float maxLife;
        public float startScale, endScale;
        public float startAlpha, endAlpha;
        public Vector2 velocity;   // 位移速度（死亡碎点上移等）
        public bool additive;
        public bool rotateToDir;
        public Vector2 dir;
    }

    public class FxManager
    {
        public static float Density = 1f;   // 画质档位控制拖尾/残影密度：高1.0 中0.6 低0.25
        static int densityTick;
        readonly Transform parent;
        readonly Dictionary<string, List<FxInstance>> pools = new Dictionary<string, List<FxInstance>>();
        readonly Dictionary<string, Sprite> spriteCache = new Dictionary<string, Sprite>();
        readonly List<FxInstance> active = new List<FxInstance>();

        public FxManager(Transform root)
        {
            parent = root;
        }

        Sprite GetSprite(string key)
        {
            if (spriteCache.TryGetValue(key, out var s) && s != null) return s;
            var tex = Resources.Load<Texture2D>($"Sprites/fx/{key}");
            if (tex == null) return null;
            // 注意：本游戏 1 世界单位 = 1 屏幕像素（相机 orthographicSize=480）。
            // 之前用 PPU=100 → 64px 的贴图只有 0.64 世界单位（不到 1 个像素）→ 特效实际看不见。
            // 改成按 64px 显示：pixelsPerUnit = tex.width / 64。
            s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), tex.width / 64f);
            spriteCache[key] = s;
            return s;
        }

        // 供其它组件取用同一套像素特效贴图（例如梅的火区底图）
        public Sprite SpriteByKey(string key) { return GetSprite(key); }

        FxInstance GetFromPool(string key)
        {
            if (!pools.TryGetValue(key, out var list)) { list = new List<FxInstance>(); pools[key] = list; }
            if (list.Count > 0)
            {
                var inst = list[list.Count - 1];
                list.RemoveAt(list.Count - 1);
                inst.go.SetActive(true);
                return inst;
            }
            // 新建实例
            var go = new GameObject("Fx_" + key);
            go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            var sp = GetSprite(key);
            if (sp != null) sr.sprite = sp;
            sr.sortingOrder = 12; // 特效层：玩家/怪物之上，HUD 之下
            var inst2 = new FxInstance { go = go, sr = sr };
            return inst2;
        }

        void Release(FxInstance inst)
        {
            inst.go.SetActive(false);
            if (!pools.TryGetValue(inst.go.name, out var list))
            {
                list = new List<FxInstance>();
                pools[inst.go.name] = list;
            }
            list.Add(inst);
        }

        // 通用爆开类：缩放 startScale→endScale，alpha 满→0，可选位移
        public void SpawnBurst(string key, Vector2 pos, float startScale, float endScale, float duration, bool additive, Vector2? vel = null)
        {
            var inst = GetFromPool(key);
            inst.go.name = key;
            inst.go.transform.position = pos;
            inst.go.transform.localScale = Vector3.one * startScale;
            inst.life = duration;
            inst.maxLife = duration;
            inst.startScale = startScale;
            inst.endScale = endScale;
            inst.startAlpha = 1f;
            inst.endAlpha = 0f;
            inst.velocity = vel ?? Vector2.zero;
            inst.additive = additive;
            inst.rotateToDir = false;
            SetBlend(inst.sr, additive);
            inst.sr.color = new Color(1, 1, 1, 1);
            active.Add(inst);
        }

        // 残影类：缩放 1→0.8 淡出，可随方向旋转
        public void SpawnGhost(string key, Vector2 pos, Vector2 dir, float duration, bool additive = false, float alpha = 0.9f)
        {
            // 低/中画质减少箭矢拖尾、回响/穿透残影的数量（高画质 100%）
            if (Density < 0.999f && (key == "fx_arrow_trail" || key == "fx_echo_ghost" || key == "fx_pierce_ghost"))
            {
                densityTick++;
                if ((densityTick % 100) >= Mathf.RoundToInt(Density * 100f)) return;
            }
            var inst = GetFromPool(key);
            inst.go.name = key;
            inst.go.transform.position = pos;
            inst.go.transform.localScale = Vector3.one;
            inst.life = duration;
            inst.maxLife = duration;
            inst.startScale = 1f;
            inst.endScale = 0.8f;
            inst.startAlpha = alpha;
            inst.endAlpha = 0f;
            inst.velocity = Vector2.zero;
            inst.additive = additive;
            inst.rotateToDir = true;
            inst.dir = dir;
            SetBlend(inst.sr, additive);
            inst.sr.color = new Color(1, 1, 1, alpha);
            inst.go.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
            active.Add(inst);
        }

        // 受击闪白（怪物身上，短促）
        public void SpawnHitFlash(string key, Vector2 pos, float duration)
        {
            var inst = GetFromPool(key);
            inst.go.name = key;
            inst.go.transform.position = pos;
            inst.go.transform.localScale = Vector3.one;
            inst.life = duration;
            inst.maxLife = duration;
            inst.startScale = 1f;
            inst.endScale = 1f;
            inst.startAlpha = 0.7f;
            inst.endAlpha = 0f;
            inst.velocity = Vector2.zero;
            inst.additive = false;
            inst.rotateToDir = false;
            SetBlend(inst.sr, false);
            inst.sr.color = new Color(1, 1, 1, 0.7f);
            active.Add(inst);
        }

        // 死亡消散：碎点上移 8px + 淡出
        public void SpawnDeath(string key, Vector2 pos)
        {
            var inst = GetFromPool(key);
            inst.go.name = key;
            inst.go.transform.position = pos;
            inst.go.transform.localScale = Vector3.one;
            inst.life = 0.4f;
            inst.maxLife = 0.4f;
            inst.startScale = 1f;
            inst.endScale = 1.1f;
            inst.startAlpha = 0.78f;
            inst.endAlpha = 0f;
            inst.velocity = new Vector2(0, 20f); // 碎点上移 8px/0.4s ≈ 20px/s
            inst.additive = false;
            inst.rotateToDir = false;
            SetBlend(inst.sr, false);
            inst.sr.color = new Color(1, 1, 1, 0.78f);
            active.Add(inst);
        }

        // 出生迷雾 / 持续类
        public void SpawnMist(string key, Vector2 pos, float duration, bool additive = false)
        {
            var inst = GetFromPool(key);
            inst.go.name = key;
            inst.go.transform.position = pos;
            inst.go.transform.localScale = Vector3.one;
            inst.life = duration;
            inst.maxLife = duration;
            inst.startScale = 1f;
            inst.endScale = 1.15f;
            inst.startAlpha = 0.8f;
            inst.endAlpha = 0f;
            inst.velocity = Vector2.zero;
            inst.additive = additive;
            inst.rotateToDir = false;
            SetBlend(inst.sr, additive);
            inst.sr.color = new Color(1, 1, 1, 0.8f);
            active.Add(inst);
        }

        // Additive 混合材质（Resources/Shaders/SpriteAdditive：Blend One One），只建一次共用
        static Material additiveMat;
        static Material GetAdditiveMaterial()
        {
            if (additiveMat != null) return additiveMat;
            var sh = Resources.Load<Shader>("Shaders/SpriteAdditive");
            if (sh == null) return null;
            additiveMat = new Material(sh);
            additiveMat.name = "SpriteAdditive(runtime)";
            return additiveMat;
        }

        static void SetBlend(SpriteRenderer sr, bool additive)
        {
            if (sr == null) return;
            if (additive)
            {
                // 火花 / 爆炸 / 星爆 / 冰雾 / 火焰烟焰 → Additive
                var m = GetAdditiveMaterial();
                if (m != null) { sr.sharedMaterial = m; return; }
            }
            // 血溅 / 迷雾 / 残影 / 闪白 → 默认 Sprites/Default（Normal 半透）
            sr.sharedMaterial = null;
        }

        public void Tick(float dt)
        {
            for (int i = active.Count - 1; i >= 0; i--)
            {
                var inst = active[i];
                inst.life -= dt;
                if (inst.life <= 0f)
                {
                    Release(inst);
                    active.RemoveAt(i);
                    continue;
                }
                float t = 1f - inst.life / inst.maxLife; // 0→1
                float scale = Mathf.Lerp(inst.startScale, inst.endScale, t);
                inst.go.transform.localScale = Vector3.one * scale;
                float alpha = Mathf.Lerp(inst.startAlpha, inst.endAlpha, t);
                var c = inst.sr.color;
                c.a = Mathf.Clamp01(alpha);
                inst.sr.color = c;
                if (inst.velocity != Vector2.zero)
                    inst.go.transform.position += (Vector3)inst.velocity * dt;
            }
        }

        public void ClearAll()
        {
            foreach (var inst in active) Release(inst);
            active.Clear();
        }
    }
}
