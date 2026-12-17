# Narrative Companion

[玩家网站](https://jiayi-ai.github.io/FYP) · [统计](https://jiayi-ai.github.io/FYP/statistics.html) · [下载](https://jiayi-ai.github.io/FYP/downloads.html)

## 玩家安装

支持已集成连接组件的 Windows Mono 版游戏。解压 Downloads/NarrativePanel.zip 和对应游戏适配包。将 NarrativePanel.dll 和对应的 `游戏名称_Game adapters.json` 放在游戏启动文件旁。启动时自动加载，悬浮球可拖动。单击悬浮球或按 F8 展开，右上角 × 或 F8 可收回悬浮球，展开时默认显示分支路径，进入新节点时自动回中。按住路径图可向任意方向拖动，松手后保留位置，靠近视图边缘的节点及分支逐渐淡出。点击 Center current 回到当前节点。游戏中出现选项时，点击 Choices 查看选项，悬停查看提示，点击 Route 返回路径。百分比默认关闭。未到达的分支不展示目标名称。旧版 NarrativePanel.json 只用于历史版本。

| 游戏 | 下载包 | 解压后放在启动文件旁的适配器 |
| --- | --- | --- |
| The Missing Reel | `The Missing Reel_Game adapters.zip` | `The Missing Reel_Game adapters.json` |
| Last Platform | `Last Platform_Game adapters.zip` | `Last Platform_Game adapters.json` |
| Salt Lantern | `Salt Lantern_Game adapters.zip` | `Salt Lantern_Game adapters.json` |

新版连接组件先在游戏目录中匹配新命名的适配器，按文件内的游戏 ID 和版本校验。找不到匹配时仍会读取旧版 `<gameId>.adapter.json`。旧版游戏内置的连接组件只识别旧文件名，请保留原有适配包，或将解压后的适配器分别改回 `detective.adapter.json`、`romance.adapter.json`、`adventure.adapter.json`。

面板采用 410 × 324 的灰绿色磨砂底板。展开时最多每秒读取六次游戏窗口内的面板覆盖区域进行本地模糊，不保存或上传画面。渲染目标不支持时退回半透明底色。选择数据仅在主动开启百分比后读取。

旧版游戏内置了旧面板摘要，需要使用配套的新游戏构建。运行旧游戏时请继续使用随该版本提供的面板。各游戏的适配包保持不变。

## 构建面板与回归测试

在 NarrativeCompanion 目录下使用 .NET 8 SDK 和 Python 3 执行以下命令。前两条分别编译独立 DLL 和运行无界面的绘制测试。打包会刷新下载包、连接组件摘要和 Plugin.zip。请在打包之后构建游戏。

```sh
dotnet build PanelSource/NarrativePanel.csproj -c Release -p:ContinuousIntegrationBuild=true
dotnet run --project PanelTests/PanelTests.csproj
python3 package_panel.py
python3 check.py
```

PanelTests 仅在测试时记录绘制命令，不随游戏分发。只将 Demo 和 Plugin 引入游戏工程。正式演示前仍需在 Windows Mono 游戏中检查真实画面模糊、输入和性能。

## 实验构建

1. 使用 Unity 6000.5.0f1、Windows x64、Mono 脚本后端，保留所需的 IMGUI、JSON、Networking 模块。用 Package Manager 从磁盘添加 Plugin/package.json。将 Demo 文件夹放入 Assets，保留 Main Camera，在同一个对象上挂载 StoryDemo 和 NarrativeCompanion。仅挂载 StoryDemo 即可单独运行游戏。
2. 编辑器中将两个解压文件放在 Assets 同级，构建后放到游戏程序旁。连接组件只加载 SHA-256 与 PanelDigest 一致的面板。PanelSource 为独立程序集源码。重新编译时需同步更新连接组件中的摘要、下载包和游戏。其他脚本后端、第三方商业游戏未验证。
3. 进入游戏时可关闭辅助并独立选择是否分享。仅确认选项时发送游戏、版本、节点、选项与本地生成的随机安装 ID。服务端按游戏、版本和节点对 ID 加散列去重，保存首个有效选择。清理本地数据会重置标识。超时不提交。失败最多尝试三次，退出后未送达的记录会丢失。
4. 侦探 N01 为普通决策，N04 与 N08 为关键决策。连续选择前四个节点的第一项到达 N07，限时 20 秒，超时进入 N10。比较关闭和开启面板的路线，检查游戏计时、提示、联网失败与重复选择。恋爱及冒险用于适配测试。

## 数据与打包

网站仓库 JiaYi-ai/FYP 的 Website/worker.mjs 提供 GET /api/stats 和 POST /api/choices。打开统计页并选定节点，或在面板开启百分比，每隔约 5 秒查询同一数据库。旧 Database/setup.sql 属于早期原型。Website 下的 ZIP 为开发快照，Downloads 下为玩家包。运行 python check.py 核对适配选项、面板摘要与压缩包。
