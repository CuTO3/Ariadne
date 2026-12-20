# Ariadne 归线 · 密教模拟器 · Cultist Simulator Lite

保存关键决策前的桌面，查看正在执行的行动。

[下载 CultistSimulatorLite.exe](https://github.com/CuTO3/Ariadne/raw/refs/heads/cultistsimulator-lite/CultistSimulatorLite.exe) · [其他游戏](https://github.com/CuTO3/Ariadne/tree/ariadne-lite) · [完整版](https://github.com/CuTO3/Ariadne)

## 第一次使用

1. 在 Windows 上将程序放在可写的独立文件夹中运行。首次启动后会生成本地数据，请保留该目录。
2. 核对 LocalLow 下 Weather Factory/Cultist Simulator/save.json。
3. 打开存档库，先新建一份手动备份，检查槽位和创建时间。

## 本版功能

- **桌面卡牌**　浏览当前桌面持有的卡牌和数量。
- **行动**　查看行动槽是否空闲、正在执行的配方和剩余时间。
- **限时卡牌**　区分桌面、行动中和带倒计时的卡牌，查看所属行动。

## 备份和恢复

- 在储存设置中选择备份格式与自动备份间隔。需要单独留存时，双击备份并导出。
- 恢复前先退出游戏，备份当前进度，再核对目标备份的日期和备注。
- 显示存档写入时的桌面快照。游戏继续运行时，实际倒计时会发生变化。

## 文件校验

在程序所在目录打开 PowerShell，执行 `Get-FileHash .\CultistSimulatorLite.exe -Algorithm SHA256`，将结果与下方比对。

`ac61cf0e1491a83b5e68cd9c35df86e3324b29f0c03a16cd39996db0ab243760`
