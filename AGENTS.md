<!-- pico-cli:plugin-context:pico-unity-agentic-tools:start -->
## Plugin Context

Also read `./PICO-UNITY-AGENTIC-TOOLS.AGENTS.md` for PICO Unity plugin guidance.
<!-- pico-cli:plugin-context:pico-unity-agentic-tools:end -->

## LumaReef / 项目协作入口
本项目开发会话只处理 PICO MR 伙伴项目。无关任务请提示切换会话，不执行。两位开发者中有一位没有编程背景，先用大白话说效果，再给可复现的操作。理解意图并核对命令，纠错写进相应步骤。
开工先读本文件、README.md、docs/README.md、docs/TODO.md 及当前步骤。此仓库带有独立可读的开发文档；原开发机另有综合项目文档库，其内容仅按明确白名单同步。本仓库克隆后不依赖原电脑的 C 盘路径。完成后更新步骤证据、状态和下一条动作。
使用 Unity 6、C# 和 PICO Spatial 模式。编译、模拟器和真机分别记录。保留模板场景，首发只打包 FirstLight。Reef 是已停用的早期窗口实验。
后续迭代遵守 docs/step-2-build.md 与 docs/step-3-test.md。默认用 Tools/Prelude.ps1 检查、Tools/BuildShoal.ps1 分阶段打包并指定模拟器测试。真机使用已确认的目标和同一 APK。先验收后更新文档和 Git，未测项单列。禁止把构建缓存、签名、凭据和本机调试配置放入提交。

新需求和缺陷落到 docs/TODO.md，多人并行按文件分工，交接时更新玩家验收标准、状态和下一步。主线统一执行 Unity、设备和提交操作。示例和 MD 中的技术选型按实际 SDK 与验证结果调整，同步更新文档。

2026-12-15 开发期约定：执行已授权的更新、重启和测试时可以结束本轮测试局，临时进度丢失无需另行确认。仍要核对目标设备并保留正式存档、最佳纪录和其他应用数据。

2026-12-17 用户授权本项目开发所需的已有积分可直接使用，尤其是 Meshy 建模。避免重复提交，核对并反馈实际用量。购买、充值和订阅变更不在范围内。

2026-12-18 用户明确指定 GitHub 账号 `20260320hz`，授权创建公开仓库 `yang-tiao-da-fei-yu` 并上传本项目与这次测试 APK。此授权覆盖本次交付，不代表授权上传其他项目或凭据。
