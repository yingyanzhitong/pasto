# Pasto Windows 来源图标复测

## 2026-11-27 常规和紧凑卡头的分组标记

![同一卡片的 macOS 常规与紧凑卡头，以及修复前的 Windows 常规卡头](apponfly-evidence-2026-11-27/group-card-marker-comparison.png)

以「标签对照 · 第二张卡片」在 macOS 原生视图取图。2× 像素采样中，常规卡头的分组标记只在末尾约 8 像素处露出圆线，紧凑标记完整宽 24 像素，距卡片右缘 24 像素。AppOnFly 旧包的同一卡片为 1×，11 像素白点完整显示在常规卡头内。[macOS 常规原图](panel-reference-evidence-2026-11-26/macos/group-marker-regular.png) · [macOS 紧凑原图](panel-reference-evidence-2026-11-26/macos/group-marker-compact.png) · [Windows 旧版原图](apponfly-evidence-2026-11-27/primary-group-keys-next.png)

Windows 候选使用 12 点分组标记和 0.6 点深一档的同色描边。常规布局露出右缘 4 点，紧凑布局保持完整标记并在右侧留 12 点。卡头背景和标记共用当前分组色，描边随主题更新。分组期间跳过隐藏来源图标的解码，移出分组时恢复来源图标。已加入常规和紧凑布局、深浅色切换、图标隐藏和恢复的桌面断言。新版 Windows 截图、图标恢复耗时待实测。[Windows 卡头模板](../../windows/src/Pasto.Windows/PanelWindow.xaml) · [桌面用例](../../windows/tests/Pasto.Windows.Tests/SourceIconRebindEvidence.cs) · [macOS 取证](panel-reference-evidence-2026-11-26/CaptureMacCardOutline.swift)

2026-11-19 · Windows 0.1.0 x64 · Windows Server 2025 Standard，系统版本 10.0.26100，96 DPI

## 2026-11-27 仅提供小图标的来源窗口

![macOS 微信来源与旧版 Windows 的三种已识别来源](panel-reference-evidence-2026-11-26/source-window-small-icon-comparison.png)

上图选取了两端已识别来源后的历史实拍。macOS 三张来自微信，Windows 分别来自 Edge、资源管理器和记事本。来源应用不同，卡头按各自应用显示图标和颜色。远程剪贴板若只暴露转发进程，Pasto 会将原始来源记为未知。[macOS 原图](evidence-2026-11-19/macos-history.png) · [Windows 实拍原图](source-icons-evidence-2026-11-19/three-real-sources.png)

Windows 候选在窗口大图标为空时，从同一窗口尝试小图标。两次请求共用 35 毫秒预算，未取得窗口图标时再通过窗口类或可执行文件回退。八项受控检查通过，覆盖窗口无响应、超时预算、进程不匹配及各级回退。来源图标仍在剪贴板记录提交后读取。[受控检查与 macOS 像素日志](panel-reference-evidence-2026-11-26/source-window-small-icon.log) · [Windows 实现](../../windows/src/Pasto.Windows/ClipboardService.cs)

macOS 原生卡头按同一合成图标再次测量，2× 常规卡头可见 124 × 96 像素，紧凑卡头可见 40 × 40 像素。Windows 桌面用例使用真实的测试 HWND，仅提供小图标，并以持久化 PNG 字节核对读取结果。测试机仍在系统许可页，候选的补齐前后实拍与复制到首帧耗时待采集。[macOS 常规原图](panel-reference-evidence-2026-11-26/macos/source-icon-window-small-reference-regular.png) · [macOS 紧凑原图](panel-reference-evidence-2026-11-26/macos/source-icon-window-small-reference-compact.png) · [Windows 桌面用例](../../windows/tests/Pasto.Windows.Tests/CaptureSourceIconEvidence.cs)

## 2026-11-26 连续复制与来源图标

Windows 在同一个有效剪贴板序列内读取格式和来源名称，并先保存记录。来源图标在记录提交后后台读取，当前进程内同一来源的等待请求合并。图标读完后通过来源索引补齐卡头，历史顺序和复制时间保持。来源程序路径用于识别和忽略名单，长路径继续用扩展缓冲区读取。[Windows 剪贴板采集](../../windows/src/Pasto.Windows/ClipboardService.cs) · [来源图标队列](../../windows/src/Pasto.Windows/ClipboardSourceIcons.cs)

![两端既有来源图标实拍及 macOS 连续复制的历史前后状态](panel-reference-evidence-2026-11-26/capture-source-icon-comparison.png)

