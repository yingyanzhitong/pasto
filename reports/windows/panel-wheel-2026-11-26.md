# Windows 滚轮浏览、翻页与分组响应

## 离屏卡片缓存与滚动长帧

![横向滚动后左侧出现文件卡及连续文本卡的双端历史截图](panel-reference-evidence-2026-11-26/scroll-card-cache-comparison.png)

双端历史截图均已向右滚动，左侧文件卡后是编号从 0124 开始的文本卡。原图的视口宽度、文件预览和选中状态有差异。Windows 图来自之前的桌面实测，候选截图待补。[macOS 原图](interaction-evidence-2026-11-19/macos/14-horizontal.png) · [Windows 原图](panel-wheel-evidence-2026-11-26/windows/14-horizontal.png)

旧版 WPF 卡片列表将视口两侧各一屏纳入控件缓存。候选版两侧各预留两张离屏卡片，仍按像素滚动并回收容器。宽屏上触及的离屏布局和预览工作范围随之缩小。数据分页仍提前一个视口读取，键盘定位按原来的卡片坐标求目标。[WPF 缓存默认值](https://github.com/dotnet/wpf/blob/main/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/VirtualizingPanel.cs#L157-L195) · [Windows 卡片列表](../../windows/src/Pasto.Windows/PanelWindow.xaml)

既有远程桌面采样的滚动移动帧 P95 为 45.70 毫秒，输入定时器 P95 为 45.98 毫秒。候选的两种缓存策略基准使用同一安装包、同样的一万条混合记录和每秒 880 DIP 的滚动请求，并记录初始与峰值容器数量。完整烟测检查横向滚动、下一页、滚回时的选区与焦点。Windows 测试机目前停在系统许可页，候选的实际可见帧与耗时尚未测量。[既有远程采样](panel-wheel-evidence-2026-11-26/windows/candidate.json) · [两种缓存策略的采样代码](../../windows/tests/Pasto.Windows.Tests/PanelPerformance.cs) · [烟测](../../windows/tests/Pasto.Windows.Tests/Program.cs)

## 滚轮和分页

在 macOS 面板，带有横向分量的滚轮事件继续按原方向滚动，纯纵向滚轮重映射为横向浏览。Windows 卡片区现在将纵向滚轮映射到左右，接收原生横向滚轮并按输入增量比例滚动。同一轮调度内的连续滚轮输入合并处理。[macOS 滚轮源码](../../replica/Sources/Pasto/UI/ReplicaNativeCardCollection.swift) · [Windows 横向滚轮消息](https://learn.microsoft.com/en-us/windows/win32/inputdev/wm-mousehwheel)

原先卡片区到末端 300 DIP 才申请下一页。新版保持最少 300 DIP 的提前量，宽视口提前约一个视口读取。接下来的卡片以每批 12 张追加，批间让出 UI 线程给输入和布局。原有选择与横向位置保留。历史未变时重复刷新不再重置已加载页。新查询开始后，旧页停止追加。

| macOS 1.0.8 横向浏览 | Windows 0.1.0 注入纵向和横向滚轮后 |
| --- | --- |
| ![macOS 横向浏览](interaction-evidence-2026-11-19/macos/14-horizontal.png) | ![Windows 滚轮横向浏览](panel-wheel-evidence-2026-11-26/windows/wheel-horizontal.png) |

Windows 烟测分别用 Win32 合成输入送出两种滚轮消息，确认只有横向位置变化。另在距离末端大于 300 DIP 时确认第二页完成加载，当前位置和选择保持，数据库未变时刷新仍保留已加载页。[提前分页截图](panel-wheel-evidence-2026-11-26/windows/page-prefetch.png) · [98 项烟测日志](panel-wheel-evidence-2026-11-26/windows/smoke.txt)

## 首屏复用

默认无筛选的历史和分组首屏通过专用连接读取。每次复用前检查这条连接的 `PRAGMA data_version`，数据库被同进程的其他连接或外部 MCP 写入后，下次读取时失效。快照最多八页，筛选搜索和后续页仍查询数据库。没有改动 SQLite 数据格式。[SQLite 数据版本语义](https://sqlite.org/pragma.html#pragma_data_version)

Core 164 项通过，回归覆盖历史和分组分别命中缓存、第二个仓库新增记录后重新读取，以及移出分组后缓存立即失效。Windows 比对额外采集数据库首屏耗时、热键到 WPF 列表更新、热键到首个有正确卡片的帧，以及定速滚动的输入间隔和移动帧间隔。完整验收目标见 [Windows 移植计划](../../docs/WINDOWS_PORT_PLAN.md)。


## 取证口径

Windows 同机对比使用 Server 2025、1 个逻辑处理器和 WPF Tier 0。两版各用一万条合成记录，滚动按每秒 880 DIP 请求，持续 30 秒。列表已有正确卡片数据和 WPF 开始准备正确卡片帧分别记录。移动帧 P95 同时受定时器调度与界面渲染影响，准备帧和显示器上实际出现像素之间的耗时另需测量。

初版烟测在注入滚轮后未观察到预期的位置变化。修正版从列表本身查找滚动容器，使用 Win32 `SendInput` 分别验证纵向和横向。初版结果仅保留为过程证据。[初版烟测](panel-wheel-evidence-2026-11-26/windows/first-wheel-test.txt) · [旧版性能原始数据](panel-wheel-evidence-2026-11-26/windows/baseline.json) · [初版性能原始数据](panel-wheel-evidence-2026-11-26/windows/preliminary.json)

## 同机性能结果

| 指标 | 旧版 | 新版 |
| --- | ---: | ---: |
| 仓库重复读取首屏 P95 | 0.53 ms | 0.06 ms |
| 切换分组到 WPF 列表收到数据 P95 | 38.89 ms | 21.89 ms |
| 切换分组到正确卡片准备帧 P95 | 68.09 ms | 68.48 ms |
| 搜索到正确卡片准备帧 P95 | 29.70 ms | 12.96 ms |
| 常驻唤起准备帧 P95 | 55.44 ms | 53.51 ms |
| 已启动进程的第一次热键到准备帧，单次 | 435.71 ms | 342.22 ms |
| 定速滚动输入间隔 P95 | 46.24 ms | 45.98 ms |
| 定速滚动移动帧间隔 P95 | 46.29 ms | 45.70 ms |
| 滚动移动帧间隔超过 33.33 ms | 333／1090 帧 | 211／1076 帧 |
| 最长滚动移动帧间隔 | 63.29 ms | 128.00 ms |
| 30 秒实际移动距离 | 26,452 DIP | 26,408 DIP |

首屏读取和列表数据抵达更快，分组卡片准备帧 P95 基本持平。滚动中超过 33.33 毫秒的帧减少，但出现更长的单次停顿。1 vCPU、Tier 0 远程环境中，滚动输入定时器自身的 P95 约 46 毫秒，与移动帧 P95 接近。60 Hz 表现待硬件环境验证。两版第一次热键样本都超过 100 毫秒，计时起点为仓库和测试窗口就绪后的热键发送。Windows 10／11 客户端及硬件渲染待验收。[旧版原始数据](panel-wheel-evidence-2026-11-26/windows/baseline.json) · [新版原始数据](panel-wheel-evidence-2026-11-26/windows/candidate.json)

## 安装和回贴

本轮 x64 安装包在 Windows Server 2025 通过安装、卸载、MCP 数据读写、98 项系统与界面烟测及 Notepad 原光标回贴。双击后读取到的文本精确等于预期，延迟复查未发生第二次插入。单次 266 毫秒样本含两次单击之间的 65 毫秒和观测轮询，不能作为第二次松开到插入的延迟 P95。[验证日志](panel-wheel-evidence-2026-11-26/windows/validation.txt) · [回贴后截图](panel-wheel-evidence-2026-11-26/windows/notepad-after.png)

## 卡片按类型创建正文

候选版在容器进入可视区域或复用时，按内容类型创建卡片正文。文本卡滚入视口时省去图片缩略图、文件预览和链接指南针的控件创建及绑定。链接预览在设置改动时切换正文。Windows 烟测补充了不同类型的可视树检查、滚动后的文本卡检查，以及关闭和重新开启链接预览的用例。[卡片模板](../../windows/src/Pasto.Windows/PanelWindow.xaml) · [Windows 烟测](../../windows/tests/Pasto.Windows.Tests/Program.cs)

同机采样会记录首张文本卡的控件数量、定时滚动输入间隔、WPF 准备帧间隔及偏移发生变化的帧间隔。准备帧对相同的 WPF 渲染时间去重。滑动输入还受定时器调度影响，60 Hz 显示需要对应设备实测。五个工程已交叉编译，候选版的截图及 Windows 耗时待运行。[采样实现](../../windows/tests/Pasto.Windows.Tests/PanelPerformance.cs)

## 细粒度滚轮和缩略图复用

WPF 在布局阶段确认滚动偏移。之前发出滚动请求就丢弃目标位置，后一条滚轮消息可能从旧偏移重新计算。候选版保留待提交位置并累计新消息。确认偏移后释放该位置，搜索重载、键盘定位和关闭面板也会结束待处理的滚轮请求。关闭的预览在滚轮移动期间无需重复清空控件。[Windows 滚轮与布局](../../windows/src/Pasto.Windows/PanelWindow.cs) · [预览状态](../../windows/src/Pasto.Windows/PanelWindow.Preview.cs)

卡片和来源图标使用同一套缩略图读取。小图保留原有像素，较大的图把较长边限制为 360 像素，例如 125 × 500 缩到 90 × 360。同一路径的并行请求共用一次解码，单张卡片回收后仍可给其他等待中的卡片送图。已解码位图按最近使用的顺序保留 64 项。[缩略图源码](../../windows/src/Pasto.Windows/ThumbnailView.cs) · [Windows 尺寸与回收用例](../../windows/tests/Pasto.Windows.Tests/Program.cs)

| 布局状态 | macOS 原生视图 | Windows 待采集 |
| --- | --- | --- |
| 横向偏移为 512 点 | [滚动前](panel-reference-evidence-2026-11-26/macos/wheel-fine-before-view.png) | `wheel-fine-before.png` |
| 向右移动一小段 | [偏移 528 点](panel-reference-evidence-2026-11-26/macos/wheel-fine-after-view.png) | `wheel-fine-after.png` |

macOS 截图通过原生滚动视图的位置取证。后台实例的合成滚轮事件未完成，因而用设定偏移的方式得到两张布局参考。Windows 用例通过系统发送两个滚轮消息，期望实际偏移累加。两个系统会按各自设置换算滚轮步长。[macOS 采集入口](panel-reference-evidence-2026-11-26/CaptureMacReferences.swift)

既有滚动性能采样使用纯文本。新增的混合卡片用例使用同一万条记录规模、滚动距离与输入速率，在被浏览的范围加入图片、文件预览和共用来源图标。两组均分别记录输入间隔、移动帧间隔及超过 33.33 毫秒的移动帧数量。候选版 Windows 帧耗时和两条滚轮消息的实际累计仍待桌面验证。[滚动测试程序](../../windows/tests/Pasto.Windows.Tests/PanelPerformance.cs)
