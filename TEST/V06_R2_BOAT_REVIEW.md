# SSMP-011 · Bay 航行/返航预加载修复

2026-12-13（北京时间）。代码、静态核查、构建和离线回归完成；候选 `V0.6-R2-20261213` 的游戏运行验收待用户反馈。

## 反馈与证据

用户使用 V0.5，启用 MapWarp，报告航行/返航报错但之后可正常操作。原始日志为忽略目录 `TEST/TESTResult/V0.5-进入新场景/20261213.log`（589 行），SHA-256 `4367836C0951B67BD1F088FC6CB08404F111AC8307858FE923D33C92F3A47151`。日志实际加载 SSMP `0.3.1.0`、MapWarp `1.2.3` 两个插件，不是最小配置，也不是 V0.6 的运行证据；没有运行时 DLL 哈希、游戏 BuildID 或独立 Player.log。

- 93 行启动内置 UDP Direct 服务器 `27101`，117 行本地客户端 ready；第二次 Host/连接见后续日志。
- 429–448 行：`Bay_Island_Twins → Bay_01`，先出现 Expected Additive / Was Single，旧场景无效，随后 tilemap 为空及 `Scene to unload is invalid`。449–457 行仍有离场、入场、服务端处理及 AlreadyInScene。
- 502–521 行：`Bay_Island_Test → Bay_01` 同样错误；522–530 行继续完成 SSMP 离场/入场，之后进入 Bay_Fort 系列场景。
- 用户称所有航行/返航均如此；本日志直接保存两次返航故障，不能将其他路线均写为独立复现。不能因后续可操作而忽略 `ActivationComplete` 回调提前中断。

日志还有历史的 Unity log writer、单例、Pale Nail 降级，以及未知动画、音频和 Camera Wind Region 提示；本次没有把这些独立现象合并归因或宣布修复。未提供禁用 MapWarp 的对照，不能认定 MapWarp 为根因。

## 目标程序集与资源

重新只读核对本机游戏 `1.1.33339`、Steam public / BuildID `27278562`，原始 `Assembly-CSharp.dll` SHA-256 `A6C208D7ED092493D569D13FAA772E68FB2D7BAE11E5723E8A354F9AC5DEF937`。不据此补写用户运行环境已核实。

1. `StartPreloadingScene.OnEnter()` 是 public、实例、无参数、void，调用 `ScenePreloader.SpawnPreloader(SceneName.Value, LoadMode.Value)` 后 `Finish()`。
2. 原版 `ScenePreloader` 根据请求模式创建 Addressables 操作；`TakeSceneLoadOperation` 发现模式不匹配时仅打印错误，仍返回该操作。
3. `SceneLoad.BeginRoutine` 固定按 Additive 取预加载；若存在就直接使用，随后激活。`GameManager.BeginSceneTransitionRoutine` 的 ActivationComplete 首先卸载旧场景，再刷新 tilemap；前一步抛异常会跳过后续处理。Single 提前卸载旧场景与反馈中的错误顺序吻合；实际修复结果仍待重测。
4. 用 UnityPy `1.25.4` 只读扫描 71 个 Bay bundle，共 20 个预加载动作，其中 **13 个** `Bay Boatbug Boat` / `Bay Boatbug Shop` 的 `Control / Return Leave 2` 使用 Single、读取 `Travel Scene`，同 FSM 的 `Load Scene` 使用 `BeginSceneTransition`。涉及 12 个场景 bundle，Bay_01 有船和商店两份。
5. 潜艇 `Machine / Sub Map / Choose Scene` 对 `Cinematic_Submarine_travel` 使用 Single，属于排除项；其他已设 Additive 的预加载保持原样。资源存在不等于每条路线可玩或已测。

可复用核查程序：[InspectBoatPreloads.py](../Tests/Compatibility/InspectBoatPreloads.py)。输出仅含元数据：`bin/SSMP-compat/v06-r2-boat-preloads.json`；反编译依据保存在忽略的 `v06-sailing-analysis/`，不提交原始程序集或资源。

## 实际修复与边界

在现有 `FsmPatcher.RegisterHooks/DeregisterHooks` 生命周期中安装和释放 `StartPreloadingScene.OnEnter()` Hook，用完整签名定位。仅当源/目标均为 `Bay_` 场景、对象名为已核对的船/商店、FSM 为 `Control`、状态为 `Return Leave 2` 且模式为 Single 时，临时替换此动作的枚举参数为 Additive。

原动作仍调用一次，保留游戏自己的 SpawnPreloader、Finish、场景选择和转场顺序。枚举必须显式指定 `EnumType=LoadSceneMode`，防止 PlayMaker 第一次读取 Value 时解析成 None。finally 恢复原参数引用，不写共享变量或序列化资源；原异常继续可见。不拦截卸载异常、不全局改 Single、不修改游戏 DLL。Hook 只在 SSMP 已连接期间生效；未连接的本地原版路径不属于此修复。

安装时记录 `Installed Bay boat preload compatibility hook`，命中时记录 `Correcting Bay boat preload Single -> Additive: 源 -> 目标`。重连时释放并重装，实际 Detour 安装和正常入口命中待用户验收。

公共事件、包字段、枚举编号、服务端及 MMS 业务不变。本候选基于当前 V0.6 工作区，包含 R1 的新纹章、盐元素和死亡视觉适配，**不是只含本修复的 V0.5 DLL**。程序集升级为 `0.3.2.1`，两端必须使用同候选；没有新增版本协商。

## 构建与离线验证

- 构建前确认 `SSMP/LocalBuildProperties.props` 不存在，没有部署目标；未部署、启动或控制游戏。
- SDK `9.0.321`，沿用已还原的锁定依赖，包、锁文件及源映射未改；本次 `--no-restore`，不声称重新联网还原。
- 插件 Release 通过；最终解决方案 Release 单节点构建通过，**0 错误、25 条既有警告**。初次默认并行构建被取消（MSB5021，未报告编译错误），单节点重跑成功，两个日志均保留。
- **1,882 PASS**：保留 R1 的 1,853 项，新增 29 项检查 12 个已核对源场景及商店、Additive/空值/其他 FSM/潜艇排除、目标签名，以及假 original 实际看到 Additive、原共享变量未改、正常/异常返回时参数引用恢复、原方法每次只调一次。测试执行 SSMP shim 和 PlayMaker 参数对象，不执行游戏预加载、原 OnEnter、Finish 或 Unity 原生 API，不安装真实 Detour。
- 证据为 `bin/SSMP-compat/v06-r2-build.log`、`v06-r2-solution-build.log`、`v06-r2-solution-build-retry.log`、`v06-r2-regression.log`。游戏静态解析、编译、离线逻辑均不替代正常输入及双端验收。

## 候选

`V0.6-R2-20261213`，程序集 `0.3.2.1`，DLL SHA-256：

```text
98253420AC3358CAAA0435593F6A6B94BEF4B5ED27B446D9047782EFB996531B
```

[候选 ZIP](../bin/SSMP-compat/candidates/v06-r2-98253420AC33/SSMP-V0.6-R2.zip)，清单保管实际源码、依赖锁文件及各产物哈希；R1 和历史候选保持不变。按 [C610–C613](V06_R2_TESTING.md) 针对性重测。SSMP-011 保持“已实现，待运行验证”；后续已收到 [R1 用户反馈](V06_R1_TEST_REVIEW.md)，已测范围验收通过、钓鱼能力不可得认可免测（未实测）；不重跑 C600–C606。用户已开始 R2，SSMP-011 仍待该轮结果，其他免测与计划外范围不变。
