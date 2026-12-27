// 程序化构建角色（Q 版像素小人）：用字符画定义每个角色的独立形象。
// 选择界面与游戏内使用同一张像素形象，保证「所见即所得」。
using System.Collections.Generic;
using UnityEngine;

namespace Scavenger
{
    public static class CharacterFactory
    {
        static readonly Color Outline = new Color(0.16f, 0.13f, 0.18f, 1f);
        static readonly Color Skin = new Color(0.98f, 0.88f, 0.74f);
        static readonly Color Eye = new Color(0.15f, 0.10f, 0.08f);

        // ================= 四名角色的像素形象（16 宽 × 20 高）=================
        // 字符：o描边 k肤色 e眼睛 h头发/帽 b主色 d主色深 s次色 x点缀
        static readonly string[] LanArt = {
            "................",
            ".....oooooo.....",
            "....ohhhhhho....",
            "...ohhhhhhhho...",
            "...ohhhhhhhho...",
            "...okkkkkkkko...",
            "...okekkkkeko...",
            "...okkkkkkkko...",
            "....okkkkkko....",
            "...oobbbbbboo...",
            "..kobbbbbbbok...",
            "..kobbbbbbbok...",
            "...obbbbbbbbo...",
            "...obbdddddbo...",
            "....obbbbbbo....",
            "....obbbbbbo....",
            "....odbbbbdo....",
            "....oddo.ddo....",
            "....ooo...ooo...",
            "................",
        };

        static readonly string[] MeiArt = {
            "................",
            ".....oooooo.....",
            "....ohhhhhho....",
            "...ohhhhhhhho...",
            "...ohhhhxhhho...",
            "...okkkkkkkko...",
            "...okekkkkeko...",
            "...okkkkkkkko...",
            "....okkkkkko....",
            "...oobbbbbboo...",
            "..kobbbbbbbok...",
            "..kobbbbbbbok...",
            "...obbbbbbbbo...",
            "...obbxxxbbbo...",
            "....obbbbbbo....",
            "....obbbbbbo....",
            "....odbbbbdo....",
            "....oddo.ddo....",
            "....ooo...ooo...",
            "................",
        };

        static readonly string[] YanArt = {
            "................",
            ".....oooooo.....",
            "....ohhhhhho....",
            "...ohhhhhhhho...",
            "...ohhhhhhhho...",
            "...okkkkkkkko...",
            "...okekkkkeko...",
            "...okkkkkkkko...",
            "....okkkkkko....",
            ".oobbbbbbbbbboo.",
            ".kobbbbbbbbbok..",
            ".kobbbbbbbbbok..",
            "..obbbbbbbbbbo..",
            "..obbssssssbbo..",
            "..obbbbbbbbbbo..",
            "..obbbbbbbbbbo..",
            "..odbbbbbbbbdo..",
            "..oddbddddbddo..",
            "..oooo....oooo..",
            "................",
        };

        static readonly string[] YingArt = {
            "................",
            ".....oooooo.....",
            "....ohhhhhho....",
            "...ohhhhhhhho...",
            "...ohkkkkkkho...",
            "...ohkekkekho...",
            "...ohkkkkkkho...",
            "....ohkkkkho....",
            "....okkkkkko....",
            "...oobbbbbboo...",
            "..kobbbbbbbok...",
            "..kobbbbbbbok...",
            "...obbbbbbbbo...",
            "...obbsssbbbo...",
            "....obbbbbbo....",
            "....obbbbbbo....",
            "....odbbbbdo....",
            "....oddo.ddo....",
            "....ooo...ooo...",
            "................",
        };

        static Dictionary<char, Color> PaletteFor(CharacterId id)
        {
            var pal = new Dictionary<char, Color>
            {
                { 'o', Outline },
                { 'k', Skin },
                { 'e', Eye },
            };
            switch (id)
            {
                case CharacterId.Lan:
                    pal['h'] = new Color(0.22f, 0.18f, 0.16f); // 黑发
                    pal['b'] = new Color(0.25f, 0.62f, 1.00f); // 蓝衣
                    pal['d'] = new Color(0.16f, 0.44f, 0.74f);
                    pal['s'] = new Color(0.85f, 0.94f, 1.00f);
                    pal['x'] = new Color(0.85f, 0.94f, 1.00f);
                    break;
                case CharacterId.Mei:
                    pal['h'] = new Color(0.85f, 0.28f, 0.22f); // 红头巾
                    pal['b'] = new Color(0.78f, 0.30f, 0.20f); // 红褐短衫
                    pal['d'] = new Color(0.58f, 0.20f, 0.14f);
                    pal['s'] = new Color(1.00f, 0.60f, 0.30f);
                    pal['x'] = new Color(1.00f, 0.72f, 0.25f); // 火星纹
                    break;
                case CharacterId.Yan:
                    pal['h'] = new Color(0.45f, 0.58f, 0.55f); // 灰绿盔
                    pal['b'] = new Color(0.42f, 0.52f, 0.50f); // 重甲
                    pal['d'] = new Color(0.30f, 0.38f, 0.37f);
                    pal['s'] = new Color(0.62f, 0.66f, 0.62f); // 金属板
                    pal['x'] = new Color(0.62f, 0.66f, 0.62f);
                    break;
                case CharacterId.Ying:
                    pal['h'] = new Color(0.24f, 0.22f, 0.30f); // 暗兜帽
                    pal['b'] = new Color(0.30f, 0.28f, 0.38f); // 夜行衣
                    pal['d'] = new Color(0.20f, 0.18f, 0.27f);
                    pal['s'] = new Color(0.55f, 0.35f, 0.60f); // 暗紫
                    pal['x'] = new Color(0.55f, 0.35f, 0.60f);
                    break;
            }
            return pal;
        }

        // 角色像素形象（选择界面与游戏内共用）
        public static Sprite Portrait(CharacterId id)
        {
            string[] art;
            switch (id)
            {
                case CharacterId.Mei: art = MeiArt; break;
                case CharacterId.Yan: art = YanArt; break;
                case CharacterId.Ying: art = YingArt; break;
                default: art = LanArt; break;
            }
            return Gfx.PixelSprite(art, PaletteFor(id), 5);
        }

