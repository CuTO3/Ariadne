# SavingController

Windows 游戏存档管理器。选择游戏和槽位后，中间显示可自定义的存档字段，右侧列出该槽位的备份。支持备份备注、定时备份和恢复前备份。内置 UNDERTALE、DELTARUNE、Blasphemous、Celeste、Hollow Knight、Stardew Valley、Noita、Hollow Knight: Silksong、Slay the Spire、Slay the Spire 2（原版与 Mod 版）和 Cultist Simulator 的 Windows 本地存档适配。

## 构建与运行

在装有 64 位 .NET Framework 4.8 的 Windows 上，从项目根目录打开 PowerShell 并运行：

```powershell
.\ops\deploy\build.ps1
.\SavingController.exe
```

构建会把应用图标和界面资源嵌入根目录的 EXE。游戏图标从本机游戏安装目录读取。运行目录需要可写。发布时可将构建出的 EXE 作为 GitHub Release 附件。

## 目录结构

| 目录 | 职责 |
| --- | --- |
| `src/` | C# 源码与 WPF XAML 布局。Core 管路径与状态模型；UI 管界面；Discovery 管游戏与槽位发现；Parsing 管存档解析；Backups 管备份和恢复。 |
| `assets/` | 随 EXE 打包的静态资源：`icons/` 应用图标、`images/` 背景与贴图、`journal/` 图鉴素材、`maps/` 地图数据与许可证。 |
| `ops/deploy/` | Windows 构建入口与嵌入资源清单，构建产物可作为 GitHub Release 附件。 |
| `ops/validation/` | 校验源码目录和嵌入资源。构建前自动运行，也可单独执行 `.\ops\validation\check-layout.ps1`。 |
| `ops/assets/` | 可选的本机地图素材下载脚本 `get-silksong-art.ps1`，不参与打包。 |
| `data/` | 玩家备份（运行后按需创建）：`data/<游戏>/slot01/backup_<时间>/`。 |
| `var/` | 随运行变化的本机文件（按需创建）：`config/` 保存设置，`data/` 保存窗口状态和地图笔记，`cache/` 保存可重新下载的地图素材。 |

新增游戏时，在 Discovery 注册预设和槽位规则，在 Parsing 实现字段解析；备份层使用槽位规则确定读写范围。新增嵌入资源时，在 `ops/deploy/resources.json` 登记路径和资源名。

## 本机数据

- `src/Core/AppPaths.cs` 统一定义路径。路径相对 EXE 所在目录，不依赖从哪个目录启动。
- 更新时保留原有 `data/` 和 `var/`；只提交配置样例。旧版散落在 `var/` 下的设置按原规则兼容，已安装的 `var/SilksongArt/` 继续原地使用。
- 旧地图笔记首次读取时从 `%LOCALAPPDATA%\SavingControllerMaps` 复制到 `var/data/map-marks/`；不删除旧文件，也不覆盖已有的新文件。
- 恢复存档前请退出游戏。自动备份在管理器运行期间生效。

## 蔚蓝（Celeste，Windows Steam 原版）

