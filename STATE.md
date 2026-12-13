# SSMP 兼容性开发状态

截至 2026-12-13（北京时间），**V0.6 R1 已核查双端日志，本轮已测范围用户验收通过；钓鱼因暂未获得能力，按用户要求记为认可/免测通过，未实测、不要求补测**。用户已开始 V0.6 R2，SSMP-011 船只航行/返航仍待 [C610–C613](TEST/V06_R2_TESTING.md) 反馈；不重跑 R1。当前安装候选仍为 `V0.6-R2-20261213`（`0.3.2.1`），此前 1,882 个离线断言、解决方案 Release 0 错误/25 条既有警告不变，本次仅核查与更新文档。R1 两端只加载 SSMP `0.3.2.0`，有连接、Seafarer 快照/换装、蓄力斩、Bay_Shop 往返、死亡后再入场和两人列表证据；元素/特殊死亡等具体表现采用用户总体反馈，不补写逐项全量实测。见 [R1 验收核查](TEST/V06_R1_TEST_REVIEW.md)。Linecaster 交互仍本地降级，Pale Nail 计划外，SSMP-009/010、地图/门回退/音频诊断、退出尾包及结局 C 独立保留。断网、R204/R205 仍免测。原始反馈实际位于忽略目录 `TEST/TESTResult/V06-R1-TEST/`。

## V0.6 R1 用户验收与日志核查 · 2026-12-13

- **用户结论**。已完成 R1，“基本全部通过”；接受本轮已测功能，不将其写成每个子项/次数均有独立证据。钓鱼因能力暂不可得，按明确指示记“用户认可/免测通过，未实测”，不要求补测，不把免测改写为完整钓鱼同步已实现；C605 中非钓鱼清理项不自动纳入免测。当前进入 R2 航行/返航，R1 不重跑。
- **实际输入与运行证据**。`TEST/TESTResult/V06-R1-TEST/` 两份日志，Server 342 行、Client 231 行；每端只有 SSMP 0.3.2.0 一个插件，各一次初始化/ready，各三次两人列表。Host 27101，加入者经 FRP UDP Direct；Seafarer 入场前快照、与 Wanderer 换装、加入端三次远端 Seafarer 蓄力斩调用、双方死亡各一次及再入场后列表均有记录。房主两次、加入者三次 Bay_01↔Bay_Shop 往返有主持权转移。不补写独立重连/主客互换、SeafarerV2、逐次强化 Tear/元素字节或死亡类型证据；行为结论使用用户总体反馈。完整行号、哈希、边界见 [验收报告](TEST/V06_R1_TEST_REVIEW.md)。
- **日志诊断**。无托管异常堆栈、旧 API、未知纹章/动画、null NailSlash、附加包未注册或 Failed to create packet；每端一次 Pale Nail/skills=False 降级，既有 UI/日志器/启动及音频诊断保留。Server 四次 Arborium map-scene 提示；门入口 door1→door2 回退 S 两次/C 三次，均继续入场，暂列非阻塞观察、未确定归因。停服尾包再次触发新握手后取消，退出尾包遗留不关闭；本轮无 No particles 也不关闭 SSMP-009。
- **验收边界与后续**。本轮目标仍为游戏 1.1.33339/BuildID 27278562、候选 R1；日志实际记录 0.3.2.0，无安装哈希、实际 BuildID、独立 Player.log 或逐项报告，不以保管候选哈希替代运行哈希。只有 Bay_Shop 往返，没有 R2 0.3.2.1、船只修正 Hook 或岛屿返航证据；SSMP-011 保持运行待验。用户已开始 R2，按 C610–C613 收集结果，钓鱼免测及 R1 已通过范围不再安排。
- **本次变更**。仅新增日志核查报告、更新验收/免测和测试索引，没有修改业务代码或重建/部署/启动游戏。R1/R2 DLL、ZIP 及原始日志保持原样；历史静态与构建结果保留其执行时范围。

## SSMP-011 · 航行/返航预加载 · V0.6 R2 · 2026-12-13

- **用户反馈**。用户 V0.5+MapWarp 航行/返航报错但可继续操作。`TEST/TESTResult/V0.5-进入新场景/20261213.log` 为 589 行，加载 SSMP `0.3.1.0`、MapWarp `1.2.3`，有 Host/ready 和两次 `Bay_Island_Twins/Test → Bay_01` 模式不匹配、tilemap 为空、无效卸载堆栈及后续入场。没有最小配置对照、运行 DLL 哈希/BuildID 或独立 Unity 日志，不归因为 MapWarp，不扩大为全部路线独立复现。原始日志哈希及行号见 [核查报告](TEST/V06_R2_BOAT_REVIEW.md)。
- **只读依据**。本机目标仍为游戏 `1.1.33339`、Steam public/BuildID `27278562`、原程序集 SHA-256 `A6C208D7ED092493D569D13FAA772E68FB2D7BAE11E5723E8A354F9AC5DEF937`。游戏 SceneLoad 固定按 Additive 接收；ScenePreloader 发现模式不匹配仅报错仍复用操作。71 个 Bay bundle 中 13 个船/商店 `Control / Return Leave 2` 动作请求 Single，同 FSM 后续使用 BeginSceneTransition；Single 提前卸载与堆栈吻合。潜艇 Single 过场明确排除；不是无模组运行复现。
- **实际代码**。FsmPatcher 用完整 public void OnEnter() 签名安装 Hook，仅对上述对象/FSM/状态、Bay 源/目标及 Single 模式临时传入 Additive 参数，显式设置 PlayMaker EnumType。原动作/Finish 仍由游戏执行，finally 恢复原参数引用，不写共享变量或原资源、不吞卸载异常。跟随连接注册及断开释放；安装/命中各有日志，真实 Hook 和入口命中待验。包布局、公共事件及服务端/MMS 业务未改。
- **构建与离线**。LocalBuildProperties 不存在，未部署或启动游戏。SDK `9.0.321`，沿用已还原锁依赖、`--no-restore`，包/锁/源映射未变。插件及最终解决方案 Release 通过，0 错误/25 条既有警告；初次默认并行构建被取消，单节点重跑成功。1,882 PASS（原 1,853+29），新增限定范围、潜艇排除、目标签名和假 original 参数隔离/原次数/正常及异常恢复；未执行游戏 OnEnter、Finish 或真实加载/Detour。资源核查程序保留于 `Tests/Compatibility/InspectBoatPreloads.py`。
- **候选与待验**。`V0.6-R2-20261213`，程序集 `0.3.2.1`，DLL SHA-256 `98253420AC3358CAAA0435593F6A6B94BEF4B5ED27B446D9047782EFB996531B`，目录 `bin/SSMP-compat/candidates/v06-r2-98253420AC33/`、包 `SSMP-V0.6-R2.zip`。9 份包文件及 ZIP 内哈希一致、21 份实际源码哈希保管、90 个本地文档链接有效，核查记录 `bin/SSMP-compat/v06-r2-package-verification.json`；R1/历史候选 DLL 哈希未变，原始反馈与产物均保持忽略。包含当前 R1 扩展适配，不是 V0.5 专用补丁；两端必须同候选。历史包不覆盖。按 [C610–C613](TEST/V06_R2_TESTING.md) 最小配置 Host、船只往返、普通门/重连，再可选加入 MapWarp 与双端；无条件项记阻塞。SSMP-011 已实现，用户已开始 R2、运行结果待反馈，不关闭；R1 已测范围及钓鱼免测已按上节登记，不重复整轮。

## V0.6 R1 开发与候选 · 2026-12-13

