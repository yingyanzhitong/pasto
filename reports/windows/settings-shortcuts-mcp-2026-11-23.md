# Pasto Windows 隐私、快捷键和 MCP 对照

2026-11-23 · macOS 1.0.8 · Windows 0.1.0 x64

| 检查项 | macOS | Windows |
| --- | --- | --- |
| 通用 | [Mac 通用](settings-evidence-2026-11-23/macos/general.png) | [Windows 通用](settings-shortcuts-mcp-evidence-2026-11-23/settings-general.png)，已移除 iCloud 同步行 |
| 隐私 | [![Mac 隐私](settings-evidence-2026-11-23/macos/privacy.png)](settings-evidence-2026-11-23/macos/privacy.png) | [![Windows 隐私](settings-shortcuts-mcp-evidence-2026-11-23/settings-privacy.png)](settings-shortcuts-mcp-evidence-2026-11-23/settings-privacy.png) |
| 键盘快捷键 | [![Mac 快捷键](settings-evidence-2026-11-23/macos/shortcuts.png)](settings-evidence-2026-11-23/macos/shortcuts.png) | [![Windows 快捷键](settings-shortcuts-mcp-evidence-2026-11-23/settings-shortcuts.png)](settings-shortcuts-mcp-evidence-2026-11-23/settings-shortcuts.png) |
| MCP 与 AI 工具 | [Mac MCP](settings-evidence-2026-11-23/macos/mcp.png) | [Windows MCP](settings-shortcuts-mcp-evidence-2026-11-23/settings-mcp.png) · [配置弹层](settings-shortcuts-mcp-evidence-2026-11-23/settings-mcp-config.png) |

隐私页按参考图恢复两组开关和独立的忽略应用列表。链接预览使用本地保存的 URL 与域名。机密和瞬时过滤依赖来源应用提供标记。屏幕共享可见性使用 Windows 的窗口捕获排除，受共享软件/系统配置影响。[Windows 捕获排除 API](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-setwindowdisplayaffinity)

快捷键支持录入、清空、重复检查、修饰键选择和恢复默认。Windows 默认以 **Shift+Alt+V** 打开历史、**Shift+Alt+C** 打开 Stack、**Ctrl+方向键**切换分组、**Ctrl+1…9** 快速粘贴。按住 **Shift** 使用纯文本模式。

