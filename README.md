# 拾荒射手（Scavenger Shooter）

Unity 2D 像素风俯视角/横屏射击肉鸽小游戏：黄昏荒野拾荒者，100 波、5 大关卡、4 名可操作角色、20+ 种怪物与 5 个关底 Boss，支持单人及局域网双人联机。

## 环境
- Unity **2022.3.62f3c1**（Windows），Standalone Windows 64-bit
- 主场景：`Assets/Scenes/SampleScene.unity`；全部逻辑由 `GameBootstrap` 启动后代码构建，不依赖场景摆放
- 打包产物：`拾荒射手.exe` + `拾荒射手_Data/`

## 操作
| 操作 | 按键 |
|---|---|
| 移动 | W / A / S / D（或方向键） |
| 主动技能 | 左 / 右 Shift（各角色一套，带冷却与骨骼动作） |
| 使用药水 | 数字键 1 或点击左下快捷槽 |
| 角色面板 | TAB |
| 救助队友 | 靠近倒地队友按 E |
| 暂停 | Esc |
| 确认 / 下一关 | 鼠标点击界面按钮 |

### 角色与技能
- **岚**：疾风步——向前翻滚冲刺 360°，短无敌；普攻快、拉弓轻。
- **梅**：烈焰冲刺——回旋 720° 并沿途留下真实火焰地带灼烧敌人。
- **砚**：磐石壁垒——沉身蓄力举盾震地，1.2 秒减伤 60% 并震退周围敌人。
- **影**：影遁——化影瞬闪并短暂无敌。

### 祝福 / 诅咒
- 18+1 条祝福（新增 **黄昏之翼**：解锁 W/S 升空飞行，无该祝福时只能贴地移动；翅膀为 128×96 金色羽毛翼，右翼+镜像左翼，绕过上背锚点扇动，每人锚点/比例独立：左/右翼根分别挂在上背左右两侧肩胛（关于脊柱中线 50.5 对称）：岚 左43/右58 y43 ×0.52、梅 左43/右58 y43 ×0.54、砚 左42/右59 y41 ×0.52、影 左42.5/右58.5 y41 ×0.54；翼根是 body 固定子节点，飞行/跑动/暂停期间 localPosition 不变（扇动仅小幅绕翼根 ±20°），翼根被躯干遮住，不在头部），4 条诅咒，祝福门三选一、可替换；选择祝福有金色光环 `fx_bless_ring` + 星屑 `fx_bless_spark` + 暴击爆星 + 金色粒子，选择诅咒有紫黑荆棘环 `fx_curse_ring` + 烟雾 `fx_curse_smoke` + 暗影烟 + 紫色粒子 + 轻震屏；携带祝福/诅咒时玩家身上周期性飘出金色星屑 / 紫黑暗影（诅咒优先显示）。
- 每 3 波祝福门、每 5 波精英、每 20 波关底 Boss、100 波通关。
- 局内商店、局外旅人商店（角色解锁、永久强化、开局药水等）。

### 怪物
- 出怪口：上、左、右三边（不再从屏幕底边/脚底刷出）。
- 动作：整张立绘程序形变（软体弹跳、扑翼侧倾、四足起伏、人形摆臂、幽灵漂浮、Boss 蓄力等），不切碎立绘，避免切割感。
- 人物：12 件像素拆件 + 手腕/肘/膝/髋多级关节 + 40 张关节补片，自然拉弓、走跑、技能动作；砚已补齐右脚金属靴。
- 第 5 关三只精英怪（火山甲壳虫王 / 熔岩炎将 / 熔岩小鬼王）：同为 925 顶点网格蒙皮无切割；甲壳虫王 5 条带爪步足交替屈伸、炎将持剑臂/握拳臂肘爪独立摆动（火焰剑随爪）、小鬼王火把爪/右爪摆动+双翼扇动+头顶火焰摇曳，均含头部点动与腿部
- 精英怪「雾鬃巨狼」：单张立绘 + 925 顶点网格蒙皮（肩/肘/爪、头、下颌、尾、耳/鬃毛都有权重场，线性混合蒙皮），**不切图无缝隙**；奔跑时前后腿肘/膝交替屈伸、头部点动、攻击张嘴+前爪前探、耳朵与鬃毛次级抖动、尾巴摆动（其余精英怪仍为整图程序动作）。
- 多重箭：每支箭按距离分配/循环锁定目标，出生即对准，飞行中 `Arrow.Update` 以 720°/s 朝目标转向修正（`homingTarget`）；箭之回响也真正追踪；不会再从两根箭中间漏怪。

