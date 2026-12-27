// 画质档位真正可见的差异：环境光尘 / 星屑（高=42 颗、中=16 颗、低=0 颗）
// 在设置页切换画质时立即重建；在战斗与主菜单背景下都可见，位于世界层之上、屏幕 UI 之下。
using System.Collections.Generic;
using UnityEngine;

namespace Scavenger
{
    public class QualityAmbient : MonoBehaviour
    {
        static QualityAmbient inst;
        public static void ForceRefresh() { if (inst != null) inst.lastTier = -999; }
        struct Mote { public Transform t; public SpriteRenderer sr; public Vector2 pos, vel; public float phase, alpha; public Color col; }
        readonly List<Mote> motes = new List<Mote>();
        Sprite dot;
        int lastTier = -999;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (inst != null) return;
            var go = new GameObject("QualityAmbient");
            inst = go.AddComponent<QualityAmbient>();
            DontDestroyOnLoad(go);
        }

        void Awake()
        {
            dot = Gfx.Circle(3, Color.white);
        }

        void Update()
        {
            int tier = GameSettings.QualityTier;
            if (tier != lastTier) Rebuild(tier);
            var cam = Camera.main;
            if (cam == null || motes.Count == 0) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            float halfH = cam.orthographicSize + 18f;
            float halfW = cam.orthographicSize * cam.aspect + 18f;
            float t = Time.unscaledTime;
            for (int i = 0; i < motes.Count; i++)
            {
                var m = motes[i];
                if (!m.t.gameObject.activeSelf) continue;
                m.pos += m.vel * dt + new Vector2(Mathf.Sin(t * 0.6f + m.phase) * 4f, 0f) * dt;
                if (m.pos.y > halfH) { m.pos.y = -halfH; m.pos.x = Random.Range(-halfW, halfW); }
                if (m.pos.x > halfW) m.pos.x = -halfW; else if (m.pos.x < -halfW) m.pos.x = halfW;
                m.t.position = (Vector2)cam.transform.position + m.pos;
                float tw = 0.55f + 0.45f * Mathf.Sin(t * 1.4f + m.phase * 2f);
                var c = m.col; c.a = m.alpha * tw; m.sr.color = c;
                motes[i] = m;
            }
        }

        void Rebuild(int tier)
        {
            lastTier = tier;
            int count = tier == 2 ? 42 : tier == 1 ? 16 : 0;
            while (motes.Count < count)
            {
                var go = new GameObject("QAmbientMote");
                go.transform.SetParent(transform, false);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = dot; sr.sortingOrder = 16;   // 在怪物/特效之上，但 Canvas UI 仍是屏幕最上层
                var cam = Camera.main;
                float hw = cam != null ? cam.orthographicSize * cam.aspect + 18f : 720f;
                float hh = cam != null ? cam.orthographicSize + 18f : 498f;
                Color col = Random.value < 0.28f ? new Color(0.78f, 0.90f, 1f, 1f) : new Color(1f, 0.82f, 0.45f, 1f);
                float size = tier == 2 ? Random.Range(1.5f, 3.8f) : Random.Range(1.2f, 2.6f);
                go.transform.localScale = Vector3.one * size;
                motes.Add(new Mote
                {
                    t = go.transform, sr = sr,
                    pos = new Vector2(Random.Range(-hw, hw), Random.Range(-hh, hh)),
                    vel = new Vector2(Random.Range(-5f, 5f), Random.Range(7f, 22f)),
                    phase = Random.Range(0f, 6.28f),
                    alpha = tier == 2 ? 0.72f : 0.48f,
                    col = col
                });
            }
            for (int i = 0; i < motes.Count; i++)
            {
                var m = motes[i];
                m.t.gameObject.SetActive(i < count);
                motes[i] = m;
            }
        }
    }
}
