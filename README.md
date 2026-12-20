# Ariadne 归线 · 蔚蓝 · Celeste Lite

按章节查找遗漏草莓、水晶之心和磁带。

[下载 CelesteLite.exe](https://github.com/CuTO3/Ariadne/raw/refs/heads/celeste-lite/CelesteLite.exe) · [其他游戏](https://github.com/CuTO3/Ariadne/tree/ariadne-lite) · [完整版](https://github.com/CuTO3/Ariadne)

## 第一次使用

1. 在 Windows 上将程序放在可写的独立文件夹中运行。首次启动后会生成本地数据，请保留该目录。
2. 选择游戏 Saves 目录中的原版档案，保留游戏安装目录以便读取关卡布局。
3. 打开存档库，先新建一份手动备份，检查槽位和创建时间。

## 本版功能

- **章节**　查看各面通关情况、死亡次数和收集统计。
- **收集**　区分普通草莓、飞翼草莓、金草莓、月亮莓和水晶之心。
- **地图**　读取本地关卡布局，将存档里的收集标记对应到房间。

## 备份和恢复

- 在储存设置中选择备份格式与自动备份间隔。需要单独留存时，双击备份并导出。
- 恢复前先退出游戏，备份当前进度，再核对目标备份的日期和备注。
- 缺少关卡文件时，部分条目只有存档记录。模组档案可能仅支持只读查看。

## 文件校验

在程序所在目录打开 PowerShell，执行 `Get-FileHash .\CelesteLite.exe -Algorithm SHA256`，将结果与下方比对。

`0be091bda00750e1774d384a5f72555466a0ff8dcc5438936815045dc65786f4`
