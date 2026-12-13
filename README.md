# LumaReef · 余光海

**先玩一轮。** 15 秒开场含游戏标志，结束后直接进入教程。轻碰光卵或对准它捏合一次，再从每轮两个样本中选一个，连续培养三轮。伙伴会长出不同的翼、躯干和尾羽。选对手后观看自动对战。结算时左边继续培养，右边原对手再战。第九轮后左边可唤醒新卵。连胜和最佳快照留在本机，当前伙伴退出后不会续养。

手势不方便时，稍微低头，**让视野中心停在光卵下方的文字条上**。进度条走满约 1.55 秒即可。后续每一张卡片也可以这样操作。若本来就对准了，先移开头再转回来。这里用头部朝向，没有读取眼球。真机手感待验收。

- 开始选云羽、晶甲或星火，分别偏向机动、防御和远攻。第二轮起会出现双特征样本。三条色带显示各方向积累，达到阈值才长出对应器官。星鲸可以同时长翼、背甲和发光尾冠。
- 选对手后全自动实时对战。我的伙伴是青色，敌方是红色。两边都能同时攻击，打空也可能发生。战后按左边返回，选“对手回响”，上局对手积累越多的特征越容易融合进来。每次新生长有随机性，不能直接选成品。

## 在电脑上看

Unity Hub 打开本工程，用 Unity 6000.3.30f1 播放 `Assets/Scenes/FirstLight.unity`。点一下 Game 视图获得焦点。光卵出现后按一次空格。选项出现时用 1 或 2，也可用鼠标点选。PICO Spatial Adapter 使用 Unconstrained 全空间模式，头部朝向由玩家控制。

主文档库打开 `artifacts/step-7/Shoal.mp4` 看实际 Unity 场景的一轮脚本演示。单看电影剪辑选 `Crest.mp4`，这个版本有独立镜头和人物插画。两版有相同配乐、主角、守护兽和 Logo。头显保留实时立体空间和自由转头。

## 打包和复测

用 Windows 上的 PowerShell 7，在 Unity 工程根目录执行。**编辑器已关闭时**可以用下面的批处理。检查通关逻辑、全空间模式与声音监听器后，输出新的 Shoal 安装包及 SHA-256 文件。仅在需要重新导出画面时加 `-Capture`，再执行编码命令。检查和构建本身不会操作任何设备。

```powershell
pwsh -NoProfile -File Tools/VerifyTides.ps1
pwsh -NoProfile -File Tools/BuildShoal.ps1 -Capture
pwsh -NoProfile -File Tools/PreviewPrelude.ps1 -EncodeOnly
```

**编辑器已打开时**，使用 Android Build Support、PICO CLI 和 Unity CLI，切换 Android。退出播放并保存 FirstLight 后，在工程根目录执行以下命令。

```powershell
pwsh -NoProfile -File Tools/Prelude.ps1 Check
pwsh -NoProfile -File Tools/Prelude.ps1 Build
pico-cli device list --format json
```

模拟器在线时，核对列表中的模拟器编号，替换下面的示例文件名和编号。脚本会比对构建时记录的哈希和设备类型。

```powershell
pwsh -NoProfile -File Tools/Prelude.ps1 Emulator -Device emulator-5554 -Apk 'Builds/Android/Shoal-实际时间戳.apk'
```

应用名 LumaReef，包名 `com.reefworkshop.lumareef`。头显安装将更新同包名应用并切换到独占空间，先确认设备和时机。进入系统菜单后若画面停住，回到应用再试。开发包的性能不代表发布版。

## 游戏源码和复现

