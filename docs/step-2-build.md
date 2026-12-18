# Step 2 · 图标与 APK 打包

[项目目录](README.md) · [Step 1](step-1-environment.md) · [下一步：验收](step-3-test.md)

## 目标与完成标准

产出带大肥鱼图标的 Android APK，保留原包名和游戏内容。成功标准是构建脚本返回成功，APK 及同名 `.sha256` 文件真实存在，包内场景和应用图标引用正确。

## 当前状态和日期

2026-12-18：现有练习包流水线已实际构建成功；新增应用图标的导入、重打包与包内图标校验已完成。最终交付文件、SHA-256 和设备状态在 [Step 3](step-3-test.md) 维护。

## 已完成（附证据）

- 图标成图在 [FryAppIcon.png](../Assets/Reef/Brand/FryAppIcon.png)，制作说明见[图标参考](reference/fry-app-icon.md)。
- `FryAppIcon.Apply` 使用 Unity 原生图标设置。Android Legacy/Round 使用角色主图；Adaptive 的图像背景与真正透明的兼容前景构成普通平面图标，不宣称 PICO 立体视差。
- 构建脚本：[BuildShoal.ps1](../Tools/BuildShoal.ps1)。它依次运行游戏回归、Android 构建、计算 SHA-256、检查项目和输出包。
- 当前唯一入口场景是 `FirstLight`。旧 `Tools/Reef.ps1` 面向早期场景，不用于当前游戏打包。

## 下一步

1. 关闭正在打开同一工程的 Unity Editor，避免两个进程争用工程。进入仓库根目录，设置自己的 Editor 路径：

```powershell
$editor = Read-Host '输入 Unity 6000.3.30f1 的 Unity.exe 完整路径'
if (!(Test-Path -LiteralPath $editor -PathType Leaf)) { throw 'Unity.exe 不存在' }
```

2. 若改了图标，运行一次下面的导入命令；图标及 PlayerSettings 已提交且未改动时可直接去第 3 步：

```powershell
$project = (Get-Location).Path
New-Item -ItemType Directory -Force -Path Logs | Out-Null
$flags = @('-batchmode','-quit','-projectPath',('"' + $project + '"'),
    '-buildTarget','Android','-executeMethod','FryAppIcon.Apply',
    '-logFile',('"' + (Join-Path $project 'Logs/AppIcon.log') + '"'))
$job = Start-Process -FilePath $editor -WindowStyle Hidden -ArgumentList $flags -Wait -PassThru
if ($job.ExitCode -ne 0) { throw '检查 Logs/AppIcon.log' }
```

3. 生成隔离练习包：

```powershell
pwsh -NoProfile -File Tools/BuildShoal.ps1 -Practice -UnityPath $editor
```

`-Practice` 表示开发测试局，不恢复或保存本轮养成进度；它不是“发布正式存档版本”的同义词。不要无意去掉此参数。

4. 读取脚本最终输出的 APK 路径，不根据文件夹里旧包的名字猜测。需要单独核对场景资源时：

```powershell
$apk = Read-Host '粘贴本次构建输出的 APK 路径'
python -X utf8 -B Tools/CheckSpatialLabels.py $apk --require-school
Get-FileHash -LiteralPath $apk -Algorithm SHA256
```

校验脚本只使用 Python 标准库；场景、角色和空间标签通过后继续 [Step 3](step-3-test.md)。它不负责验证系统应用库的图标显示，图标应另外核对 APK Manifest 资源及安装后的应用库。

## 产物与路径

- `Builds/Android/Practice-<时间>.apk`：可安装文件。
- 同名 `.apk.sha256`：准确校验值。
- `Logs/ShoalBatch.log`：本机最近一次构建日志，下一次构建会覆盖它。
- `Assets/Reef/Brand/`、`ProjectSettings/ProjectSettings.asset`：持久化的图标原图及设置，不能只改 `Library/Bee/.../Gradle` 临时导出。

## 问题与风险

- 日志中的资源字节总量不是最终压缩 APK 的大小，文件长度和 SHA-256 以真实文件为准。
- 不把 APK、`Library`、`Logs`、签名文件和账号凭据放进 Git。若发布安装包，使用仓库 Release 的附件，不往源码历史追加大型 APK。
- 项目使用自己的游戏包名。不要卸载用户正在使用的旧包来规避安装问题，也不要修改包名创建重复应用。
- 构建完成不等于模拟器或头显已经运行。安装、启动和佩戴验收在下一步分别记录。

## 参考链接

- [Unity 项目图标代码](../Assets/Editor/FryAppIcon.cs)
- [包内场景检查工具](../Tools/CheckSpatialLabels.py)
