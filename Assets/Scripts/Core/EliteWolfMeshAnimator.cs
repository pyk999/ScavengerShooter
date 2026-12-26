// 精英怪「雾鬃巨狼」的无切割动作模块：单张立绘 + 网格顶点蒙皮（线性混合蒙皮 LBS）
//   · 不切图、不用多张部件；整张 mini_01_wolf.png 生成 36×24 的顶点网格，一个 MeshRenderer 连续渲染
//   · 权重场在关节处平滑过渡：前/后腿的肩→肘→爪、颈部→头、下颌、尾巴、耳朵绒毛都有各自权重
//   · 肘/膝随奔跑相位交替屈伸；头随步伐点动；攻击时张嘴（jaw）+ 前爪前探；耳朵/鬃毛有次级抖动；尾巴摆动
//   · 原 SpriteRenderer 保留（enabled=false）给 BoneRig/Enemy 做闪白配色；材质颜色每帧跟随 sr.color
using System.Collections.Generic;
using UnityEngine;

namespace Scavenger
{
    public class EliteWolfMeshAnimator : MonoBehaviour
    {
        class Leg
        {
            public Vector2 S, K, P;
            public float sigma = 6.8f;
            public float upper, lower;
        }

        SpriteRenderer sr;
        BoneRig rig;
        MeshRenderer mr;
        Mesh mesh;
        Material mat;
        Texture2D tex;
        float ppu = 1f, texW = 162f, texH = 110f;
        Vector2 bmin, bsize;
        int cols = 36, rows = 24;
        Vector3[] restLocal;
        Vector2[] src, vertsXY;
        Vector3[] verts;
        readonly List<Leg> legs = new List<Leg>();
        const float NX = 105f, NY = 45f;          // 颈部（头转动枢轴）
        const float JX = 126f, JY = 57f;          // 下颌铰点
        const float TX = 42f, TY = 48f;           // 尾根
        float headAngle, jawAngle, tailAngle;

        void Start()
        {
            sr = GetComponent<SpriteRenderer>();
            rig = GetComponentInParent<BoneRig>();
            if (sr == null || sr.sprite == null) { enabled = false; return; }
            var sp = sr.sprite;
            tex = sp.texture;
            ppu = sp.pixelsPerUnit;
            if (ppu <= 0.0001f) ppu = 1f;
            texW = sp.rect.width; texH = sp.rect.height;
            var b = sp.bounds; bmin = b.min; bsize = b.size;

            // 四足骨骼：肩/髋 → 肘/膝 → 爪（源图像素坐标，左上原点）
            legs.Add(new Leg { S = new Vector2(91f, 62f), K = new Vector2(91f, 78f), P = new Vector2(98f, 98f), sigma = 6.8f });   // 近侧前腿
            legs.Add(new Leg { S = new Vector2(109f, 62f), K = new Vector2(126f, 68f), P = new Vector2(146f, 93f), sigma = 6.8f }); // 远侧前腿（伸爪）
            legs.Add(new Leg { S = new Vector2(47f, 66f), K = new Vector2(34f, 80f), P = new Vector2(27f, 96f), sigma = 6.6f });  // 后腿 1
            legs.Add(new Leg { S = new Vector2(59f, 67f), K = new Vector2(55f, 82f), P = new Vector2(66f, 93f), sigma = 6.4f });   // 后腿 2

            int nx = cols + 1, ny = rows + 1, n = nx * ny;
            restLocal = new Vector3[n]; src = new Vector2[n]; vertsXY = new Vector2[n]; verts = new Vector3[n];
            for (int iy = 0; iy < ny; iy++)
            {
                float yn = iy / (float)rows;
                for (int ix = 0; ix < nx; ix++)
                {
                    float xn = ix / (float)cols;
                    int k = iy * nx + ix;
                    src[k] = new Vector2(xn * texW, (1f - yn) * texH);     // 源图像素（y 向下）
                    var lp = new Vector3(bmin.x + xn * bsize.x, bmin.y + yn * bsize.y, 0f);
                    restLocal[k] = lp; verts[k] = lp;
                }
            }
            var tris = new int[cols * rows * 6]; int ti = 0;
            for (int iy = 0; iy < rows; iy++)
                for (int ix = 0; ix < cols; ix++)
                {
                    int a = iy * nx + ix, b2 = a + 1, c = a + nx, d = c + 1;
                    tris[ti++] = a; tris[ti++] = c; tris[ti++] = b2;
                    tris[ti++] = b2; tris[ti++] = c; tris[ti++] = d;
                }

            // 用原 SpriteRenderer 相同的纹理/排序层，整张图一个 mesh 连续绘制
            var sh = Shader.Find("Sprites/Default");
            if (sh == null) { Debug.LogWarning("[EliteWolfMesh] Sprites/Default shader missing"); enabled = false; return; }
            mat = new Material(sh);
            mat.mainTexture = tex;
            mat.color = sr.color;
            var go = new GameObject("wolf_mesh");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = Vector3.zero; go.transform.localRotation = Quaternion.identity; go.transform.localScale = Vector3.one;
            mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat; mr.sortingOrder = sr.sortingOrder; mr.sortingLayerID = sr.sortingLayerID;
            var mf = go.AddComponent<MeshFilter>();
            mesh = new Mesh(); mesh.name = "EliteWolfDeform";
            mesh.vertices = verts; mesh.uv = BuildUV(); mesh.triangles = tris;
            mesh.RecalculateBounds();
            mf.sharedMesh = mesh;
            sr.enabled = false;   // 由 mesh 接管绘制；sr 仍用于 Enemy/BoneRig 的 flash color 读写

            // 立即按静止姿态算一次，避免第一帧未变形/闪烁
            Deform(0f);
        }

