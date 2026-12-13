# LumaReef · 余光海

**近战体验版 · 2026-12-13。** 先看两只伙伴的脚、翅膀和尾巴，再看血条下方的体力。关键动作旁边出现文字解说和局部放大，最后给出胜负。教学、试战、练习和单机天梯共用这套规则。开场和培养中的星鲸不变。体验包 `Builds/Android/Practice-20261213-233741.apk` 跳过进度读取与写入，手势和声音正常启用。普通包保留存档功能。

**头显试玩。** 打开 LumaReef，等开头约 15 秒，碰光卵，点左侧「跟小潮试战」。血条下是体力，近战消耗 11 或 16，远程消耗 36–50 并共享冷却。战后可重赛。关掉体验包后本次进度不保存。关闭 Unity 后在项目目录运行 `pwsh -NoProfile -File Tools/BuildShoal.ps1 -Practice` 重建体验包。去掉该参数才会构建普通包。

**只看实战，不改进度。** 关闭该工程的 Unity 编辑器，在工程根目录运行 `pwsh -NoProfile -File Tools/PreviewOrgans.ps1`，打开 `Logs/Organs.mp4`。需要本机 Unity 6000.3.30f1、Python、NumPy、SciPy 和 FFmpeg。脚本会尝试从换边试战中寻找真实空中闪避，再拍两场指定身体组合的对战。只在电脑视频移动镜头和慢放。正式玩法仍会自动存档。

**先玩一轮。** 开场约 15 秒，碰光卵后选「跟小潮试战」。青色是小潮，绯色是对手。两边按各自的节奏观察和出手，能闪、能打空、也会相撞。结算选「领取胚胎」。有培养存档时先选继续，想重玩才选重新开始并二次确认。

- 在左边自由塑形，点按或横拖大小卡片，按中间依次换六个部位。中间的技能工坊可以改变每类招式的起手方向、节奏与收招，左边循环，右边保存到下一项。
- 在右边培养舱选样本，处理遭遇。看清环的方向，亮环对齐，红晶躲开。每段 18 次，六段破壳。可随时在段间试战。单机天梯打赢晋阶，练习场能换对手。战后从竞技场回实验室可再培养，最多九轮。
- 用指尖、捏合或让头部正前方对准卡片约 1.55 秒。若本来就对准了，先移开再转回来。塑形、细调技能和覆盖确认只接受主动输入。中途退出后可从当前培养步骤继续，试游从该段起点重来。
- 复测物理与存档运行下方 VerifyTides。需要关闭编辑器，快速检查可加 `-Quick`。当前为单机试玩，3,072 种可组合招式，每只最多携带 48 招，12 项候选属性里动态显示三项。实验室为星鲸形态，进场变为基因驱动的组合形态。未接线上榜单。

## 在电脑上看

Unity Hub 打开本工程，用 Unity 6000.3.30f1 播放 `Assets/Scenes/FirstLight.unity`。点一下 Game 视图获得焦点。光卵出现后按一次空格。选项出现时按 1 选左、2 选右、3 选中间，试游可用方向键左、上、右，也可用鼠标点选。PICO Spatial Adapter 使用 Unconstrained 全空间模式，头部朝向由玩家控制。

主文档库打开 `artifacts/step-7/PhysX-Duel.mp4` 看两场战斗，或打开旧版 `artifacts/step-7/Forum.mp4` 看 Unity 脚本演示（六段试游跳时，结尾有天梯）。单看电影剪辑选 `Crest.mp4`，这个版本有独立镜头和人物插画。两版有相同配乐、主角、守护兽和 Logo。头显保留实时立体空间和自由转头。

## 打包和复测

