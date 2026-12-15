# Narrative Companion

[玩家网站](https://narrative-companion-fyp.encouragingaisle34.chatgpt.site) · [统计](https://narrative-companion-fyp.encouragingaisle34.chatgpt.site/statistics.html) · [下载](https://narrative-companion-fyp.encouragingaisle34.chatgpt.site/downloads.html)

## 玩家安装

支持已集成连接组件的 Windows Mono 版游戏。解压 Downloads/NarrativePanel.zip 和对应游戏适配包。将 NarrativePanel.dll 和对应的 *.adapter.json 放在游戏启动文件旁。启动时自动加载，悬浮球可拖动。单击或 F8 开关面板，悬停查看当前选项提示。百分比默认关闭。路径视图支持拖动和回到当前节点。未到达的分支不展示目标名称。旧版 NarrativePanel.json 只用于历史版本。

## 实验构建

1. 使用 Unity 6000.5.0f1、Windows x64、Mono 脚本后端，保留所需的 IMGUI、JSON、Networking 模块。用 Package Manager 从磁盘添加 Plugin/package.json。将 Demo 文件夹放入 Assets，保留 Main Camera，在同一个对象上挂载 StoryDemo 和 NarrativeCompanion。仅挂载 StoryDemo 即可单独运行游戏。
2. 编辑器中将两个解压文件放在 Assets 同级，构建后放到游戏程序旁。连接组件只加载 SHA-256 与 PanelDigest 一致的面板。PanelSource 为独立程序集源码。重新编译时需同步更新连接组件中的摘要、下载包和游戏。其他脚本后端、第三方商业游戏未验证。
3. 进入游戏时可关闭辅助并独立选择是否分享。仅确认选项时发送游戏、版本、节点、选项与本地生成的随机安装 ID。服务端按游戏、版本和节点对 ID 加散列去重，保存首个有效选择。清理本地数据会重置标识。超时不提交。失败最多尝试三次，退出后未送达的记录会丢失。
4. 侦探 N01 为普通决策，N04 与 N08 为关键决策。连续选择前四个节点的第一项到达 N07，限时 20 秒，超时进入 N10。比较关闭和开启面板的路线，检查游戏计时、提示、联网失败与重复选择。恋爱及冒险用于适配测试。

## 数据与打包

网站仓库 JiaYi-ai/FYP 的 Website/worker.mjs 提供 GET /api/stats 和 POST /api/choices。打开统计页并选定节点，或在面板开启百分比，每隔约 5 秒查询同一数据库。旧 Database/setup.sql 属于早期原型。Website 下的 ZIP 为开发快照，Downloads 下为玩家包。运行 python check.py 核对适配选项、面板摘要与压缩包。