- **目标与静态清单**。重新只读确认游戏 `1.1.33339`、Steam public/BuildID `27278562` 及原程序集哈希 `A6C208D7ED092493D569D13FAA772E68FB2D7BAE11E5723E8A354F9AC5DEF937`。解析实际资源得到 13 个纹章（新 ID 为 Seafarer、Seafarer_v2）、71 个工具配置、现有六类技能及 71 个 Bay 场景 bundle；不把 test/intro 或资源存在记为可玩/已测。详细范围、序列化资源核查和降级见 [V0.6 开发报告](TEST/V06_REVIEW.md)。
- **实际代码**。新纹章编号追加为 11/12，入场复用既有纹章快照；追加 51 个动画 ID，接入下刺、各方向 Tear、成功消耗 pip 后的强化 Tear、蓄力斩、绑定及 Linecaster 姿势。保留斩击位 0–3，追加 Salt 位 4，普攻/蓄力分别读取 false/true；远端附魔用发送者标记，替换会读取观察者装备的复制组件。新斩击移除本地 FSM，支持 Tear 没有普通碰撞器的资源。
- **死亡与副作用边界**。公开死亡事件仍为两个 bool；内部作用域保存准确 DeathTypes，普通/冰冻字节保持 0/1，盐化新增 2；具名 original 委托保留参数/返回值/顺序。远端仅复制已检查的粒子/盐化像，使用简化视觉时序，激活前去除相机/冻结/本地 FSM 等副作用；离场或池复用使延迟隐藏失效。没有运行游戏原版死亡 FSM、改写本地死亡类型或证明实际视觉已播放。
- **明确适配范围**。Salt Satchel 走元素同步，Deep Pearl 走现有移动/游泳；Linecaster 同步人物姿势，鱼线、浮标、鱼获与钓点交互仍本地处理。Pale Nail 排除，不把现有六种技能统计当作 Hook 全部安装；没有新增敌人/Boss AI 或共享存档协议。盐化粒子资源缺失有普通远端死亡降级与诊断，SSMP-009 并未由此关闭。
- **验证**。检查 LocalBuildProperties 不存在；SDK `9.0.321`、锁定依赖强制还原成功，依赖/锁文件/包源映射未变。全解决方案 Release 0 错误、25 条既有警告，随后增量 0 错误/0 警告。1,853 个 PASS，覆盖所有 13 纹章初始快照、32 个斩击字节、3 类死亡、51 个新增动画转发、六类元素及死亡 Hook 的假 original/发送器/嵌套和异常恢复。历史 R1 在 Seafarer 网络仍降级为 Hunter 的新断言失败，当前通过。原游戏资源仅只读元数据解析，未执行游戏方法或真实安装 Detour。
- **候选**。`V0.6-R1-20261213`，程序集 `0.3.2.0`，DLL SHA-256 `375A3144B31C30FCB4E8E672B859E1BC176843D3BD890BD4AA8082B4E085C1A1`；目录 `bin/SSMP-compat/candidates/v06-r1-375A3144B31C/`，包名 `SSMP-V0.6-R1.zip`。基线 `14855f1`，清单保管 19 份实际源码哈希；7 份包文件及 ZIP 内哈希一致，71 个本地文档链接有效，历史候选 DLL 哈希未变，核查记录为 `bin/SSMP-compat/v06-package-verification.json`。两端/独立服务端须同候选；当前握手不自动协商候选版本，禁止混用旧版。未部署、启动或控制游戏，历史包和原始日志未覆盖。
- **发出时待验（历史）**。R1 发出时 C600–C606 均待用户正常入口反馈；现已收到两端日志及“基本全部通过”的确认，已测范围接受，钓鱼因未获得能力用户认可免测通过。实际证据与未逐项记录的边界以上方 [R1 核查](TEST/V06_R1_TEST_REVIEW.md) 为准，不再按旧说明要求重跑；R2 航行/返航单独待验。

## 计划外已知限制 · Pale Nail · 2026-12-13

- **用户决定**。用户认为 Pale Nail 同步降级不影响主要玩法，明确要求暂不修复、排除在计划外。
- **执行范围**。从当前开发与验收计划中移除 Pale Nail 的专用目标/发射同步修复及专项测试，不自动纳入后续 V0.6–V1.0 工作，也不作为当前里程碑验收阻塞项。仅在用户重新明确要求时恢复计划。
- **实际状态**。保留现有降级代码与诊断，仍属未修复的已知限制，不记为技能完整同步通过；SSMP-004 中此前已修复的初始化中断及其他 Hook 结果不变。本次仅调整文档计划，没有修改代码、重建或新运行验证。

## V0.3–V0.5 R1 用户验收与日志核查 · 2026-12-13

- **用户结论**。用户明确反馈减少部分测试量、其他功能全部正常，接受本轮角色/基础战斗/地图功能验收；C356 冰冻与盐化死亡未执行、按用户认可免测通过，不重排。未提供逐行报告，不将此反馈写成原计划的每个重复次数、长针/狂暴等细项均有独立运行日志。完整证据及影响分析见 [R1 日志核查](TEST/V035_R1_TEST_REVIEW.md)。
- **输入与连接证据**。`TEST/TESTResult/V03-V05-R1-TEST/` 的 Server 409 行、Client 243 行，两端各仅加载 SSMP 1 个插件，各一次初始化完成/connection-ready。主机端口 `27101`，加入端为 FRP 域名的 UDP Direct，不作为 Steam/MMS 或纯局域网直连验收。单端/双端列表、入场前纹章应用、双方普通死亡后再入场及死亡后两人列表、双方各 10 次入场/9 次非断开离场（含死亡复活）、主持权转移和主动退出停服均有证据。动作、地图显隐与位置正确采用用户观察；不记为双方各做满 5 次专用往返。
- **SSMP 结果**。未出现托管异常堆栈、旧 Extend/附魔 API 错误、附加包未注册、`null NailSlash`/动画库缺失、`Failed to create packet` 或连接超时；SSMP-007/008 本轮范围用户验收关闭。两端各一次 `skills=False, tools=True, bind=True, bench=True`，Pale Nail 降级继续保留；不是全部 Hook 完整安装。两端各一次 `Death: No particles`，定位为 `Core/Pt Spider Fall` 查找失败后跳过死亡收尾辅助粒子，登记低优先级 SSMP-009，不等于死亡复活主流程失败。
- **其他诊断**。Arborium 的 `Next Area Right (2)` 缺少 map-scene 父节点，Server 5 次/Client 1 次；只读目标程序集定位到游戏 `MapNextAreaDisplay.Refresh` 的条件输出，无异常抛出，缺堆栈/原版对照时不确定触发归属。每端 42 条非根对象 DontDestroyOnLoad、1 条重复 EventSystem 提示，与现有 SSMP UI 调用模式一致且 R3 已有，登记低优先级 SSMP-010。Unity log writer、启动单例及音频提示仍有，不把本轮描述成零异常；用户没有报告对应可见/可听见故障。
- **证据边界**。本轮目标仍为游戏 `1.1.33339`、BuildID `27278562`、候选 `V0.3-V0.5-R1-20261213`，保管 DLL 哈希仍为 `8BEC50DF737986F3466473AA4CB5767FD4388B2A3E2528D6F1442D235F44B0E5`。两端日志只记录 `0.3.1.0`，未附运行时安装哈希、实际 BuildID、独立 Unity 日志或精确时长，不将候选哈希当作两端实测哈希。盐化专属远端表现属 V0.6；特殊死亡免测不扩展为该扩展适配已完成。退出尾包问题本轮未复现，不凭一次正常收尾关闭。
- **本轮变更**。仅新增核查报告、更新阶段/用例状态与索引，没有新增业务代码修改、重新构建、部署或启动游戏；候选和原始日志保持原样并校验哈希。V0.3–V0.5 不再安排整轮补测；后续可进入 V0.6，其他非阻塞遗留按对应范围处理，Pale Nail 按用户决定排除在计划外，C 结局独立保留。

## V0.3–V0.5 合并开发与候选（发出时记录）· 2026-12-13

- **用户安排**。三个里程碑合为一次开发、一个候选和一轮双端测试，以同一次移动/攻击/死亡/场景往返共同覆盖角色、战斗与地图；不要求先补测结局 C，也不重复已通过的 R3 或已免测项目。完整依据见 [合并核查报告](TEST/V035_REVIEW.md)，本轮只按 [C350–C357 合并测试单](TEST/V035_TESTING.md) 执行。
- **实际修复**。SSMP-007：服务端在 HasMapIcon=false 且 PlayerUpdate 含地图位置时提前 return，跳过同包攻击/死亡动画；改为只跳过地图广播，保留战斗处理。SSMP-008：地图首次原点也发送，关闭再启用重发位置；过渡期间暂缓计算；无地图场景对象不广播无效哨兵；开图时补建静止同伴缺失图标；清图销毁后清空对象引用，断开复位地图显隐。V0.3 沿用已存在的角色池、出生位置、朝向与插值实现，核查并纳入组合回归，没有为阶段编号重写已有功能。
- **静态与编译**。目标游戏 `1.1.33339`、Steam BuildID `27278562`，原游戏程序集 SHA-256 仍为 `A6C208D7ED092493D569D13FAA772E68FB2D7BAE11E5723E8A354F9AC5DEF937`。核对地图/死亡方法签名、地图哨兵控制流及入场/复活 IL 匹配位置。SDK `9.0.321`，锁定依赖还原与解决方案 Release 构建通过，0 错误、25 条既有警告；依赖、锁文件、公共事件、包布局、枚举位和盐化降级不变。构建前确认 LocalBuildProperties 不存在，没有部署或启动游戏。
- **离线证据**。851 个 PASS：原 322 个断言保留；新增目标签名/枚举 5 个和组合路径 524 个（含线格式往返）。两个同步模式 × 双向发送，覆盖组合移动/朝向/地图/攻击、16 种斩击标志、普通/冰冻死亡字节转发、同场景战斗和跨场景地图边界、每组 5 次换场景往返及主持权/唯一快照。历史 R3 DLL 通过原断言后在新增首个地图+攻击/冰冻死亡组合断言失败，当前候选全部通过。游戏程序集仅用于只读元数据解析；未实例化 Unity 对象、执行游戏方法或证明正常输入/渲染。日志在 `bin/SSMP-compat/v035-*.log`，详情见报告。
- **候选**。`V0.3-V0.5-R1-20261213`，程序集 `0.3.1.0`，DLL SHA-256 `8BEC50DF737986F3466473AA4CB5767FD4388B2A3E2528D6F1442D235F44B0E5`，独立目录 `bin/SSMP-compat/candidates/v035-r1-8BEC50DF7379/`，包名 `SSMP-V0.3-V0.5-R1.zip`。本轮工作区起点为 `79923c1`，清单记录三份实现/回归源码哈希；6 份候选文件和 ZIP 内哈希均核对一致，53 个本地文档链接有效，产物与原始反馈目录保持 Git 忽略。核查结果为 `bin/SSMP-compat/v035-package-verification.json`。历史候选未覆盖，不含原始游戏 DLL、存档、本机配置或日志。
- **发出时的运行边界（历史）**。开发者未启动游戏，当时 C350–C357 待用户反馈；现已收到上述缩减测试量后的功能正常确认及双端日志，特殊死亡按用户认可免测通过，不再按旧清单要求补测。盐化专属远端表现仍属 V0.6；Pale Nail、退出尾包和结局 C 独立保留。

