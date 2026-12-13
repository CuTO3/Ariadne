# Silksong Lite · 丝之歌存档助手

在 Windows 10 或 11 上双击 SilksongLite.exe。只需分享这一个文件，使用系统的 .NET Framework 和 WPF，无需 Python。

1. 自动查找当前用户的存档。找不到时先在游戏中保存一次再刷新，也可在设置中选择目录。
2. 确认账号和槽位，点击「新建备份」。双击记录或按 F2 编辑备注。支持拖入存档、文件夹或 ZIP。
3. 回档前退出游戏，选中记录后点击「恢复选中备份」并确认。点击列表左上角的槽位标题切换普通备份与恢复备份。普通备份不限数量，回档前的恢复备份默认保留 5 份。
4. 「探索清单」可查看当前槽位和历史版本。可选的「下载贴图」从 GitHub 和 Hollow Knight Wiki 获取图片。离线时仍可使用文字清单和示意地图。

配置、图片和备份位于 %LOCALAPPDATA%\SilksongLite。点击「打开备份目录」查找备份。与完整版数据分开存放。更换电脑前另行复制需要的备份。

## 构建和来源

在 Windows PowerShell 运行 .\opt\build.ps1，根目录生成 SilksongLite.exe。

地图坐标来自 [SilksongCompletionMap](https://github.com/mrtinotano/SilksongCompletionMap/tree/1bc0157ba007f84daa1178f9ec0a2d8475e57cc1)，许可见 src/UI/Pharloom.LICENSE。计分参考 [Hollow Knight Wiki](https://hollowknight.wiki/w/Completion_(Silksong))。游戏美术归 Team Cherry 所有，未打包进 EXE。非官方工具。
