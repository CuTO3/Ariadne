# SavingController

Windows 游戏存档管理器。选择游戏和槽位后，中间显示可自定义的存档字段，右侧列出该槽位的备份。支持备份备注、定时备份和恢复前备份。内置 Noita、Hollow Knight: Silksong、Slay the Spire、Slay the Spire 2（原版与 Mod 版）和 Cultist Simulator 的 Windows 本地存档适配。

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
- 更新时保留原有 `data/` 和 `var/`；它们不提交到 Git。旧版散落在 `var/` 下的设置按原规则兼容，已安装的 `var/SilksongArt/` 继续原地使用。
- 旧地图笔记首次读取时从 `%LOCALAPPDATA%\SavingControllerMaps` 复制到 `var/data/map-marks/`；不删除旧文件，也不覆盖已有的新文件。
- 恢复存档前请退出游戏。自动备份在管理器运行期间生效。

## 自定义游戏

在「添加游戏」里选择存档位置。单槽位模式保存选中的文件或整个文件夹。多槽位模式把所选目录的直接子文件或子目录分别作为槽位。输入名称规则（如 `*.sav` 或 `slot*`），点击预览，再勾选要管理的项目。可以多次预览不同规则，最后一起保存。后续新增的存档可以在「设置」里再次预览并勾选。

每个已选项目独立保留历史和备注。已配置的文件被移走后，仍可从其备份恢复。自定义槽位显示路径、类型和修改时间，单文件还显示字节数。