## 已实现的课程评分模块
| 模块 | 状态 | 说明 |
|---|---|---|
| 网络模块 | ✅ | 局域网联机：UDP 广播找房（27777）+ TCP 长连接（27778）+ hello/welcome 握手 + 主机权威 20Hz 世界快照 + 客机 20Hz 位置/开火/技能请求；主机代客机结算梅火区与砚震退；断线回退提示 |
| 数据模块 | ✅ | `UserDatabase`（账号+salt/SHA-256 密码+各账号进度）持久化到 `persistentDataPath/users.json`；`SaveSystem` 原子写入、手动备份/还原、进度清空、摘要；设置页→存档数据面板；UniTask 每 60 秒/失焦自动备份 `users_autobackup.json` |
| 常用插件 | ✅ | 引入 Cysharp **UniTask 2.5.12**（MIT 开源，嵌入 `Packages/com.cysharp.unitask`）；`UniTaskAutoSave`：`UniTask.Delay(60s, ignoreTimeScale:true)` 异步循环自动备份到 `users_autobackup.json`，失焦/暂停立即备份，退出用 `CancellationToken` 取消任务 |
| 框架模块 | ✅ | `Core/Framework.cs`：`GameFlow` 阶段状态机（Boot→Login→MainMenu→CharacterSelect/LevelSelect/Settings/Shop/Battle/Paused/BlessingGate/Result…，14 个真实入口调用 `GameFlow.Enter`，阶段变化发布 `PhaseChangedEvent`）；`EventBus` 泛型强类型 Subscribe/Unsubscribe/Publish（异常隔离）；`ModuleRegistry` 模块清单 + `CoreLog` 最近流程日志；设置页第 8 行「框架信息 → 查看架构」实时面板。设计模式：单例 / 状态机 / 观察者(事件总线) / 对象池 / 工厂 / 策略 |
| 热更模块 | ✅ | `Core/HotUpdateService.cs`：启动异步检查 GitHub Release `version.json` → 版本对比 → 下载 `hot_x.y.z.zip` → SHA256 校验 → 安全解压到 `persistentDataPath/hot/` → 写 `HotVersion`；`V4()/LoginSprite()` 优先读热更目录 PNG 覆盖背景、缺失回退 Resources；设置页右上「热更新」面板显示版本/状态/更新源/已覆盖文件，可手动检查（**内容热更**，代码仍在 Assembly-CSharp.dll，代码热更需 HybridCLR 或整包） |
| 游戏发布 | ✅ | 已上传 GitHub Public 仓库 https://github.com/pyk999/ScavengerShooter 与 Release v1.0.1（Windows x64 zip）；GitHub Actions 工作流 `.github/workflows/build.yml`（需 Secrets 配 `UNITY_LICENSE`） |
| 广告功能 | ✅（模拟） | `Core/AdService.cs`：`IAdProvider` + `MockAdProvider`；**视频广告** `Resources/Ad/ad_clip.mp4`（Sintel 官方预告片，CC-BY 3.0，Blender Foundation）用 VideoPlayer + RenderTexture + RawImage 真实播放；广告层带品牌头部（广告 AD 标签 / SINTEL 标题 / 赞助内容 Sponsored）、视频内嵌广告条（片名 + 「了解更多」按钮）、标题副标题、660px 进度条；Banner 占位、插屏 **6 秒**自动关闭、激励视频 **15 秒**倒计时后可领 +100 金币；跳过不发奖；每日 5 次上限并跨天重置；统计持久化；设置页右上「广告福利」面板 |
| 支付功能 | ✅（支付宝沙箱 + PlayFab 云订单；无配置回退模拟收银台） | `Core/PaymentService.cs` + `Core/AlipaySandboxService.cs`：一分钱体验包 **¥0.01 → +1000 金币**（固定 1000，无首充）；配置本地 `alipay_sandbox.json` 时走支付宝沙箱真实流程：RSA2 签名 → `alipay.trade.page.pay` 打开浏览器沙箱收银台 → 每 2 秒 `alipay.trade.query` 查单 → 校验订单号/金额/TRADE_SUCCESS → 订单已支付 → +1000 金币 → 同步 PlayFab（Title 111A80，LoginWithCustomID/UpdateUserData）；无配置时回退 `MockPaymentProvider` 模拟收银台；取消/超时不发奖；订单 `orders.json` 原子写；沙箱为虚拟资金不真实扣款，客户端私钥仅课程演示 |

