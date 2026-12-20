# Ariadne 归线 · 杀戮尖塔 · Slay the Spire Lite

保留不同阶段的爬塔记录，回看角色战绩和图鉴。

[下载 SlayTheSpireLite.exe](https://github.com/CuTO3/Ariadne/raw/refs/heads/slaythespire-lite/SlayTheSpireLite.exe) · [其他游戏](https://github.com/CuTO3/Ariadne/tree/ariadne-lite) · [完整版](https://github.com/CuTO3/Ariadne)

## 第一次使用

1. 在 Windows 上将程序放在可写的独立文件夹中运行。首次启动后会生成本地数据，请保留该目录。
2. 选择含 preferences、saves 和 runs 的游戏安装目录，确认当前档案。
3. 打开存档库，先新建一份手动备份，检查槽位和创建时间。

## 本版功能

- **角色战绩**　按角色查看胜负记录。
- **图鉴**　分别浏览已见卡牌、遗物和首领。
- **成就**　核对存档记录的解锁状态，查看条目的内部标识。

## 备份和恢复

- 在储存设置中选择备份格式与自动备份间隔。需要单独留存时，双击备份并导出。
- 恢复前先退出游戏，备份当前进度，再核对目标备份的日期和备注。
- 已见记录不等于当前牌组。缺少本地翻译时会显示内部名称。

## 文件校验

在程序所在目录打开 PowerShell，执行 `Get-FileHash .\SlayTheSpireLite.exe -Algorithm SHA256`，将结果与下方比对。

`640881aeb769878c87b9a6741343678be609706078249415eb2088935807aafb`
