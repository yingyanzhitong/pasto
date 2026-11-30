# Pasto Windows 与 macOS 样式对齐报告

2026-11-18 · Windows 0.1.0 x64 开发版 · 当日实现快照

[查看 2026-11-19 的实现与测试复核](parity-test-2026-11-19.md)。

Windows 已按 Pasto macOS 版的主面板结构实现底部圆角窗口、居中工具栏、横向方卡、彩色卡头和蓝色选中框。**工具栏高度、参考方卡边长、卡头高度和卡片步距已对齐到逻辑尺寸。** 窗口材质、来源图标、图片卡细节和搜索过渡仍有明确差异。当前结论来自 macOS 参考截图、两端源码和 Windows 构建记录，**Windows 实机视觉验收待完成**。

## macOS 视觉基准

![Pasto macOS 剪贴板面板，演示数据包含图片、文本、链接和收藏分组](../../website/assets/pasto-panel.png)

图为仓库官网所用的 macOS 面板截图，原图 3024 × 664 px。结合 macOS 源码中的 1512 × 332 pt 初始窗口，按 2× 折算该参考图的卡片。以第二、第三张普通卡为样本，图上两张卡的起点相差 512 px，单卡宽 464 px，卡头高 96 px，分别对应 256、232 和 48 逻辑单位。Windows 列使用 WPF 的 DIP 配置值。相同逻辑尺寸在不同显示缩放下对应不同像素数。 [截图原图](../../website/assets/pasto-panel.png) · [macOS 窗口初始配置](../../replica/Sources/Pasto/UI/ReplicaUIController.swift#L994-L1008)

## 逐项对照

| 项目 | macOS 参考 | Windows 现状 | 判断与依据 |
| --- | --- | --- | --- |
| 底部位置和外框 | 窗口贴屏幕底部。macOS 26 面板内缩 8 pt，连续圆角 26 pt，使用玻璃材质。 | 按目标显示器工作区定位，两侧及底部留约 8 DIP。外框圆角 24 DIP，浅色 `#FAFAFC` 配 1 DIP 描边。 | **结构对齐，材质与定位有差异。** 默认布局基准为 macOS 332 pt 与 Windows 352 DIP。两端工作区处理、背景和深色模式需要独立验收。 [macOS 面板](../../replica/Sources/Pasto/UI/PanelViews.swift#L43-L60) · [圆角](../../replica/Sources/Pasto/UI/PanelViews.swift#L110-L113) · [Windows 定位](../../windows/src/Pasto.Windows/PanelWindow.cs#L26-L67) · [Windows 外框](../../windows/src/Pasto.Windows/PanelWindow.xaml#L126-L132) |
| 默认工具栏 | 高 60 pt。中部是放大镜、剪贴板和分组，右侧是更多菜单，截图中有新建分组按钮。 | 高 60 DIP。中部是放大镜与灰底剪贴板标签，右侧是更多菜单。 | **共享入口布局对齐。** 分组、加号和菜单内容随两端功能范围不同。 [macOS 工具栏](../../replica/Sources/Pasto/UI/PanelViews.swift#L10-L17) · [入口](../../replica/Sources/Pasto/UI/PanelViews.swift#L117-L126) · [Windows 工具栏](../../windows/src/Pasto.Windows/PanelWindow.xaml#L126-L164) |
| 搜索状态 | 搜索按需展开。原生工具栏将输入区居中，宽度至少 400 pt，具体还受面板宽度影响，支持展开动画和筛选。 | 搜索按需展开，输入框最大 400 DIP。展开时隐藏放大镜和剪贴板标签，焦点进入输入框。 | **状态层次对齐，宽度规则和过渡不同。** Windows 采用即时切换，筛选入口尚无对应实现。 [macOS 搜索约束](../../replica/Sources/Pasto/UI/OriginalPanelToolbar.swift#L158-L172) · [Windows 搜索框](../../windows/src/Pasto.Windows/PanelWindow.xaml#L145-L161) · [展开与焦点](../../windows/src/Pasto.Windows/PanelWindow.cs#L130-L137) |
| 卡片几何 | 参考图为 232 × 232 pt 方卡，48 pt 卡头，卡身间距 24 pt。卡片随面板高度调整。 | 固定 232 × 232 DIP，48 DIP 卡头、16 DIP 卡身圆角。容器两侧各留 4 DIP 选中描边，右外距 16 DIP，名义步距为 `232 + 4 + 4 + 16 = 256 DIP`。 | **参考尺寸对齐。** macOS 方卡及卡头会随尺寸档位变化，Windows 当前固定。 [macOS 卡片尺寸](../../replica/Sources/Pasto/UI/PanelViews.swift#L10-L18) · [卡片步距](../../replica/Sources/Pasto/UI/ReplicaNativeCardCollection.swift#L478-L480) · [Windows 卡片和外距](../../windows/src/Pasto.Windows/PanelWindow.xaml#L66-L101) |
| 卡头、时间与来源 | 彩色卡头左侧显示内容类型和相对时间，右侧显示来源应用图标。 | 保留同样的信息位置，来源用应用名首字。常见进程有预设色，其余按名称分配颜色。 | **信息层次对齐。** 图标和配色来源有差异。例如参考图链接卡采样与 Windows Chrome 预设色均为 `#4285F4`，参考图微信卡为 `#00D278`，Windows 预设为 `#00B96B`。 [macOS 卡头](../../replica/Sources/Pasto/UI/PanelViews.swift#L546-L574) · [Windows 卡头](../../windows/src/Pasto.Windows/PanelWindow.xaml#L101-L110) · [来源和配色](../../windows/src/Pasto.Windows/CardAppearanceConverter.cs#L14-L44) |
| 选中、悬停和阴影 | 参考图的选中框顶部可采样到 `#007AFF`。macOS 取系统强调色，失焦时调整颜色，卡外扩 4 pt。 | 选中框固定 `#007AFF`、4 DIP，圆角 20 DIP。另有浅蓝悬停框，阴影参数独立。 | **参考选中态对齐。** 系统主题、失焦和悬停表现需要实机核对。 [macOS 选中轮廓](../../replica/Sources/Pasto/UI/PanelViews.swift#L300-L312) · [系统色](../../replica/Sources/Pasto/UI/PanelViews.swift#L389-L393) · [Windows 轮廓和阴影](../../windows/src/Pasto.Windows/PanelWindow.xaml#L66-L94) |
| 文本和链接卡 | 文本正文位于卡头下方，长内容底部有渐隐，字符数居中。参考链接卡使用灰色 URL。 | 正文使用统一的 14 DIP 摘要样式，限制在内容区内，26 DIP 页脚。短文本显示字符数，摘要达到 600 Unicode 码点时显示「长文本」。链接沿用通用摘要与来源页脚。 | **内容层次对齐，细节有差异。** 字体与换行、渐隐、链接色和页脚需分别对照。 [macOS 正文](../../replica/Sources/Pasto/UI/PanelViews.swift#L395-L422) · [渐隐页脚](../../replica/Sources/Pasto/UI/OriginalCompactTextFooter.swift#L73-L95) · [Windows 正文](../../windows/src/Pasto.Windows/PanelWindow.xaml#L112-L122) · [Windows 页脚](../../windows/src/Pasto.Windows/CardAppearanceConverter.cs#L14-L24) |
| 图片和文件卡 | 图片卡有棋盘格、缩略图与尺寸标记。文件卡显示文件图形及路径或多文件摘要。 | 图片有等比缩略图，页脚显示来源。无缩略图时显示通用文本摘要，文件沿用通用卡片。 | **存在可见差异。** 棋盘格、图片尺寸标记和文件图形是差异最明显的区域。 [macOS 图片和文件卡](../../replica/Sources/Pasto/UI/ReplicaCanonicalCardContent.swift#L12-L59) · [Windows 摘要模板](../../windows/src/Pasto.Windows/PanelWindow.xaml#L112-L122) · [缩略图](../../windows/src/Pasto.Windows/ThumbnailView.cs#L22-L33) |
| 横向浏览和空状态 | 横向浏览，空结果居中显示「无结果」，参考图中没有固定状态栏。 | 横向虚拟化与细滚动条。空状态区分首次使用与无匹配结果，底部另有快捷键提示和加载更多入口。 | **横向浏览方式对齐，空状态与页脚有差异。** [macOS 集合和空状态](../../replica/Sources/Pasto/UI/PanelViews.swift#L14-L29) · [Windows 列表和页脚](../../windows/src/Pasto.Windows/PanelWindow.xaml#L166-L179) · [空状态分支](../../windows/src/Pasto.Windows/PanelWindow.cs#L154-L164) |

## 实机验收记录与缺口

| 验收项 | 状态 | 所需证据 |
| --- | --- | --- |
| Windows 打包构建 | 已有记录 | 四工程编译和自包含安装包完整性已核对。安装包 SHA256 为 `45f775249542698a0565abfd30d935243450e1196544f14a011b93dad3d31df1`。 [构建验证记录](../../windows/VALIDATION.md) |
| 历史、搜索、无结果 | 待运行 | 现有 Windows 烟测会输出 `history.png`、`search.png` 和 `empty.png`，并检查横向虚拟化、搜索焦点和 Esc。历史截图当前以新写入的合成文本为主，还需补同屏文本、链接、图片和文件的对照样本。 [截图烟测](../../windows/tests/Pasto.Windows.Tests/Program.cs#L107-L136) |
| Windows 10 22H2 与 Windows 11 的真实外观 | 待运行 | 两端使用相同顺序的短文本、长文本、URL、透明图片和文件。Windows 在 100%、150%、200% 缩放下截图，覆盖默认、搜索、空结果和选中态。核对卡片间距、文字截断、描边裁切与滚动。 |
| 任务栏、多屏和主题 | 待运行 | 补充桌面级截图，核对面板与任务栏的距离及不同 DPI 显示器之间的定位。现有 WPF 烟测固定以 96 DPI 渲染面板内容，适合对照内部布局，桌面定位和多屏效果需要另行截图。 [截图渲染实现](../../windows/tests/Pasto.Windows.Tests/Program.cs#L148-L159) |

若按默认历史面板的辨识度安排后续工作，优先对照来源图标和图片卡，因为它们占据卡头及正文的大块面积。第二步核对两端的窗口材质、文字截断和搜索展开，以实机截图确定需调整的具体项。
