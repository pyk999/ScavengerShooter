// 程序化 2D 分层骨骼：root→髋→躯干→头/双臂/披风，腿为髋→大腿→小腿→脚。
// 弓挂在手部节点，箭袋挂背部节点。待机呼吸、奔跑摆腿、拉弓放箭、受击闪白由代码关键帧驱动。
using System.Collections.Generic;
using UnityEngine;

namespace Scavenger
{
    public class BoneRig : MonoBehaviour
    {
        // 关节（世界空间由 Transform 层级天然表达）
        public Transform hip;
        public Transform torso;
        public Transform head;
        public Transform armFront;   // 前臂（持弓）
        public Transform armBack;    // 后臂（拉弦）
        public Transform legLThigh, legLShin, legLFoot;
        public Transform legRThigh, legRShin, legRFoot;
        public Transform bow;        // 弓
        public Transform quiver;     // 箭袋

        public SpriteRenderer bodyRenderer; // 用于受击闪白

        // 动画参数
        float walkPhase;
        float breathePhase;
        float drawAmount;      // 0..1 拉弓程度
        float recoilAmount;    // 射击后坐
        float hitFlashTimer;

        // 主动技能（Shift）骨骼动作：技能释放后的一小段姿态变化
        float skillAnimTimer;
        int skillAnimStyle;
        Vector2 skillAnimDir;

        // 记录静止姿态的基准旋转
        Dictionary<Transform, Quaternion> restRot = new Dictionary<Transform, Quaternion>();
        Dictionary<Transform, Vector3> restPos = new Dictionary<Transform, Vector3>();
        Dictionary<Transform, Vector3> restScale = new Dictionary<Transform, Vector3>();

        public bool IsMoving;
        public bool IsDrawing;
        public float AimX; // 面向（-1 左 / +1 右）
        public int heroStyle;   // 0 岚 / 1 梅 / 2 砚 / 3 影：四名角色的走位与待机动作各有风格
        public int animStyle;   // 怪物动作模块：0=主角默认；1..15 = 史莱姆/蝙蝠/狼/蘑菇/蜥蜴/蝎/鹰/木乃伊/骷髅/幽灵/骑士/小鬼/蜘蛛/甲虫/大Boss
        public float attackTimer;   // 出招压扁计时（Enemy 每帧把 miniAnim 赋进来）

        // ---- 真·2D 分肢体骨骼：头 / 躯干 / 前臂(持武器) / 后臂 / 左腿 / 右腿 各自绕关节独立转动 ----
        public Transform animRoot;          // 整身动作（跳跃/倾斜/缩放）作用的节点（默认 bodyRenderer.transform）
        public bool isPuppet;
        public Transform pHead, pArmF, pArmB, pLegL, pLegR;   // 颈/肩/髋 一级关节
        public Transform eArmF, eArmB, kLegL, kLegR;          // 肘/膝 二级关节
        public Transform wArmF, wArmB;                         // 腕关节（持弓手/拉弦手各自压腕、翻腕）
        // ---- 黄昏之翼（双翼两段关节：肩根关节 + 翼肘关节，各自扇动形成波浪）----
        public GameObject wingsRoot;
        public Transform wR0, wR1, wL0, wL1;
        public bool ShowWings, WingFlying;
        float wingPhase;

        // ---- 怪物多关节纸偶（关卡1：史莱姆/蝙蝠/狼/蘑菇 拆件骨架）----
        public bool monPuppet;
        public int monKind;          // 0 史莱姆 1 蝙蝠 2 狼 3 蘑菇
        public Transform[] monJoints;
        float monPhase;
        public SpriteRenderer[] flashRenderers;
        float pWalk;            // 分肢体步态相位
        float pMoveBlend;       // 起步/停步平滑

        void Start()
        {
            CaptureRest();
        }

        void CaptureRest()
        {
            restRot.Clear();
            restPos.Clear();
            restScale.Clear();
            var all = GetComponentsInChildren<Transform>(true);
            foreach (var t in all)
            {
                if (t == transform) continue;
                restRot[t] = t.localRotation;
                restPos[t] = t.localPosition;
                restScale[t] = t.localScale;
            }
        }

        public void SetPose(Vector2 move, bool moving, bool drawing, float aimX)
        {
            IsMoving = moving;
            IsDrawing = drawing;
            // 移动方向最高优先级：只要本帧有左右移动输入，骨骼层就强制朝移动方向（任何瞄准/技能/后摇都不能把正在按 D 向右走的人翻成朝左）
            if (moving && Mathf.Abs(move.x) > 0.01f) AimX = Mathf.Sign(move.x);
            else AimX = Mathf.Abs(aimX) < 0.01f ? AimX : Mathf.Sign(aimX);
        }

        public void TriggerShoot(float recoil = 0.2f)
        {
            recoilAmount = Mathf.Max(recoilAmount, recoil);
        }

        public void TriggerHit()
        {
            hitFlashTimer = 0.12f;
        }

