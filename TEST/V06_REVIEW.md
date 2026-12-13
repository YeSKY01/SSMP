# V0.6 扩展适配 · R1 开发核查

当前安装候选为 [V0.6 R2](V06_R2_BOAT_REVIEW.md)，追加 SSMP-011 船只预加载修复。R1 已收到用户“基本全部通过”与双端日志，已测范围验收通过；钓鱼因能力暂不可得认可免测、未实测，详见 [R1 验收核查](V06_R1_TEST_REVIEW.md)。用户开始 R2，航行/返航待反馈。以下构建、候选和发出时证据边界保留为历史。

2026-12-13，北京时间。**发出时本轮代码、静态核查、离线回归和候选准备完成，运行待反馈；现有用户验收结论见上方更新。** 本文不将编译或资源解析记为游戏验收通过。

## 目标与范围

- 游戏 `1.1.33339`，Steam `public`，BuildID `27278562`。本轮重新只读核对 manifest、BuildMetadata 及原始 `Assembly-CSharp.dll`，SHA-256 仍为 `A6C208D7ED092493D569D13FAA772E68FB2D7BAE11E5723E8A354F9AC5DEF937`。
- 起点提交 `14855f1`（V0.3–V0.5 验收完成）；此前已有验收与免测结论保持其原有范围。Pale Nail 按用户决定排除；本轮没有尝试修复该 Hook。
- 用 UnityPy `1.25.4` 只读解析安装目录中的序列化资源；不导出图片、音频或游戏 DLL 到 Git。工具固定解析回退版本 `6000.0.50f1`，因为目标 bundle 的版本字符串被剥除；报告记录此限制。元数据解析不等于实例化或视觉播放。
- 清单实际有 **13 个纹章**，新增 ID 是 `Seafarer`、`Seafarer_v2`，共用 `Seafarer` Config/动画库；没有凭名称猜测第三个版本。共识别 71 个工具配置，其中技能类型仍为已有的六种：Silk Spear、Thread Sphere、Silk Charge、Parry、Silk Bomb、Silk Boss Needle。Pale Nail 是最后一种的既有计划外限制，不能宣称全部技能完整安装。
- Bay 场景目录有 71 个 bundle（含 test/intro 等名称，不能全部计为可玩场景）；单独解析 `bay_01.bundle` 的容器键确认为 `Assets/Scenes/Hornet/Bay_01.unity`。场景发送/接收没有区域白名单，新增名称沿用现有入场、位置、朝向和场景主持权路径。未据此宣称 71 场景、全部机关、敌人或 Boss AI 已实测。

## 实际代码

| 范围 | 本轮结果 |
| --- | --- |
| 新纹章 | 在原 0–10 后追加 `Seafarer=11`、`SeafarerV2=12`，严格映射及网络映射均支持实际 ID，未知未来 ID 仍有 Hunter 降级。复用已验收的入场前纹章快照与换装顺序。 |
| 新动作 | 在原动画枚举尾部追加 51 个 ID：24 个 Seafarer 身体动作、4 个 Bay/水面动作、1 个强化 Tear 子效果及 22 个 Linecaster 动作。旧 ID 不移动。Seafarer 的下刺、普通 Tear、Dash Tear、蓄力斩、绑定均接入既有动画/效果派发。 |
| 新斩击资源 | 读取 Seafarer 配置下的实际 Slash/AltSlash、Downstab、Dash Stab、各方向 Tear；激活副本前移除搜索本地英雄的 PlayMaker FSM。Tear 资源没有普通 PolygonCollider2D，动画窗口因此允许空碰撞器，不另造命中目标。原游戏负责 Tear 的目标选择与伤害入口，现有网络负责既有敌人同步；不新增 PvP 单目标锁定协议。 |
| 强化 Tear | 完整签名定位 `public bool HeroController.SeafarerTearConsumePip()`，先原方法、仅返回 true 时发内部通知，普通失败/零 pip 不发强化效果。远端复制 Heavy 视觉并播放 Regular/Alt，不复制其相机控制、冻结、伤害或本地 FSM。 |
| 盐元素 | 保留 BeastRage/Longclaw/Fire/Poison 位 0–3，追加 Salt 位 4，仍是 1 字节。FireSalt=Fire+Salt，PoisonSalt=Poison+Salt；普通攻击读取 `GetCurrentElement(false)`，蓄力斩读取 true，符合目标盐袋的 `OnlyAffectNailArts`。 |
| 附魔接收 | 普攻、下刺和通用冲刺斩按发送者标记应用配置颜色、附魔层、SlashEffect、音效及 DamageEnemies 元素。蓄力斩在不激活的临时父对象下复制，替换读取本机装备的 `HeroNailImbuementEffect`/`HeroExtraNailSlash`，再按发送者数据选择特效与染色；保持原激活延迟和伤害设置。 |
| 盐化死亡 | 保持公开 `HeroControllerDie(bool,bool)` 及原方法调用顺序，内部仅在回调期间保存准确死亡类型，支持嵌套并在 finally 复位；发送实际 salt=2，normal=0/frost=1 不变。原方法委托改为具名签名，避免用游戏 private enum 构造泛型委托时的 CoreCLR 访问异常。 |
| 远端死亡视觉 | 只复制已核对的两组晶体粒子、Destroy Effects 和 `Hornet_Frost_Death` SpriteRenderer；激活前移除相机/冻结回调，禁用 Unity Animator 事件。使用简化的 3 秒增长→爆散/盐化像→3 秒后淡出，**不是完整原版 FSM 或精确原版时序**。资源缺失时有诊断并降级普通远端死亡；本地游戏仍接收原死亡类型。对象离场/池复用会使延迟视觉失效。 |
| 装备/技能边界 | Salt Satchel 已由上述元素路径适配；Deep Pearl 的移动/游泳表现复用现有位置与身体动作。Linecaster 补入人物动作，并为位于工具动画库的姿势增加只限该前缀的查找；**鱼线、浮标、鱼获、钓点交互仍为本地处理，不承诺远端渲染**。这是一项明确降级，不记完整钓鱼同步通过。已有六类技能不新增猜测的技能 ID，沿用当前实现；Pale Nail 不在本轮范围。 |

