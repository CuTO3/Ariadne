# SavingController

Windows 游戏存档管理器。选择游戏和槽位后，中间显示可自定义的存档字段，右侧列出该槽位的备份。支持备份备注、定时备份和恢复前备份。内置 Noita、Hollow Knight: Silksong 和 Slay the Spire 的 Windows 本地存档适配。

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
| src/Backups | 创建与列举备份、备注、保留份数、恢复前备份与单槽恢复 |

新增游戏时，在 Discovery 中注册预设和槽位规则，在 Parsing 中实现字段解析。备份层使用槽位规则确定读写范围。

## 本机数据

- `var/games.xml` 保存路径、备份策略、字段选择和自定义名称。
- `data/<游戏>/slot01/backup_<时间>/` 保存快照和备注。不同丝之歌账户分别存放。
- 恢复前请退出游戏。自动备份在管理器运行期间生效。
- Git 忽略运行数据与构建产物。
