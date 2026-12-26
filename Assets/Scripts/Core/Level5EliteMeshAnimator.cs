// 第 5 关三只精英怪的无切割网格蒙皮动作：火山甲壳虫王 / 熔岩炎将 / 熔岩小鬼王
//   · 和「雾鬃巨狼」同一个思路：整张立绘一张连续 Mesh + 顶点权重，不切图、无拼接缝
//   · 甲壳虫王：4 条带爪的步足 + 前爪钳 交替屈伸
//   · 熔岩炎将：持剑臂/握拳臂的肩→肘→爪独立摆动（整把火焰剑随爪一起动），双腿、头点动、披风波动
//   · 熔岩小鬼王：火把爪/右爪摆动（火把随爪）、双腿、双翼扇动、头部点动、头顶火焰摇曳
using System.Collections.Generic;
using UnityEngine;

namespace Scavenger
{
    public class Level5EliteMeshAnimator : MonoBehaviour
    {
        // kind: 0=火山甲壳虫王(第5关第5波) 1=熔岩炎将(第10波) 2=熔岩小鬼王(第15波)
        public int kind;

        class Limb
        {
            public Vector2 S, K, P;
            public float sigma = 6.5f;
            public float phase;
            public float upperAmp, lowerAmp;
            public float baseUpper, baseLower;
            public bool gateByY = true;
            public bool attackBoost = true;
            public bool hasProp;
            public Rect prop;      // 手中道具/大爪等需要跟下段一起动的额外权重区域（源图像素）
        }
        class Wave
        {
            public float x0, x1, y0, y1, ax, ay, speed, phase;
        }

        SpriteRenderer sr;
        BoneRig rig;
        MeshRenderer mr;
        Mesh mesh;
        Material mat;
        float ppu = 1f, texW = 163f, texH = 110f;
        Vector2 bmin, bsize;
        const int cols = 36, rows = 24;
        Vector3[] restLocal, verts;
        Vector2[] src;
        readonly List<Limb> limbs = new List<Limb>();
        readonly List<Wave> waves = new List<Wave>();
        Vector2 headPivot;
        float headAmp;
        bool hasHead;

        void Start()
        {
            sr = GetComponent<SpriteRenderer>();
            rig = GetComponentInParent<BoneRig>();
            if (sr == null || sr.sprite == null) { enabled = false; return; }
            var sp = sr.sprite;
            ppu = sp.pixelsPerUnit > 0.0001f ? sp.pixelsPerUnit : 1f;
            texW = sp.rect.width; texH = sp.rect.height;
            var b = sp.bounds; bmin = b.min; bsize = b.size;
            BuildDef();

            int nx = cols + 1, ny = rows + 1, n = nx * ny;
            restLocal = new Vector3[n]; src = new Vector2[n]; verts = new Vector3[n];
            for (int iy = 0; iy < ny; iy++)
            {
                float yn = iy / (float)rows;
                for (int ix = 0; ix < nx; ix++)
                {
                    float xn = ix / (float)cols;
                    int k = iy * nx + ix;
                    src[k] = new Vector2(xn * texW, (1f - yn) * texH);
                    var lp = new Vector3(bmin.x + xn * bsize.x, bmin.y + yn * bsize.y, 0f);
                    restLocal[k] = lp; verts[k] = lp;
                }
            }
            int[] tris = new int[cols * rows * 6]; int ti = 0;
            for (int iy = 0; iy < rows; iy++)
                for (int ix = 0; ix < cols; ix++)
                {
                    int a = iy * nx + ix, b2 = a + 1, c = a + nx, d = c + 1;
                    tris[ti++] = a; tris[ti++] = c; tris[ti++] = b2;
                    tris[ti++] = b2; tris[ti++] = c; tris[ti++] = d;
                }
            var uv = new Vector2[n];
            for (int iy = 0; iy < ny; iy++) for (int ix = 0; ix < nx; ix++) uv[iy * nx + ix] = new Vector2(ix / (float)cols, iy / (float)rows);

            var sh = Shader.Find("Sprites/Default");
            if (sh == null) { enabled = false; return; }
            mat = new Material(sh); mat.mainTexture = sp.texture; mat.color = sr.color;
            var go = new GameObject("l5_mesh");
            go.transform.SetParent(transform, false);
            mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat; mr.sortingOrder = sr.sortingOrder; mr.sortingLayerID = sr.sortingLayerID;
            var mf = go.AddComponent<MeshFilter>();
            mesh = new Mesh(); mesh.name = "L5EliteDeform"; mesh.vertices = verts; mesh.uv = uv; mesh.triangles = tris; mesh.RecalculateBounds();
            mf.sharedMesh = mesh;
            sr.enabled = false;   // mesh 负责显示，sr 仍给 Enemy/BoneRig 闪白配色与碰撞尺寸
            Deform(0f);
        }