        Vector2[] BuildUV()
        {
            int nx = cols + 1; var uv = new Vector2[verts.Length];
            for (int iy = 0; iy < rows + 1; iy++)
                for (int ix = 0; ix < nx; ix++)
                    uv[iy * nx + ix] = new Vector2(ix / (float)cols, iy / (float)rows);
            return uv;
        }

        static float S01(float a, float b, float x)
        {
            float t = Mathf.Clamp01((x - a) / (b - a));
            return t * t * (3f - 2f * t);
        }

        static float DistSeg(float x, float y, Vector2 a, Vector2 b)
        {
            float vx = b.x - a.x, vy = b.y - a.y;
            float wx = x - a.x, wy = y - a.y;
            float len2 = vx * vx + vy * vy;
            float t = len2 > 1e-6f ? Mathf.Clamp01((wx * vx + wy * vy) / len2) : 0f;
            float dx = x - (a.x + vx * t), dy = y - (a.y + vy * t);
            return Mathf.Sqrt(dx * dx + dy * dy);
        }

        static Vector2 Rot(Vector2 v, Vector2 pivot, float deg)
        {
            float r = deg * Mathf.Deg2Rad; float c = Mathf.Cos(r), s = Mathf.Sin(r);
            float x = v.x - pivot.x, y = v.y - pivot.y;
            return new Vector2(pivot.x + x * c - y * s, pivot.y + x * s + y * c);
        }

        void Update()
        {
            Deform(Time.time);
            if (mat != null && sr != null) mat.color = sr.color;   // 受击闪白/受击红同步到网格材质
        }