2026-11-26 的候选在设置页单独标明尚未注册的全局快捷键。其他命令可以照常修改，重新打开设置会尝试注册已释放的组合。[当前快捷键截图和复测用例](panel-interaction-retest-2026-11-26.md#全局快捷键生效状态)

同日继续调整长组合录入框，四行共享宽度且清除按钮独立保留空间。[长组合截图和布局复测](panel-interaction-retest-2026-11-26.md#快捷键录入框布局)

标点和主键区数字用当前键盘布局显示。[标点录入原图及桌面验证](panel-interaction-retest-2026-11-26.md#快捷键标点显示)

| Windows 交互状态 | 截图 |
| --- | --- |
| 等待用户录入组合键 | [录入中](settings-shortcuts-mcp-evidence-2026-11-23/settings-shortcuts-recording.png) |
| 新组合与已有命令重复 | [冲突提示](settings-shortcuts-mcp-evidence-2026-11-23/settings-shortcuts-conflict.png) |
| 用户点击 × | [已清空](settings-shortcuts-mcp-evidence-2026-11-23/settings-shortcuts-cleared.png) |
| 用户请求恢复默认 | [确认框](settings-shortcuts-mcp-evidence-2026-11-23/settings-shortcuts-reset.png) |
| 按组合键切换分组 | [已选分组和卡片](settings-shortcuts-mcp-evidence-2026-11-23/settings-group-shortcut.png) |
| 打开 Stack 后看到待粘贴项目 | [Stack 队列](settings-shortcuts-mcp-evidence-2026-11-23/settings-stack-queue.png) |

MCP 随 x64 安装包提供。点击「连接 AI 工具…」复制配置后，由用户选择的客户端通过标准输入输出启动本机服务。Windows 提供搜索、读取、创建文本和链接、列出与创建分组、改名和移动项目共七个工具。项目和分组使用十进制字符串 ID，Windows 每个项目保留一个分组归属。[MCP 标准输入输出传输](https://modelcontextprotocol.io/specification/2025-06-18/basic/transports)

## 验证结果

最终 x64 安装包在 Windows Server 2025 Standard 10.0.26100 上通过安装、启动、运行保护、MCP 握手和数据读写、卸载及 **76 项 Windows 烟测**。用实际键盘事件验证了默认快捷键、改设 Ctrl+Shift+F9 后唤起、唤起 Stack、分组切换和快速粘贴。协议测试用两个 MCP 进程共享隔离数据，验证工具发现、参数校验和并发去重。Core 回归 **160 项通过**，解包后的 **484 个文件**逐项与 x64 发布目录匹配。[安装日志](settings-shortcuts-mcp-evidence-2026-11-23/validation.txt) · [烟测日志](settings-shortcuts-mcp-evidence-2026-11-23/smoke.txt)

安装包 SHA256 为 `832c58b042a63040ca3f43f6f1e466e354ef5dd7eb8e148f7d80a7689a885552`。Windows 10／11 客户端、第三方录屏工具和具名 AI 客户端仍待实测。

## 2026-11-27 隐私分组圆角、迷你开关与滚动

![macOS 原生隐私页和旧版 Windows 隐私页的空列表状态](panel-reference-evidence-2026-11-26/settings-privacy-corners-comparison.png)

macOS 原生隐私页的两个开关组和忽略列表使用 12 点连续圆角，列表同时裁切选中行和底部工具。新采集的空态使用非活动窗口，启用的开关显示为灰色。2× 原图中，轨道中央横向和纵向跨度为 52 × 30 像素，对应 26 × 15 点。将九项内容滚到底使末项选中可见，列表内容区实测 180 点，末两行间距为 32 点。[macOS 空态](panel-reference-evidence-2026-11-26/macos/settings-privacy-corners-empty.png) · [macOS 滚动选中](panel-reference-evidence-2026-11-26/macos/settings-privacy-corners-scrolled.png) · [旧版 Windows 原图](settings-shortcuts-mcp-evidence-2026-11-23/settings-privacy.png)

Windows 候选四项开关共用 26 × 15 点轨道及圆形滑块。两个分组及忽略列表复用连续圆角裁切控件。应用行改为 32 点并加底部分隔线，列表内容区随项目数量在 40 至 180 点之间调整。桌面用例加入九项名单，用 End 将列表滚至末项并选中，核对裁切形状、滚动位置、选中项与移除按钮，再采集截图。Windows 测试机仍在系统许可页，新版实拍和交互耗时待测。[Windows 模板](../../windows/src/Pasto.Windows/SettingsWindow.xaml) · [Windows 桌面用例](../../windows/tests/Pasto.Windows.Tests/SettingsPrivacySaveEvidence.cs) · [原生尺寸及 XAML 日志](panel-reference-evidence-2026-11-26/settings-privacy-corners.log)

## 2026-11-26 忽略应用与采集时机

Windows 候选在添加或移除忽略应用后，立即将最新名单用于当前会话，再后台保存。来源图标读取结束后，服务会在提交剪贴板记录前再次按程序路径匹配名单。[设置应用与保存](../../windows/src/Pasto.Windows/AppController.cs) · [采集规则](../../windows/src/Pasto.Windows/ClipboardService.cs)

![macOS 忽略应用的空列表、添加和选中状态，与 Windows 已测旧包的空列表对照](panel-reference-evidence-2026-11-26/settings-exclusions-save-comparison.png)

桌面用例占用设置文件，从文件选择完成后的入口添加测试程序路径，再选中该行并按 Delete 移除。每次修改都检查首帧与该程序实际复制的内容，解除占用后验证保存。Windows 11 测试机仍在安装许可页，当前候选的截图、采集行为和耗时待实测。[macOS 空列表](panel-reference-evidence-2026-11-26/macos/settings-privacy-empty-view.png) · [添加后](panel-reference-evidence-2026-11-26/macos/settings-privacy-apps-view.png) · [选中后](panel-reference-evidence-2026-11-26/macos/settings-privacy-apps-selected-view.png) · [Windows 旧包原图](settings-shortcuts-mcp-evidence-2026-11-23/settings-privacy.png) · [Windows 桌面用例](../../windows/tests/Pasto.Windows.Tests/SettingsPrivacySaveEvidence.cs)

## 2026-11-26 隐私开关与采集时机

Windows 候选先在当前会话应用屏幕共享、链接预览、机密内容和瞬时内容开关，再将设置交给后台按提交顺序写入。屏幕共享仍先验证系统是否接受窗口捕获设置。保存失败时在隐私页提示，当前会话保留已应用的选项。主机使用生产判断逻辑对照十种设置变化，保留期限、快捷键及忽略应用列表沿用原有保存流程。[Windows 应用和保存逻辑](../../windows/src/Pasto.Windows/AppController.cs) · [剪贴板采集规则](../../windows/src/Pasto.Windows/ClipboardService.cs)

![忽略瞬时内容开关的 macOS 原生实拍及 Windows 候选测试状态](panel-reference-evidence-2026-11-26/settings-privacy-save-comparison.png)

macOS 开和关的截图取自同一非活动原生隐私窗口，开关使用灰色外观。Windows 桌面用例占用设置文件，点击开关后写入合成瞬时内容，通过历史库核对新规则已经生效，再解除占用并验证实际保存。Windows 测试机仍停在系统安装许可页，新候选的实拍、规则行为和首帧耗时待验证。[macOS 开启原图](panel-reference-evidence-2026-11-26/macos/settings-privacy-empty-view.png) · [macOS 关闭原图](panel-reference-evidence-2026-11-26/macos/settings-privacy-toggle-view.png) · [Windows 桌面用例](../../windows/tests/Pasto.Windows.Tests/SettingsPrivacySaveEvidence.cs)

## 2026-11-26 MCP 配置弹层

macOS 使用 420 点宽的 SwiftUI 表单，内边距为 24 点，代码区高 180 点、圆角 8 点，底部左侧复制、右侧完成。按实际源码中的表单布局，以合成 JSON 在隔离 AppKit 窗口分别采集深浅两种外观，两张原图均为 420 × 342。Windows 对照图中的旧版配置弹层来自 11 月 23 日已运行的 Windows Server 2025 包。[macOS 表单源码](../../replica/Sources/Pasto/UI/AuxiliaryViews.swift) · [Windows 旧包原图](settings-shortcuts-mcp-evidence-2026-11-23/settings-mcp-config.png)

![Mac 原生深浅表单与旧版 Windows 配置弹层对照](panel-reference-evidence-2026-11-26/settings-mcp-sheet-comparison.png)

当前 Windows 候选按上述尺寸调整状态卡和弹层，打开时复用已构建配置。只读内容支持选中复制。复制成功保留表单布局，按 Enter 或 Esc 关闭后返回连接按钮。紧凑窗口可以滚动访问表单底部。桌面用例已准备验证实际剪贴板 JSON、含空格的路径、深浅色和最小窗口。Windows 11 测试机仍停在安装许可页，等待采集当前候选的实拍和首帧耗时。[浅色原图](panel-reference-evidence-2026-11-26/macos/settings-mcp-native-sheet-light.png) · [深色原图](panel-reference-evidence-2026-11-26/macos/settings-mcp-native-sheet-dark.png) · [Windows 模板](../../windows/src/Pasto.Windows/SettingsWindow.xaml) · [Windows 桌面用例](../../windows/tests/Pasto.Windows.Tests/SettingsMcpEvidence.cs)

## 2026-11-27 MCP 弹窗配色与键盘焦点

![macOS 深浅色配置表单、Windows 旧版实拍和当前候选的配置颜色](apponfly-retest-evidence-2026-11-27/settings-mcp-sheet-color-comparison.png)

AppOnFly 测试已验证 MCP 服务握手、保存、搜索和读取。配置入口页已取图，弹窗用例在同时等待可见性、焦点和尺寸时超时，日志尚无法区分哪一项未达成。[入口页原图](apponfly-retest-evidence-2026-11-27/supplement/settings-mcp-page-aligned.png) · [弹窗超时记录](apponfly-retest-evidence-2026-11-27/supplement/settings-mcp-error.txt) · [服务验收](apponfly-retest-evidence-2026-11-27/supplement/installer.txt)

以 macOS 原图的 sRGB 像素设置浅色表单和代码区为 `#ECECEC`、`#FFFFFF`，深色为 `#323232`、`#1E1E1E`。复制和完成按钮采用对应的白色和深灰底。表单宽度上限为 420 点，保留 24 点内边距及 180 点高的圆角代码区。窄窗由视口决定实际宽度，内容仍可滚动。[浅色原图](panel-reference-evidence-2026-11-26/macos/settings-mcp-native-sheet-light.png) · [深色原图](panel-reference-evidence-2026-11-26/macos/settings-mcp-native-sheet-dark.png) · [候选模板](../../windows/src/Pasto.Windows/SettingsWindow.xaml)

打开时先把键盘焦点交给「完成」，再禁用底层设置。布局尚未就绪时，只在当前弹窗仍没有键盘焦点的情况下重试。Tab 在代码区、复制、完成之间循环。Enter 或 Esc 关闭并返回连接按钮，按住 Enter 时过滤重复按键，关闭会取消待处理的焦点重试。macOS 宿主通过受控焦点环境执行生产方法，验证同步与延后聚焦、用户主动切换焦点、关闭和按键重复。[焦点实现](../../windows/src/Pasto.Windows/SettingsWindow.xaml.cs) · [WPF 焦点说明](https://learn.microsoft.com/en-us/dotnet/desktop/wpf/advanced/focus-overview)

Windows 界面用例已交叉编译。它分别记录首个可见帧和焦点、尺寸全部就绪的帧，在超时时记录实际尺寸与 DPI，并保存当时的画面。浅色和深色截图裁到弹窗表面，方便与 macOS 原图等宽比较。修复版的窗口实拍、首帧耗时和键盘行为待 Windows 桌面复测。[桌面用例](../../windows/tests/Pasto.Windows.Tests/SettingsMcpEvidence.cs)

## 2026-11-27 快捷键录入框的连续圆角

![本轮 macOS 原生录入框和旧版 Windows 已设置、录入中对照](panel-reference-evidence-2026-11-26/settings-recorder-surface-comparison.png)

macOS 的原生录入框为 120 × 24 点，使用 6 点连续圆角。对已设置、录入中和 F9 提交后的三个 2× 原图，中央未包含描边的底色均实测为 238 × 46 像素。上图下排的旧版 Windows 录入中仍显示矩形虚线焦点框和清除按钮。[macOS 已设置](panel-reference-evidence-2026-11-26/macos/settings-recorder-surface-cancelled.png) · [macOS 录入中](panel-reference-evidence-2026-11-26/macos/settings-recorder-surface-prompt.png) · [macOS F9](panel-reference-evidence-2026-11-26/macos/settings-recorder-surface-assigned.png) · [Windows 旧版已设置](settings-shortcuts-mcp-evidence-2026-11-23/settings-shortcuts.png) · [Windows 旧版录入中](settings-shortcuts-mcp-evidence-2026-11-23/settings-shortcuts-recording.png)

Windows 候选四行共用 24 点高的单层底色和 1 点连续圆角描边。键盘焦点使用同轮廓的主题色描边。录入中隐藏清除按钮，已设置时右侧保留 24 点宽度。长组合可扩宽四个录入框，窄窗仍可缩放单行标签。macOS 试验复核 Esc 恢复原键、F9 按下直接提交一次。Windows 桌面用例检查已设置、录入、取消、深色与最小窗宽的外框和对齐。Windows 测试机仍在系统许可页，新版截图和首帧耗时待测。[Windows 模板](../../windows/src/Pasto.Windows/SettingsWindow.xaml) · [桌面用例](../../windows/tests/Pasto.Windows.Tests/SettingsShortcutAvailability.cs) · [复测日志](panel-reference-evidence-2026-11-26/settings-recorder-surface.log)

## 2026-11-27 删除历史的查询与焦点

![左侧为 macOS 原生设置和确认框，右侧为 Windows 候选交互示意](panel-reference-evidence-2026-11-26/settings-history-focus-comparison.png)

macOS 先查历史，再显示默认选择「取消」的确认框。Windows 之前在查询返回后将焦点移回「删除历史…」，用户已经切换控件或切页时也可能出现确认框。当前候选在移开焦点、切页、停用或关闭窗口时取消查询，丢弃迟到的成功和错误结果。重新点击会发起独立查询。[macOS 确认入口](../../replica/Sources/Pasto/UI/ReplicaUIController.swift#L1417) · [Windows 设置逻辑](../../windows/src/Pasto.Windows/SettingsWindow.xaml.cs) · [查询取消](../../windows/src/Pasto.Core/ClipboardRepository.cs)

macOS 端采集了原生通用设置及确认框。主机的八项受控检查通过。在存储互斥锁保持占用的一次样本中，取消请求后查询于 35.57 毫秒返回。Windows 测试机仍在系统安装许可页，切换焦点、切页、重新点击的实拍及输入至首帧耗时待测。[macOS 通用设置原图](panel-reference-evidence-2026-11-26/macos/settings-history-focus-mac-general.png) · [macOS 确认框原图](panel-reference-evidence-2026-11-26/macos/settings-clear-history-sheet.png) · [受控测试日志](panel-reference-evidence-2026-11-26/settings-history-focus-evidence.log) · [Windows 桌面用例](../../windows/tests/Pasto.Windows.Tests/ClosedPanelCapture.cs)

## 2026-11-27 MCP 配置复制与弹层重开

![左侧为 macOS 复制后原生视图，右侧为 Windows 等待复制时重新打开弹层的候选示意](panel-reference-evidence-2026-11-26/settings-mcp-copy-feedback-comparison.png)

macOS 在隔离的 SwiftUI 表单中复制到具名剪贴板，核对完整 JSON，再采集仍打开的表单。Windows 候选记录点击时的剪贴板序号，系统剪贴板忙碌时在后台重试。用户随后从其他应用复制内容时，旧请求退出。当前弹层显示当前失败反馈，重新打开弹层后忽略上一次的迟到错误。[macOS 复制后原图](panel-reference-evidence-2026-11-26/macos/settings-mcp-copy-mac-after.png) · [Windows 弹层](../../windows/src/Pasto.Windows/SettingsWindow.xaml.cs) · [Windows 剪贴板提交](../../windows/src/Pasto.Windows/ClipboardService.cs)

macOS 主机使用生产分支和受控系统调用通过五项检查，涵盖占用时更换剪贴板、持久化、重开隔离、重复复制及错误后重试。本机 .NET MCP 服务用隔离数据目录通过标准输入输出握手、工具发现及共享存储烟测。Windows 桌面用例准备持有系统剪贴板、重开弹层、核对新复制及当前失败重试。Windows 测试机仍停在系统安装许可页，实际占用和弹层响应耗时待实测。[受控检查和 MCP 烟测日志](panel-reference-evidence-2026-11-26/settings-mcp-copy-feedback.log) · [桌面用例](../../windows/tests/Pasto.Windows.Tests/SettingsMcpEvidence.cs)

## 2026-11-26 隐私与录入控件复测

隐私页的两组开关按 42 点行高排列，标题和说明与实际开关分开。该次候选的忽略应用列表每行高 40 点，最多显示 180 点。2026-11-27 按原生实测将行高调至 32 点。列表空时显示「没有项目」并禁用减号。添加后显示应用文件名与可读取的图标，用 Ctrl 或 Shift 选中多项，点击减号或按 Delete 一次移除。可见行在后台读取本地图标，窗口初次生成时无需等待图标。[macOS 设置源码](../../replica/Sources/Pasto/UI/AuxiliaryViews.swift) · [Windows 隐私页](../../windows/src/Pasto.Windows/SettingsWindow.xaml)

快捷键录入框的文本居中，右侧「×」只在已分配时出现。正在录入时，按住修饰键会显示对应键名。再次点击录入框或按 Esc 恢复原值，Backspace 或 Delete 清空，单独按无效字母后可继续录入。组合冲突时保留原设置。Windows 继续使用 Ctrl、Shift 和 Alt 的键名及 Windows 默认组合。[macOS 录入模型](../../replica/Sources/PastoCore/OriginalShortcutRecorder.swift) · [Windows 录入事件](../../windows/src/Pasto.Windows/SettingsWindow.xaml.cs)

Windows 烟测加入开关切换、不重复添加、可见图标、多选移除及空态的检查。录入用例覆盖重复点击取消、Esc、Backspace、设置冲突和清空后的按钮状态。应用添加测试使用固定的合成文件路径进入与文件选择器相同的保存路径。Windows 原生文件对话框和新版截图待桌面验证。[Windows 烟测](../../windows/tests/Pasto.Windows.Tests/Program.cs)

| 状态 | macOS 原生视图 | Windows 候选版待采集 |
| --- | --- | --- |
| 忽略列表为空 | [没有项目](panel-reference-evidence-2026-11-26/macos/settings-privacy-empty-view.png) | `settings-privacy-apps-empty.png` |
| 关闭忽略瞬时内容 | [第四个开关关闭](panel-reference-evidence-2026-11-26/macos/settings-privacy-toggle-view.png) | `settings-privacy-toggle.png` |
| 列表有两个应用 | [Finder 和文本编辑](panel-reference-evidence-2026-11-26/macos/settings-privacy-apps-view.png) | `settings-privacy-apps.png` |
| 两个应用同时选中 | [双选](panel-reference-evidence-2026-11-26/macos/settings-privacy-apps-selected-view.png) | `settings-privacy-apps-selected.png` |
| 清空历史唤起快捷键 | [显示「无」，清除按钮隐藏](panel-reference-evidence-2026-11-26/macos/settings-shortcuts-cleared-view.png) | `settings-shortcuts-cleared.png` |

macOS 参考图由独立的原生设置窗口在后台采集，系统把未激活窗口的开关和选区显示为灰色。Mac 用 Finder 和文本编辑，Windows 用合成的可执行文件。既有激活状态参考见本文顶部。候选安装包通过构建和解包校验，Windows 11 虚拟机仍待系统许可确认。[安装包与试验记录](../../windows/VALIDATION.md#2026-11-26-隐私列表与快捷键录入候选包)

## 2026-11-26 功能键与面板冲突

macOS 的原生录入模型允许单独的功能键。Windows 候选版也可录入 F9 等功能键，保存值和录入框显示一致。Windows 的默认唤起仍为 Shift+Alt+V，默认切换分组仍为 Ctrl+左右方向键。普通字母照常搭配修饰键。[macOS 原生校验](../../replica/Sources/PastoCore/OriginalShortcutFunctions.swift#L30) · [Windows 录入规则](../../windows/src/Pasto.Windows/Shortcuts.cs)

原生 macOS 校验会查询系统与应用菜单已使用的键。Windows 录入及调整修饰键时校验直接回贴、全选、首尾跳转、相邻移动、重命名、定位、打开链接或文件和快速粘贴等面板操作。遇到冲突时保留原绑定。已有配置读取时仅停用与面板操作冲突的组合，其余有效快捷键继续生效。[macOS 菜单冲突校验](../../replica/Sources/PastoCore/OriginalShortcutValidation.swift) · [Windows 配置读取](../../windows/src/Pasto.Windows/WindowsPreferences.cs)

macOS 后台 AppKit 参考已显示启动 Pasto 的 F9。Windows 烟测加入 Win32 输入驱动的录入和热键注册、Ctrl+V 冲突提示、旧配置兼容及按 Enter 取消重置。规则和文件往返的 15 项检查使用键枚举替身在 macOS 运行。Windows 全局唤起、实际输入和截图待桌面执行。[macOS F9 参考图](panel-reference-evidence-2026-11-26/macos/settings-shortcuts-function-key-view.png) · [Windows 烟测](../../windows/tests/Pasto.Windows.Tests/Program.cs)

| 状态 | Windows 计划输出 |
| --- | --- |
| 录入并保存 F9 | `settings-shortcuts-function-key.png` |
| Ctrl+V 与直接回贴冲突 | `settings-shortcuts-panel-conflict.png` |
| 重置确认 | `settings-shortcuts-reset.png` |

## 快捷键立即生效与后台保存

Windows 候选在录入、清空或确认重置时先完成全局键注册，再更新录入框、托盘及面板绑定。已有系统占用会拒绝新组合，原组合继续生效。文件写入与保留期限、隐私等设置共用有序后台队列。磁盘写入失败时提示当前页并保留本次会话的已注册键。[Windows 应用逻辑](../../windows/src/Pasto.Windows/AppController.cs) · [全局注册](../../windows/src/Pasto.Windows/Shortcuts.cs)

![macOS 原生快捷键页与 Windows 旧包快捷键页上下对照](panel-reference-evidence-2026-11-26/settings-shortcut-save-comparison.png)

上图和下图均为既有快捷键页截图。主机替代环境验证了写盘暂停时设置继续生效、后续写入顺序、冲突保留及文件写入错误提示。Windows 桌面用例录入 F9，暂停后台写盘，直接按 F9 唤起面板，接着验证占用文件失败及 F10 恢复保存。Windows 会话仍停在安装许可页，候选版四个状态截图与首帧耗时待实测。[macOS 原图](settings-evidence-2026-11-23/macos/shortcuts.png) · [Windows 旧包原图](settings-shortcuts-mcp-evidence-2026-11-23/settings-shortcuts.png) · [Windows 桌面用例](../../windows/tests/Pasto.Windows.Tests/SettingsShortcutAvailability.cs)

## 2026-11-26 复制浮层与通用设置

macOS 在复制完成后显示 200 × 200 点的浮层，圆角 20 点，水平居中于屏幕下方，停留 1 秒后淡出。「到剪贴板」模式提供「启用直接粘贴」入口。四张原图由生产浮层在隔离进程渲染。当前 macOS 构建把资源中的箭头标记显示为文字，Windows 候选使用右箭头。[macOS 浮层源码](../../replica/Sources/Pasto/UI/ReplicaCopiedOSD.swift) · [普通复制浅色](panel-reference-evidence-2026-11-26/macos/copy-feedback-copied-light.png) · [普通复制深色](panel-reference-evidence-2026-11-26/macos/copy-feedback-copied-dark.png) · [启用入口浅色](panel-reference-evidence-2026-11-26/macos/copy-feedback-enable-light.png) · [启用入口深色](panel-reference-evidence-2026-11-26/macos/copy-feedback-enable-dark.png)

![macOS 复制浮层的深浅色实拍与双端到剪贴板设置实拍](panel-reference-evidence-2026-11-26/copy-feedback-settings-comparison.png)

Windows 候选复用暂停和恢复的浮层窗口。普通复制的提示允许点击穿透，「到剪贴板」模式可单击浮层启用直接粘贴，下一次粘贴按新选项执行。播放音效、粘贴目标和纯文本模式先应用到本次会话，再按顺序写入设置文件。新资料库默认开启音效，成功采集或恢复剪贴板会播放 Windows 系统提示音。Windows 实机仍在安装许可页，浮层截图、声音、前台焦点和首帧耗时待验证。[Windows 旧包设置原图](settings-evidence-2026-11-23/windows/settings-clipboard-destination.png) · [Windows 浮层实现](../../windows/src/Pasto.Windows/PanelFeedbackOverlay.cs) · [Windows 桌面用例](../../windows/tests/Pasto.Windows.Tests/CopyFeedbackEvidence.cs)

## 2026-11-26 通用页的粘贴目标

macOS 在选中的粘贴目标右侧显示 96 × 64 点、圆角 8 点的插图。两张 2× 原生视图中，插图均为 192 × 128 像素，切到剪贴板后右列横坐标不变，插图下移 40 像素。Windows 沿用 96 × 64 点尺寸和右列的上下对齐关系。插图使用 Windows 场景分别表示回贴原文本框和写入剪贴板。窄窗口的标题和说明在自己的列中换行，Windows 实际位移待截图核对。[macOS 设置实现](../../replica/Sources/Pasto/UI/AuxiliaryViews.swift#L427) · [Windows 设置实现](../../windows/src/Pasto.Windows/SettingsWindow.xaml)

| 状态 | macOS 原生参考图 | Windows 待采集 |
| --- | --- | --- |
| 到当前活动应用 | [活动应用](panel-reference-evidence-2026-11-26/macos/settings-destination-active-view.png) | `settings-general.png` |
| 到剪贴板 | [剪贴板](panel-reference-evidence-2026-11-26/macos/settings-destination-clipboard-view.png) | `settings-clipboard-destination.png` |
| Windows 最小窗口宽度 |  | `settings-clipboard-destination-narrow.png` |
| 鼠标切回活动应用 | [活动应用](panel-reference-evidence-2026-11-26/macos/settings-destination-active-view.png) | `settings-active-destination-click.png` |

Windows 烟测从通用页读取默认目标，通过实际空格键选择剪贴板，再用鼠标切回活动应用，核对两个插图和保存结果。两次操作分别测量输入到 WPF 准备反馈帧的时间。Windows 10／11 的截图和响应时间待桌面实测。Windows 的「后台运行」行显示系统托盘状态。macOS 此处还有辅助程序注册与恢复选项。[Windows 烟测](../../windows/tests/Pasto.Windows.Tests/Program.cs)

## 2026-11-26 设置页深浅色

macOS 使用独立临时库及 Dark Aqua 采集了五张 1296 × 1288 像素的离屏原生图。采样得到侧栏 `#282828`、内容底 `#323232`、分组卡片 `#383838`、快捷键录入背景 `#696969`。离屏窗口的选中标签和开关显示非活动状态，Windows 测试需在活动窗口中核对高亮。[macOS 取证代码](panel-reference-evidence-2026-11-26/CaptureMacReferences.swift)

| 状态 | macOS 深色参考 | Windows 待采集 |
| --- | --- | --- |
| 通用，粘贴到当前应用 | [通用页](panel-reference-evidence-2026-11-26/macos/settings-dark-general.png) | `settings-dark-general.png` |
| 通用，粘贴到剪贴板 | [剪贴板插图](panel-reference-evidence-2026-11-26/macos/settings-dark-clipboard.png) | 系统深色下切换粘贴目标 |
| 隐私 | [隐私页](panel-reference-evidence-2026-11-26/macos/settings-dark-privacy.png) | `settings-dark-privacy.png` |
| 键盘快捷键 | [快捷键页](panel-reference-evidence-2026-11-26/macos/settings-dark-shortcuts.png) | `settings-dark-shortcuts.png`、`settings-dark-modifiers.png`、`settings-dark-confirmation.png` |
| MCP 与 AI 工具 | [MCP 页](panel-reference-evidence-2026-11-26/macos/settings-dark-mcp.png) | `settings-dark-mcp.png`、`settings-dark-mcp-config.png` |

Windows 设置跟随系统应用配色，切换时替换窗口的颜色资源，沿用同一界面和保存状态。四页、录入控件、下拉菜单、插图和应用内确认、MCP 配置弹层都使用对应配色。Windows 11 原生标题栏通过 DWM 启用系统深色。按调色板计算，深色主文字、说明文字、录入文字、白色高亮文字的对比度分别为 11.05、5.53、4.73 和 5.00。[Windows 实现](../../windows/src/Pasto.Windows/SettingsWindow.Appearance.cs) · [微软深浅色文档](https://learn.microsoft.com/windows/apps/desktop/modernize/ui/apply-windows-themes)

烟测在同一窗口切换应用配色，核对当前页、下拉菜单与焦点保持，再检查 MCP 配置在切回浅色时仍可读取，以及设置文件字节一致。用例记录换色至 WPF 准备首帧的时间。系统配色通知、Windows 11 标题栏、当前包截图和显示耗时仍待 Windows 桌面运行。[Windows 烟测](../../windows/tests/Pasto.Windows.Tests/Program.cs)
