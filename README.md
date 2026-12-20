# Ariadne 归线 · 三角符文 · DELTARUNE Lite

按章节和槽位管理玩家档、通关档与收集记录。

[下载 DeltaruneLite.exe](https://github.com/CuTO3/Ariadne/raw/refs/heads/deltarune-lite/DeltaruneLite.exe) · [其他游戏](https://github.com/CuTO3/Ariadne/tree/ariadne-lite) · [完整版](https://github.com/CuTO3/Ariadne)

## 第一次使用

1. 在 Windows 上将程序放在可写的独立文件夹中运行。首次启动后会生成本地数据，请保留该目录。
2. 选择 %LOCALAPPDATA%/DELTARUNE，先确认章节，再选该章的三个槽位之一。
3. 打开存档库，先新建一份手动备份，检查槽位和创建时间。

## 本版功能

- **版本切换**　在探索清单里切换同槽位的玩家档与通关档。
- **队伍与战斗**　查看队员属性、怪物遭遇和可读取的战斗记录。
- **收集与地图**　按章节查看物品、关键物品、武器、防具、隐藏收集和暗影水晶。双击带定位的条目打开地图。
- **物品图标**　总览按分类排列，筛选后可在列表中查看名称与图标。使用内置像素图，同类物品可能共用图案。

## 备份和恢复

- 在储存设置中选择备份格式与自动备份间隔。需要单独留存时，双击备份并导出。
- 恢复前先退出游戏，备份当前进度，再核对目标备份的日期和备注。
- 章节槽位备份包含该槽位的玩家档与通关档。旧档的目录范围不同，恢复前请确认。

## 文件校验

在程序所在目录打开 PowerShell，执行 `Get-FileHash .\DeltaruneLite.exe -Algorithm SHA256`，将结果与下方比对。

`f4f563dd0da632aa35821319221016fe9ed1800ff111215efb8066dfa3650275`
