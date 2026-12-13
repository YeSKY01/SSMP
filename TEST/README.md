# 测试资料索引

当前状态：2026-12-13，**V0.6 R1 本轮已测范围用户验收通过，钓鱼因暂未获得能力认可免测、未实测**，见 [R1 双端日志核查](V06_R1_TEST_REVIEW.md)。不重复 R1 或补测钓鱼；用户已开始 [R2 C610–C613](V06_R2_TESTING.md) 航行/返航，SSMP-011 运行结果仍待反馈，安装以 R2 为准。Linecaster 交互本地降级、Pale Nail 计划外、退出尾包和其他诊断保留。V0.3–V0.5 及 V0.2 R3 已有验收/免测不变。完整状态见 [STATE.md](../STATE.md)。

| 文件 | 用途 |
| --- | --- |
| [V06_R1_TEST_REVIEW.md](V06_R1_TEST_REVIEW.md) | R1 用户验收、钓鱼免测标记、两端日志及证据边界 |
| [V06_R2_TESTING.md](V06_R2_TESTING.md) | 当前 R2 安装哈希、航行/返航及相邻回归 C610–C613 |
| [V06_R2_BOAT_REVIEW.md](V06_R2_BOAT_REVIEW.md) | V0.5 日志核查、SSMP-011 原因/限定修复、构建与证据边界 |
| [V06_TESTING.md](V06_TESTING.md) | 已结束的 R1 用例与钓鱼免测安排；安装说明保留为历史 |
| [V06_REVIEW.md](V06_REVIEW.md) | 新纹章/动画/元素/死亡实现、静态核查与 1,853 项离线断言 |
| [TESTING.md](TESTING.md) | 手动测试流程、正常联机入口、分阶段用例和日志反馈格式 |
| [V035_TESTING.md](V035_TESTING.md) | 已结束的 V0.3–V0.5 R1 合并用例及免测安排 |
| [V035_REVIEW.md](V035_REVIEW.md) | 本批实现、目标 API/IL 核查、构建与 851 项离线断言、证据边界 |
| [V035_R1_TEST_REVIEW.md](V035_R1_TEST_REVIEW.md) | 本轮双端日志、用户验收/免测结论与非阻塞遗留 |
| [V02_TEST_REVIEW.md](V02_TEST_REVIEW.md) | V0.2 首轮 A/B 日志核查与历史问题 |
| [V02_R2_TESTING.md](V02_R2_TESTING.md) | R201–R205 历史测试单及免测安排 |
| [V02_R3_TESTING.md](V02_R3_TESTING.md) | 已完成的 R301–R303 操作与预期 |
| [V02_R3_REVIEW.md](V02_R3_REVIEW.md) | R3 用户验收结果、日志证据及独立遗留项 |
| [本地下劈历史分析](../CREST_DOWNSLASH_REVIEW.md) | 更换收割者后的本地下劈问题，用户确认已于 R2 解决 |
| [离线兼容性检查](../Tests/Compatibility/README.md) | 静态/逻辑回归程序及其证据范围 |

`TEST/` 存放手动测试文档与核查报告，`TEST/TESTResult/` 存放本地原始日志和反馈，后者保持 Git 忽略。现有结果按用户目录保留：

- `TESTResult/A-B-TEST/`：首轮 A/B。
- `TESTResult/V02-R2-TEST/`：R201–R203。
- `TESTResult/V02-R3-TEST/`：V0.2 R3；现有归档名，历史核查时曾名为 `V03-R3-TEST/`。
- `TESTResult/V03-V05-R1-TEST/`：本轮 V0.3–V0.5 R1 双端反馈。
- `TESTResult/V06-R1-TEST/`：V0.6 R1 两端日志；钓鱼未实测、用户认可免测通过。
- `TESTResult/V0.5-进入新场景/`：V0.5+MapWarp 航行/返航错误反馈，不是 V0.6 运行验收。
- `TESTResult/更换纹章后下劈bug.log`：历史本地下劈反馈。

候选产物和开发构建日志继续保管在根目录的 `bin/SSMP-compat/`；历史候选包保持原样。离线检查源码仍在 `Tests/Compatibility/`，与手动测试资料分开。断网、R204/R205 按用户要求免测；Pale Nail 按用户决定移出开发与验收计划，仅保留已知限制，不自动纳入后续版本。退出尾包竞态和未执行的结局 C 继续在 STATE 中跟踪。