        void AddLimb(Vector2 s, Vector2 k, Vector2 p, float sigma, float phase, float upperAmp, float lowerAmp, bool prop = false, Rect propRect = default(Rect), bool gateByY = true, float baseUpper = 0f, float baseLower = 0f)
        {
            limbs.Add(new Limb { S = s, K = k, P = p, sigma = sigma, phase = phase, upperAmp = upperAmp, lowerAmp = lowerAmp, hasProp = prop, prop = propRect, gateByY = gateByY, baseUpper = baseUpper, baseLower = baseLower });
        }
        void AddLeg(float sx, float sy, float kx, float ky, float px, float py, float sigma, float phase, float up, float low)
        {
            AddLimb(new Vector2(sx, sy), new Vector2(kx, ky), new Vector2(px, py), sigma, phase, up, low);
        }

        void BuildDef()
        {
            limbs.Clear(); waves.Clear(); hasHead = false;
            if (kind == 0)   // 火山甲壳虫王 163×110
            {
                // 带爪步足：前左大爪、前右小钳、中腿、后腿、尾腿（髋→膝→爪尖）
                AddLeg(37, 78, 30, 87, 14, 96, 7.2f, 0f, 9f, 13f);
                AddLeg(45, 78, 47, 84, 42, 90, 4.8f, 0.9f, 11f, 16f);
                AddLeg(68, 78, 76, 91, 87, 104, 6.8f, Mathf.PI, 10f, 14f);
                AddLeg(102, 78, 112, 91, 124, 103, 6.8f, Mathf.PI * 0.5f, 9f, 13f);
                AddLeg(134, 78, 143, 87, 156, 97, 6.8f, Mathf.PI * 1.5f, 9f, 13f);
            }
            else if (kind == 1)   // 熔岩炎将 159×110
            {
                AddLimb(new Vector2(46, 56), new Vector2(37, 65), new Vector2(28, 73), 7.2f, 0f, 12f, 16f, true, new Rect(0, 34, 2, 80));          // 持剑臂：肩→肘→爪（火焰剑随爪）
                AddLimb(new Vector2(93, 55), new Vector2(104, 64), new Vector2(98, 75), 6.8f, Mathf.PI, 11f, 16f);                                   // 握拳臂
                AddLeg(56, 76, 55, 87, 48, 103, 6.8f, Mathf.PI, 9f, 14f);
                AddLeg(73, 76, 79, 88, 86, 103, 6.8f, 0f, 9f, 14f);
                headPivot = new Vector2(65, 45); headAmp = 2.4f; hasHead = true;
                waves.Add(new Wave { x0 = 80, x1 = 158, y0 = 52, y1 = 106, ax = 1.2f, ay = 1.0f, speed = 3.2f });
            }
            else if (kind == 2)   // 熔岩小鬼王 149×110
            {
                AddLimb(new Vector2(44, 56), new Vector2(34, 68), new Vector2(25, 78), 7.0f, 0f, 13f, 17f, true, new Rect(0, 31, 38, 93));             // 火把爪（火把随爪）
                AddLimb(new Vector2(74, 55), new Vector2(86, 64), new Vector2(100, 77), 6.8f, Mathf.PI, 12f, 16f);                                      // 右爪
                AddLeg(55, 80, 55, 94, 57, 108, 6.4f, Mathf.PI, 9f, 14f);
                AddLeg(72, 82, 80, 95, 88, 107, 6.4f, 0f, 9f, 14f);
                AddLimb(new Vector2(41, 37), new Vector2(24, 24), new Vector2(4, 14), 9.5f, 0f, 11f, 8f, false, default(Rect), false);                // 左翼
                AddLimb(new Vector2(98, 32), new Vector2(118, 20), new Vector2(145, 14), 9.5f, 0f, -11f, -8f, false, default(Rect), false);             // 右翼
                headPivot = new Vector2(55, 55); headAmp = 2.8f; hasHead = true;
                waves.Add(new Wave { x0 = 40, x1 = 82, y0 = 0, y1 = 36, ax = 1.2f, ay = 0.9f, speed = 5.0f });
            }
        }

