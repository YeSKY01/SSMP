# V0.3–V0.5 合并开发与核查 · R1

2026-12-13（北京时间）。按用户安排，将角色、战斗和地图同步作为一批开发、同一候选和同一轮用户测试；不等待结局 C 关闭再推进。本文记录候选发出时的开发与离线核查。**后续已收到缩减测试量后的全部已测功能正常确认及双端日志，三个阶段本轮验收通过；冰冻/盐化死亡按用户认可免测通过。** 最新运行证据与非阻塞遗留见 [R1 日志核查](V035_R1_TEST_REVIEW.md)，不再要求重跑整轮或 C356。

## 实际代码状态

| 范围 | 核查与实现 |
| --- | --- |
| V0.3 角色 | 沿用 PlayerManager 的对象池、出生位置、朝向、PredictiveInterpolation 及客户端同场景检查。入场重用前回收旧容器，池禁用时清除插值状态；本批未替换角色 API 或插值算法。服务端实际场景/移动处理纳入双向离线回归。 |
| V0.4 战斗 | 保留普攻、蓄力斩、受伤动画和死亡效果路径。修复 SSMP-007：ServerManager.OnPlayerUpdate 在地图坐标存在但 HasMapIcon=false 时提前 return，漏转发同包 Animation；现在只抑制地图坐标广播，继续处理攻击/死亡。长针、野兽、元素位保持原编号，Death 单字节 0/1 不变，盐化远端继续普通死亡降级。 |
| V0.5 地图 | 修复 SSMP-008：首次位置为 (0,0) 也发送；图标关闭再启用会重发坐标；场景过渡期间保留上一次状态，待过渡结束再计算；找不到地图场景对象时不把游戏的 (-1000,-1000) 哨兵当有效位置；打开地图时为对象已销毁/尚未创建的静止同伴补建图标；RemoveAllIcons 清空对象引用，断开复位显隐与发送状态。 |

SSMP-007 同时涉及 V0.4/V0.5，旧实现的 PlayerUpdate 排在 PlayerMapUpdate 前，首个地图位置与图标启用同包时即可触发，不依赖丢包。新回归使用已保存的 R3 DLL 可复现失败，当前候选通过。SSMP-008 为源码与目标程序集核查发现；候选发出时 UI 生命周期及画面修复待 C351/C353/C355，之后已获用户本次功能正常确认，未把每个静态边界写成单独实测。

未改公共事件接口、网络数据字段、枚举位、可靠性标志、MMS 或匹配逻辑。ServerManager 位于插件的共享服务端路径，因此补做了全解决方案构建；独立服务端项目无需另改业务代码。依赖版本、锁文件及上游程序集版本 `0.3.1.0` 保持不变。

## 目标程序集与 Hook 静态依据

- 只读复核安装目录的 `Assembly-CSharp.dll` SHA-256 为 `A6C208D7ED092493D569D13FAA772E68FB2D7BAE11E5723E8A354F9AC5DEF937`，Steam 清单 BuildID 为 `27278562`；对应游戏 `1.1.33339`，未改原程序集。
- 目标 GameMap 的 `PositionCompassAndCorpse()` 和 `CloseQuickMap()` 是公开无参 void 方法；回调均先调用原方法。`GetSceneInfo(string, MapZone, out GameMapScene, out GameObject, out Vector2)` 为私有实例方法，未找到对象时输出 null；私有 `GetMapPosition(Vector2, GameMapScene, GameObject, Vector2, Vector2)` 在对象为 null 时返回 (-1000,-1000)。静态签名和控制流与本批防护对应；未执行游戏方法。
- 目标死亡方法仍为 `IEnumerator Die(bool, DeathTypes)`，Normal/Frost/Salt 为 0/1/2；本地原枚举与 nonLethal 继续传入游戏，仅网络事件映射 Frost。既有附魔读取仍使用 `GetCurrentElement(false/true)`，未新增元素协议。
- 只读核对 CustomHooks 所依赖 IL：EnterScene 协程在 IL_0262、IL_042E、IL_0757 各有 `ldloc.1 → ldc.i4.0 → SendHeroInPosition(bool)`；Respawn 的两个分支在 IL_0341、IL_03AF 同样匹配且位于出生朝向设置后；EnterSceneDreamGate 在 IL_0055 使用 `ldarg.0 → ldc.i4.0 → call`。EnterHeroSubHorizontal 在 IL_01C1 通知位置后，按方向分支进入 IL_01D4 FaceRight / IL_01DC FaceLeft，既有两个回调分别在朝向完成后注入。没有改 Hook 或宣称完成运行时安装验收。
- 地图对象、纹章 prefab、FSM 序列化资源、远端斩击渲染及原生 Unity 对象没有在离线程序中实例化；新增场景特殊映射及盐元素专属表现留 V0.6。Pale Nail 降级保持独立已知问题。