## 分辨率与窗口
设置页「分辨率」下拉框：**全屏**（原生）或窗口模式 1920×1080 / 1600×900 / 1366×768 / 1280×720 / 1024×768 / 960×540。窗口模式会真正改变窗口大小并居中；选择保存在 PlayerPrefs（`SetRes`），下次启动自动应用。

## 局域网联机步骤
1. 两台设备连同一个 Wi-Fi / 路由器，均打开 `拾荒射手.exe`。
2. 主机：主菜单 → 局域网联机 → 创建房间，记下 4 位房间号。
3. 客机：局域网联机 → 输入房间号 → 加入房间，自动进入战斗。
4. 首次运行 Windows 防火墙需放行 UDP 27777 / TCP 27778。

## 目录结构
- `Assets/Scripts/`：核心脚本（`Game`、`GameUI`、`Player`、`Enemy`、`BoneRig`、`CharacterFactory`、`NetManager`、`UserDatabase`、`SaveSystem`、`GameSettings` 等）
- `Assets/Resources/Sprites/`：角色/怪物/UI/特效/背景素材（`rig/` 人物拆件+补片，`wings/` 黄昏之翼，`fx/` 像素特效）
- `设计说明文档.md`、`运行与联机说明.md`：设计与联机说明

## 构建
- 编辑器直接 File → Build Settings → Build，或用 `Assets/Scripts/Editor` 下的批处理构建入口。
- GitHub Actions：`.github/workflows/build.yml`（push tag `v*` 触发，需在仓库 Secrets 配置 `UNITY_LICENSE`，具体见 GameCI 文档）。

## 发布

> 广告视频素材：开源电影 **Sintel 官方预告片**（Blender Foundation，CC-BY 3.0，https://media.w3.org/2010/05/sintel/trailer.mp4 ，约 4.4 MB，H.264）。这是真正的宣传片/预告片，用作模拟广告位的视频素材；仅课程演示。
本地发布包：`拾荒射手_Windows_x64_v1.0.zip`。上传到 GitHub Releases / itch.io 等任意平台即可下载游玩。

## 2026-12-26 晚间补充
- 联机选角：hello/welcome 握手交换双方 CharacterId，主机/客机各自使用自己选择的角色；战斗开始时按最终选择重建双人角色。
- 联机打击反馈：客机只读镜像怪在快照中掉血时，本机补播受击闪白 + 火花（主机权威扣血不变）。
- 跨电脑账号：注册/登录后自动把普通账号（随机盐+SHA256哈希，不含明文）备份到 PlayFab UserData 的私有键 `scavAccountV1`；另一台电脑在本机找不到账号时自动走 PlayFab 查回并验证密码后导入本机 users.json（同一账号同时用于支付/订单云同步）。管理员/游客不备份。
- 梅：走路摆动/前倾/呼吸更大，拉弓后手深拉 50°、前臂 44°、沉膝与后坐强化，待机手腕轻摆，并新增身边常燃的小火苗/火星（`fx_flame_puff`）；其余角色动作不变。