        void Deform(float t)
        {
            bool moving = rig != null && rig.IsMoving;
            float m = moving ? 1f : 0.16f;
            float gp = t * (moving ? 9.5f : 2.2f);
            float atk = 0f;
            if (rig != null && rig.attackTimer > 0f) atk = Mathf.Sin(Mathf.Clamp01(rig.attackTimer / 0.24f) * Mathf.PI);
            if (legs.Count < 4) return;
            // 四肢相位错开：对角步态；肘/膝独立屈伸
            // 简化版：更小角度、更紧权重 → 腿像腿一样在平面内摆动，不再把躯干/鬃毛拉得变形
            legs[0].upper = Mathf.Sin(gp) * 10f * m;
            legs[0].lower = (Mathf.Sin(gp - 1.1f) * 13f - 3f) * m;
            legs[1].upper = -Mathf.Sin(gp) * 9.5f * m;
            legs[1].lower = (Mathf.Sin(gp - 1.0f) * 12f + 2f) * m;
            legs[2].upper = -Mathf.Sin(gp) * 9f * m;
            legs[2].lower = (Mathf.Sin(gp + 0.8f) * 12f + 1f) * m;
            legs[3].upper = Mathf.Sin(gp) * 9f * m;
            legs[3].lower = (Mathf.Sin(gp - 0.6f) * 12f - 1f) * m;
            if (atk > 0f && atk > atkCapPrev) { /* 扑咬：前腿同步前探 */ }
            legs[0].upper -= atk * 6f; legs[0].lower -= atk * 6f;
            legs[1].upper -= atk * 5f; legs[1].lower -= atk * 5f;
            headAngle = Mathf.Sin(gp * 0.5f) * 2.2f * m + (moving ? 0f : Mathf.Sin(t * 1.3f) * 1.0f) - atk * 4f;
            jawAngle = 1.4f + 0.7f * Mathf.Sin(t * 2.6f) + atk * 8f;
            tailAngle = Mathf.Sin(gp * 0.65f) * 6f * m + Mathf.Sin(t * 1.7f) * 3f;

            // 预计算每条腿的上/下段当前枢轴
            Vector2[] kneeCur = new Vector2[4];
            for (int i = 0; i < 4; i++) kneeCur[i] = Rot(legs[i].K, legs[i].S, legs[i].upper);

            int n = src.Length;
            for (int k = 0; k < n; k++)
            {
                Vector2 v = src[k]; float x = v.x, y = v.y;
                Vector2 disp = Vector2.zero; float wsum = 0f;

                // ---- 尾巴 ----
                float dT = Mathf.Min(DistSeg(x, y, new Vector2(40f, 47f), new Vector2(28f, 40f)), DistSeg(x, y, new Vector2(28f, 40f), new Vector2(11f, 34f)));
                float wT = Mathf.Exp(-(dT * dT) / (2f * 8.5f * 8.5f)) * (1f - S01(34f, 46f, x));
                if (wT > 0.001f) { var q = Rot(v, new Vector2(TX, TY), tailAngle); disp += (q - v) * wT; wsum += wT; }

                // ---- 四条腿：上段(肩→肘) + 下段(肘→爪) ----
                float legW = 0f;
                for (int i = 0; i < 4; i++)
                {
                    var L = legs[i];
                    float dU = DistSeg(x, y, L.S, L.K), dL = DistSeg(x, y, L.K, L.P);
                    float d = Mathf.Min(dU, dL);
                    // 【修复轮廓不动】用「平顶权重」：整条腿（含最外侧描边/爪尖）到关节轴距离在 inner 内权重=1，整体一起转；
                    // 旧的高斯权重在腿外轮廓衰减太多 → 内部像素动、外轮廓不动，看起来像爪子轮廓裹着在飘。
                    float Rout = L.sigma * 2.3f;             // 覆盖整条腿+轮廓的半径
                    float plate = 1f - S01(Rout * 0.66f, Rout, d);
                    float gate = S01(L.S.y - 9f, L.S.y + 2f, y);
                    float wLeg = plate * gate;
                    if (wLeg < 0.0005f) continue;
                    float tLow = S01(L.K.y - 4f, L.K.y + 4f, y);
                    // 对远侧斜腿：用沿 X 的进度辅助，肘附近更平滑
                    if (i == 1) tLow = Mathf.Clamp01(0.55f * tLow + 0.45f * S01(L.K.x - 8f, L.K.x + 8f, x));
                    float wU = wLeg * (1f - tLow), wL = wLeg * tLow;
                    if (wU > 0.0001f)
                    {
                        var q = Rot(v, L.S, L.upper); disp += (q - v) * wU; wsum += wU; legW += wU;
                    }
                    if (wL > 0.0001f)
                    {
                        // 下段先继承上段旋转（膝已移到膝当前世界位），再绕膝屈伸
                        Vector2 pAfterUpper = Rot(v, L.S, L.upper);
                        var q = Rot(pAfterUpper, kneeCur[i], L.lower);
                        disp += (q - v) * wL; wsum += wL; legW += wL;
                    }
                }

                // ---- 头、下颌、耳朵（受腿权重抑制，避免伸出的前腿跟着头转）----
                float headBottom = 58f + 14f * S01(120f, 142f, x);
                float headGate = S01(101f, 114f, x) * (1f - S01(headBottom - 5f, headBottom + 5f, y));
                float wHeadBase = headGate * Mathf.Clamp01(1f - legW);
                if (wHeadBase > 0.0005f)
                {
                    float jawMask = S01(126f, 136f, x) * S01(52f, 60f, y) * (1f - S01(70f, 80f, y));
                    float wJaw = wHeadBase * jawMask, wHead = wHeadBase * (1f - jawMask);
                    if (wHead > 0.0001f) { var q = Rot(v, new Vector2(NX, NY), headAngle); disp += (q - v) * wHead; wsum += wHead; }
                    if (wJaw > 0.0001f) { var jawed = Rot(v, new Vector2(JX, JY), jawAngle); var q = Rot(jawed, new Vector2(NX, NY), headAngle); disp += (q - v) * wJaw; wsum += wJaw; }

                    // 细节 1：耳朵/头顶绒毛随奔跑抖动（水平+垂直小位移）
                    float earMask = wHeadBase * (1f - S01(24f, 38f, y));
                    disp += new Vector2(Mathf.Sin(t * 8.3f + 0.8f) * 0.8f, Mathf.Sin(t * 6.7f) * 0.6f) * earMask;
                }

                // 细节 2：颈背鬃毛/鬃毛尖随风与步伐波动
                float fluff = S01(68f, 82f, x) * (1f - S01(112f, 126f, x)) * (1f - S01(18f, 38f, y));
                if (fluff > 0.001f)
                {
                    float wave = Mathf.Sin(t * 3.8f + x * 0.16f + y * 0.1f);
                    disp += new Vector2(wave * 0.55f, Mathf.Cos(t * 3.1f + x * 0.12f) * 0.6f) * fluff;
                }

                float inv = 1f / Mathf.Max(1f, wsum);
                Vector2 fin = v + disp * inv;
                vertsXY[k] = fin;
                verts[k] = restLocal[k] + new Vector3((fin.x - v.x) / ppu, -(fin.y - v.y) / ppu, 0f);
            }
            if (mesh != null) { mesh.vertices = verts; mesh.RecalculateBounds(); }
        }

        float atkCapPrev;
        void OnDestroy()
        {
            if (mesh != null) Destroy(mesh);
            if (mat != null) Destroy(mat);
        }
    }
}