## 构建与离线回归

- 构建前确认 `SSMP/LocalBuildProperties.props` 不存在；没有部署、启动或控制游戏。SDK `9.0.321`，插件 locked-mode 强制还原成功，`SSMP.sln -c Release --no-restore` 成功，0 错误、25 条既有警告。还原时关闭 NuGet 在线审计，仅验证锁定依赖；包源和锁文件未改。
- [离线程序](../Tests/Compatibility/Program.cs) 共 **851 个 PASS 断言**，含原 322 个回归、5 个目标签名/枚举检查和 524 个新增组合断言（包含线格式往返）。两个 Full Synchronisation 模式 × 两个发送者身份共 4 组；实际客户端更新组包 → 序列化/解析 → PacketManager → 实际 ServerManager → 服务端更新组包/解析。未启动套接字。
- 组合检查含位置、朝向、首次地图原点、图标关闭时的攻击与死亡、全部 16 种现有斩击标志字节、普通/冰冻死亡字节的无损转发、同场景战斗/跨场景地图广播边界，以及每组 5 次离开/另一场景入场/返回、主持权转移和唯一已有玩家快照。盐化 0 字节与普通死亡相同，离线字节检查不证明真实盐化触发；长针/野兽字节转发不证明 GetEffectInfo 正常输入采集及资源播放。
- 将同一新回归用于历史 R3 候选，在原 322 个断言通过后，首个 `Map activation preserves co-packed attack and frost-death effects` 断言失败；对应 SSMP-007。历史候选未修改。当前候选 851 个断言全部通过。
- 本地构建证据位于 Git 忽略的 `bin/SSMP-compat/v035-restore.log`、`v035-solution-build.log`、`v035-regression.log`、`v035-baseline-regression.log`；只读反编译依据为同目录 `GameMap-v035-analysis.cs`、`HeroController-v035-il.txt`，不提交游戏代码。前期沙箱首次使用/网络及编译子进程受限后，已按工具审批完成最终还原与构建，不将失败尝试作为代码失败或运行证据。

## 候选与剩余验收

- 候选 **V0.3-V0.5-R1-20261213**，版本 `0.3.1.0`；DLL SHA-256 `8BEC50DF737986F3466473AA4CB5767FD4388B2A3E2528D6F1442D235F44B0E5`。
- [独立安装包](../bin/SSMP-compat/candidates/v035-r1-8BEC50DF7379/SSMP-V0.3-V0.5-R1.zip) 仅含插件、符号、加密依赖、候选清单与合并测试说明；不含游戏 DLL、存档、本机配置或原始日志。原候选保留。
- 候选发出时运行待验；现已收到 C35x 双端日志及用户缩减重复量后的功能正常反馈，V0.3–V0.5 本轮验收关闭。C356 冰冻/盐化死亡按用户认可免测通过，不再安排补测，不改写成实测。
- 结局 C/SSMP-003、退出尾包竞态、Pale Nail 技能降级及 V0.6 扩展仍保留；断网和 R204/R205 按原约定免测。后续日志发现的死亡收尾辅助粒子、地图区域提示与 UI/音频诊断详见 R1 核查，不作为本轮新阻塞。