## 2026-12-26 深夜补充：联机协作体验
- 暂停同步：任一方按 Esc / 暂停按钮，通过 pause 消息同步冻结/恢复另一端（Game.TogglePause → ApplyPauseState，远端 ApplyRemotePause）；暂停弹窗两侧都会出现。
- 祝福门双人选择：主机开门时广播两个选项（gate 消息：左/右 id + 是否里程碑门）；客机显示同一扇门并自己选，选择发 gatepick 给主机；主机等两人都选完（CompleteOnlineGate）后应用双方各自的祝福/诅咒（AddBlessing/ApplyCurse + 对应祝福金色/诅咒紫色特效），并下发 gateapply 给客机同步结算、恢复 running/timeScale。客机不能单独重roll/替换（由主机统一执行；主机重roll 后会重新广播选项）。
- 倒地表现：Player.HandleDowned 非空——角色整体侧倒 78°、下沉 26、压扁 0.84，配血花 fx_blood_splash、冲击环 fx_shockwave、受击爆点、红色粒子，倒地期间每 1.05 秒飘暗影烟并轻微晃动；被救起 stats.Alive=true 后 RestoreDownedVisual 自动还原并出金色星屑。
- 具体联机实机仍需两台电脑/双实例按 README 的局域网步骤验证（本环境无法真开两台）。

## 2026-12-27 补充
- 联机房间页新增「角色：XX ▸」按钮（只循环本机已解锁角色）：主机创建/客机加入前各自选择，握手后双方按最终选择重建；等待页显示本机角色。
- 客机箭矢：Fire 时本地立即生成只做表现的箭（祝福箭外观/体积/拖尾保留，ghost 不参与本地命中），主机不再回显 client 箭避免重复；主机命中通过 hit 消息即时下发受击闪白+fx_monster_hit+fx_hit_spark/fx_crit_burst（快照掉血兜底仍在）。
- 账号云同步修正：PlayFab Client UpdateUserData 必须用 Data:{key:string} + 顶层 Permission:Private（原 server 风格嵌套对象返回200但不落盘）；GetUserData 带 Keys。管理员 user 账号也备份/可导入。已实测：备份成功→TryCloudLogin 从云端取回并验证密码成功。
- 网格蒙皮动作停用：精英狼+第5关3只精英恢复 BoneRig 原生整身平面弹跳/倾斜动作，不再出现单腿像3D橡皮的变形。
- 翅膀：翼根从脊柱附近外移到上背两侧（岚/梅 左24右77, 砚 左22右79, 影 左23右78），从人物两侧展开；翼根仍固定在 body 上不随飞行移动。
- 注意：热更只更新内容（背景等），最新联机/动画/账号等代码修复必须从 GitHub Release 下载最新完整 exe/zip；当前内容版本仍 1.0.1。

## 2026-12-27 晚补充：队友退出 → 暂停 / 重连 / 主机结束
- 联机开打后任意一方断线，本局立即 running=false、paused=true、Time.timeScale=0（双方暂停），不再自动退回菜单、也不继续单人。
- 主机侧：Game.Update 断线检测调用 net.BeginRejoinListen() 保留原 4 位房间号与 TCP 27778 端口，重启 UDP 27777 房间广播；GameUI.ShowRejoinHost() 复用等待页显示「队友已退出 · 游戏已暂停」+ 原房间号，按钮变「结束游戏」（HostEndAfterPartnerLeft → net.Stop → EndGame 结算）。
- 客机掉线/主机退出：GameUI.ShowRejoinClient() 显示「连接已断开 · 游戏已暂停」，按钮变「返回房间列表」；回房间页输入原房间号可重新加入（主机仍在等待时有效）。
- 主机重连成功（net.partnerJoined=true）：隐藏等待页，普通状态直接继续；若断线时正在祝福门，则重置双方选择并重新 SendGate 同一对选项。新来的客机走正常 hello/welcome → BuildPlayersAndStart，主机发快照同步波次/敌人/血量/位置。
- 注意：重连后客机是全新的本地表现，祝福/金币等只作画面显示同步；若房主已退出/关闭房间则无法重连，只能返回房间列表开新局。

## 2026-12-27 登录页退出游戏
- BuildLogin 新增「退出游戏」按钮（340×46，位于注册/忘记密码文字链下方、版本号上方，使用游客次按钮同款羊皮纸深棕描边素材）。
- 点击 OnLoginExitClick：保存 PlayerPrefs → 独立版 Application.Quit() 关闭进程；Unity 编辑器内则 EditorApplication.isPlaying=false 结束播放，便于测试。