## V0.3–V0.5 合并执行清单（本轮结束）

- [x] 完成三阶段现有路径、目标 API/IL 核查和已确认同步缺口修复。
- [x] 完成锁定还原、全解决方案构建、新旧候选回归对照、独立候选保管。
- [x] 提供一次准备、同一会话和同一份反馈的 C350–C357 测试单，更新索引及阶段状态。
- [x] 收到并核查本候选两端启动、连接、基础玩法及收尾日志。
- [x] 接受用户缩减部分测试量后的功能正常反馈，V0.3/V0.4/V0.5 本轮范围验收通过；不补写原计划全量执行。
- [x] C356 冰冻死亡、盐化降级按用户认可免测通过，不再补测，不写成真实场景触发。
- [x] 完成日志异常归属分析；保留 Pale Nail、登记 SSMP-009/010 及地图/音频诊断，无新阻塞性故障，不要求重跑整轮。

## 当前测试协作方式 · 2026-12-13

- **流程变更**。按用户要求改为开发者准备候选与测试单、用户在游戏中手动操作并反馈日志、开发者分析与修复后提供重测单。操作手册为 [TESTING.md](TEST/TESTING.md)，开发约定同步到 [AGENTS.md](AGENTS.md)。默认不再以代理控制游戏或临时反射插件作为正常入口验收方式。
- **当前反馈**。V0.6 R1 已核查，已测范围用户验收通过、钓鱼能力不可得认可免测；用户开始 R2 航行/返航，待其反馈。V0.3–V0.5 R1 的缩减测试量验收与特殊死亡免测见上节及 [R1 核查](TEST/V035_R1_TEST_REVIEW.md)。原 A/B、R2/R3 结果保留，R301–R303 已通过，R204/R205 及断网免测不变。SSMP-003 的 C 结局保留未执行。
- **流程调整时的记录**。当时仅调整测试文档与开发约定，未修改业务代码；核对 Host/Connect、普通退菜单断开和停服行为及 `/list` 回包。原 V0.1 候选哈希为 `FEA9F4F552826A75E16E8239C4AD806749EF54D8ADDB22BAC6490AA639EBF5A5`，后续 V0.2 候选见下一节。
- **运行状态**。V0.6 R1 两端也均为仅加载 SSMP 一个插件；R2 尚无反馈。R201–R203、R301–R303 和 V0.3–V0.5 R1 均有用户反馈；R201/R202 为 11 插件环境，R203 两端为 4 插件环境，R3 和本轮 R1 两端各仅加载 SSMP 1 个插件，不能将历史各轮统称最小配置。具体游戏版本/BuildID、运行时安装哈希和独立 Unity 日志仍未附。开发代理未控制、启动或部署到游戏。

## V0.2 R3 用户验收与测试目录调整 · 2026-12-13

- **结果**。用户明确回复 R301–R303“全部通过”，据此关闭 SSMP-006 的本次初始纹章问题；首次加入、重连、主客互换后的真实远端下劈及换装/再入场回归均计为用户验收通过。日志不直接证明每次视觉播放或伤害数值，行为结论使用用户观察；不扩展为 V0.4 全战斗或所有 DLC 内容通过。
- **日志证据**。实际目录为 `TEST/TESTResult/V03-R3-TEST/`（沿用用户目录原名，文件与用例均为 V0.2 R3）。Server 253 行、Client 214 行，各初始化完成一次，分别有 1/2 次 connection-ready；两端均未出现 `null NailSlash`、对应动画库缺失或旧附加包未注册错误。Server 152–157 行显示加入者 Wanderer 先于入场应用，181–186 行显示重连后同样顺序；Client 120/161 行分别发送初次加入/重连的 Wanderer 入场快照。后续有 Reaper 换装及相邻场景往返。主客互换通过由用户确认，现有两份日志未单独归档第二组身份。
- **独立遗留项**。两端合计 3 次 `skills=False, tools=True, bind=True, bench=True`，Pale Nail 降级继续保留；Unity log writer、UI/GameManager/GameCameras 单例提示及退出尾包取消握手仍存在，不将本轮描述为零异常。结局 C 未执行，不关闭 SSMP-003；R204/R205 和断网免测安排不变。
- **目录与本轮变更**。按用户已完成的移动更新 AGENTS、README、STATE、测试文档与报告链接；新增 [测试索引](TEST/README.md) 和 [R3 核查报告](TEST/V02_R3_REVIEW.md)。离线检查程序仍位于 `Tests/Compatibility/`。原始日志继续被现有 Git 忽略规则排除；未改原日志、业务代码或历史候选包，未重新构建、部署或启动游戏。文档链接、忽略规则及日志/候选哈希核查见 R3 报告。

## R201–R203 反馈与 V0.2 R3 初始纹章修复 · 2026-12-13

- **用户安排**。R201–R203 已完成，断网未测且无需再测；R204/R205 按用户约定正常处理、不进行测试，作为用户认可/免测记录，不标为独立实测通过。R2 手册原步骤保留为历史，当前重测仅针对新 SSMP-006，不要求重做 R2 全轮或原本已确认解决的本地下劈症状。
- **输入与证据**。`TEST/TESTResult/V02-R2-TEST/20261213-R201-R202.log` 共 592 行，4 次 connection-ready、5 次单人列表回包，包含死亡发包及重新入场后列表回包和同进程三次重建。`20261213-R203-Client.log` 共 326 行，5 次 connection-ready，包含主动退出/重连及 Shutdown 后重新加入；`20261213-R203-Server.log` 共 439 行，2 次本地 ready，记录对应玩家入场与重连。三份均未出现旧 Extend 异常、附加类型/处理器未注册或 `Failed to create packet`；均仍有 Pale Nail 提示，合计 11 次 `skills=False, tools=True, bind=True, bench=True`。因此 SSMP-004 的中断修复及后续独立 Hook 有运行证据，但 Pale Nail 及技能完整安装不能记为通过。SSMP-005 在本轮覆盖的连接/回放路径未再复现旧错误；R204 按用户免测安排结束，不扩展为所有第三方兼容通过。
- **SSMP-006 双端现象**。用户确认无论哪种纹章，加入者初次入场后主机看不到其下劈动画、特效或攻击效果；加入者本地及反方向正常；更换任意纹章后恢复。交换主客仍发生于主机观察加入者的方向，该角色互换结论来自用户观察。Server 日志 372–411 行有 20 对动画库缺失/`null NailSlash`；412–415 行首次记录该次加入者 `Hunter→Reaper→Wanderer` 并广播。Client 日志 318–319 行为对应手动换装；此前多次入场无该加入者初始纹章更新。
- **根因定位**。`ClientManager.OnClientConnect` 仅在非全同步的存档选择回调或本地 auto-connect 分支发送初始纹章，全同步加入分支没有发送；原 `OnEnterScene` 也只发场景、位置、朝向和动画。新玩家默认 `Hunter`，PlayerConnect/EnterScene 包本身不携带纹章，所以主机一直用默认纹章选择加入者的攻击资源。新加入者却能在 ServerInfo 中获得已有主机的纹章，解释了单向性；手动换装触发既有设置包后恢复。此根因由源码路径及日志支持，不再把该特定现象优先归为纹章 prefab 名称失配。
- **R3 实现**。实际存档入场时，将当前纹章和入场数据在同一发送锁内写入既有 PlayerSetting/EnterScene 包，覆盖全同步、非全同步、重连及换场景。服务端先应用同包纹章，再处理首个更新/入场；向同场景观察者组合发送该玩家纹章快照与入场通知，并向加入者补发已有玩家纹章。观察端先建立 PlayerConnect 记录，再应用纹章，最后处理场景/动画。混合设置包只将 Crest 部分提前，Team/Skin 保持原阶段且不重复回调。没有新增包字段、枚举值、改动可靠性标志或替换本地攻击处理；没有改 SlashBase 掩盖错误、强制换装或修改游戏资源。
- **验证**。.NET SDK `9.0.321`、沿用锁定依赖，`SSMP/LocalBuildProperties.props` 不存在；解决方案 Release 构建通过，0 错误、25 条既有警告。原 58 项回归及 44 组新组合（11 个现有枚举纹章 × 两种同步模式 × 两种主客身份）通过，共 322 个断言，其中包括每组的 3 次线格式往返。使用实际序列化、包派发、服务端设置/场景方法及客户端纹章应用，检查首次视觉回调前的纹章和已有玩家快照，并核对混合 Skin/Crest 不重复派发。视觉回调为离线替身，不实例化 Unity 对象或证明特效/命中实际播放。日志为 `bin/SSMP-compat/v02-r3-solution-build.log`、`v02-r3-regression.log`；协议和服务端共享代码变化已做全解决方案构建。
- **候选与发出时边界（历史）**。`V0.2-R3-20261213`，程序集 `0.3.1.0`，DLL SHA-256 `88551CA6A422095D3B0C573F53D937BA7B05A775613FD94CB25D879A937C1DD8`，保管目录 `bin/SSMP-compat/candidates/v02-r3-88551CA6A422/`，包名 `SSMP-V0.2-R3.zip`。原 R1/R2 候选及日志保留。发出时真实远端下劈待验，现已收到 R301–R303 全部通过的用户反馈；Pale Nail 降级、退出尾包竞态和 C 结局保持各自状态。