macOS 下排是同一批合成历史在新增条目前后的原生视图。Windows 上排是早期真实应用来源实拍。主机用当前队列和 SQLite 数据层验证图标读取受阻时继续保存、同一来源合并读取、时间与顺序、取消及退出。Windows 客户端仍停在安装许可页，新版截图与首帧耗时待实测。[macOS 来源图原图](evidence-2026-11-19/macos-history.png) · [Windows 来源图原图](source-icons-evidence-2026-11-19/three-real-sources.png) · [macOS 连续复制取证](panel-response-2026-11-26.md) · [Windows 桌面用例](../../windows/tests/Pasto.Windows.Tests/CaptureSourceIconEvidence.cs)

## 既有 Windows 来源验证

上一轮主面板截图混用了人工写入的链接和文本，以及重新标成资源管理器的测试文件。文件样例沿用了测试进程的图标。那张图不能用于确认真实来源应用的识别结果。卡头还有独立的布局问题，72 点容器超出了 48 点卡头，导致图标被裁切。

新版把真实来源图标放进卡头右侧的 30 点区域。缺少图标时留空，已识别的进程名可通过悬停查看。程序优先使用剪贴板所属窗口的进程，并读取同进程的窗口图标。窗口图标不可用时尝试从可执行文件读取。没有可用的剪贴板所属窗口时，前台窗口只作为辅助判断。跨设备剪贴板同步有时只暴露远程桌面桥接进程，无法确定另一台电脑上的应用。[微软剪贴板接口](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-getclipboardowner)

## 同一台 Windows 上的真实复制

从 Edge 地址栏复制链接，从资源管理器复制文件，从记事本复制文本。三张卡片保留各应用实际提供的图标。

[![Edge、资源管理器、记事本的实际来源图标](source-icons-evidence-2026-11-19/source-panel-detail.png)](source-icons-evidence-2026-11-19/three-real-sources.png)

| 操作 | 悬停标识 |
| --- | --- |
| Edge 地址栏复制链接 | [msedge](source-icons-evidence-2026-11-19/source-tooltip.png) |
| 资源管理器复制文件 | [explorer](source-icons-evidence-2026-11-19/explorer-tooltip.png) |
| 记事本复制文字 | [notepad](source-icons-evidence-2026-11-19/notepad-tooltip.png) |

[上一轮合成截图](panel-controls-evidence-2026-11-19/windows/history.png) · [新版烟测截图，包含留空的未知来源](source-icons-evidence-2026-11-19/history.png)

## 安装程序复测

- 安装、启动、运行保护、卸载及 36 项 Windows 烟测通过。新增检查覆盖图标边界和未知来源留空。[Windows 终端日志](source-icons-evidence-2026-11-19/terminal.txt)
- 自包含安装包含 480 个发布文件，解包后逐项哈希一致。安装程序大小 52,910,139 字节，SHA256 为 `751bf9ded874134c8686c9a41c3573adcc49c1d62c3081dcf6239e55132b6a00`。
- Windows 10 和 Windows 11 客户端待实测。

## 2026-11-26 卡头取色

macOS 对已知应用使用预设色，对其他应用统计不透明且颜色饱和的像素，再以其主色调整饱和度和亮度。Windows 候选版按该规则读取已缓存的来源图标，并将调整后的 Generic RGB 转为 sRGB。取色在界面线程外完成，同一张缓存位图共用冻结后的画刷。原有历史按已保存图标取色，分组卡头优先用分组色。[macOS 原生取色](../../replica/Sources/PastoCore/OriginalSourceApplicationImageColor.swift) · [预设色](../../replica/Sources/PastoCore/OriginalSourceApplicationColors.swift) · [Windows 取色](../../windows/src/Pasto.Windows/SourceIconColor.cs)

同一张 64 × 64 合成图标包含不透明蓝色、绿色、灰色和半透明红色。macOS 原生算法和 Windows 取色逻辑均得到 `#0EC781`。Chrome 仍为 `#4285F4`，没有来源图标的卡头使用 `#8E8E93`。AppKit 参考图已采集，Windows 对应输出 `source-icon-accents.png` 待桌面执行。两端保留各自来源图标的原有显示尺寸，参考图用于核对卡头色值。[macOS 原生卡头参考](panel-reference-evidence-2026-11-26/macos/source-icon-accents-view.png) · [Windows 桌面用例](../../windows/tests/Pasto.Windows.Tests/Program.cs)

将同一个取色样本和 5 个亮度或色相边界输入交给 AppKit 与 Windows 取色逻辑，6 项 sRGB 输出完全一致。Windows 逻辑另通过半透明与无饱和像素过滤、饱和阈值和计数相同的选择检查。两端软件图标本身可能不同，同图标的色值对照与 Windows 桌面渲染分开记录。[候选包校验记录](../../windows/VALIDATION.md#2026-11-26-来源图标取色候选包)