        // 主动技能骨骼动作：每个角色一套（岚 前滚翻抱膝 / 梅 压低烈焰前扑 / 砚 扎马步下蹲 / 影 收身晃动）
        public void TriggerSkill(int style, Vector2 dir)
        {
            skillAnimStyle = style;
            skillAnimDir = dir.sqrMagnitude > 0.01f ? dir.normalized : Vector2.right;
            skillAnimTimer = 0.36f;
        }

        // ===== 怪物动作模块：不同怪物有不同的程序化动作（缩放/旋转/位移，单张立绘也能动）=====
        void ApplyEnemyAnim(Transform bt)
        {
            // 整体放慢：之前形状变化太快（史莱姆挤压 ~0.35s 一次），统一乘 0.55 倍速
            const float AnimSpeed = 0.55f;
            float t = Time.time * AnimSpeed;
            float wp = walkPhase * AnimSpeed;
            float sx = 1f, sy = 1f, rot = 0f, dx = 0f, dy = 0f;
            bool moving = IsMoving;
            switch (animStyle)
            {
                case 1: // 史莱姆：软体挤压弹跳（压扁 → 拉长，落地再压扁）
                    {
                        float ph = Mathf.Sin(wp * 1.3f + t * 1.5f);
                        sy = 1f + 0.16f * ph; sx = 1f - 0.11f * ph;
                        dy = Mathf.Abs(Mathf.Sin(wp * 0.65f + t * 0.8f)) * (moving ? 6f : 1.5f);
                        break;
                    }
                case 2: // 蝙蝠：扑翼悬停，上下快速抖动 + 左右倾斜
                    dy = Mathf.Sin(t * 7f) * 5f;
                    rot = Mathf.Sin(t * 7f) * 7f * (AimX >= 0f ? 1f : -1f);
                    sy = 1f + 0.06f * Mathf.Sin(t * 14f);
                    break;
                case 3: // 狼：奔跑前倾 + 快节奏起伏
                    dy = moving ? Mathf.Abs(Mathf.Sin(wp * 1.1f)) * 5f : Mathf.Sin(t * 2f) * 1.2f;
                    rot = (moving ? -10f : 0f) * AimX + Mathf.Sin(wp * 1.1f) * 3f;
                    break;
                case 4: // 蘑菇怪：缓慢左右摇摆 + 呼吸
                    rot = Mathf.Sin(t * 1.8f) * 5f;
                    dy = Mathf.Sin(t * 1.8f) * 2.5f;
                    sx = 1f + 0.03f * Mathf.Sin(t * 1.8f);
                    break;
                case 5: // 蜥蜴：贴地爬行，左右扭动
                    rot = Mathf.Sin(wp * 1.6f) * 7f;
                    dy = Mathf.Abs(Mathf.Sin(wp * 0.8f)) * 2.5f;
                    dx = Mathf.Sin(wp * 0.8f) * 2f;
                    break;
                case 6: // 蝎子：小碎步快速抖动 + 尾刺后仰
                    rot = 6f * AimX + Mathf.Sin(t * 16f) * 3f;
                    dy = Mathf.Abs(Mathf.Sin(t * 16f)) * 2.5f;
                    break;
                case 7: // 鹰：展翅滑翔
                    dy = Mathf.Sin(t * 3f) * 4f;
                    rot = Mathf.Sin(t * 1.5f) * 5f;
                    break;
                case 8: // 木乃伊：僵硬地左右摇晃
                    rot = Mathf.Sin(t * 2.5f) * 6f;
                    dy = Mathf.Abs(Mathf.Sin(t * 2.5f)) * 2f;
                    break;
                case 9: // 骷髅：咔哒咔哒的抖动
                    rot = Mathf.Sin(t * 10f) * 4f;
                    dy = Mathf.Abs(Mathf.Sin(t * 10f)) * 3f;
                    break;
                case 10: // 幽灵：缓缓漂浮，左右游移
                    dy = Mathf.Sin(t * 2.2f) * 6f;
                    dx = Mathf.Sin(t * 1.1f) * 3f;
                    rot = Mathf.Sin(t * 1.1f) * 4f;
                    break;
                case 11: // 骑士：沉重踏步
                    dy = Mathf.Abs(Mathf.Sin(t * 4.5f)) * 4f;
                    rot = Mathf.Sin(t * 4.5f) * 3f;
                    break;
                case 12: // 小鬼：蹦蹦跳跳
                    dy = Mathf.Abs(Mathf.Sin(t * 8f)) * 5f;
                    rot = Mathf.Sin(t * 8f) * 6f;
                    break;
                case 13: // 蜘蛛：快速爬行抖动
                    rot = Mathf.Sin(t * 12f) * 4f;
                    dy = Mathf.Abs(Mathf.Sin(t * 12f)) * 2f;
                    break;
                case 14: // 甲虫：缓慢沉重的爬动
                    rot = Mathf.Sin(t * 3f) * 3f;
                    dy = Mathf.Abs(Mathf.Sin(t * 3f)) * 2f;
                    break;
                case 15: // 关底大 Boss：沉重呼吸 + 缓慢摆动
                    sx = 1f + 0.03f * Mathf.Sin(t * 1.6f);
                    sy = 1f - 0.03f * Mathf.Sin(t * 1.6f);
                    rot = Mathf.Sin(t * 1.2f) * 3f;
                    break;
            }
            // 动作模组二次细化：按物种类型叠加次级律动（扑翼带动侧倾 / 四足踏步起伏 / 人形摆臂扭肩 / 蓄力呼吸）
            float idleW = moving ? 1f : 0.45f;
            switch (animStyle)
            {
                case 2: case 6: case 14:
                    rot += Mathf.Sin(t * 7f) * 3f;
                    sx *= 1f + 0.035f * Mathf.Sin(t * 14f);
                    break;
                case 3: case 4: case 5: case 12: case 13:
                    dy += Mathf.Abs(Mathf.Sin(t * 9f)) * 1.6f * idleW;
                    rot += Mathf.Sin(t * 4.5f) * 2.2f;
                    break;
                case 7: case 8: case 9: case 10: case 11:
                    rot += Mathf.Sin(t * 5.2f) * 2.6f * idleW;
                    sx *= 1f + 0.02f * Mathf.Sin(t * 9f);
                    break;
                default:
                    if (animStyle > 0) rot += Mathf.Sin(t * 1.3f) * 2f;
                    break;
            }
            // 出招动作：短暂压扁再弹起（Enemy.miniAnim 传入 attackTimer）
            if (attackTimer > 0f)
            {
                float sq = 1f + 0.14f * Mathf.Sin(Mathf.Clamp01(attackTimer / 0.25f) * Mathf.PI);
                sy *= sq; sx *= 1f + (1f - sq) * 0.5f;
            }
            bt.localPosition = new Vector3(dx, dy, 0f);
            bt.localRotation = Quaternion.Euler(0f, 0f, rot);
            bt.localScale = new Vector3(sx, sy, 1f);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            breathePhase += dt * (IsMoving ? 6f : 2.2f);
            walkPhase += dt * (IsMoving ? 14f : 0f);

            // 拉弓趋近目标
            float targetDraw = IsDrawing ? 1f : 0f;
            drawAmount = Mathf.MoveTowards(drawAmount, targetDraw, dt * 12f);
            recoilAmount = Mathf.MoveTowards(recoilAmount, 0f, dt * 2.2f);

            // ---- 整体动作（跳跃/倾斜/缩放作用在身体容器上；拆分骨骼时各肢体另有独立动作）----
            var bt = animRoot != null ? animRoot : (bodyRenderer != null ? bodyRenderer.transform : null);
            if (bt != null)
            {
                if (animStyle > 0)
                {
                    // 怪物：按 animStyle 走各自的动作模块（史莱姆软体弹跳、蝙蝠扑翼、幽灵漂浮、骑士重踏…）
                    ApplyEnemyAnim(bt);
                }
                else
                {
                    if (IsMoving)
                    {
                        // 四套自然走路：不靠夸张蹦跳，改为各自的步频/重心/摆幅 + 腿臂反相摆动
                        float sp = Mathf.Sin(walkPhase), cp = Mathf.Cos(walkPhase);
                        float hop, sway, bodyRot;
                        if (heroStyle == 0)
                        {
                            // 岚 · 轻快游侠步：小跳有弹性、身体前倾、摆动极小，短促利落
                            hop = Mathf.Abs(sp) * 3.0f;
                            sway = sp * 1.2f;
                            bodyRot = -5.5f + Mathf.Sin(walkPhase * 2f) * 1.0f;
                        }
                        else if (heroStyle == 1)
                        {
                            // 梅 · 火舞步行：慢半拍的从容摆胯 + 轻微后仰，不再大幅左右甩动
                            hop = Mathf.Abs(sp) * 2.0f;
                            sway = Mathf.Sin(walkPhase * 0.5f) * 2.2f;
                            bodyRot = -4.5f + Mathf.Sin(walkPhase * 0.5f) * 1.8f;
                        }
                        else if (heroStyle == 2)
                        {
                            // 砚 · 重甲踏步：几乎不离地的压实步，落脚时整身下沉重踩，摆动很稳
                            hop = Mathf.Abs(sp) * 0.8f - Mathf.Pow(Mathf.Abs(cp), 4f) * 1.4f;
                            sway = sp * 0.5f;
                            bodyRot = -2.2f + sp * 0.7f;
                        }
                        else
                        {
                            // 影 · 暗影滑步：脚不落地般轻轻悬浮，上下起伏慢而浅，贴身滑行
                            hop = 1.3f + Mathf.Sin(walkPhase * 0.5f) * 1.1f;
                            sway = Mathf.Sin(walkPhase * 0.5f) * 1.8f;
                            bodyRot = -4.8f + sp * 1.2f;
                        }
                        bt.localPosition = new Vector3(sway, hop, 0f);
                        bt.localRotation = Quaternion.Euler(0f, 0f, bodyRot * AimX);
                    }
                    else
                    {
                        // 待机呼吸：砚沉稳、影飘忽
                        float breathe = Mathf.Sin(breathePhase) * (heroStyle == 2 ? 0.8f : heroStyle == 3 ? 1.8f : heroStyle == 1 ? 1.9f : 1.2f);
                        float floatX = heroStyle == 3 ? Mathf.Sin(breathePhase * 0.7f) * 1.5f : heroStyle == 1 ? Mathf.Sin(breathePhase * 0.65f) * 2.6f : 0f;
                        bt.localPosition = new Vector3(floatX, breathe, 0f);
                        // 梅待机时轻轻摆动火焰身姿（其余角色保持呼吸起伏即可）
                        bt.localRotation = heroStyle == 1 ? Quaternion.Euler(0f, 0f, Mathf.Sin(breathePhase * 0.8f) * 2.6f) : Quaternion.identity;
                    }
                    // 射击后坐：身体略微下压再回弹（TriggerShoot 设置 recoilAmount）
                    if (recoilAmount > 0f)
                    {
                        float k = Mathf.Clamp01(recoilAmount / 0.12f);
                        bt.localPosition += new Vector3(0f, -1.6f * k, 0f);
                    }

                    // ---- 主动技能（Shift）骨骼动作：叠加在常规姿态上，结束后自动回归 ----
                    // 注意：身体节点的基准缩放不是 1（CharacterFactory 把立绘横向压到 74.5 宽），必须乘在基准上
                    Vector3 baseS = restScale.TryGetValue(bt, out var rs) ? rs : Vector3.one;
                    // 朝向转向：目标/移动方向朝左时整身（含拆分骨骼各部件与关节）水平镜像，朝右时恢复
                    if (AimX < 0f) baseS.x = -baseS.x;
                    bt.localScale = baseS;
                    if (skillAnimTimer > 0f)
                    {
                        skillAnimTimer -= dt;
                        float k = Mathf.Clamp01(skillAnimTimer / 0.36f);   // 1 → 0
                        float punch = Mathf.Sin(k * Mathf.PI);              // 0→1→0 的弹性曲线
                        float sgn = skillAnimDir.x >= 0f ? 1f : -1f;
                        switch (skillAnimStyle)
                        {
                            case 0: // 岚 · 疾风步：前滚翻！整身顺冲刺方向滚动 360°（朝右顺时针 / 朝左逆时针），抱膝收身压成球
                                {
                                    float rp = 1f - k;                              // 0 → 1 滚动进度
                                    float roll = rp * rp * (3f - 2f * rp);          // 平滑起停
                                    float tuck = Mathf.Sin(rp * Mathf.PI);          // 0→1→0 团身程度
                                    bt.localRotation = Quaternion.Euler(0f, 0f, -360f * sgn * roll);
                                    bt.localScale = new Vector3(baseS.x * (1f + 0.06f * tuck), baseS.y * (1f - 0.20f * tuck), baseS.z);
                                    bt.localPosition += new Vector3(sgn * 6f * tuck, 5f * tuck, 0f);   // 滚动时轻轻离地的小弧线
                                }
                                break;
                            case 1: // 梅 · 烈焰回旋冲刺：整身化作火轮连转两圈（720°），火焰般膨胀，甩臂拖腿
                                {
                                    float rp = 1f - k;
                                    float spin = rp * rp * (3f - 2f * rp);
                                    float flare = Mathf.Sin(rp * Mathf.PI);
                                    bt.localRotation = Quaternion.Euler(0f, 0f, -720f * sgn * spin);
                                    bt.localScale = new Vector3(baseS.x * (1f + 0.16f * flare), baseS.y * (1f + 0.05f * flare), baseS.z);
                                    bt.localPosition += new Vector3(sgn * 4f * flare, 3f * flare, 0f);
                                }
                                break;
                            case 2: // 砚 · 磐石壁垒·震地：先沉身蓄力下蹲（0~38%）→ 举盾猛然起身砸地（→68%）→ 落定（→100%）
                                {
                                    float rp = 1f - k;
                                    float charge = Mathf.Clamp01(rp / 0.38f);
                                    float burstT = Mathf.Clamp01((rp - 0.38f) / 0.30f);
                                    float settle = Mathf.Clamp01((rp - 0.68f) / 0.32f);
                                    float crouch = charge * (1f - burstT);
                                    float pop = Mathf.Sin(burstT * Mathf.PI) * (1f - settle * 0.5f);
                                    float sY = 1f - 0.20f * crouch + 0.14f * pop;
                                    float sX = 1f + 0.16f * crouch - 0.06f * pop;
                                    bt.localRotation = Quaternion.identity;
                                    bt.localScale = new Vector3(baseS.x * sX, baseS.y * sY, baseS.z);
                                    bt.localPosition += new Vector3(0f, -3.5f * crouch + 6f * pop, 0f);
                                }
                                break;
                            default: // 影 · 影遁·化影瞬闪：身体拉成贴地斜掠的细长暗影（横向拉长、纵向压薄），带残影抖动
                                {
                                    float rp = 1f - k;
                                    float streak = Mathf.Sin(Mathf.Clamp01(rp / 0.75f) * Mathf.PI);
                                    float jitter = Mathf.Sin(rp * 42f) * 3f * streak;
                                    bt.localRotation = Quaternion.Euler(0f, 0f, (-18f * sgn + jitter) * streak);
                                    bt.localScale = new Vector3(baseS.x * (1f + 0.34f * streak), baseS.y * (1f - 0.30f * streak), baseS.z);
                                    bt.localPosition += new Vector3(sgn * 9f * streak, 2.5f * streak, 0f);
                                }
                                break;
                        }
                    }
                }
            }

            // 分肢体骨骼：手臂 / 腿 / 头 各自绕关节摆动（不再是整张图一起动）
            if (isPuppet) UpdatePuppet(dt);
            if (monPuppet) UpdateMonsterPuppet(dt);

            // 受击闪白（拆分部件一起闪）
            if (hitFlashTimer > 0f)
            {
                hitFlashTimer -= dt;
                SetFlash(Color.Lerp(Color.white, Color.red, hitFlashTimer / 0.12f * 3f));
            }
            else SetFlash(Color.white);
        }