        // ================= 构建游戏内弓箭手（AI 立绘 + 程序动画）=================
        public static BoneRig BuildArcher(string name, CharacterDef def, out Transform root)
        {
            var go = new GameObject(name);
            root = go.transform;
            var rig = go.AddComponent<BoneRig>();
            rig.heroStyle = def.id == CharacterId.Mei ? 1 : def.id == CharacterId.Yan ? 2 : def.id == CharacterId.Ying ? 3 : 0;
            string key = HeroKey(def.id);

            // 身体容器：整身倾斜/跳跃/技能缩放作用在这上面；统一视觉宽度 74.5（高 96，101×96 像素图）
            var bodyGo = new GameObject("body");
            bodyGo.transform.SetParent(go.transform, false);
            // 梅/砚/影原画比第一关岚明显偏瘦：按角色做横向体型补偿（只加宽，不改高度、不缩放大头/脚比例太多）
            // 岚基准 1.0；梅 +17% / 砚 +8% / 影 +14%，让躯干厚度接近岚的 50px 基准，同时保留各自画风。
            float bulkX = def.id == CharacterId.Mei ? 1.17f : def.id == CharacterId.Yan ? 1.08f : def.id == CharacterId.Ying ? 1.14f : 1f;
            bodyGo.transform.localScale = new Vector3(74.5f / 101f * bulkX, 1f, 1f);
            rig.animRoot = bodyGo.transform;

            if (!BuildHeroPuppet(rig, bodyGo.transform, key))
            {
                // 后备：缺拆件素材时退回整张立绘（旧行为）
                var bodySprite = LoadAiSprite($"Sprites/hero_{key}", 96f);
                if (bodySprite == null) bodySprite = Portrait(def.id);
                if (bodySprite != null)
                {
                    var sr = bodyGo.AddComponent<SpriteRenderer>();
                    sr.sprite = bodySprite;
                    sr.sortingOrder = 5;
                    rig.bodyRenderer = sr;
                    rig.animRoot = null;
                    float targetW = 74.5f;
                    var bs = bodySprite.bounds.size;
                    if (bs.y > 0.01f) bodyGo.transform.localScale = new Vector3(targetW / bs.x, 1f, 1f);
                }
            }

            // 骨骼节点（保持兼容）
            rig.torso = NewNode(go, "torso", new Vector3(0, 10, 0));
            rig.hip = NewNode(go, "hip", new Vector3(0, -10, 0));
            rig.head = NewNode(go, "head", new Vector3(0, 42, 0));
            return rig;
        }

        // ===== 真·2D 拆分骨骼：各部位独立像素图（Resources/Sprites/rig/{key}_*.png），头/前臂/后臂/左右腿各自绕关节转动 =====
        static readonly Dictionary<string, Sprite> partSpriteCache = new Dictionary<string, Sprite>();
        static readonly Dictionary<string, float[]> heroPivots = new Dictionary<string, float[]>
        {
            // head, shoulderF, shoulderB, hipL, hipR, elbowF, elbowB, kneeL, kneeR, wristF, wristB（101×96 源图像素，左上原点）
            { "lan",  new float[]{ 35,33,  54,46, 21,40,  27,64, 44,64,   61,53, 18,50,  23,72, 42,71,   62,58, 15,55 } },
            { "mei",  new float[]{ 42,27,  57,42, 29,42,  38,66, 54,66,   64,48, 24,50,  39,74, 57,74,   67,53, 20,54 } },
            { "yan",  new float[]{ 46,19,  60,34, 27,42,  36,64, 58,64,   68,40, 20,50,  35,72, 60,70,   72,45, 16,53 } },
            { "ying", new float[]{ 44,27,  57,36, 31,36,  38,66, 52,66,   70,44, 22,48,  36,71, 61,73,   74,49, 18,52 } },
        };

        static Sprite LoadPartSprite(string resPath)
        {
            Sprite sp;
            if (partSpriteCache.TryGetValue(resPath, out sp) && sp != null) return sp;
            var tex = Resources.Load<Texture2D>(resPath);
            if (tex == null) return null;
            tex.filterMode = FilterMode.Point;
            sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 1f);
            partSpriteCache[resPath] = sp;
            return sp;
        }

        static Transform MakeJoint(Transform body, string name, float px, float py)
        {
            var j = new GameObject("J_" + name).transform;
            j.SetParent(body, false);
            j.localPosition = new Vector3(px - 50.5f, 48f - py, 0f);
            return j;
        }

        // 部位挂在关节下：子节点偏移取反（x/y 都取反）→ 关节旋转为 0 时部件精确回到原立绘像素位置
        static SpriteRenderer AttachPart(Transform joint, float px, float py, Sprite sp, int order, string name)
        {
            if (sp == null || joint == null) return null;
            var partGo = new GameObject(name);
            partGo.transform.SetParent(joint, false);
            partGo.transform.localPosition = new Vector3(-(px - 50.5f), -(48f - py), 0f);
            partGo.transform.localRotation = Quaternion.identity;
            var sr = partGo.AddComponent<SpriteRenderer>();
            sr.sprite = sp;
            sr.sortingOrder = order;
            return sr;
        }

        // 子关节（挂在已有可动关节下）：位置相对父关节的像素差
        static Transform MakeChildJoint(Transform parentJoint, string name, float px, float py, float parentPx, float parentPy)
        {
            var j = new GameObject("J_" + name).transform;
            j.SetParent(parentJoint, false);
            j.localPosition = new Vector3(px - parentPx, parentPy - py, 0f);
            return j;
        }