        static float S01(float a, float b, float x) { float t = Mathf.Clamp01((x - a) / (b - a)); return t * t * (3f - 2f * t); }
        static float DistSeg(float x, float y, Vector2 a, Vector2 b)
        {
            float vx = b.x - a.x, vy = b.y - a.y, wx = x - a.x, wy = y - a.y;
            float len2 = vx * vx + vy * vy; float t = len2 > 1e-6f ? Mathf.Clamp01((wx * vx + wy * vy) / len2) : 0f;
            float dx = x - (a.x + vx * t), dy = y - (a.y + vy * t); return Mathf.Sqrt(dx * dx + dy * dy);
        }
        static Vector2 Rot(Vector2 v, Vector2 pivot, float deg)
        {
            float r = deg * Mathf.Deg2Rad, c = Mathf.Cos(r), s = Mathf.Sin(r);
            float x = v.x - pivot.x, y = v.y - pivot.y;
            return new Vector2(pivot.x + x * c - y * s, pivot.y + x * s + y * c);
        }
        static float RectMask(float x, float y, Rect r)
        {
            return S01(r.xMin - 5f, r.xMin + 5f, x) * (1f - S01(r.xMax - 5f, r.xMax + 5f, x)) * S01(r.yMin - 5f, r.yMin + 5f, y) * (1f - S01(r.yMax - 5f, r.yMax + 5f, y));
        }

        void Update()
        {
            Deform(Time.time);
            if (mat != null && sr != null) mat.color = sr.color;   // 同步受击闪白/红
        }

