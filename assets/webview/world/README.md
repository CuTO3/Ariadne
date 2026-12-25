# 纺络实景地图

作者为北墨舟_mokuto（bmz233）。[上游项目](https://github.com/bmz233/silksong-world-map/tree/fd82700a2bfb8e3a73fef93d4d6165942849b9cb) · [视频介绍](https://www.bilibili.com/video/BV1QbUDzKEAJ/)

本目录包含上游版本 `fd82700a2bfb8e3a73fef93d4d6165942849b9cb` 的场景、贴图、标点和说明文件。归线将上游渲染和交互代码拆分为 renderer.js 和 input.js，使用独立的 map.html 画布入口，通过 `assets/webview/bridge.js` 对接地图控件和日志点位。游戏素材归原权利人所有。

在项目根目录使用 `py -3 ops/deploy/pack-world.py <上游仓库本地路径>` 重新构建分包。变更上游版本时同步核对 WorldViewer.cs 中的版本、文件数和 WorldViewer.tsv 的路由。
