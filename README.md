# FlowerSpatialDemo · 捏住花朵移动

用 Unity Hub 添加当前目录，以 Unity 6000.3.30f1 打开。安装 Android Build Support 和配套 SDK、NDK、OpenJDK，等待 Packages 完成解析。打开 Assets/Scenes/FlowerDemo.unity，切到 Android。播放后鼠标按住花心拖动，空格重播。PICO 上打开 FlowerSpatialDemo，捏住花，移动后松开。

## 每次迭代

1. 先读 AGENTS.md 和主工作区 docs/step-5-handoff.md。确定一个用户能看到的变化和验收动作，检查 git status。只编辑相关文件。动画、手势、场景生成分别在 Assets/Flower/Scripts/FlowerBloom.cs、FlowerDrag.cs 和 Assets/Flower/Editor/Garden.cs。
2. 在编辑器验证，退出播放并保存 FlowerDemo。PowerShell 7 在本目录执行下列命令。需要本机已配置 Unity CLI、Unity Pipeline 与 PICO CLI。
3. 先用模拟器，再按用户指定的头显测试**同一文件**。每个阶段单独运行。下方带 -VerifyOnly 的命令仅核对包和设备，实际安装时去掉该参数。安装会更新同包名应用并打开它。模拟器编号要以列表为准。

```powershell
./Tools/Flower.ps1 Check
./Tools/Flower.ps1 Build
pico-cli device list --format json
$apk = Read-Host '粘贴 Built 后面的完整路径'
./Tools/Flower.ps1 Emulator -Apk $apk -Device emulator-5554 -VerifyOnly
$headset = Read-Host '输入已确认的 real-device 编号'
./Tools/Flower.ps1 Headset -Apk $apk -Device $headset -VerifyOnly
```

Build 调用正在打开的 Unity，输出 Builds/Android/Flower-时间.apk 和同名 .sha256 校验文件。脚本检查场景、项目设置、设备类型和进程。构建失败看 Logs/FlowerCheck.txt 和 Unity 的 Editor.log。不要把校验文件当成签名，只使用自己构建的包。

4. 检查是否看见花、能抓住、移动、松手停留、再抓。分别留存模拟器与真机结果。应用内日志有 [Flower] Grabbed 和 Released。Windows 直连预览曾报 SpatialAdapterClient 加载错误，安卓启动曾报 PxrPlatform 加载错误，当前走 APK 实测流程。
5. 更新主工作区记录，审查 git diff --cached 后提交源码。提交号和测试证据写进主文档。不要提交 Library、Logs、Builds 或本机凭据。本仓库未单独授予第三方资源许可。
