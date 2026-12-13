# 更换纹章后下劈失效：日志核查 · 2026-12-13

用户报告：更换收割者纹章后，下劈没有攻击特效，也没有攻击伤害。输入为本地 `TEST/TESTResult/更换纹章后下劈bug.log`；原始日志保持 Git 忽略，不复制进报告或提交仓库。

## 结论与证据边界

**已确认该次运行的 SSMP 攻击同步代码调用了游戏已移除的 API，异常进入本地游戏的动画和攻击 FSM 调用链。这是本次现象最直接的故障线索。** 它不只影响网络发包，也可能打断本地攻击状态后续动作，符合“没有特效、没有伤害”的反馈。

**用户后续确认 · 2026-12-13：R2 已解决更换收割者纹章后下劈无攻击特效、无攻击伤害的问题。该症状记为“R2 用户确认已解决”。** 无需为同一症状另发修复候选或重复验收。反馈未附新日志或逐项用例结果，不扩展为下表全部测试通过、所有日志异常消失或双端远端效果通过。

当前 V0.2 R2 候选已包含 SSMP-002 的 API 修复；旧日志不能作为该候选的回归失败证据。以下保留旧日志分析及原重测单，作为问题追踪依据。本轮仅分析、只读静态核查并更新文档，没有修改业务代码、重新构建、部署或由代理启动游戏。

## 日志定位

行号以输入文件原文计数；日志末尾截断，且各事件没有时间戳。

| 行号 | 证据 | 判断 |
| --- | --- | --- |
| 15、24–37 | 加载 11 个插件；SSMP 标为 `0.3.1.0`，`EventHooks.Initialize()` 因 `Die(Boolean, DeathTypes)` Hook 参数不匹配而抛错，随后仍出现插件 loaded 信息。 | SSMP 为部分初始化；loaded 不能代替完整初始化。旧运行和新候选版本号相同，不能据此认定二进制相同。 |
| 231–260 | 内置服务器监听 `27101`，客户端请求 `127.0.0.1:27101`，握手成功、连接接受并收到服务器信息。 | 已有单端 Host 和本地连接证据，并非仅直接进入普通单人游戏。没有 `/list` 回包，不扩大为全程连接及网络功能验收。 |
| 254–257 | `Addon with ID 0 has no defined addon packet info`。 | 对应既有 SSMP-005 连接准备窗口问题；不是本地攻击 API 异常的直接调用源。 |
| 263 | 唯一纹章更新为 `Hunter → Wanderer`。 | 未记录 `Reaper` 更新；保留用户“换成收割者”的观察，但无法把具体异常逐次绑定到该纹章或换装时刻。初始化中途失败也可能影响后续纹章 Hook，不能以缺少记录反证用户未换装。 |
| 274–288 | `CreateHeroHooks → CreateSkillHooks → GetState("Extend")` 抛错，由 HornetCloakColor 的 postfix 报告。 | 抛错源在 SSMP，对应 SSMP-004；不能直接归因于披风模组。 |
| 291–607 | 16 次 `MissingMethodException: ... HeroNailImbuement.get_CurrentElement()`，均经过 `SlashBase.GetEffectInfo → AnimationManager.OnAnimationEvent → ...WarpClipToLocalTime`。其中 7 个堆栈包含 `Tk2dPlayAnimation.DoPlayAnimation → FsmState.ActivateActions`。 | 攻击附加数据采集失败，且异常已越过 SSMP 返回本地动画/FSM 调用方；不是只有远端找不到斩击资源。日志没有输出对应 clip 名，不能把 16 次都称为下劈。 |
| 610–620 | 主动发送断开并停服。 | 攻击异常位于连接接受之后、这次主动断开之前；不据此保证期间所有数据包成功。 |
| 624–640 | `FsmExecutionStack is not empty`，7 条 `Crest Attacks` 泄漏警告。 | 支持该次攻击 FSM 执行过程存在异常退出；与上述 7 个 FSM 调用栈相符，但不能据数量相同认定逐次一一对应或完整根因已证实。 |

启动头的 `2026/12/12 22:38:18` 不作为本次会话精确开始时间；文件修改时间也不代替操作时间。该日志没有提供游戏版本、Steam BuildID 或实际 SSMP.dll 哈希，环境仍待补充。

## 为什么同步异常可能让本地攻击也失效

日志中的路径为：

```text
游戏/PlayMaker 播放角色攻击动画
  → tk2dSpriteAnimator.Play
    → WarpClipToLocalTime
      → SSMP 的动画 Hook 回调
        → AnimationManager.OnAnimationEvent
          → SlashBase.GetEffectInfo
            → 调用已移除的 get_CurrentElement()，抛出异常
  ← 异常返回游戏动画或 PlayMaker 动作执行栈
```

`EventHooks.OnSpriteAnimatorPlay` 和 `OnSpriteAnimatorWarpClipToLocalTime` 均先执行各自原方法，再通知订阅者。但 Play 内部仍会调用 Warp，因此 Warp 后的订阅者抛错可以打断外层 Play；“先调用 orig”不表示整个上层游戏动作已完成。SSMP 此处没有把该异常局限在同步逻辑内。

