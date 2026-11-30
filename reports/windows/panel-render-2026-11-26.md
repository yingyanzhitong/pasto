# Windows 首屏渲染与卡片预览对照

Windows 在后台取到首屏后，按当前显示器尺寸提前布局隐藏面板。卡片共用一份冻结阴影位图，滚动时不再对每张卡片执行 WPF 模糊效果。同尺寸的圆角裁剪也继续复用。面板动画仍沿用 150 毫秒滑入、200 毫秒滑出。

## 卡片截图

| macOS 1.0.8 参考 | Windows 0.1.0 本轮 |
| --- | --- |
| ![macOS 混合卡片](interaction-evidence-2026-11-19/macos/01-history.png) | ![Windows 链接和文件卡片](panel-render-evidence-2026-11-26/windows/file-link-previews.png) |

链接卡片使用圆形指南针、白到浅灰渐变和去掉协议的地址，保留链接路径。单个本地文本文件显示内容缩略页，支持的图片文件显示图片，文件卡头显示数量。长路径用两行呈现，优先保留文件名。多个文件显示叠页图标，网络位置、不可读文件和暂未支持的格式显示文档图标。已支持本地 TXT、Markdown、CSV、LOG、JSON、XML、PNG、JPEG、GIF 和 BMP 的卡片预览。

截图采用各自的系统字体和显示尺寸。Mac 与 Windows 的样例来自不同的来源进程，卡头颜色和应用图标随记录变化。Mac 参考图的面板落地时序与 Windows 进出中间帧分开记录。[Windows 滑入](panel-render-evidence-2026-11-26/windows/interactions-sliding-in.png) · [Windows 滑出](panel-render-evidence-2026-11-26/windows/interactions-sliding-out.png)

## 同机性能对照

Windows Server 2025，1 个逻辑处理器，WPF Tier 0，分别使用旧版和新版在一万条合成记录上运行同一份测试程序。初测在每次帧回调推进固定距离，导致两版请求数和总路程不同。初测首开分别为 497.82 与 108.83 毫秒。该轮滚动数字仅留作原始记录。[旧版初测](panel-render-evidence-2026-11-26/windows/initial-baseline.json) · [候选版初测](panel-render-evidence-2026-11-26/windows/initial-candidate.json)

最终复测按墙钟时间每秒请求移动 880 DIP，共 30 秒。统计 WPF 帧回调中确实改变滚动偏移的帧。往返、显示器扫描输出和 Chrome 传输耗时不计入这些数据。

| 项目 | 旧版 | 新版 |
| --- | ---: | ---: |
| 首次唤起，单次 | 152.00 ms | 110.14 ms |
| 常驻唤起 P95 | 58.17 ms | 64.55 ms |
| 标签选中反馈 P95 | 3.21 ms | 1.42 ms |
| 切换分组到正确卡片 P95 | 66.95 ms | 86.66 ms |
| 搜索输入到显示结果 P95 | 26.99 ms | 30.70 ms |
| 滚动帧间隔 P95 | 48.66 ms | 45.93 ms |
| 最大滚动帧间隔 | 65.97 ms | 75.47 ms |
| 滚动超过 33.33 ms | 369／1051 帧 | 329／1030 帧 |
| 实际滚动距离 | 26,470 DIP | 26,392 DIP |

首开与滚动 P95 改善，首开仍高于 100 毫秒目标，滚动仍高于 60 Hz 的 16.7 毫秒帧间隔。常驻唤起、分组卡片更新及搜索 P95 在本次复测上升，仍在 100 毫秒以内。两版各运行一次，按键和搜索各采 100 个样本。两轮首开的旧版数值差异较大，仍需多轮独立进程确认可重复增益。[旧版定速原始数据](panel-render-evidence-2026-11-26/windows/baseline.json) · [新版定速原始数据](panel-render-evidence-2026-11-26/windows/candidate.json)

## 首屏绑定与启动采样

候选版从空列表收到一页结果时，先在内存中填充卡片集合，再一次绑定到 WPF 列表。已有卡片继续复用原容器，分页仍分批追加。烟测在填充 60 条首屏数据时核对集合只收到一次更新，再唤起确认使用预读结果。[首屏实现](../../windows/src/Pasto.Windows/PanelWindow.cs) · [烟测实现](../../windows/tests/Pasto.Windows.Tests/Program.cs)

