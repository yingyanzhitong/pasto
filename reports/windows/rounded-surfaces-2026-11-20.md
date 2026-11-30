# Pasto Windows 圆角背景与 macOS 对照

2026-11-20 · macOS 26.2 原生面板 · Windows Server 2025 Standard 10.0.26100 x64，96 DPI

本轮用 macOS 实测的控件尺寸、源码和两端截图逐项核对。Windows 圆角用 WPF 圆弧与半透明叠色呈现，macOS 使用连续曲线、系统玻璃及原生弹层材质，背景观感仍会随底下的窗口变化。截图使用隔离的合成数据。点击图片可看原图。

## 剪贴板标签与工具栏

| macOS 26.2 | Windows 修复前 | Windows 修复后 |
| --- | --- | --- |
| [![macOS 工具栏](rounded-evidence-2026-11-20/macos/toolbar-detail.png)](rounded-evidence-2026-11-20/macos/history.png) | [![上一轮 Windows 工具栏](rounded-evidence-2026-11-20/windows/previous-toolbar-detail.png)](source-icons-evidence-2026-11-19/history.png) | [![新版 Windows 工具栏](rounded-evidence-2026-11-20/windows/toolbar-detail.png)](rounded-evidence-2026-11-20/windows/history.png) |

剪贴板标签为 **78 × 28 点**，半径 **14 点**。选中背景为约 10% 黑色，悬停在已选中的胶囊上保留选中底色。未选中控件悬停约 5%，按下约 15%。搜索和加号按钮高 32 点，更多按钮高 44 点。放大镜与剪贴板标签之间按原生间距留白。焦点环画在外沿。按钮按住时只显示按压底色，控件尺寸和内部位置保持稳定。

| 状态 | macOS | Windows |
| --- | --- | --- |
| 选中的剪贴板标签悬停 | [Mac](rounded-evidence-2026-11-20/macos/history-hover-detail.png) | [Windows](rounded-evidence-2026-11-20/windows/win-history-hover.png) |
| 搜索按钮悬停 | [Mac](rounded-evidence-2026-11-20/macos/toolbar-hover-detail.png) | [Windows](rounded-evidence-2026-11-20/windows/win-toolbar-hover.png) |
| 搜索按钮按下 | 根据原生控件的按压底色实现 | [Windows 鼠标按住实拍](rounded-evidence-2026-11-20/windows/win-toolbar-pressed.png) |

### 2026-11-27 工具栏图形与点击区域

![macOS 和修订前 Windows 的搜索、加号和更多操作图形](apponfly-evidence-2026-11-27/toolbar-glyph-comparison.png)

比较同一分组的 macOS 2× 原生图与 AppOnFly Windows 1× 实拍。按深色笔划的像素边界换算，两端搜索放大镜约 16 点，macOS 加号约 13.5 点，Windows 旧版约 16 点。macOS 更多菜单的圆点直径约 3 点、中心间距约 6.25 点。[macOS 原图](panel-reference-evidence-2026-11-26/macos/group-marker-regular.png) · [Windows 原图](apponfly-evidence-2026-11-27/primary-group-keys-next.png)

Windows 候选把加号调整为约 13.6 点并采用圆形笔划端点，更多菜单采用三枚定宽圆点。加号按钮为 32 × 32 点，更多菜单按钮为 44 × 44 点。新建分组桌面用例在距按钮左上角 (8, 12) 点处点击，核对字形之外的区域也能进入命名。新版 Windows 筹备帧、缩放和截图待桌面复测。[Windows 工具栏模板](../../windows/src/Pasto.Windows/PanelWindow.xaml) · [点击用例](../../windows/tests/Pasto.Windows.Tests/PrimaryPanelEvidence.cs)

## 2026-11-27 深色标签的选中、悬停与按压

![macOS 原生标签四种状态，以及 Windows 旧配置和候选配置的画刷对照](panel-reference-evidence-2026-11-26/toolbar-tab-shades-comparison.png)

