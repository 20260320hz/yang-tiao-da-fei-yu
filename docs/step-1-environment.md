# Step 1 · 打开《养条大肥鱼》工程

[项目目录](README.md) · [下一步：打包](step-2-build.md)

## 目标与完成标准

在 Unity 中看到 `FirstLight` 场景，脚本编译完成，项目保持 Android / PICO Spatial Full Space。第一次恢复依赖需要网络；游戏体验不需要联网语音服务。

## 当前状态和日期

2026-12-18：现有开发机已使用以下版本编译与构建。新电脑从 GitHub 克隆后的完整恢复尚未实测，不能把原机器成功视为所有机器都已验证。

## 已完成（附证据）

| 项目 | 实际配置与来源 |
| --- | --- |
| Unity Editor | `6000.3.30f1`，见 [ProjectVersion.txt](../ProjectSettings/ProjectVersion.txt) |
| 平台 | Android，ARM64，PICO Spatial；项目配置见 [.pico-cli/config.json](../.pico-cli/config.json) |
| PICO XR | 已恢复包为 `6.3.2` |
| PICO SpatialAdapter | 已恢复包为 `6.3.0` |
| PICO MCP 扩展 | 已恢复包为 `0.1.2`；用于编辑器协作，运行游戏不依赖 Agent 在线 |
| 渲染和交互 | URP `17.3.0`、Input System `1.20.1`、XR Interaction Toolkit `3.3.2`，以 manifest 为准 |

依赖以 [manifest](../Packages/manifest.json) 和 [lock 文件](../Packages/packages-lock.json) 为准。PICO XR 与 SpatialAdapter 来自 `Pico-Developer/PICO-Unity-SDK` 的 `XR`、`SpatialAdapter` 子目录，两者当前均锁到提交 `a4010e79840d27b66e1dc564784217f7a1ea6654`。虽然 manifest URL 写了 `#main`，恢复时仍应保留 lock 文件，避免随手更新到不同版本。

其他 Git 依赖包括官方 `TRAE-Editor-Unity`、`Unity-MCP-Extensions`、`gltf-exporter` 和 `usd-unity-sdk`。当前 manifest/lock 没有本机 `file:` 包路径；`Packages/` 中只提交依赖配置，缓存由 Unity 恢复。

## 下一步

1. 安装 Git、Unity Hub，以及 Editor `6000.3.30f1`。在 Hub 的模块列表中勾选 **Android Build Support、Android SDK & NDK Tools、OpenJDK**。
2. 克隆仓库后，在 Unity Hub → Add project from disk 选择含 `Assets`、`Packages`、`ProjectSettings` 的目录。不要选择 `docs` 或 `Assets` 子目录。
3. 用指定 Editor 打开，等待 Package Manager 导入结束。网络下载失败时检查对应 Git URL 和 Unity Console；不要为了绕过错误切换成 Kotlin 工程或移除 PICO SDK。
4. 打开 `Assets/Scenes/FirstLight.unity`，确认 Console 没有编译错误。PC 预览可以用于观察画面和鼠标路径，PICO 系统手势仍需头显验收。
5. 命令行构建使用 **PowerShell 7**。在工程根目录执行：

```powershell
pwsh -NoProfile -File Tools/Prelude.ps1 Check
```

成功标志是 `Project OK: Unity 6000.3.30f1, FirstLight, Android Spatial`。这个检查只说明版本、入口场景和模式一致，并不等于已经构建或安装。

6. 进入 [Step 2](step-2-build.md)。`BuildShoal.ps1` 允许用 `-UnityPath` 指定自己机器的 Editor，不要求本机也存在开发者原来的 D 盘目录。

## 产物与路径

- 当前场景：[FirstLight.unity](../Assets/Scenes/FirstLight.unity)。
- 依赖配置：[Packages](../Packages/manifest.json)。
- 自动产生的 `Library/`、`Temp/` 等目录由 `.gitignore` 排除，不需要从别人机器复制。

## 问题与风险

- Unity Hub 管理 Editor 安装；Unity Editor 才是打开和运行游戏的工具。只装 Hub 不等于安装了对应 Editor。
- PICO CLI/ADB 只在需要设备操作时再按官方工具流程配置。`Prelude.ps1 Check` 与 Unity 批处理构建不需要先连接头显。
- 首次导入需要 Git 和外网依赖可用。第三方或官方依赖的访问权限与网络状态不在本仓库控制范围内。
- 角色与语音的成品资源已提交。正常构建不用登录 Meshy，也不用重新生成声音；素材生成工具是单独的可选工作流。

## 参考链接

- [PICO Unity SDK](https://github.com/Pico-Developer/PICO-Unity-SDK)
- [PICO 开发者资源](https://developer.picoxr.com/zh/resources/?platform=unity)