## 收割者换装后下劈反馈核查 · 2026-12-13

- **输入与结论**。用户报告换收割者后下劈无特效、无伤害；核查 `TEST/TESTResult/更换纹章后下劈bug.log`，详见 [下劈分析与 DS01–DS05 重测单](CREST_DOWNSLASH_REVIEW.md)。有 Host `27101` 及本地客户端连接接受证据；16 次旧 `get_CurrentElement()` 异常进入本地动画调用链，其中 7 个堆栈包含 PlayMaker 动画动作，退出时有 7 条 `Crest Attacks` 执行栈泄漏警告。攻击同步异常打断本地 FSM 是最直接线索；不能仅把该现象归为远端特效或第三方故障。
- **证据边界**。该日志含旧 SSMP-001 死亡 Hook 失败及 SSMP-004/005 特征，只有 `0.3.1.0` 版本号，无安装哈希、具体游戏版本/BuildID；不是当前 R2 的运行证据。唯一纹章更新为 `Hunter → Wanderer`，没有 Reaper 更新或逐次攻击 clip，保留用户观察，但不能把每次异常绑定到收割者下劈。初始化中断可能影响后续换装监听，缺少 Reaper 记录不能反证未换装。混合 11 插件环境和日志末尾截断均保留为限制。
- **本轮静态核查**。只读核对目标程序集哈希与现有记录一致，仅存在公开 `GetCurrentElement(bool)`；当前 R2 DLL 的附魔读取成员引用已为该方法，不含旧 Getter，哈希仍为 `1B064B4BBDF4CB6982CCA83FE6479EFC744125279456DEA7A72F105AF02C57D8`。核对 Custom 下劈通过 `crestAttacksFSM.SendEvent` 执行、动画 Hook 的嵌套调用及异常传播；未加载真实收割者序列化 Config/FSM，不声称已核实其状态和伤害动作顺序。
- **分析阶段变更（历史）**。仅新增核查报告并更新本状态，无业务代码修改、新构建、部署或游戏运行。已有 SSMP-002 修复覆盖本日志明确的旧 API 错误；分析时提供 DS01–DS05 重测单，未将旧日志当作 R2 的运行证据。
- **用户确认 · 2026-12-13**。用户反馈“R2中已解决该问题”，据此将“更换收割者纹章后下劈无攻击特效、无攻击伤害”记为 **R2 用户确认已解决**，无需为此症状另发修复候选或要求重复验收。反馈未附新日志、实际游戏版本/BuildID、安装哈希和逐项测试记录；不将该确认扩展为 DS01–DS05 全项通过、日志异常全部消失或 SSMP-004/005 全面验收。换回/切场景及双端远端效果未单独确认，SSMP-006 继续独立跟踪。

## V0.2 R2 · SSMP-004/005 候选修复（历史）· 2026-12-13

- **目标依据**。只读检查目标 `Assembly-CSharp.dll`：`HeroController.get_SilentInstance()` 可在查找实例时调用 `OnHeroInstanceSet`，`Awake()` 在 `SetupGameRefs/SetupPools` 之前也会调用该事件。既有 `CustomHooks.HeroControllerOnStart` 的调用顺序为先执行原 Start，再触发事件。目标 `PlayMaker.dll` 的 `get_FsmStates()` 直接读取当前 fsm.States；`Init()` 才会按模板调用 InitTemplate/InitFsm 后初始化 FSM。不能把实例事件视为子 FSM 已准备完成。
- **SSMP-004 实现**。取消 AnimationManager 在 `OnHeroInstanceSet` 中直接安装 Hook，改用 Start 完成及入场事件安排下一帧安装；同一英雄/连接避免重复，断开取消待执行协程并清空安装状态。FSM 状态查找前按需 Init；对缺失 FSM/状态或动作索引超出范围做有名称、数量和可用状态列表的局部降级，其他独立 Hook 继续安装，不吞掉未知异常。Pale Nail 通过状态内唯一 `SpawnObjectFromGlobalPool` 类型定位生成动作，避免固定索引失配；动态注入组件支持重连后重新提交。bench 监听保留实际注册实例并先移除旧订阅，工具静态事件避免重复。分别输出 `Hero hooks installed after Start` 或 `Hero hook setup degraded`，降级不等于完整验收通过。
- **SSMP-004 证据边界**。已验证生命周期及 PlayMaker API 的目标程序集控制流和候选编译。没有启动 Unity 或导出/运行真实存档 FSM，本轮不声称已核实所有实际状态名、索引对应动作或技能正常输入。若状态仍不存在，候选会记录明确降级而不阻断本地处理；须由 R201/R202 的真实安装日志继续核查，不能将局部降级记为所有技能同步通过。
- **SSMP-005 实现**。保持原连接事件和包布局，在 NetClient 增加独立的应用就绪边界。接受连接后，主线程 ConnectEvent 完成附加 ID、类型与处理器提交前，普通更新及附加分片暂存；握手分片、确认和序号/去重照常处理。BasePacket 只在该窗口保留已校验长度的附加原始字节，类型就绪后首次派发时再解析；不提前合并缓存，丢弃的可靠重发不会被延后解析复活。服务器信息在已认证传输中被读到且接受后开放较大分片接收，附加内容仍等待应用就绪。就绪后按收包顺序派发并记录回放数量。
- **SSMP-005 清理与边界**。暂存上限为 256 个有效载荷及 4 MiB；超过限制、连接准备抛错或回放解码失败会保留诊断并终止该次连接，不静默丢弃可靠数据。取消/断开清空队列、已协商的客户端附加类型和处理器；附加回调同样核对连接代次。ClientManager 在准备失败时清理已安装的部分连接资源。未扩展网络协议、修改枚举编号或 MMS 业务。
- **验证**。沿用已锁定的 SDK `9.0.321` 依赖，未改游戏引用或锁文件。本轮插件 Release 编译及 `SSMP.sln` Release 构建通过，0 错误、25 条既有警告；`SSMP/LocalBuildProperties.props` 不存在，未触发部署。58 项离线检查通过：原 38 项加早到普通/附加快照与同包握手、20 KiB 附加分片、按序派发、可靠重发去重、重连类型重建、旧队列/回调清理、两个容量上限及准备失败退出。只使用构建 DLL、假传输及只读类型解析，不构成实际 UDP/Steam/MMS 或 FSM 运行验收。日志在忽略目录 `bin/SSMP-compat/v02-r2-build.log`、`v02-r2-solution-build.log`、`v02-r2-regression.log`。
- **候选**。`V0.2-R2-20261213`，程序集 `0.3.1.0`，DLL SHA-256 `1B064B4BBDF4CB6982CCA83FE6479EFC744125279456DEA7A72F105AF02C57D8`；独立保管目录 `bin/SSMP-compat/candidates/v02-r2-1B064B4BBDF4/`，包名 `SSMP-V0.2-R2.zip`。原 R1 候选保留，不覆盖历史运行证据。
- **R2 发出时的重测计划（历史）**。当时准备 [R201–R205](TEST/V02_R2_TESTING.md) 验证候选，004/005 保持运行待验。随后已收到 R201–R203，R204/R205 与断网项按用户安排免测；当前结论及下一轮 R3 范围以上方最新记录为准。该计划不作为 V0.7 全兼容结论，也不关闭退出尾包竞态或 C 结局。

## V0.2 用户测试核查 · 2026-12-13