## 2026-12-27 晚：真实双实例联机测试（host + client 同机双开）
- 用自动化探针本机同开 host/client 两进程，真实走局域网 TCP/UDP 握手：host 选岚、client 选梅，结果 chars=[0:Lan localHost, 1:Mei localClient] 正确；客机 joinCode ok。
- 实测通过：暂停同步（host TogglePause → 客机 running=False 同时冻结；恢复同步）、祝福门同步（host TriggerMilestoneBlessing → 客机 gate active 且冻结；客机 ChooseBlessing(1)、host ChooseBlessing(0)，双方都选完后 host/client 均 running=True 且各自 bless=1）。
- 发现并补上的客机差距：score/totalKills 只存在主机；客机金币/个人击杀/等级经验不同步 → 扩展 snap 包：顶层 sc/tk；每名玩家行追加 kills/coins/level/currentExp/expToNext，客机 ApplyHostSnapshot 应用；客机本地受伤（快照 hp 降低）时补 TriggerHit + hurt 音效；主机击杀怪物时新增 deathfx 消息，客机播 fx_monster_death + 白粒子 + hit 音效。
- 复测：host score=50 kills=1；client score=50 kills=1 一致，客机自身经验/金币保持由主机记录的 guest 数值（自己未击杀时为 0 属正确）。
- 探针见 README 说明；临时 probe/测试包已删除。

## 2026-12-27 深夜：客机继续补齐主机才有的内容
- 掉落物同步：主机 SpawnDrop 赋 netId 并广播 drop（type/x/y/vx/vy/value/祝福诅咒id）；客机 SpawnNetDrop 用 Drop.Init + ghost=true 复刻视觉（图标/抛物线/悬停/磁吸/自动飞向玩家）；ghost 掉落物被本地拾取时只播放 pickup 音并回收，不结算、不发网络包（奖励由主机结算后快照回传）。若掉落的是祝福/诅咒，主机结算后另发 dropbless，客机本地 ApplyCurse/AddBlessing + 选择特效，保持一致。
- 敌方弹幕同步：主机 SpawnEnemyProjectile 同时广播 proj（位置/方向/速度/伤害/弹种）；客机 SpawnNetProjectile 生成 ghost EnemyProjectile 镜像飞行、按同弹种命中玩家时播对应孢子雾/火焰/落石/火花特效并回收，不扣血（血量快照权威）。Boss/精英/萨满的子弹现在在客机也看得到。
- 客机本地承伤反馈：快照血量下降 → rig.TriggerHit + hurt 音效；击杀死亡 fx 已通过 deathfx 同步。

## 2026-12-27 修复反馈
- 客机命中表现改为双保险：客机本地箭矢在 Arrow.Update 中按距离检测 ghost 敌人（其碰撞体被禁用，不能靠 OnTriggerEnter2D），命中即本地生成 fx_monster_hit + fx_hit_spark / fx_crit_burst，并调用 Enemy.PlayGhostHitVisual 闪白弹缩；不扣血不结算。主机 hit 消息仍保留用于兜底/补另一侧命中。
- 账号云互通：登录失败不再只在「账号不存在」时查云；本机账号存在但密码/存档是旧版本时也走 PlayFab 验证；ImportCloudAccount 验证云端密码哈希后直接用云端完整账号覆盖本机旧账号并写回 users.json。管理员 user 也已备份。
- 翅膀翼根从身体内侧移到左右外缘：岚/梅 左12/右89 y42、砚 左10/右91 y41、影 左11/右90 y41；翼面比例 0.47~0.49；扇动幅度降到飞行 6° / 地面 3°，翼根仍是 body 固定子节点。
- 之前存档自动备份（users_autobackup.json）只是同一台电脑的本地兜底，不是跨电脑同步；跨电脑只能用 PlayFab 云端账号备份（需原电脑用新版登录一次让云端更新）。

