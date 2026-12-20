# Ariadne 归线 · 女巫 · Noita Lite

保存当前世界，回看法杖、法术和每局的探索记录。

[下载 NoitaLite.exe](https://github.com/CuTO3/Ariadne/raw/refs/heads/noita-lite/NoitaLite.exe) · [其他游戏](https://github.com/CuTO3/Ariadne/tree/ariadne-lite) · [完整版](https://github.com/CuTO3/Ariadne)

## 第一次使用

1. 在 Windows 上将程序放在可写的独立文件夹中运行。首次启动后会生成本地数据，请保留该目录。
2. 选择 Nolla_Games_Noita 下对应的 save00 等目录，先退出游戏再备份世界。
3. 打开存档库，先新建一份手动备份，检查槽位和创建时间。

## 本版功能

- **法杖**　查看容量、法力上限和装配的法术。
- **天赋与法术**　区分本局天赋、已装配法术和存档中的永久解锁记录。
- **击杀**　按怪物查看最近一局的击杀次数。
- **世界地图与种子**　读取、复制种子，可主动跳转 Noitool 分析。

## 备份和恢复

- 在储存设置中选择备份格式与自动备份间隔。需要单独留存时，双击备份并导出。
- 恢复前先退出游戏，备份当前进度，再核对目标备份的日期和备注。
- 地图采用参考世界，不能逐格还原当前种子的地形。跳转 Noitool 会向该站点传递种子。

## 文件校验

在程序所在目录打开 PowerShell，执行 `Get-FileHash .\NoitaLite.exe -Algorithm SHA256`，将结果与下方比对。

`99b8f4c89da881e39a4db14cdc8562baf364eaff55f5cbb70e199ce46e108e14`