        // 真·2D 多关节纸偶骨骼（三级关节）：每人 12 件像素部件
        //   头 / 躯干 / 上臂 / 前臂 / 手+武器(左右各三件) / 大腿 / 小腿+脚(左右各两件)
        // 关节链：髋→大腿→膝→小腿+脚；肩→上臂→肘→前臂→腕→手+武器
        static bool BuildHeroPuppet(BoneRig rig, Transform body, string key)
        {
            if (!heroPivots.ContainsKey(key)) return false;
            float[] p = heroPivots[key];
            string[] names = { "head", "torso", "armF_up", "armF_fore", "armF_hand", "armB_up", "armB_fore", "armB_hand", "legL_th", "legL_sh", "legR_th", "legR_sh" };
            var sprites = new Sprite[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                sprites[i] = LoadPartSprite($"Sprites/rig/{key}_{names[i]}");
                if (sprites[i] == null) return false;   // 缺任一件就回退整图
            }
            float hx = p[0], hy = p[1];
            float sfx = p[2], sfy = p[3];
            float sbx = p[4], sby = p[5];
            float hlx = p[6], hly = p[7];
            float hrx = p[8], hry = p[9];
            float efx = p[10], efy = p[11];
            float ebx = p[12], eby = p[13];
            float klx = p[14], kly = p[15];
            float krx = p[16], kry = p[17];
            float wfx = p[18], wfy = p[19];
            float wbx = p[20], wby = p[21];

            var jHead = MakeJoint(body, "head", hx, hy);
            var jShF = MakeJoint(body, "armF", sfx, sfy);
            var jElbF = MakeChildJoint(jShF, "elbowF", efx, efy, sfx, sfy);
            var jWriF = MakeChildJoint(jElbF, "wristF", wfx, wfy, efx, efy);
            var jShB = MakeJoint(body, "armB", sbx, sby);
            var jElbB = MakeChildJoint(jShB, "elbowB", ebx, eby, sbx, sby);
            var jWriB = MakeChildJoint(jElbB, "wristB", wbx, wby, ebx, eby);
            var jHipL = MakeJoint(body, "legL", hlx, hly);
            var jKneeL = MakeChildJoint(jHipL, "kneeL", klx, kly, hlx, hly);
            var jHipR = MakeJoint(body, "legR", hrx, hry);
            var jKneeR = MakeChildJoint(jHipR, "kneeR", krx, kry, hrx, hry);

            // 渲染层次：后臂(3) < 后臂关节盖片(4) < 腿(5) < 腿关节盖片(6) < 躯干(7) < 头(8) < 前臂(9) < 前臂关节盖片(10)
            var srArmBUp = AttachPart(jShB, sbx, sby, sprites[5], 3, "armB_up");
            var srArmBFore = AttachPart(jElbB, ebx, eby, sprites[6], 3, "armB_fore");
            var srArmBHand = AttachPart(jWriB, wbx, wby, sprites[7], 3, "armB_hand");
            var srLegLTh = AttachPart(jHipL, hlx, hly, sprites[8], 5, "legL_th");
            var srLegLSh = AttachPart(jKneeL, klx, kly, sprites[9], 5, "legL_sh");
            var srLegRTh = AttachPart(jHipR, hrx, hry, sprites[10], 5, "legR_th");
            var srLegRSh = AttachPart(jKneeR, krx, kry, sprites[11], 5, "legR_sh");
            var srTorso = AttachPart(body, 50.5f, 48f, sprites[1], 7, "torso");
            var srHead = AttachPart(jHead, hx, hy, sprites[0], 8, "head");
            var srArmFUp = AttachPart(jShF, sfx, sfy, sprites[2], 9, "armF_up");
            var srArmFFore = AttachPart(jElbF, efx, efy, sprites[3], 9, "armF_fore");
            var srArmFHand = AttachPart(jWriF, wfx, wfy, sprites[4], 9, "armF_hand");

            rig.isPuppet = true;
            rig.pHead = jHead; rig.pArmF = jShF; rig.eArmF = jElbF; rig.wArmF = jWriF;
            rig.pArmB = jShB; rig.eArmB = jElbB; rig.wArmB = jWriB;
            rig.pLegL = jHipL; rig.kLegL = jKneeL; rig.pLegR = jHipR; rig.kLegR = jKneeR;
            rig.bodyRenderer = srTorso;

            // ---- 关节遮盖补片：从原立绘各关节位置取像素圆片，随关节一起转，盖住肘/腕/肩/髋/膝的分件缝隙 ----
            var flash = new List<SpriteRenderer> { srHead, srTorso, srArmBUp, srArmBFore, srArmBHand, srArmFUp, srArmFFore, srArmFHand, srLegLTh, srLegLSh, srLegRTh, srLegRSh };
            AttachCover(flash, key, "shB", jShB, sbx, sby, 4);
            AttachCover(flash, key, "elB", jElbB, ebx, eby, 4);
            AttachCover(flash, key, "wrB", jWriB, wbx, wby, 4);
            AttachCover(flash, key, "hipL", jHipL, hlx, hly, 6);
            AttachCover(flash, key, "knL", jKneeL, klx, kly, 6);
            AttachCover(flash, key, "hipR", jHipR, hrx, hry, 6);
            AttachCover(flash, key, "knR", jKneeR, krx, kry, 6);
            AttachCover(flash, key, "shF", jShF, sfx, sfy, 10);
            AttachCover(flash, key, "elF", jElbF, efx, efy, 10);
            AttachCover(flash, key, "wrF", jWriF, wfx, wfy, 10);
            rig.flashRenderers = flash.ToArray();
            AttachWings(rig, body, key);
            return true;
        }

        // 关节遮盖补片：把原立绘关节处的像素圆片挂在同名关节下（静止时与本体逐像素重合），旋转时遮住上下两段的切缝
        static void AttachCover(List<SpriteRenderer> flash, string key, string name, Transform joint, float px, float py, int order)
        {
            if (joint == null) return;
            var sp = LoadPartSprite($"Sprites/rig/{key}_cover_{name}");
            if (sp == null) return;
            var sr = AttachPart(joint, px, py, sp, order, "cover_" + name);
            if (sr != null) flash.Add(sr);
        }

        // 黄昏之翼：128×96 像素金色羽毛翼（右翼 + 镜像左翼），每侧 1 个翼根关节
        // 锚点 = 101×96 原立绘上「躯干背部」的像素坐标（左上原点），不是按 101 宽画布中线镜像——
        // 各角色躯干在画布里的横向位置不同（岚的弓/前臂在右侧，躯干偏左），必须按躯干真实左右边缘各设一个翼根。
        // Vector4 = (左翼根x, 右翼根x, 翼根y, 翼面缩放)，左右值来自对应角色 *_torso.png alpha 包围盒的两侧内缩。
        static readonly Dictionary<string, Vector4> wingAnchors = new Dictionary<string, Vector4>
        {
            { "lan",  new Vector4(14.5f, 49.5f, 42f, 0.47f) },   // 岚躯干x 7..57：左/右肩胛后侧，紧贴背部两侧
            { "mei",  new Vector4(31.0f, 53.0f, 44f, 0.49f) },   // 梅躯干x 26..58
            { "yan",  new Vector4(29.0f, 60.0f, 39f, 0.47f) },   // 砚躯干x 22..67
            { "ying", new Vector4(37.5f, 67.5f, 40f, 0.49f) },   // 影躯干x 31..74
        };

