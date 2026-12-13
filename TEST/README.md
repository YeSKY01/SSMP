# 测试资料索引

当前状态：2026-12-13，用户确认 V0.2 R3 的 R301–R303 全部通过，SSMP-006 初次加入远端下劈问题关闭。完整开发状态见 [STATE.md](../STATE.md)。

| 文件 | 用途 |
| --- | --- |
| [TESTING.md](TESTING.md) | 手动测试流程、正常联机入口、分阶段用例和日志反馈格式 |
| [V02_TEST_REVIEW.md](V02_TEST_REVIEW.md) | V0.2 首轮 A/B 日志核查与历史问题 |
| [V02_R2_TESTING.md](V02_R2_TESTING.md) | R201–R205 历史测试单及免测安排 |
| [V02_R3_TESTING.md](V02_R3_TESTING.md) | 已完成的 R301–R303 操作与预期 |
| [V02_R3_REVIEW.md](V02_R3_REVIEW.md) | R3 用户验收结果、日志证据及独立遗留项 |
| [本地下劈历史分析](../CREST_DOWNSLASH_REVIEW.md) | 更换收割者后的本地下劈问题，用户确认已于 R2 解决 |
| [离线兼容性检查](../Tests/Compatibility/README.md) | 静态/逻辑回归程序及其证据范围 |

`TEST/` 存放手动测试文档与核查报告，`TEST/TESTResult/` 存放本地原始日志和反馈，后者保持 Git 忽略。现有结果按用户目录保留：

- `TESTResult/A-B-TEST/`：首轮 A/B。
- `TESTResult/V02-R2-TEST/`：R201–R203。
- `TESTResult/V03-R3-TEST/`：V0.2 R3；沿用现有目录名，内容以文件名、用例和核查报告为准。
- `TESTResult/更换纹章后下劈bug.log`：历史本地下劈反馈。

候选产物和开发构建日志继续保管在根目录的 `bin/SSMP-compat/`；历史候选包保持原样。离线检查源码仍在 `Tests/Compatibility/`，与手动测试资料分开。断网、R204/R205 按用户要求免测；Pale Nail 降级、退出尾包竞态和未执行的结局 C 继续在 STATE 中跟踪。