        void SetFlash(Color c)
        {
            if (flashRenderers != null && flashRenderers.Length > 0)
            {
                for (int i = 0; i < flashRenderers.Length; i++) if (flashRenderers[i] != null) flashRenderers[i].color = c;
            }
            else if (bodyRenderer != null) bodyRenderer.color = c;
        }

        // 怪物多关节动作模组（各部位绕自己的关节独立转动）
        void UpdateMonsterPuppet(float dt)
        {
            if (monJoints == null) return;
            monPhase += dt;
            float t = Time.time;
            switch (monKind)
            {
                case 0: // 史莱姆：顶叶摇晃、两只小手交替拍、两只小脚交替蹬
                    SetPartZ(monJoints[0], Mathf.Sin(t * 3.2f) * 6f);
                    SetPartZ(monJoints[1], Mathf.Sin(t * 5.5f) * 5f);
                    SetPartZ(monJoints[2], -Mathf.Sin(t * 5.5f) * 5f);
                    SetPartZ(monJoints[3], Mathf.Sin(t * 7f) * 5f);
                    SetPartZ(monJoints[4], -Mathf.Sin(t * 7f) * 5f);
                    break;
                case 1: // 蝙蝠：内翼绕肩、外翼滞后绕翼肘（扇动波浪），左右镜像
                    {
                        float w = monPhase * 10f; float s = Mathf.Sin(w);
                        SetPartZ(monJoints[0], -s * 17f); SetPartZ(monJoints[2], s * 17f);
                        SetPartZ(monJoints[1], -Mathf.Sin(w - 1.0f) * 10f); SetPartZ(monJoints[3], Mathf.Sin(w - 1.0f) * 10f);
                    }
                    break;
                case 2: // 狼：头点动、尾巴摇摆、前后腿交替踏（四足行走）
                    {
                        float w = monPhase * 9f; float s = Mathf.Sin(w);
                        SetPartZ(monJoints[0], Mathf.Sin(w * 0.5f) * 5f + 2f);
                        SetPartZ(monJoints[1], Mathf.Sin(w * 1.3f) * 5f);
                        SetPartZ(monJoints[2], s * 10f); SetPartZ(monJoints[3], -s * 10f);
                    }
                    break;
                case 3: // 蘑菇：伞盖弹性点头、两只小脚交替迈步
                case 17:
                    SetPartZ(monJoints[0], Mathf.Sin(t * 3.6f) * 6f);
                    SetPartZ(monJoints[1], Mathf.Sin(t * 8f) * 10f);
                    SetPartZ(monJoints[2], -Mathf.Sin(t * 8f) * 10f);
                    break;
                case 10: // 史莱姆系（后续关卡/精英）：顶盖晃动 + 两侧软足交替鼓动
                    SetPartZ(monJoints[0], Mathf.Sin(t * 4.5f) * 5f);
                    SetPartZ(monJoints[1], Mathf.Sin(t * 7f) * 10f);
                    SetPartZ(monJoints[2], -Mathf.Sin(t * 7f) * 10f);
                    break;
                case 11: // 翼类（鹰/大蝙蝠/小恶魔等）：双翼两段关节扇动
                    {
                        float w = monPhase * 9f; float s = Mathf.Sin(w);
                        SetPartZ(monJoints[0], -s * 15f); SetPartZ(monJoints[2], s * 15f);
                        SetPartZ(monJoints[1], -Mathf.Sin(w - 0.9f) * 9f); SetPartZ(monJoints[3], Mathf.Sin(w - 0.9f) * 9f);
                    }
                    break;
                case 12: // 人形（木乃伊/骷髅/骑士/小鬼/火灵）：点头、摆臂、迈腿
                    {
                        float w = monPhase * 9f; float s = Mathf.Sin(w);
                        SetPartZ(monJoints[0], Mathf.Sin(w * 0.5f) * 3f + 1.5f);
                        SetPartZ(monJoints[1], s * 5f); SetPartZ(monJoints[2], -s * 5f);
                        SetPartZ(monJoints[3], -s * 10f); SetPartZ(monJoints[4], s * 10f);
                    }
                    break;
                case 13: // 四足侧视（狼/蜥蜴类）：点头、尾摆、前腿后腿交替
                    {
                        float w = monPhase * 9f; float s = Mathf.Sin(w);
                        SetPartZ(monJoints[0], Mathf.Sin(w * 0.5f) * 5f + 2f);
                        SetPartZ(monJoints[1], Mathf.Sin(w * 1.3f) * 15f);
                        SetPartZ(monJoints[2], s * 9f); SetPartZ(monJoints[3], -s * 9f);
                    }
                    break;
                case 14: // 正面多足（蝎/蜘蛛/甲虫）：头甲点动 + 两侧肢脚交替划动
                    {
                        float w = monPhase * 8f; float s = Mathf.Sin(w);
                        SetPartZ(monJoints[0], Mathf.Sin(w * 0.5f) * 4f);
                        SetPartZ(monJoints[1], s * 9f); SetPartZ(monJoints[2], -s * 9f);
                    }
                    break;
                case 15: // 幽灵：上身轻飘 + 下摆鱼尾式摆动
                    SetPartZ(monJoints[0], Mathf.Sin(t * 2.6f) * 5f);
                    SetPartZ(monJoints[1], Mathf.Sin(t * 4.2f) * 5f);
                    break;
                case 16: // 大 Boss：缓慢蓄力（头低垂/双臂起落/双腿微踏）
                    {
                        float w = monPhase * 4.5f; float s = Mathf.Sin(w);
                        SetPartZ(monJoints[0], Mathf.Sin(w * 0.5f) * 3f);
                        SetPartZ(monJoints[1], s * 10f); SetPartZ(monJoints[2], -s * 10f);
                        SetPartZ(monJoints[3], -s * 5f); SetPartZ(monJoints[4], s * 5f);
                    }
                    break;
                default:
                    break;
            }
        }