macOS 原生标签在同一个固定底色下取图。已选的剪贴板标签移入光标后，背景像素与移入前相同。未选分组悬停使用 5%，选中使用 10%，按住使用 15%。Dark Aqua 使用白色，Aqua 使用黑色。透明度通过原生画刷读取，PNG 用于核对各状态的绘制与优先级。[Mac 深色原图](panel-reference-evidence-2026-11-26/macos/toolbar-tabs-dark-states.png) · [Mac 浅色原图](panel-reference-evidence-2026-11-26/macos/toolbar-tabs-light-states.png) · [画刷及像素日志](panel-reference-evidence-2026-11-26/toolbar-tab-shades.log)

Windows 候选的深色工具栏三种画刷分别使用约 5%、10% 和 15% 白色。选中优先于悬停，按住时使用按压色，松手时才切换标签。Windows 桌面用例用真实光标和按下事件采集四个深色状态，再切回浅色，核对选中标签及模板表面的复用，记录悬停或按下至 WPF 准备帧的时间。Windows 测试机仍停在系统许可页，图中 Windows 行是资源色值对照，新版截图和响应时间待测。[Windows 深色画刷](../../windows/src/Pasto.Windows/PanelDarkColors.xaml) · [Windows 用例](../../windows/tests/Pasto.Windows.Tests/PrimaryPanelEvidence.cs)

## 其他圆角背景

| 区域 | 对齐项 | macOS | Windows |
| --- | --- | --- | --- |
| 面板外壳 | 26 点、1 点浅描边。卡片与确认遮罩都沿外壳裁剪。 | [Mac](rounded-evidence-2026-11-20/macos/history.png) | [Windows](rounded-evidence-2026-11-20/windows/history.png) |
| 搜索 | 本体 32 点高、16 点半径，焦点环在外侧。搜索框单独居中，右侧剪贴板缩成 31 点按钮。宽度按 400 点与面板四分之一取较大值，窄窗口内收。 | [Mac](rounded-evidence-2026-11-20/macos/search-focus.png) | [Windows](rounded-evidence-2026-11-20/windows/03-search-focus.png) |
| 搜索类型标签 | 20 点高、10 点半径，与选中标签使用同一灰色叠层。macOS 与 Windows 的类型标签内容、菜单条目范围存在差异。 | [Mac 标签](rounded-evidence-2026-11-20/macos/search-chip.png) · [筛选弹层](rounded-evidence-2026-11-20/macos/search-filters.png) | [Windows 标签](rounded-evidence-2026-11-20/windows/search-filter-active.png) · [筛选菜单](rounded-evidence-2026-11-20/windows/search-filter-menu.png) |
| 分组与改名 | 28 点高、14 点半径，分组之间留 8 点。编辑时淡色胶囊和焦点环包住色点与名称。 | [已选中](rounded-evidence-2026-11-20/macos/group-selected.png) · [编辑中](rounded-evidence-2026-11-20/macos/18-group-rename.png) | [已选中](rounded-evidence-2026-11-20/windows/10-group-member.png) · [编辑中](rounded-evidence-2026-11-20/windows/07-group-create.png) |
| 卡片和图片角标 | 卡片内容按 16 点裁剪，选中框 20 点。阴影收浅。图片角标 19 点高、4 点圆角。 | [Mac](rounded-evidence-2026-11-20/macos/history.png) | [Windows](rounded-evidence-2026-11-20/windows/history.png) |
| 菜单和子菜单 | 分组、卡片、搜索和更多菜单共用 10 点圆角灰底和浅描边。Windows 托盘菜单沿用同一灰色，保留系统托盘入口。 | [分组菜单](rounded-evidence-2026-11-20/macos/group-menu.png) · [颜色子菜单](rounded-evidence-2026-11-20/macos/group-colors.png) · [更多](rounded-evidence-2026-11-20/macos/19-more-menu.png) | [分组菜单](rounded-evidence-2026-11-20/windows/group-menu.png) · [颜色子菜单](rounded-evidence-2026-11-20/windows/group-color-menu.png) · [更多实拍](rounded-evidence-2026-11-20/windows/win-more-menu.png) |
| 删除确认 | 360 点宽、16 点半径、柔灰底与浅边。8% 遮罩从卡片区起始，保持工具栏亮度。 | [Mac](rounded-evidence-2026-11-20/macos/11-group-delete-confirm.png) | [Windows](rounded-evidence-2026-11-20/windows/11-group-delete-confirm.png) |

