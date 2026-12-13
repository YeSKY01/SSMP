# V0.2 R3 用户测试核查 · 2026-12-13

用户确认 [R301–R303](V02_R3_TESTING.md)“全部通过”。**SSMP-006 初次加入远端下劈问题验收关闭**：初次加入、重连和主客互换后，无需更换纹章即可显示下劈动画与特效，后续换装、再入场回归通过。不要求重复该轮；断网及 R204/R205 的免测安排保持不变。

## 用户结果与日志证据

| 用例 | 结论 | 证据 |
| --- | --- | --- |
| R301 初次加入 | 用户确认通过 | [Client:120](TESTResult/V03-R3-TEST/20261213-V02R3-R30x-Client.log#L120) 发送 Wanderer 入场快照；[Server:152](TESTResult/V03-R3-TEST/20261213-V02R3-R30x-Server.log#L152) 将加入者 Hunter 更新为 Wanderer，153 行处理入场，156 行观察端应用 Wanderer、157 行生成场景角色，均在手动换装之前。 |
| R302 重连与主客互换 | 用户确认通过 | [Client:141](TESTResult/V03-R3-TEST/20261213-V02R3-R30x-Client.log#L141) 重连 ready、161 行再次发送 Wanderer；[Server:181](TESTResult/V03-R3-TEST/20261213-V02R3-R30x-Server.log#L181) 对新连接再次先应用 Wanderer，再入场。角色互换结果来自用户确认，现有两份日志未单独归档互换后的第二组身份。 |
| R303 换装与换场景回归 | 用户确认通过 | [Client:167](TESTResult/V03-R3-TEST/20261213-V02R3-R30x-Client.log#L167) Wanderer→Reaper；172/179 行分别向 Cog_04/Cog_Bench 发送 Reaper 入场快照，185 行换回 Wanderer；Server 187–205 行有对应更新与入场。 |

两端均未出现 `Cannot play animation with null NailSlash` 或 `Could not find clip in normal library`，也未再出现旧 Extend 异常、附加类型/处理器未注册或 `Failed to create packet`。日志证明纹章传递与应用次序，真实动画、特效与操作结果采用用户验收反馈；未附独立命中/血量记录，不据此宣称完整 PvP 或 V0.4 战斗验收通过。

## 环境与原始材料

- 目录实际为 `TEST/TESTResult/V03-R3-TEST/`，沿用用户原名；文件名及用例对应 **V0.2 R3**。
- Server 为 YeSKY（253 行），Client 为 Murry（214 行）；各加载 SSMP `0.3.1.0` 一个插件，各有一次初始化完成。Server 1 次、Client 2 次 connection-ready，入场纹章分别为 Beast 与 Wanderer。
- 目标候选为 `V0.2-R3-20261213`，目标游戏 `1.1.33339` / BuildID `27278562`；候选 DLL SHA-256 为 `88551CA6A422095D3B0C573F53D937BA7B05A775613FD94CB25D879A937C1DD8`。用户此前确认两端游戏/模组版本一致。日志内未附具体游戏版本、BuildID、运行安装哈希或独立 Unity Player.log，不将候选清单代替运行时哈希证据。
- BepInEx `5.4.23.4`，Unity `6000.0.61.7643309`。日志标题的日期是程序信息，不用于推断逐项操作时间。

| 原始日志 | SHA-256 |
| --- | --- |
| [20261213-V02R3-R30x-Server.log](TESTResult/V03-R3-TEST/20261213-V02R3-R30x-Server.log) | `B358665BCF229A8ED752852E9097F553CAF823FC9AC5035294482921C37DA652` |
| [20261213-V02R3-R30x-Client.log](TESTResult/V03-R3-TEST/20261213-V02R3-R30x-Client.log) | `C3ED4BC34D66739AE626CF988AFFCC5493C965E0414681A8809C2888E6F7D83D` |

原始日志保持本地 Git 忽略，以上链接供本机核查；仓库不提交原始文件。

## 独立遗留项与本轮变更

Pale Nail Hook 仍无法定位：Server 141–142 行、Client 115–116/155–156 行，共 3 次 `skills=False, tools=True, bind=True, bench=True`。SSMP-004 的初始化中断修复有运行证据，完整技能同步仍未通过。Unity log writer 及 UI/GameManager/GameCameras 单例提示仍存在，停服尾部还有取消握手记录，不描述为零异常。退出尾包竞态独立保留。结局 C 未执行，SSMP-003 的运行验收尚未关闭。

本轮只更新文档、状态和测试索引，适配 `TEST/` / `TEST/TESTResult/` 新布局。未修改业务代码、原始日志或历史候选包，未重新构建、部署或运行游戏。67 个本地 Markdown 文件链接检查通过，`git diff --check` 通过；两份原始日志仍被 `.gitignore` 第 48 行排除，哈希与上述记录一致；候选及当前 Release DLL 哈希均与 R3 记录一致。构建及离线 322 个断言沿用 R3 已有结果，详见 [STATE.md](../STATE.md)。
