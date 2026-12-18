# 养条大肥鱼 · LumaReef

<img src="Assets/Reef/Brand/FryAppIcon.png" alt="大肥鱼应用图标" width="144" />

这是《养条大肥鱼》的 Unity 源码仓库：PICO Space Pro 全空间萌宠养成与自动对战原型。新接手先读 [开发目录](docs/README.md)，再按环境 → 构建 → 验收三步操作。任务在 [TODO](docs/TODO.md)，当前为开发测试版。

APK 在 [GitHub Releases](https://github.com/20260320hz/yang-tiao-da-fei-yu/releases) 发布，源码仓库不包含 Library、构建缓存或签名文件。克隆时无需 Git LFS。图标源图在 `Assets/Reef/Brand`，用 `FryAppIcon.Apply` 可重新写入各 Android 图标尺寸。

## 快速试玩 · 2026-12-18

Unity 6 全空间单机游戏。旧名《孵了个离谱》《余光海》，工程名仍是 LumaReef，包名 `com.reefworkshop.lumareef`。练习包不读写正式局。想在电脑上试，打开 `Assets/Scenes/FirstLight.unity`，点播放，点一下 Game 视图。等光卵落定后按空格，后续用鼠标点物品。

本轮新增人格养成、自主生活和中文短句。第一餐及引导结束后收起工具，等她自己探索、玩耍、追小动物或休息；回头邀请时点她，她会优先回应。抚摸、玩耍、喂食、胜负和安慰逐渐改变本局性格。重开会重置，本轮不增加联网聊天或跨日记忆。

声音素材在 `Assets/Reef/Voice`。生成脚本 `Tools/MakeFryVoice.py` 需要联网，游戏播放无需联网。场景重建由 `FryVoiceMaker.Bind` 接回素材；Unity 6.3 批处理入口 `CompanionSuite.Run` 串行验证人格、生活、声音与原新手/手势，`-dailyShots` 可输出行为截图。具体证据与本次安装包状态仍只看主文档 Step 7。

1. **看她扑过来。** 面朝想玩的方向启动。蓝发大肥鱼冲出水花，尾鳍拍满视野，眼前一黑。再睁眼时你躺在海底，她弯腰看你，然后缩回光卵。开场约 10 秒，可跳过。倒地感来自暗场中更换海床高度，玩家始终可以自由转头。
   看系统主页时，摊开手看掌心，等 Home 图标出现后用拇指和食指捏合。游戏不再用空挥、抬掌触发动作。低头、前倾时按钮固定在场景里。光卵、首餐或暂停时背过身久了，跟着三条小鱼回头找她。要换方向，用「暂停 → 重新居中」。
2. **叫醒她，喂第一口。** 轻碰或捏合光卵。没找到摸法就等几秒，示范手会出现。把食指贴近食物，横划换一口，向前推或捏住再松手投喂，也可以远程点按。试着抓住食物，往两侧移动几次，看她追着吃。小动物来捣乱时，碰她解围。想继续喂，等右下角的香蕉出现后点它。
3. **让她学你。** 点鱼叫她靠近，伸出食指，试试左边摸一下，再往右抚过约 8 厘米。停下来，她会照最后两次的方向和节奏歪头、挥手、叫两声。也可以直接点她两次。用返回结束亲近。试试伸出食指，向前戳她的脸，手收回十厘米左右等她皱眉回戳。三秒内再戳一次，停住让她抱抱手指。横着摸和远程点按仍走轻抚。查看她这局是贪吃、撒娇、表演还是害羞。
   第一口误按了返回，点右下的香蕉就能继续喂她。长大后，发饰形状、颜色和摆动节奏由出生基因决定，融合后也能认出原来的她。
4. **进三关。** 第一次投喂和教学结束，收起工具栏，等访客、觅食和近身互动结束。点左前方发光圆盘，依次挑战 GLM 大小姐、OpenAI 大小姐、Claude 大小姐。这三位是本机模拟的对手。自动战斗后用右侧选项继续，赢了晋级，输了或打平就重试，同一关的对手最多减弱三次。输两次后她会记住上场打得最疼的招式，第三次能拆两招，之后每场最多四次。要正面接住，每次费 4 点体力。接住后必须近身打中才能反击，过关后忘掉这名对手的招式。三关全胜后再挑战会开启新一轮。结算看战报不会因为凝视而跳过。点左边实物战利品查看档案，确认「融合战利品」才会改变外形。也可以回家从工具箱里的物种档案补领。未融合的主线奖励按种类存到本局，重新养一只会清掉。本轮的进度独立于天梯。
5. **赛后回应。** 主线结算直接点大肥鱼，赢了击掌，输了安慰她。安慰她后，同关再战开局满能量。即使直接重试，她也会根据上一场实际观察到的招式调整前 9 秒。赢了回家，抬眼看看天上游过的鲸鱼。其他模式的结算还能用食指在她额头的方向横划约 8 厘米。暂停后点退出要再次确认，取消可接着玩。转身后先转回场景方向，点暂停，平视再点「重新居中」。

### 回归测试

请先关闭同一个 Unity 工程，保留未提交的场景工作。编辑器批处理的写法见主文档库 Step 7。每次只跑一条，日志放在工程的 `Logs/`。

- `FryFirstPlay.BakeAndRun -seat 6 -players 3 -visitHome` 重新烘焙场景，模拟眼高、开场旧触摸、按键命中、喂食和首胜。加 `-showFry` 可记录首条路线，在下一次使用同一 seat 前用 `python -B Tools/FirstPlayMovie.py --seat 6` 合成视频。
- `FryFirstPlay.CheckHome -seat 3 -players 3 -visitHome` 不重烘，先测试手势、失焦和固定定位，再看山谷、水下与云岛的巡游。胜负由对战决定。
- `FryCampaignReview.Run -campaignSeeds 8246,8565 -campaignCycles 2 -campaign72 -comfort` 真实演算两轮三关，交替测试直接融合和回家补领。去掉 `-comfort` 测试不安慰就重试。加 `-campaignShots` 输出关键截图。用 `-campaignRealtime` 按钟表时间模拟，耗时更长。报告在 `Logs/FryCampaign/<UTC>/matches.tsv`。编辑器脚本开销不能当成头显帧率。
- `python -B Tools/CheckSpatialLabels.py $apk --require-school` 检查安装包内发饰、表情、实物领奖、提示、角色、场景与点击体。真机还需佩戴走一遍看掌心、回系统、重新进入和原地操作。

在工程根目录用 PowerShell 7 运行下列命令。先关掉本工程的 Unity 窗口。Hands 在编辑器里分别模拟 30 分钟的等开蛋和暂停界面，检查手势、转头、俯身、系统失焦、按钮位置和点击范围。它不连接头显。Home 不保存场景，Arrival 带 Bake 会重烘，请先检查场景改动。Campaign 加速跑，换成 Endurance 会按实际时间推进。AllMeals 按种子除以 6 的余数决定首餐，下面六个种子各吃一种。测试经由食物滑动识别、目标命中和脚本释放，不能代表头显上的手势识别率。报告仅比较样本，各组基因也有区别。

```powershell
pwsh -NoProfile -File Tools/ReviewFry.ps1 -Check Hands
pwsh -NoProfile -File Tools/ReviewFry.ps1 -Check Home
pwsh -NoProfile -File Tools/ReviewFry.ps1 -Check Arrival -Bake
pwsh -NoProfile -File Tools/ReviewFry.ps1 -Check Campaign -AllMeals -Comfort -Cycles 2 -Seeds 8246,8565,8884,9203,9522,9841
```

想复测卡关，运行下面这组命令。相同的九个种子分别吃六种食物、各打两轮。拿到的奖励会轮流当场融合或先收起来。用体力拆招与安慰充能仅在当前主线重试中生效。`VerifyTides` 不会打开场景窗口，重点检查格挡成本、物理和技能命中。

```powershell
pwsh -NoProfile -File Tools/ReviewFry.ps1 -Check Campaign -PairMeals -Cycles 2 -Seeds 26110,29938,16540,8246,8565,8884,9203,9522,9841 -Comfort
pwsh -NoProfile -File Tools/VerifyTides.ps1
```

安装只对已确认的目标执行。先把本次 APK 路径存进 `$apk`、设备编号存进 `$headset`。执行 `pwsh -NoProfile -File Tools/Prelude.ps1 Headset -Device $headset -Apk $apk -CheckInstalled` 仅读取设备上的安装包校验值，不安装或打开。模拟器用 Emulator。正常安装会先核对文件再启动，安装命令回执异常但设备上已是同一包时会警告。校验失败会停下，不卸载、不清数据。

### 再玩一局

- 想直接试双拼，在第一次喂食前点返回 → 万物投喂 → 双拼孵化。点键盘再点香蕉。重复点第一件可以撤回，吃下前点返回可以取消。
- 进物种档案试「失控一次」。黑市里用两张新手票签「牛顿下班」和「永动陀螺」。撕约不退票，完成一场战斗补一张。
- 挑想收集的部件，获胜后领取基因 → 融合战利品。档案左侧能转身试穿，确认后才换主基因。落败也能查看战报和称号。点「改个结局」看她捣乱，真实赛果不变。
- 点「就养它」保留当前阶段。点「看真身」，等她缩小，点她或用食指戳她，再点「冲出云层」。

### 造型与成长

普通成长会保留大肥鱼的蓝发、短腿和五官。第一口改变耳鳍、发梢或尾巴，后续投喂、基因和战利品会影响胖瘦、鳍宽、发尾与外接部件。失控或化为星灰可以切换到特殊形态。

模型和 2K 贴图已进工程，运行游戏不用登录 Meshy。用 `Luma.ReefMaker.Portrait` 渲染完整贴图，`python -B Tools/ExportFry.py` 导出拆件版。建模和再导入见主文档库 `docs/reference/companion-showcase.md`。水下布景、尾鳍和水花由 `Assets/Editor/FryIntroMaker.cs` 烘焙，镜头节奏在 `Assets/Reef/FirstLight.cs`。

### 回归测试

**本机已验证的入口**　Unity 6000.3.30f1，目标 Android。先关闭这个工程的编辑器，再从工程根目录运行。该命令会重烘场景内的教学、三关和片头资源并保存场景，运行前请保存工作。日志另起文件，保留上轮证据。这里只做编辑器测试，不安装应用。

```powershell
Set-Location 'D:/PICO/UnityProjects/LumaReef'
$unity = 'D:/PICO/UnityEditors/6000.3.30f1/Editor/Unity.exe'
& $unity -batchmode -quit -projectPath (Get-Location).Path -buildTarget Android -executeMethod ArrivalReview.TrialSuite -routes 8 -encore -salutes -logFile "$PWD/Logs/FryTrialRepeat.log" | Out-Host
Select-String -Path Logs/FryTrialRepeat.log -Pattern 'ArrivalTest PASS|FryGrip PASS|FryQuest.*PASS|RangeTest greeting PASS|RangeTest Showcase regression PASS|Exiting batchmode successfully'
```

`Logs/FryRound5.log` 已记录六条新手路线、抓取与丢手、四种性格、三关胜负与重试、30 种双拼顺序、55 场变异对战、三种栖息地摸头与赛后回应、8 条整局路线通过。验收时查看最后的成功退出行，并检查中途有没有异常。截图在 `Logs/Arrival/`、`Logs/OpenHabitat/`，后续复跑会更新这些图片。

**互动回归**　`PokeReview.Run` 检查悬停、横摸、连续戳脸、主动撤指和失去跟踪。增加 `-pokeMovie` 可在 `Logs/Poke` 输出 30 帧每秒的调试帧，橙点模拟指尖。另有 `DeskPoseReview.Run` 核对坐姿和交互位置，`CombatPoseReview.Run` 核对 12 组代表姿势和鞋底，`ShowcaseTour.Run -routes 8` 覆盖多条路线的左右眼拾取。

**验证边界**　第 5 轮包含倒地镜头和尾鳍调整。用 `python -B Tools/CheckSpatialLabels.py $apk --require-poke` 核验眉毛、主线入口碰撞体、文字图集和海底演出资源。编辑器回归使用模拟动作，实际视野、贴脸距离、手势识别与退出仍要用本轮新包分别在模拟器和头显复测。

### 单项工具

- `ArrivalReview.FishAndCheck` 烘焙已导入的 Meshy 鱼苗并跑六条手势路线。`ArrivalReview.Suite` 另跑旧版回归。`python Tools/FirstSteps.py` 和 `python Tools/Crest.py` 分别生成提示、新标题，提示内容变化后运行 `ArrivalReview.BakeAndCheck`。
- `Tools/FryMeshy.py check --video <源视频>` 用 Python 启动，提取 13.5 秒正面帧并检查请求。检查不上传图。按主项目 AGENTS.md，开发所需的已有积分可直接使用，不含充值或购买。已提交时只运行 `python -B Tools/FryMeshy.py resume`。原图、凭据、临时任务和下载文件都不提交。
- `JournalReview.Verify` 重新生成模型和交互，再测 30 种双拼顺序、取消、战斗、回放与快照。改字先运行 `python Tools/Bazaar.py`。
- `SkyReview.Valley -encore -wildcasts` 重新烘焙山谷与浮岛。只验证时用 `SkyReview.Run -encore -wildcasts`。在 `Logs/Parade` 看 11 张 horizon 图。既测投影，也对比显示和隐藏角色时的像素。
- `ShowcaseTour.Regression -routes 18 -encore` 跑核心流程，结果在 `Logs/Showcase`。附加 `-tradeCheck -blocks 1 -cohort 17` 做双方换边的合约与部件对照，结果在 `Logs/League/trades17.csv`。小样本只用于发现异常。


## 历史试玩记录 · 2026-12-16

以下保留当时的功能与调试入口。当前首次进入自动教投喂，开场与对手选择以页首为准。

旧版点光卵后选「直接培育」。不想等就按「就养它」，这颗蛋可以打擂、被摸和自由探索。按「接着长大」恢复喂养。六段正常培养当时约一分半钟，取决于实际操作，不含暂停、探索和三场试战。地点按每段中实际喂过的光种统计，尝试在不同地图追高、贴地、横向追逐。中途也可以停住。成熟后「变小一岁」可以乘着原有本领回到蛋，「长回来」恢复。点「化成星灰」得到可逆的灰烬形态。返回菜单能重新培育，需确认。

点「看真身」，等它缩小，用食指朝它戳一下，或直接远程点它。小不点翻个跟头，落到几米外，长成一只大得能遮天空的伙伴。再点一次收回，点「回到身边」退出。暂停、返回、手部短时丢失和不便抬手都有对应处理。头显视角保持自由。变化仅供玩耍，战斗体重和基因不受影响。

- `SkyThrow.cs` 用原有角色、手追踪和空间点按，`CircusMaker.cs` 预烘焙六组星轨。只复核此玩法可运行 `SkyReview.Run`，追加 `-procession` 导出四组 Unity 画面到 `Logs/Parade`。点按用松手前命中的面板纠正过早读到的宠物，战斗中按前排体型显示后排特写。六组冷暖和明暗方案仍由身份与经历决定。
点伙伴叫到眼前，或先点「就养它」，再按「接太阳」。用任意一只手的食指迎球，也可以直接点它。没接住时小太阳会在前面等你。每成功三次就有一颗跟班太阳跟着逛栖息地，最多三颗。每一颗新蛋都能重玩。当前练习局结束后清空，天梯不会加数值。

想看它一口长歪，点半空带光圈的奇物。每处轮流出现三种。草地可试墨镜香蕉，海底可以把一座小岛喂进去，天空能遇到电视。第一次喂奇物会立即破壳，点「就养它」保留这个样子。后面每段只吃一次奇物，搭配普通金果可以改变成长偏好。吃到一半点「返回」可取消。

在「看真身」里点小伙伴或伸食指向前戳。巨大化以后，点应援让六个小跟班一起跳。第三下翻跟头，点主角收回，点返回退出。演出期间不会消耗培养时间，断开手追踪后重新出现也不会直接触发。

- `Encore.cs` 处理起跳与手部轨迹，`SkyThrow.cs` 按当前部件估算出场距离。重做用 `python Tools/Era.py` 和 `SkyReview.Refresh -encore -procession`。检查 528 个造型用 `SkyReview.Run -tourCasts`，输出 `Logs/Parade/fit.csv`。图案和 11 组跟班在 `ThunderMaker.cs` 中烘焙，演出不改变角色战斗体积。
- `Strays.cs` 负责觅食、吞咽与破壳，`FindsMaker.cs` 构造九个独立可点物件。重做时先执行 `python Tools/Era.py`，再运行 `FindsReview.Remake -findMovie`。验收使用 `FindsReview.Run -realFinds`，输出 72 条记录到 `Logs/Strays/wild.csv`。点按与暂停用脚本触发，时间跟随电脑实时时钟。
- `SunPhysics.cs` 在独立的 PhysX 物理空间中按每秒 90 次做抛物线运动与接触查询。美术和打招呼共用图集，改造型时执行 `python Tools/Era.py` 后用 `SunReview.Remake`。单独测接球使用 `SunReview.Run`，追加 `-sunSoak` 跑三地图共 33 回连续渲染，输出 `Logs/Solar/catch.csv`。手部坐标由脚本提供。
- `Nursery.cs` 为每颗新蛋安排七位本地陪练，按伙伴身份排出不同造型，避开当前外形。重新打开同一页不会重新抽签。教学对手、单机天梯、导入快照和真正的再战仍用原有规则。用 `RosterReview.Run -rivalTour -nographics` 抽 4,608 组并跑首战双向对照。冲撞解说和结尾战报只引用已经发生的事，换文案后运行 `python Tools/Calls.py`，再用 `CarnivalLeague.Remake` 更新场景。
- 结算演出见 `Homecoming.cs`。修改时执行 `python Tools/Era.py` 与 `python Tools/Resonance.py`，用 `CarnivalLeague.Reunion -salutes` 重建互动和测试 11 场。全配对检查在 `CarnivalLeague.Spectate` 加 `-stands -season 1 -salutes`。用 `EraReview.Verify` 复查漫游中直接切换玩法。
- `Festival.cs` 让观众跟着真实命中起哄。青色星标标出自己的伙伴，地环分别标出双方，蛋靠滚动和震荡还击。新生潜力随真实培养进度和属性增长消退，回到幼年不会重复获得。
- 用 `CarnivalLeague.Spectate -stands -season 1` 检查 11 种身体互换站位的 110 场对战。`CarnivalLeague.Sweep -grandPrix -nographics` 跑快速数值测试。运行 `python Tools/CarnivalReport.py Logs/League/grandstand1-native.csv` 看近战、战局反转和遮挡，`BodyLeague.Run -everyAge -deep -nographics` 另测各阶段。
- `Genome.cs` 写 63 字节 P3 快照，仍读 32 和 48 字节。独立身份、六段记忆、显示年龄都可还原。新旧头显端的双向兼容不作承诺。练习包不保存进度。
- `LifePlan.cs` 组合体型和配色。`LifeRig.cs` 在预烘焙的网格之间切换，运行时为每只伙伴上色。足、翼、头和尾仍连着实际骨架，装饰臂只跟随动作。一般不需要重新烘焙。
- 修改造型后，先运行 `python Tools/Era.py`。使用下方 Unity 命令，去掉 `-nographics` 并换成 `-executeMethod LifeReview.Cast -pilot 5 -relay 4 -bond`。它重建模型、验证外观分布与往返、拍摄 `Logs/Lineup`、跑锁龄和星灰四场战斗、核对回放、访客和手势，再跑四局。只验收可用 `EraReview.Verify`。保留实时脚本对比的 `-realJourney` 参数，另加 `-habitats` 在养成中实际切换地图，输出在 `Logs/Tideway编号`。

## 开放栖息地与回应

伙伴自己跑走后，仍能直接点「就养它」「看真身」或已解锁的「接太阳」，它会回来接着做这件事。停手满足条件约 17 秒后才自动出去玩，约 8 秒后自己回来。主动点「自由探索」可一直玩。战斗结束后试试左侧的「击个掌」或「抱一下」，不会更改赛果、基因或精彩回放。

在培养界面点左边切换溪谷、海底、天空。点右边「自由探索」后可以转身找伙伴。「叫它回来」恢复追光。点伙伴本身会靠近，伸手摸或再点一下它会歪头回应。间隔约三分之一秒到一秒半再摸一次，听它用两声学你的节奏。点「去玩吧」或稍等，回到之前的位置。没有强制好感度刷分。近身和漫游期间培养事件暂停，暂停键仍保留。

场景位置在 `Assets/Scenes/FirstLight.unity`。已有烘焙模型，平时直接运行。改动文字、声音或建模后，按需运行 `python Tools/Garden.py`、`python Tools/CompanionSound.py`，用下文 Unity 命令的 `-executeMethod GreetingReview.Remake` 重烘地图与打招呼模型。去掉 `-nographics`。只想复查可用 `GreetingReview.Run` 或 `RangeReview.Run`，查看 `Logs/OpenHabitat`。全流程回归用 `GreetingReview.Sweep -pilot 5 -relay 4 -bond`，追加 `-realJourney` 跑实际时长。每次成长都尝试一次两拍互动，结果看 `Logs/FastFriends5` 至 `Logs/FastFriends8` 和四行 `echoes=6`。仅模拟输入，眼手点击、距离和声音还需头显体验。


**历史流程 · 2026-12-14**　当时的 15 秒开场和小潮试战二选一已被页首的 10 秒开场与首餐教学替代。旧版截图和测试时长仅供对照。

- 点选金色光种让幼体追过去，或用指尖引导白色光圈。它会自己模仿刚才学的动作约 13 秒，再等你教下一次。贴地走有利于长甲，抬高手让它跳起来能发展翅膀。中间高度的追逐会积累脉冲。看前沿六颗珠子和上方三项变化。暂停时不会生长。
- 共鸣潮期间，伙伴可能在吃到光种后拉出星线。顺着线再追两颗，星光会在它身边展开，这一段少练 5 秒。每段最多一次。没赶上也能正常长大。两只手一起入镜时用移动的那只引导，想换手就先停一下。
- 下方「立即试战」可以随时开打。试战后会变成「再战老对手」。双方只根据刚打完的动作调整前九秒的走位与选招，这份记忆仅在本次游戏内保留，不带到天梯。也能选对手，点「就养它」或完成六次蜕变后可以进单机天梯。成熟后光种消失，左右移动食指或按住鼠标横拖能转动伙伴，移回中间就看正面。结算点「精彩回放」，两张卡时在卡片之间，三张卡时在右侧暂停键下方。可以转动视角或重播。回到培养台继续。
- 左侧返回，右侧暂停，点按或朝向按钮捏合。普通卡片仍支持停留。退出、放弃比赛或重新培育需要再确认。退出体验包会丢失本次进度。
- 运行 `Tools/VerifyTides.ps1` 检查物理、体力和快照，可加 `-Quick`。3,072 套配方，每只最多携带 48 招。未接线上排名。

## 路过的访客

第一次蜕变之后，留意跳出的邀请。跟上小鲸、在红圈落雷前躲开、跑过三朵花，或在小鲸经过时追到两颗光种。成功后分别能学到闪避残影、闪避恢复能量、开场更多能量或开场防守。第二次有变化，例如跑过两侧花苞后要向上跳，用高处的光种引导。错过后可以继续成长。暂停或临时试战都不会消耗事件时间。场景照片见 `Logs/GuestPlay-1-66.jpg` 到 `Logs/GuestPlay-4-66.jpg`。

使用下方同一条编辑器命令时，去掉 `-nographics` 并把入口换成 `VerifyVisitors.Suite`，可复查四种遭遇、存档恢复、回放和培养流程。只改文案运行 `python Tools/Arrival.py`。新建缺失的访客节点用 `VerifyVisitors.Bake`，该入口会保存场景。

## 复测不同操作节奏

先关掉本工程的 Unity 窗口。在工程根目录的 PowerShell 7 运行下方命令。脚本默认在 Unity 中加速测五种玩法，含三次自动试战，不使用正式存档。看日志的 `Journey pilot=` 行及 `Logs/Journey0` 到 `Logs/Journey4` 中的 `trace.csv`。去掉 `-nographics` 并在参数最后加入 `-realJourney -pilot 4` 可按实际时间走一局并保存游戏画面。每次会覆盖同一编号的记录。

```powershell
$editor='D:/PICO/UnityEditors/6000.3.30f1/Editor/Unity.exe'
$argsList='-batchmode -nographics -quit -projectPath D:/PICO/UnityProjects/LumaReef -buildTarget Android -executeMethod GardenJourneys.Run -logFile Logs/JourneyCheck.log'
Start-Process -WindowStyle Hidden -FilePath $editor -ArgumentList $argsList -Wait
Select-String -Path Logs/JourneyCheck.log -Pattern 'Journey pilot=|Exception:|error CS'
```

要连跑四局，删掉上方参数中的 `-nographics` 并追加 `-realJourney -pilot 5 -relay 4`。会依次模拟贴地引导、向上引导、间歇点击和追随事件提示。每局换种子。按实时时钟驱动 Unity 相机，脚本替代手指，不能代替真机手感或帧率测试。正常情况下每局都有 `molts=6`、`spar=3` 和不超过 2048 的 `bytes`。看每个编号的 `scene-*.jpg` 和同目录记录。仅用本次日志判断是否跑完，重复编号的文件夹可能有旧截图。

### 用同一颗卵比较四种养法

先关闭编辑器。在工程根目录按顺序运行下面的命令。约一分钟后打开 `Logs/Tide-Four.mp4`，四个角都是游戏内成体模型。录像使用同一颗卵的初始快照，依次模拟低位、高位、点按与应对事件。只在录制转身时隐藏按钮。字幕从对应局的实际结果读取。固定起始基因仍会有不同的战斗经历和天气，因此适合演示，不能当作严格的属性因果实验。

```powershell
$editor='D:/PICO/UnityEditors/6000.3.30f1/Editor/Unity.exe'
$flags='-batchmode -quit -projectPath D:/PICO/UnityProjects/LumaReef -buildTarget Android -executeMethod GardenJourneys.Run -lineage -pilot 5 -relay 4 -logFile Logs/LineageFour.log'
$run=Start-Process -WindowStyle Hidden -FilePath $editor -ArgumentList $flags -Wait -PassThru
if ($run.ExitCode) { throw 'Check Logs/LineageFour.log' }
python Tools/CompareTides.py
```

## 对战和声音

- 战斗中地面会提示蓄力方向，碰撞发生后才会有碎光。持续遮挡时在场边显示后方伙伴，主视角不动。结算可看慢动作回放，沙盘自动选角，点「转动视角」切换。
- 上方 Unity 命令将入口换成 `VerifyRivals.Run` 测试相同初始条件下的记忆差异。末尾加 `-longRivals` 测 480 组，每组首局、有记忆和无记忆两局重赛。查看日志的 `RivalCheck PASS`。
- `python Tools/SeaScore.py` 重新生成两分钟培养曲、40 秒战斗曲和六个交互音效。重建原有全部文字时 `Tools/LabType.py` 也会调用它。更新培养提示或访客分别运行 `python Tools/Garden.py` 与 `python Tools/Arrival.py`。
- 关闭工程运行 `pwsh -NoProfile -File Tools/BuildShoal.ps1 -Practice -Capture`，完成后运行 `pwsh -NoProfile -File Tools/PreviewPrelude.ps1 -EncodeOnly`，看 `Logs/Passage.mp4`。核对护送或躲雷等遭遇、第二战和转动回放。电脑录像按实际事件重混音效，声音与实机可能有差异。

## 在电脑上看

Unity Hub 打开本工程，用 Unity 6000.3.30f1 播放 `Assets/Scenes/FirstLight.unity`。点一下 Game 视图获得焦点。光卵出现后按一次空格。选项出现时按 1 选左、2 选右、3 选中间，在培养台按住鼠标左键移动引导光圈，T 试战，P 暂停，Esc 返回。PICO Spatial Adapter 使用 Unconstrained 全空间模式，头部朝向由玩家控制。

历史录像可在主文档库打开 `artifacts/step-7/Tide-Highlights.mp4` 看 48 秒剪辑，`Tide-Full.mp4` 看两分钟流程，含引导、光种、落雷、两场对战与回放。两段都是电脑录制，培养阶段有压缩。

## 打包和复测

用 Windows 上的 PowerShell 7，在 Unity 工程根目录执行。**编辑器已关闭时**可以用下面的批处理。检查通关逻辑、全空间模式与声音监听器后，输出新的 Shoal 安装包及 SHA-256 文件。重做场地贴图用 `python Tools/Forum.py`，改了界面字样先运行 `python Tools/Resonance.py`（依赖 Pillow 和微软雅黑），改生成器则在构建命令追加 `-Rebuild` 重建场景。仅在需要重新导出画面时加 `-Capture`，再执行编码命令。检查和构建本身不会操作任何设备。

```powershell
pwsh -NoProfile -File Tools/VerifyTides.ps1
pwsh -NoProfile -File Tools/BuildShoal.ps1 -Practice -Capture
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
pwsh -NoProfile -File Tools/Prelude.ps1 Emulator -Device emulator-5554 -Apk 'Builds/Android/Practice-实际时间戳.apk'
```

应用名《养条大肥鱼》，包名 `com.reefworkshop.lumareef`。头显安装将更新同包名应用并切换到独占空间，先确认设备和时机。进入系统菜单后若画面停住，回到应用再试。开发包的性能不代表发布版。

用 `python Tools/CheckSpatialLabels.py Builds/Android/Practice-实际时间戳.apk --require-showcase` 检查比赛版。它包含 `--require-range` 的基础检查，另查配方、计分数字、档案、物件、特效与战利品。旧版可单独用 `--require-range`。再用模拟器检查按键、回放和暂停的实际位置。

## 游戏源码和复现

- `Assets/Editor/ForumMaker.cs` 与 `AnatomyMaker.cs` 烘焙斗兽场和部件。修改解说后先运行 `python Tools/Calls.py` 生成文字图集（Pillow、微软雅黑），再让 Unity 导入。每方 16 条的行序对应 `MatchDispatch.cs`。
- `Assets/Reef/Anatomy.cs` 决定身体结构，`OrganDynamics.cs` 管刚体关节、触地、翼力和尾部，`AnatomyChecks.cs` 检查负载、换腿、换边和胜负。`Assets/Reef/PhysXArena.cs` 在独立 Unity 物理场景中使用 PhysX 刚体、复合碰撞体、接触冲量和球形查询。`CurrentPhysics.cs` 只留步态、场地尺寸和招式节奏。`GroundView.cs` 根据脚掌反求膝盖并更新场上姿态。`Assets/Editor/VerifyArena.cs` 和 `CurrentChecks.cs` 检查斜坡、偏撞、越界、起手、步态、存档及技能，输出 `Logs/PhysXChecks.log`。`Assets/Editor/VerifyTouchPaths.cs` 另查实际场景中的脚和小腿。

- 培养流程、存档和天梯在 `Assets/Reef/Nursery.cs`，培养在 `TideGarden.cs`、导航在 `GardenControls.cs`、回放在 `GardenReplay.cs`，招式与克制在 `TideArts.cs`，三维运动和碰撞在 `PhysXArena.cs`。外观与战斗反馈看 `ResonanceView.cs`，场景烘焙看 `Assets/Editor/ResonanceMaker.cs`。

- `Assets/Reef/FirstLight.cs` 处理开场，`TouchPaths.cs` 统一处理轻触、捏合与停留，`Passage.cs` 控制孵化、培育、挑战和结算，`Genome.cs` 写入 63 或 67 字节快照，兼容 32 和 48 字节旧格式，`TideDuel.cs` 每秒推进 60 步，双方自主判断距离与来袭方向，按三维轨迹判断脉冲或冲刺是否命中，至多 32 秒。预设与离线快照均在本地结算，未接线上服务。
- 最高连胜刷新时写入应用数据目录 `best.pt`。要让另一份存档挑战它，复制为对方应用数据目录的 `challenger.pt`，重新开始，选择“外来回声”。同版本须通过校验和及属性检查。普通的游戏测试不需要这个文件。
- `Assets/Editor/FirstLightMaker.cs`、`VoyageMaker.cs` 和 `MorphMaker.cs` 烘焙全空间模型、材质与文字。初次运行无需再生成。修改后确保 FirstLight 已保存，退出播放，由 Unity CLI 调用 `Luma.ReefMaker.InstallCrest()`，检查后保存。仅在需要彻底重建时调用 `MakePrelude()`，它会用旧模板覆盖场景。旧的 Reef 窗口实验只作为模板，构建只启用 FirstLight。
- 在工程根目录用 PowerShell 7 执行 `pwsh -NoProfile -File Tools/VerifyTides.ps1`，验证 256 级体型字段往返、旧快照迁移、损坏数据拒绝、对战及招式。该测试会在 Unity 中建立独立物理场景。
- 播放时先不要碰卵，另开 PowerShell 7，运行 `pwsh -NoProfile -File Tools/PreviewPrelude.ps1`。它逐帧调用游戏逻辑与相机，在 `Logs/Prologue/` 生成过程帧和事件清单，按事件重混声音，最终输出 `Logs/Passage.mp4`。随机培育会影响时长。结束后退出播放。此预览不写最佳纪录，不验证手势。

## 历史素材 · 15 秒开场与画面生成

下列样片生成脚本会覆盖素材，仅在独立副本中复现。当前游戏的开场直接在全空间中渲染，使用页首回归入口验证。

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

## 历史素材 · 星鲸模型与电影版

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