- **输入与用户说明**。`TEST/TESTResult/A-B-TEST/` 的 `20261213-A.log` 对应 A；四份 `20261213-B-1234-*` 分别记录 A 作主机/B 作加入者以及交换角色后的双方日志。用户确认“结局未测试；两端游戏模组版本全部一致”。日志各含一次 SSMP 初始化完成，SSMP 版本为 `0.3.1.0`。尚缺两端实际 DLL 哈希和具体游戏版本/BuildID，因此不把版本号相同直接作为候选二进制相同的证据。原始日志为 Git 忽略文件，不提交仓库。
- **已确认链路**。A 中 Host 连接、死亡发包后返回 `Cog_Bench` 并恢复 `/list`、三次相邻场景往返、普通退出停服和同进程再次 Host 均有证据。B 中建房加入、主动退出后重连、超时后离线玩家清理和重连、主机 Shutdown 后再建房加入，以及双方交换主机后连接和退出重连均有证据。首轮为 FRP 域名的 UDP Direct，交换角色后加入端为局域网地址；实际端口 `27101`，不沿用测试示例端口 `26960`。逐用例行号和证据范围见核查报告。
- **不能扩大认定的范围**。未提供正常移动/攻击的逐项观察、B02 连续三轮记录和等待时长。超时后的恢复有记录，但日志不能单独确定 B03 是计划断网还是意外掉线。B06 连接中取消及 B07 未知纹章未证实覆盖；C 未执行，五份日志中零次 `Failed to create packet` 不代表结局故障已验收。Steam/MMS 与完整远端动作、攻击仍未通过本轮验收。
- **SSMP 自身问题**。11 次调用栈指向 `CreateHeroHooks → CreateSkillHooks → GetState("Extend")`；虽由 HornetCloakColor 输出，实际抛错在 SSMP，后续工具、Bind、bench Hook 本次调用会中断，按部分初始化处理。五份日志各有首次连接的附加包信息未定义错误；重连/再次 Host 附近共 12 行附加处理器未就绪警告，之后有重新提交记录，需处理连接就绪窗口，不能认定永久未恢复。交换主机后的 BServer 日志还有两次 `null NailSlash`，对应远端斩击效果直接返回。分别登记 SSMP-004/005/006。
- **退出竞态**。BServer 正常离开后尾包又创建未注册客户端并超时，停服附近本机尾包还触发取消握手。后续实际连接恢复成功，但原退出收尾竞态遗留项不关闭。
- **第三方与环境**。SSMPEssentials `0.1.2` 在所有日志中对 `DoSpecialDamage` 的 `isFrostDamage` 参数补丁失败；A 端还加载 RebirthAnywhere `1.0.7`，其 `Die` 补丁找不到 `frostDeath`，B 端未加载。两端同名模组版本一致不等于插件清单相同。另有 BepInEx log writer、UI/GameManager 单例缺失等信息，缺少独立 Unity 日志时不全部归因 SSMP。
- **实际变更与验证**。本轮仅新增核查报告、更新状态及测试反馈说明；没有代码修复、新构建或新的代理运行验收。现有候选保持不变。下一候选修复后先用最小配置验证 A/B 相关入口，再将第三方逐个加入；用户可先补充本轮操作观察和版本/哈希记录，无须仅为补报告重做全部测试。

## V0.2 首轮实现与候选 · 2026-12-13

- **存档选择与重连入口**。成功选择存档时先消费回调、注销选择 Hook、复位选择状态并恢复返回按钮，解决同一进程再次 Host/Connect 被 `Save slot selection already active` 阻止的问题。连接中的请求不再重复覆盖连接参数；在连接界面按暂停键返回时取消尚未完成的握手。手动重新加入属于验收目标，不承诺自动重连。
- **连接生命周期**。每次连接绑定独立代次及传输实例；取消后的旧握手成功、失败、服务器应答、超时和已排队的连接通知不能影响新连接。安装/拆除连接资源串行化；收包与接收状态重置串行化；退出先取消接收订阅。包处理注册表支持并发访问，主线程执行前复核注册实例，避免退出/重连后旧回调修改已清理的角色状态。
- **服务端断开清理**。原 `ProcessPlayerDisconnect` 在调用 `HandlePlayerLeaveScene` 前删除玩家，导致后者无法读取场景。现改为离场清理和场景主持权转移完成后删除，保留面向全房间的一次断开广播，避免同场景重复通知。未改 MMS 业务代码或网络格式。
- **SSMP-003 候选修复**。以最后一次实际上报的玩法场景作为离场依据，不再依赖可能已卸载的 `oldScene.name`；离场后清空该记录。入场只接受已连接且有效的玩法场景，入队边界另拒绝空入场/离场名，避免已知空字符串数据毒化当前发送包。补充场景有效性和最后上报场景日志，继续定位原始空值回调。只读核对目标游戏 `GameManager.IsNonGameplayScene()` 与 `IsCinematicScene()` 的 IL，补齐 `Quit_To_Menu`、`End_Credits_Scroll`、`Opening_Sequence_Act3`、`Cinematic_Submarine_travel`、`Demo Start`。结局转换不新增断开或停服；普通 UI 退菜单仍断开客户端并停服。完整结局、菜单停留和原房间恢复尚待 C 批次证据，不能标记 SSMP-003 运行修复通过。
- **新增纹章的阶段性降级**。仅在 SSMP 的加入、换装及斩击网络读取处，把未识别 ID 映射为现有 `Hunter = 0`，每个未知 ID 记录一次警告。原公开映射保持严格，现有枚举编号及包布局不变，本地装备与游戏处理不变。新纹章实际 ID、远端造型及特殊攻击仍待 B07/V0.6；本轮离线测试使用合成未知 ID，不作为真实 DLC 纹章验收。
- **构建**。.NET SDK `9.0.321` 锁定强制还原通过；插件 Release 编译通过；`SSMP.sln` Release 完整重建通过，0 错误、25 条既有警告。`SSMP/LocalBuildProperties.props` 不存在，未触发 `CopyMod` 部署。服务端/MMS 缺少依赖时的沙箱联网失败已通过获准联网还原解决；NuGet 漏洞查询的沙箱警告经获准重新还原后消除。日志为 Git 忽略目录内的 `bin/SSMP-compat/v02-restore.log`、`v02-build.log`、`v02-solution-build.log`。
- **离线回归**。[Tests/Compatibility](Tests/Compatibility/README.md) 的 38 项检查通过，针对实际构建 DLL 检查空场景入队、正常离场/聊天序列化、纹章映射/降级、旧包回调失效、服务端离场清理及主持权转移、握手取消/替换、旧握手成功/失败、旧服务器应答及旧连接通知。使用可控假传输与反射访问 SSMP 内部方法；游戏程序集只读加载用于类型解析，未调用游戏方法或启动游戏，不验证实际 UDP/DTLS、Steam、MMS 或双端玩法。结果见 `bin/SSMP-compat/v02-regression.log`。
- **候选**。兼容里程碑 `V0.2-candidate-20261213`，程序集版本仍为 `0.3.1.0`，SHA-256 为 `42651C64BEE74B415598AC511D8F31656C4ABEF40621992962D6607CB8712C1F`。独立保管目录为 `bin/SSMP-compat/candidates/v02-42651C64BEE7/`，安装包为其中 `SSMP-V0.2-candidate.zip`，只包含 SSMP、符号、必要加密依赖、候选清单和说明，不包含游戏 DLL、存档或本机配置。
- **首轮候选发出时的计划（历史）**。先执行 [TESTING.md](TEST/TESTING.md) A01–A05，再执行 B01–B05、B06 和有条件的 B07，有结局存档时单独执行 C。当时仅有静态、编译和离线逻辑检查；之后收到的 A/B 运行证据及当前缺口见上方用户测试核查，不将历史“待反馈”沿用为当前结论。

## 目标版本和证据

