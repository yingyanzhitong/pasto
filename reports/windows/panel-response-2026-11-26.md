# Pasto Windows 面板交互和响应

对照 macOS 面板后，修正 Windows 在搜索中切换标签时清空查询的问题。搜索覆盖剪贴板与本地分组，切换保留输入焦点和当前查询，清空后回到选中的标签。[macOS 标签与搜索实现](../../replica/Sources/Pasto/UI/ReplicaUIController.swift)

| 路径 | 本轮修改 | 验证范围 |
| --- | --- | --- |
| 首次打开 | 后台预读首屏和标签，首次打开复用结果。只在跨屏时先迁移 HWND 读取 DPI，动画前省掉同步布局。 | Windows 烟测通过，检查窗口隐藏时首屏已就绪，首次唤起使用同一批卡片。 |
| 搜索更新 | 同一轮输入事件合并提交，移除固定的 30 毫秒等待。中文输入法组合完成后检索，旧查询取消，卡片一次性换入并复用相同结果。 | Core 160 项通过。一万条合成记录、125 次混合查询 P95 8.04 毫秒，最大 17.08 毫秒。采样环境为 Apple 芯片 macOS 26.2，Windows 从输入到结果出帧待实测。 |
| 标签切换 | 重用现有标签和菜单，只更新选中态。有搜索时保留查询、焦点和结果。 | Windows 真实按键通过，验收覆盖标签复用、查询焦点和清空后的列表。 [Windows 搜索保留截图](panel-response-evidence-2026-11-26/windows/interactions-group-switch-search.png) |
| 面板收起 | 200 毫秒滑出采用与 macOS 一致的缓入缓出曲线。 | Windows 烟测通过，保留滑入、滑出和滑出途中重开的证据。相同尺寸的 macOS 动画中间帧待补。 |

## 桌面操作截图对照

在 Windows Server 2025 Standard 10.0.26100 x64 上安装本轮开发包，完成安装、运行保护、卸载、MCP 保存与读取，以及 87 项 WPF 界面和系统烟测。Windows 面板截图在 96 DPI 的 Windows 桌面由 WPF 渲染，尺寸 2544 × 324。记事本截图由桌面采集。[安装和回贴结果](panel-response-evidence-2026-11-26/windows/validation.txt) · [87 项日志](panel-response-evidence-2026-11-26/windows/smoke.txt)

| 交互 | macOS 对照 | Windows 本轮实拍 |
| --- | --- | --- |
| 点加号后行内命名 | ![macOS 行内命名](interaction-evidence-2026-11-19/macos/07-group-create.png) | ![Windows 行内命名](panel-response-evidence-2026-11-26/windows/07-group-create.png) |
| 按 Enter 或点空白提交名称 | [名称已提交](interaction-evidence-2026-11-19/macos/08-group-named.png) | [Enter 后](panel-response-evidence-2026-11-26/windows/08-group-named.png) · [点击前](panel-response-evidence-2026-11-26/windows/interactions-group-edit.png) · [点空白后](panel-response-evidence-2026-11-26/windows/interactions-group-after-click.png) |
| 方向键切换分组，保留当前搜索 | [搜索结果](interaction-evidence-2026-11-19/macos/04-search-match.png) · [选中标签](rounded-evidence-2026-11-20/macos/group-selected.png) | [保留查询和焦点](panel-response-evidence-2026-11-26/windows/interactions-group-switch-search.png) · [清空后显示当前分组](panel-response-evidence-2026-11-26/windows/settings-group-shortcut.png) |
| 面板滑入和滑出 | [展开后](interaction-evidence-2026-11-19/macos/01-history.png) · [动画源码](../../replica/Sources/Pasto/UI/ReplicaUIController.swift) | [滑入中间帧](panel-response-evidence-2026-11-26/windows/interactions-sliding-in.png) · [滑出中间帧](panel-response-evidence-2026-11-26/windows/interactions-sliding-out.png) |
| 双击回贴 | [既有输入位置参考](interaction-evidence-2026-11-19/macos/16-paste-target.png) | [原光标](panel-response-evidence-2026-11-26/windows/notepad-before.png) · [选择卡片](panel-response-evidence-2026-11-26/windows/notepad-pasto-panel.png) · [回贴后](panel-response-evidence-2026-11-26/windows/notepad-after.png) |

在记事本里将光标放在 `before|after` 的竖线之后，唤起面板并双击合成卡片，回到同一窗口、同一编辑控件，文档变为 `before|QA-paste-caret-2026after`。延迟后复查仍是完全相同的文本。从发出两次测试点击到读回目标文本为 214 毫秒，包含点击间隔和轮询，不能用来计算第二次点击释放后的 P95。

## 一万条记录的 Windows 性能采样

Windows Server 2025 远程会话，1 个逻辑处理器、WPF 渲染 Tier 0。复测模拟正式应用在热键注册前创建窗口句柄。唤起与分组键使用 Windows 合成键盘事件，搜索从输入框文本变化起算。采样终点为 WPF 开始准备包含目标状态的帧。滚动采集 30 秒，报告 WPF 帧回调间隔。

| 项目 | 样本 | P95 | 最大值 |
| --- | ---: | ---: | ---: |
| 热键到包含首屏卡片的准备帧 | 100 | 57.69 ms | 70.83 ms |
| 方向键到标签选中反馈 | 100 | 2.22 ms | 7.65 ms |
| 方向键到正确卡片的准备帧 | 100 | 68.68 ms | 82.77 ms |
| 搜索输入变化到正确结果的准备帧 | 100 | 26.45 ms | 139.38 ms |
| 横向滚动帧间隔 | 693 | 63.83 ms | 96.98 ms |

第一次打开为 420.09 毫秒。滚动 693 帧中有 476 帧间隔超过 33.33 毫秒。早一轮在热键时才创建 HWND，首开 312.99 毫秒，滚动 P95 62.68 毫秒。启动路径不同，两个单次首开值无法用于判断优化幅度。重复测得的远程滚动长帧仍需处理，并在 Windows 10／11 客户端分别验证。[按正式启动顺序采样](panel-response-evidence-2026-11-26/windows/performance-prewarmed-hwnd.json) · [首轮采样](panel-response-evidence-2026-11-26/windows/performance.json)

## 仍需对齐的细节

下述差异来自该安装包。后续构建已更新指南针、链接路径和文件缩略图。见[渲染与卡片预览对照](panel-render-2026-11-26.md)。

这次取证同时确认了两处仍可见的差异。macOS 链接缺省图标为指南针，Windows 仍显示定位针。macOS 的文本文件卡片显示文件内容缩略图，Windows 仍用文件图标和文件名。可在同一套混合卡片中直接对照。[macOS 混合卡片](interaction-evidence-2026-11-19/macos/01-history.png) · [Windows 滑出帧中的混合卡片](panel-response-evidence-2026-11-26/windows/interactions-sliding-out.png)

Windows 10 22H2 x64 与 Windows 11 x64 的首帧、搜索结果、标签反馈、滚动长帧和文本实际写入耗时须分别记录。macOS 状态图见[逐项交互截图](interaction-matrix-2026-11-19.md)。行内建组、双击回贴和前轮证据见[主面板交互对照](panel-interactions-2026-11-23.md)。完整验收口径见[移植计划](../../docs/WINDOWS_PORT_PLAN.md)。

## 连续复制期间的浏览响应

Windows 原来在每条保存完成通知上发起整页重载。连续通知可能取消前一次列表读取，还会按索引把同一张卡片重新绑定到不同容器。候选版在后台调度中合并待刷新通知。当前查询或分页进行时，采集刷新等当前加载结束。更新到达后按记录 ID 复用现有卡片，新增的记录插入，重新复制的记录移动。浏览的位置以完整列表中的偏移保存，选区和搜索焦点继续有效。手动换组和搜索沿用独立的交互流程。[macOS 快照调度](../../replica/Sources/Pasto/UI/ReplicaNativeCardCollection.swift) · [Windows 采集通知](../../windows/src/Pasto.Windows/AppController.cs) · [Windows 卡片更新](../../windows/src/Pasto.Windows/PanelWindow.CaptureRefresh.cs)

Windows 用例在 18 条合成搜索结果中选中一张并横向滚动，随后保存三条记录，在同一轮提交三次刷新通知。预期集合只插入三次，搜索焦点、同一个卡片实例及横向偏移保留。再复制一张既有卡片，验证原实例移动到首位；在待刷新时更改搜索，验证新查询优先。测试计时从请求刷新到布局回调，包含等待可见结果的轮询间隔。Windows 端耗时和截图待桌面运行。[Windows 用例](../../windows/tests/Pasto.Windows.Tests/Program.cs)

macOS 原生历史参考使用同样的 18 条基础文本和三条新增文本。两次采图均为 3024 × 664 像素。新增后原来选中的第 13 号卡片仍被选中，视口横向偏移实测为 512 → 512 点。新增把同一卡片移到视口右侧。隔离环境下，开启 macOS 搜索后新增项未在等待窗口内稳定返回，原生前后图采自历史列表。Windows 用例额外保持搜索框焦点，工具栏和选框颜色随之不同。[macOS 采集源码](panel-reference-evidence-2026-11-26/CaptureMacReferences.swift)

| 状态 | macOS 历史视图 | Windows 搜索用例待采集 |
| --- | --- | --- |
| 已选中并滚动到中途 | [复制前](panel-reference-evidence-2026-11-26/macos/capture-burst-before-view.png) | `capture-burst-before.png` |
| 新增三条记录并保留原选区 | [复制后](panel-reference-evidence-2026-11-26/macos/capture-burst-after-view.png) | `capture-burst-after.png` |

## 写回文件卡片期间生成预览

