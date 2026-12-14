# SavingController

Windows 游戏存档管理器。选择游戏和槽位后，中间显示可自定义的存档字段，右侧列出该槽位的备份。支持备份备注、定时备份和恢复前备份。内置 Noita、Hollow Knight: Silksong、Slay the Spire、Slay the Spire 2（原版与 Mod 版）和 Cultist Simulator 的 Windows 本地存档适配。

## 构建与运行

在装有 64 位 .NET Framework 4.8 的 Windows 上，从项目根目录打开 PowerShell 并运行：

```powershell
.\opt\build.ps1
.\SavingController.exe
```

构建会把应用图标和界面资源嵌入根目录的 EXE。游戏图标从本机游戏安装目录读取。运行目录需要可写。发布时可将构建出的 EXE 作为 GitHub Release 附件。

## 源码

| 目录 | 职责 |
| --- | --- |
| src/UI | WPF 布局、用户操作、详情与字段选择、界面状态 |
| src/Discovery | 游戏预设、Steam 库、存档位置、槽位及其文件归属、游戏图标 |
| src/Parsing | 从指定槽位或备份副本读取并解析游戏数据，提供字段与值 |
| src/Backups | 创建与列举备份、备注、恢复前备份的数量管理与单槽恢复 |

新增游戏时，在 Discovery 中注册预设和槽位规则，在 Parsing 中实现字段解析。备份层使用槽位规则确定读写范围。

## 本机数据

- `var/config/games.xml` 保存路径、备份策略、字段选择和自定义名称。
- `data/<游戏>/slot01/backup_<时间>/` 保存快照和备注。不同丝之歌账户分别存放。
- 恢复前请退出游戏。自动备份在管理器运行期间生效。
- Git 忽略运行数据与构建产物。

## 自定义游戏

在「添加游戏」里选择存档位置。单槽位模式保存选中的文件或整个文件夹。多槽位模式把所选目录的直接子文件或子目录分别作为槽位。输入名称规则（如 `*.sav` 或 `slot*`），点击预览，再勾选要管理的项目。可以多次预览不同规则，最后一起保存。后续新增的存档可以在「设置」里再次预览并勾选。

每个已选项目独立保留历史和备注。已配置的文件被移走后，仍可从其备份恢复。自定义槽位显示路径、类型和修改时间，单文件还显示字节数。

## 源码与运行目录

- `src/Core/` 存放路径和状态模型，`src/UI/Settings/` 管理选项与滑块，`src/UI/Themes/` 管理主题和过渡。

- `src/Core/AppPaths.cs` 统一定义运行路径。完整版以程序所在目录为根，Lite 使用 `%LOCALAPPDATA%\SilksongLite`。
- `var/config/` 保存游戏、外观和过渡设置，`var/data/` 保存上次窗口与地图状态。首次使用时从旧目录复制已有配置，旧版启动标记沿用原文件。
- `var/cache/SilksongArt/` 缓存地图资源，已安装的 `var/SilksongArt/` 继续原地使用。
- `data/` 是玩家备份，更新程序时保留原位。运行目录和玩家备份均不提交到 Git。