## 2026-12-27 修复：开局必须按 Esc 才能动
- 根因：单机 TAB 面板打开时 SetTabPanel(true) 会把 Time.timeScale 置 0；Close 恢复 1。若上一局 TAB 未关闭/直接重开，StartRun 只重置 running/paused，没有重置 Time.timeScale → 开局 HUD 显示但人物不动、没怪；按 Esc 触发关闭/恢复才动。
- 修复：Game.StartRun 开头强制 Time.timeScale=1；GameUI.StartAfterLoading 在 StartRun 后关掉残留 tabPanel/loadingRoot 并再次 Time.timeScale=1；ShowHud 显示 HUD 时若单机残留 tabPanel 就 SetTabPanel(false)，并在 running && !paused && !gate.active 时强制 Time.timeScale=1。

## 2026-12-27 真正根因：单机开局 0.3 秒后自己触发“掉线暂停”
- 上轮只重置 timeScale 无效。真正原因：新加的队友掉线检测没有判断 mode，单机也满足 net.connected=false → 开局 runTime>0.3 时误走断线分支：running=false、paused=true、timeScale=0（单机又不进入 host/client 子分支），所以前 0.3 秒能动然后突然卡死；按 Esc 调 TogglePause 又恢复，disconnectNotified=true 后不再触发。
- 修复：Game.Update 断线检测条件加 (mode == GameMode.Host || mode == GameMode.Client)，单机不执行断线暂停。
- 探针实测 StartRun(Single) 后 0.4/0.7/1.1/1.4 秒：run=True paused=False timeScale=1 runTime 0.38→1.59，敌人 1→2 正常刷新。此前的 timeScale=1 重置保留作为额外保险。

## 2026-12-28 凌晨：翅膀真正紧贴背部两侧（按躯干包围盒，不再按101画布中线镜像）
- 之前错误：101×96立绘里角色躯干并不居中（岚躯干 alpha 范围 x7..57，弓/前臂在右）；按画布中线 50.5 做左右对称 12/89 会把右翼挂到弓旁边。
- 现在每角色分别取自身 *_torso.png alpha 包围盒左右两侧内缩作为翼根：
  岚 左14.5/右49.5 y42 0.47；梅 31/53 y44 0.49；砚 29/60 y39 0.47；影 37.5/67.5 y40 0.49（左上原点像素坐标）
- wingAnchors 改为 Vector4(leftX,rightX,y,scale)；jL/jR 分别 localPosition=(leftX-50.5,48-y)、(rightX-50.5,48-y)，仍是 body 固定子节点；扇动幅度保持飞行6°/地面3°。
- 已构建四角色截图探针并出 contact sheet 检查：四名角色两翼均贴在各自背部两侧（翼根local=l/r记录见临时日志，已删除）。最终包已重打。

## 2026-12-28 画质三档真正有区别
- 之前只是调用 Unity 内置 QualitySettings 1/3/5，但 2D 项目这几个档位参数几乎一样 → 肉眼无区别。
- 现在 GameSettings.QualityTier + ApplyQuality 叠加真实可见/可测的差异：
  | 档位 | 环境光尘/星屑(fx) | 箭矢拖尾/回响残影密度 | 抗锯齿 |
  | 低(SetQuality=1) | 0 颗 | 25% | 0 |
  | 中(3) | 16 颗（暖金/冷蓝闪烁上飘） | 60% | 2x |
  | 高(5) | 42 颗，更大更亮 | 100% | 4x |
- 新增 Core/QualityAmbient.cs（RuntimeInitializeOnLoad，画世界层 sortingOrder16，屏幕 UI 之下）：设置页切换画质时 ForceRefresh → 立即重建数量；飘动/闪烁用 unscaledTime，菜单暂停时也可见。
- FxManager.Density 由 ApplyQuality 设置，SpawnGhost 对 fx_arrow_trail/fx_echo_ghost/fx_pierce_ghost 按 Density 抽稀（低25%/中60%/高100%），高画质拖尾/残影更足，低画质更省性能。