本轮没有修改匹配服务业务、敌人 AI 注册表或共享存档策略，也没有把 SSMP-009 死亡收尾辅助粒子、SSMP-010 UI 生命周期、结局 C 或退出尾包竞态顺带关闭。

## 协议与版本

仍使用原 PlayerSetting/ServerInfo 的纹章 byte、动画 ushort ID 及带长度的 EffectInfo。包布局、可靠性标志、公共事件接口与原枚举位保持不变，增加的是枚举尾部值及既有单字节效果的未用位。

候选程序集升为 `0.3.2.0`。**房主、加入者以及使用时的独立服务端必须来自同一 V0.6 候选，核对 DLL 哈希；不支持混用 V0.3–V0.5 或上游版本。** 当前握手没有基础候选版本协商，因此不会自动拦截混版。旧接收端对盐位会忽略、salt death 会走普通死亡；新纹章/动画值不能作为旧端兼容承诺。没有为兼容候选临时改变握手包或枚举编号。

## 构建与离线证据

- 构建前确认 `SSMP/LocalBuildProperties.props` 不存在，没有 CopyMod 目标目录；没有部署到游戏、启动游戏或自动输入。
- .NET SDK `9.0.321`。锁定依赖强制还原成功，依赖版本、包源映射和 `packages.lock.json` 未改。沙箱最初禁止包源网络，授权后重跑成功。
- 解决方案 Release 构建成功，完整编译 **0 错误、25 条既有警告**；随后直接编译器的增量检查 0 错误/0 警告，不用增量结果覆盖完整构建警告数。含插件、SSMPServer、MMS；未修改服务端/MMS 业务代码。
- **1,853 个 PASS**，原有回归保留；13 纹章 × 两种同步模式 × 两种角色分配，首次入场与纹章回放；全部 32 个斩击标记字节和三种死亡字节；新增 51 个动画 ID 经实际序列化、服务端同场景转发及反序列化。覆盖地图关闭时战斗仍转发、跨场景隔离与五次往返。
- 额外验证六种元素 × 四种长针/狂暴组合、原纹章编号、四个 Bay 名称分类；假 original 的死亡 Hook 检查公开回调参数、发送器真实编码、原方法返回值/次数、嵌套恢复及订阅者异常后的复位；强化 Tear 检查成功/失败分支。原方法是离线替身，没有执行游戏方法，也没有实际安装 Detour。
- 历史 V0.3–V0.5 R1 DLL 运行同一程序，在“目标 Seafarer 不再网络降级为 Hunter”断言失败，当前候选通过。旧程序中的故意 setup-failure 诊断是被断言覆盖的测试输入，不是游戏运行异常。
- 原始证据：`bin/SSMP-compat/v06-restore.log`、`v06-solution-build.log`、`v06-solution-build-direct.log`、`v06-regression.log`、`v06-baseline-regression.log`、`v06-asset-inventory.json`。资源清单工具为 [InspectExpansion.py](../Tests/Compatibility/InspectExpansion.py)，回归边界见 [README](../Tests/Compatibility/README.md)。

## 候选与待验

候选 `V0.6-R1-20261213`，程序集 `0.3.2.0`，DLL SHA-256：

```text
375A3144B31C30FCB4E8E672B859E1BC176843D3BD890BD4AA8082B4E085C1A1
```

独立保管目录 `bin/SSMP-compat/candidates/v06-r1-375A3144B31C/`，包名 `SSMP-V0.6-R1.zip`。清单记录基线与实际源码/产物哈希，保留历史候选；不含游戏 DLL、存档、本机配置或原始日志。

发出时按 [C600–C606 测试单](V06_TESTING.md) 收集运行反馈，所有项目当时待验。现已核查双端日志并接受本轮已测范围；钓鱼按用户明确要求认可免测，不将其写成实测，也不改写 Linecaster 的本地降级范围。逐项证据边界见 [R1 核查](V06_R1_TEST_REVIEW.md)，不重复 R1；当前 R2 航行/返航仍独立待验。
