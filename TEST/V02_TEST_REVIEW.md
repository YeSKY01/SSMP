# V0.2 用户测试日志核查 · 2026-12-13

本文记录 R1 候选的原始用户日志和当时结论，保留其证据边界。后续 SSMP-004/005 的 R2 候选修复见 [STATE.md](../STATE.md)，下一轮操作见 [R2 重测单](V02_R2_TESTING.md)；R2 构建不追溯替代本轮运行证据。

## 结论

已核查 `TEST/TESTResult/A-B-TEST/` 中 5 份 BepInEx 日志。用户确认 A/B 已测试、两端游戏和模组版本一致、结局 C 未测试。日志支持基础建房、加入、主动退出后重连、超时后重连、主机停服后再建房，以及交换主机后的连接链路成功；V0.2 整体验收仍未关闭。

本轮同时暴露 SSMP 自身的运行时技能 Hook 异常、连接准备期间的附加包丢弃，以及远端斩击资源缺失。不能因出现 `SSMP initialization complete` 就判断进入存档后的所有 Hook 均已安装，也不能把由第三方记录器输出的异常一概归为第三方故障。

本次只核查日志、相关源码和记录；未修改业务代码、构建或运行游戏。候选仍为 `V0.2-candidate-20261213`，历史构建哈希 `42651C64BEE74B415598AC511D8F31656C4ABEF40621992962D6607CB8712C1F` 不变。

## 环境与证据边界

- 输入文件：`20261213-A.log`、`20261213-B-1234-AServer.log`、`20261213-B-1234-BClient.log`、`20261213-B-1234-BServer.log`、`20261213-B-1234-AClient.log`，均位于 Git 忽略目录 `TEST/TESTResult/A-B-TEST/`，保留原文件，不提交原始日志。
- A 端为 YeSKY，B 端为 Murry；首轮 A 作主机，后续 B 作主机。实际端口为 `27101`。首轮使用 FRP 域名的 UDP Direct，角色互换后加入端使用局域网地址。未覆盖 Steam/MMS；不能把 FRP 路径称为同一局域网 Direct IP 验收。
- 日志记录 BepInEx `5.4.23.4`、Unity `6000.0.61.7643309`、SSMP `0.3.1.0`。用户确认两端版本一致，但日志内没有游戏版本数值、Steam BuildID、已安装 SSMP.dll 哈希，候选归属尚缺这些独立记录。新增的场景诊断及普通退菜单日志与 V0.2 源码一致，不能替代文件哈希核验。
- 实际加载 A 端 11 个插件、B 端 10 个插件，并有 MonoDetour 预加载补丁。除 SSMP 外包括 HornetCloakColor、SSMPEssentials、MapWarp、Teleport Mod 等；A 端还加载 RebirthAnywhere。两端插件清单并不完全相同，本轮不是最小模组配置验收。
- 没有单独的逐用例报告、操作时间或独立 Unity Player.log。BepInEx 文件内虽包含部分 Unity Log，仍不能替代独立完整 Unity 日志。日志无逐行时间戳，不据文件修改时间或开头标题日期推断主菜单停留、断网时长。

## 逐项核对

