# Narrative Companion · 实验环境

Demo 用于验证选项提取、节点追踪、按需提示与统计传输。游戏负责分支、选项和倒计时。面板接收到的决策数据只有当前节点和按屏幕顺序排列的选项编号与文字。玩家确认后，游戏单独通知所选编号。

## 开发与实验准备

1. 新建 Unity 2022.3 LTS 2D 项目，保留 Main Camera。把 Demo 目录放入 Assets，在空对象上添加 StoryDemo 即可单独运行。
2. 测试辅助时通过 Package Manager 从磁盘添加 Plugin/package.json，导入 TMP Essential Resources。同一个对象上添加 NarrativeCompanion。面板留空可自动创建。建议横屏。
3. 在编辑器里将 PlayerFiles 下的 NarrativePanel.json 和所需的 *.adapter.json 放在 Assets 同级目录。Windows 构建中将这些文件放在游戏启动文件旁。文件以只读方式加载。每局开始时检查配置格式、游戏和版本，进入决策点时检查选项编号及顺序。当前实现需要宿主预先集成读取组件，两个玩家端模块采用声明式 JSON。Website 下的压缩包是开发源码快照。
4. 启动时选择是否允许辅助和是否同意分享。启用辅助后，Show panel 才显示已访问路径和当前提示，Player choices 再请求人数和比例。隐藏面板或切换节点后丢弃迟到的统计响应。

## 实验检查

- 对照组关闭 Allow optional companion。辅助组开启后按需打开面板。两组使用相同的故事、选项和时限。
- 侦探 N01 为普通选择，N04 和 N08 为关键选择。N07 计时 20 秒，超时进入 N10，超时不计票。可按 N01 第一项、N02 第一项、N04 第一项、N05 第一项到达 N07。
- 恋爱使用独立状态转移规则。冒险和侦探使用 JSON 跳转。替换或移除适配文件后，重复相同路线，比较游戏结果。
- 运行 python check.py 校验剧情、适配文件、统计选项与源码包。Website/data.js 是此仓库内的剧情测试快照。玩家网站使用独立的精简数据。

## 联网与验证

在空 Supabase 项目启用匿名登录，SQL Editor 执行 Database/setup.sql 一次。把 HTTPS 项目 URL（无末尾斜杠）和 publishable key 填入 FYP 仓库的 NarrativeCompanion/Website/app.js 首行及 Unity 组件同名字段。不要使用 secret 或 service_role。网站选择 Player results 后点击 Show results，使用 Refresh 手动刷新，游戏按需查询。仅勾选 Share 时上传。

按数据库首次成功收到的事件计数。事件 UUID 和玩家/游戏/版本/节点双重去重。身份和失败队列仅在内存中，失败在下一次选择时重试，退出或禁用组件可能丢失待发事件。重启会创建新匿名账户，因此不能据此统计独立自然人。正式实验前需持久化身份、完善撤回及数据保留流程并配置防滥用措施。

