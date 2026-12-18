# Step 3 · 回归、安装与玩家验收

[项目目录](README.md) · [Step 2](step-2-build.md) · [TODO](TODO.md)

## 目标与完成标准

先证明源码和包里的交互逻辑正常，再在 PICO 上验证手势、方向、距离和声音。开发者必须分开记录“已编译”“电脑回归”“已构建”“模拟器运行”“真机启动”“实际佩戴”，不能互相替代。

## 当前状态和日期

2026-12-18 · 陪伴源码基线 `ccf5806` 的编辑器回归和练习包已通过。图标及仓库接手文档基线 `97f15f6` 已公开推送；[预览 Release](https://github.com/20260320hz/yang-tiao-da-fei-yu/releases/tag/preview-20261218-icon)中的 APK 与校验文件已上传，服务端大小和 SHA-256 与本地下表一致。实际头显安装仍未进行。

| 环节 | 已有事实 / 边界 |
| --- | --- |
| 人格 | 2,894 项检查：出生稳定、不同养育、混合权重、防刷、暂停及快照不变 |
| 自主生活 | 32 个种子、801 段行为；真实场景动作、玩家打断、成熟后继续生活和体型衔接通过 |
| 交互与声音 | 196 项真实近身/远程互动和暂停检查；24 条离线中文声音素材已接入 |
| 原流程 | 252 组系统手势、新手提示方向、固定按钮、三个眼高的首轮流程通过 |
| 现有图标前包 | `Practice-20261218-110347.apk`，185,628,967 字节；这是上次的旧产物，不是当前图标新版 |
| 当前图标新版 | `Builds/Android/Practice-20261218-123722.apk`，186,387,209 字节；SHA-256 `11C14383FCBCC295B0F8865FE3979A03371515C87B05C40E2960D2BDFB0D5D27`。构建及包内图标验证通过 |
| 模拟器 / 真机 | 本轮尚未安装；此前 031713 旧包的启动记录不覆盖本轮新增内容 |
| 声音体验 | 已生成并录制；音色、响度和头显空间定位仍需玩家实际试听 |

旧版的机器路径、设备编号、日志和录像不随仓库上传。没有这些文件不妨碍重新构建；上表记录的是已有检查结果，不承诺克隆后就能找到旧机器的 `Logs/`。

## 已完成（附证据）

统一入口 [CompanionSuite.Run](../Assets/Editor/CompanionSuite.cs) 会先烘焙语音素材引用，再跑人格、语音、自主生活、真实触摸以及既有新手/系统手势回归。自主生活中的站位和触点仍使用原交互路径，不移动按钮；摊手和空挥保留给系统。

本局人格和需求不写入对外快照。2 KB 上限保留；练习模式新开一局不继承上只鱼的人格。声音是已生成短句的离线播放，没有云端语言模型或语音识别。

## 下一步

1. 在仓库根目录、同工程的 Unity Editor 关闭时运行统一回归。先按 Step 2 设置 `$editor`：

```powershell
$project = (Get-Location).Path
New-Item -ItemType Directory -Force -Path Logs | Out-Null
$flags = @('-batchmode','-quit','-projectPath',('"' + $project + '"'),
    '-buildTarget','Android','-executeMethod','CompanionSuite.Run',
    '-dailyShots','-seat','3','-players','3',
    '-logFile',('"' + (Join-Path $project 'Logs/CompanionSuite.log') + '"'))
$job = Start-Process -FilePath $editor -WindowStyle Hidden -ArgumentList $flags -Wait -PassThru
if ($job.ExitCode -ne 0) { throw '检查 Logs/CompanionSuite.log' }
Select-String -Path Logs/CompanionSuite.log -Pattern ' PASS'
```

必须看到 `CompanionSuite PASS`。本入口会打开保存场景并更新语音引用，不能与另一位开发者的未保存场景编辑同时执行。

2. 使用 Step 2 的同一个 APK。需要设备体验时，先打开 PICO Emulator 或连接已授权的头显，再通过 `pico-cli device list --format json` 确认设备类型和序列号。不把这里的示例当自动选择设备的命令。

3. 指定目标后安装；以下命令会覆盖同包名应用并启动它、切换目标设备画面。选对目标且需要立即体验时才执行：

```powershell
$device = Read-Host '输入已核对的目标设备序列号'
# 测模拟器时：
pwsh -NoProfile -File Tools/Prelude.ps1 Emulator -Apk $apk -Device $device
# 只有目标确实是已授权的真机时，改用 Headset：
# pwsh -NoProfile -File Tools/Prelude.ps1 Headset -Apk $apk -Device $device
```

4. 按玩家动作验收，不仅看日志：

| 动作 | 应有结果 |
| --- | --- |
| 在系统应用库找游戏 | 图标是蓝发捧心大肥鱼，打开正确游戏 |
| 面向空旷处启动，碰卵，喂第一口 | 入口在前方、可以触达，能看懂下一步 |
| 引导结束后收起工具，暂不操作 | 她有探索、玩耍、追逐或休息的完整行动，回头分享 |
| 看着她短捏两次 / 用食指戳脸 | 她回应；不需要必须近身才能逗她，重复输入不刷人格 |
| 喂她、摸她、回应邀请 | 当前自主动作让出控制，学习逐渐发生，不是一次输入彻底换人格 |
| 暂停、回系统，再返回 | 语音停止且不补播；计时冻结，按钮保持原位 |
| 摊手看掌心系统 Home，再短捏 | 能回 PICO 主界面；游戏不吞掉系统手势 |
| 成熟或保留当前形态后等一会 | 仍会自主生活，体型不突然变大变小 |

5. 在本页和 TODO 记录结果；把“难以听清”“够不到”等问题写成姿势、场景、动作和期望，不只写“有 bug”。

## 产物与路径

- `Logs/CompanionSuite.log`：本轮本机回归日志。
- `Logs/DailyLife/`：`-dailyShots` 生成的观察帧。
- `Builds/Android/`：APK 与哈希；均不进入源码仓库。
- 需要录制时追加 `-showFry -visitHome`，成功后运行 `python -X utf8 -B Tools/FirstPlayMovie.py --seat 3`。该录像工具另需 NumPy、SciPy 和 FFmpeg；普通构建无需这些录像依赖。

## 问题与风险

- 自动手势样本验证游戏逻辑，不替代实际追踪质量、遮挡或掌心 Home 操作。
- 本轮没有新版真机 FPS 数据。已有性能检查工具因缺少 bundled summary template 返回 SKIPPED，不应当作性能通过。
- “好玩”“舒服”“像她的声音”仍是玩家体验验收项。不能因为自动测试通过就将其勾为完成。
- 历史设计页有旧版本数字和命名；当前代码、此页的阶段状态及测试证据优先，必要时同步微调文档。

## 参考链接

- [人格与生活实现](reference/fry-companion-v4.md)
- [任务清单](TODO.md)
- [APK 包内场景校验](../Tools/CheckSpatialLabels.py)