- 在已知 Steam 库中查找 `steamapps\common\Celeste\Saves`，优先选择有存档目录的库。找不到时不会创建游戏目录，可在游戏设置中手动选择本机相同结构的 `Saves` 目录。自动备份默认关闭。操作前请退出游戏。
- 槽位 1、2、3 分别对应 `0.celeste`、`1.celeste`、`2.celeste`。只处理存在的非空主档，逐槽进行普通或 ZIP 备份，按槽位名及 SHA-256 校验后恢复。不会覆盖其他槽位、全局 `settings.celeste`、`debug.celeste` 或游戏的 `Backups` 目录。
- 不支持 Microsoft Store / Game Pass WGS、其他平台、Everest 或其他 Mod。发现同槽 `N-mod*.celeste` 会跳过该槽，包括 `N-modsavedata.celeste`、`N-modsave-*.celeste` 和 `N-modsession-*.celeste`。没有这些文件不保证是原版。主档按字节处理，不解析游戏内容，不支持拖入导入或重建已删除的主档。
- 依据：[Ludusavi 的 Windows / Steam 路径及配置分类](https://github.com/mtkennerly/ludusavi-manifest/blob/715e30f2ebf932fd2c63135fa4c429144c4a512b/data/manifest.yaml#L127651-L127723)、[Everest 槽位编号](https://github.com/EverestAPI/Everest/blob/38f95b776049b10f12e24dad2c06504cd5eab26a/Celeste.Mod.mm/Patches/OuiFileSelect.cs#L42-L67)、[Mod 文件与调试档名](https://github.com/EverestAPI/Everest/blob/38f95b776049b10f12e24dad2c06504cd5eab26a/Celeste.Mod.mm/Patches/SaveData.cs#L331-L384)。PowerShell 7 脚本 `ops/validation/check-celeste.ps1` 仅使用临时模拟库和合成文件，未实测 Windows 游戏。

## 初代空洞骑士（Hollow Knight）

- 只支持 Windows 本机 [Team Cherry 官方目录](https://www.hollowknight.com/help) `%USERPROFILE%\AppData\LocalLow\Team Cherry\Hollow Knight` 的原版主档。请先退出游戏，自动备份默认关闭。
- 只显示当前存在、非空且名称严格为 `user1.dat` 至 `user4.dat` 的文件（[槽位依据](https://github.com/ArixAR/hollow-sync/blob/fbc6ba064f9f584b8b56e7a89fca73490915ee9f/src-tauri/src/save_manager.rs#L137)）。不读写相邻槽位、`.bak*` 文件或其他附属文件；检测到对应 [`userN.modded.json`](https://github.com/hk-modding/api/blob/2df238a0c188b6c0c55b2c5b3ea074f876a47aa3/Assembly-CSharp/Patches/GameManager.cs#L45) 时跳过该槽位。不能据此排除所有 Mod。
- 存档信息和地图只读解析当前主档或指定备份。地图按场景显示到访、绘制与幼虫救援记录，救援地点数与幼虫总数分开统计。重生标记指向对应房间或入口，位置为估算值。
- 首次打开地图会下载 [Hollow Knight Wiki 高清底图](https://hollowknight.wiki/w/File:Clean_map_updated.png)，校验 SHA-256 后缓存到 `var/cache/Hallownest/world.png`。区域名使用英文，可用中文、英文或房间编号搜索。房间和点位坐标来自本机原版地图数据，见 `assets/maps/Hallownest.tsv`。
- 备份保留原始字节，解析失败不影响备份。普通备份和独立 ZIP 均在备份目录中保存槽位名与 SHA-256 校验文件，恢复时必须匹配。不能跨槽位、跨游戏、拖入导入或重建已删除的主档；不支持 Mod、网络位置或其他平台，非标准布局可用自定义游戏单独管理。
- PowerShell 7 脚本 `ops/validation/check-hollow-knight.ps1` 和 `ops/validation/check-save-zip.ps1` 仅使用合成文件，不读取真实存档。已做离线验证，未在 Windows 游戏实机上测试。

## 星露谷物语（Stardew Valley）

- 默认读取 Windows 的 `%APPDATA%\StardewValley\Saves`，可把存档位置改为其他 **Saves 根目录**。自动备份默认关闭。请先退出游戏。
- 每个农场单独一个槽位，按角色存档目录名（如 `Robin_123456`）区分，不把角色名当成农场名。只识别根目录下同时有非空同名主档和 `SaveGameInfo` 的常规目录。跳过临时目录、含链接或配对不完整的目录，不判断 XML 内容是否有效。
- 完整备份和恢复所选目录，保留其中的 `_old` 和附加文件，不碰其他农场。恢复前先备份当前完整存档。原目录已移走时，可从该槽位已有的备份恢复；不覆盖残缺存档，也不支持拖入合并。历史位于 `data/Stardew Valley/farm-<目录名>/`（若自定义游戏已占用该目录，使用独立编号）。
- [官方存档说明](https://www.stardewvalley.net/missing-corrupt-save-file-troubleshooting-guide/)。运行 PowerShell 7 脚本 `ops/validation/check-stardew.ps1` 可用临时合成存档离线验证；尚未在 Windows 游戏实机上测试。

## 自定义游戏

在「添加游戏」里选择存档位置。单槽位模式保存选中的文件或整个文件夹。多槽位模式把所选目录的直接子文件或子目录分别作为槽位。输入名称规则（如 `*.sav` 或 `slot*`），点击预览，再勾选要管理的项目。可以多次预览不同规则，最后一起保存。后续新增的存档可以在「设置」里再次预览并勾选。

每个已选项目独立保留历史和备注。已配置的文件被移走后，仍可从其备份恢复。自定义槽位显示路径、类型和修改时间，单文件还显示字节数。

## 配置与资源

静态图片、图标、图鉴和地图放在 `assets/`。WPF 布局与代码保留在 `src/UI/`。

`var/config/src/` 镜像源码目录。每个配置模块的样例为 `<模块>_config.example.<扩展名>`，去掉 `.example` 即为本地配置。程序按需创建配置，不会加载样例。旧配置按 `var/config/`、`var/` 的顺序查找并复制，原文件保留。玩家存档和个性化设置不提交到 Git。

- `src/Discovery/Game.cs` 对应 `var/config/src/Discovery/Game_config.xml`，保存游戏列表、备份规则及导出偏好。
- `src/Core/ShortcutBindings.cs` 对应 `var/config/src/Core/ShortcutBindings_config.txt`，保存窗口快捷键。
- `src/UI/Settings/BackgroundOptions.cs` 对应 `var/config/src/UI/Settings/BackgroundOptions_config.txt`，保存磨砂、模糊与亮度参数。

双击备份选择「导出备份」，在目标目录生成独立 ZIP 或源文件文件夹。可在「设置 → 储存 → 导出格式」切换。导出只包含游戏文件。若需要保留备注、校验信息和库内恢复功能，可对去重备份使用「库内另存 ZIP」。

## 空洞骑士探索清单

从存档信息或备份菜单打开清单，可查看幼虫、完成度、全收集、猎人日志和交互地图。游戏记录与逐项核算分开展示，神居模式的预设进度可能与实际标记不同。猎人日志显示存档中的剩余研究次数，详情中可点击已匹配到地图的房间。计分规则和拾取标记参考 [Hollow Knight Save Completion Analyzer](https://github.com/ReznoRMichael/hollow-knight-completion-check)。

图鉴插图、中英描述和护符图标按需从本机游戏导入。将路径换成游戏安装目录，在仓库根目录执行下列命令，然后重启程序。

```powershell
python -m pip install UnityPy==1.25.4 pycryptodome
python ops/import-hallownest.py "F:\SteamLibrary\steamapps\common\Hollow Knight"
```

生成的 `var/cache/Hallownest` 仅保留在本机。没有缓存时仍可使用清单、进度和地图。

## 其他游戏的探索清单

在「存档信息 → 探索清单」查看当前进度，或双击历史备份选择「备份清单」。切换槽位和备份会重读该版本，关闭旧地图。记录类栏目只统计存档中存在的条目。

- 星露谷物语的农场图鉴分为鱼类、制作物品、作物、全物品、烹饪、村民和技能。食谱和制作配方未解锁时留空，学会后显示累计次数。技能页展示职业、精通经验及已领取奖励。作物按出货记录统计，金币图标前的数字为普通品质的基础价。单击村民选中，双击村民或地图头像查看生日、关系、送礼次数、可搜索的礼物偏好和当天行程。地图默认使用存档日期与天气、中午 12 点，时间条步长 10 分钟。切换季节、日期、天气只用于预览，关系和事件仍取自所选版本。室外按地图区域估算，室内标注建筑。日程通常记录出发时间和目标位置，无法反映在途、随机分支、临时活动或模组变化。
- UNDERTALE 和 Blasphemous 的备份和恢复覆盖整个游戏存档目录。DELTARUNE 在存档库左栏选择章节，每章有三个独立槽位。按 [SAVE 文件说明](https://deltarune.wiki/w/SAVE)，玩家存档 0、1、2 分别与通关档 3、4、5 配对备份。每章的续玩文件 9 和共享的 dr.ini 保持不变。旧版整目录备份通过下拉菜单单独访问，恢复会替换整目录。
- UNDERTALE 支持 file0 和 file9。DELTARUNE 支持第 1 至 5 章。地图取自 [Undertale Wiki](https://undertale.wiki/w/Category:Maps) 和 [Deltarune Wiki](https://deltarune.wiki/w/Category:Maps)，首次查看时缓存到 var/cache/Tale。DELTARUNE 在同一画布上展示本章各分区，点击区名或双击地图聚焦，滚轮缩放，拖动平移。宝箱旁的数字表示该区已收集数和已关联总数。虚线仅示意区域关系，未核实地点的条目标为待定位。
- 如需显示 DELTARUNE 原版图标，在项目目录运行 `py -3 ops/import-delta-icons.py "F:\SteamLibrary\steamapps\common\DELTARUNE\chapter5_windows\data.win"`（按实际安装位置修改路径，Python 3.9+）。图标仅保存在本机 `var/cache/Tale/Icons`，无专属图标的条目使用分类图标。字段参考 [Flowey’s Time Machine](https://crumblingstatue.github.io/FloweysTimeMachine/) 和 [Tenna Editor](https://github.com/tennaproject/tenna-editor/tree/main/src/data)。
- Blasphemous 一代按存档中的已探索地图格与标记展示 Cvstodia，收集坐标参考 [Blasphemous.Randomizer](https://github.com/BrandenEK/Blasphemous.Randomizer) 与 [MapTracker](https://github.com/BrandenEK/Blasphemous.Randomizer.MapTracker)。无可靠坐标的条目只在清单显示，任务物品按当前持有状态统计。
- 蔚蓝显示原版章节、草莓、磁带与水晶之心。地图和点位从本机游戏的 Content/Maps 读取，缺少地图文件时仅显示可从存档确认的记录。带模组附加文件的槽位在清单中只读，仍受原有备份限制。
- Noita 显示法杖、法术、天赋、击杀和世界地图。地图从当前存档或所选备份的 `world/.stream_info` 读取世界种子。单击「Noitool 解析」会在浏览器中打开带有该种子的第三方页面。默认使用 [Noita Map](https://noitamap.com/) 的普通世界实景参考图（2024-08-12，种子 78633191），与当前世界的随机地形可能不同。首次查看时从 acidflow.stream 按视野加载 WebP 切片，缓存在 `var/cache/Noita`。可随时切换为离线区域示意图。杀戮尖塔系列按版本展示角色、已见图鉴、选牌或敌人战绩。密教模拟器展示桌面、行动和限时卡牌。缺少本机翻译时保留原名或 ID。

在「设置 → 视频 → 界面主题」中选择「星露谷物语」。标题画面、地图、物品图标、人物头像和中文说明由本机游戏生成，缓存位于 `var/cache/Stardew`，不随 Git 提交。新电脑上在项目根目录用 PowerShell 7 运行以下命令，将路径改为本机安装位置。

```powershell
$game = "F:\SteamLibrary\steamapps\common\Stardew Valley"
pwsh -File ops/import-valley-art.ps1 $game
pwsh -File ops/import-valley-catalog.ps1 $game -IncludeDescriptions
```

日程与喜好表已嵌入程序。若游戏数据更新，维护者可使用同一安装路径运行 `ops/import-valley-schedules.ps1`，检查生成的三张 TSV 后重新编译。规则参考 [日程数据](https://stardewvalleywiki.com/Modding:Schedule_data) 和 [礼物偏好](https://stardewvalleywiki.com/Modding:Gift_taste_data)。
