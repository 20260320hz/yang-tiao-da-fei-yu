# 《养条大肥鱼》项目目录

这是仓库内可以独立阅读的开发文档。两位开发者和所有 Agent 从这里开始；规则见 [AGENTS.md](../AGENTS.md)。不需要访问原开发者的 C 盘，也不用找聊天记录。

## 项目现在是什么

Unity 6 + C# + PICO Unity SDK 的 Full Space 沉浸式单机萌宠游戏。开场唤醒大肥鱼，完成第一餐后可陪伴、成长、融合战利品、自动对战。当前练习包不保存本轮进度。人格学习和自主生活为本局状态；声音使用已随源码提供的离线短句，不是联网自由对话。

工程目录名 `LumaReef`、包名 `com.reefworkshop.lumareef` 沿用旧版，显示游戏名为《养条大肥鱼》。唯一打包场景为 `Assets/Scenes/FirstLight.unity`；旧 `Reef.unity` 不作为当前入口。

## 从第一次接手到可体验

| 顺序 | 你要做到的事 | 文档 |
| --- | --- | --- |
| Step 1 | 安装正确版本，打开工程，恢复 SDK | [环境与项目](step-1-environment.md) |
| Step 2 | 使用现有脚本生成 APK，确认安装包属于本项目 | [图标与打包](step-2-build.md) |
| Step 3 | 跑回归，再区分电脑验证与头显验收 | [测试和体验](step-3-test.md) |
| TODO | 查看已授权方向、缺陷和下一项玩家验收 | [任务清单](TODO.md) |

最后核对：2026-12-18。人格、自主生活、声音和原新手流程已完成编辑器回归；本次图标版 APK `Practice-20261218-123722.apk` 已构建，包内图标检查通过。新版头显验收尚未完成。下一条可执行动作：按 Step 3 在明确的目标设备上验收应用库图标、交互与声音，记录实际完成的阶段。

[公开源码](https://github.com/20260320hz/yang-tiao-da-fei-yu)与[测试版下载](https://github.com/20260320hz/yang-tiao-da-fei-yu/releases/tag/preview-20261218-icon)已上线。下载 APK 后可按同页附带的 SHA-256 核对完整性。

## 设计与代码地图

| 主题 | 资料 | 主要源码 |
| --- | --- | --- |
| 当前陪伴核心 | [人格、生活、声音](reference/fry-companion-v4.md) | `FryPersonality.cs`、`FryDailyLife.cs`、`FryCompanion.cs`、`FryVoice.cs` |
| 应用图标 | [制作参考与完整提示词](reference/fry-app-icon.md) | `Assets/Reef/Brand/`、`Assets/Editor/FryAppIcon.cs` |
| 基因与外形 | [多样性与当前快照](reference/companion-diversity.md) | `Genome.cs`、`LifePlan.cs`、`FryView.cs` 及其分部文件 |
| 身体与战斗 | [身体、运动和物理参考](reference/companion-body-unity.md) | `Anatomy.cs`、`PhysXArena.cs`、`OrganDynamics.cs`、`TideDuel.cs`、`TideArts.cs` |
| 模型与开场 | [角色制作与导出](reference/companion-showcase.md) | `MeshyFry.png`、`Arrival.cs`、`Assets/Editor/` 的场景生成器 |
| 陪伴研究 | [24 个案例和 1 个技术演示](reference/ai-pet-companion-play-research.md) | 研究建议不等于已经实现 |
| 天梯数据 | [官方榜单方案与历史字段](reference/pet-leaderboard-v1.md) | 2 KB 是对外快照硬限制，旧格式以代码兼容实现为准 |

[培养 v2](reference/companion-incubation-v2.md)、[体验 v3](reference/companion-experience-v3.md) 和参考页中的旧版本测试保留为设计历史。旧字段、按钮、周期或已安装旧包不能覆盖当前实现；遇到冲突先核对代码和 Step 3，再修正文档。

## 目录职责

- `Assets/Reef/`：游戏代码、角色、声音、场景资源；`Assets/Scenes/FirstLight.unity` 是当前场景。
- `Assets/Editor/`：场景制作、回归入口、应用图标设置及 Android 构建逻辑。
- `Packages/manifest.json`、`packages-lock.json`：依赖声明和锁定；不要无意升级。
- `Tools/`：分阶段构建、包内校验、录像和素材生成脚本。
- `docs/`：本仓库接手指南与精选游戏设计文档。
- `Logs/`、`Builds/`、`Library/`：本机产物和缓存，不进入 Git。

## 文档同步

原开发工作区有一份跨多个独立项目的主文档库。本仓库只同步本游戏的任务清单和九份设计参考，不复制其他工程或其部署说明。

维护者可在仓库根目录执行 `python Tools/SyncProjectDocs.py --source-docs <主文档的docs目录>`。脚本只处理白名单文件，改写仓库内链接；没有被分发的本机截图、旧包或其他项目资料保留为文字说明，不伪造下载链接。Step 1–3 是本仓库独立维护的流程，不会被同步覆盖。普通接手者不需要执行同步，直接阅读已经提交的副本即可。
