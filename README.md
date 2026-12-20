# Ariadne 归线 · 空洞骑士 · Hollow Knight Lite

按槽位核对幼虫、猎人日志和 112% 完成度。

[下载 HollowKnightLite.exe](https://github.com/CuTO3/Ariadne/raw/refs/heads/hollowknight-lite/HollowKnightLite.exe) · [其他游戏](https://github.com/CuTO3/Ariadne/tree/ariadne-lite) · [完整版](https://github.com/CuTO3/Ariadne)

## 第一次使用

1. 在 Windows 上将程序放在可写的独立文件夹中运行。首次启动后会生成本地数据，请保留该目录。
2. 核对 Team Cherry 的 Hollow Knight 存档目录及槽位，避免选到丝之歌目录。
3. 打开存档库，先新建一份手动备份，检查槽位和创建时间。

## 本版功能

- **幼虫救援**　按区域检查救援地点，爱之塔一个地点对应三只幼虫。
- **完成度**　查看能力和其他计分项，并与存档记录对照。
- **全收集与猎人日志**　查看护符、物品、怪物发现状态和剩余研究需求。
- **交互地图**　从有坐标的条目跳到圣巢对应房间。
- **地图图层**　可单独显示吉欧堆。点击日志里的房间可同时标出相关房间，有数据的怪物会显示初始点位。点位按房间轮廓投影，存在偏差。
- **进度浮窗**　按存档区域筛选未完成条目。区域缺失时尝试使用重生点，数据随存档写入更新。

## 备份和恢复

- 在储存设置中选择备份格式与自动备份间隔。需要单独留存时，双击备份并导出。
- 恢复前先退出游戏，备份当前进度，再核对目标备份的日期和备注。
- 神居模式使用预设进度，清单按可读取的标记展示。

## 文件校验

在程序所在目录打开 PowerShell，执行 `Get-FileHash .\HollowKnightLite.exe -Algorithm SHA256`，将结果与下方比对。

`6890ac761cdfa20719a70f22296e99e8366d3cb9aaa53909c4f1a6eb8d0816f0`
