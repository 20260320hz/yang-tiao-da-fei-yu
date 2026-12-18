> 本页由本游戏主文档库同步，仅包含《养条大肥鱼》的选定资料。历史测试和计划保留原状态；当前构建与设备验收看[仓库 Step 3](../step-3-test.md)。无需访问原开发机路径即可阅读本文。

# 比赛版玩法清单

<a id="fry"></a>
## 养条大肥鱼 · 2026-12-18

[当前步骤与设备证据](../step-3-test.md) · [最新任务清单](../TODO.md)

开场在海底。大肥鱼甩尾拍脸，俯身看你，缩回光卵。碰卵、投喂、摸头，等引导和访客结束再碰左前方金蓝圆牌。主线打完点鱼就能击掌或安慰她。赢了点实物战利品查看，确认「融合战利品」才改变造型。主线的电视、日翼、拳套会改变外观和战斗表现。主线错过领取可在本局的「工具箱 → 物种档案」补领。想体验回戳，叫她靠近后用食指戳脸，抽回手再戳一次。

- 普通新生体外观一致，第一口影响耳鳍、发梢或尾巴。后续普通阶段沿用蓝发短腿造型，基因、喂养和战利品决定身形、尾扇与外饰。特殊形态和主动展示真身仍保留。Unity 对照图在 `Builds/Models/FryStory.jpg` 和 `Builds/Models/FryFamilies.jpg`。
- 用户提供的视频取 13.5 秒单帧。各帧姿态不一致，选用单图生成。Meshy CLI 1.1.1，T2.5 网格配 N1 贴图，目标 14,000 面、A 字姿势、GLB。任务记录实扣 15 积分，仅提交一次。原始结果 14,486 个三角面、12,197 个顶点、一张 2048 × 2048 贴图，无骨骼。只上传所选帧。已有积分的使用遵循项目 AGENTS.md。
- Unity 在本机把模型拆成 11 个可活动部件，共 16,162 个三角面，材质和网格在 6 处复用。运行时靠脚本转头、摆尾、挥臂和走路，无需访问 Meshy。眼睛画在脸上，目前不会单独眨眼。缩短小腿，保留鞋底和裙摆宽度，静止时裙边至鞋底占含呆毛全高的 9.64%。
- 在 `D:/PICO/UnityProjects/LumaReef` 查看 `Builds/Models/ChubbyFish-Views.png` 和 `ChubbyFish-Short.glb`。前者为 Unity 正侧背，后者为短腿单网格版。运行 `python -B Tools/ExportFry.py` 导出 `ChubbyFish-parts.glb`，可检查各部件，不含游戏动作脚本。
- 日常只需签入的模型资产。重做拆分时才需要本机 `Logs/FryMeshy/Fry.glb` 原文件，运行 `python -B Tools/ImportFry.py`，再用工程 README 的 Unity 批处理命令指定 `-executeMethod Luma.ReefMaker.ImportFish -routes 8 -encore`。脚本检查原文件摘要，不适用于任意新模型。只重拍三视图用 `Luma.ReefMaker.Portrait`。现场演出图在 `Logs/Arrival`。
- [Meshy 单图接口](https://docs.meshy.ai/en/api/v2/image-to-3d) · [模型选型](https://docs.meshy.ai/en/api/v2/models) · [计价](https://docs.meshy.ai/en/api/pricing)

---

> 下文是早期版本与旧包的历史记录。旧操作、任务状态和真机结论只适用于对应日期和版本。

## 历史优先级 SSS

- [x] 进化失控。允许主动尝试，外形、动作和代价对应，能撤回。
- [x] 战斗获得身体基因。先看对手特征，胜利拿部件，融合后下一场产生真实影响。
- [x] 性格和自主反应。玩家的照顾与战斗经历能改变行为。
- [x] 失败档案和离谱称号。用本局真事讲笑话，允许普通的蛋也有高光。

## 下一批 TODO · SS

- [x] 疯狂基因组合与交易。玩家能发现叠加效果和代价。
- [x] 打破第四面墙。宠物对游戏界面做出反应，永远保留真实暂停与退出。
- [x] 极端体型变化。用空间尺度制造意外，保持相机由玩家控制。

## 随后 · S

- [x] 特殊战斗场景与对应解说。环境要能改变实战。
- [x] 万物投喂。先做虚拟物件，再核实设备能力和授权，不默认获取房间影像。

## 后续单列 TODO

- [x] 10 秒全空间开场，巨鲸掠顶、裂隙、标题、落蛋。接着碰蛋，直接见到大肥鱼。
- [x] 首版玩法完成后暂定《孵了个离谱》。公开网页初查并统一标题、应用显示名和文档，包名与存档键保持不变。

## SSS 试玩 · 2026-12-17

点「直接培育」再点「物种档案」。每局第一次失控免费，每结束一场得一次机会，恢复不扣机会。可长出公转眼球、风火轮、脑内会议、盆景或幽灵群。重量、防御、速度、回体等按表现变化。选对手时上方提示可获得的基因，赢了点「领取基因」再点「融合战利品」。可累计九种效果，最多两组外接器官同时展示。未融合时可以回放原始战斗。相同主基因不重复领取。

本轮经历由 `Chronicle` 记录，触摸、应援、连败会改变六种性格及其战斗倾向。点「就养它」后停几秒观察贴近、谢幕等动作。称号根据实战经历更新。练习包不存档，输赢与性格经历不写进快照。`Genome` 兼容 32、48、63 字节，含战利品或突变的 P4 使用 67 字节，末尾四字节仍校验。运行 `python Tools/Journal.py` 后以 Unity 批处理运行 `JournalReview.Verify` 重烘并复测。

## SS 试玩 · 2026-12-17

打开物种档案，右边进「基因黑市」。两张新手票，输赢都再得一张，可签三项。两张相邻合约不一定配对。牛顿下班配永动陀螺、加班之王配最后一口、借来的心脏配量子闪躲触发额外效果。撕约不退票。合约占用 P4 旗标六位，仍为 67 字节。战后右边点「改个结局」，看宠物举起假结算牌，随后恢复。点「看真身」可微缩，抛起后点「冲出云层」。变化作用于模型，眼位不动。`JournalReview.Verify` 用 11 种主体、五种突变叠加三类合约进行战斗。姿势通过模拟输入验证，设备手感未验证。

## S 试玩 · 2026-12-17

直接培育时点右上「万物投喂」，点一个或拖起松手，动作过程中点返回可以取消。键盘、汽水、香蕉、仙人掌、台灯、球鞋分别贡献电视、水母、跑步蕉、树、眼花和鸟的生长记录。虚拟物件本地生成。未申请相机权限，未读取现实物品。[PICO 相机文档](https://developer.picoxr.com/zh/document/pico-unity-pico-xr-guide/camera-image-data-management/) 是基于 OpenXR 的路线，Unity Spatial 当前工程未验证能直接读相机数据。

友谊赛依次经历月震、涡流、香蕉雨和普通赛场，局部 PhysX 力与看台事件提示共用同一时钟。单机天梯保留普通场。桌面 Unity 入口 `JournalReview.Suite -reel -encore`。`Tools/Crest.py` 生成标题，`Tools/Journal.py` 与 `Tools/Bazaar.py` 生成图集。改动图集布局要执行 `JournalReview.Verify` 重烘。

## 比赛试玩路线 · 2026-12-17

- 新蛋 → 万物投喂 → 双拼孵化。先点键盘，再点香蕉，看看「香蕉键盘侠」继承了哪些部件。中间再点一次首件可以撤回，吞下前返回可以整份取消。顺序会写入前两段成长记录。15 个外号来自物品配对，外形再由个体基因决定。常规单件投喂和慢养都保留。
- 物种档案 → 基因黑市 → 选对手。领到第一份战利品后，回栖息地，再进档案 → 战利品试衣间。可转身查看，集齐两种后可试下一件。按「就穿这件」才换主基因，退出试穿不改变宠物。主基因强化对应效果，未穿的收藏保留原有作用。
- 看真身 → 轻点小宠物或手指托起 → 冲出云层。对照有无角色时的画面，检查巨型形态能否露出脸部和主要装饰。暂停、退出、回放和改判表演分别验证。练习模式不会读写正式进度。

### 复现与证据

工程目录 `D:/PICO/UnityProjects/LumaReef`。Unity 6000.3.30f1 在 Android 目标上用批处理参数 `-batchmode -quit -projectPath D:/PICO/UnityProjects/LumaReef -buildTarget Android -executeMethod` 后接下列入口，测试期间只开一个 Unity。主工作区本地图片为 `artifacts/step-7/Double-Hatch.jpg` 和 `artifacts/step-7/Trophies-Arena.jpg`。

1. 图集布局调整时运行 `python Tools/Bazaar.py` 再执行 `JournalReview.Verify`。30 个顺序、15 个配方名，核对两段成长来源、撤销、取消、快照还原。单次普通投喂也可从右上进入。投喂时角色居中，提示与属性条分开。
2. 地形变化时运行 `SkyReview.Valley -encore -wildcasts`。普通复测用 `SkyReview.Run -encore -wildcasts`。查看 `Logs/Parade/horizon0.jpg` 到 `horizon10.jpg`。首轮只测顶点未发现天空遮挡，补上差分图后 11 种主体均通过。巨型模型比例 19，实际网格身高随物种和姿势变化。
3. 执行 `ShowcaseTour.Regression -routes 18 -encore -tradeCheck -blocks 1 -cohort 17`。脚本模拟点按与眼位射线，非真人佩戴。18 条路线各打四场，覆盖五种失控、三套连锁、四类场地，72 次战后快照均为 67 字节。检查 `Logs/Showcase/ci0.csv` 和 `Logs/CoreRegression.log`。
4. `Logs/League/trades17.csv` 的对照组含 11 对角色、每对换边、26 种条件，共 572 场。平均约 17 秒，11,182 条战斗事件中近战 9,967 条。仅作稳定性筛查，单组只有 22 场，不能据此断定公平。早先的 `trades0.csv` 中途停止，不参与统计。
5. 早期长流程 `GardenJourneys.Run -pilot 25 -relay 12 -realJourney -bond -habitats` 在 `Logs/NewJourneys.log` 完成 12 局，每局经历 6 次成长、3 次试战和 4 次访客互动。该批早于双拼与试衣间，后两项用上面的专项检查。

## 练习包与设备验收 · 2026-12-17

在工程根目录运行 `pwsh -NoProfile -File Tools/BuildShoal.ps1 -Practice`。本次产物 `Builds/Android/Practice-20261217-142207.apk`，SHA-256 为 `2D720A7A73C7AB6F9178196FA04A1ACD56BA5D45D390744FF443FE6DC98C0B22`。以磁盘实际文件大小为准，构建报告的内部统计不能当成 APK 大小。`python Tools/CheckSpatialLabels.py Builds/Android/Practice-20261217-142207.apk --require-range` 核验 517 项。安装包未声明相机权限，物件均为虚拟道具。

- **模拟器**　PICO Emulator 6.3.0 在线且已启动后，运行 `pwsh -NoProfile -File Tools/Prelude.ps1 Emulator -Device emulator-5554 -Apk Builds/Android/Practice-20261217-142207.apk`。实测进入全空间，跟小潮打完试战，再领取胚胎，万物投喂 → 双拼孵化 → 键盘 → 香蕉，得到「香蕉键盘侠」。暂停 → 退出游戏 → 取消，返回暂停页。再次退出并确认，游戏已离开前台。模拟器测试结束后关闭。日志 `Logs/Emu142207.txt`，主文档工作区截图 `artifacts/step-7/Emulator-142207.jpg`。
- **输入与兼容性**　模拟器注入眼手点击偶发落在旧目标。手柄射线能正确选中道具并取消或确认退出。启动时记录 `PxrPlatform` 动态库加载异常，切换输入后有重复设备连接日志，上述试玩未因此中断。不能据此证明眼手定位稳定或真机无异常。真实头显上应优先确认第一次点右侧直接培育、连续切换左右物品、取消退出和重新进入。
- **真机**　已在 B3110 上启动并收到手部输入。[安装与运行证据](#headset)。

## 比赛包复核 · 2026-12-17

运行 `python Tools/CheckSpatialLabels.py Builds/Android/Practice-20261217-142207.apk --require-showcase`。工具版本 `5bc8105`，无需重打包。包括原有检查，另从 APK 内 FirstLight 的导出场景读取 64 个档案文字、90 个计分数字和 76 个摊位、试衣间及配方文字的材质与图集坐标。检查六件食物、三种特殊场地的子节点顺序、三个身体层级的五种失控和九对战利品。重复按钮、遗漏食物、场地顺序反转、配方或数字引用错图、漏失控部件的六个内存反例均被拒绝。

眼手诊断对照本机 PICO SDK 6.3 的 `unity-pico-spatial_input_spatial-input.md` 和 `Assets/Reef/TouchPaths.cs`。游戏按同一触点的后续位置修正选择，取消手势不生效。若从按下到松开目标与位置都落在旧按钮，无法从该事件可靠推断用户想点的另一个位置。模拟器手柄射线可交叉验证内容是否能点击，无法替代真机眼手验证。用户另作他用时不操作头显。

<a id="headset"></a>
## 真机试玩 · 2026-12-17 晚

用户要求安装后，用 `pico-cli device list --format json` 核对唯一在线真机，型号 B3110，已有 `com.reefworkshop.lumareef`。在 Unity 工程根目录，`$id0` 取已核对的设备 ID，`$apk` 取上面的 142207 文件，`$pkg` 取上述包名。只覆盖安装，不卸载、不清数据。

1. 运行 `pwsh -NoProfile -File Tools/Prelude.ps1 Headset -Device $id0 -Apk $apk -VerifyOnly`，校验真机和文件摘要，复核比赛包检查通过。
2. `pico-cli app install $apk --device $id0 --replace --format json` 返回成功。用 `pico-cli app info $pkg --device $id0 --format json` 返回的 base.apk 路径作为 `$base`，执行 `pico-cli adb shell --device $id0 sha256sum $base`，摘要与上方模拟器同包完全一致。
3. `pico-cli app launch $pkg --device $id0 --format json` 成功。前台活动为 SpatialAdapterPlayerActivity。进程 11200 的 Unity 日志显示 22:26:51 `[FirstLight] Begin 360 / 1.52 / melee / isolated=True`。随后 `Shell → Hatch → Guide → Fight → Guide → Hub`，出现 hand side 0、1 和宠物、球的选中记录 1024、1100。
4. 22:26:50 出现 `DllNotFoundException`，缺少 `PxrPlatform`。本次离线战斗正常推进。日志能确认游戏收到了操作，不能判断每次是否点中玩家想要的对象。左右连续点选、双拼及退出确认的佩戴体验等玩家反馈。