        static Sprite LoadWingSprite(string path, Vector2 pivotNorm)
        {
            var tex = Resources.Load<Texture2D>(path);
            if (tex == null) return null;
            tex.filterMode = FilterMode.Point;
            // 以翼根（羽毛基部）作为 Sprite pivot，旋转时绕背部锚点扇动
            return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), pivotNorm, 1f);
        }

        static void AddWingSprite(Transform joint, Sprite sp, Vector3 localScale, int order)
        {
            if (sp == null || joint == null) return;
            var go = new GameObject("wing");
            go.transform.SetParent(joint, false);
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = localScale;   // x 方向补偿 body 的横向压缩，保持画好的翼形比例
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp; sr.sortingOrder = order;   // 2 = 后臂(3)/腿(5)/躯干(7) 之后 → 在人物背后
        }

        static void AttachWings(BoneRig rig, Transform body, string key)
        {
            // 右翼根部在画布像素 (20,76)，左翼是水平镜像 → 根部 (108,76)（128×96 画布）
            const float baseX = 20f, baseY = 76f, w = 128f, h = 96f;
            var rWing = LoadWingSprite("Sprites/wings/wingR_full", new Vector2(baseX / w, 1f - baseY / h));
            var lWing = LoadWingSprite("Sprites/wings/wingL_full", new Vector2((w - baseX) / w, 1f - baseY / h));
            if (rWing == null || lWing == null) return;
            Vector4 anchor;
            if (!wingAnchors.TryGetValue(key, out anchor)) anchor = new Vector4(14.5f, 49.5f, 42f, 0.47f);

            // 两只翅膀分别紧贴在上背两侧（各角色按自身躯干左右边缘取 leftX/rightX，不再相对101画布中线镜像），
            // roots 只作为显隐总开关；各翼根是 body 的固定子节点，不随飞行/招手/移动改位置。
            var root = new GameObject("Wings");
            root.transform.SetParent(body, false);
            root.transform.localPosition = Vector3.zero;
            root.transform.localRotation = Quaternion.identity;
            float leftX = anchor.x, rightX = anchor.y, ay = anchor.z, sc = anchor.w;

            var jL = new GameObject("J_wingL0").transform;
            jL.SetParent(root.transform, false);
            jL.localPosition = new Vector3(leftX - 50.5f, 48f - ay, 0f);
            jL.localRotation = Quaternion.identity;
            var jR = new GameObject("J_wingR0").transform;
            jR.SetParent(root.transform, false);
            jR.localPosition = new Vector3(rightX - 50.5f, 48f - ay, 0f);
            jR.localRotation = Quaternion.identity;

            // body 的 localScale.x 会横向压缩翼宽（约 0.738），在翼面节点补偿，让 128×96 原比例显示
            float compX = 1f / Mathf.Max(0.0001f, body.localScale.x);
            AddWingSprite(jL, lWing, new Vector3(compX * sc, sc, 1f), 2);
            AddWingSprite(jR, rWing, new Vector3(compX * sc, sc, 1f), 2);

            rig.wingsRoot = root; rig.wR0 = jR; rig.wL0 = jL; rig.wR1 = null; rig.wL1 = null;
            root.SetActive(false);
        }

        static string HeroKey(CharacterId id)
        {
            switch (id)
            {
                case CharacterId.Mei: return "mei";
                case CharacterId.Yan: return "yan";
                case CharacterId.Ying: return "ying";
                default: return "lan";
            }
        }

        // ================= 敌人（AI 透明贴图 + 程序动画）=================
        // AI sprite 缓存（避免对象池扩充时反复 Resources.Load + Sprite.Create 造成卡顿尖峰）
        static readonly Dictionary<string, Sprite> aiSpriteCache = new Dictionary<string, Sprite>();

        static Sprite LoadAiSprite(string resPath, float displayHeight)
        {
            if (aiSpriteCache.TryGetValue(resPath, out var cached) && cached != null)
                return cached;
            var tex = Resources.Load<Texture2D>(resPath);
            if (tex == null) return null;
            var sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height),
                new Vector2(0.5f, 0.5f), tex.height / displayHeight);
            aiSpriteCache[resPath] = sp;
            return sp;
        }

        public static BoneRig BuildEnemy(string name, EnemyType type, int wave, out Transform root)
        {
            var go = new GameObject(name);
            root = go.transform;
            var rig = go.AddComponent<BoneRig>();

            // 关卡号（每 20 波一关）
            int level = Mathf.Clamp((wave - 1) / GameConfig.WavesPerLevel + 1, 1, GameConfig.LevelCount);
            // 加载 AI 贴图（带缓存）——文档标准：小怪 40/56，Boss 128
            Sprite bodySprite = null;
            if (type == EnemyType.Boss)
            {
                bodySprite = LoadAiSprite($"Sprites/boss_L{level}", 128f);
            }
            else if (type == EnemyType.MiniBoss)
            {
                // 每 5 波精英小 Boss：每关 3 个（第 5 / 10 / 15 波 → idx 0 / 1 / 2），贴图在 Resources/Sprites/mini/
                int midx = (((wave - 1) % GameConfig.WavesPerLevel) / 5) % 3;
                bodySprite = LoadAiSprite($"Sprites/mini/{MonsterBalance.MiniBossKey(level, midx)}", 88f);
            }
            else
            {
                string tn = type == EnemyType.Grunt ? "grunt" : type == EnemyType.Charger ? "charger"
                          : type == EnemyType.Heavy ? "heavy" : "shaman";
                // 重甲/精英=中怪 56，其余=小怪 40
                float eh = (type == EnemyType.Heavy || type == EnemyType.Charger) ? 56f : 40f;
                bodySprite = LoadAiSprite($"Sprites/foe_L{level}_{tn}", eh);
            }

            // 后备：程序像素小人
            if (bodySprite == null)
            {
                var pal = new Dictionary<char, Color>
                {
                    { 'o', Outline }, { 'b', new Color(0.88f, 0.3f, 0.28f) },
                    { 's', new Color(0.6f, 0.2f, 0.2f) }, { 'k', Skin },
                    { 'w', Color.white }, { 'e', new Color(0.95f, 0.22f, 0.18f) }, { 'h', Outline },
                };
                bodySprite = Gfx.PixelSprite(new string[] {
                    "................",".....oooooo.....","....obbbbbbo....","...obbbbbbbbo...",
                    "..obwebbbbewbo..","..obwebbbbewbo..","..obbbbbbbbbbo..","..obbbbbbbbbbo..",
                    "..obbbbbbbbbbo..","...obbbbbbbbo...","....obbbbbbo....","....obbbbbbo....",
                    "....obbbbbbo....","....obbbbbbo....","...ooo....ooo...","................",
                }, pal, 5);
            }

            // 怪物统一使用「整张立绘 + 平滑程序形变」（软体挤压、扑翼侧倾、四足起伏、摆尾扭身等），不再把立绘切成硬边部件，避免切割感/空隙
            {
                var body = AddSprite(go, "body", bodySprite, new Vector3(0, 0, 0), Vector2.one);
                body.sortingOrder = 5;
                rig.bodyRenderer = body;
                // 精英怪「雾鬃巨狼」（第 1 关第 5 波 mini_01_wolf）：单张立绘 + 网格蒙皮动作（不切割），肘/膝/头/下颌/耳/鬃毛/尾都有权重
                if (false && type == EnemyType.MiniBoss && level == 1 && (((wave - 1) % GameConfig.WavesPerLevel) / 5) % 3 == 0)
                    body.gameObject.AddComponent<EliteWolfMeshAnimator>();
                // 第 5 关三只精英：火山甲壳虫王 / 熔岩炎将 / 熔岩小鬼王 → 网格蒙皮（爪/肘/腿/头/带道具一起动，不切图）
                if (false && type == EnemyType.MiniBoss && level == GameConfig.LevelCount)
                {
                    int m5 = (((wave - 1) % GameConfig.WavesPerLevel) / 5) % 3;
                    if (m5 >= 0 && m5 <= 2)
                    {
                        var l5 = body.gameObject.AddComponent<Level5EliteMeshAnimator>();
                        l5.kind = m5;
                    }
                }
            }

            rig.torso = NewNode(go, "torso", new Vector3(0, 6, 0));
            rig.hip = NewNode(go, "hip", new Vector3(0, -8, 0));
            rig.head = NewNode(go, "head", new Vector3(0, 34, 0));

            return rig;
        }

        // ===== 关卡1怪物多关节纸偶 =====
        static readonly Dictionary<string, Sprite> monPartCache = new Dictionary<string, Sprite>();
        static Sprite LoadMonPart(string key, string part, float ppu)
        {
            string ck = key + "_" + part + "_" + ppu.ToString("0.##");
            if (monPartCache.TryGetValue(ck, out var sp) && sp != null) return sp;
            var tex = Resources.Load<Texture2D>($"Sprites/rigMon/{key}_{part}");
            if (tex == null) return null;
            tex.filterMode = FilterMode.Point;
            sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), ppu);
            monPartCache[ck] = sp;
            return sp;
        }

        // 直接在容器局部坐标系里建关节：anchor 为父参考像素（容器参考 = 画布中心）
        static Transform MonJoint(Transform parent, float px, float py, float anchorPx, float anchorPy, float W, float H, float ppu)
        {
            var j = new GameObject("J_mon").transform;
            j.SetParent(parent, false);
            j.localPosition = new Vector3((px - anchorPx) / ppu, (anchorPy - py) / ppu, 0f);
            return j;
        }

        static SpriteRenderer MonPart(Transform joint, float px, float py, float W, float H, float ppu, Sprite sp, int order)
        {
            if (joint == null || sp == null) return null;
            var g = new GameObject("monpart");
            g.transform.SetParent(joint, false);
            g.transform.localPosition = new Vector3((W * 0.5f - px) / ppu, (py - H * 0.5f) / ppu, 0f);
            var sr = g.AddComponent<SpriteRenderer>();
            sr.sprite = sp; sr.sortingOrder = order;
            return sr;
        }

        static bool BuildMonsterPuppet(BoneRig rig, GameObject go, string key, float displayH)
        {
            var mainTex = Resources.Load<Texture2D>($"Sprites/rigMon/{key}_main");
            if (mainTex == null) mainTex = Resources.Load<Texture2D>($"Sprites/rigMon/{key}_body");
            if (mainTex == null) return false;
            float W = mainTex.width, H = mainTex.height;
            float ppu = H / displayH;
            var container = new GameObject("body");
            container.transform.SetParent(go.transform, false);
            rig.animRoot = container.transform;

            if (key == "slime")
            {
                var sMain = LoadMonPart(key, "main", ppu); var sLeaf = LoadMonPart(key, "leaf", ppu);
                var sAL = LoadMonPart(key, "armL", ppu); var sAR = LoadMonPart(key, "armR", ppu);
                var sFL = LoadMonPart(key, "footL", ppu); var sFR = LoadMonPart(key, "footR", ppu);
                if (sMain == null || sLeaf == null || sAL == null || sAR == null || sFL == null || sFR == null) { Object.Destroy(container); return false; }
                var j0 = MonJoint(container.transform, 41, 15, W / 2, H / 2, W, H, ppu);
                var j1 = MonJoint(container.transform, 19, 54, W / 2, H / 2, W, H, ppu);
                var j2 = MonJoint(container.transform, 64, 54, W / 2, H / 2, W, H, ppu);
                var j3 = MonJoint(container.transform, 28, 79, W / 2, H / 2, W, H, ppu);
                var j4 = MonJoint(container.transform, 55, 79, W / 2, H / 2, W, H, ppu);
                var a = MonPart(j0, 41, 15, W, H, ppu, sLeaf, 7);
                var b = MonPart(j1, 19, 54, W, H, ppu, sAL, 6);
                var c = MonPart(j2, 64, 54, W, H, ppu, sAR, 6);
                var d = MonPart(j3, 28, 79, W, H, ppu, sFL, 4);
                var e = MonPart(j4, 55, 79, W, H, ppu, sFR, 4);
                var m = MonPart(container.transform, W / 2, H / 2, W, H, ppu, sMain, 5);
                rig.monPuppet = true; rig.monKind = 0; rig.monJoints = new[] { j0, j1, j2, j3, j4 };
                rig.bodyRenderer = m; rig.flashRenderers = new[] { a, b, c, d, e, m };
                AttachMonCovers(rig, key, new List<SpriteRenderer> { a, b, c, d, e, m }, new[] { new Vector2(41, 15), new Vector2(19, 54), new Vector2(64, 54), new Vector2(28, 79), new Vector2(55, 79) }, W, H, ppu);
                return true;
            }
            if (key == "bat")
            {
                var sBody = LoadMonPart(key, "body", ppu); var sLi = LoadMonPart(key, "wingLi", ppu); var sLo = LoadMonPart(key, "wingLo", ppu);
                var sRi = LoadMonPart(key, "wingRi", ppu); var sRo = LoadMonPart(key, "wingRo", ppu);
                if (sBody == null || sLi == null || sLo == null || sRi == null || sRo == null) { Object.Destroy(container); return false; }
                var j0 = MonJoint(container.transform, 78, 45, W / 2, H / 2, W, H, ppu);
                var j1 = MonJoint(j0, 40, 30, 78, 45, W, H, ppu);
                var j2 = MonJoint(container.transform, 123, 45, W / 2, H / 2, W, H, ppu);
                var j3 = MonJoint(j2, 161, 30, 123, 45, W, H, ppu);
                var a = MonPart(j0, 78, 45, W, H, ppu, sLi, 4);
                var b = MonPart(j1, 40, 30, W, H, ppu, sLo, 4);
                var c = MonPart(j2, 123, 45, W, H, ppu, sRi, 4);
                var d = MonPart(j3, 161, 30, W, H, ppu, sRo, 4);
                var m = MonPart(container.transform, W / 2, H / 2, W, H, ppu, sBody, 5);
                rig.monPuppet = true; rig.monKind = 1; rig.monJoints = new[] { j0, j1, j2, j3 };
                rig.bodyRenderer = m; rig.flashRenderers = new[] { a, b, c, d, m };
                AttachMonCovers(rig, key, new List<SpriteRenderer> { a, b, c, d, m }, new[] { new Vector2(78, 45), new Vector2(40, 30), new Vector2(123, 45), new Vector2(161, 30) }, W, H, ppu);
                return true;
            }
            if (key == "wolf")
            {
                var sMain = LoadMonPart(key, "main", ppu); var sHead = LoadMonPart(key, "head", ppu); var sTail = LoadMonPart(key, "tail", ppu);
                var sFl = LoadMonPart(key, "frontLeg", ppu); var sHl = LoadMonPart(key, "hindLeg", ppu);
                if (sMain == null || sHead == null || sTail == null || sFl == null || sHl == null) { Object.Destroy(container); return false; }
                var j0 = MonJoint(container.transform, 40, 34, W / 2, H / 2, W, H, ppu);
                var j1 = MonJoint(container.transform, 70, 26, W / 2, H / 2, W, H, ppu);
                var j2 = MonJoint(container.transform, 32, 57, W / 2, H / 2, W, H, ppu);
                var j3 = MonJoint(container.transform, 62, 57, W / 2, H / 2, W, H, ppu);
                var a = MonPart(j0, 40, 34, W, H, ppu, sHead, 6);
                var b = MonPart(j1, 70, 26, W, H, ppu, sTail, 4);
                var c = MonPart(j2, 32, 57, W, H, ppu, sFl, 4);
                var d = MonPart(j3, 62, 57, W, H, ppu, sHl, 4);
                var m = MonPart(container.transform, W / 2, H / 2, W, H, ppu, sMain, 5);
                rig.monPuppet = true; rig.monKind = 2; rig.monJoints = new[] { j0, j1, j2, j3 };
                rig.bodyRenderer = m; rig.flashRenderers = new[] { a, b, c, d, m };
                AttachMonCovers(rig, key, new List<SpriteRenderer> { a, b, c, d, m }, new[] { new Vector2(40, 34), new Vector2(70, 26), new Vector2(32, 57), new Vector2(62, 57) }, W, H, ppu);
                return true;
            }
            if (key == "mush")
            {
                var sMain = LoadMonPart(key, "main", ppu); var sCap = LoadMonPart(key, "cap", ppu);
                var sFL = LoadMonPart(key, "footL", ppu); var sFR = LoadMonPart(key, "footR", ppu);
                if (sMain == null || sCap == null || sFL == null || sFR == null) { Object.Destroy(container); return false; }
                var j0 = MonJoint(container.transform, 40, 38, W / 2, H / 2, W, H, ppu);
                var j1 = MonJoint(container.transform, 30, 78, W / 2, H / 2, W, H, ppu);
                var j2 = MonJoint(container.transform, 54, 78, W / 2, H / 2, W, H, ppu);
                var a = MonPart(j0, 40, 38, W, H, ppu, sCap, 6);
                var b = MonPart(j1, 30, 78, W, H, ppu, sFL, 4);
                var c = MonPart(j2, 54, 78, W, H, ppu, sFR, 4);
                var m = MonPart(container.transform, W / 2, H / 2, W, H, ppu, sMain, 5);
                rig.monPuppet = true; rig.monKind = 3; rig.monJoints = new[] { j0, j1, j2 };
                rig.bodyRenderer = m; rig.flashRenderers = new[] { a, b, c, m };
                AttachMonCovers(rig, key, new List<SpriteRenderer> { a, b, c, m }, new[] { new Vector2(40, 38), new Vector2(30, 78), new Vector2(54, 78) }, W, H, ppu);
                return true;
            }
            Object.Destroy(container);
            return false;
        }

        // 通用怪物多关节纸偶：按 MonsterPuppetTable 的体型模板用不透明包围盒推出各关节位置并挂部件
        static bool BuildMonsterPuppetGeneric(BoneRig rig, GameObject go, string key, float displayH)
        {
            var e = MonsterPuppetTable.Table[key];
            int kind = (int)e[0];
            float bx = e[1], by = e[2], bw = e[3], bh = e[4];
            float cx = bx + bw * 0.5f, rt = bx + bw, W2 = 0f, H2 = 0f;
            var texMain = Resources.Load<Texture2D>($"Sprites/rigMon/{key}_main");
            if (texMain == null) return false;
            W2 = texMain.width * 0.5f; H2 = texMain.height * 0.5f;
            float ppu = texMain.height / displayH;
            var container = new GameObject("body");
            container.transform.SetParent(go.transform, false);
            rig.animRoot = container.transform;
            var fl = new List<SpriteRenderer>();
            System.Func<Transform, float, float, string, int, SpriteRenderer> add = (joint, px, py, part, order) =>
            {
                var sp = LoadMonPart(key, part, ppu);
                if (sp == null) return null;
                var sr = MonPart(joint, px, py, texMain.width, texMain.height, ppu, sp, order);
                if (sr != null) fl.Add(sr);
                return sr;
            };
            Transform root = container.transform;
            SpriteRenderer mainSr = null;
            if (kind == 10)   // 软体怪物：顶盖 + 左右软足 + 主体
            {
                float ty = by + bh * 0.52f, fy = by + bh * 0.80f, lx = bx + bw * 0.28f, rx = bx + bw * 0.72f;
                var j0 = MonJoint(root, cx, ty, W2, H2, texMain.width, texMain.height, ppu);
                var j1 = MonJoint(root, lx, fy, W2, H2, texMain.width, texMain.height, ppu);
                var j2 = MonJoint(root, rx, fy, W2, H2, texMain.width, texMain.height, ppu);
                add(j0, cx, ty, "top", 6); add(j1, lx, fy, "baseL", 4); add(j2, rx, fy, "baseR", 4);
                mainSr = add(root, W2, H2, "main", 5);
                rig.monJoints = new[] { j0, j1, j2 };
            }
            else if (kind == 11)   // 翼类：身体居中 + 左右翼内/外两段（肩→翼肘）
            {
                float l0x = cx - bw * 0.21f, l0y = by + bh * 0.42f, l1x = cx - bw * 0.55f, l1y = by + bh * 0.36f;
                float r0x = cx + bw * 0.21f, r1x = cx + bw * 0.55f;
                var j0 = MonJoint(root, l0x, l0y, W2, H2, texMain.width, texMain.height, ppu);
                var j1 = MonJoint(j0, l1x, l1y, l0x, l0y, texMain.width, texMain.height, ppu);
                var j2 = MonJoint(root, r0x, l0y, W2, H2, texMain.width, texMain.height, ppu);
                var j3 = MonJoint(j2, r1x, l1y, r0x, l0y, texMain.width, texMain.height, ppu);
                add(j0, l0x, l0y, "wingLi", 4); add(j1, l1x, l1y, "wingLo", 4);
                add(j2, r0x, l0y, "wingRi", 4); add(j3, r1x, l1y, "wingRo", 4);
                mainSr = add(root, W2, H2, "body", 5);
                rig.monJoints = new[] { j0, j1, j2, j3 };
            }
            else if (kind == 12 || kind == 16)   // 人形 / 大Boss：头 + 双臂 + 双腿 + 躯干
            {
                float hd = kind == 12 ? 0.27f : 0.25f, aw = kind == 12 ? 0.21f : 0.20f, ly = kind == 12 ? 0.68f : 0.66f, ay = kind == 12 ? 0.80f : 0.78f;
                float hy = by + bh * hd, axl = bx + bw * aw, axr = rt - bw * aw, ayy = by + bh * 0.34f, lyy = by + bh * ly;
                var j0 = MonJoint(root, cx, hy, W2, H2, texMain.width, texMain.height, ppu);
                var j1 = MonJoint(root, axl, ayy, W2, H2, texMain.width, texMain.height, ppu);
                var j2 = MonJoint(root, axr, ayy, W2, H2, texMain.width, texMain.height, ppu);
                var j3 = MonJoint(root, cx - bw * 0.15f, lyy, W2, H2, texMain.width, texMain.height, ppu);
                var j4 = MonJoint(root, cx + bw * 0.15f, lyy, W2, H2, texMain.width, texMain.height, ppu);
                add(j0, cx, hy, "head", 7); add(j1, axl, ayy, "armL", 4); add(j2, axr, ayy, "armR", 8);
                add(j3, cx - bw * 0.15f, lyy, "legL", 4); add(j4, cx + bw * 0.15f, lyy, "legR", 4);
                mainSr = add(root, W2, H2, "main", 5);
                rig.monJoints = new[] { j0, j1, j2, j3, j4 };
            }
            else if (kind == 13)   // 四足侧视：头 + 尾 + 前腿 + 后腿
            {
                float hx = bx + bw * 0.42f, hy = by + bh * 0.38f, tx = bx + bw * 0.74f, ty = by + bh * 0.29f;
                float fx = bx + bw * 0.34f, gx = bx + bw * 0.65f, gy = by + bh * 0.63f;
                var j0 = MonJoint(root, hx, hy, W2, H2, texMain.width, texMain.height, ppu);
                var j1 = MonJoint(root, tx, ty, W2, H2, texMain.width, texMain.height, ppu);
                var j2 = MonJoint(root, fx, gy, W2, H2, texMain.width, texMain.height, ppu);
                var j3 = MonJoint(root, gx, gy, W2, H2, texMain.width, texMain.height, ppu);
                add(j0, hx, hy, "head", 6); add(j1, tx, ty, "tail", 4); add(j2, fx, gy, "frontLeg", 4); add(j3, gx, gy, "hindLeg", 4);
                mainSr = add(root, W2, H2, "main", 5);
                rig.monJoints = new[] { j0, j1, j2, j3 };
            }
            else if (kind == 14)   // 正面多足：头甲 + 左右肢脚 + 主体
            {
                float hy = by + bh * 0.36f, lyy = by + bh * 0.42f, lx = cx - bw * 0.26f, rx = cx + bw * 0.26f;
                var j0 = MonJoint(root, cx, hy, W2, H2, texMain.width, texMain.height, ppu);
                var j1 = MonJoint(root, lx, lyy, W2, H2, texMain.width, texMain.height, ppu);
                var j2 = MonJoint(root, rx, lyy, W2, H2, texMain.width, texMain.height, ppu);
                add(j0, cx, hy, "head", 6); add(j1, lx, lyy, "limbL", 4); add(j2, rx, lyy, "limbR", 4);
                mainSr = add(root, W2, H2, "main", 5);
                rig.monJoints = new[] { j0, j1, j2 };
            }
            else if (kind == 15)   // 幽灵：上身 + 下摆
            {
                float ty = by + bh * 0.36f, ly = by + bh * 0.64f;
                var j0 = MonJoint(root, cx, ty, W2, H2, texMain.width, texMain.height, ppu);
                var j1 = MonJoint(root, cx, ly, W2, H2, texMain.width, texMain.height, ppu);
                add(j0, cx, ty, "top", 6); add(j1, cx, ly, "tail", 5);
                mainSr = add(root, W2, H2, "main", 5);
                rig.monJoints = new[] { j0, j1 };
            }
            else if (kind == 17)   // 蘑菇：伞盖 + 左右脚 + 主体
            {
                float cy = by + bh * 0.42f, fy = by + bh * 0.86f, lx = cx - bw * 0.18f, rx = cx + bw * 0.18f;
                var j0 = MonJoint(root, cx, cy, W2, H2, texMain.width, texMain.height, ppu);
                var j1 = MonJoint(root, lx, fy, W2, H2, texMain.width, texMain.height, ppu);
                var j2 = MonJoint(root, rx, fy, W2, H2, texMain.width, texMain.height, ppu);
                add(j0, cx, cy, "cap", 6); add(j1, lx, fy, "footL", 4); add(j2, rx, fy, "footR", 4);
                mainSr = add(root, W2, H2, "main", 5);
                rig.monJoints = new[] { j0, j1, j2 };
            }
            else { Object.Destroy(container); return false; }
            rig.monPuppet = true; rig.monKind = kind;
            rig.bodyRenderer = mainSr != null ? mainSr : (fl.Count > 0 ? fl[0] : null);
            rig.flashRenderers = fl.ToArray();
            AttachMonCovers(rig, key, fl, MonGenericPivots(kind, bx, by, bw, bh), texMain.width, texMain.height, ppu);
            return fl.Count > 0;
        }

        // 与切件脚本一致的通用怪物关节枢轴像素列表（顺序 = rig.monJoints）
        static Vector2[] MonGenericPivots(int kind, float bx, float by, float bw, float bh)
        {
            float cx = bx + bw * 0.5f, rt = bx + bw;
            if (kind == 10) return new[] { new Vector2(cx, by + bh * 0.52f), new Vector2(bx + bw * 0.28f, by + bh * 0.80f), new Vector2(bx + bw * 0.72f, by + bh * 0.80f) };
            if (kind == 11) return new[] { new Vector2(cx - bw * 0.21f, by + bh * 0.42f), new Vector2(cx - bw * 0.55f, by + bh * 0.36f), new Vector2(cx + bw * 0.21f, by + bh * 0.42f), new Vector2(cx + bw * 0.55f, by + bh * 0.36f) };
            if (kind == 12 || kind == 16)
            {
                float hd = kind == 12 ? 0.27f : 0.25f, aw = kind == 12 ? 0.21f : 0.20f, ly = kind == 12 ? 0.68f : 0.66f;
                return new[] { new Vector2(cx, by + bh * hd), new Vector2(bx + bw * aw, by + bh * 0.34f), new Vector2(rt - bw * aw, by + bh * 0.34f), new Vector2(cx - bw * 0.15f, by + bh * ly), new Vector2(cx + bw * 0.15f, by + bh * ly) };
            }
            if (kind == 13) return new[] { new Vector2(bx + bw * 0.42f, by + bh * 0.38f), new Vector2(bx + bw * 0.74f, by + bh * 0.29f), new Vector2(bx + bw * 0.34f, by + bh * 0.63f), new Vector2(bx + bw * 0.65f, by + bh * 0.63f) };
            if (kind == 14) return new[] { new Vector2(cx, by + bh * 0.36f), new Vector2(cx - bw * 0.26f, by + bh * 0.42f), new Vector2(cx + bw * 0.26f, by + bh * 0.42f) };
            if (kind == 15) return new[] { new Vector2(cx, by + bh * 0.36f), new Vector2(cx, by + bh * 0.64f) };
            if (kind == 17) return new[] { new Vector2(cx, by + bh * 0.42f), new Vector2(cx - bw * 0.18f, by + bh * 0.86f), new Vector2(cx + bw * 0.18f, by + bh * 0.86f) };
            return null;
        }

        // 怪物关节遮盖补片：把原立绘关节处的像素圆片挂到关节上（sortingOrder 10，压在所有部件之上），转动时盖住切缝
        static void AttachMonCovers(BoneRig rig, string key, List<SpriteRenderer> fl, Vector2[] piv, float W, float H, float ppu)
        {
            if (rig.monJoints == null || piv == null) return;
            for (int i = 0; i < rig.monJoints.Length && i < piv.Length; i++)
            {
                var sp = LoadMonPart(key, "cover_" + i, ppu);
                if (sp == null) continue;
                var sr = MonPart(rig.monJoints[i], piv[i].x, piv[i].y, W, H, ppu, sp, 10);
                if (sr != null) fl.Add(sr);
            }
            rig.flashRenderers = fl.ToArray();
        }

        static Transform NewNode(GameObject parent, string name, Vector3 pos)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent.transform, false);
            t.localPosition = pos;
            return t;
        }

        static Color Shade(Color c, float mul)
        {
            return new Color(c.r * mul, c.g * mul, c.b * mul, c.a);
        }

        static SpriteRenderer AddSprite(GameObject parent, string name, Sprite sprite, Vector3 pos, Vector2 pivot, int order = 0)
        {
            var p = new GameObject(name);
            p.transform.SetParent(parent.transform, false);
            p.transform.localPosition = pos;
            var sr = p.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = order;
            return sr;
        }
    }
}
