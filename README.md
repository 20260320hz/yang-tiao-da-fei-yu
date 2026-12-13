# LumaReef · 余光海

**先看 28 秒无对白样片《回声》**。在主文档库打开 `artifacts/step-7/Thread.mp4`。主角视角与节奏待审。当前头显安装包仍保留旧序章的单次捏合和重播。

当前头显体验是独立序章《第一次心跳》。在星海里等守护兽游近，看到胚胎后看向它，轻捏一下。等出现重看提示，再捏一次。这个版本到此结束。

## 在电脑上看

用 Unity Hub 添加本目录，打开 Unity 6000.3.30f1，等待包解析完成。打开 `Assets/Scenes/FirstLight.unity`，点击播放，点一下 Game 视图让它获得键盘焦点。约 29 秒后按空格或单击胚胎，3 秒后可以重播。场景使用 PICO Spatial Adapter 的 Unconstrained 空间相机，剧情不会主动移动视点。

## 打包和复测

使用 Windows、PowerShell 7、Android Build Support、PICO CLI 和 Unity CLI，保持本工程在 Unity 内打开，切换 Android。退出播放并保存 FirstLight 后，在工程根目录执行以下命令。

```powershell
pwsh -NoProfile -File Tools/Prelude.ps1 Check
pwsh -NoProfile -File Tools/Prelude.ps1 Build
pico-cli device list --format json
```

模拟器在线时，核对列表中的模拟器编号，替换下面的示例文件名和编号。脚本会比对构建时记录的哈希和设备类型。

```powershell
pwsh -NoProfile -File Tools/Prelude.ps1 Emulator -Device emulator-5554 -Apk 'Builds/Android/Prelude-实际时间戳.apk'
```

应用名 LumaReef，包名 `com.reefworkshop.lumareef`。头显安装将更新同包名应用并切换到独占空间，先确认设备和时机。进入系统菜单后若画面停住，回到应用再试。开发包的性能不代表发布版。

## 文件位置

- `Assets/Reef/FirstLight.cs` 控制时间轴、手势、音效和循环。开头 2 秒用于定位，时间轴第 26.5 秒开始接受输入。
- `Assets/Editor/FirstLightMaker.cs` 和 `ReefMaker.cs` 生成三维模型与场景。模型与素材已提交，可直接运行。重新生成会覆盖 FirstLight 与同名美术文件，先保护手工改动。
- `Tools/Overture.py`、`Horizon.py` 和 `Bake.py` 生成配乐、字幕、星空和基础资源。需要 Python、NumPy、SciPy、Pillow、Windows 微软雅黑。修改字幕或底乐后运行 Overture、CutScore 并刷新资源。重建时从已保存的 Reef 或 FirstLight 场景调用 `Luma.ReefMaker.MakePrelude()`，核对后保存新场景。
- `Tools/PreviewPrelude.ps1` 在 FirstLight 播放时运行，用 FFmpeg 输出 `Logs/FirstLight.mp4`。会覆盖上次导出，固定正面视角，第 27.7 秒模拟回应。完成后退出播放。
- `Reef.unity` 是早期窗口实验，仅保留用作场景生成起点。原实验中的手动干预不再是玩法方向。花朵场景仅用作模板。仅 FirstLight 进入构建列表。

## 28 秒样片《回声》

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

后续只规划全空间实验室和天梯 1v1 自动战斗，等序章验收。状态、预算、验收记录和待办见主文档库 `docs/step-7-mr-companion.md`。