        void Deform(float t)
        {
            bool moving = rig != null && rig.IsMoving;
            float m = moving ? 1f : 0.22f;
            float gp = t * (moving ? 9.4f : 2.4f);
            float atk = 0f;
            if (rig != null && rig.attackTimer > 0f) atk = Mathf.Sin(Mathf.Clamp01(rig.attackTimer / 0.24f) * Mathf.PI);
            int nl = limbs.Count;
            float[] upper = new float[nl], lower = new float[nl];
            Vector2[] kneeCur = new Vector2[nl];
            for (int i = 0; i < nl; i++)
            {
                var L = limbs[i];
                // 温和幅度（×0.62）：腿/爪在平面里摆动，身体不会被拉得夸张
                upper[i] = L.baseUpper + Mathf.Sin(gp + L.phase) * L.upperAmp * 0.62f * m;
                lower[i] = L.baseLower + Mathf.Sin(gp + L.phase - 0.8f) * L.lowerAmp * 0.62f * m;
                if (atk > 0f && L.attackBoost) { upper[i] -= atk * L.upperAmp * 0.56f; lower[i] -= atk * L.lowerAmp * 0.56f; }
                kneeCur[i] = Rot(L.K, L.S, upper[i]);
            }
            float headAngle = hasHead ? (Mathf.Sin(gp * 0.5f + 0.4f) * headAmp * 0.72f * m + (moving ? 0f : Mathf.Sin(t * 1.4f) * headAmp * 0.35f) - atk * 3.5f) : 0f;

            int n = src.Length;
            for (int k = 0; k < n; k++)
            {
                Vector2 v = src[k]; float x = v.x, y = v.y;
                Vector2 disp = Vector2.zero; float wsum = 0f; float limbW = 0f;
                for (int i = 0; i < nl; i++)
                {
                    var L = limbs[i];
                    float d = Mathf.Min(DistSeg(x, y, L.S, L.K), DistSeg(x, y, L.K, L.P));
                    // 【修复轮廓不动】对四肢/爪用「平顶权重」：从关节轴到外轮廓距离在 inner 内权重=1，
                    // 保证腿/爪/最外侧描边整块做平面摆动；旧的高斯衰减让外轮廓权重几乎为0→内部飘、轮廓不动。
                    float g;
                    if (L.gateByY)
                    {
                        float Rout = L.sigma * 2.3f;
                        g = (1f - S01(Rout * 0.66f, Rout, d)) * S01(L.S.y - 9f, L.S.y + 2f, y);
                    }
                    else g = Mathf.Exp(-(d * d) / (2f * L.sigma * L.sigma));   // 翅膀保持平滑衰减
                    float wProp = L.hasProp ? RectMask(x, y, L.prop) : 0f;
                    float wLeg = g;
                    if (wLeg + wProp < 0.0008f) continue;
                    float tLow = S01(L.K.y - 4f, L.K.y + 4f, y);
                    float wU = wLeg * (1f - tLow);
                    float wL = wLeg * tLow + wProp;
                    if (wU > 0.0001f) { var q = Rot(v, L.S, upper[i]); disp += (q - v) * wU; wsum += wU; limbW += wU; }
                    if (wL > 0.0001f)
                    {
                        Vector2 pAfter = Rot(v, L.S, upper[i]);
                        var q = Rot(pAfter, kneeCur[i], lower[i]);
                        disp += (q - v) * wL; wsum += wL; limbW += wL;
                    }
                }

                // 头：按不同精灵的头/角范围设平滑门限
                if (hasHead)
                {
                    float gate = 0f;
                    if (kind == 1) gate = S01(35f, 48f, x) * (1f - S01(84f, 98f, x)) * (1f - S01(50f, 64f, y));
                    else gate = S01(28f, 40f, x) * (1f - S01(78f, 90f, x)) * (1f - S01(60f, 72f, y));
                    float wH = gate * Mathf.Clamp01(1f - limbW);
                    if (wH > 0.0005f) { var q = Rot(v, headPivot, headAngle); disp += (q - v) * wH; wsum += wH; }
                }

                // 披风/头顶火焰的次级波动（只加柔和位移）
                for (int wi = 0; wi < waves.Count; wi++)
                {
                    var W = waves[wi];
                    float w = S01(W.x0 - 6f, W.x0 + 6f, x) * (1f - S01(W.x1 - 6f, W.x1 + 6f, x)) * S01(W.y0 - 6f, W.y0 + 6f, y) * (1f - S01(W.y1 - 6f, W.y1 + 6f, y));
                    if (w < 0.001f) continue;
                    disp += new Vector2(Mathf.Sin(t * W.speed + x * 0.14f + W.phase) * W.ax * 0.7f, Mathf.Sin(t * W.speed * 1.13f + x * 0.11f + y * 0.05f + W.phase) * W.ay * 0.7f) * w;
                }

                float inv = 1f / Mathf.Max(1f, wsum);
                Vector2 fin = v + disp * inv;
                verts[k] = restLocal[k] + new Vector3((fin.x - v.x) / ppu, -(fin.y - v.y) / ppu, 0f);
            }
            if (mesh != null) { mesh.vertices = verts; mesh.RecalculateBounds(); }
        }

        void OnDestroy()
        {
            if (mesh != null) Destroy(mesh);
            if (mat != null) Destroy(mat);
        }
    }
}