## 2026-12-28 角色走路动作重做（BoneRig.UpdatePuppet）
- walkRate：岚14 / 梅10.5 / 砚8.5 / 影10.8；walkPhase 控制整身起伏，pWalk 控制腿臂。
- 岚：小弹跳 hop=abs(sin)*3.0，前倾 -5.5°+二次呼吸 ±1°，sway ±1.2，步幅 legAmp19/knee28，臂9/15 —— 轻快游侠步。
- 梅：去掉之前夸张 ±6.5 摇摆；hop=abs(sin)*2.0，半拍缓摆 sway=sin(φ/2)*2.2，倾角 -4.5°±1.8°，legAmp17/knee23/臂7/12；保留火焰沉肩拉弓架势。
- 砚：重甲踏步 hop=abs(sin)*0.8 - |cos|^4*1.4（落脚压实下沉），sway±0.5，倾角 -2.2°±0.7，legAmp12/knee19/臂3/6 —— 沉稳短步。
- 影：暗影滑步 hop=1.3+sin(φ/2)*1.1（不落地感轻浮），sway±1.8，倾角 -4.8°±1.2，legAmp15/knee25/臂5/9 —— 飘忽滑行。
- 整身旋转统一乘 AimX（朝左镜像一致），之前梅的额外 sin 倾角没有乘 AimX 的不对称也修正。

## 2026-12-28 关节细节运动增强（BoneRig.UpdatePuppet）
- 同步：walkPhase = pWalk（身体起伏/前倾与腿臂完全同频；之前 walkPhase 固定14/s 与各角色步频脱节）。
- 膝关节相位提前 0.25rad（抬脚/落脚膝盖先到位），髋摆+膝屈更像重心转移。
- 肩→肘→腕关节延迟链：走路时肩主摆之外，肘滞后 0.7rad 摆动（幅度按角色4.2/3.2/1.4/3.4°），腕再滞后到1.6rad（3.2/2.4/0.9/2.8°），自然甩手。
- 头：2倍步频轻点（1.5/1.1/1.8/0.7°）+ 反向稳定补偿（1.0/0.8/0.4/0.9°），身体晃而头稳；拉弓抬头/低头与技能动作仍叠加。
- 保留各角色拉弓、后坐、技能、受击、待机呼吸等全部已有动作。

## 2026-12-28 角色体型比例统一（BuildArcher）
- 问题：梅/砚/影原画躯干比岚瘦（岚 torso 宽50/高50；梅32/39；砚45/54；影43/59），统一视觉宽度74.5时显得单薄。
- 修复：bodyGo.localScale.x = 74.5/101 * bulkX，bulkX：岚1.0、梅1.17、砚1.08、影1.14；高度不变、保留各自画风。
- 翼根锚点仍按 torso 像素坐标并随 body 一起缩放；wing compX=1/body.localScale.x 仍自动保持翼面大小，不受横向加宽影响。
- 已用离线 PNG 对比预览比例；最终包编译冒烟验证。

## 2026-12-28 修复：烈焰冲刺往右但人物朝左
- 原因：冲刺期间/结束瞬间若松开右键，Player.Update 的 AimX 回退到自动瞄准最近敌人（背后敌人 x<0）→ 人物翻面朝左，但 dashDir/火焰带仍朝右。
- 修复：新增 dashFaceLock；Lan/Mei 瞬步/冲刺时设 0.38/0.42s，期间（dashTimer>0 || dashFaceLock>0）aimX 强制取 dashDir.x；冲刺中 moving 也视为 true（保持跑姿态）；facedX 同步为冲刺方向。冲刺结束后才恢复正常的“按住方向键→移动方向，站定→瞄准目标”规则。

## 2026-12-28 朝向兜底：移动输入最高优先级
- BoneRig.SetPose 增加：moving && |move.x|>0.01 → AimX = Sign(move.x)，即使 Player 计算 aimX 走入其他分支/冲刺锁定结束也不影响。Player 仍保留 dashFaceLock 和自动瞄准逻辑（非移动时才瞄最近目标）。

## 2026-12-28 默认窗口化
- 玩家反馈启动变成全屏。GameSettings.DefaultWindowResIndex=2（1600×900 窗口）；ResolutionIndex 缺省从 0 改为 2；ApplyResolution 首次运行若旧默认 SetRes=0 则迁移为 2 并写 SetResWindowDefaultV1=1，之后玩家仍可手动选全屏。