| 项目 | 已确认的日志证据 | 当前结论 |
| --- | --- | --- |
| A01 启动 | 五份日志均有一次 `SSMP initialization complete`；进入存档后另有技能 Hook 异常。 | 菜单阶段初始化完成；运行时完整 Hook 验收不通过，见 SSMP-004。 |
| A02 单端 Host | [A:224](TESTResult/A-B-TEST/20261213-A.log#L224) 后握手成功、接受连接及 `Cog_Bench` 入场；A:290 返回单人列表。 | 建房和本地连接链路成功。 |
| A03 正常输入 | A:293 仍有列表回包，但本轮未启用逐攻击动画日志，也未附操作观察报告。 | 连接保持有证据；移动、冲刺和攻击的逐项表现不能仅凭日志全部判定通过。 |
| A04 死亡复活 | A:304–321 附近记录敌人伤害信息；A:322 发送 PlayerDeath，A:324–330 返回 `Cog_Bench` 并重新入场，A:336 列表回包。 | 死亡、复活入场及恢复通信链路有证据；具体伤害操作和可见表现待观察记录补充。 |
| A05 场景及再次建房 | A:337–405 三次相邻场景往返且有列表回包；A:406–418 普通退出断开并停服，A:424 再次启动，A:446–492 接受连接、入场及列表回包；同一文件仅一次初始化。 | 同一进程换场景、退出停服、再次 Host 成功。等待时长及本地操作表现无独立记录。 |
| B01 建房加入 | AServer:292–311 接受 B，列表为两人；BClient:196–246 获得服务器信息并入场。 | 首轮双端连接成功。 |
| B02 主动退出重连 | AServer:323–358 接到 B 主动退出，随后接受新连接及两人列表；BClient:254–313 对应退出和重新入场。 | 至少一次主动退出重连成功；未证实连续重复三次及无残影。 |
| B03 异常断开恢复 | AServer:360–371 清理超时玩家并返回单人列表，随后 375–394 接受 B 再入场；BClient:314–366 超时退菜单并重连。 | 超时后恢复链路成功。日志本身不能确定断开是计划断网还是意外掉线，也不能确认断网 15 秒。 |
| B04 主机退出再建房 | AServer:395–440 停服并再次启动；BClient:374 收到 Shutdown，384–440 重新连接及入场。 | 主机普通退出、加入端获知停服及恢复链路成功。 |
| B05 角色互换 | BServer:183–266 由 B 建房并接受 A；AClient:216–271 加入，272–330 主动退出后再次加入；BServer:272–309 对应处理。 | 交换主机和至少一次退出重连成功；远端攻击报错另列 SSMP-006。 |
| B06 连接中取消 | BClient:180–189 为首次地址握手超时后更换地址连接；没有明确取消旧握手后立即重连的操作记录。 | 未证实覆盖。首次失败地址的原因待网络配置/操作说明，不能直接认定 SSMP 回归。 |
| B07 未支持纹章 | 看到 Wanderer 等已识别纹章，没有未知 ID 降级警告及对应操作报告。 | 未证实覆盖；与一般已支持纹章测试分开。 |
| C 结局 | 用户明确未测试，日志没有完整结局返菜单及原房间恢复过程。 | 未执行；SSMP-003 保持待验。五份日志均未出现 `Failed to create packet`，只适用于本轮实际覆盖路径。 |

表中行号对应原始日志，范围仅用于定位事件顺序，不表示其间每个操作均得到证实。

## 需要处理的问题

### SSMP-004 · P1 · 进入存档时技能 Hook 中途失败

五份日志合计出现 11 次同类调用栈。例如 [A:261](TESTResult/A-B-TEST/20261213-A.log#L261)：HornetCloakColor 的 postfix 访问 HeroController 实例，触发 `OnHeroInstanceSet → SSMP.Animation.AnimationManager.CreateHeroHooks → CreateSkillHooks → FsmUtilExt.GetState("Extend")`，后者抛出“FSM does not have state with name Extend”。

抛错位置为 [AnimationManager.cs](../SSMP/Animation/AnimationManager.cs#L1240)，属于 SSMP 对 FSM 的访问。第三方只是本轮的触发及记录入口；不能据 logger 名称归为 HornetCloakColor 自身失配，也尚未证明移除它就能修好。

`CreateHeroHooks` 先调用 `CreateSkillHooks`，再调用 `CreateToolHooks`、Bind 注入和 bench 监听；这次调用遇异常后后续步骤不会执行。应按部分初始化处理。需核对目标版本实际 FSM 状态、初始化时机及第三方改写影响，不能直接假定 Extend 被重命名，也不宜只吞掉异常后宣称 Hook 完整。

### SSMP-005 · P1 · 连接就绪前解析或派发附加包

五份日志首次连接各出现一次 `Addon with ID 0 has no defined addon packet info`；例如 [A:241](TESTResult/A-B-TEST/20261213-A.log#L241) 在收到服务器信息和附加 ID 分配前发生。`BasePacket.ReadPacket` 遇到该异常返回 false，此包被接收循环跳过，包含的普通数据也不会继续派发。

后续重连/再次 Host 合计出现 12 行“no client addon update handler registry”警告，均在附加处理器重新提交前后；例如 [BClient:266](TESTResult/A-B-TEST/20261213-B-1234-BClient.log#L266) 至 272：接受连接，缺少 ID 0/1 注册表，然后 `OnClientConnect` 才提交附加 ID 与处理器。

源码中 NetClient 先设置 Connected，再排队触发 ConnectEvent；ClientManager 的事件回调随后才执行 `UpdateNetworkedAddonOrder/CommitPacketHandlers`。与本轮日志相符，存在就绪窗口的数据丢弃。处理器之后有重新提交记录，不能据此断言永久失效；最终外观/扩展效果是否恢复没有观察证据。需检查认证阶段、附加信息提交及数据接收顺序，而非通过屏蔽警告处理。

### SSMP-006 · P1，V0.4 跟踪 · 远端斩击资源缺失

[BServer:313](TESTResult/A-B-TEST/20261213-B-1234-BServer.log#L313) 至 316，在 A 重连入场后两次出现动画库查找失败及 `SSMP.Animation.Effects.SlashBase: Cannot play animation with null NailSlash`。对应分支直接返回，说明这两次远端斩击效果没有正常播放。

应在 V0.4 核对具体纹章、动作、资源/动画库与本地/远端效果。本轮无该时刻纹章及动作报告，尚未证明其与 SSMP-004 存在因果关系，或由某个第三方改写导致；不宜把“连接成功”扩展为“攻击同步通过”。

### 原退出收尾竞态仍需核查

BServer:272–286 在已处理正常退出后，又为尾包创建未完成注册的客户端，随后出现找不到传输连接和该临时客户端超时；BServer:325–336 停服附近又为本机尾包启动握手并取消。之后实际玩家可以重连，未见本轮端口长期占用；仍不能关闭退出竞态遗留项。

### 第三方独立失配与未定归属日志

- SSMPEssentials `0.1.2`：五份日志均有 `DoSpecialDamage` 补丁找不到 `isFrostDamage`，调用栈回到其 `Awake/PatchAll`，是第三方补丁失配。
- RebirthAnywhere `1.0.7`：A 端三份日志均有 `Die` 补丁找不到 `frostDeath`，调用栈回到 `Silksong.RebirthAnywhere.Awake`；B 端未加载该插件。
- 五份日志均记录 BepInEx Unity log writer 启动错误。另有 UIManager/GameManager 单例缺失、重复 Event System、DontDestroyOnLoad 等 Unity 信息，缺少独立 Unity 日志和完整调用栈时不全部归入 SSMP。A 与 BServer 日志末尾有不完整的最后一行，也不足以据此判断是否崩溃或日志如何收尾。

## 下一轮最小补测范围

1. 保留本轮日志，补记录各端游戏版本、BuildID、已安装 DLL 哈希及 A/B 实际可见现象，尤其确认 B03 是否主动断网、B06/B07 是否做过。无需为了补报告重复所有操作。
2. 在下一候选中优先处理 SSMP-004 和 SSMP-005；最小配置重测 A01/A02/A03/A05、B01/B02/B03/B04/B05/B06。A04 已有死亡链路，可在相关伤害/Hook 修改后针对性回归。确认双方每次连接后的列表回包和是否出现旧角色/残影。
3. V0.4 对 SSMP-006 做针对性双端攻击复现，记录两端纹章与具体动作；V0.7 再逐个加入第三方模组，不能把当前混合环境等同于第三方完整兼容通过。
4. C 等可触发结局存档具备时单独执行；未执行期间保留 SSMP-003 待验。Steam/MMS、未知纹章及未提供操作记录的项目也保持各自待验证状态。