只读核对目标游戏程序集后，`HeroController.DownAttack(ref bool)` 的 `Custom` 分支通过 `crestAttacksFSM.SendEvent(Config.DownSlashEvent)` 执行专用下劈，随后才调用 `DidAttack()`；普通 Slash 和 DownSpike 使用其他分支。这解释了为什么 FSM 动画动作中的同步异常可能让某些纹章的下劈表现受损程度不同。**本轮没有加载真实收割者的序列化 Config/FSM 资源，不声称已核实该纹章的分支、状态名或特效/伤害动作顺序。** 特效和命中恢复仍须正常输入验收。

## 当前修复状态

- 只读检查安装游戏 `Assembly-CSharp.dll`，SHA-256 为 `A6C208D7ED092493D569D13FAA772E68FB2D7BAE11E5723E8A354F9AC5DEF937`，与 STATE 的目标 `1.1.33339` / BuildID `27278562` 程序集记录相符。`HeroNailImbuement` 公开实例方法为 `NailElements GetCurrentElement(bool)`，没有旧 Getter。
- 当前源码 `SlashBase.GetSlashEffectInfo(bool)` 已调用 `NailImbuement.GetCurrentElement(includeNailArt)`；普通斩击使用 `false`，蓄力斩通过 `NeedleStrike` 使用 `true`。收割者 `Reaper` 已在既有纹章映射中，不属于未知新增纹章降级。
- 使用 Mono.Cecil 只读核对当前构建 `bin/Release/netstandard2.1/SSMP.dll` 的成员引用，附魔读取为 `GetCurrentElement(System.Boolean)`，没有 `get_CurrentElement()` 引用。DLL SHA-256 为 `1B064B4BBDF4CB6982CCA83FE6479EFC744125279456DEA7A72F105AF02C57D8`，与 R2 候选相同。
- 旧日志还包含 SSMP-001、004、005 的特征；当前候选已有对应修复，收割者下劈症状已获用户确认解决。不能据旧日志确定当时具体使用了哪一历史构建，也不能据本次简要反馈关闭其他问题的全部验收项。
- SSMPEssentials 的 `DoSpecialDamage/isFrostDamage` 和 RebirthAnywhere 的 `Die/frostDeath` 补丁失败分别属于第三方失配；不能由此直接解释 SSMP 的 `get_CurrentElement()` 调用。
- SSMP-006 的远端 `null NailSlash` 与本次本地 API 异常分别跟踪。本日志没有证明它们同源；本地恢复不等于双端远端攻击通过。不新增全局吞异常或改写原游戏攻击流程。

## 原针对性重测单（保留追踪）

收割者换装后下劈无特效、无伤害的症状已按用户反馈关闭。以下步骤为反馈前准备的重测单，不代表用户逐项执行或通过；换回/切场景及双端远端效果仍未单独确认。

使用 [V0.2 R2 安装包](bin/SSMP-compat/candidates/v02-r2-1B064B4BBDF4/SSMP-V0.2-R2.zip)，按 [TESTING.md](TEST/TESTING.md) 备份存档、开启完整日志并准备最小插件配置。核对实际启动配置中的 SSMP.dll SHA-256 为上述 R2 哈希，扫描目录仅保留一份 SSMP 及必要依赖，移出第三方与临时 Probe。本轮不需要新候选。

| 编号 | 正常操作 | 预期与记录 |
| --- | --- | --- |
| DS01 连接基线 | 主菜单 `START MULTIPLAYER → Username → Direct IP → HOST → 选择存档`，入场后 `/list`。 | 列表有本机用户；保留 Host 启动、客户端连接及 `Hero hooks installed after Start` 的日志。出现降级则原样保留，不能记完整通过。 |
| DS02 换装前对照 | 记录原纹章名称、场景及时间，普通攻击及跳跃后下劈各 3 次，选择可安全重复命中的普通敌人观察。 | 分别记录角色动作、攻击特效、敌人受击/生命变化及下劈反弹；未命中不计“无伤害”，不要只凭第三方伤害数字判断。 |
| DS03 收割者下劈 | 通过游戏正常换装入口换为收割者，记录换装时间。起身后普攻，再跳跃按住下方向并按攻击，重复 3 次；结束 `/list`。 | 本地特效及实际命中正常、连接仍可用；不出现旧 Getter 异常或 `Crest Attacks` 执行栈警告。若首次即失败，保留该次并停止重复刷错，记录具体敌人及现象。 |
| DS04 换回及重新入场 | 换回原纹章验证下劈，再换收割者；切换相邻场景后再测，最后正常退出。 | 两次换装和重新入场后均正常；核对完整退出日志有无 FSM 泄漏。没有原纹章/技能则注明未覆盖。 |
| DS05 双端（有条件） | 单端通过后，两端同游戏版本和同 R2 哈希，双方 `/list`，同场景轮流换收割者并下劈。 | 分开记录本地特效和敌人命中、另一端看到的动作/特效及连接状态；双端不足标记阻塞，不把 DS03 的通过扩展到远端。 |

每轮归档完整 BepInEx `LogOutput.log` 和 Unity `Player.log`，附游戏版本/BuildID、安装哈希、插件列表、用例结果和换装/异常时间。若 Unity 日志无法取得请注明，日志截断也需注明。若 R2 仍失败，先据新堆栈核查真实收割者的 Config/FSM 和本地特效激活路径；仅在取得必要证据后作局部修复。第三方插件在最小配置通过后逐个加入复测。