        static void SetPartZ(Transform t, float deg)
        {
            if (t != null) t.localRotation = Quaternion.Euler(0f, 0f, deg);
        }

        // 分肢体骨骼驱动（三级关节 + 每角色专属拉弓架势）：腿=髋→膝→小腿；臂=肩→肘→前臂→腕→手+武器
        void UpdatePuppet(float dt)
        {
            // ---- 翅膀：有祝福才显示；飞行时大幅快扇，地面时缓慢收展（两段关节相位错开）----
            if (wingsRoot != null && wingsRoot.activeSelf != ShowWings) wingsRoot.SetActive(ShowWings);
            if (wingsRoot != null && wingsRoot.activeSelf)
            {
                wingPhase += dt * (WingFlying ? 11f : 3.0f);
                float fs = Mathf.Sin(wingPhase);
                // 翼根固定在左右上背不动；只做小幅对称扇动（不再大幅摆动让翅膀看起来“跑位”）
                float amp = WingFlying ? 6f : 3f;   // 翼根固定在肩胛外侧，只做几乎不可察的小幅呼吸式扇动
                SetPartZ(wR0,  fs * amp);                  SetPartZ(wL0, -fs * amp);
                SetPartZ(wR1,  Mathf.Sin(wingPhase - 0.9f) * amp * 1.15f);
                SetPartZ(wL1, -Mathf.Sin(wingPhase - 0.9f) * amp * 1.15f);
            }
            pMoveBlend = Mathf.MoveTowards(pMoveBlend, IsMoving ? 1f : 0f, dt * 9f);
            // 每角色不同步频：岚快（14/s）、梅稳（10.5/s）、砚沉（8.5/s）、影飘（10.8/s）
            float walkRate = heroStyle == 0 ? 14f : heroStyle == 1 ? 10.5f : heroStyle == 2 ? 8.5f : 10.8f;
            pWalk += dt * (IsMoving ? walkRate : 0f);
            walkPhase = pWalk;   // 整身起伏与腿/臂步态严格同频（之前 walkPhase 固定 14/s，梅/砚/影身体与腿会错拍）
            float s = Mathf.Sin(pWalk);
            float br = Mathf.Sin(breathePhase);
            float mv = pMoveBlend;
            float draw = drawAmount;

            // ===== 每角色专属的拉弓架势（朝左时整身镜像，左右效果对称；松弦后由 recoil/回弹归位）=====
            float dShF, dShB, dElF, dElB, dWrF, dWrB, dHead, kneeExtra, legDrawF, legDrawB;
            switch (heroStyle)
            {
                case 0:  // 岚 · 疾风快弓：起手快而轻，前臂高抬、后手小而快地弹弦，弓腕利落上挑，前弓后蹬
                    dShF = 8f; dShB = -8f; dElF = 30f; dElB = 24f; dWrF = 8f; dWrB = -8f; dHead = -2f; kneeExtra = 3f; legDrawF = -6f; legDrawB = 5f; break;
                case 1:  // 梅 · 焚蚀重弓：动作幅度更大——沉肩压腕、深拉重弓、屈膝沉重心、拉弓时昂首蓄焰
                    dShF = 14f; dShB = -22f; dElF = 44f; dElB = 50f; dWrF = 14f; dWrB = -16f; dHead = 4f; kneeExtra = 11f; legDrawF = -8f; legDrawB = 8f; break;
                case 2:  // 砚 · 铁壁架盾：持弓手小幅抬肘稳弓，盾臂上抬屈肘护在身前，双腿开立如磐石，几乎不后坐
                    dShF = 4f; dShB = 6f; dElF = 16f; dElB = 22f; dWrF = 4f; dWrB = -4f; dHead = 0f; kneeExtra = 4f; legDrawF = -8f; legDrawB = 8f; break;
                default: // 影 · 暗影疾射：弓臂近乎打直、后手高拉翻腕，压低身形侧身快射
                    dShF = 6f; dShB = -18f; dElF = 20f; dElB = 40f; dWrF = 12f; dWrB = -14f; dHead = -3f; kneeExtra = 10f; legDrawF = -10f; legDrawB = 8f; break;
            }
            // 走路步幅：岚轻快大步 / 梅从容 / 砚短促沉重 / 影长而轻
            float legAmp = heroStyle == 0 ? 19f : heroStyle == 1 ? 17f : heroStyle == 2 ? 12f : 15f;
            float kneeAmp = heroStyle == 0 ? 28f : heroStyle == 1 ? 23f : heroStyle == 2 ? 19f : 25f;
            float armFAmp = heroStyle == 0 ? 9f : heroStyle == 1 ? 7f : heroStyle == 2 ? 3f : 5f;
            float armBAmp = heroStyle == 0 ? 15f : heroStyle == 1 ? 12f : heroStyle == 2 ? 6f : 9f;

            // ---- 腿：髋摆大腿 + 膝屈小腿；拉弓时叠加各角色专属站桩/沉膝 ----
            // 膝盖屈伸相位略提前 0.25 rad：抬脚/落脚的膝关节先于髋到位，步态更像有重心转移
            float kw = pWalk + 0.25f;
            float flexL = kneeAmp * Mathf.Clamp01(Mathf.Cos(kw)) * mv + kneeExtra * draw;
            float flexR = kneeAmp * Mathf.Clamp01(-Mathf.Cos(kw)) * mv + kneeExtra * draw;
            SetPartZ(pLegL,  s * legAmp * mv + legDrawF * draw);
            SetPartZ(pLegR, -s * legAmp * mv + legDrawB * draw);
            SetPartZ(kLegL, -flexL);
            SetPartZ(kLegR, -flexR);

            // ---- 手臂：上臂绕肩 + 前臂绕肘 + 手/武器绕腕 ----
            float armF =  s * armFAmp * mv + br * 0.8f * (1f - mv) + dShF * draw;
            float armB = -s * armBAmp * mv - br * 0.8f * (1f - mv) + dShB * draw;
            if (recoilAmount > 0f) armF -= Mathf.Clamp01(recoilAmount / 0.12f) * 3f;
            float elbF = (5f + 6f * Mathf.Max(0f, -s)) * mv + br * 1.2f * (1f - mv) + dElF * draw;
            float elbB = (6f + 8f * Mathf.Max(0f,  s)) * mv - br * 1.2f * (1f - mv) + dElB * draw;
            if (recoilAmount > 0f) elbF -= Mathf.Clamp01(recoilAmount / 0.12f) * 8f;
            if (skillAnimTimer > 0f)
            {
                float k = Mathf.Clamp01(skillAnimTimer / 0.36f);
                float punch = Mathf.Sin(k * Mathf.PI);
                if (skillAnimStyle == 0)
                {
                    // 岚 · 前滚翻抱膝：双臂内收屈肘护头、双腿上抬屈膝团起、压腕低头
                    armF += 10f * punch; armB += 12f * punch;
                    elbF += 38f * punch; elbB += 42f * punch;
                    dWrF += 10f * punch; dWrB -= 8f * punch; dHead += 8f * punch;
                    SetPartZ(pLegL, s * legAmp * mv + legDrawF * draw + 22f * punch);
                    SetPartZ(pLegR, -s * legAmp * mv + legDrawB * draw + 18f * punch);
                    SetPartZ(kLegL, -flexL - 40f * punch);
                    SetPartZ(kLegR, -flexR - 40f * punch);
                }
                else if (skillAnimStyle == 1)
                {
                    // 梅 · 烈焰回旋：双臂向两侧甩开、肘部舒展、翻腕，双腿向后拖曳屈膝，像火焰旋轮
                    armF += 36f * punch; armB -= 34f * punch;
                    elbF -= 18f * punch; elbB -= 22f * punch;
                    dWrF += 16f * punch; dWrB -= 16f * punch; dHead -= 5f * punch;
                    SetPartZ(pLegL, s * legAmp * mv + legDrawF * draw - 18f * punch);
                    SetPartZ(pLegR, -s * legAmp * mv + legDrawB * draw - 14f * punch);
                    SetPartZ(kLegL, -flexL - 26f * punch);
                    SetPartZ(kLegR, -flexR - 22f * punch);
                }
                else if (skillAnimStyle == 2)
                {
                    // 砚 · 磐石震地：举盾臂（前臂+盾）上举后砸下，另一手护在身侧；双腿开立马步、屈膝下沉再蹬起
                    float rp2 = 1f - k;
                    float shieldUp = rp2 < 0.38f ? Mathf.SmoothStep(0f, 1f, rp2 / 0.38f) : 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((rp2 - 0.38f) / 0.30f));
                    armF += 78f * shieldUp; elbF += 24f * shieldUp;
                    armB -= 12f * punch; elbB += 26f * punch;
                    dWrF += 10f * shieldUp;
                    SetPartZ(pLegL, s * legAmp * mv + legDrawF * draw - 12f * punch);
                    SetPartZ(pLegR, -s * legAmp * mv + legDrawB * draw + 12f * punch);
                    SetPartZ(kLegL, -flexL - 22f * punch);
                    SetPartZ(kLegR, -flexR - 22f * punch);
                    dHead += 6f * punch;
                }
                else
                {
                    // 影 · 化影瞬闪：双臂向后掠成流线、肘部伸直、手腕轻抖，双腿并拢后拖，身体压扁成暗影刃
                    armF -= 26f * punch; armB -= 24f * punch;
                    elbF -= 10f * punch; elbB -= 12f * punch;
                    dWrF += 16f * punch; dWrB -= 10f * punch; dHead -= 5f * punch;
                    SetPartZ(pLegL, s * legAmp * mv + legDrawF * draw - 12f * punch);
                    SetPartZ(pLegR, -s * legAmp * mv + legDrawB * draw - 10f * punch);
                    SetPartZ(kLegL, -flexL - 14f * punch);
                    SetPartZ(kLegR, -flexR - 12f * punch);
                }
            }
            if (hitFlashTimer > 0f) { float hk = Mathf.Clamp01(hitFlashTimer / 0.12f); armF -= 8f * hk; armB -= 8f * hk; elbF += 12f * hk; elbB += 10f * hk; }
            // ---- 关节拖尾：肩先动 → 肘延迟 0.7rad → 腕再延迟（走路时更细的层次）----
            if (mv > 0.001f)
            {
                float lagA = Mathf.Cos(pWalk - 0.7f) * mv;
                float lagE = Mathf.Sin(pWalk - 1.25f) * mv;
                float armLag = heroStyle == 0 ? 2.2f : heroStyle == 1 ? 1.5f : heroStyle == 2 ? 0.7f : 1.8f;
                float elbowLag = heroStyle == 0 ? 4.2f : heroStyle == 1 ? 3.2f : heroStyle == 2 ? 1.4f : 3.4f;
                armF += lagA * armLag; armB -= lagA * armLag * 0.8f;
                elbF += lagE * elbowLag; elbB -= lagE * elbowLag * 0.8f;
            }
            SetPartZ(pArmF, armF);
            SetPartZ(pArmB, armB);
            SetPartZ(eArmF, elbF);
            SetPartZ(eArmB, elbB);
            // ---- 手腕：每角色压腕/翻腕幅度不同；放箭后坐时手腕回弹（岚/影脆、砚稳）----
            float wrF = dWrF * draw + s * 5f * mv + br * 1.5f * (1f - mv);
            float wrB = dWrB * draw - s * 7f * mv - br * 1.5f * (1f - mv);
            if (mv > 0.001f)
            {
                float lagW = Mathf.Sin(pWalk - 1.6f) * mv;   // 手腕比肘再慢半拍，像自然甩手
                wrF += lagW * (heroStyle == 0 ? 3.2f : heroStyle == 1 ? 2.4f : heroStyle == 2 ? 0.9f : 2.8f);
                wrB -= lagW * (heroStyle == 0 ? 2.2f : heroStyle == 1 ? 1.8f : heroStyle == 2 ? 0.7f : 2.0f);
            }
            if (recoilAmount > 0f)
            {
                float rk = Mathf.Clamp01(recoilAmount / 0.12f);
                wrF -= rk * (heroStyle == 0 ? 14f : heroStyle == 1 ? 17f : heroStyle == 2 ? 4f : 16f);
                wrB -= rk * (heroStyle == 0 ? 6f : heroStyle == 1 ? 13f : heroStyle == 2 ? 2f : 9f);
            }
            if (hitFlashTimer > 0f) wrF -= Mathf.Clamp01(hitFlashTimer / 0.12f) * 8f;
            float idle = 1f - mv;
            if (heroStyle == 0) wrF += Mathf.Sin(Time.time * 2.2f) * 3f * idle;
            else if (heroStyle == 1) { wrB += Mathf.Sin(Time.time * 1.7f) * 5f * idle; wrF += Mathf.Sin(Time.time * 1.35f + 0.4f) * 3f * idle; }
            else if (heroStyle == 2) wrF -= 4f * idle;
            else wrB += Mathf.Sin(Time.time * 3.1f) * 5f * idle;
            SetPartZ(wArmF, wrF);
            SetPartZ(wArmB, wrB);
            // ---- 头：两倍步频的轻点 + 反向稳定补偿（晃身不晃头）+ 待机呼吸 + 拉弓抬头/低头 ----
            float headNodAmp = heroStyle == 0 ? 1.5f : heroStyle == 1 ? 1.1f : heroStyle == 2 ? 1.8f : 0.7f;
            float headSteady = heroStyle == 0 ? 1.0f : heroStyle == 1 ? 0.8f : heroStyle == 2 ? 0.4f : 0.9f;
            float headWalk = Mathf.Sin(pWalk * 2f + 0.5f) * headNodAmp * mv - Mathf.Sin(pWalk) * headSteady * mv;
            SetPartZ(pHead, headWalk + br * 0.8f * (1f - mv) + dHead * draw);
        }
    }
}