| 项目 | 当前记录 |
| --- | --- |
| 目标游戏 | Windows Steam 正式分支 `public`，Sea of Sorrow `1.1.33339`，BuildID `27278562`。[发行记录](https://steamdb.info/patchnotes/27278562/) |
| 游戏程序集 | 本机安装目录为 `E:\SteamLibrary\steamapps\common\Hollow Knight Silksong`。`Hollow Knight Silksong_Data\Managed\Assembly-CSharp.dll` 中的 `Constants.GAME_VERSION` 为 `1.1.33339`，SHA-256 为 `A6C208D7ED092493D569D13FAA772E68FB2D7BAE11E5723E8A354F9AC5DEF937`。 |
| 旧版基线 | `a6602af` 的依赖锁和本机 NuGet 缓存均记录 `Silksong.GameLibs` `1.2.0-silksong1.0.30000`，可用于 API 对照。 |
| 模组环境 | 已安装的 `SSMP.dll` 版本为 `0.3.1.0`。历史日志记录 BepInEx `5.4.23.4`。仓库插件项目面向 `netstandard2.1`，独立服务端和 MMS 面向 `net9.0`，CI 使用 .NET SDK 9。 |
| 构建状态 | SDK `9.0.321`，沿用锁定依赖，V0.3–V0.5 R1 解决方案 Release 构建通过，0 错误、25 条既有警告。GameLibs `1.2.0-silksong1.1.33339`，`LangVersion=preview` 均不变。当前 V0.6 R2 DLL 版本 `0.3.2.1`，SHA-256 `98253420AC3358CAAA0435593F6A6B94BEF4B5ED27B446D9047782EFB996531B`；V0.6 构建/候选见上节，历史候选及证据保留。 |

历史 `BepInEx\LogOutput.log` 记录了死亡 Hook、SSMPEssentials 和 RebirthAnywhere 的补丁异常，时间早于本次安装更新。对 SSMP 指向游戏程序集的 3,276 项直接成员引用做静态解析，发现一处缺失的 Getter。按名称查找的 Hook、IL 匹配、动画及场景资源仍需分别验证。现有证据支持模组 API 失配，游戏本体故障尚无独立复现。

## 已确认问题和处理顺序

| 优先级 | 问题 | 处理方案 |
| --- | --- | --- |
| P0，V0.1 已修复 | **SSMP-001 死亡 Hook**。`Die(bool, bool)` 变为 `Die(bool, HeroController.DeathTypes)`，旧 Hook 在插件构造时抛错，导致后续 Hook 初始化中断。 | 已按完整参数类型定位新方法并匹配 Hook 委托。`nonLethal` 和原枚举原样交给游戏的死亡协程，现有事件仅把 `Frost` 映射为冰冻。V0.1–V0.5 中 Salt 按普通死亡发送；V0.6 保留 0/1 并新增 Salt=2，准确类型经内部回调作用域传给发送器，新视觉待 C604，历史单端检查不作为其验收。[Hook](SSMP/Hooks/EventHooks.cs) · [发送](SSMP/Animation/AnimationManager.cs) · [远端表现](SSMP/Animation/Effects/Death.cs) |
| P1，V0.1 发送 API 已修复 | **SSMP-002 攻击附魔**。`get_CurrentElement()` 已移除，已安装的旧 DLL 仍直接引用它。普通斩击和 `NeedleStrike` 复用该路径。 | 已改用 `GetCurrentElement(bool includeNailArt)`，普通斩击传 `false`，蓄力斩传 `true`，对应目标游戏 `NailAttackBase.OnSlashStarting` 和 `HeroExtraNailSlash.OnEnable` 的读取方式。正常按键普攻与蓄力斩已通过。野兽纹章、长针和原有附魔位标记继续按原路径处理；V0.6 已实现 Salt/FireSalt/PoisonSalt 编码与发送者附魔渲染，离线回归通过，真实效果待 C602。[普通斩击](SSMP/Animation/Effects/SlashBase.cs) · [蓄力斩](SSMP/Animation/Effects/NeedleStrike.cs) |
| V0.6 已适配实际 ID，运行待验 | **新增纹章**。严格 `FromInternal` 对未识别 ID 抛异常，原加入、换装及斩击路径会触发。 | 网络读取统一经过 `ForNetworking`，未知 ID 暂发 `Hunter = 0` 并记录警告；本地装备不变。V0.6 已核对并支持 Seafarer/Seafarer_v2，13 纹章回归通过，加入/换装与远端真实资源待 C601；未来未知 ID 仍保留降级。[纹章映射](SSMP/Internals/CrestType.cs) · [客户端](SSMP/Game/Client/ClientManager.cs) |
| R2 中断已修复；Pale Nail 为计划外已知限制 | **SSMP-004 运行时技能 Hook**。R2 日志不再出现 Extend 异常，Tools/Bind/bench 均为 True；Pale Nail 不满足现有定位，skills=False。 | 用户明确暂不修复 Pale Nail，移出开发/验收计划，不自动纳入后续版本；保留降级与诊断，不记为完整技能同步通过。[动画 Hook](SSMP/Animation/AnimationManager.cs) |
| R2 本轮连接路径未再复现，用户认可免测项 | **SSMP-005 附加包就绪窗口**。R201–R203 的 11 次 ready 中未出现旧类型/处理器缺失；R204 用户约定正常、不进行测试。 | 保留本轮日志证据与免测范围，不再安排 R204；不扩展成所有扩展模组的完整兼容结论。[网络客户端](SSMP/Networking/Client/NetClient.cs) |
| R3 修复且用户验收通过 | **SSMP-006 初次加入的远端下劈**。原全同步加入未发送初始纹章，主机保持默认 Hunter；手动换装后恢复。 | 入场附带既有纹章快照并先于视觉处理；44 组组合回归通过，用户确认 R301–R303 全部通过，两端日志未再出现对应动画库缺失/`null NailSlash`。本次问题关闭，不扩展为全战斗验收。[R3 报告](TEST/V02_R3_REVIEW.md) · [入场发送](SSMP/Game/Client/ClientManager.cs) · [接收顺序](SSMP/Networking/Packet/PacketManager.cs) |
| R1 修复且本轮用户验收通过 | **SSMP-007 地图坐标跳过同包战斗**。无图标时地图分支提前返回，漏转发后续攻击/死亡动画。 | 组合离线回归通过；本轮用户确认已测战斗/地图功能正常，范围内验收关闭，不扩展为全量组合实测。[R1 核查](TEST/V035_R1_TEST_REVIEW.md) |
| R1 修复且本轮用户验收通过 | **SSMP-008 地图发送与图标恢复边界**。首次原点、无地图场景、过渡中计算及静止同伴的图标重建缺口。 | 用户确认地图与场景切换功能正常；本次功能验收关闭，具体原点等边界无逐项触发记录。[地图](SSMP/Game/Client/MapManager.cs) |
| 低优先级，表现遗留 | **SSMP-009 死亡收尾辅助粒子**。两端各一次 `No particles`，Core/Pt Spider Fall 查找失败，跳过该组粒子。 | 死亡复活/连接主流程正常；后续核查真实 prefab 资源，不要求重跑本轮。[R1 核查](TEST/V035_R1_TEST_REVIEW.md) |
| 低优先级，现有 UI 清理项 | **SSMP-010 UI 生命周期诊断**。每端 42 条非根对象持久化、1 条重复 EventSystem 提示，既有 UI 代码包含对应调用模式。 | R3 已有，用户交互正常；后续清理子对象持久化和 EventSystem 管理，不按本轮新阻塞处理。[R1 核查](TEST/V035_R1_TEST_REVIEW.md) |

`DeathTypes` 是私有嵌套枚举，成员为 Normal=0、Frost=1、Salt=2。V0.6 用具名 original 委托与可嵌套的内部作用域保持准确死亡类型，两个发送入口共用编码；远端附魔已实现，实际视觉/伤害仍待 C601/C602/C604。

## V0.1–V1.0 开发计划

下表使用兼容项目的里程碑版本号，独立于 SSMP 的上游发行版本。按阶段分别记录通过项与遗留问题；按用户安排 V0.3–V0.5 共同开发、用一份清单合并验收。V0.2 起，两端使用同一目标游戏版本和同一候选构建。V0.1 至 V0.6 先用 BepInEx、SSMP 和必要依赖验证核心功能，V0.7 再逐个加入第三方模组。

| 开发版本 | 阶段 | 开发任务 | 验收标准 | 状态 |
| --- | --- | --- | --- | --- |
| **V0.1** | 基础兼容 | 固定新版游戏引用及锁文件。修复 `SSMP-001`、替换 `SSMP-002` 的失效 Getter，核对其余初始化 Hook。 | Release 构建成功。SSMP 完整初始化，无阻塞性异常。主菜单、单人攻击、死亡与复活通过检查。 | 本机隔离环境验收通过，范围及遗留项见下文 |
| **V0.2** | 基础联机 | 恢复建房、加入、主动退出和异常断开后的重连。定位客户端、服务端或匹配路径中实际发生的连接问题。 | 两名玩家在同一版本下成功建房、加入、断开并重新连接，重连后可继续游戏。 | 基础连接有运行证据，R301–R303 用户确认全部通过；断网/R204/R205 按约免测。技能降级、退出尾包竞态及 C 结局保留，整体验收尚未关闭 |
| **V0.3** | 角色同步 | 恢复同场景远程角色生成、位置、朝向和基础动作同步。 | 两端能看到彼此，移动、跳跃、转向和冲刺表现正常。 | R1 用户缩减测试量后确认功能正常，本轮范围验收通过 |
| **V0.4** | 战斗同步 | 验证普攻、蓄力斩、受伤、死亡和复活的传输与播放，覆盖长针和野兽纹章。 | 基础战斗与死亡流程在两端正常。普通和冰冻死亡表现正确，盐化死亡在本地保留原表现，在远端符合已记录的临时降级行为。 | R1 已测功能用户验收通过；冰冻/盐化死亡按用户认可免测通过。Pale Nail 与死亡辅助粒子独立保留 |
| **V0.5** | 地图同步 | 验证同场景与跨场景的玩家状态、返回同场景后的角色生成、地图图标和位置更新。 | 多次换场景后，角色显示、地图图标及位置正确。 | R1 用户确认地图/换场景正常，本轮范围验收通过；Arborium 区域提示诊断独立保留 |
| **V0.6** | 扩展内容适配 | 核对并适配 Sea of Sorrow 的新场景、纹章、装备、技能、动画和盐元素机制，补齐 V0.4 暂时降级的扩展死亡表现；按用户决定排除 Pale Nail 修复及专项测试。 | 两端可在新场景游戏。装备新纹章时可加入房间和联机换装，新装备、技能、动画、元素与特殊死亡按适配范围正确同步；Pale Nail 保留计划外已知限制。 | R1 已测范围用户验收通过；钓鱼能力不可得认可免测、未实测；R2 航行/返航测试中，SSMP-011 待反馈 |
| **V0.7** | 第三方插件兼容 | 单独验证 SSMPEssentials、HornetCloakColor 等扩展，按模组记录故障归属和支持版本。 | 支持列表内的模组通过独立测试，所依赖的 SSMP 功能及模组自己的补丁均正常工作。 | 待开始 |
| **V0.8** | 稳定性优化 | 长时间联机并反复切换场景，测试网络中断、异常退出和恢复，排查异常、性能与网络问题。 | 长时间联机无严重异常。记录测试时长、场景、重连结果及帧率、内存和网络表现。 | 待开始 |
| **V0.9** | 发布测试 | 用候选包完整回归安装、启动、联机、同步、扩展及支持的第三方模组。 | 完整回归通过，无已知 P0、P1 问题。 | 待开始 |
| **V1.0** | 正式发布 | 准备发布包与安装、使用、兼容性说明，复核发布内容和目标游戏版本。 | 目标游戏版本的兼容功能通过验收，安装和使用文档可按步骤操作。 | 待开始 |

P0 指阻止初始化或正常游戏的阻塞问题。P1 指影响核心联机功能的问题。V0.4 验收基础战斗和死亡同步，V0.6 验收扩展新增机制。新纹章若在更早阶段阻断建房、加入或角色同步，应在该阶段先处理阻塞，并记录临时行为。

## V0.2 执行清单与独立遗留

- [x] 静态核查连接、取消、重连、普通退出、结局场景及服务端离场路径，完成首轮候选修复。
- [x] 锁定还原、插件 Release 编译、解决方案 Release 构建及离线回归通过，保管候选并更新手动测试单。
- [x] 收到并核查 A 用户日志，记录 Host、死亡复活通信、场景往返及同进程再次建房链路证据；可见操作和最小配置结论不扩大认定。
- [x] 收到并核查双端 B 用户日志，记录建房/加入、退出/超时后的恢复、停服再建房及角色互换链路；B06/B07 尚未证实覆盖。
- [x] 完成 SSMP-004/005 的 R2 候选修复、适用构建和离线检查，提供 R201–R205 重测单。
- [x] 收到并核查 R201–R203；记录原 Extend/附加包错误未复现与 Pale Nail 降级。按用户要求取消断网测试，R204/R205 约定正常、免测，不再安排。
- [x] 定位并完成 SSMP-006 初始纹章的 R3 候选修复、全解决方案构建及离线组合回归。
- [x] 收到 R301–R303 全部通过的用户确认并核查双端日志，关闭 SSMP-006；退出收尾竞态和技能降级独立保留。
- [x] 按用户新布局更新 `TEST/` 文档及 `TEST/TESTResult/` 日志引用，检查本地链接和原始日志忽略规则。
- [ ] 有结局存档时执行独立 C 批次，验证原房间保持及再次入场；用户确认本轮未执行，不同结局分别记录。
- [ ] 根据后续运行反馈继续处理 V0.2 独立遗留；按用户安排 V0.3–V0.5 已并行推进，不要求重做已通过的 R3 或免测项。

## V0.1 已完成清单（历史）

- [x] 固定目标游戏版本和 BuildID，记录程序集哈希，对照旧版 API 确认不兼容位置。
- [x] 准备与 CI 一致的 .NET SDK 9，核实并下载 [Forgejo 包源](https://git.silksong-modding.org/api/packages/silksong-modding/nuget/index.json) 上的 `Silksong.GameLibs` `1.2.0-silksong1.1.33339`。
- [x] 固定游戏引用包的确切版本，配置 `SSMP/nuget.config` 的 Forgejo 源和映射，更新 `SSMP/packages.lock.json` 并验证锁定还原。
- [x] 修复死亡 Hook 和附魔 Getter 调用，核对构造阶段其余 Hook，配置 SDK 9 所需的预览语言模式并完成 Release 构建。
- [x] 以最小模组配置启动并检查日志，验证完整初始化。经 `START MULTIPLAYER` 填写用户名，使用 `Direct IP` 开启 `HOST`，选择存档并确认本地客户端连接成功，完成普攻、蓄力斩、普通死亡、冰冻死亡、盐化死亡及复活检查。候选构建、触发方式、连接状态和验收范围记录如下，后续进入 V0.2。

### SSMP 测试入口纠正 · 2026-12-13

- **问题**。此前直接选择主菜单“开始游戏”载入存档，遗漏了 SSMP 的 Host 和连接流程。插件加载及初始化完成后，联机功能仍需建立连接；例如 `AnimationManager.OnDeath` 在客户端未连接时直接返回，测试中的死亡 Hook 回调只能证明该回调被触发。
- **规定流程**。从主菜单选择 `START MULTIPLAYER`，填写 `Username`，切换到 `Direct IP`，点击 `HOST`，随后选择存档。当前 `UiManager.OnStartHostRequested` 会先打开存档选择，并在确认存档后发起启动服务器及连接请求；进入场景后核对服务器启动及本地客户端连接成功的界面或日志证据。单端测试期间维持该连接，再按正常游戏输入执行普攻、蓄力斩、死亡和复活检查，记录每项结果。双端测试继续核对另一端的接收与表现。
- **已有证据范围**。此前目标为游戏 `1.1.33339`、Steam BuildID `27278562`，使用上表候选构建。隔离副本已记录主菜单、复制存档加载、`SSMP initialization complete` 及 Hook 安装；临时测试插件还通过反射触发了普攻、普通死亡、冰冻死亡及后续复活回调。这些结果保留为初始化和本地调用证据，SSMP 连接、动画发包和联机状态下的正常入口均待按规定流程补测。
- **测试环境与遗留项**。隔离副本的游戏程序集做过测试专用的存档路径重定向，并关闭游戏在线存档子系统；原始游戏程序集作为只读依据。临时测试插件位于 Git 忽略目录。蓄力斩此前仅验证了元素读取，发送 `NAIL ART` 后 FSM 仍处于 `Inactive`；盐化死亡验收待执行。日志另有 BepInEx 的 `Unable to start Unity log writer`，应结合 Unity 日志继续检查。V0.1 功能验收保持待完成。

### Multiplayer Host 验证进度 · 2026-12-13

- **环境与入口**。游戏 `1.1.33339`、BuildID `27278562`，候选 DLL 版本 `0.3.1.0`、SHA-256 `FEA9F4F552826A75E16E8239C4AD806749EF54D8ADDB22BAC6490AA639EBF5A5`。沿用上述隔离副本及临时验收插件，经 `START MULTIPLAYER → Username V01Host → Direct IP → HOST → 选择复制存档` 进入 `Bellway_City`。端口框中的 `26960` 最初为占位提示，实际填写端口后 Host 流程通过。
- **连接与初始化**。日志确认内置服务器启动于端口 `26960`，本地客户端 UDP 握手成功、收到服务器信息，服务器收到角色入场。进入存档后检查的 19 个 EventHooks Hook 字段均已安装，包括延后安装的两个语言 Hook；记录到 `SSMP initialization complete`。相关场景及复活 IL Hook 的回调已触发。
- **死亡与复活**。临时插件反射调用游戏 `Die(false, DeathTypes)`，分别传入 `Normal`、`Frost`、`Salt`。死亡事件的冰冻标志依次为 `False`、`True`、`False`。每次复活后日志均确认 `dead=False`、`health=10`、`CONNECTED True`，服务器收到角色离场及重新入场。此项覆盖连接状态下的死亡协程及 Hook；实际场景伤害触发入口仍待验证，双端远端表现按 V0.4 验收。
- **首轮证据**。首轮完整日志保存在 Git 忽略目录 `bin/SSMP-compat/game-test/v01-host-first.log`。该轮临时插件的蓄力输入出现 InControl 时间戳错误，修正后重新构建；正常攻击另由用户手动补测，见下项。
- **正常攻击补测**。用户已手动起身并完成普攻、蓄力斩。后续日志记录 `Slash`、`SlashAlt` 和两次 `Slash_Charged`，并在检查时确认 `CONNECTED True`。普通、冰冻死亡再次记录到 `Client has died, sending PlayerDeath data`，同时 `Death.GetEffectInfo()` 分别返回 `00`、`01`。该轮日志保存在 `bin/SSMP-compat/game-test/v01-host-normal-input.log`。增量锁定还原及 Release 构建再次通过，0 错误；候选 DLL 哈希与运行副本一致。
- **退出记录**。正常输入补测结束后，该轮日志记录主动断开及停止内置服务器，并在退出时出现一次 `Client is not connected to a server, but received data, ignoring` 及角色场景映射已清空的警告。退出收尾竞态留待 V0.2 核查。
- **伤害入口补测**。临时插件反射调用目标版本的 `DoSpecialDamage`，对 `Normal`、`Frost`、`Salt` 分别施加伤害，游戏自身继续调用死亡协程。三种情况均记录到死亡 Hook、`sending PlayerDeath data` 及复活入场，冰冻事件标志依次为 `False`、`True`、`False`；每种复活后均确认 `dead=False`、`health=10`、`CONNECTED True`。追加盐化死亡检查时，`Death.GetEffectInfo()` 返回 `00`，与死亡事件的普通死亡降级一致，随后再次复活并保持连接。日志保存在 `bin/SSMP-compat/game-test/v01-damage-paths.log`，Unity 日志为同目录 `v01-damage-paths-unity.log`。触发方式为脚本调用游戏伤害 API，场景内敌人及环境伤害的完整回归按 V0.4、V0.6 继续覆盖。
- **最小配置回归**。已将临时 `Probe.dll` 移出 BepInEx 插件扫描目录。日志确认 `1 plugin to load`，仅加载 SSMP 及其 BouncyCastle 依赖；完整初始化、UDP 握手、本地连接和 `Bellway_City` 入场通过。用户随后手动完成移动、普攻和蓄力斩，并确认“通过”。BepInEx 仍报告 `Unable to start Unity log writer`，并行检查本轮 Unity 日志后未发现 Hook 或 SSMP 补丁失败。证据保存在 `bin/SSMP-compat/game-test/v01-minimal.log` 和 `v01-minimal-unity.log`。

### V0.1 验收结论与后续范围 · 2026-12-13

- **通过范围**。目标游戏、BuildID 和候选 DLL 哈希见上表。本机隔离副本的锁定还原、Release 构建、完整初始化、正常 Multiplayer Host 入口、连接保持、正常按键攻击、三种伤害类型的死亡与复活，以及最小配置玩法回归通过。
- **证据边界**。死亡及特殊伤害通过临时插件反射调用游戏 API 触发，攻击包含用户正常按键测试。隔离副本仅对游戏程序集中的存档路径和在线存档子系统作测试专用调整，原始游戏程序集哈希复核一致。双人、远端动作和真实场景内各种敌人及环境伤害的完整覆盖留待对应阶段。
- **遗留项**。V0.2 核查双端连接、重连、退出收尾竞态及 SSMP-003。V0.4 验收战斗和死亡的远端表现，V0.6 补齐盐化死亡、盐元素组合及新增纹章。BepInEx Unity 日志写入器错误继续记录并使用独立 Unity 日志补充诊断。首次完整编译的 25 条警告保留在构建日志，后续增量构建为 0 警告、0 错误。

### SDK 与编译引用验证 · 2026-12-12

- **SDK**。Windows x64 .NET SDK `9.0.321` 的归档通过 Microsoft 发布元数据中的 SHA-512 校验。仓库根目录执行 `.\bin\SSMP-compat\dotnet\dotnet.exe --list-sdks` 已确认版本。该 SDK 位于 Git 忽略的构建目录，可在后续命令中直接使用此可执行文件。[Microsoft 发布元数据](https://dotnetcli.blob.core.windows.net/dotnet/release-metadata/9.0/releases.json)
- **包源**。Forgejo 的包索引包含目标版本，当天查询 NuGet.org 的包索引只到 `1.2.0-silksong1.0.30000`。目标包保存在 `bin/SSMP-compat/feed/`，其 SHA-256 为 `C4A6EC270E1570A8032DEBEBBA54CDC187C7FA8407EDF282388C59462C9E4A5C`。[Forgejo 包索引](https://git.silksong-modding.org/api/packages/silksong-modding/nuget/package/silksong.gamelibs/index.json) · [NuGet.org 包索引](https://api.nuget.org/v3-flatcontainer/silksong.gamelibs/index.json)
- **静态核对**。Steam BuildID 为 `27278562`。Forgejo 包和已安装游戏的 `Assembly-CSharp.dll` 均记录 `GAME_VERSION = 1.1.33339`，`HeroController.Die(bool, DeathTypes)` 和 `HeroNailImbuement.GetCurrentElement(bool)` 的签名一致。编译引用已公开化 `DeathTypes`，枚举值为 `Normal = 0`、`Frost = 1`、`Salt = 2`。
- **编译验证**。`bin/SSMP-compat/reference-check/` 下的独立 `netstandard2.1` 项目从本地包源还原目标 GameLibs 和仓库所用的 `UnityEngine.Modules` `6000.0.50`，编译 `HeroController.DeathTypes.Frost` 与 `GetCurrentElement(false)` 的调用通过，Release 构建为 0 警告、0 错误。

### 项目依赖验证 · 2026-12-12

- **还原**。从空的独立 NuGet 缓存还原 `SSMP/SSMP.csproj`，确认 `Silksong.GameLibs` `1.2.0-silksong1.1.33339` 来自配置了该包精确映射的 Forgejo 源，内容哈希与锁文件及已验证的下载包一致。其余 39 个锁定条目与 `a6602af` 一致。随后执行 `dotnet restore .\SSMP\SSMP.csproj --locked-mode --force -p:CI=true` 通过。[Forgejo 包源](https://git.silksong-modding.org/api/packages/silksong-modding/nuget/index.json)
- **插件编译**。检查到 `SSMP/LocalBuildProperties.props` 不存在。用 .NET SDK `9.0.321` 执行 Release 构建，现有 `LangVersion=latest` 在 `ModSettings.cs` 和 `ServerSettings.cs` 的 `field` 属性访问器报 `CS8652`。单次命令加 `-p:LangVersion=preview` 后，编译推进到 `SlashBase.cs` 的旧 `CurrentElement`，报 `CS1061`，另有一条未使用字段警告 `CS0414`。本次候选 DLL 未生成，构建日志位于 `bin/SSMP-compat/step2-restore/`。[C# `field` 说明](https://learn.microsoft.com/en-us/dotnet/csharp/whats-new/csharp-14#the-field-keyword)
- **运行验证**。启动和单人测试待适配完成并生成候选 DLL 后执行。双人测试从 V0.2 开始，使用相同候选构建和游戏版本。

完成 API 和构建适配后，从仓库根目录运行以下命令。有系统 SDK 时可用 `dotnet`，本机也可用上述 SDK 路径替换。成功构建后，产物位于 `bin/Release/netstandard2.1/`。

```powershell
dotnet restore .\SSMP\SSMP.csproj --locked-mode
dotnet build .\SSMP\SSMP.csproj -c Release --no-restore
```

## V0.7 第三方模组核查记录

| 第三方模组 | 当前证据 |
| --- | --- |
| SSMPEssentials 0.1.2 | 历史日志确认 `DoSpecialDamage` 补丁找不到 `isFrostDamage`。静态检查还发现自由视角引用旧的 `float` 相机边界，`xLimit` 和 `yLimit` 已变为 `MinMaxFloat`。 |
| RebirthAnywhere 1.0.7 | 历史日志确认 `Die` 补丁找不到 `frostDeath`。静态检查还发现对旧 `DoSpecialDamage` 和 `CollectableUIMsg.Spawn` 签名的直接调用。 |
| HornetCloakColor 1.16.1、Teleport Mod 1.2.2 | 直接游戏引用可解析，运行兼容性待测。历史日志有传送入口缺失和卡地形记录。本机对应的传送模组是 Teleport Mod。 |

## SSMP-003 · 结局返主菜单后的发包故障（2026-12-13）

- **用户运行反馈**。故障发生在剧情结束后返回主界面的过程中。用户报告游戏 `1.0.3` 下同一流程可以正常返回主菜单，内置服务器继续存在，再次进入存档可以回到原房间。该旧版版本号沿用用户表述，尚未用对应运行日志、BuildID 和候选 DLL 核实。本次反馈不等同于当前工作区构建的运行验收。
- **已确认的日志故障**。提供的片段包含 471 次 `Failed to create packet`。`ServerPlayerLeaveScene.WriteData` 将 `null` 的 `SceneName` 交给 `Packet.Write(string)`，在 `Encoding.UTF8.GetBytes` 抛出异常；这是客户端向服务端发送的离场包。`CreateAndSendPacket` 捕获异常后直接返回，没有替换当前包，也没有执行发送，导致坏数据持续阻塞同包更新。随后出现服务端客户端超时和客户端退回主菜单，符合该故障链。片段未包含首次异常前的场景记录及完整启动信息。
- **修正空值来源的推测**。`OnSceneChange` 未排除空旧场景名，`SetLeftScene` 入队前也未校验参数。`_lastScene` 和 `oldScene.name` 同为 `null` 时条件可以通过，但既然触发点在通关后，不能优先认定 `_lastScene` 从未初始化。需核对结局卸载期间的场景有效性、入场回调及 `_lastScene` 的实际变化；当前尚未证明空值首次出现在哪个回调，也未证明它来自某个第三方模组。
- **目标程序集静态核查**。只读检查本机目标游戏 `Assembly-CSharp.dll`：`GameManager.ReturnToMainMenu` 的协程加载 `Scenes/Quit_To_Menu` 并随后激活该场景；游戏的 `IsNonGameplayScene` 包含 `Quit_To_Menu`，而 SSMP 的场景列表未包含该名称。此差异需要适配核查，但不能单独解释字符串为何变为 `null`，也不能据此确认实际结局路径的完整场景顺序。本机旧版 GameLibs 仅提供已去除方法实现的引用程序集，无法用它比较新旧版本的运行控制流。
- **服务器生命周期约束**。`UiManager.OnReturnToMainMenu` 当前同时触发客户端断开和停止内置服务器，`ModServerManager` 将停服事件绑定到 `Stop`。因此不能把结局返菜单统一改接到该回调来消除报错。修复应保留用户描述的旧版结局行为：正常返主菜单、内置服务器和房间继续存在、再次进入存档后恢复房间内玩法；主动停服及应用退出仍按各自入口处理。当前没有证据证明结局本身应主动断开客户端，保留连接与重连的具体实现需根据实际流程决定。
- **阶段与验证**。归入 V0.2 基础联机的 P1 回归项，并覆盖 V0.5 的离场及再入场状态清理。最初分析时仅检查日志、源码和目标程序集，未修改业务代码或运行游戏；后续候选实现与构建见上方“V0.2 首轮实现与候选”。下一次按 TESTING.md 的 C 批次记录完整结局流程：离开最后一个有效玩法场景、结局/字幕/过渡场景、主菜单停留至少 15 秒、重新进入存档；核对无空离场包、无刷错和超时、服务器保持运行、远端玩家得到正确离场及再入场更新。不同结局分别验证，普通菜单退出与主动停服单独回归。
