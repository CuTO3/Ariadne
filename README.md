# Ariadne 归线 · 传说之下 · UNDERTALE Lite

给不同路线留档，回看关键遭遇和区域进度。

[下载 UndertaleLite.exe](https://github.com/CuTO3/Ariadne/raw/refs/heads/undertale-lite/UndertaleLite.exe) · [其他游戏](https://github.com/CuTO3/Ariadne/tree/ariadne-lite) · [完整版](https://github.com/CuTO3/Ariadne)

## 第一次使用

1. 在 Windows 上将程序放在可写的独立文件夹中运行。首次启动后会生成本地数据，请保留该目录。
2. 选择 %LOCALAPPDATA%/UNDERTALE，核对玩家与游玩时间。
3. 打开存档库，先新建一份手动备份，检查槽位和创建时间。

## 本版功能

- **角色**　查看装备、攻击与防御，以及存档记录的物品。
- **遭遇**　核对角色遭遇状态和分区域击杀计数。
- **收集地图**　双击可定位条目，查看对应区域和点位。
- **物品图标**　总览按分类排列，筛选后可在列表中查看名称与图标。使用内置像素图，同类物品可能共用图案。

## 备份和恢复

- 在储存设置中选择备份格式与自动备份间隔。需要单独留存时，双击备份并导出。
- 恢复前先退出游戏，备份当前进度，再核对目标备份的日期和备注。
- 备份和恢复覆盖游戏存档目录。切换路线前先备份，单个遭遇标记不足以判定最终结局。

## 文件校验

在程序所在目录打开 PowerShell，执行 `Get-FileHash .\UndertaleLite.exe -Algorithm SHA256`，将结果与下方比对。

`e0f3c94588b56d85c26883b2293acd6d28820c230280cdffe6c40d11df0ff32a`