用 Windows 上的 PowerShell 7，在 Unity 工程根目录执行。**编辑器已关闭时**可以用下面的批处理。检查通关逻辑、全空间模式与声音监听器后，输出新的 Shoal 安装包及 SHA-256 文件。重做场地贴图用 `python Tools/Forum.py`，改了界面字样先运行 `python Tools/Resonance.py`（依赖 Pillow 和微软雅黑），改生成器则在构建命令追加 `-Rebuild` 重建场景。仅在需要重新导出画面时加 `-Capture`，再执行编码命令。检查和构建本身不会操作任何设备。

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

验证导出的文字需要对构建出的实际 APK 运行 `python Tools/CheckSpatialLabels.py Builds/Android/Shoal-实际时间戳.apk`。预期检查 9 组 280 个文字面片的材质与纹理坐标。还要在模拟器的自由塑形页面核对「身体长度」下方的第一项为「冲刺速度」，技能工坊的起手说明和选中卡片相符，试游能看到段数。这个检查不会启动设备。

## 游戏源码和复现

- `Assets/Editor/ForumMaker.cs` 与 `AnatomyMaker.cs` 烘焙斗兽场和部件。修改解说后先运行 `python Tools/Calls.py` 生成文字图集（Pillow、微软雅黑），再让 Unity 导入。每方 16 条的行序对应 `MatchDispatch.cs`。
- `Assets/Reef/Anatomy.cs` 决定身体结构，`OrganDynamics.cs` 管刚体关节、触地、翼力和尾部，`AnatomyChecks.cs` 检查负载、换腿、换边和胜负。`Assets/Reef/PhysXArena.cs` 在独立 Unity 物理场景中使用 PhysX 刚体、复合碰撞体、接触冲量和球形查询。`CurrentPhysics.cs` 只留步态、场地尺寸和招式节奏。`GroundView.cs` 根据脚掌反求膝盖并更新场上姿态。`Assets/Editor/VerifyArena.cs` 和 `CurrentChecks.cs` 检查斜坡、偏撞、越界、起手、步态、存档及技能，输出 `Logs/PhysXChecks.log`。`Assets/Editor/VerifyTouchPaths.cs` 另查实际场景中的脚和小腿。

- 培养流程、存档和天梯在 `Assets/Reef/Nursery.cs`，试游在 `CurrentRun.cs`，招式与克制在 `TideArts.cs`，三维运动和碰撞在 `PhysXArena.cs`。外观与战斗反馈看 `ResonanceView.cs`，场景烘焙看 `Assets/Editor/ResonanceMaker.cs`。

- `Assets/Reef/FirstLight.cs` 处理开场，`TouchPaths.cs` 统一处理轻触、捏合与停留，`Passage.cs` 控制孵化、培育、挑战和结算，`Genome.cs` 写入 48 字节 v2 快照、兼容读 32 字节 v1，`TideDuel.cs` 每秒推进 60 步，双方自主判断距离与来袭方向，按三维轨迹判断脉冲或冲刺是否命中，至多 32 秒。预设与离线快照均在本地结算，未接线上服务。
- 最高连胜刷新时写入应用数据目录 `best.pt`。要让另一份存档挑战它，复制为对方应用数据目录的 `challenger.pt`，重新开始，选择“外来回声”。同版本须通过校验和及属性检查。普通的游戏测试不需要这个文件。
- `Assets/Editor/FirstLightMaker.cs`、`VoyageMaker.cs` 和 `MorphMaker.cs` 烘焙全空间模型、材质与文字。初次运行无需再生成。修改后确保 FirstLight 已保存，退出播放，由 Unity CLI 调用 `Luma.ReefMaker.InstallCrest()`，检查后保存。仅在需要彻底重建时调用 `MakePrelude()`，它会用旧模板覆盖场景。旧的 Reef 窗口实验只作为模板，构建只启用 FirstLight。
- 在工程根目录用 PowerShell 7 执行 `pwsh -NoProfile -File Tools/VerifyTides.ps1`，验证 420 组快照、损坏数据拒绝和对战重放。该测试会在 Unity 中建立独立物理场景。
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