写回只更新历史时间。Windows 的大小和缩略图任务继续按原始采集时间核对卡片，保存大小时使用当前历史时间供卡片和独立预览读取。同一路径从系统剪贴板重新采集时，旧任务仍会过期。SQLite 回归覆盖两次写回期间陆续保存大小和缩略图，以及同路径再次采集后的旧任务拒绝。[文件快照读取和写入](../../windows/src/Pasto.Core/ClipboardRepository.FileCardSnapshot.cs) · [SQLite 回归](../../windows/tests/Pasto.Core.Tests/Program.cs) · [面板与文件卡片对照图](rounded-surfaces-2026-11-20.md#面板底色和文件卡片复核)

## 剪贴板占用时的双击回贴

![macOS 和 Windows 回贴完成后的历史截图，均显示原编辑器的文本](panel-reference-evidence-2026-11-26/direct-paste-busy-comparison.png)

两张历史截图裁取原编辑器首行。macOS 使用合成测试输入框，Windows 记事本保留了原光标前后的文字，所选内容插入一次。两端使用各自的合成记录。[macOS 原图](interaction-evidence-2026-11-19/macos/16-paste-target.png) · [Windows 原图](panel-response-evidence-2026-11-26/windows/notepad-after.png)

随候选安装包提供的 WPF 10.0.14 将剪贴板写入交给共享 OLE 实现。剪贴板被占用时，旧路径会在剪贴板线程上按 100 毫秒间隔同步重试。候选针对直接回贴拆分发布与持久化，系统报告剪贴板无法打开时异步等候并重试。每次发布前重新检查请求与序号，持久化前检查剪贴板对象的归属。发送回贴时继续核对目标窗口、焦点及剪贴板序号。[WPF 10.0.14 入口](https://raw.githubusercontent.com/dotnet/wpf/v10.0.14/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/clipboard.cs) · [共享剪贴板实现](https://source.dot.net/System.Private.Windows.Core/System/Private/Windows/Ole/ClipboardCore.cs.html) · [OLE 对象归属](https://learn.microsoft.com/en-us/windows/win32/api/ole2/nf-ole2-oleiscurrentclipboard) · [Windows 写入实现](../../windows/src/Pasto.Windows/ClipboardService.cs)

macOS 主机执行了同一份重试代码的五个受控用例，覆盖立即成功、占用后恢复、延迟期间取消、其他错误立即返回，以及持续占用到期返回。持续占用样本约 1,019 毫秒。该耗时来自模拟忙碌返回值。真实 Windows 用例打开并持有系统剪贴板，等待旧请求先退出，再放行新请求，并检查后者只提交一次且线程退出后仍可读取 RTF。Windows 测试机还在安装许可页，真实占用、原输入框的延迟和候选截图待测。[受控检查日志](panel-reference-evidence-2026-11-26/direct-paste-busy-retry-check.log) · [重试实现](../../windows/src/Pasto.Windows/ClipboardBusyRetry.cs) · [Windows 占用用例](../../windows/tests/Pasto.Windows.Tests/ClipboardBusyEvidence.cs)

## 键盘跳到末项的末页读取

![macOS 原生末项截图与 Windows 候选布局示意，均对照最右端的文本卡选中](panel-reference-evidence-2026-11-26/end-tail-reverse-comparison.png)

macOS 原生图展示键盘跳到末项后，最右侧的 `0062` 文本卡已被选中。下图用同一组记录表现 Windows 候选的末项选中状态，Windows 原生画面待采集。[macOS 原图](panel-reference-evidence-2026-11-26/macos/cards-end-of-history-view.png) · [macOS 键盘导航](../../replica/Sources/Pasto/UI/OriginalCollectionNavigation.swift)

Windows 通过反转排序条件，从末尾直接取最多 120 张卡片，再按正常顺序交给面板。总数和末页在一个读事务中取得。用例核对混合搜索、手动排序和分组筛选的末尾 120 张，以及绝对起始位置和末项索引。[SQLite 索引倒向扫描](https://www.sqlite.org/queryplanner.html#sorting_by_index) · [末页读取](../../windows/src/Pasto.Core/ClipboardRepository.CardLocation.cs) · [Core 回归](../../windows/tests/Pasto.Core.Tests/Program.cs)

macOS 26.2 ARM64 上对同一份数据交替运行两版 Core，每个场景各取 100 个样本。计时涵盖获取总数及读取末页。每次都将返回的摘要和完整结果末尾 120 张逐项比较，含条目内容及顺序。[原始样本和程序集哈希](panel-response-evidence-2026-11-26/core/end-tail-reverse-read.json)

| 范围 | 条数 | 旧版 P95 | 候选 P95 |
| --- | ---: | ---: | ---: |
| 剪贴板历史 | 10,000 | 1.84 ms | 0.82 ms |
| 文本搜索，含仅分组项 | 10,140 | 9.72 ms | 7.69 ms |
| 含手动排序的分组 | 140 | 0.65 ms | 0.69 ms |

Windows 测试盘保留 End 到末项可见、向前翻页、Home、Shift+Home 及紧接 End 的 Enter 回贴用例。Windows 测试机仍停在安装许可页，候选版键盘到出帧和回贴耗时待桌面实测。[键盘用例及原图索引](panel-interaction-retest-2026-11-26.md#键盘跳转到首尾) · [Windows 端采样](../../windows/tests/Pasto.Windows.Tests/PanelPerformance.cs)

## 多页搜索收窄与选区更新

![双端历史截图，聚焦搜索框并匹配同一条合成记录](panel-reference-evidence-2026-11-26/search-selection-prefix-comparison.png)

两张原图是「合成记录 0124」命中一条卡片的历史状态，选框样式来自当时的版本。多页收窄候选的截图由 Windows 用例另行采集。[macOS 原图](interaction-evidence-2026-11-19/macos/04-search-match.png) · [Windows 原图](interaction-evidence-2026-11-19/windows/04-search-match.png)

在搜索末尾追加文字、两边完整结果都未知且筛选条件相同时，先读取新查询的 ID，再把旧查询限制到新结果数加 301。若旧查询已超过数量差阈值，就可选择首项。其余情况按原次序计算准确的插入、删除和移动数量并保留命中的选区。回归用例覆盖从 400 项收窄到 100 项时保留位于索引 99 的选中记录，以及差异达到 301 项时选择首项。[macOS 差异阈值](../../replica/Sources/PastoCore/OriginalCollectionSnapshot.swift) · [Windows 比较实现](../../windows/src/Pasto.Core/ClipboardRepository.Selection.cs) · [Core 回归](../../windows/tests/Pasto.Core.Tests/Program.cs)

在 macOS 26.2 ARM64 上对同一万条合成记录交替运行旧版和新版 Core。每种情况、每个版本各取 100 个样本，计时包括读取首屏 60 条和计算完整选区更新。数据为数据库层测量。[原始样本及程序集哈希](panel-response-evidence-2026-11-26/core/search-selection-prefix.json)

| 路径 | 旧版 P95 | 候选 P95 |
| --- | ---: | ---: |
| 历史进入搜索，从 10,000 条收窄至 100 条 | 6.51 ms | 2.75 ms |
| 现有关键词追加字符，从 10,000 条收窄至 100 条 | 9.07 ms | 8.57 ms |
| 追加字符后仍匹配原有的 10,000 条 | 24.92 ms | 24.36 ms |
| 删减字符，从 100 条放宽至 10,000 条 | 12.89 ms | 12.86 ms |

Windows 烟测从 125 条结果中保留分页之外的选区，在搜索框末尾键入字符，将结果收窄到 100 条，使同一个选中项进入首屏。用例记录追加输入到该项可见的准备帧并保存截图。Windows 测试机仍停在安装许可页，实际画面和端到端延迟待测。[Windows 烟测](../../windows/tests/Pasto.Windows.Tests/Program.cs)

## 全局热键唤起的调度顺序

![主面板展开且第一张图片卡选中的双端历史实拍](panel-reference-evidence-2026-11-26/hotkey-priority-comparison.png)

两端原图均为主面板展开且首张图片卡选中，随后可见链接、文件和编号 0124 起的文本卡。截图来自历史版本，显示各自的图片、卡头和文件预览。候选调度顺序和耗时需以桌面用例确认。[macOS 原图](interaction-evidence-2026-11-19/macos/01-history.png) · [Windows 原图](interaction-evidence-2026-11-19/windows/01-history.png)

Windows 收到 `WM_HOTKEY` 后，旧版把主面板和 Stack 的打开或关闭放在后台优先级。候选将这两条命令排到 WPF 的输入优先级，可先于等待中的后台通知执行。设置正在录入快捷键时先处理录入。既有远程采样中，启动后第一次热键到准备帧为 342.22 毫秒，常驻唤起 P95 为 53.51 毫秒。这两个历史数字包含窗口处理和帧准备，无法用于计算本次队列改动的收益。[Windows 热键消息](https://learn.microsoft.com/en-us/windows/win32/inputdev/wm-hotkey) · [WPF 调度优先级](https://learn.microsoft.com/en-us/dotnet/api/system.windows.threading.dispatcherpriority?view=windowsdesktop-10.0) · [旧桌面采样](panel-wheel-evidence-2026-11-26/windows/candidate.json) · [候选调度代码](../../windows/src/Pasto.Windows/AppController.cs)

桌面用例向 Windows 发送两种真实热键，在应用的窗口处理各条消息前安排一项后台工作，再检查对应窗口是否先打开。它同时检查历史卡片区已取得键盘焦点，记录送键到 WPF 准备帧的时间。两张截图分别保存为 `hotkey-priority-history.png` 和 `hotkey-priority-stack.png`。Windows 测试机仍停在安装许可页，候选版的截图和耗时待实测。[桌面用例](../../windows/tests/Pasto.Windows.Tests/PanelToggleEvidence.cs)

## 主面板系统亚克力

![浅色历史面板展开并选中首张图片，附平台与版本标注。](panel-reference-evidence-2026-11-26/native-backdrop-comparison.png)

两张原图对应浅色历史面板展开、首张图片选中的状态，采集时分辨率和图片内容不同。macOS 图包含原生玻璃背景，Windows 图来自较早的 WPF 灰底。原图可核对各自的底色和边缘。新候选的合成图待 Windows 桌面采集。[macOS 原图](rounded-evidence-2026-11-20/macos/history.png) · [Windows 原图](rounded-evidence-2026-11-20/windows/history.png)

候选在 Windows 11 22H2 及以上提供可选系统亚克力，由 DWM 在同一个连续圆角内合成背景。现有 WPF 面板继续处理键盘、鼠标和卡片布局。亚克力在展开完成后排队应用，沿用面板路径，移动与收起时隐藏。应用侧没有逐帧截屏和模糊计算。系统拒绝材质、关闭透明效果或设置为从屏幕共享隐藏时，使用相应灰底。安装包默认使用灰底，亚克力的叠色取值为本轮候选参数。[Windows 背景实现](../../windows/src/Pasto.Windows/PanelWindow.Backdrop.cs) · [原生窗口与裁剪](../../windows/src/Pasto.Windows/PanelAcrylicBackdrop.cs) · [DWM 系统背景属性](https://learn.microsoft.com/en-us/windows/win32/api/dwmapi/ne-dwmapi-dwm_systembackdrop_type)

Windows 测试盘让同一个面板在蓝橙双色背景上分别使用灰底和候选材质。截图与 11 个边界取样点共同区分清晰边界、模糊过渡和实色退回。用例还检查两个圆角外是否露出原背景，确认前台窗口、键盘焦点和选区保留，并检查透明效果、屏幕共享和收起是否同步隐藏材质。混合媒体性能用例用同一批数据采集两种材质下的首帧、分组、搜索和滚动。Windows 测试机仍停在系统许可页。模糊合成、多屏 DPI、动画材质切换、点击和滚动耗时待实测。[桌面用例](../../windows/tests/Pasto.Windows.Tests/PanelBackdropEvidence.cs) · [性能用例](../../windows/tests/Pasto.Windows.Tests/PanelPerformance.cs) · [调试启动方式](../../windows/README.md)

## 搜索过渡中的标签名称

![展开与收起中间帧的标题对照，每组分别使用 macOS 原生过渡帧及相同透明度的 Windows 候选示意。](panel-reference-evidence-2026-11-26/group-title-transition-comparison.png)

macOS 26.2 的同一张原生工具栏采集了展开、收起和终态。展开样本中，剪贴板和分组名称都约为 69% 不透明。收起样本中，两者都约为 29%。离屏展示层测得两个标签框宽为 78 和 88 点，名称隐藏后的布局仍保留该宽度。增加至 12 个标签后，这两个标签的宽度在展开、收起和隐藏名称后三个状态也保持一致。[展开中](panel-reference-evidence-2026-11-26/macos/group-title-transition-opening-presentation.png) · [收起中](panel-reference-evidence-2026-11-26/macos/group-title-transition-closing-presentation.png) · [紧凑终态](panel-reference-evidence-2026-11-26/macos/group-title-transition-opened.png) · [原生采样日志](panel-reference-evidence-2026-11-26/group-title-transition-macos.log) · [12 标签终态](panel-reference-evidence-2026-11-26/macos/group-title-transition-many-opened.png) · [12 标签复测日志](panel-reference-evidence-2026-11-26/group-title-transition-many-tabs.log)

Windows 按实测保留标签宽度。剪贴板和分组的名称共用一条 250 毫秒缓出动画，文字逐渐隐藏时继续占用原有空间，图标持续可见。动画复用现有控件和布局。展开开始就按搜索模式处理点击，淡出的名称不会进入改名。收起开始即交还输入，并恢复名称。[Windows 标签布局](../../windows/src/Pasto.Windows/PanelWindow.xaml) · [搜索过渡](../../windows/src/Pasto.Windows/PanelWindow.SearchToolbar.cs) · [WPF 属性继承](https://learn.microsoft.com/en-us/dotnet/desktop/wpf/properties/property-value-inheritance)

桌面用例检查标题淡化、动画前后的宽度、搜索输入，以及动画期间双击名称的处理。实际 Windows 中间帧、点击耗时和双端隐藏名称后的间距待桌面复测。Windows 会话仍停在系统安装许可页。[Windows 桌面用例](../../windows/tests/Pasto.Windows.Tests/Program.cs)

## 搜索工具栏交叉过渡

![搜索展开与收起的中间帧。macOS 为原生动画展示层，Windows 为对应透明度的候选布局示意。](panel-reference-evidence-2026-11-26/search-crossfade-comparison.png)

macOS 26.2 在同一原生 AppKit 面板展开再收起搜索。这次直接采样正在动画的 Core Animation 展示层。展开样本放大镜透明度约 69%，搜索框约 31%。收起样本分别约 28% 和 72%。两种状态取图时原生控件同时可见。这组图使用离屏材质。[展开帧](panel-reference-evidence-2026-11-26/macos/search-crossfade-opening-presentation.png) · [收起帧](panel-reference-evidence-2026-11-26/macos/search-crossfade-closing-presentation.png) · [展开前](panel-reference-evidence-2026-11-26/macos/search-crossfade-closed.png) · [展开后](panel-reference-evidence-2026-11-26/macos/search-crossfade-opened.png) · [透明度实测](panel-reference-evidence-2026-11-26/search-crossfade-macos.log)

Windows 候选让放大镜和搜索框从当前的透明度交叉过渡，搜索框宽度和标签的位移同时使用 250 毫秒缓出。外层预留的搜索槽一次切到目标宽度，后续宽度变化限于搜索框。打开时可立即输入，关闭时立即清空查询并切换鼠标命中及键盘焦点。系统关闭动画时直接使用最终状态。该候选的标签名称直接隐藏，后续候选加入了上节的淡化动画。[Windows 过渡代码](../../windows/src/Pasto.Windows/PanelWindow.SearchToolbar.cs) · [macOS 搜索栏](../../replica/Sources/Pasto/UI/OriginalPanelToolbar.swift) · [macOS 标签](../../replica/Sources/Pasto/UI/OriginalPinboardTabTitle.swift) · [WPF 渲染位移](https://learn.microsoft.com/en-us/dotnet/desktop/wpf/graphics-multimedia/transforms-overview)

Windows 桌面用例在两个控件都处于淡入淡出时检查搜索框宽度、键盘焦点、点击命中和查询清空，分别采集展开与收起的中间帧。Windows 测试机停在系统安装许可页，实际中间帧和响应耗时待测。[Windows 桌面用例](../../windows/tests/Pasto.Windows.Tests/Program.cs)

## 新复制取代旧回贴后的面板焦点

![新复制后松开鼠标的面板。上排是 macOS 原生截图，下排是 Windows 候选布局。](panel-reference-evidence-2026-11-26/paste-superseded-focus-comparison.png)

macOS 26.2 使用同一个离屏 AppKit 面板和隔离的具名剪贴板。双击第二次按下时只提交一次图片，随后在松手前复制「新复制的文本」。新文本来到历史首位，图片仍被选中。松手后剪贴板仍保留新文本，主机前台应用保持原样。底色来自离屏渲染。[复制前](panel-reference-evidence-2026-11-26/macos/paste-superseded-before.png) · [按住时](panel-reference-evidence-2026-11-26/macos/paste-superseded-held.png) · [松手后](panel-reference-evidence-2026-11-26/macos/paste-superseded-released.png) · [macOS 日志](panel-reference-evidence-2026-11-26/paste-superseded-macos.log)

Windows 候选在旧剪贴板写入失效时同时结束焦点等待。松开时也会检查写入是否已失败，再决定是否交还焦点。正常回贴的内容准备仍与焦点交接并行，两项完成后才发送粘贴。受控环境用生产调度与焦点交接逻辑核对了按住时写入失效、松开前已有终止结果、正常回贴、普通复制及 Stack 五条路径。[Windows 生产实现](../../windows/src/Pasto.Windows/AppController.cs) · [受控检查日志](panel-reference-evidence-2026-11-26/paste-superseded-focus-checks.txt) · [原 Task.WhenAll 语义](https://learn.microsoft.com/en-us/dotnet/api/system.threading.tasks.task.whenall)

Windows 桌面用例暂停图片解码，按住双击的第二下时写入新文本，再放行旧请求。用例在松手前检查旧请求已经结束，松手后检查焦点、剪贴板序号和输入框，保留原输入框及两种面板状态截图。测试机会话停在系统安装许可页，实际截图和结束耗时待桌面采集。[Windows 桌面用例](../../windows/tests/Pasto.Windows.Tests/PasteReopenEvidence.cs)

## 向左跨页的选区和回贴

![两次左方向键后选中 0060。上方为 macOS 原生截图，下方为 Windows 候选布局示意。](panel-reference-evidence-2026-11-26/earlier-card-page-comparison.png)

macOS 26.2 在 189 条合成记录中依次向左选中 0058、0059、0060。首尾两张截图使用同一离屏 AppKit 面板，选中卡片均距滚动视口左缘 60 点，宽 232 点。图上方保留原生卡片、布局和选框，底色为离屏渲染结果。[移动前原图](panel-reference-evidence-2026-11-26/macos/earlier-card-page-before.png) · [移动后原图](panel-reference-evidence-2026-11-26/macos/earlier-card-page-after.png) · [原生位置记录](panel-reference-evidence-2026-11-26/earlier-card-page-macos.log)

Windows 候选从相邻位置开始，每批最多补入 12 张。每批更新当前已加载范围和滚动偏移，再接续等待中的按键。目标卡片进入列表后即可执行之后的 Enter，剩余批次让输入和准备帧先处理。[Windows 分批加载](../../windows/src/Pasto.Windows/PanelWindow.cs) · [方向键与选区](../../windows/src/Pasto.Windows/PanelWindow.Selection.cs) · [WPF 调度优先级](https://learn.microsoft.com/en-us/dotnet/api/system.windows.threading.dispatcherpriority)

桌面用例从仅加载末尾 120 张时的边界连按两次左键及 Enter，核对回贴的是第二次命中的卡片、只派发一次且发生在全部 60 张补入之前。随后检查完整顺序并采集选框已出现的画面。Windows 测试机停在系统安装许可页，实际截图和跨页耗时待采集。[Windows 桌面用例](../../windows/tests/Pasto.Windows.Tests/Program.cs)

## 图片和来源图标换入时的测量

![同尺寸的选中图片卡片。上排为 macOS 对应内容的原生截图，下排为 Windows 换绑前后示意。](panel-reference-evidence-2026-11-26/card-bitmap-rebind-comparison.png)

图片缩略图和来源图标的绘制尺寸来自卡片的布局。Windows 原先给这两个控件设置 `Image.Source`，该属性会请求重新测量。候选将已加载的位图交给只影响绘制的属性，保留原有尺寸、裁切和滚动回收路径。单独打开的图片预览沿用 WPF 的图片尺寸计算。[Windows 位图绑定](../../windows/src/Pasto.Windows/ThumbnailView.cs) · [WPF Image.Source 元数据](https://github.com/dotnet/wpf/blob/main/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/Image.cs#L95-L105)

图上排用同一原生面板中两张图片卡片的选中截图作外观参考。下排展示 Windows 验证用例在同一张卡片上替换两份缓存位图的预期状态。用例在属性写入后立即核对两个控件仍处于已测量状态，并在出帧时检查实际尺寸、来源图标位置和卡头颜色。Windows 会话停在系统安装许可页，候选版的换绑截图、首帧和混合媒体滚动耗时待实测。[macOS 蓝色卡原图](panel-reference-evidence-2026-11-26/macos/source-icon-rebind-preset.png) · [macOS 绿色卡原图](panel-reference-evidence-2026-11-26/macos/source-icon-rebind-sampled.png) · [Windows 桌面用例](../../windows/tests/Pasto.Windows.Tests/SourceIconRebindEvidence.cs)

## 紧凑卡头的未知来源占位

![三种选中图片卡片的对比图。上方为 macOS 原生截图，下方为 Windows 候选示意。](panel-reference-evidence-2026-11-26/source-icon-placeholder-comparison.png)

macOS 26.2 在同一个原生面板中使用相同的卡片尺寸采集三种状态。来源未知的卡头显示灰色剪贴板图标。来源已识别为 Notepad 且暂无图标时，卡头右侧留空。把来源未知的卡片加入分组后，原来的位置显示分组色点。[来源未知原图](panel-reference-evidence-2026-11-26/macos/source-icon-placeholder-unknown.png) · [已识别应用原图](panel-reference-evidence-2026-11-26/macos/source-icon-placeholder-pending.png) · [加入分组原图](panel-reference-evidence-2026-11-26/macos/source-icon-placeholder-grouped.png) · [macOS 采集日志](panel-reference-evidence-2026-11-26/source-icon-placeholder-macos.log)

Windows 候选将重绘的灰色图标放到紧凑卡头现有的 20 点图标区域，保留 8 点右距。所有未知来源卡片复用同一份冻结的矢量画刷，图标显示路径无需读取文件或解码位图。应用已识别时沿用原图标加载逻辑，分组卡片显示色点。六项受控来源判定和 XAML 绑定检查通过。[来源判定](../../windows/src/Pasto.Windows/CardAppearanceConverter.cs) · [Windows 卡头布局](../../windows/src/Pasto.Windows/PanelWindow.xaml) · [检查日志](panel-reference-evidence-2026-11-26/source-icon-placeholder-checks.txt) · [WPF 冻结资源说明](https://learn.microsoft.com/en-us/dotnet/desktop/wpf/advanced/presentationoptions-freeze-attribute)

Windows 桌面用例已加入相同的三种截图状态。测试会话目前停在 Windows 安装许可页，Windows 原生截图和卡头复用耗时待采集。上图下排是候选布局示意。[Windows 桌面用例](../../windows/tests/Pasto.Windows.Tests/SourceIconRebindEvidence.cs)

## 卡头来源图标的尺寸和裁切

![同一个来源图标在常规与紧凑卡头中的对照。上方是 macOS 原生截图，下方是 Windows 候选布局示意。](panel-reference-evidence-2026-11-26/source-icon-layout-comparison.png)

macOS 26.2 原生面板用同一个合成实色来源图标测量边界。2× 常规图中可见图标为 124 × 96 像素，对应 62 × 48 点。2× 紧凑图中可见 40 × 40 像素，对应 20 × 20 点，右侧有 8 点间距。[常规原图](panel-reference-evidence-2026-11-26/macos/source-icon-layout-regular.png) · [紧凑原图](panel-reference-evidence-2026-11-26/macos/source-icon-layout-compact.png) · [像素测量日志](panel-reference-evidence-2026-11-26/source-icon-layout-macos.log) · [macOS 卡头布局](../../replica/Sources/Pasto/UI/PanelViews.swift)

Windows 候选在 48、52、56 点常规卡头分别使用 76、80、84 点的绘制方框，上下及右缘各裁切 14 点。紧凑卡头完整显示 20 点图标，右侧留 8 点。控件沿用已经冻结的位图，每次绘制提交一次目标矩形，裁切由控件边界完成。宿主执行生产尺寸函数和 XAML 绑定检查通过。这一轮候选的未知来源紧凑卡片留空，后续修复见上方对照。[Windows 来源图标](../../windows/src/Pasto.Windows/SourceIconView.cs) · [尺寸检查日志](panel-reference-evidence-2026-11-26/source-icon-layout-checks.txt) · [WPF 图像绘制入口](https://github.com/dotnet/wpf/blob/main/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/Image.cs)

Windows x64 应用和桌面用例交叉编译通过。桌面用例检查实际图标视口、紧凑右距和颜色换绑首帧。Windows 测试机仍在系统安装许可页，原生裁切边缘和混合 DPI 待测。[Windows 桌面用例](../../windows/tests/Pasto.Windows.Tests/SourceIconRebindEvidence.cs)

## 图片卡片来源图标和卡头颜色

![选中图片卡片的局部对照。三列分别为 Chrome 预设色、图标取色和无图标。上方是 macOS 原生截图，下方是 Windows 候选布局示意。](panel-reference-evidence-2026-11-26/source-icon-rebind-comparison.png)

macOS 26.2 在同一个原生面板选择三张 120 × 90 的合成图片。Chrome 卡头由预设得出 `#4285F4`，第二张由同一 64 × 64 合成来源图标得出 `#0EC781`，没有图标的第三张显示中性灰。图中同时保留当前几何差异。macOS 常规卡头在右缘裁切大图标，Windows 常规卡头使用完整的 30 点图标。[预设色原图](panel-reference-evidence-2026-11-26/macos/source-icon-rebind-preset.png) · [图标取色原图](panel-reference-evidence-2026-11-26/macos/source-icon-rebind-sampled.png) · [无图标原图](panel-reference-evidence-2026-11-26/macos/source-icon-rebind-missing.png) · [原生检查日志](panel-reference-evidence-2026-11-26/source-icon-rebind-macos.log)

Windows 候选按同一条记录传入来源名称和图标路径。缓存已就绪时直接更新当前位图和卡头颜色。同图标改用已知应用名时可复用位图，已经完成的读取释放取消对象。九项受控检查执行生产绑定入口和读取交付逻辑，覆盖一次提交颜色、缺图回退、旧解码取消及资源释放。[来源绑定](../../windows/src/Pasto.Windows/SourceIconView.cs) · [缩略图更新](../../windows/src/Pasto.Windows/ThumbnailView.cs) · [受控检查日志](panel-reference-evidence-2026-11-26/source-icon-rebind-checks.txt)

Windows x64 应用和桌面用例交叉编译通过。桌面用例测量换绑到准备帧的耗时并核对颜色属性通知。Windows 测试机仍停在系统安装许可页，Windows 原生截图、颜色属性通知和实际首帧耗时待测。[Windows 桌面用例](../../windows/tests/Pasto.Windows.Tests/SourceIconRebindEvidence.cs)

## 链接封面和名称换绑

![相同的长封面、方形图标与无图链接。三列依次为预览开启、关闭和重新开启。上方为 macOS 原生截图局部，下方为 Windows 候选布局示意。](panel-reference-evidence-2026-11-26/link-artwork-rebind-comparison.png)

macOS 26.2 在同一原生面板显示三张链接卡片，记录图案开启、关闭、重新开启。关闭图案后保留名称与完整网址。重新打开后，首张封面中 420 × 218 像素的区域逐像素恢复。无图链接再次显示指南针。[开启原图](panel-reference-evidence-2026-11-26/macos/link-artwork-rebind-enabled.png) · [关闭原图](panel-reference-evidence-2026-11-26/macos/link-artwork-rebind-disabled.png) · [重新开启原图](panel-reference-evidence-2026-11-26/macos/link-artwork-rebind-reenabled.png) · [原生检查日志](panel-reference-evidence-2026-11-26/link-artwork-rebind-macos.log)

Windows 候选按已存 HTML 路径和完整目标地址查找图案。匹配缓存时，封面和名称直接提交，不先清空。已缓存的无图结果清除上一个位图并恢复指南针。缓存缺失时先显示当前链接的占位，再后台读取。宿主用生产解析、缓存和换绑逻辑执行十项检查，从已缓存的长封面换到方形图标时图案和名称各更新一次。[图案控件](../../windows/src/Pasto.Windows/LinkArtworkView.cs) · [名称控件](../../windows/src/Pasto.Windows/SavedLinkNameLabel.cs) · [受控检查日志](panel-reference-evidence-2026-11-26/link-artwork-rebind-checks.txt)

Windows x64 应用及桌面用例交叉编译通过。桌面用例会监听实际控件的换绑更新，检查重新开启后的位图复用，采集三个设置状态，并分别记录首次出图和重新开启到准备帧的耗时。Windows 测试机仍在系统安装许可页，实拍和首帧耗时待测。[Windows 桌面用例](../../windows/tests/Pasto.Windows.Tests/SavedLinkArtworkEvidence.cs)

## 富文本卡片滚回首屏

![选中卡片的局部对照。三列分别为首屏富文本、跳到列表末尾、返回首屏。上方为 macOS 原生截图，下方为 Windows 候选布局示意。](panel-reference-evidence-2026-11-26/rich-card-rebind-comparison.png)

macOS 26.2 用 80 张普通文本和一张富文本在隔离的原生面板切换选区。横向偏移为 0、19264、0 点。首张富文本在末尾不可见，返回后原生卡片重新呈现。返回前后，格式化正文的 342 × 107 像素区域和字符数的 204 × 52 像素区域逐像素一致。原始 RTF 写回到私有剪贴板后与输入字节一致。[首屏原图](panel-reference-evidence-2026-11-26/macos/rich-card-rebind-first.png) · [末尾原图](panel-reference-evidence-2026-11-26/macos/rich-card-rebind-away.png) · [返回原图](panel-reference-evidence-2026-11-26/macos/rich-card-rebind-returned.png) · [原生检查日志](panel-reference-evidence-2026-11-26/rich-card-rebind-macos.log)

Windows 候选命中已解析格式时直接提交格式化正文、配色和字符数，省去旧路径在同一轮先写纯文本摘要的更新。缓存缺失时先显示摘要。普通文本仍清除上一张卡片的格式，隐藏或重新绑定会取消旧读取。宿主用控件替身执行生产换绑路径和缓存，九项检查通过，包括缓存命中、空格式、重新绑定和取消。[Windows 换绑代码](../../windows/src/Pasto.Windows/RichTextCardBody.cs) · [受控检查日志](panel-reference-evidence-2026-11-26/rich-card-rebind-checks.txt)

Windows x64 应用及桌面用例交叉编译通过。桌面用例检查格式化页脚只提交一次、旧配色清除、首次显示与返回首屏的准备帧，并保留完整面板截图。Windows 测试机仍在系统安装许可页，实拍和耗时待测。[Windows 桌面用例](../../windows/tests/Pasto.Windows.Tests/RichPreviewAppearance.cs)

## 满页分组切换

![分组切换对照。三列分别为剪贴板、切换到分组、返回剪贴板。上方为 macOS 原生截图，下方为 Windows 候选布局示意。](panel-reference-evidence-2026-11-26/group-page-switch-comparison.png)

macOS 26.2 在隔离原生面板用两次 Cmd+→ 从剪贴板进入「分组对照」再返回。两边各有 60 张合成文本卡片。「共有卡片」在剪贴板排第一，在分组排最后。每次切换后选中目标第一张，横向偏移为 0，焦点留在卡片区。三张原图为 3024 × 664 像素。[剪贴板原图](panel-reference-evidence-2026-11-26/macos/group-page-switch-history.png) · [分组原图](panel-reference-evidence-2026-11-26/macos/group-page-switch-group.png) · [返回原图](panel-reference-evidence-2026-11-26/macos/group-page-switch-returned.png) · [原生检查日志](panel-reference-evidence-2026-11-26/group-page-switch-macos.log)

Windows 候选进入另一个标签时按记录 ID 复用共有卡片。如果目标 ID 或排序变化，一次绑定目标首页，再更新选区与焦点。宿主用实际 SQLite 仓库和卡片更新代码装载相同数据。按旧位置逐槽赋值时产生 60 次跨记录的属性变更，新路径为 0 次。共有卡片在切入和切回时复用同一个 `CardSlot`。相同 ID 顺序沿用原集合。[Windows 列表入口](../../windows/src/Pasto.Windows/PanelWindow.cs) · [受控检查日志](panel-reference-evidence-2026-11-26/group-page-switch-checks.txt)

Windows x64 应用和桌面用例交叉编译通过。桌面用例通过 Ctrl+→ 切换两次，检查单次集合重置、共有卡片实例、首项选中和卡片区焦点，并记录第一张卡片准备帧。Windows 测试机仍在系统安装许可页，三个实拍状态和输入到帧的耗时待测。[Windows 桌面用例](../../windows/tests/Pasto.Windows.Tests/GroupPageSwitchEvidence.cs)

## 搜索建议的键鼠交接

![搜索建议打开、按 End 后立即移鼠标、稍后移到第二项。上方为 macOS 原生控件，下方为 Windows 候选布局示意。](panel-reference-evidence-2026-11-26/suggestion-handoff-comparison.png)

macOS 26.2 使用原生 AppKit 建议控件，离屏载入三个同名开头的分组候选。列表打开时不预选。按 End 从未选中进入第一项，立即悬停或离开行时仍保持第一项，135 毫秒后悬停则高亮第二项。已有选择时再次按 End 到最后一项。鼠标按下第二项直接调用该项的采纳动作。[打开原图](panel-reference-evidence-2026-11-26/macos/suggestion-handoff-unselected.png) · [键盘高亮原图](panel-reference-evidence-2026-11-26/macos/suggestion-handoff-keyboard.png) · [鼠标高亮原图](panel-reference-evidence-2026-11-26/macos/suggestion-handoff-pointer.png) · [原生检查日志](panel-reference-evidence-2026-11-26/suggestion-handoff-macos.log)

Windows 候选在键盘导航后按单调时钟抑制悬停及离开事件 100 毫秒，按键处理当场更新高亮。后续鼠标移动按当前时刻直接判断，无需排队恢复。候选更新时清除前一批的选中状态。鼠标按下直接采纳指向项并保留搜索输入焦点。[Windows 建议处理](../../windows/src/Pasto.Windows/PanelWindow.SearchSuggestions.cs) · [WPF 鼠标按下事件](https://learn.microsoft.com/en-us/dotnet/api/system.windows.uielement.previewmouseleftbuttondown?view=windowsdesktop-10.0)

宿主使用可控时钟和控件替身验证十四项生产代码分支，包括 99／100 毫秒边界、连续导航、Home／End、翻页和采纳。Windows x64 应用与桌面用例交叉编译通过。桌面用例针对三个截图状态，检查真实按键、悬停及未松开鼠标时的采纳，并测量 End 到准备帧的耗时。Windows 会话仍在系统安装许可页，端到端验证待进行。[Windows 桌面用例](../../windows/tests/Pasto.Windows.Tests/SearchSuggestionHandoffEvidence.cs) · [受控检查日志](panel-reference-evidence-2026-11-26/suggestion-handoff-checks.txt)

## 设置页快捷键录入

![设置页录入中、Esc 取消后、F9 按下后的对比。上方是 macOS 原生录入控件，下方是 Windows 候选布局示意。](panel-reference-evidence-2026-11-26/settings-shortcut-recording-comparison.png)

macOS 26.2 使用原生录入模型和 SwiftUI 控件离屏采集。开始录入显示「按下快捷键」。把 Esc 按下事件送入录入器后，恢复原来的 ⇧⌘V 且没有修改绑定。把 F9 按下事件送入录入器后，在松键前完成一次绑定。三个画面按同一列状态排列。[录入原图](panel-reference-evidence-2026-11-26/macos/settings-shortcut-recording-prompt.png) · [取消原图](panel-reference-evidence-2026-11-26/macos/settings-shortcut-recording-cancelled.png) · [确认原图](panel-reference-evidence-2026-11-26/macos/settings-shortcut-recording-assigned.png) · [macOS 状态检查日志](panel-reference-evidence-2026-11-26/settings-shortcut-recording-macos.log)

Windows 候选录入、清除及系统全局热键录入共用提交入口。结束录入后只按实际保留的绑定刷新界面，省去提交前将旧键名写回录入框的一次更新。Esc 的第一次按下取消录入，随后同一次长按产生的重复按下会被消耗。松开后再次按 Esc 仍按原行为关闭设置。[Windows 录入入口](../../windows/src/Pasto.Windows/SettingsWindow.xaml.cs) · [Windows 键盘重复消息说明](https://learn.microsoft.com/en-us/windows/win32/inputdev/wm-keydown)

在宿主环境用控件和注册器替身运行实际提交与按键处理代码，八项检查通过，覆盖取消、重复按下、按键提交、清空、全局热键、重复绑定和注册失败。Windows x64 应用及桌面用例交叉编译通过，Core 602 项检查通过。桌面用例会检查长按 Esc 是否保留窗口及绑定，监听 F9 按下后的录入框内容是否只变更一次，并记录准备帧耗时。Windows 测试机仍在安装许可页，三张截图和耗时留待 Windows 桌面采集。[受控检查日志](panel-reference-evidence-2026-11-26/settings-shortcut-recording-checks.txt) · [Windows 桌面用例](../../windows/tests/Pasto.Windows.Tests/SettingsShortcutAvailability.cs)

## 首帧前关闭与立即重开

![重开后滑入结束的同状态对照，上方为 macOS 原生图，下方为 Windows 候选布局示意](panel-reference-evidence-2026-11-26/panel-instant-toggle-comparison.png)

macOS 26.2 隔离窗口的内容先移至隐藏位置，再调用 Pasto 原生收起入口。此次窗口约 29.6 毫秒后结束显示。使用生产 AppKit 动画重新滑入时采到中间位移，随后两张卡片完整显示，输入「动画对照 02」后命中一张。搜索取证从 macOS 的搜索入口写入查询。[重开原图](panel-reference-evidence-2026-11-26/macos/panel-instant-toggle-reopened.png) · [搜索原图](panel-reference-evidence-2026-11-26/macos/panel-instant-toggle-typeahead.png) · [macOS 采集日志](panel-reference-evidence-2026-11-26/panel-instant-toggle-macos.log)

Windows 候选在首次渲染前关闭时立即收起，重复打开沿用同一待呈现的滑入请求。如果起点已等于目标，直接完成该状态。已经显示的窗口仍按 150 毫秒滑入和 200 毫秒滑出，滑出时点击可传至下面的窗口，中途重开从当前位移反向滑入。[Windows 位移及焦点入口](../../windows/src/Pasto.Windows/PanelWindow.cs)

受控调度执行生产入口和过渡完成代码，验证十个状态，包括首帧前关闭、重复打开、真实位移时的持续时间、旧关闭完成回调和已经到达目标。Windows 桌面用例针对同一轮调度内开关、紧接重开和输入搜索，检查键盘焦点、更新后的卡片及准备帧，并采两张原生截图。Windows 测试机仍在安装许可页，实机截图和耗时待验证。[过渡调度检查](panel-reference-evidence-2026-11-26/panel-instant-toggle-checks.txt) · [Windows 桌面用例](../../windows/tests/Pasto.Windows.Tests/PanelToggleEvidence.cs)

## 主面板外观切换与圆角复用

![恢复浅色后的同状态对照，上方为 macOS 原生控件离屏渲染，下方为 Windows 连续圆角及叠色示意](panel-reference-evidence-2026-11-26/shell-appearance-comparison.png)

macOS 26.2 隔离面板用同两张合成卡片依次切换浅色、深色、恢复浅色，选区及 1512 × 332 点窗口保持。三次的原生底板均为 `NSGlassEffectView`。深色离屏渲染出现白色底板，图中使用恢复浅色的状态对照。材质透出、模糊范围和边缘像素需要在桌面同背景另测。[浅色原图](panel-reference-evidence-2026-11-26/macos/shell-appearance-light.png) · [深色离屏原图](panel-reference-evidence-2026-11-26/macos/shell-appearance-dark.png) · [恢复浅色原图](panel-reference-evidence-2026-11-26/macos/shell-appearance-restored.png) · [原生采集日志](panel-reference-evidence-2026-11-26/shell-appearance-macos.log) · [AppKit 绘制外观](https://developer.apple.com/documentation/appkit/nsappearance/performascurrentdrawingappearance%28_%3A%29)

Windows 候选将主题色和透明效果合并应用，再通知跟随的浮层。相同外观直接复用，仅透明度变化时保留现有配色和独立预览资源。对同一圆角半径保存两个最近尺寸，可复用不同 DPI 或像素取整后交替出现的路径。图中的 Windows 外轮廓由候选 C# 控制点绘制，底色由灰色画刷叠加在浅灰背景上计算。[外观更新代码](../../windows/src/Pasto.Windows/PanelWindow.Backdrop.cs) · [连续圆角代码](../../windows/src/Pasto.Windows/RoundedSurface.cs)

受控条件下，100 条并发外观通知合并为一次调度读取，读取期间到达的新变化仍会排队。两种尺寸交替请求 202 次，只生成两条冻结几何路径，取样控制点保持 macOS 轮廓坐标。Windows 桌面用例在同一个蓝橙双色背景上验证浅色半透明、深色实色、恢复浅色，并检查外观通知次数、原选区、圆角与准备帧。Windows 测试机仍在安装许可页，桌面合成与耗时待测试。[受控验证日志](panel-reference-evidence-2026-11-26/shell-appearance-checks.txt) · [Windows 桌面用例](../../windows/tests/Pasto.Windows.Tests/PanelBackdropEvidence.cs)

## 同页卡片刷新的删除与插入

![删除记录后的同状态对照，上方为 macOS 原生截图，下方为 Windows 候选布局示意](panel-reference-evidence-2026-11-26/capture-page-comparison.png)

macOS 26.2 的隔离历史包含 18 张合成卡片，选中编号 13，横向偏移设为 512 点。移除靠前的编号 15，原生差异计算只记录一次删除。再移除编号 16 并采集一条新记录，差异计算记录一次删除和一次插入。两次更新后，选区仍在编号 13，偏移仍为 512 点。[初始画面](panel-reference-evidence-2026-11-26/macos/capture-page-before.png) · [移除一项](panel-reference-evidence-2026-11-26/macos/capture-page-removed.png) · [删除并采集](panel-reference-evidence-2026-11-26/macos/capture-page-replaced.png) · [macOS 验证日志](panel-reference-evidence-2026-11-26/capture-page-macos.log)

Windows 原先逐项从头对齐，在删除项仍占用位置时，把其后的记录一张张移到左侧。候选先移除已离开当前页的记录，再插入新记录或处理实际变序，保留其余卡片对象和焦点恢复路径。在 macOS 上用同一份 Windows 集合更新代码与上一版对照，普通重复复制仍只移动一次，标题更新仍只通知属性变化。从 500 个生成样本中复验顺序、旧卡片实例和整页替换路径。[Windows 更新代码](../../windows/src/Pasto.Windows/CardPageReconciler.cs) · [集合通知记录](panel-reference-evidence-2026-11-26/capture-page-notifications.txt)

| 受控样本 | 旧集合变更通知 | 新集合变更通知 |
| --- | ---: | ---: |
| 180 张卡片，删除靠前的一条 | 178 | 1 |
| 179 张卡片，删除靠前的一条并采集一条 | 179 | 2 |

Windows 桌面用例使用另一连接更新历史数据库，待面板刷新后检查布局准备帧、源集合通知、现有卡片对象和 512 点横向偏移。上述次数来自受控集合更新，Windows 桌面仍停在安装许可页，实际焦点、截图和帧耗时待实测。[Windows 桌面用例](../../windows/tests/Pasto.Windows.Tests/CapturePageEvidence.cs)

## 双击回贴的面板外松开

![双击按住第二张卡片的上下对比图，上方为 macOS 原生截图，下方为 Windows 候选布局示意](panel-reference-evidence-2026-11-26/paste-capture-comparison.png)

macOS 26.2 的原生卡片集合接收合成 AppKit 鼠标事件。第一次单击选中第二张卡片，第二次按下把 `QA second card` 写入隔离的具名剪贴板。在窗口外坐标提交松开事件后，记录 ID、写入次数及剪贴板内容均保持。三张原生画面都显示第二张卡片选中。这次采集用于验证面板和准备内容，保留本机前台应用及系统剪贴板。[首次选中](panel-reference-evidence-2026-11-26/macos/paste-capture-selected.png) · [第二次按下](panel-reference-evidence-2026-11-26/macos/paste-capture-held.png) · [窗口外松开](panel-reference-evidence-2026-11-26/macos/paste-capture-released.png) · [macOS 日志](panel-reference-evidence-2026-11-26/paste-capture-macos.log)

Windows 候选在双击第二次按下时为当前手势捕获鼠标，指针离开整个窗口时仍可由松开事件唤醒回贴。松开、失去捕获或关闭面板会结束捕获。等待释放时按系统主副键设置读取对应物理键，并继续核对原窗口、输入焦点和剪贴板序列。捕获不可用时沿用键状态检查。[Windows 捕获语义](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-setcapture) · [物理鼠标键映射](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-getasynckeystate) · [Windows 面板实现](../../windows/src/Pasto.Windows/PanelWindow.cs) · [回贴等待流程](../../windows/src/Pasto.Windows/AppController.cs)

Windows x64 应用和桌面用例交叉编译通过。用同一份判断代码替换本机输入调用，十项受控检查通过，覆盖标准、交换主副键、Shift、Ctrl、Stack 和数字快贴。Windows 桌面用例由另一个进程持有两个输入框，实测按住、将指针移出窗口、松开后回到原光标及只插入一次。测试机会话仍显示安装许可页，Windows 捕获、截图及从松开到激活和文本出现的耗时待实测。[主键与修饰键检查](panel-reference-evidence-2026-11-26/paste-capture-gesture-check.txt) · [Windows 桌面用例](../../windows/tests/Pasto.Windows.Tests/PastePerformance.cs)

## 从标签横滚切换到键盘定位

![标签横滚后选中可见分组的对照图，上方为 macOS 原生截图，下方为 Windows 候选布局示意](panel-reference-evidence-2026-11-26/group-wheel-handoff-comparison.png)

macOS 26.2 用同一原生分组切换路径复验 18 个标签。剪贴板切到已可见的首个分组时，横向偏移仍为 0 点。返回剪贴板再向左循环时，视口移到 407.5 点，显示末尾分组及其卡片。继续向右循环，偏移恢复 0 点，原剪贴板两条卡片重现。采集直接调用 macOS 的分组切换方法。[剪贴板起点](panel-reference-evidence-2026-11-26/macos/group-wheel-handoff-start.png) · [首个分组](panel-reference-evidence-2026-11-26/macos/group-wheel-handoff-visible-first.png) · [末尾分组](panel-reference-evidence-2026-11-26/macos/group-wheel-handoff-wrap-last.png) · [回到剪贴板](panel-reference-evidence-2026-11-26/macos/group-wheel-handoff-restored.png) · [macOS 运行日志](panel-reference-evidence-2026-11-26/group-wheel-handoff-macos.log)

之前取消滚轮时只清掉 Pasto 中的任务和目标。WPF 若已接收旧偏移，它仍能在下一次布局时生效，将刚选中的可见标签滚出视口。Windows 候选在接管已提交的命令时，用当前已布局的偏移替换它，再执行新的标签或卡片定位。滚轮发生在等待布局的标签定位之后时，取消较早的定位任务。普通滚轮继续在输入调度中累加。[WPF 滚动命令队列](https://github.com/dotnet/wpf/blob/main/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/ScrollViewer.cs) · [Windows 滚轮命令实现](../../windows/src/Pasto.Windows/HorizontalWheelScroll.cs) · [Windows 标签定位](../../windows/src/Pasto.Windows/PanelWindow.Groups.cs)

Windows x64 应用及桌面用例交叉编译通过。受控调度用同一份偏移代码通过 18 项检查，含旧行为复现、已提交命令替换、取消后继续滚动、前方分页和新视口接管。在 macOS 上模拟一批待提交的 20,000 次滚轮输入时，偏移累计路径的线程托管分配从 640,000 字节降至 0 字节。该测量覆盖已有调度批次中的请求累加。Windows 桌面用例使用原生横向滚轮消息，在 WPF 提交偏移后且布局前模拟切换可见标签，再以真实 Ctrl+方向键检查循环和返回。测试机仍显示安装许可页，Windows 原生截图和首个移动帧耗时待实测。[偏移检查日志](panel-reference-evidence-2026-11-26/group-wheel-handoff-offset.txt) · [Windows 桌面用例](../../windows/tests/Pasto.Windows.Tests/GroupWheelEvidence.cs)

## 主面板标签横向浏览

![标签横向浏览同状态对照，上方为 macOS 原生图，下方为 Windows 候选布局示意](panel-reference-evidence-2026-11-26/group-wheel-comparison.png)

macOS 26.2 使用 18 个本地分组和两条文本。为在后台实例取得可重复的状态，通过原生标签视口分别设置 0、128、64 点偏移。三个状态里的剪贴板卡片、顺序和选中轮廓一致。截图采集测量的是视口位置和布局。[初始原图](panel-reference-evidence-2026-11-26/macos/group-wheel-start.png) · [向右原图](panel-reference-evidence-2026-11-26/macos/group-wheel-right.png) · [回退原图](panel-reference-evidence-2026-11-26/macos/group-wheel-back.png) · [采集日志](panel-reference-evidence-2026-11-26/group-wheel-macos.log)

Windows 以前仅将纵向滚轮映射到标签区，下一条小幅输入可能仍用旧偏移计算。候选按指针位置将原生横向事件分别交给标签栏或卡片区。两者以最新目标偏移累加，在输入调度内合并，布局提交前出现反向位移时覆盖旧请求。卡片从前方加载新一页时，目标随列表位移。[原生横向滚轮](https://learn.microsoft.com/en-us/windows/win32/inputdev/wm-mousehwheel) · [WPF 滚动命令队列](https://github.com/dotnet/wpf/blob/main/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/ScrollViewer.cs) · [Windows 偏移实现](../../windows/src/Pasto.Windows/HorizontalWheelScroll.cs)

Windows x64 应用和桌面用例交叉编译通过。同一份偏移代码通过十个受控调度检查，覆盖小幅位移、布局前往返、两端夹紧、取消、卡片分页及同批多输入合并。Windows 桌面用例覆盖两类滚轮，验证卡片选区和焦点保留及键盘环绕定位。机器当前还在安装许可页，图中 Windows 是候选布局示意，实际截图和滚轮移动首帧仍待实测。[偏移检查](panel-reference-evidence-2026-11-26/group-wheel-offset.txt) · [Windows 桌面用例](../../windows/tests/Pasto.Windows.Tests/GroupWheelEvidence.cs)

## 预览正文拼写语言

![macOS 原生拼写语言与 Windows 候选布局上下对照](panel-reference-evidence-2026-11-26/preview-spelling-language-comparison.png)

macOS 26.2 的附着和独立预览均默认显示「Automatic by Language」。手动选择「Français」后，在同一英语样本文稿中，错词保留为 `reciept`，面板建议由 `receipt` 等切换为 `requiert`。另一段法语样本在自动和法语模式下通过检查，用英语检查时标出 `je`。[自动原图](panel-reference-evidence-2026-11-26/macos/preview-spelling-language-mac-anchored-automatic-panel.png) · [手动原图](panel-reference-evidence-2026-11-26/macos/preview-spelling-language-mac-anchored-french-panel.png) · [独立预览自动原图](panel-reference-evidence-2026-11-26/macos/preview-spelling-language-mac-detached-automatic-panel.png) · [独立预览手动原图](panel-reference-evidence-2026-11-26/macos/preview-spelling-language-mac-detached-french-panel.png) · [macOS 验证日志](panel-reference-evidence-2026-11-26/preview-spelling-language-mac.log)

Windows 候选默认在后台取开头最多 4096 个 UTF-16 单元识别主要语言，使用一个本机词典检查预览。混合语言正文按样本的主要语言匹配。选择已安装的词典后，从当前选区重新检查并刷新建议，已取消的结果不会覆盖新选项。选择只用于当前预览。语言列表展开时，Esc 先收起列表。测试机中的词典由系统决定。[Microsoft 本机语言检测](https://learn.microsoft.com/en-us/windows/win32/intl/microsoft-language-detection) · [已注册词典接口](https://learn.microsoft.com/en-us/windows/win32/api/spellcheck/nf-spellcheck-ispellcheckerfactory-get_supportedlanguages) · [Windows 检测实现](../../windows/src/Pasto.Windows/PreviewSpellingLanguage.cs) · [Windows 语言选项实现](../../windows/src/Pasto.Windows/PreviewSpellingPopup.cs)

交叉编译通过。在 macOS 上验证了 Windows 候选的 11 种词典匹配与回退、无字母样本以及预取消，并用 Windows SDK 头文件核对 x64 结构大小和字段位置。Windows 桌面用例采集自动、展开列表、手动选词典和返回自动四个状态，记录面板打开首帧。复查时 Windows 会话仍显示系统安装许可页，候选布局在图中以示意标注，本机语言识别、截图和耗时等待桌面验证。[匹配与结构验证](panel-reference-evidence-2026-11-26/preview-spelling-language-managed.txt) · [Windows 桌面用例](../../windows/tests/Pasto.Windows.Tests/PreviewSpellingPanelEvidence.cs)

## 预览正文拼写面板

macOS 26.2 以同一合成文稿打开附着和独立预览。打开拼写面板时，原生正文选中 `reciept`，面板显示 `receipt` 与 `recouped`。随后用 AppKit 的文稿检查和忽略接口触发下一处和忽略，原生面板依次显示 `mispelled`、`reciept`。后续检查跳过已忽略的 `mispelled`，正文保持原样。[打开面板原图](panel-reference-evidence-2026-11-26/macos/preview-spelling-panel-mac-anchored-opened-panel.png) · [下一处面板原图](panel-reference-evidence-2026-11-26/macos/preview-spelling-panel-mac-detached-next-panel.png) · [忽略后原图](panel-reference-evidence-2026-11-26/macos/preview-spelling-panel-mac-anchored-ignored-panel.png) · [原生范围与建议日志](panel-reference-evidence-2026-11-26/macos/preview-spelling-panel-native.txt) · [离屏按钮派发日志](panel-reference-evidence-2026-11-26/macos/preview-spelling-panel-button-routing.txt)

![macOS 原生拼写面板与 Windows 候选布局及选区验证](panel-reference-evidence-2026-11-26/preview-spelling-panel-comparison.png)

Windows 候选通过「拼写与语法 → 显示拼写面板…」显示错词和建议。面板先显示，检查与建议交给后台的 Windows 拼写服务。用户可以查找下一处、忽略当前词和重新获取建议。忽略仅作用于当前预览，正文与系统剪贴板保持原样。按 Esc 或关闭按钮收起面板后保留当前错词选区。[Windows Suggest 接口](https://learn.microsoft.com/en-us/windows/win32/api/spellcheck/nf-spellcheck-ispellchecker-suggest) · [Windows 面板实现](../../windows/src/Pasto.Windows/PreviewSpellingPopup.cs)

Windows 选取逻辑用 macOS 的原生范围验证了打开、下一处、忽略和再次回绕。新预览的忽略表独立。Windows x64 界面用例已准备菜单、面板打开、下一处、忽略、重新建议、退出与独立预览七个截图状态。Windows 测试机仍停在系统安装许可页，候选的本机词典建议、交互和首帧尚待桌面验证。[选区逻辑验证](panel-reference-evidence-2026-11-26/preview-spelling-panel-managed.txt) · [Windows 桌面用例](../../windows/tests/Pasto.Windows.Tests/PreviewSpellingPanelEvidence.cs)

## 预览正文检查文稿

macOS 26.2 对同一合成文稿的三次原生命令选中 `reciept → mispelled → reciept`，附着和独立预览结果一致。实际显示的拼写与替换面板也已留图。对含 URL、电话号码和日期的只读正文开启「数据检测」后，链接属性仍为空，URL 上的右键菜单和正文保持原样。[首个错词](panel-reference-evidence-2026-11-26/macos/preview-proofread-mac-anchored-check-1.png) · [下一处](panel-reference-evidence-2026-11-26/macos/preview-proofread-mac-anchored-check-2.png) · [回绕](panel-reference-evidence-2026-11-26/macos/preview-proofread-mac-anchored-check-3.png) · [拼写面板](panel-reference-evidence-2026-11-26/macos/preview-proofread-mac-detached-system-spelling.png) · [替换面板](panel-reference-evidence-2026-11-26/macos/preview-proofread-mac-detached-system-substitutions.png) · [原生动作日志](panel-reference-evidence-2026-11-26/macos/preview-proofread-native.txt) · [数据检测日志](panel-reference-evidence-2026-11-26/macos/preview-detector-native.txt)

![macOS 原生错词选择与 Windows 选择顺序验证](panel-reference-evidence-2026-11-26/preview-proofread-comparison.png)

Windows 候选的只读正文菜单加入「拼写与语法 → 立即检查文稿」。后台使用本机拼写词典，优先当前键盘语言，未提供时尝试美式英语。检查从选区末尾开始，逐次选中错词并在文末回绕。长文本按段找到下一处后即可交还界面。富文本定位跨行内格式，保持原文和剪贴板。新的正文或选区出现时，旧结果不再应用。[拼写接口](https://learn.microsoft.com/en-us/windows/win32/api/spellcheck/nf-spellcheck-ispellchecker-check) · [Windows 选区实现](../../windows/src/Pasto.Windows/PreviewSpellingSelection.cs)

用原生 macOS 日志中的范围运行 Windows 同一份选取逻辑，三次选中顺序和四项边界检查通过。Windows x64 界面用例覆盖菜单、第一处、下一处、回绕和独立富文本五个状态。测试机仍在系统安装许可页，Windows 拼写词典、选区渲染与耗时待实测。拼写面板和替换菜单留待进一步对照。[托管选区验证](panel-reference-evidence-2026-11-26/preview-proofread-selection-check.txt) · [Windows 桌面用例](../../windows/tests/Pasto.Windows.Tests/PreviewSpellingEvidence.cs)

## 预览正文翻译

Windows 0.1.0 当前候选已把翻译接入附着和独立预览。右键点选词或选区后，圆角弹层靠近原文显示，先绘制原文及加载状态，再在后台复用翻译进程。可切换中英方向，复制译文及在失败后重试。关闭、换卡和拖离会取消旧请求。Esc 关闭弹层后保留原选区。下图下排用候选的布局和同一后端的实际译文绘制。Windows 原生截图待同状态采集。[正文菜单](../../windows/src/Pasto.Windows/PreviewTextContextMenu.cs) · [翻译弹层](../../windows/src/Pasto.Windows/PreviewTranslationPopup.cs) · [后台进程](../../windows/src/Pasto.Windows/PreviewTranslationSession.cs)

![macOS 原生正文选区与 Windows 翻译弹层浅深色布局示意](panel-reference-evidence-2026-11-26/preview-translation-ui-comparison.png)

Windows WPF 和六个桌面截图状态的用例交叉编译通过。Apple 芯片 Mac 使用相同 C# 进程入口与实际模型验证中英方向共用一个进程、取消正在等待的请求、接续新请求及运行时缺失后重试。一次启动到首条响应为 408.35 毫秒，随后一次热请求为 119.72 毫秒。Windows 测试机停在系统安装许可页，点击到首帧、模型响应和浅深色桌面截图待实测。[C# 验证输出](panel-reference-evidence-2026-11-26/preview-translation-session.txt) · [Windows 桌面用例](../../windows/tests/Pasto.Windows.Tests/PreviewTranslationEvidence.cs) · [Visual C++ 运行时](https://learn.microsoft.com/en-us/cpp/windows/deployment-in-visual-cpp)

### macOS 原生入口与离线模型验证

macOS 26.2 原生只读预览分别保留了完整英文句子和中文句子的选区。独立窗口右键菜单出现可用的 Translate 命令，调度成功。离屏采集未返回原生译文弹层。附着预览的离屏菜单未观察到翻译命令。[附着原图](panel-reference-evidence-2026-11-26/macos/preview-translation-mac-anchored.png) · [独立原图](panel-reference-evidence-2026-11-26/macos/preview-translation-mac-detached.png) · [Apple 翻译界面](https://developer.apple.com/documentation/translation/translating-text-within-your-app)

![macOS 两种正文选区原生实拍，以及 Windows 后端原型在本机的同句译文和耗时](panel-reference-evidence-2026-11-26/preview-translation-comparison.png)

Windows 翻译后端原型通过本机进程读取选区文本，用 CTranslate2 和 Argos 的 OPUS-MT 派生模型离线推理。首个版本的原型覆盖中英双向，支持多行、保留换行符、长段分割和连续请求。模型缓存最近一次方向。Windows x64 装配已验证输入归档的 SHA256 及 56 个本机文件的 PE 架构。装配目录约 286 MiB，依赖 Visual C++ x64 运行时中的 `MSVCP140.dll`。[离线进程](../../windows/scripts/local-translation-worker.py) · [装配脚本](../../windows/scripts/prepare-local-translation.py) · [资产与 SHA256](../../windows/scripts/local-translation-assets.json) · [CTranslate2 Windows 依赖](https://github.com/OpenNMT/CTranslate2/blob/master/docs/installation.md) · [Argos 模型索引](https://github.com/argosopentech/argospm-index)

直接向 Python 进程提交请求时，英文到中文的首条响应为 173.22 毫秒，包含进程和模型加载。每个方向热测 30 次，英文到中文 P95 为 59.28 毫秒，中文到英文 P95 为 47.30 毫秒。[离线进程验证输出](panel-reference-evidence-2026-11-26/preview-translation-worker.txt)

### macOS 正文系统菜单复核

macOS 的附着和独立只读预览均返回字体、拼写与语法、替换子菜单。两种预览中，粗体和斜体命令可派发，下划线和轮廓命令未派发。四项检查中正文属性和选区均保持原样。拼写与替换本次核对了条目和启用状态，实际交互待逐项验证。[AppKit 检查日志](panel-reference-evidence-2026-11-26/macos/preview-system-menus.txt)

## 预览正文查词

macOS 26.2 的附着和独立预览都保留了样本的 `beta` 选区。独立窗口的 AppKit 菜单包含 Look Up “beta”。这次采集没有获得系统词典的释义弹层。[附着原图](panel-reference-evidence-2026-11-26/macos/preview-lookup-mac-anchored.png) · [独立原图](panel-reference-evidence-2026-11-26/macos/preview-lookup-mac-detached.png) · [Apple 选区释义接口](https://developer.apple.com/documentation/appkit/nsview/showdefinition%28for%3Arange%3Aoptions%3Abaselineoriginprovider%3A%29)

![macOS 正文选区原生截图、Windows 旧版卡片菜单实拍与新版离线词库查询结果](panel-reference-evidence-2026-11-26/preview-lookup-comparison.png)

Windows 候选在只读正文菜单提供「查找“所选词语”」。点选后在选区旁打开圆角释义弹层，后台读取随包提供的 WordNet 3.1 或 CC-CEDICT。Esc 和点击弹层外关闭释义，保留原预览。更换正文、关闭或拖离预览时取消查询。这两份词库各自提供释义、许可和来源。[Windows 查词实现](../../windows/src/Pasto.Windows/PreviewLookupPopup.cs) · [词库来源](../../windows/src/Pasto.Windows/Dictionary/SOURCES.txt)

Apple 芯片 Mac 上运行候选所用的同一份查询代码，验证了英文、词形还原、全角、简繁中文、未命中及取消。300 次混合查询热测的 P95 为 0.045 毫秒。该测量覆盖词库查询。Windows 11 仍停在系统安装许可页，附着及独立弹层、浅深色、Esc、点击外部和首帧等待桌面实测。[Windows 桌面用例](../../windows/tests/Pasto.Windows.Tests/PreviewLookupEvidence.cs) · [安装包验证](../../windows/VALIDATION.md#2026-11-27-预览正文查词)

## 预览正文语音朗读

在 macOS 26.2 的附着预览和独立窗口，原生正文右键菜单都有 Speech 子菜单。空闲时 Start Speaking 可用，Stop Speaking 禁用。右键正文空白处时，样本会定位到文末的句号。Apple 的朗读动作定义为读取选区，无选区时读取全文。取证图展示真实预览和选区，菜单结构来自原生菜单对象。[附着预览原图](panel-reference-evidence-2026-11-26/macos/preview-speech-mac-anchored.png) · [独立预览原图](panel-reference-evidence-2026-11-26/macos/preview-speech-mac-detached.png) · [浅色空白处定位](panel-reference-evidence-2026-11-26/macos/preview-speech-mac-anchored-blank.png) · [深色空白处定位](panel-reference-evidence-2026-11-26/macos/preview-speech-mac-detached-blank.png) · [Apple 朗读动作](https://developer.apple.com/documentation/appkit/nstextview/startspeaking%28_%3A%29)

![macOS 正文选区与语音菜单状态，Windows 旧版卡片右键菜单实拍](panel-reference-evidence-2026-11-26/preview-speech-comparison.png)

Windows 候选在正文右键菜单加入「语音 → 开始朗读 / 停止朗读」。使用当前选区，无选区时使用全文。右键空白处优先定位邻近文字。语音使用 Windows 本机 SAPI，首次点击才在后台初始化引擎。快速操作时保留最新命令。附着和独立预览共用一次朗读，可以拖出后停止。设备按系统选定的语音和语言设置发声。[菜单与正文入口](../../windows/src/Pasto.Windows/PreviewTextContextMenu.cs) · [后台语音实现](../../windows/src/Pasto.Windows/PreviewSpeechSession.cs) · [Microsoft SAPI 异步朗读](https://learn.microsoft.com/en-us/previous-versions/windows/desktop/ms720892%28v%3Dvs.85%29)

本机使用替代语音引擎验证了懒加载、初始化未完成时取消、新请求接替、自然结束、停止、失败后重试和关闭释放。Windows 会话仍停在系统安装许可页，五张原生菜单截图、默认语音输出和点击到出声的耗时待实测。桌面用例记录点击到提交替代引擎的时间，这项计时覆盖界面到后台派发。[Windows 桌面用例](../../windows/tests/Pasto.Windows.Tests/PreviewSpeechEvidence.cs) · [Windows 旧版原图](interaction-evidence-2026-11-19/windows/card-menu.png) · [安装包验证](../../windows/VALIDATION.md#2026-11-27-预览正文语音朗读)

## 预览正文选区分享

在 macOS 26.2 的附着预览和独立窗口中，选中「Alpha beta」后在 beta 上打开原生右键菜单。原生分享回调给出带格式的选区，富文本样本保留 beta 的粗体和原作蓝色 RGB 34、68、170。两种预览均核对了选区与剪贴板序号。取证在原生回调中取得数据并取消显示系统选择器。图上方展示选区，下方旧版 Windows 实拍展示卡片右键菜单。[macOS 纯文本附着](panel-reference-evidence-2026-11-26/macos/preview-selection-share-mac-plain-anchored.png) · [macOS 纯文本独立](panel-reference-evidence-2026-11-26/macos/preview-selection-share-mac-plain-detached.png) · [macOS 富文本附着](panel-reference-evidence-2026-11-26/macos/preview-selection-share-mac-rich-anchored.png) · [macOS 富文本独立](panel-reference-evidence-2026-11-26/macos/preview-selection-share-mac-rich-detached.png) · [Windows 旧版原图](interaction-evidence-2026-11-19/windows/card-menu.png) · [Apple 文本选区分享回调](https://developer.apple.com/documentation/appkit/nstextviewdelegate/textview%28_%3Awillshow%3Aforitems%3A%29)

![macOS 附着与独立预览的分享选区，Windows 旧版卡片菜单](panel-reference-evidence-2026-11-26/preview-selection-share-comparison.png)

Windows 候选在正文右键菜单的只读编辑项下加入「分享…」。点击时固定当前选区，由预览所在窗口打开 Windows 系统面板。普通和长文本提供原文，长文本保留 CRLF 与 Unicode，富文本同时提供纯文本和带原作配色的 RTF。系统取数据时直接使用选区，整理分享数据不读整卡内容，也不改系统剪贴板。拖成独立窗口后，沿用当前正文，并由新窗口接管正文分享。[菜单和选区入口](../../windows/src/Pasto.Windows/PreviewTextContextMenu.cs) · [分享载荷](../../windows/src/Pasto.Windows/PreviewShareContent.cs) · [Windows 原生分享接口](https://learn.microsoft.com/en-us/windows/apps/develop/windows-integration/integrate-sharesheet-send)

Windows 桌面用例核对纯文本选区快照、原始行尾、深色富文本导出、附着和拖离后唤起系统面板及 Esc 返回。Windows 会话仍在安装许可页，五个截图状态、系统面板耗时和实际取消行为待测。[Windows 桌面用例](../../windows/tests/Pasto.Windows.Tests/PreviewSelectionSharing.cs) · [安装包验证](../../windows/VALIDATION.md#2026-11-27-预览正文选区分享)

## 文本预览右键选区

macOS 26.2 的原生只读预览用同一段「Alpha beta gamma」向真实的文本控件送入三次合成右键事件。没有选区时右键 beta 得到 beta，选中 Alpha beta 后在其中右键会保留整段，点到外面的 gamma 则改选 gamma。附着预览与深色独立窗口一致。原生编辑命令验证中只有「拷贝」可用，隔离剪贴板收到完整的 Alpha beta。上方截图展示右键后的选区，下方旧版 Windows 实拍展示卡片右键菜单。[macOS 单词选区](panel-reference-evidence-2026-11-26/macos/preview-selection-mac-anchored-word.png) · [macOS 保留整段](panel-reference-evidence-2026-11-26/macos/preview-selection-mac-anchored.png) · [macOS 改选 gamma](panel-reference-evidence-2026-11-26/macos/preview-selection-mac-anchored-outside.png) · [macOS 深色独立窗口](panel-reference-evidence-2026-11-26/macos/preview-selection-mac-detached.png) · [Windows 旧版原图](interaction-evidence-2026-11-19/windows/card-menu.png)

![macOS 右键后的正文选区及 Windows 旧版卡片菜单](panel-reference-evidence-2026-11-26/preview-selection-menu-comparison.png)

Windows 候选在普通、长纯文本和富文本的正文上提供圆角只读菜单。已有选区内右键不改选区，其他文字位置按指针附近的文本选词。富文本取词可越过粗体等行内格式边界。菜单首次打开时创建，之后复用，拷贝和 Ctrl+C 使用同一条命令路径。Windows 下的分词由系统 API 处理，英文取词、原始富文本格式和菜单显示时间均已加入桌面用例。正文查词参见上文，翻译待核对。选区分享参见上文。Windows 会话停在安装许可页，候选的四个原生菜单截图、剪贴板输出和首帧时间待测。[Windows 正文菜单](../../windows/src/Pasto.Windows/PreviewTextContextMenu.cs) · [桌面用例](../../windows/tests/Pasto.Windows.Tests/PreviewTextMenuEvidence.cs) · [Windows 分词接口](https://learn.microsoft.com/en-us/uwp/api/windows.data.text.wordssegmenter.gettokenat) · [WPF 默认菜单行为](https://github.com/dotnet/wpf/blob/main/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/TextEditorContextMenu.cs)

## 长文本预览

macOS 26.2 原生附着预览载入 76,859 字节的同一段文本，窗口大小为 390 × 567 点。测试滚到正文末尾并选中包含 emoji 的末行，在独立预览中复核同一段末尾和页脚。页脚均为「36,825 个字符 · 4 单词 · 3,202 行」。下方左侧是 Windows 旧版文本卡片实拍，右侧是旧版读取上限和新版同样本运行结果。[macOS 开头](panel-reference-evidence-2026-11-26/macos/long-text-preview-mac-start.png) · [macOS 文末选区](panel-reference-evidence-2026-11-26/macos/long-text-preview-mac-tail.png) · [macOS 深色独立预览](panel-reference-evidence-2026-11-26/macos/long-text-preview-mac-detached.png) · [Windows 旧版原图](interaction-evidence-2026-11-19/windows/04-search-match.png)

![上方是 macOS 长文本预览开头与文末选区，下方是 Windows 旧版文本卡片和新旧读取结果](panel-reference-evidence-2026-11-26/long-text-preview-comparison.png)

Windows 候选先显示已有摘要。在数据库锁内打开已保存正文的文件句柄，随后在锁外读取并解码完整文本。长正文使用原生只读连续滚动控件。窗口按前 2,000 个 UTF-16 单元测量并限制到半屏，拖出预览时沿用控件、大小、滚动位置和选区。复制所选范围直接取原文，保留 CRLF 和组合字符。后台统计按区域格式添加千位分隔。较短的正文继续用原有紧凑预览控件。[读取实现](../../windows/src/Pasto.Core/ClipboardRepository.cs) · [长文本控件](../../windows/src/Pasto.Windows/LongPlainTextPreview.cs) · [WPF 连续文档控件](https://learn.microsoft.com/en-us/dotnet/desktop/wpf/controls/flowdocument)

本机用实际 SQLite 读取和生产计数代码测 151 次，全文读取和解码 P95 为 0.100 毫秒，计数 P95 为 0.658 毫秒。8,640,000 字节样本中，旧字符计数分配 50,115,584 字节，新版三项计数在本次测量中没有托管分配。Core 602 项通过，含完整原文读取、缺失格式和取消后重新读取。Windows 桌面用例覆盖首帧、Ctrl+End、文本选区复制、拖成独立窗口和全文复制。Windows 会话仍停在系统安装许可页，三个状态的截图及 WPF 实际首帧与文末导航耗时待测。[Windows 桌面用例](../../windows/tests/Pasto.Windows.Tests/LongTextPreviewEvidence.cs) · [安装包验证](../../windows/VALIDATION.md#2026-11-27-长文本预览)

## 文本预览页脚

macOS 26.2 原生附着预览和独立窗口使用同一段含制表符、CRLF 和末尾换行的文本。两处页脚都显示「14 个字符 · 2 单词 · 4 行」，使用 13 点等宽数字，距左边 12 点。图下方左侧为 Windows 旧版文本卡片的实拍裁剪，右侧是对同一段文本的源码与主机运行结果。[macOS 附着原图](panel-reference-evidence-2026-11-26/macos/preview-text-counts-mac-anchored.png) · [macOS 独立原图](panel-reference-evidence-2026-11-26/macos/preview-text-counts-mac-detached.png) · [Windows 旧版原图](interaction-evidence-2026-11-19/windows/04-search-match.png)

![上方为 macOS 附着及独立预览，下方为 Windows 旧版文本卡片和新旧计数](panel-reference-evidence-2026-11-26/preview-text-counts-comparison.png)

Windows 候选按完整字符、横向空白分词和逐个换行标量计数。RTF 正文交给控件后，后台把 WPF 段落分隔转换为 LF 并统计。切换卡片后，旧统计结果不会更新当前页脚。两种预览共用字重和数字对齐规则。主机运行生产 C# 计数，与 Foundation 的 20 组样本逐项一致，另通过 RTF 段落转换检查。约 30 KiB 的混合文本预热后计 301 次，计数 P95 为 0.324 毫秒。Windows 桌面用例采集同一段文本的浅色附着预览、拖成独立后切换深色，以及多段富文本，并记录从打开到页脚显示的时间。Windows 会话仍在系统安装许可页，截图和桌面耗时待采集。[计数实现](../../windows/src/Pasto.Windows/TextPreviewMetrics.cs) · [桌面用例](../../windows/tests/Pasto.Windows.Tests/PreviewTextCounts.cs) · [安装包验证](../../windows/VALIDATION.md#2026-11-27-文本预览页脚)

## 搜索失败与重试

在隔离测试中让 macOS 本地索引读取失败，原生结果区居中显示「本地搜索暂不可用」和「重试」。解除注入的故障后走同一重试入口，保留搜索词，结果恢复到正常「无结果」。图下方是 Windows 旧包的正常无结果状态。[macOS 失败原图](panel-reference-evidence-2026-11-26/macos/search-read-mac-failed.png) · [macOS 重试成功后原图](panel-reference-evidence-2026-11-26/macos/search-read-mac-empty.png) · [Windows 旧包原图](rounded-evidence-2026-11-20/windows/empty.png)

![上方 macOS 搜索失败提示，下方 Windows 旧包正常无结果](panel-reference-evidence-2026-11-26/search-read-failure-comparison.png)

Windows 候选在结果区补齐故障提示和圆角重试按钮，隐藏旧卡片、关闭预览并清除选区。重试保留查询和筛选，读取期间原提示保留，按钮暂不可用。切换查询后，迟到的结果或错误不会覆盖新查询。桌面用例覆盖故障前、故障、重试中、恢复和真实无结果五个状态，并采集失败与恢复首帧。Windows 会话仍在系统安装许可页，新版截图及首帧耗时待采集。[Windows 实现](../../windows/src/Pasto.Windows/PanelWindow.SearchFailure.cs) · [桌面用例](../../windows/tests/Pasto.Windows.Tests/SearchFailureEvidence.cs) · [安装包验证](../../windows/VALIDATION.md#2026-11-27-搜索失败与重试)

## 链接封面、图标与占位

macOS 原生面板使用已保存的 120 × 64 封面、52 × 52 方形图标和一张无图链接。基准图案与 Windows 用例使用相同的尺寸和像素色块。常规封面按宽高比匹配程度选用铺满或适配，紧凑封面居中裁切，方形图标用 42 点连续圆角容器。[常规卡片](panel-reference-evidence-2026-11-26/macos/saved-link-artwork-mac-card.png) · [关闭图案](panel-reference-evidence-2026-11-26/macos/saved-link-artwork-mac-card-disabled.png) · [紧凑卡片](panel-reference-evidence-2026-11-26/macos/saved-link-artwork-mac-card-compact.png) · [独立预览](panel-reference-evidence-2026-11-26/macos/saved-link-artwork-mac-standalone.png) · [Windows 旧包原图](panel-wheel-evidence-2026-11-26/windows/file-link-previews.png)

![macOS 的封面、方形图标及指南针，Windows 旧包链接卡片作为下方参考](panel-reference-evidence-2026-11-26/saved-link-artwork-comparison.png)

Windows 候选读取匹配目标网址的锚点内嵌 PNG、JPEG 或 GIF。卡片和预览共用已解析的剪贴板 HTML，图案开启时在后台解码并共享位图。只有外部图片地址或图片损坏时使用指南针。图案关闭后保留名称及完整网址。Core 599 项通过。主机用实际解析与缓存代码、替代位图解码器验证同址并发只解码一次、同一 HTML 下不同网址及片段隔离和无图回退。Windows 桌面用例核对四个状态、已解码位图复用和首帧。会话仍在 Windows 安装许可页，新版实拍及桌面耗时待测。对照图下方使用旧包的另一组数据。[macOS 图片布局](../../replica/Sources/Pasto/UI/OriginalLinkPreviewViewport.swift) · [Windows 图片布局](../../windows/src/Pasto.Windows/LinkArtworkView.cs) · [后台读取](../../windows/src/Pasto.Windows/SavedLinkPreview.cs) · [桌面用例](../../windows/tests/Pasto.Windows.Tests/SavedLinkArtworkEvidence.cs)

## 紧凑链接卡头配色

![紧凑链接卡头配色对比，上方为 macOS 原生截图，下方为 Windows 候选样式示意](panel-reference-evidence-2026-11-26/compact-link-cover-ink-comparison.png)

macOS 在紧凑卡片的长方形封面上将标题和时间分别绘为 85% 和 55% 不透明度的白色。方形图标、无图和关闭预览时使用主题文字色。Windows 候选直接用已解码图案的形状切换卡头配色。图案复用已有位图缓存，卡片图案就绪时跳过主动请求重新测量。[macOS 紧凑原图](panel-reference-evidence-2026-11-26/macos/saved-link-artwork-mac-card-compact.png) · [macOS 卡头代码](../../replica/Sources/Pasto/UI/PanelViews.swift) · [Windows 卡片样式](../../windows/src/Pasto.Windows/PanelWindow.xaml) · [Windows 图案状态](../../windows/src/Pasto.Windows/LinkArtworkView.cs)

Windows 桌面用例会核对标准尺寸、紧凑布局的三种链接、用已缓存的方形图标换绑及预览关闭后再开启。应用和用例通过 Windows x64 交叉编译。测试机仍在系统安装许可页，候选运行截图与首帧耗时待测。对照图的 Windows 区域为同一组数据的配色示意。[桌面用例](../../windows/tests/Pasto.Windows.Tests/SavedLinkArtworkEvidence.cs) · [WPF 模板父级](https://learn.microsoft.com/en-us/dotnet/api/system.windows.frameworkelement.templatedparent?view=windowsdesktop-10.0) · [WPF 绑定路径](https://learn.microsoft.com/en-us/dotnet/desktop/wpf/advanced/propertypath-xaml-syntax)

## 卡头字重与行内改名

![同一张链接卡的常规与行内编辑状态。上方为 macOS 原生视图，下方为 Windows 候选示意。](panel-reference-evidence-2026-11-26/card-header-editor-style-comparison.png)

macOS 常规卡头使用 15 点中等字重标题和 12 点、80% 不透明度的白色时间。紧凑标题使用 13 点半粗体。Windows 候选统一常规卡头的字重和时间配色。打开行内改名时，输入框同步卡头的字号、字重、颜色和最大宽度，光标使用同一文字色。封面就绪或图案换绑时，现有编辑框接收样式更新。[macOS 常规卡片原图](panel-reference-evidence-2026-11-26/macos/saved-link-artwork-mac-card.png) · [macOS 紧凑卡改名原图](panel-reference-evidence-2026-11-26/macos/card-header-editor-mac-cover.png) · [Windows 卡头](../../windows/src/Pasto.Windows/PanelWindow.xaml) · [Windows 编辑框](../../windows/src/Pasto.Windows/PanelWindow.CardMetadata.cs)

macOS 离屏原生卡片用同一份 120 × 64 封面，进入 AppKit 行内编辑并核对草稿为「待编辑」。Windows x64 应用和桌面用例通过交叉编译。用例进入行内编辑后换绑缓存中的封面与图标，检查草稿、焦点、光标位置及 Esc 取消，并采集换绑前后的画面和耗时。Windows 测试机仍在系统安装许可页，图中下方为候选样式示意，端到端耗时待测。[macOS 标题代码](../../replica/Sources/Pasto/UI/ReplicaCardTitle.swift) · [Windows 桌面用例](../../windows/tests/Pasto.Windows.Tests/SavedLinkArtworkEvidence.cs)

## 单击卡片标题与双击回贴

![同一张紧凑链接卡的单击改名和编辑中状态，上方为 macOS 原生画面，下方为 Windows 候选示意](panel-reference-evidence-2026-11-26/card-title-pointer-comparison.png)

macOS 的原生卡片收到单次鼠标按下，焦点进入行内编辑器。离屏捕获记录了编辑器初始选区和输入「待编辑」之后的状态。Windows 候选在首次无修饰键点击标题时立即进入编辑。同一次双击的第二次按下命中同一卡片时，取消临时改名并回贴原始内容。已开始输入或单独打开的编辑框继续按文本控件规则处理双击选中文字。两次按下由 WPF 的系统点击计数识别。[macOS 首击原图](panel-reference-evidence-2026-11-26/macos/card-title-pointer-mac-first-click.png) · [macOS 草稿原图](panel-reference-evidence-2026-11-26/macos/card-title-pointer-mac-draft.png) · [Windows 点击派发](../../windows/src/Pasto.Windows/PanelWindow.cs) · [WPF 点击计数实现](https://raw.githubusercontent.com/dotnet/wpf/v10.0.14/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Input/MouseDevice.cs)

Windows x64 应用与桌面用例已交叉编译。用例核对单击到编辑首帧、开始输入后双击选词，以及独立 Windows 原生输入框处的双击回贴、焦点恢复和单次替换。Windows 测试机仍在系统安装许可页，实际截图和端到端耗时待测。[行内改名用例](../../windows/tests/Pasto.Windows.Tests/SavedLinkArtworkEvidence.cs) · [原控件回贴用例](../../windows/tests/Pasto.Windows.Tests/PastePerformance.cs)

## 多选卡片的按下与拖动

![同一组链接松开后保留三张和延时收成一张。上方为 macOS 原生截图，下方为 Windows 候选示意。](panel-reference-evidence-2026-11-26/card-selection-press-comparison.png)

macOS 在三张卡片已选中时单击第二张，松开后仍保留整组，离屏原生用例观测到约 458 毫秒后只保留第二张。按住时移动 1 点，即使未达到拖动阈值，530 毫秒后仍保留原多选。Windows 候选同步 450 毫秒的选区行为。按住移动时取消收起，移动距离超过 3 点时按当前选区顺序开始拖动。后续操作改变选区或查询、收起面板时，旧按压不会影响新选区。[macOS 保留三张原图](panel-reference-evidence-2026-11-26/macos/card-selection-press-mac-retained.png) · [macOS 单选原图](panel-reference-evidence-2026-11-26/macos/card-selection-press-mac-collapsed.png) · [macOS 按压实现](../../replica/Sources/Pasto/UI/ReplicaNativeCardCollection.swift) · [Windows 拖动实现](../../windows/src/Pasto.Windows/PanelWindow.DragDrop.cs)

之前每次鼠标按下都会从当前选区生成拖放数组。用生产 `CardSlot` 和旧的投影逻辑，在主机用一万张选中卡片测得每次平均分配 80,096 字节。候选只在超过拖动阈值时生成数组，点击本身跳过该项分配。Windows 用例采集松开后保留选区及延时收起，另测试按住鼠标时的阈值内移动。Windows 测试机仍在系统安装许可页，WPF 选区截图和拖动首帧耗时待测。[测量记录](panel-reference-evidence-2026-11-26/card-selection-press-evidence.log) · [Windows 选区实现](../../windows/src/Pasto.Windows/PanelWindow.Selection.cs) · [桌面用例](../../windows/tests/Pasto.Windows.Tests/SavedLinkArtworkEvidence.cs)

## 单卡与多卡拖动缩略图

![同一组链接的单卡与多卡拖动缩略图，上方为 AppKit 原生缩略图及组合展示，下方为 Windows 候选示意](panel-reference-evidence-2026-11-26/multiple-card-drag-preview-comparison.png)

macOS 用同一组链接通过原生拖动缩略图生成路径取得四张 310 × 310 像素图。单卡封面的中心 alpha 为 0.8，多选中的同一封面为 1.0。缩略图没有选中描边，采集后仍保留面板内三张卡片的选区。多卡参考图使用这些原始缩略图组合展示。AppKit 在实际拖动时负责堆叠和旋转。[单卡原图](panel-reference-evidence-2026-11-26/macos/card-drag-mac-single-cover.png) · [多选封面](panel-reference-evidence-2026-11-26/macos/card-drag-mac-multiple-1.png) · [多选图标](panel-reference-evidence-2026-11-26/macos/card-drag-mac-multiple-2.png) · [多选占位](panel-reference-evidence-2026-11-26/macos/card-drag-mac-multiple-3.png) · [采集记录](panel-reference-evidence-2026-11-26/multiple-card-drag-preview-evidence.log) · [AppKit 拖动排列](https://developer.apple.com/documentation/appkit/nsdraggingformation)

Windows 从已经渲染的卡片内容取图，省略外层选中框。抓取的卡片保持指针位置，多选使用最多四张可见卡片，一次输出最大边长 512 像素的冻结位图。普通拖动时以固定小角度交错叠放，开始拖动时按住 Ctrl 使用斜向叠放。超出可见范围的选中项仍参与拖放。跟随鼠标复用位图，Esc 取消后关闭浮层。Windows x64 应用和桌面用例已交叉编译，真实叠放、指针锚点、跨屏和拖动首帧待测。[Windows 取图及跟随](../../windows/src/Pasto.Windows/DragPreviewWindow.cs) · [Windows 可见卡片筛选](../../windows/src/Pasto.Windows/PanelWindow.DragDrop.cs) · [Windows 桌面用例](../../windows/tests/Pasto.Windows.Tests/SavedLinkArtworkEvidence.cs)

## 组内拖动落点与排序写入

![同一组 A、B、C 卡片的三种拖放结果，左侧为 macOS 原生结果，右侧为 Windows 候选示意](panel-reference-evidence-2026-11-26/group-reorder-drop-range-comparison.png)

macOS 在卡片实际框架的左右各扩展 24 点，再以卡片中线决定前后。Windows 候选在卡片区内用相同的 24 点范围解析间隙与首尾留白，卡片之间的两个有效邻项对应同一个插入边界。范围包含卡片区两侧的留白。拖到卡片区外沿用现有分组标签处理规则。[macOS 落点代码](../../replica/Sources/Pasto/UI/ReplicaNativeCardCollection.swift#L685) · [Windows 落点代码](../../windows/src/Pasto.Windows/PanelWindow.DragDrop.cs) · [WPF 放置事件](https://learn.microsoft.com/en-us/dotnet/api/system.windows.uielement.allowdrop?view=windowsdesktop-10.0)

macOS 使用原生排序入口采集 A、B、C 的初始顺序及三个落点结果。依次移动 C 到 A、B 之间、第一张之前和最后一张之后，C 在每个结果中保持选中。Windows 完整桌面用例准备真实鼠标的三个落点。测试机仍停在系统安装许可页，Windows 实际落点、滚动和可见响应耗时待测。[初始原图](panel-reference-evidence-2026-11-26/macos/group-reorder-range-mac-before.png) · [间隙原图](panel-reference-evidence-2026-11-26/macos/group-reorder-range-mac-between.png) · [首位原图](panel-reference-evidence-2026-11-26/macos/group-reorder-range-mac-first.png) · [末位原图](panel-reference-evidence-2026-11-26/macos/group-reorder-range-mac-last.png) · [Windows 真实拖动用例](../../windows/tests/Pasto.Windows.Tests/Program.cs)

已有连续序号的分组只保存实际变位的记录。旧库此前缺少序号时，仍在首次成功的重排中补齐。用同一万条数据、每种操作在各版本采集 140 次的主机测试中，相邻重排的 Core P95 从 17.60 降到 8.22 毫秒，首项移到末尾为 17.38 和 17.89 毫秒。609 项 Core 检查通过，包含新旧排序及跨连接读取。[基准原始样本](panel-reference-evidence-2026-11-26/group-reorder-drop-range-benchmark.json) · [存储事务](../../windows/src/Pasto.Core/ClipboardRepository.cs)

## 组内重排首帧与后台保存

![同一组卡片重排前和新顺序，上方为 macOS 原生视图，下方为 Windows 候选示意](panel-reference-evidence-2026-11-26/group-reorder-first-frame-comparison.png)

当被拖卡片和目标都已载入时，Windows 在放下事件中先用和事务相同的规则更新可见顺序，再等待后台保存。事务返回相同顺序时直接保留列表。保存失败时恢复原排序并保留当前选择。若用户已切到其他分组，返回结果不会覆盖新列表。拖放跨越已载入范围时，使用事务返回数据更新实际页面。[macOS 排序前原图](panel-reference-evidence-2026-11-26/macos/group-reorder-range-mac-before.png) · [macOS 排序后原图](panel-reference-evidence-2026-11-26/macos/group-reorder-range-mac-between.png) · [Windows 放下与排序更新](../../windows/src/Pasto.Windows/PanelWindow.DragDrop.cs) · [顺序计算及事务](../../windows/src/Pasto.Core/ClipboardRepository.cs)

macOS 主机用生产的顺序更新方法和受控后台任务运行八项检查，覆盖等待时显示新顺序、保存完成后的原位保留、失败恢复、切组后的迟到结果、外部顺序校正、跨页范围及空结果。桌面用例另用实际 SQLite 写锁和触发器复现等待与失败，采集排序保存前后、回滚画面和松手到观测顺序的时间。测试机仍停在 Windows 安装许可页，桌面画面及耗时待测。[受控检查记录](panel-reference-evidence-2026-11-26/group-reorder-transition-check.log) · [Windows 桌面用例](../../windows/tests/Pasto.Windows.Tests/Program.cs)

也评估了把受影响位置合并成单条 SQLite 写入的方案。在万条组首项移到末尾的主机样本中，批量方案 P95 为 39.62 毫秒，原写入路径为 17.15 毫秒。本轮候选沿用原写入路径。避开全套 Core 测试后重跑，每种操作每版采集 140 次。首项移到末尾的 P95 为 15.97 和 15.84 毫秒，相邻重排为 5.56 和 5.88 毫秒。这些是存储层时间。最终 610 项 Core 检查通过，包含第二项写入失败时回滚整次重排。[批量 SQL 实验数据](panel-reference-evidence-2026-11-26/group-reorder-bulk-evaluation.json) · [保留路径的复核样本](panel-reference-evidence-2026-11-26/group-reorder-first-frame-benchmark.json)

## 已保存的链接名称

macOS 离屏原生面板用具名剪贴板写入相同网址及 `public.url-name`，实测名称显示在简写网址上方。关闭链接预览图案后，名称保留，网址恢复完整格式。上图为有名称和无名称的 macOS 卡片，下图为 Windows 旧包的另一组数据。[macOS 浅色](panel-reference-evidence-2026-11-26/macos/saved-link-mac-card.png) · [macOS 关闭图案](panel-reference-evidence-2026-11-26/macos/saved-link-mac-card-disabled.png) · [macOS 深色](panel-reference-evidence-2026-11-26/macos/saved-link-mac-card-dark.png) · [macOS 独立预览](panel-reference-evidence-2026-11-26/macos/saved-link-mac-standalone.png) · [macOS 独立预览关闭图案](panel-reference-evidence-2026-11-26/macos/saved-link-mac-standalone-disabled.png) · [Windows 旧包原图](panel-wheel-evidence-2026-11-26/windows/file-link-previews.png)

![macOS 显示已存链接名称，Windows 旧包链接卡片作为布局参考](panel-reference-evidence-2026-11-26/saved-link-name-comparison.png)

Windows 首帧先显示本地网址和指南针。后台读取现有 HTML 表示的 UTF-8 片段，匹配完整 HTTP(S) 地址后补上名称。卡片、附着预览和独立预览共用缓存，同一 HTML 对应其他地址时保持无名称状态。复制格式与完整网址保留。Core 覆盖旧记录、UTF-8 字节偏移、HTML 实体、仅显示有效目标及超长网址。新版的五个截图状态和名称出现耗时待 Windows 桌面验证，会话仍停在安装许可页。后续候选也支持已保存的嵌入图片。[图片布局对照](#链接封面图标与占位) ·[Microsoft HTML 剪贴板格式](https://learn.microsoft.com/zh-cn/windows/win32/dataxchg/html-clipboard-format) · [名称读取](../../windows/src/Pasto.Core/LinkClipboardMetadata.cs) · [共享标签](../../windows/src/Pasto.Windows/SavedLinkNameLabel.cs) · [桌面用例](../../windows/tests/Pasto.Windows.Tests/SavedLinkNameEvidence.cs)

## 快贴后的选区与历史顺序

在 macOS 离屏原生面板中，先选第三张，再用 ⌘2 把第二张写入隔离的具名剪贴板。原第二张移到最前，蓝框留在操作前的第一张。重新显示面板后，仍选中同一张卡。[快贴前选中第三张](panel-reference-evidence-2026-11-26/macos/quick-paste-mac-selection-before.png) · [第二张置顶](panel-reference-evidence-2026-11-26/macos/quick-paste-mac-selection-promoted.png) · [面板重新显示](panel-reference-evidence-2026-11-26/macos/quick-paste-mac-selection-returned.png)

![macOS 快贴置顶后按卡片身份保留选区，Windows 旧包历史面板作为参考](panel-reference-evidence-2026-11-26/quick-paste-selection-comparison.png)

Windows 候选从当前首屏直接取目标和原第一张，复位时立即把原第一张带回视口。位于尾页时，一次读取标准首屏，复用同一结果派发快贴并恢复选区。期间发生新选择或切换查询时，迟到的结果失效。主机以真实 SQLite 和替代窗口状态验证派发、首屏免读取、尾页一个读取及历史置顶后按身份保留选区。在同一主机预热后交替采样 100 组，原先读取 9 条记录的 P95 为 0.123 毫秒，命中标准首屏缓存的 P95 为 0.009 毫秒。这项计时覆盖本地仓库读取。Windows 桌面用例包含五个状态和首屏、尾页的界面计时，因会话仍在安装许可页，实际截图及端到端耗时待测。图下方为旧包另一组数据的历史面板。[快贴入口](../../windows/src/Pasto.Windows/PanelWindow.cs) · [桌面用例](../../windows/tests/Pasto.Windows.Tests/QuickPasteSelectionEvidence.cs) · [Windows 旧包原图](panel-response-evidence-2026-11-26/windows/notepad-pasto-panel.png)

## 卡片快捷键提示

macOS 离屏原生面板使用三张相同的测试文本卡，分别设置原生提示视图读取的修饰键组合，采集释放、编号、纯文本和组合状态。标准卡片是 232 × 232 点，紧凑卡片是 152 × 152 点，两种尺寸的提示均高 19 点、圆角 4 点、距右边和底边各 8 点。[释放](panel-reference-evidence-2026-11-26/macos/mac-shortcut-badges-released.png) · [编号](panel-reference-evidence-2026-11-26/macos/mac-shortcut-badges-quick.png) · [纯文本](panel-reference-evidence-2026-11-26/macos/mac-shortcut-badges-plain.png) · [组合](panel-reference-evidence-2026-11-26/macos/mac-shortcut-badges-combined.png) · [深色紧凑组合](panel-reference-evidence-2026-11-26/macos/mac-shortcut-badges-compact-dark-combined.png)

![macOS 卡片同时显示快贴编号与纯文本图标，Windows 旧包历史面板置于下方供比较](panel-reference-evidence-2026-11-26/card-shortcut-hints-comparison.png)

Windows 候选在卡片列表拥有焦点且按住配置的修饰键时显示相应提示。快贴编号始终对应当前结果的前九张；尾页继续显示纯文本图标。各卡片复用现有虚拟化容器的序号，无需为了显示提示查询历史。主机替代环境验证组合、改键、关闭、失去焦点和跨页编号，Windows 用例追加标准、紧凑及深色等七个状态。图下方使用旧包历史面板。Windows 测试会话停在安装许可页，新版渲染和首帧仍待实测。[Windows 视图](../../windows/src/Pasto.Windows/PanelWindow.xaml) · [状态与编号](../../windows/src/Pasto.Windows/PanelWindow.ShortcutHints.cs) · [Windows 桌面用例](../../windows/tests/Pasto.Windows.Tests/CardShortcutHintsEvidence.cs) · [Windows 旧包原图](panel-response-evidence-2026-11-26/windows/notepad-pasto-panel.png)

## 数字键快速回贴的释放顺序

macOS 离屏原生面板使用两张文本卡。向原生面板发送 ⌘2 后，第二张卡片写入具名剪贴板并来到历史首位，文字与 Windows 桌面用例相同。Windows 旧包图来自此前记事本回贴流程。[macOS 快贴前](panel-reference-evidence-2026-11-26/macos/quick-paste-mac-before.png) · [macOS 快贴后](panel-reference-evidence-2026-11-26/macos/quick-paste-mac-after.png) · [Windows 旧包](panel-response-evidence-2026-11-26/windows/notepad-pasto-panel.png)

![macOS 数字快贴后与 Windows 旧包回贴前的面板对照](panel-reference-evidence-2026-11-26/quick-paste-release-comparison.png)

Windows 在数字首次按下时确定卡片，忽略放开前的连发。当前位于后续分页时，异步读取整组开头仍保留此次触发的数字键。先松开 Ctrl 时焦点继续留在面板，松开所用的数字键后才恢复原焦点。主机替代环境对主键区 2 和小键盘 2 执行生产等待和派发逻辑，验证各派发一次。Windows 桌面用例模拟两种数字键及连发，检查另一个输入框、原光标与剪贴板序号，并记录松开至文字出现的耗时。会话仍停在安装许可页，新版各状态截图和实机耗时待补。[面板按键处理](../../windows/src/Pasto.Windows/PanelWindow.cs) · [焦点恢复](../../windows/src/Pasto.Windows/AppController.cs) · [桌面用例](../../windows/tests/Pasto.Windows.Tests/PastePerformance.cs)

macOS 按住配置的修饰键时会在卡片右下角显示快速粘贴编号或纯文本图标。[对应候选与验证记录](#卡片快捷键提示) · [macOS 提示样式](../../replica/Sources/Pasto/UI/OriginalCardShortcutIndicator.swift)

## 准备回贴时保留新复制

macOS 原生面板记录图片写回前的状态。写回 1600 × 1200 PNG 并核对原始字节后，用同一具名剪贴板复制一段文字，新文本位于历史首位，剪贴板保留其原文。取证在后台运行，使用隔离的具名剪贴板。下方 Windows 旧包是另一组数据的历史面板局部。[macOS 写回前](panel-reference-evidence-2026-11-26/macos/panel-system-copy-mac-image.png) · [macOS 新复制后](panel-reference-evidence-2026-11-26/macos/panel-system-copy-mac-latest.png) · [Windows 旧包原图](panel-wheel-evidence-2026-11-26/windows/file-link-previews.png)

![macOS 新复制后的原生历史与 Windows 旧包历史的上下对照](panel-reference-evidence-2026-11-26/panel-system-copy-comparison.png)

Windows 候选在读取直接回贴的数据前记录剪贴板序号，写入前及等待剪贴板解除占用后的重试都会核对。序号更新后退出旧回贴，无需等待历史写入。主机替代环境执行生产派发和提交逻辑，验证新复制保留、旧请求不发 Ctrl+V、同序号回贴、显式复制和 Stack 快捷键。Windows 用例暂停解码，主动写入并采集一份新文本，再放行旧动作，核对新内容、序号和历史回调。Windows 会话仍停在安装许可页，新版实拍及桌面响应耗时待测。[回贴调度](../../windows/src/Pasto.Windows/AppController.cs) · [剪贴板提交](../../windows/src/Pasto.Windows/ClipboardService.cs) · [Windows 回归](../../windows/tests/Pasto.Windows.Tests/ImageTransferQueueEvidence.cs)

## 重新打开面板时保护回贴焦点

macOS 在隔离进程中隐藏并重新显示含文字与 1600 × 1200 图片的原生面板，核对当前选区及私有剪贴板，随后选中文本并写回。取证使用后台窗口和具名剪贴板。对照图下方是 Windows 旧包在记事本回贴前的面板。[macOS 隐藏前](panel-reference-evidence-2026-11-26/macos/paste-reopen-mac-before.png) · [macOS 重新显示后](panel-reference-evidence-2026-11-26/macos/paste-reopen-mac-returned.png) · [macOS 改选文本](panel-reference-evidence-2026-11-26/macos/paste-reopen-mac-text-selected.png) · [Windows 旧包原图](panel-response-evidence-2026-11-26/windows/notepad-pasto-panel.png)

![macOS 重新显示的面板与 Windows 旧包回贴前的面板对照](panel-reference-evidence-2026-11-26/panel-paste-reopen-comparison.png)

Windows 新面板打开时取消上一轮仍在准备的请求，按当前前台捕获目标和焦点。旧动作在恢复激活后再次检查取消状态，避免收起刚刚打开的面板。主机替代环境执行生产调度及焦点路径，核对旧解码解除阻塞、重新捕获目标和下一次回贴的派发条件。Windows 桌面用例通过鼠标双击触发图像回贴，模拟解码挂起，重开后核对剪贴板序号和独立进程接收的 Ctrl+V。随后验证文本只插入一次，并保留原光标两侧正文。Windows 会话仍停在许可页，实际输入框、四个状态截图和首帧时间待测。[焦点实现](../../windows/src/Pasto.Windows/AppController.cs) · [桌面用例](../../windows/tests/Pasto.Windows.Tests/PasteReopenEvidence.cs)

## 后发卡片复制与回贴

macOS 原生历史包含同尺寸的 1600 × 1200 图片与文本。先写回图片并比较 PNG 原始字节，再选择文本并写回私有剪贴板。最终系统返回文本，原文本卡片来到历史首位。下图为 Windows 旧包中另一组图片卡片。[macOS 选图片](panel-reference-evidence-2026-11-26/macos/panel-copy-image-selected.png) · [macOS 换选文本](panel-reference-evidence-2026-11-26/macos/panel-copy-text-selected.png) · [macOS 最终状态](panel-reference-evidence-2026-11-26/macos/panel-copy-text-latest.png) · [Windows 旧包原图](panel-wheel-evidence-2026-11-26/windows/file-link-previews.png)

![macOS 后发文本写回与 Windows 旧包面板上下对照](panel-reference-evidence-2026-11-26/panel-copy-supersession-comparison.png)

Windows 候选在用户发出新面板复制或回贴时取消旧动作，独立准备新内容。取消检查覆盖格式读取、剪贴板重试、焦点恢复和复制反馈。已发出的 Stack 粘贴继续等待目标读取，之后交给新面板动作。主机替代环境验证旧解码挂起期间接手、保留各自目标、取消 COM 重试及保留 Stack 顺序。Windows 桌面用例使用真实快捷键切到文本，核对后发请求的剪贴板序号及重开状态。候选版实拍、反馈首帧和原应用回贴耗时待 Windows 安装许可确认。[调度实现](../../windows/src/Pasto.Windows/AppController.cs) · [剪贴板写入](../../windows/src/Pasto.Windows/ClipboardService.cs) · [Windows 桌面用例](../../windows/tests/Pasto.Windows.Tests/ImageTransferQueueEvidence.cs)

## 写回后更新历史顺序

macOS 的 1600 × 1200 合成图片从第二张移到历史首位，剪贴板的 PNG 与原图逐字节相同。上图为 macOS 写回后的原生视图，下图为 Windows 旧包的历史卡片，使用另一组测试数据。[macOS 写回前](panel-reference-evidence-2026-11-26/macos/image-transfer-selected.png) · [macOS 写回后](panel-reference-evidence-2026-11-26/macos/image-transfer-after.png) · [Windows 旧包原图](panel-wheel-evidence-2026-11-26/windows/file-link-previews.png)

![macOS 写回后与 Windows 旧包历史卡片上下对照](panel-reference-evidence-2026-11-26/history-restore-comparison.png)

Windows 候选让系统剪贴板写入成功后，将卡片 ID 加入后续历史写入。复制浮层、焦点恢复和直接回贴无需等待数据库。后台按剪贴板线程收到的先后顺序提交采集和写回，多选卡片按选取顺序置顶，保留分组成员及组内排序。卡片菜单复制识别出的图中文字同样更新原图片的位置。清空历史后，清空前已发起的写回会跳过历史更新。[剪贴板写入](../../windows/src/Pasto.Windows/ClipboardService.cs) · [历史队列](../../windows/src/Pasto.Windows/AppController.cs)

主机以真实 SQLite 核对阻塞编码期间仍可提交写回通知，以及解除阻塞后的混合顺序、多选、组内排序和清空保护。Windows 桌面用例会用 Ctrl+C 写回图片，核对像素和原卡片 ID，重新打开面板并截图。Windows 测试机仍停在安装许可页，实际出帧和候选版截图待测。[Windows 桌面用例](../../windows/tests/Pasto.Windows.Tests/ImageCaptureQueueEvidence.cs)

## 大图写回和剪贴板响应

macOS 原生视图用具名私有剪贴板恢复一张 1600 × 1200 的合成图片。恢复所得 PNG 与原始文件逐字节相同。恢复后图片从第二张移到历史首位，后续文本随之移到第二张。本节所用 Windows 旧包的写回路径没有更新卡片位置。[macOS 写回前](panel-reference-evidence-2026-11-26/macos/image-transfer-selected.png) · [macOS 写回后](panel-reference-evidence-2026-11-26/macos/image-transfer-after.png)

对照图按逻辑像素对齐左侧卡片区域。上图是本轮的 macOS 原生视图，下图是 Windows 旧包中另一组测试数据。[Windows 旧包原图](panel-wheel-evidence-2026-11-26/windows/file-link-previews.png)

![macOS 本轮与 Windows 旧包的图片卡片对照](panel-reference-evidence-2026-11-26/image-transfer-queue-comparison.png)

Windows 候选把已存 PNG 解码和较大载荷的格式准备移到后台，剪贴板线程继续处理通知并负责最终系统写入。在提交和重试前均核对请求序号，后发的 Pasto 写入可以替代未提交的旧请求。主机替代环境检查通过，覆盖格式顺序、标记、写入序号、COM 重试、取消及 Stack 的提交。Windows 桌面用例会实际阻塞解码，核对后续文本能进入剪贴板历史、解除阻塞后写回的原始图像像素，以及后发文本能保留在系统剪贴板中。测试机仍停在 Windows 安装许可页，候选版桌面截图和耗时待采集。[写回实现](../../windows/src/Pasto.Windows/ClipboardService.cs) · [Windows 桌面用例](../../windows/tests/Pasto.Windows.Tests/ImageTransferQueueEvidence.cs)

## 大图采集和历史顺序

macOS 使用私有剪贴板先复制已有文本，再复制 1600 × 1200 的合成图和后续文本。两张原生历史视图均为 3024 × 664 像素，最终顺序为后续文本、图片、已有文本。Windows 对照中的旧包使用独立的一组混合卡片数据。[macOS 复制前](panel-reference-evidence-2026-11-26/macos/image-capture-queue-before.png) · [macOS 复制后](panel-reference-evidence-2026-11-26/macos/image-capture-queue-after.png) · [Windows 旧包](panel-wheel-evidence-2026-11-26/windows/file-link-previews.png)

![macOS 原生图片采集前后与 Windows 旧包图片卡片的对照](panel-reference-evidence-2026-11-26/image-capture-queue-comparison.png)

Windows 候选在剪贴板读取时缓存并冻结位图。后台保存队列生成 PNG 和缩略图，编码期间持有的待处理字节按原始像素估算。生成图片格式先于获取历史写入锁，清空后会跳过旧快照。Windows 桌面用例用同尺寸合成图阻塞编码，验证期间写回旧卡片和接收新的文本，随后核对入库顺序、全分辨率像素和缩略图。截图及出帧时间待 Windows 测试机通过安装许可页。[剪贴板读取](../../windows/src/Pasto.Windows/ClipboardService.cs) · [快照编码](../../windows/src/Pasto.Windows/ClipboardSnapshot.cs) · [Windows 桌面用例](../../windows/tests/Pasto.Windows.Tests/ImageCaptureQueueEvidence.cs)

## 常驻重新唤起

重新打开时，数据版本未变便复用标签快照和最近一次无筛选的文本搜索首屏。标签、历史首屏、分组首屏和文本搜索沿用同一个 SQLite 读取连接检测版本。应用或 MCP 提交后，下一次读取取得当前结果。 已通过两个本机独立进程验证，MCP 新建分组和条目后，持有原读取连接的进程读到两项变动。文字、筛选条件和分页范围仍由原查询决定。[读取实现](../../windows/src/Pasto.Core/ClipboardRepository.cs) · [跨连接回归](../../windows/tests/Pasto.Core.Tests/Program.cs)

在 Apple 芯片 macOS 26.2 上，用同一个一万条记录、48 个分组的临时库交替运行修改前后的 Core。每个版本、每个状态采样 480 次。计时从同时发出标签和首屏请求，到两次读取均完成。[样本与环境](panel-response-evidence-2026-11-26/core/warm-panel-reopen.json)

| 重开前的状态 | 修改前 P95 | 修改后 P95 |
| --- | ---: | ---: |
| 标签和剪贴板历史首屏 | 0.143 ms | 0.032 ms |
| 标签和相同文本搜索首屏 | 5.146 ms | 0.031 ms |

Windows 烟测在面板打开时设置搜索，关闭后分别在无变动和另一连接写入的情况下重新打开。用例核对焦点、文字、卡片及新增结果，并保存 `warm-reopen-unchanged.png` 和 `warm-reopen-updated.png`。当前候选的 Windows 首帧、Chrome 显示及截图待采集。[Windows 用例](../../windows/tests/Pasto.Windows.Tests/Program.cs) · [候选安装程序](../../windows/dist/Pasto-Windows-0.1.0-x64-Setup-warm-reopen-qa.exe)