- `Assets/Reef/FirstLight.cs` 处理开场，`TouchPaths.cs` 统一处理轻触、捏合与停留，`Passage.cs` 控制孵化、培育、挑战和结算，`Genome.cs` 管基因及 32 字节快照，`TideDuel.cs` 每秒推进 60 步，双方自主判断距离与来袭方向，按三维轨迹判断脉冲或冲刺是否命中，至多 32 秒。预设与离线快照均在本地结算，未接线上服务。
- 最高连胜刷新时写入应用数据目录 `best.pt`。要让另一份存档挑战它，复制为对方应用数据目录的 `challenger.pt`，重新开始，选择“外来回声”。同版本须通过校验和及属性检查。普通的游戏测试不需要这个文件。
- `Assets/Editor/FirstLightMaker.cs`、`VoyageMaker.cs` 和 `MorphMaker.cs` 烘焙全空间模型、材质与文字。初次运行无需再生成。修改后确保 FirstLight 已保存，退出播放，由 Unity CLI 调用 `Luma.ReefMaker.InstallCrest()`，检查后保存。仅在需要彻底重建时调用 `MakePrelude()`，它会用旧模板覆盖场景。旧的 Reef 窗口实验只作为模板，构建只启用 FirstLight。
- 在工程根目录用 PowerShell 7 执行 `pwsh -NoProfile -File Tools/VerifyTides.ps1`，验证 420 组快照、损坏数据拒绝和对战重放。该测试仅读取规则代码。
- 播放时先不要碰卵，另开 PowerShell 7，运行 `pwsh -NoProfile -File Tools/PreviewPrelude.ps1`。它逐帧调用游戏逻辑与相机，在 `Logs/Prologue/` 生成过程帧和事件清单，按事件重混声音，最终输出 `Logs/Passage.mp4`。随机培育会影响时长。结束后退出播放。此预览不写最佳纪录，不验证手势。

## 15 秒开场与画面生成

Windows，Python 3.12、FFmpeg、中文字体 STZHONGS.TTF 和微软雅黑。以下命令仅用于更新素材，会覆盖对应的生成文件。

```powershell
python -m pip install --target Logs/FilmTools moderngl numpy scipy pillow resvg-py
$env:PYTHONPATH='Logs/FilmTools'
python Tools/CrestScore.py
python Tools/Crest.py keeper film
python Tools/LabType.py
```

电影输出在 `Logs/Crest/Crest.mp4`。矢量标志在 `Tools/Afterimage/LumaReef.svg`，透明 PNG 在 `Logs/Crest/LumaReef.png`。旧版 Overture 或 CutScore 会改写现用贴图或底乐，复现历史版本请使用独立工作副本。

## 历史 28 秒样片《回声》

2026-12-13。先看 9 秒处的手，再看 15 秒处伸手和正面的反打。用同一个红线手环和两次敲击串联闪回。全片无对白，有独立配乐和音效。主文档库的 Step 7 记录分镜和验收重点。

`Tools/Thread.py` 复用 Dawn 的场景和 Cinema 的镜头，新增三维人物背影、手部、飘动的围巾和焦点切换。`Tools/Afterimage/` 里的 Look、Before、Reach 是为本片生成的三张原创静帧插画。它们用于表情特写，尚无可在头显里自由环视的面部模型。`Tools/ThreadScore.py` 从零合成声音，不需要旧版语音模型。

在本工程根目录用 Windows PowerShell 运行。已使用 Python 3.12.10、FFmpeg、Windows 字体 STZHONGS.TTF 和支持 OpenGL 的显卡。已有 FilmTools 时可跳过安装。第一条 Thread 命令会生成四格预览 `Logs/Afterimage/check.jpg`。其余命令生成电脑样片，确认后复制到主文档库的 `artifacts/step-7/`。

```powershell
python -m pip install --target Logs/FilmTools moderngl numpy scipy pillow
$env:PYTHONPATH='Logs/FilmTools'
python Tools/Thread.py 35 245 372 517
python Tools/Thread.py film
python Tools/ThreadScore.py
ffmpeg -y -i Logs/Afterimage/frames.mp4 -i Logs/Afterimage/thread.wav -map 0:v:0 -map 1:a:0 -c:v copy -c:a aac -b:a 256k -movflags +faststart Logs/Afterimage/Thread.mp4
ffprobe -v error -show_entries stream=duration,nb_frames,channels,width,height -of compact Logs/Afterimage/Thread.mp4
```

