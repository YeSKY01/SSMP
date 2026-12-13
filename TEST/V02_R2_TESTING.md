# V0.2 R2 · SSMP-004/005 针对性重测

**用户安排更新 · 2026-12-13**：R201–R203 已执行，日志见 `TEST/TESTResult/V02-R2-TEST/`；断网测试取消，R204/R205 按用户约定正常处理、不进行测试，不记为独立实测通过。下表保留原用例供追溯，不再安排这些已免测步骤。后续初次加入远端下劈问题已由 R3 修复，用户确认 R301–R303 全部通过，见 [R3 核查报告](V02_R3_REVIEW.md)。

## 候选与范围

- 候选：`V0.2-R2-20261213`；[安装包](../bin/SSMP-compat/candidates/v02-r2-1B064B4BBDF4/SSMP-V0.2-R2.zip)。
- 目标：Windows Steam public，游戏 `1.1.33339`，BuildID `27278562`；SSMP 程序集版本仍为 `0.3.1.0`。
- SSMP.dll SHA-256：`1B064B4BBDF4CB6982CCA83FE6479EFC744125279456DEA7A72F105AF02C57D8`。两端核对相同哈希；旧 R1 的 `42651C64…` 不适用于本轮。
- 本轮处理 SSMP-004 角色 Hook 安装时机和 SSMP-005 连接准备期间附加数据丢弃。SSMP-006 远端斩击、第三方补丁失配、完整结局 C 保持各自原状态，不因本轮构建成功而关闭。
- Release 解决方案构建和 58 项离线检查通过。未由代理启动或控制游戏，真实 FSM 和双端表现待以下手动操作。

## 准备

按 [TESTING.md](TESTING.md) 的存档备份、最小配置、候选安装和日志设置操作。关闭游戏后安装，仅复制 SSMP.dll、SSMP.pdb 和必要的 BouncyCastle.Cryptography.dll；不替换游戏程序集。先移出所有第三方插件和 Probe，确保扫描目录只保留 SSMP 及必要依赖。

实际使用的用户名、地址和端口沿用可达网络即可，记录实际值；上轮使用端口 `27101`，不必强行改成示例 `26960`。SSMP 入口仍为 `START MULTIPLAYER → Username → Direct IP → HOST/CONNECT → 选择测试存档`，以 `/list` 回包确认连接。

每个子批次从启动开始收集完整日志，退出后、下次启动前立即归档，避免覆盖。两端文件夹分开，记录游戏版本、BuildID、安装哈希、插件列表及逐项可见现象。

## R2 用例

| 编号 | 操作 | 预期与证据 |
| --- | --- | --- |
| R201 最小配置进入存档 | 单端正常 Host，选择之前触发错误的存档；入场等约 3 秒，移动、普攻、蓄力斩、正常使用已解锁的绑定/工具，坐凳起身，再 `/list`。 | 本地操作可用，列表回包正常。日志应有 `Client connection ready; replayed ...`，随后有 `Hero hooks installed after Start: skills=True, tools=True, bind=True, bench=True`。不能再出现原 `CreateSkillHooks/GetState("Extend")` 异常。 |
| R202 复活与同进程重建 | 同一进程正常敌人伤害死亡并复活，坐凳及 `/list`；普通退主菜单等 15 秒，再 Host 同一存档。重复退菜单/Host 3 次，最后正常退出。 | 死亡复活和重建房后仍能操作及通信。每个英雄实例在每次连接内仅安装一次；重连可重新安装。无重复事件、旧协程在断开后安装、FSM 异常或持续刷错。记录各轮连接、Hook 状态及列表。 |
| R203 最小配置双端 | 两端同候选建房/加入，双方 `/list`。加入者主动退菜单后重连 3 次；主机普通退菜单、重新 Host，另一端重新加入；具备可恢复断网条件时再执行原 B03。 | 加入、退出、重连、停服恢复正常。每次连接有 ready 日志，双方列表由一人恢复两人，无旧角色/残影或旧回调导致的断开；真实观察单独记录。 |
| R204 单一网络扩展回归 | R201–R203 的最小配置通过后关闭并归档。两端仅加入同版 HornetCloakColor 及其必要依赖，保留 SSMP；此轮不加入 SSMPEssentials、RebirthAnywhere、传送等插件。重新双端连接，观察披风/名字设置；加入者退菜单重连 3 次，再测试主机停服/重建和角色互换。每轮双方 `/list`，核对首次入场及重连后的披风/名字是否一致。 | 不出现 `Addon with ID ... has no defined addon packet info`、`no client addon update handler registry` 或 `Discarded chunked addon payload before ...`。ready 日志与附加 ID 提交对应，扩展快照应正常应用。若缓冲数为 0 也合法，不强求制造竞态；需同时反馈实际外观。此项仅验证 SSMP-005 接口路径，不等同于 V0.7 全模组兼容验收。 |
| R205 取消连接（有条件） | 用可自行恢复的网络按原 B06，在连接进行中按暂停键返回，然后立即加入可用主机；等至少 30 秒，再双方 `/list`。 | 旧尝试的暂存数据和回调不进入新房间；没有延迟掉线、旧超时提示或错误披风/玩家状态。记录是否确实在连接进行中取消；未覆盖则注明。 |

若出现 `Hero hook setup degraded` 或 `Skipping FSM hook`，请保留其后的 FSM 名称、状态名、动作数量和可用状态列表。该结果表示某些网络 Hook 明确降级，本地游戏处理保留；**即使能够继续游戏，也不记为完整 Hook 验收通过**。不要通过关闭日志来消除警告。技能/工具未解锁的正常入口标记未执行，不用反射或临时插件代替。

如果出现准备队列超限、`Error in ConnectEvent` 或缓冲数据解码失败，客户端会明确终止这次连接并保留原因；停止后续依赖该连接的测试，收集日志，不反复重连凑次数。

## 反馈

每个子批次收集完整 `BepInEx/LogOutput.log`、独立 Unity `Player.log`，加上 R201–R205 的操作时间、通过/失败/未执行、实际连接/Hook 状态、披风/名字观察及异常。BepInEx 的 `Unable to start Unity log writer` 仍需单独记录，不能替代独立 Unity 日志。

不必重复已经完成的所有 V0.2 项目或通关。结局未执行继续保留 C 待验；本轮遇到 `null NailSlash` 则记录当时纹章和具体攻击，按 SSMP-006 留待战斗同步阶段处理。
