# Ariadne 归线 · 星露谷物语 · Stardew Valley Lite

按农场管理进度，查询收集、村民和技能。

[下载 StardewValleyLite.exe](https://github.com/CuTO3/Ariadne/raw/refs/heads/stardewvalley-lite/StardewValleyLite.exe) · [其他游戏](https://github.com/CuTO3/Ariadne/tree/ariadne-lite) · [完整版](https://github.com/CuTO3/Ariadne)

## 第一次使用

1. 在 Windows 上将程序放在可写的独立文件夹中运行。首次启动后会生成本地数据，请保留该目录。
2. 从 %APPDATA%/StardewValley/Saves 下选择农场，核对角色与农场日期。
3. 打开存档库，先新建一份手动备份，检查槽位和创建时间。

## 本版功能

- **图鉴**　分鱼类、制作物品、作物、全物品和烹饪查看，按名称搜索。
- **物品详情**　查询鱼类水域、作物生长和售价等已有资料。
- **村民**　查看好感心数、送礼记录，双击查看生日、喜好和日程。
- **村民地图与技能**　切换季节、时段查看预计位置，核对各项技能进度。

## 备份和恢复

- 在储存设置中选择备份格式与自动备份间隔。需要单独留存时，双击备份并导出。
- 恢复前先退出游戏，备份当前进度，再核对目标备份的日期和备注。
- 地图使用日程推算。节日、特殊事件和模组可能改变人物实际位置。

## 文件校验

在程序所在目录打开 PowerShell，执行 `Get-FileHash .\StardewValleyLite.exe -Algorithm SHA256`，将结果与下方比对。

`10df562e0dc908f3f03e628a08c950db80faac9bb8114d4781f70a139e9ee27e`
