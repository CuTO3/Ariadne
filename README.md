# Ariadne 归线 · 杀戮尖塔 2 模组版 · Slay the Spire 2 Modded Lite

单独备份模组档案，避免与原版进度混用。

[下载 SlayTheSpire2ModLite.exe](https://github.com/CuTO3/Ariadne/raw/refs/heads/slaythespire2mod-lite/SlayTheSpire2ModLite.exe) · [其他游戏](https://github.com/CuTO3/Ariadne/tree/ariadne-lite) · [完整版](https://github.com/CuTO3/Ariadne)

## 第一次使用

1. 在 Windows 上将程序放在可写的独立文件夹中运行。首次启动后会生成本地数据，请保留该目录。
2. 选择 %APPDATA%/SlayTheSpire2/steam，程序会在账号下进入 modded，再识别三个 profile。
3. 打开存档库，先新建一份手动备份，检查槽位和创建时间。

## 本版功能

- **存档管理**　按账号与档案查看模组进度和当前对局文件。
- **图鉴与战绩**　读取标准进度字段里的角色进阶、卡牌、药水、遗物、事件和成就。
- **选牌与敌人**　对比选取、跳过和战斗胜负次数。

## 备份和恢复

- 在储存设置中选择备份格式与自动备份间隔。需要单独留存时，双击备份并导出。
- 恢复前先退出游戏，备份当前进度，再核对目标备份的日期和备注。
- 备份不包含模组安装环境。恢复前核对模组版本，自定义字段和新增物品名称可能无法解析。

## 文件校验

在程序所在目录打开 PowerShell，执行 `Get-FileHash .\SlayTheSpire2ModLite.exe -Algorithm SHA256`，将结果与下方比对。

`630225fa8aba9eeba3e1c016b50e4646e74a55fbeaeef35bd3abf944d8dd0dfc`
