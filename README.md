# Ariadne 归线 · 杀戮尖塔 2 · Slay the Spire 2 Lite

按 Steam 账号和档案追踪原版进度。

[下载 SlayTheSpire2Lite.exe](https://github.com/CuTO3/Ariadne/raw/refs/heads/slaythespire2-lite/SlayTheSpire2Lite.exe) · [其他游戏](https://github.com/CuTO3/Ariadne/tree/ariadne-lite) · [完整版](https://github.com/CuTO3/Ariadne)

## 第一次使用

1. 在 Windows 上将程序放在可写的独立文件夹中运行。首次启动后会生成本地数据，请保留该目录。
2. 选择 %APPDATA%/SlayTheSpire2/steam，核对账号及 profile1 至 profile3。
3. 打开存档库，先新建一份手动备份，检查槽位和创建时间。

## 本版功能

- **档案识别**　检查 saves 下的 progress.save 和 current_run 系列文件。
- **角色与图鉴**　查看最高进阶、已见卡牌、遗物、药水、事件和成就。
- **战斗统计**　比较卡牌选取与跳过次数，查看对各类敌人的胜负记录。

## 备份和恢复

- 在储存设置中选择备份格式与自动备份间隔。需要单独留存时，双击备份并导出。
- 恢复前先退出游戏，备份当前进度，再核对目标备份的日期和备注。
- 此版读取普通档案。存档在 modded 下请改用[模组版](https://github.com/CuTO3/Ariadne/tree/slaythespire2mod-lite)。

## 文件校验

在程序所在目录打开 PowerShell，执行 `Get-FileHash .\SlayTheSpire2Lite.exe -Algorithm SHA256`，将结果与下方比对。

`ebea12fa33db02c4aec73320687444be88bdc969747259a35dcdd9f50c778699`
