# 测试资料索引

当前状态：2026-12-13，V0.3–V0.5 R1 用户缩减测试量后确认已测功能正常，本轮验收通过，冰冻/盐化死亡认可免测通过；[双端日志核查](V035_R1_TEST_REVIEW.md) 已完成，不要求重跑。Pale Nail、死亡辅助粒子及 UI/地图诊断等独立保留。V0.2 R3 已通过，SSMP-006 保持关闭。完整状态见 [STATE.md](../STATE.md)。

| 文件 | 用途 |
| --- | --- |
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
- `TESTResult/更换纹章后下劈bug.log`：历史本地下劈反馈。

候选产物和开发构建日志继续保管在根目录的 `bin/SSMP-compat/`；历史候选包保持原样。离线检查源码仍在 `Tests/Compatibility/`，与手动测试资料分开。断网、R204/R205 按用户要求免测；Pale Nail 按用户决定移出开发与验收计划，仅保留已知限制，不自动纳入后续版本。退出尾包竞态和未执行的结局 C 继续在 STATE 中跟踪。