既有首开数据从发送第一次热键起计时。新探针以独立 Windows 进程运行生产应用控制器，分段记录界面构造、启动到真实热键注册完成，以及按键到正确卡片进入可视区域且列表获得键盘焦点的 WPF 准备帧。探针使用预先填充的一万条合成记录。候选包和上一版已准备在同一环境采样，Windows 端结果待采集。[采样实现](../../windows/tests/Pasto.Windows.Tests/PanelPerformance.cs) · [测试命令](../../windows/README.md#测试命令)

## 横向滚动时的媒体卡片换绑

图片和来源图标命中缓存后，直接赋值冻结位图，减少切换间的空白和布局失效。文件卡片将路径、文件数量和可见状态在同一轮的变化合并，先复用文档或叠页图标，再读取最终路径。隐藏及换绑会取消旧读取。图片的缩放模式、文件图标和原布局保持一致。[Windows 缩略图](../../windows/src/Pasto.Windows/ThumbnailView.cs) · [Windows 文件卡片](../../windows/src/Pasto.Windows/FileCardPreview.cs)

桌面烟测订阅图片源属性，核对切换到已缓存位图时只发生一次变化。文件用例连续更改路径，核对最终正文和占位图标复用，并保存 `file-preview-before-rebind.png` 和 `file-preview-rebound.png`。混合基准改用 360 × 270 像素图片以及本地文本和 PNG 文件。对照使用同一测试程序、30 秒定速滚动和同一设备。现有 Server 2025 的位移帧间隔 P95 约 46 毫秒，输入调度间隔接近。当前候选的桌面截图、帧间隔及 Chrome 显示仍待采样。[macOS 媒体卡片参考](panel-reference-evidence-2026-11-26/macos/media-cards-regular-view.png) · [以前的 Windows 媒体卡片](panel-render-evidence-2026-11-26/windows/file-link-previews.png) · [既有定速数据](panel-wheel-2026-11-26.md)

## 启动维护与首屏

候选版在快捷键注册和首屏准备后清理过期的无引用文件。目录扫描在数据库锁外进行，每批最多处理 64 个文件，每次删除前重新检查该文件的 SQLite 引用。显式清空历史与启动时的历史保留期限检查仍走原入口。[启动顺序](../../windows/src/Pasto.Windows/AppController.cs) · [分批清理](../../windows/src/Pasto.Core/ClipboardRepository.cs)

Apple 芯片 macOS 上用同一份一万条历史和 4,096 个过期无引用文件跑三组对照。先启动清理，随即在同一仓库请求首屏。首屏查询中位数从 1,239.96 毫秒降到 17.32 毫秒。旧版三个样本为 313.12 至 1,538.28 毫秒，新版为 17.04 至 18.48 毫秒。每轮都清理了全部 4,096 个文件并保留引用内容。计时范围为 Core 仓库，Windows 热键注册、首帧和实际输入延迟待桌面测量。[六次完整样本](panel-render-evidence-2026-11-26/core-startup-maintenance.json) · [Windows 启动采样程序](../../windows/tests/Pasto.Windows.Tests/PanelPerformance.cs)

## 安装与回归

当前安装包完成安装、卸载、MCP 保存及读取和 93 项 Windows 烟测。Core 161 项通过。实际双击卡片仍会回到同一个记事本输入控件，并只在指定光标处插入一次。[安装与回贴日志](panel-render-evidence-2026-11-26/windows/validation.txt) · [93 项烟测日志](panel-render-evidence-2026-11-26/windows/smoke.txt) · [回贴后截图](panel-render-evidence-2026-11-26/windows/notepad-after.png)

Windows 10／11 客户端、硬件渲染、不同 DPI 和相同尺寸的双端逐帧验收仍需实测。测试口径见 [Windows 移植计划](../../docs/WINDOWS_PORT_PLAN.md)。

## 启用保留期限时的首次启动

设置保留期限后，旧启动流程在注册热键前提交过期记录并立即扫描整个内容目录。只要有过期记录，该步骤就会连同其他无引用文件一起清理。新版先提交历史变化和待清理哈希，首屏优先读取历史。注册热键且首屏准备后，后台每批重新核对最多 64 个哈希的引用，再删除无人引用的文件。重启会继续消费队列。已有内容仍被分组或再次复制引用时，保留文件。[启动顺序](../../windows/src/Pasto.Windows/AppController.cs) · [过期事务与队列](../../windows/src/Pasto.Core/ClipboardRepository.cs) · [首屏准备](../../windows/src/Pasto.Windows/PanelWindow.cs)

Apple 芯片 Mac 从同一份合成库复制六份副本。库内有 10,000 条历史、其中 256 条过期，另有 4,096 个已过期的无引用文件。SQLite 初始化后开始计时，每种方案三次，首屏均正确返回最新 60 条，全部维护完成后保留未过期的文件。

| Core 指标 | 同步清理中位数 | 延后清理中位数 |
| --- | ---: | ---: |
| 应用保留期限 | 255.05 ms | 4.89 ms |
| 应用保留期限并取得首屏 | 258.08 ms | 8.12 ms |
| 全部文件维护完成 | 258.10 ms | 288.33 ms |

首屏与内容维护分别计时，后台维护总时间略长。[六次样本及测试夹具](panel-render-evidence-2026-11-26/core-startup-retention.json)

新的 Windows 用例额外创建 256 条超出七天保留期限的历史。测试分别记录热键注册、首次唤起到正确卡片可见的 WPF 准备帧，并检查过期记录在启动后无法搜索。按键和帧迭代取证及 `startup-retention-first-card.png` 待 Windows 桌面运行。既有 macOS 历史视图可查看首屏样式。[Windows 启动用例](../../windows/tests/Pasto.Windows.Tests/PanelPerformance.cs) · [macOS 首屏参考](panel-reference-evidence-2026-11-26/macos/media-cards-regular-view.png)