补拍了 Windows 独立悬浮面和托盘操作。提示采用圆角底。托盘已在云桌面实测右键打开和暂停后重新打开。Windows 卡片区保留悬停可见的滚动抓手，安装程序和系统通知由系统界面绘制。[提示实拍](rounded-evidence-2026-11-20/windows/win-tooltip.png) · [托盘菜单](rounded-evidence-2026-11-20/windows/win-tray-detail.png) · [恢复采集菜单](rounded-evidence-2026-11-20/windows/win-tray-resume.png)

## 验证结果

最终 x64 安装包通过安装、启动、运行保护、卸载和 **44 项 Windows 烟测**，解包后的 480 个文件与自包含发布目录逐项哈希一致。Windows 10／11 客户端、混合缩放多屏和深色环境待实测。[Windows 终端日志](rounded-evidence-2026-11-20/windows/terminal.txt)

安装程序 SHA256 为 `f5672dda4d4e78c059c7fe7afbd25c602cfa2f77844c751699c9cb7e0aa60ce4`。

2026-11-26 重新量取分组主菜单及颜色子菜单，Windows 新版配置分别为 102 × 93 和 84 × 202 点，行高 24 点。候选的 Windows 实拍待采集。[原图和尺寸对照](panel-interaction-retest-2026-11-26.md#分组菜单布局)

## 2026-11-26 底色采样与高度调整

Windows 11 系统亚克力已接入可选候选。默认沿用灰底，同背景合成和动画性能待桌面复测。[双端背景原图与本轮改动](panel-response-2026-11-26.md#主面板系统亚克力)

从历史截图左上角起，向右定位到图像宽度减 100 像素。该列第 10 像素处，macOS 工具栏空白为 RGB 179、Alpha 255，Windows 旧截图为 RGB 173、Alpha 235。该列第 0 像素处分别为 RGB 232 和 RGB 193。macOS 截图记录了合成后的玻璃，Windows 图片为带透明度的 WPF 窗口渲染。候选版将 Windows 灰色画刷从 174 调整为 180，透明度仍为 235，并加亮顶部描边。实际合成需要在相同背景下复拍。[macOS 历史截图](rounded-evidence-2026-11-20/macos/history.png) · [Windows 旧历史截图](rounded-evidence-2026-11-20/windows/history.png) · [Windows 灰底与描边](../../windows/src/Pasto.Windows/PanelWindow.xaml)

macOS 通过顶部 10 点区域拖动。窗口高度范围为 252 至 412 点，默认 332 点，其中底部透明间距占 8 点。Windows 对应可见面板高度范围为 244 至 404 点，默认 324 点。卡片边长为可见高度减 92 点，拖动时沿工作区底部锚定，松开保存，双击恢复默认。Windows 测试包含真实鼠标拖动、同一记录保持选中、重新打开及复位截图，已编译，待实测。[macOS 高度处理](../../replica/Sources/Pasto/UI/ReplicaUIController.swift#L1952) · [Windows 高度处理](../../windows/src/Pasto.Windows/PanelWindow.cs)

### 面板连续圆角与桌面合成

macOS 外壳使用半径 26 点的连续圆角和 1 点内描边。Windows 候选版让背景、内容、确认遮罩沿同一个连续轮廓裁剪，描边中心线内收 0.5 点。轮廓在窗口尺寸变化时生成并冻结，滑入和滑出沿用同一份几何路径。实取 SwiftUI 左上角轮廓和内描边各 10 个控制点及端点，Windows 代码的坐标与两组原生路径的最大差值均小于 0.000001 点。[macOS 外壳源码](../../replica/Sources/Pasto/UI/PanelViews.swift#L46) · [Windows 连续轮廓](../../windows/src/Pasto.Windows/RoundedSurface.cs) · [AppKit 圆角参考](panel-reference-evidence-2026-11-26/macos/source-icon-accents-view.png)

桌面用例分别显示深色、浅色和蓝橙双色背景，取窗体矩形内的实际合成像素。测试核对面板角外的背景色、工具栏空白处的透出量，并沿双色分界线记录 11 个点的颜色。新截图同时包含底层窗口和透明面板。Windows 候选版使用灰色叠色，并随系统透明效果开关切换半透明和实色。macOS 面板使用系统玻璃材质，两端同背景实拍待验收。[Windows 桌面用例](../../windows/tests/Pasto.Windows.Tests/PanelBackdropEvidence.cs) · [Win32 叠层捕获](https://learn.microsoft.com/en-us/windows/win32/api/wingdi/nf-wingdi-bitblt)

| 测试背景 | Windows 计划输出 |
| --- | --- |
| 深灰 `#101010` | `panel-composed-dark.png` |
| 浅灰 `#F0F0F0` | `panel-composed-light.png` |
| 蓝 `#144696` 与橙 `#B4783C` | `panel-composed-split.png` |
| 双色背景，实色灰底 | `panel-composed-opaque.png` |
| 双色背景，恢复半透明灰底 | `panel-composed-restored.png` |
| 双色背景，独立原生 Acrylic 窗口 | `panel-system-acrylic-reference.png` |

.NET WPF 的系统材质入口会跳过启用 `AllowsTransparency` 的窗口。当前面板通过这类窗口绘制连续圆角，Acrylic 对照因此使用单独的非分层测试窗口。Windows 11 build 22621 起支持 Desktop Acrylic 对应的 DWM 属性。远程会话或虚拟机可能使用实色回退。测试在属性调用成功后还会读取双色边界的 11 个 RGB 样本，区分平坦底色、锐利边界和渐变边界。结果待 Windows 桌面采集。[WPF 实现](https://raw.githubusercontent.com/dotnet/wpf/v10.0.15/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Appearance/WindowBackdropManager.cs) · [微软 DWM 属性说明](https://learn.microsoft.com/en-us/windows/win32/api/dwmapi/ne-dwmapi-dwm_systembackdrop_type) · [系统材质回退条件](https://learn.microsoft.com/en-us/windows/apps/develop/ui/materials)

### 面板底色和文件卡片复核

这组历史截图可对照工具栏、卡片位置和外轮廓。macOS 图包含桌面背景合成，Windows 旧包 WPF 图保留透明度。沿用三种固定背景的桌面用例，分别比对深灰、浅灰和蓝橙分界的透出量及混合范围。macOS 当前锁屏，裁剪式桌面截图与 ScreenCaptureKit 取证均未成功。Windows 复测会话仍停在安装许可页。[macOS 原图](rounded-evidence-2026-11-20/macos/history.png) · [Windows 旧包原图](panel-wheel-evidence-2026-11-26/windows/file-link-previews.png) · [桌面用例](../../windows/tests/Pasto.Windows.Tests/PanelBackdropEvidence.cs)

![macOS 与 Windows 既有主面板截图上下对照](panel-reference-evidence-2026-11-26/panel-material-file-preview-comparison.png)

## 搜索空态与失焦选框

Windows 搜索空态的「无结果」保留 26 点中等字重，颜色改为 macOS 原生 `#B9B9B9`。默认蓝色 `#007AFF` 经 macOS 的 Generic Gray 转换并转回 sRGB，实测为 `(124, 124, 124)`。Windows 卡片区失焦时使用对应的 `#7C7C7C` 实色，收到焦点时使用蓝色。[macOS 空态和选框](../../replica/Sources/Pasto/UI/PanelViews.swift) · [macOS 灰阶转换](../../replica/Sources/PastoCore/OriginalSelectionAppearance.swift) · [Windows 样式](../../windows/src/Pasto.Windows/PanelWindow.xaml)

Windows 烟测已加入搜索框聚焦时的选框颜色、空态字号与灰色检查，并保留搜索命中和空态的截图点。此候选包已通过交叉编译和解包校验，截图待 Windows 桌面运行。[Windows 运行用例](../../windows/tests/Pasto.Windows.Tests/Program.cs)

当前 macOS 原生截图已归档，搜索词、卡片内容与新版 Windows 用例可配对。第一次搜索命中图没有选框。明确选中后，再将焦点交给搜索框，可以观察灰色选框。[搜索命中](panel-reference-evidence-2026-11-26/macos/search.png) · [失焦选区](panel-reference-evidence-2026-11-26/macos/search-selection-retained.png) · [搜索无结果](panel-reference-evidence-2026-11-26/macos/empty.png)

### 2026-11-27 深浅外观的卡片选框

![同一张卡片在 macOS 深浅外观及 Windows 浅色下的蓝灰选框](apponfly-evidence-2026-11-27/card-outline-focus-comparison.png)

用「标签对照 · 第二张卡片」和「对照 第二张」获取原生 AppKit 浅色和深色视图。两种外观下，AppKit 默认强调蓝的 sRGB 都为 `#007AFF`，通过实际的失焦灰阶转换后均为 `#7C7C7C`。两个 macOS 搜索聚焦原图的左边直线段均采到 124 灰阶。AppOnFly 浅色原图同卡片的左边线分别采到蓝色 `#007AFF` 和灰色 `#7C7C7C`。macOS 图取自离屏视图，本文用它比较选框颜色和状态。[macOS 浅色卡片聚焦](panel-reference-evidence-2026-11-26/macos/card-outline-light-focused.png) · [macOS 浅色搜索聚焦](panel-reference-evidence-2026-11-26/macos/card-outline-light-search-focused.png) · [macOS 深色卡片聚焦](panel-reference-evidence-2026-11-26/macos/card-outline-dark-focused.png) · [macOS 深色搜索聚焦](panel-reference-evidence-2026-11-26/macos/card-outline-dark-search-focused.png) · [原生取证代码](panel-reference-evidence-2026-11-26/CaptureMacCardOutline.swift)

此前 Windows 深色失焦选框借用紧凑时间的 `#ABABAB`。新版将聚焦蓝和失焦灰设为独立的冻结画刷，紧凑卡片的时间文字继续使用自身配色。Windows 用例在搜索持有焦点且卡片选中的状态下切换外观，核对所选记录、搜索焦点、选框和时间文字色，再保存深色截图。新版 Windows 桌面实拍及首帧耗时待测。[Windows 浅色卡片聚焦](apponfly-evidence-2026-11-27/primary-group-keys-next.png) · [Windows 浅色搜索聚焦](apponfly-evidence-2026-11-27/primary-group-keys-search.png) · [候选样式](../../windows/src/Pasto.Windows/PanelWindow.xaml)

## 卡片连续圆角与悬停选区

Windows 此前会给鼠标停留的未选中卡片加一圈浅蓝边，与已选中卡片的蓝边同时出现。macOS 原生卡片只为选中项绘制轮廓。候选版移除了浅蓝悬停边，保留搜索和改名时的灰边，以及删除确认中的蓝边。[macOS 原生卡片](../../replica/Sources/Pasto/UI/PanelViews.swift) · [Windows 选框模板](../../windows/src/Pasto.Windows/PanelWindow.xaml)

在 macOS 26 上读取 SwiftUI 连续圆角的路径。半径 16 点的切线起点离角顶约 24.459 点，半径 20 点时约 30.573 点，两个半径用同一组归一化的三段三次曲线。Windows 用这个路径裁剪卡片，并在内容下方绘制选框。可见卡片共用冻结后的同尺寸路径和静态阴影。[Windows 圆角与缓存](../../windows/src/Pasto.Windows/RoundedSurface.cs) · [Windows 桌面用例](../../windows/tests/Pasto.Windows.Tests/Program.cs)

| 状态 | macOS 原生参考 | Windows 待采集 |
| --- | --- | --- |
| 第一张选中，指针移到第二张 | [悬停、仅第一张有轮廓](panel-reference-evidence-2026-11-26/macos/cards-selection-hover-view.png) | `cards-selection-hover.png` |
| 搜索「合成记录 0124」，输入框有焦点且结果选中 | [搜索聚焦](panel-reference-evidence-2026-11-26/macos/cards-selection-search-focus-view.png) | `search-selection-retained.png` |

macOS 参考在独立 AppKit 窗口中采集，悬停用该窗口的鼠标事件触发。Windows 烟测使用实际光标移动，核对悬停的未选中项、蓝色选框、卡片圆角和静态资源复用。Windows 实际轮廓、交互截图和响应时延待桌面复验。

## 2026-11-26 主面板深浅色

macOS 以临时剪贴板和 Dark Aqua 采集主面板原生视图，再在同一个空查询结果切回 Aqua。深色文字卡片正文底为 `#141414`，图片透明格为 `#292929` 和 `#1E1E1E`，链接预览上沿和靠近底部的采样色为 `#313131` 和 `#1C1C1E`，地址行底色为 `#323232`。离屏渲染里的玻璃底为白色，玻璃与桌面底图的混合仍需窗口呈现时取证。[macOS 取证程序](panel-reference-evidence-2026-11-26/CaptureMacReferences.swift)

| 状态 | macOS 原生参考 | Windows 待采集 |
| --- | --- | --- |
| 深色历史，图、链、文件、文字 | [历史](panel-reference-evidence-2026-11-26/macos/panel-dark-history.png) | `panel-dark-history.png` |
| 深色分组 | [分组](panel-reference-evidence-2026-11-26/macos/panel-dark-group.png) | `panel-dark-group.png`、`panel-dark-group-menu.png` |
| 深色搜索结果 | [搜索](panel-reference-evidence-2026-11-26/macos/panel-dark-search.png) | `panel-dark-search.png` |
| 同一查询的深浅色空态 | [深色](panel-reference-evidence-2026-11-26/macos/panel-dark-empty.png) · [浅色](panel-reference-evidence-2026-11-26/macos/panel-light-empty.png) | `panel-dark-empty.png`、`panel-light-empty.png` |
| 关闭 Windows 透明效果 |  | `panel-dark-solid.png` |

Windows 候选使用采样色更新卡片和链接，工具栏、搜索框、分组菜单和主面板删除确认使用对应的深色资源。深色面板底采用 `#2C2C2C`，在透明效果开启时使用 235 / 255 的不透明度。该底色为 Windows 实现选值，桌面合成验收待补。标准与独立卡片预览、编辑窗口和 Stack 有各自的表面，此轮对照聚焦主面板。[Windows 配色](../../windows/src/Pasto.Windows/PanelDarkColors.xaml) · [背景与系统外观](../../windows/src/Pasto.Windows/PanelWindow.Backdrop.cs)

新增用例在已经显示卡片、搜索文字或已打开菜单时切换主题，检查原选区、卡片容器、输入焦点及菜单保持。还核对透明效果开关只影响底色不透明度，并记录换色后 WPF 准备首帧的时间。Windows 运行截图、桌面玻璃对照及耗时仍待采集。[Windows 烟测](../../windows/tests/Pasto.Windows.Tests/Program.cs)
