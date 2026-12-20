# Ariadne 归线 · 亵渎 · Blasphemous Lite

核对朝圣进度、地图探索和遗漏的月光之子。

[下载 BlasphemousLite.exe](https://github.com/CuTO3/Ariadne/raw/refs/heads/blasphemous-lite/BlasphemousLite.exe) · [其他游戏](https://github.com/CuTO3/Ariadne/tree/ariadne-lite) · [完整版](https://github.com/CuTO3/Ariadne)

## 第一次使用

1. 在 Windows 上将程序放在可写的独立文件夹中运行。首次启动后会生成本地数据，请保留该目录。
2. 检查 LocalLow 下 TheGameKitchen/Blasphemous/Savegames，按存档记录选择进度。
3. 打开存档库，先新建一份手动备份，检查槽位和创建时间。

## 本版功能

- **存档摘要**　查看完成度、游玩时长、赎罪之泪、祈祷台和真苦难模式。
- **收藏与技能**　检查圣物、念珠、祷文、任务物品及 Mea Culpa 技能。
- **地图**　查看已探索区域、存档标记和可定位的收集品，核对月光之子救援数。

## 备份和恢复

- 在储存设置中选择备份格式与自动备份间隔。需要单独留存时，双击备份并导出。
- 恢复前先退出游戏，备份当前进度，再核对目标备份的日期和备注。
- 任务物品按当前持有量统计，已交付的物品可能不在背包。恢复前核对整个目录中的其他档案。

## 文件校验

在程序所在目录打开 PowerShell，执行 `Get-FileHash .\BlasphemousLite.exe -Algorithm SHA256`，将结果与下方比对。

`53cd20a8a12da7abf401f24e1d9c5cfe8a8e867109ff13e75dacb189390fdbc2`
