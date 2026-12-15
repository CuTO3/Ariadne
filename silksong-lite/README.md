# Silksong Lite · 丝之歌存档助手

在 Windows 10 或 11 上双击 SilksongLite.exe。只需分享这一个文件，使用系统的 .NET Framework 和 WPF，无需 Python。

1. 自动查找当前用户的存档。找不到时先在游戏中保存一次再刷新，也可在设置中选择目录。
2. 确认账号和槽位，点击「新建备份」。双击记录或按 F2 编辑备注。支持拖入存档、文件夹或 ZIP。
3. 回档前退出游戏，选中记录后点击「恢复选中备份」并确认。点击列表左上角的槽位标题切换普通备份与恢复备份。普通备份不限数量，回档前的恢复备份默认保留 5 份。
4. 「探索清单」可查看当前槽位和历史版本。可选的「下载贴图」从 GitHub 和 Hollow Knight Wiki 获取图片。离线时仍可使用文字清单和示意地图。

配置、图片和备份位于 %LOCALAPPDATA%\SilksongLite。点击「打开备份目录」查找备份。与完整版数据分开存放。更换电脑前另行复制需要的备份。

## 构建和来源

在 Windows PowerShell 运行 .\opt\build.ps1，根目录生成 SilksongLite.exe。

地图坐标来自 [SilksongCompletionMap](https://github.com/mrtinotano/SilksongCompletionMap/tree/1bc0157ba007f84daa1178f9ec0a2d8475e57cc1)，许可见 assets/maps/Pharloom.LICENSE。计分参考 [Hollow Knight Wiki](https://hollowknight.wiki/w/Completion_(Silksong))。游戏美术归 Team Cherry 所有，未打包进 EXE。非官方工具。

## 源码与运行目录

- `src/Core/` 存放路径和状态模型，`src/UI/Settings/` 管理选项与滑块，`src/UI/Themes/` 管理主题和过渡。

- `src/Core/AppPaths.cs` 统一定义运行路径。完整版以程序所在目录为根，Lite 使用 `%LOCALAPPDATA%\SilksongLite`。
- `var/config/` 保存游戏、外观和过渡设置，`var/data/` 保存上次窗口与地图状态。首次使用时从旧目录复制已有配置，新路径已有文件时优先使用新文件。
- `var/cache/SilksongArt/` 缓存地图资源，已安装的 `var/SilksongArt/` 继续原地使用。
- `data/` 是玩家备份，更新程序时保留原位。仅提交配置样例。

## 配置与资源

静态图片、图标、图鉴和地图放在 `assets/`。WPF 布局与代码保留在 `src/UI/`。

`var/config/src/` 镜像源码目录。每个配置模块的样例为 `<模块>_config.example.<扩展名>`，去掉 `.example` 即为本地配置。程序按需创建配置，不会加载样例。旧配置按 `var/config/`、`var/` 的顺序查找并复制，原文件保留。玩家存档和个性化设置不提交到 Git。

- `src/Discovery/Game.cs` 对应 `var/config/src/Discovery/Game_config.xml`，保存游戏列表、备份规则及导出偏好。
- `src/Core/ShortcutBindings.cs` 对应 `var/config/src/Core/ShortcutBindings_config.txt`，保存窗口快捷键。
- `src/UI/Settings/BackgroundOptions.cs` 对应 `var/config/src/UI/Settings/BackgroundOptions_config.txt`，保存磨砂、模糊与亮度参数。

双击备份选择「导出备份」，在目标目录生成独立 ZIP 或源文件文件夹。可在「设置 → 储存 → 导出格式」切换。导出只包含游戏文件。若需要保留备注、校验信息和库内恢复功能，可对去重备份使用「库内另存 ZIP」。