应有 672 帧，视频和立体声音频各 28 秒。此流程不触发 Unity 构建。

## 历史样片《十二座城》

分镜和脚本见主文档库 `docs/reference/dawn-story.md`。复用下方的 FilmTools 环境和模型，另需 FFmpeg 与中文语音模型。Windows 本机已将 sherpa-onnx 2.0.4 放在 `Logs/VoiceKit`，其中的 `kokoro-int8-multi-lang-v1_1` 来自 [Sherpa ONNX 公开发布包](https://github.com/k2-fsa/sherpa-onnx/releases/download/tts-models/kokoro-int8-multi-lang-v1_1.tar.bz2)。换机后在工程根目录运行 `python -m pip install --target Logs/VoiceKit sherpa-onnx==2.0.4`，将发布包按原目录结构解压至 `Logs/VoiceKit`。不把语音依赖放到手机或头显包。旧预览和新版审片各自维护。

```powershell
$env:PYTHONPATH = 'Logs/FilmTools;Logs/VoiceKit'
python Tools/DawnLines.py
python Tools/DawnScore.py
python Tools/Dawn.py dawn
ffmpeg -y -i Logs/Dawn/dawn-silent.mp4 -i Logs/Dawn/dawn.wav -map 0:v:0 -map 1:a:0 -c:v copy -c:a aac -b:a 256k -movflags +faststart Logs/Dawn/Dawn.mp4
```

用 `python Tools/Dawn.py 11 27 40 67 74 89` 快速抽查时间点，输出 `Logs/Dawn/review.jpg`。改台词后同时检查人声时长和字幕。脚本会覆盖对应的本地中间文件。生成后将成片复制到主文档库的审片目录。

## 星鲸模型与电影版

`Tools/Aster.py` 构建三维网格，`Tools/Aster.meshbin` 与 `Assets/Reef/Opal.png` 供 Unity 生成器导入，游戏运行不依赖 Python。已生成的 Unity Mesh 在 `Assets/Reef/Art/Aster*.asset`。朝向为局部负 Z。变更网格后重跑 Aster 和 MakePrelude，保存后核对眼睛、翼根和碰撞体。Solstice 是生成的远景天空贴图。两种渲染共享几何和云海。游戏用烘焙着色，头显的视点由玩家控制。电影版用电脑上的独立三维渲染器，增加跟拍、景深、反射、泛光和粒子。它不会接管玩家头部。

下面的命令只在修改美术和重做样片时运行。会改写生成资源和本地预览。使用 Python 3.12、Windows 宋体和 FFmpeg。测试过 NumPy 2.5.5、SciPy 1.18.1、Pillow 13.0.0、ModernGL 5.13.0 和 Intel Arc 130T。Logs 与其中的依赖均不提交。

```powershell
python -m pip install --target Logs/FilmTools moderngl numpy scipy pillow
$env:PYTHONPATH = 'Logs/FilmTools'
python Tools/Aster.py
python Tools/CutScore.py
python Tools/Cinema.py render
python Tools/Cinema.py orbit
ffmpeg -y -i Logs/Cut.mp4 -i Logs/Cut.wav -c:v copy -c:a aac -b:a 256k -movflags +faststart Logs/Aster.mp4
```

`Logs/Aster.mp4` 是 33 秒带字幕的电影预览，`Logs/Orbit.mp4` 是 10 秒无声模型展示。`Tools/PreviewPrelude.ps1` 是查看 Unity 机内视角的独立工具。

已接入实验室和本机 1v1 自动战斗，线上天梯待验证。状态、预算、验收记录和待办见主文档库 `docs/step-7-mr-companion.md`。