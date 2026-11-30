# Pasto Windows 样式、交互和性能复测

本页保留 macOS 原生参考和各轮 Windows 实测。最新一轮在 Chrome 的 AppOnFly Windows Server 2025 x64 上测试 Pasto 0.1.0。[当前候选安装程序](../../windows/dist/Pasto-Windows-0.1.0-x64-Setup.exe) · [验证记录](../../windows/VALIDATION.md)

## 2026-11-27 首次热键窗口预热

正式热键基线到移动准备帧为 216.16 ms。同一云桌面的前台句柄修正版为 119.04 ms，另外一台的最终安装版复验为 122.88 ms。预热未激活面板，独立进程回贴及清理通过。最后一批反向中间帧仍缺失。[各阶段计时、双端截图及回贴记录](apponfly-cold-open-2026-11-27.md)

## 2026-11-27 分组切换分段与控件复用

AppOnFly 同一 Windows 会话比较两个安装版。持历史写锁时首次切入分组从 136.12 ms 降到 64.60 ms，列表更新至准备帧从 85.62 ms 降到 6.88 ms。新版 4 项定向交互通过。冷滑入的基线分段显示打开调用为 312.25 ms。[双端截图、各阶段耗时与日志](apponfly-response-stages-2026-11-27.md)

## 2026-11-27 动画与连续开关补测

动画进度改用单调时钟，首次窗口显示和焦点准备完成后启动滑入。新安装包在 AppOnFly 取得滑入、滑出、反向和展开的全幅桌面截图，连续开关与滑入时搜索通过。首次分组切换与冷滑入耗时仍偏高。[逐帧对比、时延与日志](apponfly-motion-2026-11-27.md)

## 2026-11-27 最新候选复测

Windows x64 安装版通过 15 项桌面用例中的 13 项，包括加号边缘点击、两种分组提交方式、双击回贴和 MCP 设置。滑入与反向的全幅中间图仍缺失。远程会话中试验亚克力的原生圆角区域正确，桌面合成依旧呈均一灰色。历史写锁期间首次切入分组为 149.21 ms。[本轮对齐报告、双端截图和原始日志](apponfly-candidate-2026-11-27.md)

## 2026-11-27 AppOnFly 安装版复测

测试盘与安装后组件均已核对 SHA-256。Windows 原生 AMD64，系统构建号 26100。第一批 8 项桌面用例通过 5 项，手动补验了分组创建的两种提交方式。安装烟测另通过启动、运行中卸载保护、MCP 握手与数据读写、卸载及历史保留。临时私有 R2 桶已删除，测试盘原下载地址已失效。证据 ZIP 为 405,914 字节，返回本机时通过原 SHA-256 和 ZIP 完整性校验。[测试环境](apponfly-retest-evidence-2026-11-27/environment.json) · [安装及 MCP 记录](apponfly-retest-evidence-2026-11-27/installer.txt) · [已安装组件](apponfly-retest-evidence-2026-11-27/candidate-files.json) · [退出状态](apponfly-retest-evidence-2026-11-27/exit-codes.json)

### 分组创建

![分组创建的编辑和保存截图](apponfly-retest-evidence-2026-11-27/group-create-comparison.png)

点加号中心可立刻进入行内编辑。手动验证 Enter 和点击面板空白处均保存名称。边缘留白可复现无响应，自动用例也在等待编辑器获得焦点时超时，自动用例的改名流程本轮未到达。本地候选给圆角图形所在的按钮模板加了透明的完整点击区域，并将自动用例改为明确测试按钮角部。焦点环的实拍与 AppKit 离屏参考具有不同的合成条件。[边缘点击](apponfly-retest-evidence-2026-11-27/manual-group-off-center-click.jpg) · [自动用例日志](apponfly-retest-evidence-2026-11-27/primary-group-name-error.txt) · [Windows 按钮模板](../../windows/src/Pasto.Windows/PanelWindow.xaml)

### 键盘切换与首屏

![切换分组及搜索焦点状态](apponfly-retest-evidence-2026-11-27/group-navigation-comparison.png)

Ctrl+← / → 双向切换、首尾循环及搜索时保留当前分组均通过。普通切换从按键到选中标签和卡片帧为 **16.33–57.48 ms**。历史写锁期间切到未缓存的分组首屏为 **165.56 ms**，回到剪贴板为 **69.08 ms**。这些为单次云桌面采样，首次进入分组仍有明显优化空间。[普通切换](apponfly-retest-evidence-2026-11-27/primary-group-keys.txt) · [持锁切换](apponfly-retest-evidence-2026-11-27/group-page-switch.txt)

### 面板动画

![滑出及完全展开截图](apponfly-retest-evidence-2026-11-27/panel-motion-comparison.png)

滑出已抓到露出 29.3% 的中间画面。滑入时桌面采样从 0 跳到 99.4%，第一组有位移的 WPF 记录约在 122 ms，此时偏移仅剩 2 点。反向测试同样缺少中间帧。云桌面滑入和反向动画未通过验收。[渲染帧与像素采样](apponfly-retest-evidence-2026-11-27/primary-motion.txt) · [缺图状态](apponfly-retest-evidence-2026-11-27/primary-motion-missing-screenshots.txt)

#### 滑入首帧与反向修正

![macOS 滑入和滑出参考，与上一版 Windows 滑出实拍及滑入缺帧记录](apponfly-retest-evidence-2026-11-27/panel-motion-open-close-evidence.png)

新候选在 WPF 每次准备画面时更新面板位移。首帧按请求后的时间推进，最多使用约 16.67 ms 的动画进度。随后根据渲染时间戳推进，保持 150 ms 滑入、200 ms 滑出及两端原有缓动曲线。反向和紧接着的重复唤起从当前位移开始。首帧前关闭立即隐藏，完成和取消时解除渲染事件订阅。[Windows 位移实现](../../windows/src/Pasto.Windows/PanelWindow.cs) · [WPF 每帧回调](https://learn.microsoft.com/en-us/dotnet/desktop/wpf/graphics-multimedia/how-to-render-on-a-per-frame-interval-using-compositiontarget) · [macOS 原始采样](panel-reference-evidence-2026-11-26/macos/panel-motion-samples.json)

在 macOS 宿主注入受控帧时间，执行候选的位移与生命周期代码。以 122.3 ms 作为首个回调的输入，首帧计算为露出 **43.6%**。同时通过暖启动、重复帧时间戳、反向、收起、取消和释放回调校验。这个比例来自受控模型。上图中的 Windows 画面仍为本次修正前的云桌面实拍。

桌面取证把逐列探测和整帧复制移出 WPF 界面线程，仍按原有露出比例校验真实 PNG。本轮 Windows x64 界面用例交叉编译通过。下一次 Windows 会话用 `run.ps1 -Case primary-motion,panel-instant-toggle` 检查滑入、滑出、反向和展开的实际画面，同时记录首帧与帧间隔。[桌面用例](../../windows/tests/Pasto.Windows.Tests/PrimaryPanelEvidence.cs) · [即时启闭用例](../../windows/tests/Pasto.Windows.Tests/PanelToggleEvidence.cs)

### 双击回贴

![双击回贴后的原生编辑框](apponfly-retest-evidence-2026-11-27/native-paste-comparison.png)

历史写锁期间，双击卡片正文在原光标插入，双击卡头替换原选区。两条路径均只贴一次，焦点恢复到原控件，旁边的编辑框未被改动。从松开鼠标到原编辑框文字变化分别为 **128.37 ms** 和 **83.86 ms**。macOS 为已采集的回贴参考，两端使用各自的合成文本。[光标前](apponfly-retest-evidence-2026-11-27/native-paste-caret-before.png) · [光标后](apponfly-retest-evidence-2026-11-27/native-paste-caret-after.png) · [选区前](apponfly-retest-evidence-2026-11-27/native-paste-selection-before.png) · [选区后](apponfly-retest-evidence-2026-11-27/native-paste-selection-after.png) · [记录](apponfly-retest-evidence-2026-11-27/primary-native-paste.txt)

### 设置快捷键

![快捷键录制、取消和保存截图](apponfly-retest-evidence-2026-11-27/settings-recorder-comparison.png)

已验证进入录制、取消录制和新组合键生效。手动在 Chrome 向来宾发送 Shift+Alt+V，确认默认快捷键可以唤起面板。[Windows 设置用例](apponfly-retest-evidence-2026-11-27/settings-shortcut-recording.txt)

### 圆角背景与来源图标

![工具栏浅色和深色截图](apponfly-retest-evidence-2026-11-27/toolbar-states-comparison.png)

![常规和紧凑卡头的来源图标](apponfly-retest-evidence-2026-11-27/card-source-comparison.png)

工具栏深浅色和交互底色通过。当前应用可显示来源应用的图标，常规卡头通过预设色、图标取色及无可用图标检查，缓存位图和图标换绑的可见帧为 **3.29 ms**。紧凑卡头的未知来源占位用例失败，缺少 3 张截图。XAML 的占位条件原来把卡片容器值传给接受剪贴板条目的转换器，现改为传入条目。本地候选的改动待 Windows 桌面复验。[工具栏结果](apponfly-retest-evidence-2026-11-27/primary-tab-shades.txt) · [图标结果](apponfly-retest-evidence-2026-11-27/source-icon-rebind.txt) · [缺图状态](apponfly-retest-evidence-2026-11-27/source-icon-rebind-missing-screenshots.txt)

### 后续测试命令

测试盘脚本支持 `-Case` 指定一个或多个用例。已在 PowerShell 宿主核对选用例、与 `-Priority` 同传、全量、主界面模式、未知名称、空名单及基线模式。临时测试盘解出的脚本与工作区字节一致。[运行方式](../../windows/README.md#本地-windows-测试产物保留)

### 补测结果

同一台云桌面再跑 8 项，5 项通过。手动测试留下的运行实例先触发了卸载保护。结束该测试实例后，安装烟测遇到隔离库未在 3 秒内就绪，改为等待就绪后成功完成。两批共执行 16 项自动用例，10 项通过。第二个证据 ZIP 为 527,536 字节，回传后通过 SHA-256 和 ZIP 完整性检查。来宾机的临时安装介质已删除。[补测退出状态](apponfly-retest-evidence-2026-11-27/supplement/exit-codes.json) · [安装烟测](apponfly-retest-evidence-2026-11-27/supplement/installer.txt)

#### 隐私设置

![隐私设置与排除应用截图](apponfly-retest-evidence-2026-11-27/settings-privacy-comparison.png)

隐私开关在设置文件持锁时的可见变更为 **64.92 ms**。排除应用测试通过新增、滚动、选中和移除。新增和移除的可见帧分别为 **10.48 ms** 和 **29.39 ms**。[隐私开关](apponfly-retest-evidence-2026-11-27/supplement/settings-privacy-save.txt) · [排除应用](apponfly-retest-evidence-2026-11-27/supplement/settings-exclusion-save.txt)

#### 分组菜单和调色板

![分组菜单和深浅色调色板截图](apponfly-retest-evidence-2026-11-27/group-menu-comparison.png)

空分组和有卡片分组的右键菜单均通过，含删除确认和颜色子菜单，两次菜单首帧分别为 **47.19 ms** 和 **16.02 ms**。深色调色板恢复为 **22.80 ms**。[右键菜单耗时](apponfly-retest-evidence-2026-11-27/supplement/primary-group-menu.txt) · [删除确认](apponfly-retest-evidence-2026-11-27/supplement/primary-group-menu-confirm.png) · [颜色子菜单](apponfly-retest-evidence-2026-11-27/supplement/primary-group-menu-colors.png)

#### 搜索建议

![键盘和鼠标切换搜索建议截图](apponfly-retest-evidence-2026-11-27/suggestion-handoff-comparison.png)

键盘和鼠标切换通过。End 键到建议准备帧为 **15.55 ms**。[原始记录](apponfly-retest-evidence-2026-11-27/supplement/suggestion-handoff.txt)

#### 背景与圆角

![macOS 原生玻璃与 Windows 默认灰底和亚克力截图](apponfly-retest-evidence-2026-11-27/native-backdrop-comparison.png)

系统亚克力候选在该云桌面的合成画面呈均一灰色，圆角外的双色背景没有透出，像素断言失败。报告同时保留默认灰底、实色和恢复半透明的原图。[双色测试图](apponfly-retest-evidence-2026-11-27/supplement/panel-composed-split.png) · [系统亚克力原图](apponfly-retest-evidence-2026-11-27/supplement/panel-system-acrylic-composed.png) · [错误日志](apponfly-retest-evidence-2026-11-27/supplement/panel-native-backdrop-error.txt)

##### 亚克力窗口的圆角初始化与取证

![macOS 原生圆角和 AppOnFly 默认灰底、旧版亚克力的上角放大对比](apponfly-retest-evidence-2026-11-27/native-backdrop-corner-comparison.png)

复读上轮 PNG 的四角，默认灰底保留左侧桌面蓝 `#144696` 和右侧橙 `#B4783C`。旧版亚克力四角均为 `#D3D3D3`，面板中央左右为同一灰色 `#C5C5C5`。旧日志仅能确认合成画面未达到要求，缺少原生窗口区域的独立读数。

新候选在背景窗口隐藏时先按实际像素尺寸定位，设置随 DPI 变化的连续圆角，再创建 DWM 材质。尺寸、DPI 或圆角变化时重新应用，尺寸相同的打开操作复用区域。使用生产调用顺序的宿主检查覆盖首次显示、复用、尺寸和 DPI 改变及定位、区域或材质失败。[背景窗口实现](../../windows/src/Pasto.Windows/PanelAcrylicBackdrop.cs) · [Win32 区域裁剪](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-setwindowrgn) · [DWM 亚克力类型](https://learn.microsoft.com/en-us/windows/win32/api/dwmapi/ne-dwmapi-dwm_systembackdrop_type)

桌面用例单独读取原生区域和四角像素，同时记录双色边界的模糊过渡、远程会话状态。原生区域正确而画面四角异常时，会保留两项实测结果。关闭透明效果、屏幕共享隐藏和面板收起仍须通过原来的检查。新版通过 Windows x64 交叉编译，原生合成结果待桌面复测。[桌面取证用例](../../windows/tests/Pasto.Windows.Tests/PanelBackdropEvidence.cs)

#### MCP 配置入口

![MCP 与 AI 工具设置页截图](apponfly-retest-evidence-2026-11-27/settings-mcp-page-comparison.png)

安装包中的本机 MCP 已完成握手、保存、搜索和读取。设置入口页有实拍。点击连接后的弹窗验收在等待焦点和尺寸条件时超时，复制配置和关闭状态缺图。后续用例会在超时时记录弹窗可见性、焦点、尺寸并保存当时的画面。[配置弹窗错误](apponfly-retest-evidence-2026-11-27/supplement/settings-mcp-error.txt) · [缺图清单](apponfly-retest-evidence-2026-11-27/supplement/settings-mcp-missing-screenshots.txt)

新候选同步校准弹窗深浅色、键盘焦点和窄窗布局。已验证受控焦点逻辑，并更新 Windows 桌面测量与截图。当前安装包的弹窗首帧及实际焦点待来宾机复测。[本轮弹窗对比和验证](settings-shortcuts-mcp-2026-11-23.md#2026-11-27-mcp-弹窗配色与键盘焦点)

#### 全局快捷键

主面板默认快捷键可唤起，获取了历史窗口截图。快捷键打开 Stack 时，XAML 尝试把渲染回调直接绑定给鼠标移动事件，来宾抛出加载异常。候选将鼠标事件接到签名匹配的处理方法，并复用原拖动逻辑。修复版需在 Windows 复验 Stack 的打开和拖动。[历史窗口截图](apponfly-retest-evidence-2026-11-27/supplement/hotkey-priority-history.png) · [Stack 异常](apponfly-retest-evidence-2026-11-27/supplement/global-hotkey-priority-error.txt) · [拖动处理](../../windows/src/Pasto.Windows/StackWindow.Placement.cs)

| 交互 | 当前候选的 Windows 桌面用例 |
| --- | --- |
| 添加标签 | 使用系统键盘输入名称并按 Enter，再单独测试点工具栏空白、卡片、相邻标签。核对名称落库、卡片选中或切换分组。中文输入法选词需在 Windows 桌面复测 |
| 切换标签 | 搜索栏收起且卡片区聚焦时，Ctrl+← / → 双向切换并首尾循环。检查 Win+← / → 及释放后的前台窗口。搜索栏展开时保留原标签，验证搜索框的光标移动 |
| 面板动画 | 采集滑入、滑出和反向滑入的中间帧。检查滑出时下方窗口能接到点击 |
| 双击回贴 | 双击卡片正文和卡头，分别检查原控件光标插入与选区替换，确认只插入一次。采集输入框前后截图并分段测量延迟 |

新候选在行内输入法组合期间把 Enter 交给输入法处理。搜索栏收起且卡片区聚焦时，Windows 若收到 Chrome 远程会话转发的 Win+方向键，并且对应分组快捷键仍使用 Ctrl+方向键，则执行同一切换。滑入从首个渲染帧开始计时，准备好的卡片和焦点在唤起时即可使用。双击在第二次按下时确定卡片并开始写入剪贴板。松开鼠标和相关按键后，直接回贴恢复原输入焦点。发送前核对原窗口、原焦点和剪贴板序列。[Windows 低级键盘事件](https://learn.microsoft.com/windows/win32/winmsg/lowlevelkeyboardproc) · [WPF 渲染事件](https://learn.microsoft.com/dotnet/desktop/wpf/graphics-multimedia/how-to-render-on-a-per-frame-interval-using-compositiontarget) · [Windows 窗口激活](https://learn.microsoft.com/windows/win32/api/winuser/nf-winuser-setforegroundwindow)

## Stack 松手与位置保存

Windows 候选在鼠标松手后立即记住新位置，即使设置文件暂时不能写入，也可以关闭并重开 Stack 查看同一位置。位置与反转状态按提交顺序在后台写入。保存失败会提示并保留当前会话的位置。应用退出清理时等待最后一次已提交的保存。[Windows 松手及位置更新](../../windows/src/Pasto.Windows/AppController.cs) · [放置坐标与拖动](../../windows/src/Pasto.Windows/StackWindow.Placement.cs)

![Stack 位置对照，含四张 macOS 原生面板截图及工作区坐标](panel-reference-evidence-2026-11-26/stack-async-placement-comparison.png)

macOS 参考使用 AppKit 窗口验证保存和恢复。取证通过设置原生窗口坐标模拟两次拖动的位移，面板画面取自原生视图。Windows 桌面用例从队列正文拖动，保持设置文件占用并关闭、重开，再解除占用并验证下一次拖动保存的新坐标。Windows 11 测试机仍停在安装许可页，对应截图、实际位移和操作耗时待采集。[首开](panel-reference-evidence-2026-11-26/macos/stack-async-placement-default.png) · [第一次拖动](panel-reference-evidence-2026-11-26/macos/stack-async-placement-dragged.png) · [重开](panel-reference-evidence-2026-11-26/macos/stack-async-placement-restored.png) · [再次移动](panel-reference-evidence-2026-11-26/macos/stack-async-placement-written.png) · [Windows 桌面用例](../../windows/tests/Pasto.Windows.Tests/StackPlacementEvidence.cs)

## Stack 反转与顺序保存

Windows 上轮点击反转后，界面线程同步将设置写入磁盘并完成强制刷新，随后重排队列。新候选先重排队列并更新当前会话的顺序，随后在后台按请求顺序写入。其他设置保存和后台反转共享写入顺序，正常退出等待已提交的保存。写入失败会提示，本次会话仍保留用户看到的顺序。[Windows 反转及保存](../../windows/src/Pasto.Windows/AppController.cs) · [设置文件写入](../../windows/src/Pasto.Windows/WindowsPreferences.cs)

![Pasto Stack 反转前、反转后、恢复顺序的 macOS 原生截图及 Windows 保存时序](panel-reference-evidence-2026-11-26/stack-async-reverse-comparison.png)

macOS 原生视图实际采集两条文字记录的初始、反转及恢复顺序。Windows 桌面用例占用隔离配置文件时点击反转，读取可见行的位置及文件中的持久化值，再解除占用并逐次确认保存结果。Windows 11 测试机仍停在安装许可页，同状态实拍和点击到可见变化的耗时待采集。[反转前](panel-reference-evidence-2026-11-26/macos/stack-reverse-before.png) · [反转后](panel-reference-evidence-2026-11-26/macos/stack-reverse-reversed.png) · [恢复后](panel-reference-evidence-2026-11-26/macos/stack-reverse-restored.png) · [Windows 桌面用例](../../windows/tests/Pasto.Windows.Tests/StackPastePerformance.cs)

## Stack 改序与滚动位置

macOS 实测从 324 点反转 30 行队列，反转后保留 324 点。在可见区域中移除一行后仍为 324 点。反转状态追加时定位到新队尾，恢复正序后插入新条目会定位到队首。Windows 上轮候选反转时强制跳到顶部，新候选把当前纵向位置交还给原滚动视口，同时清理已排队的滚轮更新。[macOS 取证用例](panel-reference-evidence-2026-11-26/CaptureMacReferences.swift) · [Windows 反转和滚动处理](../../windows/src/Pasto.Windows/StackWindow.cs)

![Stack 改序及滚动位置，含五张 macOS 实拍](panel-reference-evidence-2026-11-26/stack-viewport-comparison.png)

Windows 桌面用例用真实鼠标点击反转按钮和行菜单，验证反转、移除、正序入栈及反转状态追加后的可见位置和焦点。用例同时记录操作到新状态首帧的耗时。Windows 测试机仍在系统安装许可页，候选版五张实拍和耗时待采集。[反转前](panel-reference-evidence-2026-11-26/macos/stack-viewport-before.png) · [反转后](panel-reference-evidence-2026-11-26/macos/stack-viewport-reversed.png) · [移除后](panel-reference-evidence-2026-11-26/macos/stack-viewport-removed.png) · [追加后](panel-reference-evidence-2026-11-26/macos/stack-viewport-appended.png) · [正序入栈后](panel-reference-evidence-2026-11-26/macos/stack-viewport-prepended.png) · [Windows 桌面用例](../../windows/tests/Pasto.Windows.Tests/StackViewportEvidence.cs)

## Stack 队首留白

macOS 原生表格实测首行起点为 10 点，普通行高 44 点，末行之后为 0 点。30 行在 440 点视口中的实际滚动范围是 890 点。Windows 候选把同样的 10 点放在当前首行容器中，留白会随内容滚动。新增、移除或反转时，仅原首行和新首行接收位置状态变更，队列继续虚拟化并复用容器。[macOS 取证用例](panel-reference-evidence-2026-11-26/CaptureMacReferences.swift) · [Windows 队首状态](../../windows/src/Pasto.Windows/StackWindow.cs) · [Windows 首行模板](../../windows/src/Pasto.Windows/StackWindow.xaml)

![Stack 队首留白对照，含 macOS 首尾实拍及 Windows 候选尺寸](panel-reference-evidence-2026-11-26/stack-inset-comparison.png)

主机用生产队首状态逻辑通过七项检查，包括重复入栈、追加、反转、移除及清空。Windows 桌面用例检查每次操作后只有首行保留 10 点，并检查 30 行滚到底部时的实际可见比例。Windows 测试机仍停留在安装许可页，890 点为候选布局计算值，需要在桌面上核对虚拟化后的实际范围和截图。[macOS 队首原图](panel-reference-evidence-2026-11-26/macos/stack-inset-top.png) · [macOS 底部原图](panel-reference-evidence-2026-11-26/macos/stack-inset-end.png) · [队首状态用例](../../windows/tests/Pasto.Windows.Tests/StackOccurrences.cs) · [滚动范围用例](../../windows/tests/Pasto.Windows.Tests/StackPastePerformance.cs)

## Stack 长队列滚动

macOS Stack 最多同时显示十行。超过十行时可以连续滚动，快捷粘贴消费队首后会显示新的队首。Windows 候选按像素累加细小滚轮增量，并按系统设置换算普通滚轮步长。滚动条悬停可见，覆盖在正文右缘。队列继续使用虚拟化和容器回收，多次滚轮事件可合并成一次待提交的位置更新。[macOS Stack 表格](../../replica/Sources/PastoCore/OriginalStackTableController.swift) · [Windows 滚动和行处理](../../windows/src/Pasto.Windows/StackWindow.cs) · [Windows 浮层模板](../../windows/src/Pasto.Windows/StackWindow.xaml)

![macOS 原生 Stack 长队列四个状态与 Windows 复测状态](panel-reference-evidence-2026-11-26/stack-scroll-comparison.png)

macOS 原图采用 30 条虚构记录，取证初始位置、16.5 点位移、底部及消费队首后的位置。该原生表格实测滚动范围为 890 点。上一轮 Windows 候选按 30 个 44 点行与 440 点视口计算的滚动范围为 880 点，底部画面分别以各端实际位置取证。Windows 桌面用例从系统剪贴板送入同样的记录，用系统滚轮发送两个细小增量和一次滚到底部，并在底部按 Ctrl+V。用例核对滚动距离、插入原光标的内容、新队首和焦点，记录可见位置及回贴耗时。Windows 11 会话仍在系统安装许可页，候选版同状态实拍和耗时待采集。[初始](panel-reference-evidence-2026-11-26/macos/stack-scroll-top.png) · [细小位移](panel-reference-evidence-2026-11-26/macos/stack-scroll-fine.png) · [底部](panel-reference-evidence-2026-11-26/macos/stack-scroll-end.png) · [消费队首后](panel-reference-evidence-2026-11-26/macos/stack-scroll-paste-head.png) · [Windows 桌面用例](../../windows/tests/Pasto.Windows.Tests/StackPastePerformance.cs)

## Stack 自动收录文件

打开 Stack 后复制文件，候选在后台保存剪贴板后读取同一条历史卡片的摘要。单文件从完整路径取文件名。多个文件取数量或卡片的已保存标题。改名后再次复制会同步队列里对应的旧行标题，各行的身份和粘贴顺序保持。关闭 Stack 时，常规采集不执行这次摘要读取。[Windows 采集和入栈](../../windows/src/Pasto.Windows/AppController.cs) · [共用摘要读取](../../windows/src/Pasto.Core/ClipboardRepository.cs) · [macOS 文件行标题](../../replica/Sources/Pasto/UI/OriginalStackSnippetText.swift)

![macOS 原生 Stack 的长路径、文件数量及改名对照，含 Windows 复测状态](panel-reference-evidence-2026-11-26/stack-file-rows-comparison.png)

macOS 离屏原生视图实拍按顺序展示长路径单文件、两个文件和改名后的重复行。Windows 桌面用例从实际系统剪贴板复制这组文件，检查三次显示状态、两个重复行的新标题及检测到标签的时间，并保存窗口截图。Core 回归通过 577 项，其中三项核对完整路径、重复复制保留自定义标题及关闭 Stack 时跳过摘要读取。Windows 11 会话仍停在安装许可页，候选版的实拍和耗时待采集。[单文件原图](panel-reference-evidence-2026-11-26/macos/stack-file-rows-single.png) · [多文件原图](panel-reference-evidence-2026-11-26/macos/stack-file-rows-multiple.png) · [改名后原图](panel-reference-evidence-2026-11-26/macos/stack-file-rows-renamed.png) · [Windows 桌面用例](../../windows/tests/Pasto.Windows.Tests/StackPastePerformance.cs)

## Stack 反转时保留已选粘贴行

连续按 Ctrl+V 时，Windows 候选在接收每个请求时绑定下一条未占用的行。同一张卡片重复入栈可以绑定到不同的行。反转或新复制会更新队列显示，已入队的请求仍粘贴各自绑定的行。移除绑定行时取消对应请求，其余请求按原顺序执行。[Windows 绑定与派发](../../windows/src/Pasto.Windows/AppController.cs) · [队列实现](../../windows/src/Pasto.Windows/StackPasteQueue.cs)

![macOS 原生 Stack 粘贴前后实拍与 Windows 复测状态](panel-reference-evidence-2026-11-26/stack-reservation-comparison.png)

macOS 参考使用三条记录、原生队列和隔离剪贴板。按 macOS 快捷粘贴的队首选择顺序取得前两行，反转后把已选内容依次插入同一个 AppKit 输入框，保留最旧一行。主机链接候选队列源文件，通过七项测试。Windows 桌面用例发送两次 Ctrl+V，在剪贴板仍被占用时点击反转，释放后核对两次文字变化及剩余行。Windows 11 测试机仍在系统安装许可页，运行结果、同状态截图和延迟数据待采集。[粘贴前输入框](panel-reference-evidence-2026-11-26/macos/stack-reservation-before.png) · [三行队列](panel-reference-evidence-2026-11-26/macos/stack-reservation-before-queue.png) · [粘贴结果](panel-reference-evidence-2026-11-26/macos/stack-reservation-result.png) · [剩余一行](panel-reference-evidence-2026-11-26/macos/stack-reservation-result-queue.png) · [Windows 桌面用例](../../windows/tests/Pasto.Windows.Tests/StackPastePerformance.cs)

## Stack 切换窗口

Windows 候选比较按键和前台切换事件的时间。前台窗口切换时取消旧请求的仓库读取、尚未开始的剪贴板写入和后续重试，退出读取等待。即使很快切回原窗口，旧请求依然过期。新目标的按键按其自身时间和焦点处理，未派发的记录留在队列。[按键时间戳](https://learn.microsoft.com/windows/win32/api/winuser/ns-winuser-kbdllhookstruct/) · [前台事件时间戳](https://learn.microsoft.com/windows/win32/api/winuser/nc-winuser-wineventproc) · [Windows 焦点处理](../../windows/src/Pasto.Windows/AppController.cs)

![macOS 双输入框参考与 Windows 切窗候选对照](panel-reference-evidence-2026-11-26/stack-focus-comparison.png)

macOS 参考在离屏 AppKit 窗口切换两个测试输入框，不触发新的粘贴时保持输入和队列，随后用隔离剪贴板将新请求写入 B。 输入框截图与上轮同数据的原生队列帧按状态配对展示。Windows 主机直接执行时间比较和队列源文件，七项检查覆盖快速切回、事件延迟与时间戳回绕。Windows 桌面用例在两个独立 HWND 之间切换，用测试进程占用剪贴板，检查释放后两处文本、原剪贴板和队列保持，以及新窗口按键到文字的耗时。测试机仍待完成系统安装，真实结果及截图待采集。[macOS 初始](panel-reference-evidence-2026-11-26/macos/stack-focus-before.png) · [切回 A](panel-reference-evidence-2026-11-26/macos/stack-focus-returned.png) · [发往 B](panel-reference-evidence-2026-11-26/macos/stack-focus-fresh.png) · [两条队列原图](panel-reference-evidence-2026-11-26/macos/stack-burst-before.png) · [剩一条原图](panel-reference-evidence-2026-11-26/macos/stack-burst-first.png) · [Windows 桌面用例](../../windows/tests/Pasto.Windows.Tests/StackPastePerformance.cs)

## Stack 连续粘贴

Windows 原先会拦截连续的 Ctrl+V，但在上一次操作忙碌时丢弃后续请求。候选将已接收的请求按顺序排队，推进前核对请求对应的窗口与焦点。首项准备好即可派发。接到有效的剪贴板数据读取后，再写入下一项。读取等待超时或目标改变时，停止后续已排队请求，尚未派发的记录仍留在 Stack。普通复制及面板回贴沿用现有传输逻辑。[Windows 队列实现](../../windows/src/Pasto.Windows/StackPasteQueue.cs) · [读取观察与 OLE 说明](https://learn.microsoft.com/windows/win32/com/data-transfer-interfaces) · [剪贴板持久化](https://learn.microsoft.com/windows/win32/api/ole2/nf-ole2-oleflushclipboard)

![macOS 原生队列和隔离剪贴板的首次与第二次插入，及 Windows 候选验证](panel-reference-evidence-2026-11-26/stack-burst-comparison.png)

macOS 通过原生队列消费与命名剪贴板，将两条记录写入同一个 AppKit 测试文本框。Windows 主机测试直接执行候选队列源文件，验证忙碌期间暂存、顺序、失败后续处理和关闭。Windows 桌面用例在测试进程短时占用剪贴板时按住 Ctrl，两次轻按 V，检查释放后两次变更次序、重复插入与末项关闭。首轮目标切换测试改用两个独立 HWND。Windows 环境仍待完成系统安装，实际 OLE 读取、回贴延迟和同状态截图待实测。[macOS 粘贴前](panel-reference-evidence-2026-11-26/macos/stack-burst-before.png) · [首次插入](panel-reference-evidence-2026-11-26/macos/stack-burst-first.png) · [第二次插入](panel-reference-evidence-2026-11-26/macos/stack-burst-final.png) · [Windows 桌面用例](../../windows/tests/Pasto.Windows.Tests/StackPastePerformance.cs)

## Stack 拖动与位置恢复

macOS 允许从标题栏和队列正文移动 Stack，并通过 AppKit 保存窗口位置。Windows 候选从同样的区域接收主鼠标键拖动，关闭按钮、反转按钮和右键菜单仍按原动作工作。指针跨出窗口边缘时，拖动期间的渲染回调继续跟踪位置。移动窗口时使用 Win32 的非激活标记，松手后才保存位置。[macOS Stack 窗口](../../replica/Sources/PastoCore/OriginalStackFunctions.swift) · [Windows 拖动实现](../../windows/src/Pasto.Windows/StackWindow.Placement.cs) · [Win32 多显示器定位](https://learn.microsoft.com/en-us/windows/win32/gdi/positioning-objects-on-a-multiple-display-setup)

![Stack 首开、拖动后和重开的位置对照](panel-reference-evidence-2026-11-26/stack-placement-comparison.png)

Windows 保存显示器和相对于工作区的逻辑偏移。重开时按当前缩放换算，工作区缩小时将窗口限制在可用范围内。保存的显示器不可用时，回到当前显示器右上角。主机通过八项位置计算及设置检查。macOS 本轮取证用隔离 AppKit 窗口实测默认位置、保存后重开和空态顶边，图中将原生浮层按实测坐标放入示意工作区。Windows 桌面用例验证拖动正文、保留前台编辑焦点、关闭和恢复，并测试指针移动至窗口出帧的耗时。[首次打开](panel-reference-evidence-2026-11-26/macos/stack-placement-default.png) · [移动后](panel-reference-evidence-2026-11-26/macos/stack-placement-dragged.png) · [重开](panel-reference-evidence-2026-11-26/macos/stack-placement-restored.png) · [Windows 桌面用例](../../windows/tests/Pasto.Windows.Tests/StackPlacementEvidence.cs)

## Stack 重复入栈与外观

macOS 同一条历史记录每次加入队列都会产生一行。批量加入也与逐项操作同序，正常状态依次插到顶部，反转后依次追加到底部。Windows 候选保留每次入栈的行身份。打开右键菜单时锁定当时的行，后续入栈或行容器回收时仍操作这一行。粘贴成功只消费已派发的行。[macOS 队列源码](../../replica/Sources/Pasto/UI/ReplicaUIController.swift#L787) · [Windows 队列源码](../../windows/src/Pasto.Windows/StackWindow.cs)

![macOS 原生重复入栈、深色、移除与反转，及旧版 Windows 队列对照](panel-reference-evidence-2026-11-26/stack-occurrences-comparison.png)

Windows 浮层与行菜单沿用主面板的深浅色资源。切换透明效果时复用预先创建的画刷，保持同一个队列与窗口。入栈动画按可见的独立行定位，队列操作无需等待动画完成。macOS 离屏验证重复入栈、移除指定行及反转追加，取证期间前台窗口保持。Windows 桌面用例已编译，候选实拍和首帧耗时待系统安装后采集。[浅色原图](panel-reference-evidence-2026-11-26/macos/stack-occurrences-light.png) · [深色原图](panel-reference-evidence-2026-11-26/macos/stack-occurrences-dark.png) · [移除后](panel-reference-evidence-2026-11-26/macos/stack-occurrences-removed.png) · [反转后](panel-reference-evidence-2026-11-26/macos/stack-occurrences-reversed.png) · [旧版 Windows 原图](settings-shortcuts-mcp-evidence-2026-11-23/settings-stack-queue.png) · [Windows 桌面用例](../../windows/tests/Pasto.Windows.Tests/StackOccurrences.cs)

## 主面板高度与归位动画

macOS 的顶部拖动区为 10 点。含底部 8 点透明间距时，默认窗口为 332 点，归位范围为 252 至 412 点。Windows 的可见面板沿用相应的 324 点默认值与 244 至 404 点范围。越界拖动使用向最近点取整的平方根阻尼，松手和双击复位按窗口高度差设置过渡时间。AppKit 实测 48 点和 80 点的高度变化分别建议 94.61 和 141.85 毫秒。Windows 关闭系统动画时立即归位。[macOS 调整逻辑](../../replica/Sources/Pasto/UI/ReplicaUIController.swift#L1969) · [Windows 调整逻辑](../../windows/src/Pasto.Windows/PanelWindow.cs)

![macOS 默认、紧凑状态和 Windows 已测旧包的默认高度对照](panel-reference-evidence-2026-11-26/panel-height-resize-comparison.png)

本轮候选将高度先用于当前会话，再后台保存。只改变高度时，仅更新卡片边长。主机验证了阻尼、计时换算、写盘受阻与保存顺序。Windows 使用真实鼠标的桌面用例已交叉编译，测试机仍在安装许可页。新版回弹、双击复位截图和首帧耗时待采集。[macOS 默认](panel-reference-evidence-2026-11-26/macos/media-cards-regular-view.png) · [macOS 紧凑](panel-reference-evidence-2026-11-26/macos/media-cards-compact-view.png) · [Windows 旧包](panel-wheel-evidence-2026-11-26/windows/file-link-previews.png) · [Windows 桌面用例](../../windows/tests/Pasto.Windows.Tests/PanelResizeEvidence.cs)

## 暂停与恢复采集浮层

macOS 原生浮层尺寸为 200 × 200 点，圆角 20 点，水平居中，距屏幕底部 140 点，停留 1 秒后用 0.5 秒淡出。用生产浮层代码在隔离进程采集浅色、深色的定时暂停和恢复状态，原有前台应用保持不变。[macOS 浮层代码](../../replica/Sources/Pasto/UI/ReplicaCopiedOSD.swift)

![Pasto 暂停采集对照图，左侧为双端更多菜单，右侧为 macOS 原生浮层](panel-reference-evidence-2026-11-26/capture-pause-feedback-comparison.png)

Windows 候选采用相同尺寸、位置和停留节奏。浮层不获取输入焦点，也不拦截点击。暂停或继续先更新采集规则，再后台保存。正常退出等待最后一次写入。保存失败时提示，当前会话保持新状态。Windows 测试机停在安装许可页，当前候选的实拍、前台焦点、采集行为和首帧耗时待验证。[浅色暂停](panel-reference-evidence-2026-11-26/macos/pause-feedback-timed-light.png) · [浅色恢复](panel-reference-evidence-2026-11-26/macos/pause-feedback-resumed-light.png) · [深色暂停](panel-reference-evidence-2026-11-26/macos/pause-feedback-timed-dark.png) · [深色恢复](panel-reference-evidence-2026-11-26/macos/pause-feedback-resumed-dark.png) · [Windows 实现](../../windows/src/Pasto.Windows/PanelFeedbackOverlay.cs) · [Windows 桌面用例](../../windows/tests/Pasto.Windows.Tests/MoreMenuEvidence.cs)

## 主面板更多操作

macOS 原图的菜单宽 215 点，常规菜单行间隔约 24 点。Windows 候选采用同一宽度、行高、图标列与分隔线，弹出时将菜单右缘对齐右上角「…」按钮。菜单由关于、新文本项、设置、暂停和退出组成，关于窗口显示当前 Windows 构建版本。macOS 专用的 Paste 分组迁移和 Sparkle 更新入口留在该平台。[macOS 菜单入口](../../replica/Sources/Pasto/UI/PanelViews.swift#L1020) · [Windows 菜单实现](../../windows/src/Pasto.Windows/PanelWindow.MoreMenu.cs)

![macOS 原生更多菜单与此前实拍的 Windows 菜单对照](panel-reference-evidence-2026-11-26/more-menu-comparison.png)

「暂停 Pasto」提供持续暂停和五档期限，暂停时改为「继续 Pasto」。弹出菜单只读取内存状态，无数据库或文件访问。采集线程判断已保存的截止时间，手动继续和自动到期都从下一次剪贴板写入开始采集。主机测试通过 13 项设置读写与到期边界检查，预热后 200 次原子保存的 P95 为 4.361 毫秒。Windows 桌面用例补录菜单宽度、锚点、暂停前后、恢复后的卡片与关于窗口。运行和首帧计时待 Windows 测试机完成安装。[macOS 菜单原图](rounded-evidence-2026-11-20/macos/19-more-menu.png) · [旧版 Windows 原图](rounded-evidence-2026-11-20/windows/win-more-menu.png) · [Windows 桌面用例](../../windows/tests/Pasto.Windows.Tests/MoreMenuEvidence.cs)

## 剪贴板标签右键菜单

右键剪贴板标签可重命名。有历史时显示「删除历史…」，空历史只显示「重命名」。改名时全选原名称，Enter 或点编辑框外提交，Esc 取消。空名称保存为「未命名」。标签名称单独保存，卡片、选区和标签排序保持原位。[macOS 标签菜单](../../replica/Sources/Pasto/UI/PanelViews.swift#L165) · [Windows 标签菜单与改名](../../windows/src/Pasto.Windows/PanelWindow.Groups.cs)

![macOS 原生编辑、保存及空历史，与 Windows 候选行为对照](panel-reference-evidence-2026-11-26/history-tab-menu-comparison.png)

macOS 取证调用实际标签菜单入口，检查有历史与空历史时的菜单项，并执行重命名的取消和保存。两次操作使用同一组卡片，核对保存后的记录顺序和选区。[改名前](panel-reference-evidence-2026-11-26/macos/history-tab-menu-before.png) · [编辑中](panel-reference-evidence-2026-11-26/macos/history-tab-menu-editing.png) · [取消后](panel-reference-evidence-2026-11-26/macos/history-tab-menu-canceled.png) · [保存后](panel-reference-evidence-2026-11-26/macos/history-tab-menu-saved.png) · [空历史](panel-reference-evidence-2026-11-26/macos/history-tab-menu-empty.png)

清空确认复用设置入口的数据库操作。Windows 在面板内显示 260 点宽确认框，左侧取消、右侧淡红删除按钮均为 110 × 28 点。回车或 Esc 默认取消，确认清空后保留分组卡片。数据层测量在 macOS Arm64 主机执行，10,000 条合成记录、预热后各 500 次。检查空历史的 P95 为 0.896 毫秒，检查到一条历史的 P95 为 0.380 毫秒，保存名称的 P95 为 8.304 毫秒。Windows 桌面用例已编译，实拍和首帧耗时待系统安装后采集。[Windows 清空确认](../../windows/src/Pasto.Windows/PanelWindow.Deletion.cs) · [Windows 桌面用例](../../windows/tests/Pasto.Windows.Tests/PrimaryPanelEvidence.cs)

## 设置中的删除历史

2026-11-27 候选在查询等待期间保留用户当前焦点。离开按钮或切页会取消旧检查，重新点击可发起新检查。[本轮对比图与验证](settings-shortcuts-mcp-2026-11-23.md#2026-11-27-删除历史的查询与焦点)

macOS 原生确认内容宽 260 点，左右按钮均为 110 × 28 点。Windows 候选按该尺寸、左侧取消及右侧淡红删除按钮调整设置确认表单。回车与 Esc 取消并返回「删除历史…」按钮，历史为空时直接返回。已确认的清空保留分组记录，数据库提交后关闭表单，后台处理无引用内容文件。[macOS 清空入口](../../replica/Sources/Pasto/UI/ReplicaUIController.swift#L1417) · [Windows 确认表单](../../windows/src/Pasto.Windows/SettingsWindow.xaml)

![删除历史确认对照，左侧 macOS 原生表单，右侧旧版 Windows 实拍](panel-reference-evidence-2026-11-26/history-clear-settings-comparison.png)

macOS 用独立 AppKit 表单取证，复用应用的标题、按钮和默认响应设置。Windows 桌面用例走应用控制器、真实快捷键和按钮，验证取消时数据与焦点、提交后的历史和分组以及重复清空空历史。Windows 的桌面实拍和输入至首帧用例仍待系统安装完成。剪贴板标签右键菜单入口另有待验收项。[macOS 表单原图](panel-reference-evidence-2026-11-26/macos/settings-clear-history-sheet.png) · [早期 Windows 原图](settings-evidence-2026-11-23/windows/settings-clear-confirmation.png) · [Windows 桌面用例](../../windows/tests/Pasto.Windows.Tests/ClosedPanelCapture.cs)

## 保留历史滑条

macOS 将 22 个期限映射到五个主刻度，拖动时预览，松手时保存。Windows 候选采用相同的期限和鼠标位置映射，键盘逐档调整后保存。滑条使用 20 × 16 点圆角滑块、6 点轨道和五个刻度点。缩短期限直接保存，显式删除历史仍有确认。[macOS 滑条](../../replica/Sources/Pasto/UI/OriginalHistoryCapacityControl.swift) · [Windows 滑条](../../windows/src/Pasto.Windows/HistoryRetentionSlider.cs) · [WPF 键盘刻度处理](https://github.com/dotnet/wpf/blob/main/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/Slider.cs)

![保留历史滑条对照，macOS 原生与旧版 Windows 实拍](panel-reference-evidence-2026-11-26/settings-retention-comparison.png)

新资料目录保存一周作为初始值。旧版已有历史而没有设置文件，或设置文件省略期限时，继续使用旧版的隐式永久保留。已保存的期限原样读取。主机逐点核对 1,601 个滑条位置、全部 22 个期限及旧设置迁移。新版 Windows 拖动中、松手、键盘和深色桌面图及按键至首帧待采集。[macOS 一周原图](panel-reference-evidence-2026-11-26/macos/settings-retention-week.png) · [macOS 14 天原图](panel-reference-evidence-2026-11-26/macos/settings-retention-fortnight.png) · [macOS 60 天原图](panel-reference-evidence-2026-11-26/macos/settings-retention-two-months.png) · [macOS 1 天原图](panel-reference-evidence-2026-11-26/macos/settings-retention-one-day.png) · [旧版 Windows 原图](settings-evidence-2026-11-23/windows/settings-general.png) · [Windows 桌面用例](../../windows/tests/Pasto.Windows.Tests/SettingsRetention.cs)

## 历史自动清理

macOS 把保留期限由永久改为 1 天后，过期未分组卡片消失，过期已分组卡片继续显示在剪贴板和原分组。Windows 在启动、定时维护和保存期限时使用同一删除条件。普通复制也在同一事务保存新记录并移除过期未分组项。只要实际删除了历史记录，对应已打开的预览就关闭。无引用的文件仍在后台分批清理。[macOS 保留期限实现](../../replica/Sources/PastoCore/ClipboardStore.swift#L422) · [Windows 复制与维护入口](../../windows/src/Pasto.Windows/AppController.cs)

![调整保留期限前后，左侧为 macOS 原生面板，右侧为 Windows 数据层结果](panel-reference-evidence-2026-11-26/auto-retention-comparison.png)

macOS 在隔离数据目录保存原生设置，分别打开清理前后的面板取证。同一离屏窗口更新时曾访问已删除的卡片，本轮的 macOS 原图来自两次独立打开。Windows 桌面用例通过真实全局快捷键打开启动后的列表，并写入系统剪贴板验证普通复制和清理在同次列表刷新可见。Windows 测试机仍待完成系统安装，桌面截图与真实首帧耗时待采集。[macOS 清理前原图](panel-reference-evidence-2026-11-26/macos/auto-retention-before.png) · [macOS 清理后原图](panel-reference-evidence-2026-11-26/macos/auto-retention-after.png) · [Windows 桌面用例](../../windows/tests/Pasto.Windows.Tests/ClosedPanelCapture.cs)

## 拖回剪贴板时的过期清理

配置「1 天」时，macOS 原生落点将拖回卡片置顶、移除过期未分组卡片，已分组的过期卡片仍在历史。Windows 候选读取当前保留天数，在置顶事务内同步更新历史。关联的内容文件排队后由后台分批处理，并在删除前检查文件是否仍被引用。无限期保留与失效落点不触发清理。[macOS 原生落点](../../replica/Sources/PastoCore/ClipboardPersistence.swift#L691) · [Windows 置顶及清理](../../windows/src/Pasto.Core/ClipboardRepository.cs)

![保留期限对照，左侧 macOS 原生面板，右侧 Windows 数据层结果](panel-reference-evidence-2026-11-26/history-retention-comparison.png)

macOS 在时间边界前加入卡片，越过边界后调用原生落点。卡头的相对时间随列表刷新。Windows 数据层验证严格时间边界、分组仍在历史、重开后文件清理和共享内容保护。Windows 桌面用例采集实际拖放前后和松手至首帧，仍待 Windows 11 测试机通过安装许可页。[macOS 拖回前](panel-reference-evidence-2026-11-26/macos/history-retention-before.png) · [macOS 拖回后](panel-reference-evidence-2026-11-26/macos/history-retention-after.png) · [Windows 桌面用例](../../windows/tests/Pasto.Windows.Tests/PrimaryPanelEvidence.cs)

## 卡片拖回剪贴板

macOS 原生分组的 A、B、C 保留原顺序。以 C、B 的顺序拖到剪贴板，历史显示 C、B、原剪贴板卡片。Windows 新候选在同一事务保留组内排序基准、移用已保存的文件大小，并更新历史时间。源分组直接更新现有卡片，保留当前列表、选区、焦点和滚动位置。已包含的四个 Windows 场景截图及松手到首帧测量待实际桌面执行。[原生落点代码](../../replica/Sources/PastoCore/ClipboardPersistence.swift#L699) · [Windows 桌面用例](../../windows/tests/Pasto.Windows.Tests/PrimaryPanelEvidence.cs)

![拖回剪贴板对照，左侧为 macOS 原生面板，右侧为 Windows 数据层顺序](panel-reference-evidence-2026-11-26/history-drop-comparison.png)

原生 macOS 取证调用落点处理。Windows 数据层在 macOS 主机验证同一组合，并核对旧库、完整列表、分页、定位与手动组内重排。[源分组拖回前](panel-reference-evidence-2026-11-26/macos/history-drop-group-before.png) · [源分组拖回后](panel-reference-evidence-2026-11-26/macos/history-drop-group-after.png) · [剪贴板拖回结果](panel-reference-evidence-2026-11-26/macos/history-drop-history-after.png)

## 拖入分组后的原地更新

macOS 在同一独立预览观察卡片的分组归属。将这张卡片交给原生分组落点后，预览保留原窗口和正文，分组按钮从虚线圆变为红色。Windows 新候选在 SQLite 写入事务中返回实际归类的卡片和目标颜色，源历史保持排序，在现有卡片控件和独立预览上更新色点。分组结果、带分组筛选的查询和正在读取的页面沿用异步刷新。[macOS 原生取证](panel-reference-evidence-2026-11-26/CaptureMacReferences.swift) · [Windows 原地更新](../../windows/src/Pasto.Windows/PanelWindow.Groups.cs)

![独立预览在拖入前后的 macOS 原生截图](panel-reference-evidence-2026-11-26/group-drop-refresh-comparison.png)

桌面用例保留同一独立预览，实际拖动两张历史卡片。检测历史列表、选区、卡片区焦点、独立预览正文，以及两处色点的第一帧。已采集原生 macOS 对照。Windows 测试机仍在安装许可页，新版桌面取证待执行。[macOS 拖入前](panel-reference-evidence-2026-11-26/macos/group-drop-preview-before.png) · [macOS 拖入后](panel-reference-evidence-2026-11-26/macos/group-drop-preview-after.png) · [Windows 桌面用例](../../windows/tests/Pasto.Windows.Tests/PrimaryPanelEvidence.cs)

## 卡片拖入分组

将历史中的 B、A 交给 macOS 原生分组落点处理后，目标分组显示 A、B、原有卡片。Windows 过去在没有手动排序记录的分组使用复制时间，新拖入的旧卡片可能落在已有卡片之后。Windows 候选在同一事务更新归属并按拖放顺序逐张置顶，保持原复制时间。重复拖到同组时保留已有位置，也跳过界面加载后已经被删除的卡片。[macOS 原生落点](../../replica/Sources/PastoCore/ClipboardListPersistence.swift#L191) · [Windows 落点写入](../../windows/src/Pasto.Core/ClipboardRepository.cs#L540)

![拖入分组对照，左侧为 macOS 原生面板，右侧为 Windows 数据层结果](panel-reference-evidence-2026-11-26/group-drop-order-comparison.png)

macOS 通过原生落点回调取证，Windows 顺序在 macOS 主机运行 Windows 数据层测试得出。目标位置使用 SQLite 的分组排序索引，只写实际移入的卡片。Windows 桌面用例通过真实鼠标拖动两张历史卡片，检查落点高亮、历史顺序、选区和目标组顺序，采集松开前后及首帧耗时。新版 Windows 桌面取证待执行。[macOS 拖入前](panel-reference-evidence-2026-11-26/macos/group-drop-before.png) · [macOS 拖入后](panel-reference-evidence-2026-11-26/macos/group-drop-after.png) · [Windows 桌面用例](../../windows/tests/Pasto.Windows.Tests/PrimaryPanelEvidence.cs)

## 快捷键标点显示

macOS 原生录入框通过当前键盘布局显示分号和减号。Windows 新版通过当前输入布局为标点及主键区数字取基础字符，输出完整的键名。按下修饰键时显示修饰键加基础键名。死键使用实际字符，系统无法解析时保留可辨认的键名。[macOS 键名转换](../../replica/Sources/PastoCore/OriginalShortcutFunctions.swift) · [Windows 键名转换](../../windows/src/Pasto.Windows/Shortcuts.cs) · [微软键名映射说明](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-mapvirtualkeyw)

![macOS 原生标点录入框与 Windows 键名变化对照](panel-reference-evidence-2026-11-26/settings-shortcut-punctuation-comparison.png)

切换布局时刷新当前设置页的键名，托盘菜单打开时也按当前布局显示。已有按键、校验规则和注册保持原样。两组标点的 Windows 桌面用例使用本机键盘布局，检查标签、提示及已保存的虚拟键。主机另用模拟 Win32 结果验证两种布局、死键标志和主键区数字的标签变化。Windows 11 虚拟机仍在系统安装许可页，真实录入、切换布局和新版截图待测。[macOS 设置原图](panel-reference-evidence-2026-11-26/macos/settings-shortcuts-punctuation.png) · [Windows 桌面用例](../../windows/tests/Pasto.Windows.Tests/SettingsShortcutAvailability.cs) · [Windows 布局变化消息](https://learn.microsoft.com/en-us/windows/win32/winmsg/wm-inputlangchange)

## 快捷键录入框布局

macOS 原生录入框以符号显示三修饰键和 F10，右侧保留「×」。早期 Windows 录入框中的功能键在清除按钮前被截断。下图裁切自两端的原始设置页，并分别标明来源。[macOS 原图](panel-reference-evidence-2026-11-26/macos/settings-shortcuts-long-chord.png) · [早期 Windows 原图](settings-shortcuts-mcp-evidence-2026-11-23/settings-shortcuts-conflict.png)

![macOS 原生长组合和早期 Windows 录入框截断对照](panel-reference-evidence-2026-11-26/settings-shortcut-layout-comparison.png)

Windows 新版使用完整紧凑的键名。四行共享宽度，右对齐并保留两侧等宽留白。右侧的「×」拥有 24 点空间，录入文本以对应的区域居中。录入框从 120 点起按最长标签扩宽，窄窗按行宽限制录入框并缩放单行文本。完整键名也可悬停查看。此改动保留已保存的按键和默认 Shift+Alt+V。[Windows 布局](../../windows/src/Pasto.Windows/SettingsWindow.xaml) · [完整键名](../../windows/src/Pasto.Windows/Shortcuts.cs)

Windows 桌面用例通过键盘录入 `Ctrl+Shift+Alt+F10`，测量四个录入框的实际边缘、文本中心和清除按钮的间距，并在缩到最小宽度及切为深色后再次检查。Windows 11 虚拟机仍处于系统安装许可页，新版桌面实拍及运行时边界待测。[Windows 桌面用例](../../windows/tests/Pasto.Windows.Tests/SettingsShortcutAvailability.cs)

## 全局快捷键生效状态

macOS 原生设置截图中，Stack 使用单独的 F9。早期 Windows 实拍记录了重复录入时保留原组合的状态。两张图分别标注操作和平台。本轮要复测的 Windows 状态是应用启动时已保存的全局组合被占用。[macOS Stack 使用 F9 的原图](panel-reference-evidence-2026-11-26/macos/settings-shortcuts-stack-f9.png) · [Windows 早期重复录入原图](settings-shortcuts-mcp-evidence-2026-11-23/settings-shortcuts-conflict.png)

![macOS 原生快捷键设置与早期 Windows 录入冲突状态](panel-reference-evidence-2026-11-26/settings-shortcut-availability-comparison.png)

新版区分已保存与 Windows 已注册的组合。若启动 Pasto 的组合已被占用，页面提示该项尚未生效，Stack 仍可录入和保存。尝试录入新的占用组合时，原注册与设置文件保持。再次打开设置会尝试接回已释放的组合，托盘显示已生效的唤起键。Windows 默认唤起仍为 Shift+Alt+V。[注册逻辑](../../windows/src/Pasto.Windows/Shortcuts.cs) · [设置页](../../windows/src/Pasto.Windows/SettingsWindow.xaml.cs)

本机执行生产注册代码并模拟 Win32 结果，通过八项检查。Windows 桌面用例用第二个窗口占用和释放组合，再用真实键盘触发新绑定，采集未生效、独立改键、新组合被拒绝及恢复四态。Windows 11 测试机仍在系统安装许可页，四态实拍及真实键盘测试待执行。[Windows 桌面用例](../../windows/tests/Pasto.Windows.Tests/SettingsShortcutAvailability.cs)

## 预览内换组

macOS 在同一张历史富文本卡片上依次记录未固定、归入红组、移到蓝组和取消固定。取证通过预览所用的原生归属写入入口改变分组，四次截图保留同一正文控件。图中裁切自同一尺寸的原图。[未固定](panel-reference-evidence-2026-11-26/macos/preview-membership-unpinned.png) · [归入红组](panel-reference-evidence-2026-11-26/macos/preview-membership-red.png) · [移到蓝组](panel-reference-evidence-2026-11-26/macos/preview-membership-blue.png) · [取消固定](panel-reference-evidence-2026-11-26/macos/preview-membership-cleared.png)

![macOS 同一预览的未固定、归入红组、移到蓝组及取消固定](panel-reference-evidence-2026-11-26/preview-membership-comparison.png)

Windows 将归属写入和结果读取放在同一个事务中。历史卡片只更新卡头和预览色点。当前分组或筛选结果受影响时，刷新该范围并保留仍可见的选区。仅分组卡片取消固定后仍会删除。Windows 桌面用例通过真实菜单依次检查四个状态，并核对正文、选区和历史列表对象。测试机仍停在系统安装许可页，Windows 桌面截图及操作到出帧的耗时待采集。[Windows 仓库](../../windows/src/Pasto.Core/ClipboardRepository.cs) · [Windows 预览更新](../../windows/src/Pasto.Windows/PanelWindow.PreviewGroups.cs) · [Windows 桌面用例](../../windows/tests/Pasto.Windows.Tests/PrimaryPanelEvidence.cs)

在 macOS Arm64 上运行 Windows 仓库代码，对同一万张历史卡片的数据库交替执行各 200 次换组。新路径去掉完整卡片读取及首屏重读，中位耗时降低，P95 基本持平。

| 历史卡片换组的数据层路径 | P50 | P95 |
| --- | ---: | ---: |
| 旧版写入、读完整卡片、读历史首屏 | 0.849 毫秒 | 5.113 毫秒 |
| 新版同事务写入并返回归属 | 0.386 毫秒 | 5.042 毫秒 |

## 分组原地改色

macOS 通过原生标签的「颜色」菜单将「改色对照」分组从红改为蓝。两张卡片与原选区保持，已经打开的附着预览只换色点，原正文仍在。图中两列使用同一次操作的前后截图，分组标签、卡片和预览分别裁切。[面板改色前](panel-reference-evidence-2026-11-26/macos/group-recolor-panel-before.png) · [面板改色后](panel-reference-evidence-2026-11-26/macos/group-recolor-panel-after.png) · [预览改色前](panel-reference-evidence-2026-11-26/macos/group-recolor-preview-before.png) · [预览改色后](panel-reference-evidence-2026-11-26/macos/group-recolor-preview-after.png)

![macOS 原生分组、卡片和附着预览的改色前后对照](panel-reference-evidence-2026-11-26/group-recolor-comparison.png)

Windows 保存成功后就地更新卡片、分组标签、筛选、分组菜单及已打开的两种预览。改色前发出的读页结果在显示前按已提交的新颜色校正。已有列表、选区、滚动位置和预览正文保持不变。Windows 桌面用例从菜单选蓝色，检查两种预览、正文控件和分组卡片，保存面板及附着预览的前后四张图。Windows 11 测试机仍停留在系统安装许可页，桌面截图和点击到出帧的耗时待测。[Windows 改色及读页校正](../../windows/src/Pasto.Windows/PanelWindow.Groups.cs) · [Windows 桌面用例](../../windows/tests/Pasto.Windows.Tests/PrimaryPanelEvidence.cs)

在 macOS Arm64 宿主执行 Windows 仓库代码。分组含 10,000 张卡片，两种路径交替执行各 200 次。旧路径写颜色后读首批 60 张，新版只执行写入，画面复用已加载的卡片。

| 数据层路径 | P50 | P95 |
| --- | ---: | ---: |
| 写颜色，再读首批卡片 | 6.576 毫秒 | 12.395 毫秒 |
| 只写颜色 | 0.289 毫秒 | 4.398 毫秒 |

## 分组深浅色板

在 macOS 26.2 上分别使用 Aqua 和 Dark Aqua 外观解析原生分组色，转成 sRGB 后逐项核对。上半图是原生分组标签组件的两张离屏截图。下半图显示 Windows 旧版源码和新版配置的色值。[macOS 浅色原图](panel-reference-evidence-2026-11-26/macos/group-palette-light.png) · [macOS 深色原图](panel-reference-evidence-2026-11-26/macos/group-palette-dark.png)

![macOS 原生浅深分组标签与 Windows 旧版及新版分组色值对照](panel-reference-evidence-2026-11-26/group-palette-appearance-comparison.png)

Windows 使用实测的 16 个 RGB 值，保留已保存的颜色索引。标签、常规卡头、紧凑色点、筛选、菜单和两种预览复用面板当前的八个画刷。切换外观只更新画刷颜色，无需查询仓库、重建列表或更换预览正文。[macOS 色板](../../replica/Sources/PastoCore/OriginalPinboardColor.swift) · [Windows 色板](../../windows/src/Pasto.Windows/PanelWindow.Groups.cs)

桌面用例校验两个外观下八组标签与颜色菜单、紫色常规卡头、当前卡片选区、菜单保持打开和切回浅色。完整版烟测另核对主面板收起时，已打开的独立预览仍跟随外观更新分组色点。Windows 11 测试机仍在系统安装许可页，Windows 同状态图、紧凑色点、筛选及外观切换耗时待实测。[Windows 桌面用例](../../windows/tests/Pasto.Windows.Tests/PrimaryPanelEvidence.cs)

## 分组菜单布局

以两端同为非空分组的原图测量尺寸。主菜单的尺寸由外框读取。行高取相邻文字行之间的间隔，色点左缘按饱和色像素定位。图中两端按相同的像素比例展示。[macOS 主菜单](rounded-evidence-2026-11-20/macos/group-menu.png) · [macOS 颜色子菜单](rounded-evidence-2026-11-20/macos/group-colors.png) · [早期 Windows 主菜单](rounded-evidence-2026-11-20/windows/group-menu.png) · [早期 Windows 颜色子菜单](rounded-evidence-2026-11-20/windows/group-color-menu.png)

![同状态下，macOS 和早期 Windows 的主菜单、颜色子菜单以及尺寸对照](panel-reference-evidence-2026-11-26/group-menu-layout-comparison.png)

| 测量项 | macOS 原图 | 早期 Windows 原图 | Windows 新版配置 |
| --- | ---: | ---: | ---: |
| 主菜单宽 × 高 | 102 × 93 | 108 × 97 | 102 × 93 |
| 颜色子菜单宽 × 高 | 84 × 202 | 108 × 218 | 84 × 202 |
| 菜单行高 | 24 | 26 | 24 |
| 色点直径 | 12 | 11 | 12 |
| 色点左缘 | 24 | 31 | 24 |

新版分组菜单按上表配置默认布局，沿用 10 点圆角和深浅色画刷。主菜单将文字略向右移并收进分隔线，颜色子菜单统一勾选、色点和文字三列。再次点选当前颜色时维持勾选。桌面用例检查两层菜单的实际尺寸、色点列及重复点选，并保存 `primary-group-menu-colors.png`。Windows 11 仍停在安装许可页，新版实拍待采集。[Windows 菜单模板](../../windows/src/Pasto.Windows/PanelMenus.xaml) · [Windows 桌面用例](../../windows/tests/Pasto.Windows.Tests/PrimaryPanelEvidence.cs)

## 写入期间的标签右键菜单

![macOS 和旧版 Windows 在非空分组状态的原生菜单实拍，附候选数据层结果](panel-reference-evidence-2026-11-26/tab-menu-snapshot-comparison.png)

剪贴板和分组标签在弹出菜单前，只查询最近已提交的记录是否为空。数据库进入 WAL 模式后，候选使用独立只读连接，在采集或清理持有仓储写入锁时仍可完成查询。菜单项按读到的状态在第一帧显示。点击直接删除空分组时，仍在删除事务内复核。[Windows 菜单入口](../../windows/src/Pasto.Windows/PanelWindow.Groups.cs) · [Windows 只读查询](../../windows/src/Pasto.Core/ClipboardRepository.cs)

在 macOS Arm64 主机用真实 SQLite 测试库同时持有仓储写入互斥锁和未提交的写入事务。旧路径在受控持锁 250 毫秒后返回，用时 253.38 毫秒。候选对两种标签交替读 40 次，P95 0.26 毫秒，最慢 0.27 毫秒。所有查询均读到已提交记录，写入提交后再打开可读到最新状态。[主机查询日志](panel-reference-evidence-2026-11-26/tab-menu-snapshot.log)

上图为两端此前实拍的同状态菜单。候选 Windows 桌面用例用鼠标右键，在持有仓储写入锁时保存空分组和非空剪贴板菜单，并记录到首帧的耗时。Windows 测试机仍停在系统安装许可页，当前候选的图与耗时待采集。[macOS 原图](rounded-evidence-2026-11-20/macos/group-menu.png) · [早期 Windows 原图](rounded-evidence-2026-11-20/windows/group-menu.png) · [Windows 桌面用例](../../windows/tests/Pasto.Windows.Tests/PrimaryPanelEvidence.cs)

## 分组右键菜单

macOS 原生分组菜单按请求时的状态显示「删除」或「删除…」。离屏调用实际 AppKit 标签的菜单入口，验证空分组和移入卡片后的两种标签，以及八个颜色选项和单一勾选。下图并排展示此前在两端采集的非空分组菜单，颜色勾选对应各自的演示分组。[macOS 菜单原图](rounded-evidence-2026-11-20/macos/group-menu.png) · [macOS 子菜单原图](rounded-evidence-2026-11-20/macos/group-colors.png) · [Windows 菜单原图](rounded-evidence-2026-11-20/windows/group-menu.png) · [Windows 子菜单原图](rounded-evidence-2026-11-20/windows/group-color-menu.png)

![macOS 与早期 Windows 非空分组右键菜单及颜色子菜单对照](panel-reference-evidence-2026-11-26/group-menu-open-comparison.png)

Windows 新版在弹出前用覆盖索引判断分组是否有卡片，一次返回布尔值。直接删除空分组时，在删除事务内重查。如果菜单打开后有卡片移入，先显示确认。Windows 桌面烟测覆盖右键、Shift+F10、弹出时的菜单文字、取消确认及空分组直接删除，并保存三张截图。Windows 11 仍停在系统安装许可页，测试未进入桌面。[Windows 仓库](../../windows/src/Pasto.Core/ClipboardRepository.cs#L475) · [Windows 菜单](../../windows/src/Pasto.Windows/PanelWindow.Groups.cs#L396) · [桌面烟测](../../windows/tests/Pasto.Windows.Tests/PrimaryPanelEvidence.cs)

在 macOS Arm64 宿主运行两条实际 Windows 仓库路径，使用含 10,000 张卡片的同一 SQLite 测试库，交替计时各 500 次。计时覆盖进入仓库、查询及返回结果。

| 分组中的卡片数 | 读取卡片页 P95 | 检查是否存在卡片 P95 |
| ---: | ---: | ---: |
| 0 | 0.941 毫秒 | 0.094 毫秒 |
| 1 | 1.533 毫秒 | 0.209 毫秒 |
| 9,999 | 12.126 毫秒 | 0.157 毫秒 |

## 新建分组默认颜色

两端用同样的七个分组颜色，最后创建的分组为灰色，紫色是唯一未用颜色。macOS 建组后显示紫色色点。用同一数据在本机运行两版 Windows SQLite 建组语句，上一版从灰色顺延到红色，当前版选择紫色。八色均已使用时，当前版从全色板随机选择。工具栏、预览和 MCP 共用这条写入路径。[macOS 原生实现](../../replica/Sources/PastoCore/ClipboardStore.swift#L1356) · [Windows 写入逻辑](../../windows/src/Pasto.Core/ClipboardRepository.cs#L441)

![新建分组默认色对照图，macOS 原生标签的创建前和创建后](panel-reference-evidence-2026-11-26/group-color-allocation-comparison.png)

macOS 截图使用真实分组数据和离屏原生标签控件。Windows 桌面用例检查同样的标签色点及落库值，截图名为 `primary-group-color-before.png` 和 `primary-group-color-after.png`。Windows 11 测试机仍停留在系统安装许可页，新版桌面同状态图和点击「+」到名称框可输入的耗时待采集。[macOS 创建前](panel-reference-evidence-2026-11-26/macos/group-color-tabs-before.png) · [macOS 创建后](panel-reference-evidence-2026-11-26/macos/group-color-tabs-after.png) · [Windows 桌面用例](../../windows/tests/Pasto.Windows.Tests/PrimaryPanelEvidence.cs)

颜色分配与创建仍在一条 SQL 中。macOS Arm64 的内存 SQLite 基准在 7、48、512 个分组下，建组语句 P95 分别为 0.010、0.028、0.063 毫秒，上一版分别为 0.003、0.007、0.004 毫秒。每组结果来自 2,700 次计时，含插入和返回一行的时间。

## 双击分组标题

macOS 的原生分组标题在第一次松开时选中分组，第二次按下在原地进入名称编辑并选中原名。测试向离屏标题发送 AppKit 鼠标事件。Esc 取消，Enter 提交，两者都保持同一分组标识。Windows 将分组标题的双击接入现有的行内名称编辑器，保存和取消后焦点回到卡片区。[macOS 标题事件](../../replica/Sources/Pasto/UI/OriginalPinboardTabTitle.swift) · [Windows 标签事件](../../windows/src/Pasto.Windows/PanelWindow.Groups.cs)

![macOS 原生分组标题的单击、双击、取消和保存四个状态](panel-reference-evidence-2026-11-26/group-title-double-click-comparison.png)

| 交互状态 | macOS 原图 | Windows 新版预期截图 |
| --- | --- | --- |
| 单击选中「回车标签」 | [已选中](panel-reference-evidence-2026-11-26/macos/group-title-double-click-selected.png) | `primary-group-name-double-click-selected.png` |
| 双击后选中原名 | [正在编辑](panel-reference-evidence-2026-11-26/macos/group-title-double-click-editing.png) | `primary-group-name-double-click-editing.png` |
| Esc 退出编辑 | [取消后原名](panel-reference-evidence-2026-11-26/macos/group-title-double-click-canceled.png) | `primary-group-name-double-click-canceled.png` |
| Enter 保存「双击修改后」 | [已改名](panel-reference-evidence-2026-11-26/macos/group-title-double-click-saved.png) | `primary-group-name-double-click-saved.png` |

Windows 独立烟测用真实鼠标单击和双击标题，检查分组选择、原名选区、取消后的名称、保存后落库及卡片区焦点。新版测试盘要求这四张截图并记录双击到编辑器准备帧的耗时。Windows 11 虚拟机仍停在系统安装许可页，客户机画面和耗时待采集。[Windows 独立烟测](../../windows/tests/Pasto.Windows.Tests/PrimaryPanelEvidence.cs)

## 四项主面板优先复测

新测试盘沿用当前 x64 安装包，把标签名称、键盘换标签、面板动画和双击回贴各放进一个进程。四项可以独立记录成功或失败。优先模式核对 17 个截图文件，缺失时在该项记录中保留文件名和失败状态。完整版烟测可单独继续执行。[主面板烟测](../../windows/tests/Pasto.Windows.Tests/PrimaryPanelEvidence.cs) · [原生输入框回贴烟测](../../windows/tests/Pasto.Windows.Tests/PastePerformance.cs)

![四项主面板交互的 macOS 原生参考与 Windows 0.1.0 早期截图](panel-reference-evidence-2026-11-26/primary-panel-parity-comparison.png)

| 操作 | 当前测试盘检查内容 | 图中原图 |
| --- | --- | --- |
| 创建标签 | 回车和点工具栏空白分别落库，记录可输入首帧和提交首帧 | [macOS 已保存](interaction-evidence-2026-11-19/macos/08-group-named.png) · [早期 Windows 已保存](interaction-evidence-2026-11-19/windows/08-group-named.png) |
| 键盘换标签 | Ctrl+左右方向键、首尾循环、选中卡片、搜索框光标及保留分组 | [macOS 进入分组](panel-reference-evidence-2026-11-26/macos/group-key-next-group.png) · [早期 Windows 选中分组](panel-response-evidence-2026-11-26/windows/settings-group-shortcut.png) |
| 面板动画 | 滑入、滑出、以当前位移反转、结束时释放动画 | [macOS 滑出](panel-reference-evidence-2026-11-26/macos/panel-motion-close-near-75.png) · [早期 Windows 滑出](panel-response-evidence-2026-11-26/windows/interactions-sliding-out.png) |
| 双击回贴 | 独立原生编辑控件的光标插入、替换选区、相邻控件内容和恢复原焦点 | [macOS 回贴后](interaction-evidence-2026-11-19/macos/16-paste-target.png) · [早期 Windows 回贴后](interaction-evidence-2026-11-19/windows/16-paste-target.png) |

上图中的 Windows 画面来自早期开发包，示例内容和窗口宽度与 macOS 不同。新测试盘的 17 个结果尚待 Windows 桌面采集。当前虚拟机停在系统安装许可页。[测试盘及环境校验](../../windows/VALIDATION.md#2026-11-26-主面板优先复测)

## PDF 文字读取器

用每页带独立页码和样本文字的 384 页 PDF 取证。下图是 macOS PDFKit 原生视口的首页和末页。图下数字来自同一台 Mac 上运行 Windows 文字提取源码的比较。两种实现每轮按相同顺序读取 14 个不同页，各运行六轮，共 84 次读取。[首页原图](panel-reference-evidence-2026-11-26/macos/pdfkit-reader-first.png) · [末页原图](panel-reference-evidence-2026-11-26/macos/pdfkit-reader-last.png)

![长 PDF 的首页与末页参考，以及每轮 14 页文字读取的本机对照](panel-reference-evidence-2026-11-26/pdf-text-reader-comparison.png)

| 文字读取指标 | 每页重新打开 | 同一预览复用读取器 |
| --- | ---: | ---: |
| 每轮读取 14 页的平均耗时 | 141.95 毫秒 | 41.48 毫秒 |
| 单页读取 P95 | 11.06 毫秒 | 9.49 毫秒 |

Windows 在预览第一次需要文字时打开文档，翻页与跨页复制复用该读取器。同一页的并行读取共用一次解析，最多缓存四页文字。已有文字直接返回。关闭预览时后台释放读取器和文件句柄。测试核对了原文一致、并行读取、取消、缓存上限、文件变更清理、无效页和关闭。Windows 11 虚拟机仍停在系统安装许可页，桌面翻页、文字可选和复制到达的耗时待测。[文字读取器](../../windows/src/Pasto.Windows/PdfTextReader.cs) · [窗口接入](../../windows/src/Pasto.Windows/PdfFilePreview.xaml.cs)

## PDF 跨页选区

macOS PDFKit 在同一份四页测试 PDF 上，从第一页最后一行选到第二页标题。复制内容依次为 `Page 1 sample text line 08`、页码 `1` 和 `SECOND PAGE`。两张图使用相同视口、页缝和缩放，选区采用 PDFKit 原生焦点高亮。[选中前原图](panel-reference-evidence-2026-11-26/macos/pdfkit-text-across-pages-before.png) · [选中后原图](panel-reference-evidence-2026-11-26/macos/pdfkit-text-across-pages.png) · [取证程序](panel-reference-evidence-2026-11-26/CaptureMacPdfViewport.swift)

![macOS PDFKit 同一页缝的跨页选区前后对照](panel-reference-evidence-2026-11-26/pdf-text-across-pages-comparison.png)

Windows 将选区锚定到文档页码和字符位置，按文档顺序拼接原文。鼠标靠近视口上、下边缘时自动滚动，拖选过程只更新屏幕附近的页面控件。复制时仍可读取已滚离的端点。位于两端之间且尚未载入的页面在复制时读取。[文档选区](../../windows/src/Pasto.Windows/PdfTextRange.cs) · [拖选、滚动与复制实现](../../windows/src/Pasto.Windows/PdfFilePreview.Selection.cs)

在 macOS Arm64 使用 Windows 的范围和文字提取源码完成六项断言。样例正向和反向选择的文字与 PDFKit 相同。10 万次选区更新及逐次切分四页的处理合计 6.13 毫秒，这项数据只覆盖范围计算。Windows 烟测准备了正反向拖选、回收后复制和边缘滚动截图。桌面运行待测试机完成系统安装。[Windows PDF 烟测](../../windows/tests/Pasto.Windows.Tests/PdfPreviewAppearance.cs)

## PDF 原文选区

在同一份四页测试 PDF 的第二页中选中 `Page 2 sample text line 01`。Mac 用原生 PDFKit 查到选区并验证文字一致，放大后仍保留原选区。取证窗口保持在后台，截图通过 PDFKit 的焦点选区绘制接口显示原生高亮。[Mac 取证程序](panel-reference-evidence-2026-11-26/CaptureMacPdfViewport.swift)

![macOS PDFKit 在常规和放大视图中选中同一行原文](panel-reference-evidence-2026-11-26/pdf-text-selection-comparison.png)

Windows 应用先使用系统 PDF 渲染显示页面，随后在后台读取可见页及邻近页自带的文字。选择区域随页面缩放。单击清除选区，拖动到字符之间可选一段文字，双击选择单词，Ctrl+C 复制选区。无文字层的页面可照常查看。本文的跨页章节记录后续行为，查找仍待对齐。[文字提取](../../windows/src/Pasto.Windows/PdfPageText.cs) · [页面选择](../../windows/src/Pasto.Windows/PdfPreviewPage.cs) · [PdfPig 0.1.16](https://www.nuget.org/packages/PdfPig/0.1.16)

| 状态 | macOS 原图 | Windows 候选截图 |
| --- | --- | --- |
| 第二页选中的行 | [原图](panel-reference-evidence-2026-11-26/macos/pdfkit-text-selected.png) | `file-preview-pdf-text-selected.png`，待采集 |
| 放大后保留选区 | [原图](panel-reference-evidence-2026-11-26/macos/pdfkit-text-selected-zoom.png) | `file-preview-pdf-text-selected-zoom.png`，待采集 |

macOS Arm64 直接运行相同的 Windows 文字提取源码，第二页读取 206 个字符，验证整行原文、部分单词和字形坐标。预热后重复 25 次，提取 P95 为 1.73 毫秒。Windows 烟测包含真实输入拖选、双击、复制派发、缩放与选区截图，附第一屏文字就绪的观测耗时。Windows 测试机仍停在系统安装许可页。[Windows PDF 烟测](../../windows/tests/Pasto.Windows.Tests/PdfPreviewAppearance.cs)

## PDF 缩放

用同一份四页测试 PDF 在 macOS 26.2 的 PDFKit 连续视图取证。第二页在 756 × 475 像素的视口内由适配倍率 0.7278 放大到 0.8655，相当于一个 18.92% 的缩放步进。缩小一步回到适配倍率，仍在第二页。Apple 为 Quick Look 文档的放大和缩小提供 Command 加号和减号。[Quick Look 操作说明](https://support.apple.com/guide/mac-help/view-and-edit-files-with-quick-look-mh14119/mac) · [Mac 原生取证程序](panel-reference-evidence-2026-11-26/CaptureMacPdfViewport.swift)

![macOS PDFKit 同一 PDF 第二页的适配窗口与放大一步，Windows 新版待实拍](panel-reference-evidence-2026-11-26/pdf-zoom-comparison.png)

Windows 在 PDF 正文聚焦时使用 Ctrl+加号和 Ctrl+减号，也支持按住 Ctrl 滚动鼠标滚轮。页面先缩放当前位图，按键以视口中心为参考，滚轮以指针位置为参考。已有对应精度的位图直接复用。连续操作期间取消过时的细化请求，等待 75 毫秒稳定后后台绘制新尺寸。放大宽度超过视口时可横向滚动。[Windows 预览视口与位图缓存](../../windows/src/Pasto.Windows/PdfFilePreview.xaml.cs) · [页面位图更新](../../windows/src/Pasto.Windows/PdfPreviewPage.cs)

| 状态 | macOS PDFKit 原图 | Windows 候选截图 |
| --- | --- | --- |
| 第二页适配窗口 | [原图](panel-reference-evidence-2026-11-26/macos/pdfkit-zoom-fit.png) | `file-preview-pdf-second-light.png`，待采集 |
| 键盘放大一步 | [原图](panel-reference-evidence-2026-11-26/macos/pdfkit-zoom-in.png) | `file-preview-pdf-zoom-in.png`，待采集 |
| 缩小一步 | [原图](panel-reference-evidence-2026-11-26/macos/pdfkit-zoom-out.png) | `file-preview-pdf-zoom-out.png`，待采集 |
| 滚轮放大 | 同一放大状态参考 | `file-preview-pdf-wheel-zoom.png`，待采集 |

烟测记录键盘到缩放首帧的时间，检查第二页保持可见、布局变化时仍有原位图，随后得到更高分辨率的位图。Windows 11 测试机仍停在系统安装许可页，桌面截图与耗时待测。[Windows PDF 烟测](../../windows/tests/Pasto.Windows.Tests/PdfPreviewAppearance.cs)

## 文件预览定位

macOS 的定位按钮独立于 Quick Look 正文，原文件移走后仍显示。点击它会提交原记录路径给 Finder 并收起预览。Windows 现在也在文件预览首屏启用定位按钮。点击时先收起预览，再使用已读路径。路径尚未加载时，独立读取被点击的卡片，读取完成后由文件资源管理器按文件夹定位。记录中没有路径时，预览仍会收起。[macOS 预览行为](../../replica/Sources/Pasto/UI/ReplicaFilePreviewContent.swift) · [Windows 页脚动作](../../windows/src/Pasto.Windows/CardPreviewContent.cs)

![双端新建标签历史实拍与本轮 macOS 文件定位页脚](panel-reference-evidence-2026-11-26/file-locator-comparison.png)

上图顶部是双端新建标签的同状态历史截图，两个系统的窗口宽度与剪贴板数据不同。底部是 macOS 原生页脚裁切。新版 Windows 需补附着预览、独立预览、原路径已失效和资源管理器已选中的同状态图。[标签 macOS 原图](interaction-evidence-2026-11-19/macos/07-group-create.png) · [标签 Windows 原图](panel-response-evidence-2026-11-26/windows/07-group-create.png) · [失效文件原图](panel-reference-evidence-2026-11-26/macos/file-preview-missing-light.png) · [多文件原图](panel-reference-evidence-2026-11-26/macos/file-preview-multiple-light.png)

烟测新增开始读取就点击、收起取消正文后仍派发刚才的路径，以及无路径时只关闭。现有实鼠标用例记录从发出定位点击到窗口关闭的耗时，文件资源管理器用例另测实际选中。Windows 11 测试机仍停在系统安装许可页。[Windows 预览烟测](../../windows/tests/Pasto.Windows.Tests/FilePreviewAppearance.cs) · [文件定位实机用例](../../windows/tests/Pasto.Windows.Tests/ExplorerReveal.cs)

## 文件预览文档图示

按同一比例截取 macOS 原生预览中心。深色原图的可见亮色轮廓为 192 × 246 像素的叠页和 328 × 440 像素的失效文档，对应约 96 × 123 点和 164 × 220 点，两者均处于正文中心。原图为 1,532 × 1,134 像素，2 倍缩放。[macOS 多文件布局](../../replica/Sources/Pasto/UI/ReplicaFilePreviewContent.swift)

![macOS 实拍中浅色和深色的多文件叠页与失效图示](panel-reference-evidence-2026-11-26/file-preview-art-comparison.png)

| 状态 | macOS 原图 | Windows 候选 |
| --- | --- | --- |
| 两个文件 | [浅色](panel-reference-evidence-2026-11-26/macos/file-preview-multiple-light.png) · [深色](panel-reference-evidence-2026-11-26/macos/file-preview-multiple-dark.png) | `file-preview-multiple-light.png` · `file-preview-multiple-dark.png` 待采集 |
| 文件已移走 | [浅色](panel-reference-evidence-2026-11-26/macos/file-preview-missing-light.png) · [深色](panel-reference-evidence-2026-11-26/macos/file-preview-missing-dark.png) | `file-preview-missing-light.png` · `file-preview-missing-dark.png` 待采集 |

Windows 复用主面板的折角纸张绘制，调整预览里的叠页偏移、失效图示尺度、折角和轻阴影。失效文档的线条用于表示文档纹理。两种图形各自延迟创建一次，并在不同窗口与主题间复用。预览宽度不足时按比例缩小。页脚及定位仍使用原记录。[共享绘制](../../windows/src/Pasto.Windows/FileDocumentArtwork.cs) · [预览控件](../../windows/src/Pasto.Windows/FilePreviewView.cs)

Windows 专项用例验证多文件、失效文件、窄布局和换色时的绘制实例复用，并采集原图和换色帧耗时。应用及烟测已通过交叉编译。Windows 测试机仍停在系统安装许可页。[Windows 烟测](../../windows/tests/Pasto.Windows.Tests/FilePreviewAppearance.cs)

## 文件预览页脚大小

macOS 原生预览在同一条记录上进行了三次取证。复制时文件是 34 字节，随后改写为 2,048 字节，最后从原路径移走。每次重新构造原生预览后，页脚仍显示原路径和「34 字节」。合成图取自三张 2,580 × 1,592 像素 AppKit 原图的底部。[macOS 取证代码](panel-reference-evidence-2026-11-26/CaptureMacReferences.swift)

![macOS 文件预览页脚在改写和移走来源后保留复制时的大小](panel-reference-evidence-2026-11-26/file-saved-size-comparison.png)

| 状态 | macOS 原图 | Windows 候选 |
| --- | --- | --- |
| 文件为 34 字节 | [原图](panel-reference-evidence-2026-11-26/macos/file-saved-size-before.png) | `file-saved-size-before-desktop.png` 待采集 |
| 改写成 2,048 字节 | [原图](panel-reference-evidence-2026-11-26/macos/file-saved-size-changed.png) | `file-saved-size-changed-desktop.png` 待采集 |
| 文件已移走 | [原图](panel-reference-evidence-2026-11-26/macos/file-saved-size-removed.png) | `file-saved-size-removed-desktop.png` 待采集 |

Windows 在文件记录提交后使用原有后台队列保存首个文件的字节数。在同一次读取中取得原始路径和大小，即使首屏早于元数据提交，也能在打开详情时取得最新保存值。缺少数据的旧记录继续取当前文件大小。复制副本保留原大小，重新复制采用新时间，迟到的后台任务无法更新新记录。正文及资源管理器操作仍使用原路径。有已保存大小的多文件预览无需为页脚检查磁盘上的原文件。[数据读取与写入](../../windows/src/Pasto.Core/ClipboardRepository.FileCardSnapshot.cs) · [Windows 页脚](../../windows/src/Pasto.Windows/CardPreviewContent.cs)

Windows 用例 `--verify-file-preview-size` 覆盖相同文件改写及移走前后，核对页脚文字、实时正文和失效状态，记录从打开到页脚及正文就绪的 WPF 帧及桌面图。测试机仍在系统安装许可页。[Windows 用例](../../windows/tests/Pasto.Windows.Tests/FilePreviewAppearance.cs)

## 首屏文件卡片预读

测试样本为移走原文件后从历史恢复的 PDF。macOS 在重开历史后记录初次布局、首张文件卡出现及稳定布局。这些是 AppKit 离屏视图的取证阶段，显示器出帧时间仍需桌面测量。[macOS 采集代码](panel-reference-evidence-2026-11-26/CaptureMacReferences.swift)

![macOS 文件卡片初次与稳定布局](panel-reference-evidence-2026-11-26/file-card-first-frame-comparison.png)

| 取证阶段 | macOS 原图 | Windows 候选 |
| --- | --- | --- |
| 窗口底板已出现 | [原图](panel-reference-evidence-2026-11-26/macos/file-card-first-layout.png) | 窗口合成和出帧待测 |
| 首张文件卡出现 | [原图](panel-reference-evidence-2026-11-26/macos/file-card-first-card.png) | `file-card-reload-first-visible.png` 待采集 |
| 布局稳定 | [原图](panel-reference-evidence-2026-11-26/macos/file-card-settled-layout.png) | `file-card-reload-after-desktop.png` 待采集 |

macOS 首张文件卡出现时已经显示原 PDF 首页，首卡出现与稳定布局的 680 × 332 像素原图逐字节一致。

Windows 按隐藏面板的实际卡片列宽计算首屏范围，最多预读前 16 张卡片中的已保存文件预览。预读在后台执行，与可见卡片共用请求和缓存，已读好的缩略图可随卡片首次显示。首次唤起仍可在预读期间进行。快照失效时，首屏预读结束后，显示出的卡片可回退读取本地原文件。[隐藏面板布局](../../windows/src/Pasto.Windows/PanelWindow.cs) · [文件卡片读取](../../windows/src/Pasto.Windows/FileCardPreview.cs)

Windows 冷开用例在隐藏预读完成后移走 PDF 快照，核对首个可见 WPF 帧仍包含预读的 PDF、图片和文本，采集首帧和稳定布局。另以损坏快照和可变的原始图片验证隐藏时没有读取原文件，显示后回退读取最新图片。Windows 度量涵盖隐藏预读以及从打开到首个可见 WPF 帧的时间，测试机仍在系统安装许可页。[Windows 烟测](../../windows/tests/Pasto.Windows.Tests/FileCardReload.cs)

## 重启后恢复文件卡片

同一份四页 PDF 先由 macOS 生成首页缩略图。随后关闭参考面板并移走 PDF，使用新的存储实例和原生控制器重读同一个历史库。源路径失效，卡片依然显示相同首页，重读的缩略图字节与移走前一致。[macOS 采集代码](panel-reference-evidence-2026-11-26/CaptureMacReferences.swift)

![macOS 文件卡片从持久库恢复前后的界面对照](panel-reference-evidence-2026-11-26/file-card-reload-comparison.png)

| 状态 | macOS 原图 | Windows 候选 |
| --- | --- | --- |
| 移走来源前 | [原图](panel-reference-evidence-2026-11-26/macos/file-card-reload-before.png) | `file-card-reload-before-desktop.png` 待采集 |
| 移走来源并重开历史库 | [原图](panel-reference-evidence-2026-11-26/macos/file-card-reload-after.png) | `file-card-reload-after-desktop.png` 待采集 |

Windows 先保存剪贴板记录，后台再生成单文件的 PDF 首页、常见图片或文本预览。支持的快照保存在现有历史内容库，单个上限 512 KiB。新快照的数据写入和刷盘在仓库锁外完成，持锁阶段核对记录并发布引用。工作队列拥挤时优先处理近期复制。已经保存的文件卡缩略图可跨进程恢复。重新复制会移除前一次预览引用。后台写入前核对记录、复制时间和路径，旧任务无法覆盖新复制，清空历史后也无法重建已删除记录。详情和回贴沿用原路径。[文件卡片](../../windows/src/Pasto.Windows/FileCardPreview.cs) · [采集与后台保存](../../windows/src/Pasto.Windows/AppController.cs) · [持久化](../../windows/src/Pasto.Core/ClipboardRepository.FileCardSnapshot.cs)

Windows 烟测通过实际系统文件剪贴板向独立的 Pasto 进程写入三类文件。等快照落库后结束采集进程，移走原始文件，再从隔离测试进程重开相同历史库。用例核对 PDF 首页的颜色标记、图片尺寸、文本和首个全部就绪的 WPF 帧，并保存前后截图。测试机仍在系统安装许可页，Windows 桌面执行待验证。[Windows 烟测](../../windows/tests/Pasto.Windows.Tests/FileCardReload.cs)

## 重新显示文件卡片

macOS 实际打开分组，在外部移走四页 PDF，再回到剪贴板历史。卡片仍使用原先保存的首页缩略图，记录中的缩略图数据与两张截图逐字节一致。图中左边为该 PDF，右边为一开始就不可用的文件。[macOS 取证脚本](panel-reference-evidence-2026-11-26/CaptureMacReferences.swift)

![macOS 切回历史前后的同一张 PDF 卡片](panel-reference-evidence-2026-11-26/file-card-revisit-comparison.png)

| 状态 | macOS 原图 | Windows 候选 |
| --- | --- | --- |
| 移走原文件前 | [原图](panel-reference-evidence-2026-11-26/macos/file-card-revisit-before.png) | `file-card-revisit-before.png`，待采集 |
| 移走原文件并从分组返回 | [原图](panel-reference-evidence-2026-11-26/macos/file-card-revisit-returned.png) | `file-card-revisit-returned.png`，待采集 |

Windows 卡片用路径和复制时间区分预览。在滚动回视口、切回历史或重开面板时，命中缓存就直接显示，避免重新读取文件和先画占位图。同次复制的并发请求共用工作，回收一张卡片时保留其他卡片需要的请求。成功预览按最近使用顺序保留 64 项，重新复制使用新时间，读取失败可以重试。当前缓存保留在本次进程，退出后或淘汰后会重新读取，macOS 的缩略图随记录持久保存。[Windows 缓存](../../windows/src/Pasto.Windows/FileCardPreviewCache.cs) · [文件卡片](../../windows/src/Pasto.Windows/FileCardPreview.cs)

同一份缓存源代码在 macOS Arm64 的 .NET 环境重复 100 轮并发、取消、淘汰、版本与重试检查。预热后的十万次查找共约 10.3 毫秒，读取次数为一。这项数据只覆盖缓存查找。Windows 专项程序包含分组键盘切换、移走原文件、缩略图直接复用和失效重复制，采集对应 WPF 和桌面图。测试机仍在系统安装许可页，界面截图与首帧计时待跑。[缓存测试](../../windows/tests/Pasto.Windows.Tests/FileCardPreviewCacheTests.cs) · [Windows 实机用例](../../windows/tests/Pasto.Windows.Tests/FileCardRevisit.cs)

## 文件卡片路径与叠页

macOS 26.2 的原生对照使用三张文件卡，分别为中英文混排长路径、短路径和两个文件。单文件路径靠左，多文件标签居中，图示底部对齐。缩小面板后，相同路径使用更窄的两行布局。Mac 用斜杠宽度估算字符容量，图中长路径包含宽字，受两行裁剪影响，末尾文件名没有显示。[macOS 原生路径控件](../../replica/Sources/Pasto/UI/OriginalHeadTruncatedLabel.swift)

![macOS 常规和紧凑文件卡片及旧版 Windows 单文件卡片](panel-reference-evidence-2026-11-26/file-card-captions-comparison.png)

第三排为此前在 Windows Server 2025 运行的 0.1.0。画面取自左侧卡片，单文件样本与本轮不同，用于记录旧版样式。[旧版 Windows 原图](panel-wheel-evidence-2026-11-26/windows/file-link-previews.png)

| 状态 | macOS 原图 | Windows 候选 |
| --- | --- | --- |
| 常规尺寸 | [原图](panel-reference-evidence-2026-11-26/macos/file-card-captions-regular.png) | `file-card-captions-regular.png`，待采集 |
| 紧凑尺寸 | [原图](panel-reference-evidence-2026-11-26/macos/file-card-captions-compact.png) | `file-card-captions-compact.png`，待采集 |

Windows 使用实际字形宽度选择两行内可容纳的后缀，开头显示省略号，混排路径保留能放下的末尾。只在省略时提供完整路径提示。单文件卡片读取原路径，搜索和 MCP 摘要沿用 600 字符限制。两种尺寸共享冻结的折角和叠页图案，路径内容、宽度及 DPI 相同时复用文字排版。[Windows 路径控件](../../windows/src/Pasto.Windows/FileCardCaption.cs) · [WPF 文字排版](https://learn.microsoft.com/en-us/dotnet/api/system.windows.media.formattedtext?view=windowsdesktop-10.0)

Windows 专项用例 `--verify-file-card-captions` 核对长短路径、紧凑切换及复位，并用真实鼠标触发路径提示。用例采集 WPF 图、窗口合成图及提示图，记录到目标尺寸稳定的时间。Windows 测试机仍在安装许可页，编译通过，截图和界面耗时待跑。[Windows 专项用例](../../windows/tests/Pasto.Windows.Tests/FileCardCaptionEvidence.cs)

## PDF 首页缩略图

macOS 26.2 的 Pasto 原生卡片使用同一份四页 PDF 和一条失效路径。常规卡片中的首页约为 72 × 110 点，紧凑卡片约为 28 × 42 点。两种尺寸均为白纸折角，失效路径显示空白折角图示。原图是原生视图离屏采集。合成图为透明边缘加入了展示底色。

![PDF 卡片常规及紧凑尺寸对照](panel-reference-evidence-2026-11-26/pdf-card-comparison.png)

| 状态 | macOS AppKit 原图 | Windows 候选 |
| --- | --- | --- |
| 常规尺寸，首页与失效路径 | [原图](panel-reference-evidence-2026-11-26/macos/pdf-card-regular.png) | `pdf-card-regular.png` 待采集 |
| 紧凑尺寸，首页与失效路径 | [原图](panel-reference-evidence-2026-11-26/macos/pdf-card-compact.png) | `pdf-card-compact.png` 待采集 |

Windows 卡片先显示折角纸张，调用系统 PDF 解码器在后台渲染首页。位图最长边限制为 256 像素，自适应常规及紧凑尺寸切换。缩略图单独排队，最多一个 PDF 卡片执行加载；卡片换绑、隐藏或回收时取消旧请求。找不到文件、无法解析或受保护时保留空白图示。Windows 的折角和边缘使用 WPF 绘制，细节与 macOS Quick Look 截图仍待实机对照。[Windows 实现](../../windows/src/Pasto.Windows/FileCardPreview.cs) · [macOS 采集脚本](panel-reference-evidence-2026-11-26/CaptureMacReferences.swift)

Windows 用例 `--verify-pdf-preview` 可单独运行。它覆盖首页红色标记、最长边、切换紧凑尺寸时复用位图及失效路径，测量唤起到包含缩略图的首个 WPF 绘制帧，并另存桌面合成图。应用和烟测已交叉编译。Windows 11 虚拟机实查仍在安装许可页，Windows 截图与耗时待桌面运行。[Windows PDF 烟测](../../windows/tests/Pasto.Windows.Tests/PdfPreviewAppearance.cs)

## 本机 PDF 浏览和翻页

使用同一份四页测试 PDF，各页用不同颜色标记。Poppler 核对四页尺寸和内容。macOS Quick Look 的原生取证取得页框、页脚和滚动条，离屏缓存未包含远程视图中的 PDF 正文。下图的正文取自 macOS 26.2 的原生 PDFKit，使用 Quick Look 实测的 756 × 474.5 点视口尺寸。

![macOS PDFKit 页内容对照](panel-reference-evidence-2026-11-26/pdf-preview-comparison.png)

| 状态 | macOS 原图 | Windows 候选 |
| --- | --- | --- |
| 首页 | [浅色](panel-reference-evidence-2026-11-26/macos/pdfkit-first-light.png) · [深色](panel-reference-evidence-2026-11-26/macos/pdfkit-first-dark.png) | `file-preview-pdf-first-light.png` · `file-preview-pdf-first-dark.png`，待采集 |
| 第二页 | [浅色](panel-reference-evidence-2026-11-26/macos/pdfkit-second-light.png) · [深色](panel-reference-evidence-2026-11-26/macos/pdfkit-second-dark.png) | `file-preview-pdf-second-light.png` · `file-preview-pdf-second-dark.png`，待采集 |
| Quick Look 原生页框 | [浅色](panel-reference-evidence-2026-11-26/macos/pdf-quick-look-shell-light.png) · [深色](panel-reference-evidence-2026-11-26/macos/pdf-quick-look-shell-dark.png) | 实际窗口合成待采集 |

Windows 用系统 PDF 解码器在后台打开本机文件，WPF 只创建可见范围和邻近页的控件。每页按比例渲染，最长边为 1,600 像素，每个预览缓存最多四页位图。鼠标滚轮连续滚动。点击正文后可用 Page Up、Page Down、Home 和 End，也可用 Ctrl+加号和减号缩放。带文字层的页面支持同页和跨页选取。切换外观只更新阅读区底色。换卡或关窗取消等待中的解码和绘制。损坏或无法解密的 PDF 回退为文档图示。搜索和受保护文档交互仍待对齐。[PDF 测试样本](../../windows/tests/Pasto.Windows.Tests/Fixtures/file-preview-pages.pdf) · [macOS PDFKit 取证](panel-reference-evidence-2026-11-26/CaptureMacPdfViewport.swift) · [Windows PDF 系统 API](https://learn.microsoft.com/en-us/uwp/api/windows.data.pdf.pdfdocument) · [Windows 渲染实现](../../windows/src/Pasto.Windows/PdfPreviewDocument.cs)

Windows 烟测核对位图中的首页红色、第二页蓝色和末页紫色标记，记录打开和翻页至首个 WPF 绘制帧的耗时，检查滚轮滚动、深色切换后保留同页位图，并覆盖损坏文件。应用和烟测通过 Windows x64 交叉编译。实际桌面运行、Quick Look 正文实拍及双端响应数据待验证。[Windows PDF 烟测](../../windows/tests/Pasto.Windows.Tests/PdfPreviewAppearance.cs)

## 单文件、多文件和失效路径预览

macOS 原生取证使用同一个 34 字节文本作为单文件及多文件的第一项，另用已失效的文本路径。单文件显示可读正文，多文件在正文中心绘制两张叠页，失效路径显示 Quick Look 通用文档图示。文件预览以当前屏幕一半尺寸为基础，页脚基准高 44 点，路径换行时增高。图中 Finder 按钮在三种状态均可见。AppKit 单独捕获原生视图，窗口外围使用展示底板。

![文件预览三种状态的浅深色对照](panel-reference-evidence-2026-11-26/file-preview-comparison.png)

| 状态 | macOS 原图 | Windows 候选 |
| --- | --- | --- |
| 单个文本 | [浅色](panel-reference-evidence-2026-11-26/macos/file-preview-single-light.png) · [深色](panel-reference-evidence-2026-11-26/macos/file-preview-single-dark.png) | 同名截图待采集 |
| 多个文件 | [浅色](panel-reference-evidence-2026-11-26/macos/file-preview-multiple-light.png) · [深色](panel-reference-evidence-2026-11-26/macos/file-preview-multiple-dark.png) | 同名截图待采集 |
| 路径已失效 | [浅色](panel-reference-evidence-2026-11-26/macos/file-preview-missing-light.png) · [深色](panel-reference-evidence-2026-11-26/macos/file-preview-missing-dark.png) | 同名截图待采集 |

Windows 首帧从卡片摘要生成占位。完整路径及支持的文本和图片在后台读。无法读取的单文件采用应用绘制的文档图示。首个文件大小使用当次复制时保存的元数据，旧记录缺少时读取当前大小。Windows 覆盖纯文本、常见位图和本机 PDF，Quick Look 的其他格式仍待对齐。[macOS 文件元数据](../../replica/Sources/PastoCore/OriginalFilePreviewMetadata.swift) · [Windows 文件预览](../../windows/src/Pasto.Windows/CardPreviewContent.cs)

点击定位按钮关闭附着或独立预览。对当前仍可访问的本地路径按文件夹分组，通过 Windows Shell 选择原文件。桌面烟测包含三种状态的截图、路径派发、关窗和主题变化。另有 `--verify-file-reveal` 启动 Explorer 并核对同目录两个文件都被选中，记录选择出现耗时及截图。该用例需要 Windows 客户端桌面。[Windows 原生 Shell 接口](https://learn.microsoft.com/windows/win32/api/shlobj_core/nf-shlobj_core-shopenfolderandselectitems) · [Explorer 烟测](../../windows/tests/Pasto.Windows.Tests/ExplorerReveal.cs)

本地仓库连续 600 次读取并解析 128 条带中文和逗号的路径，路径次序和内容相同，P95 为 0.283 毫秒，最大值 1.1261 毫秒。Windows 端到端截图和操作耗时待桌面验证。

## 链接预览、浏览器入口和编辑

macOS 26.2 在 1512 × 982 点的屏幕上为同一个网址打开 766 × 567 点预览。只读正文高 240 点，页脚占剩余区域。进入编辑后，正文展开，页脚在窗口底部。浅深色和开关图取自附着预览，编辑及取消取自同一内容的独立预览。图中浏览器名称来自 macOS 当时的默认应用。

![同一网址的预览与编辑对照](panel-reference-evidence-2026-11-26/link-preview-comparison.png)

| 状态 | macOS 原图 | Windows 候选 |
| --- | --- | --- |
| 浅色，预览开关 | [开启](panel-reference-evidence-2026-11-26/macos/link-preview-light-on.png) · [关闭](panel-reference-evidence-2026-11-26/macos/link-preview-light-off.png) | 同名截图待采集 |
| 深色，预览开关 | [开启](panel-reference-evidence-2026-11-26/macos/link-preview-dark-on.png) · [关闭](panel-reference-evidence-2026-11-26/macos/link-preview-dark-off.png) | 同名截图待采集 |
| 独立预览编辑 | [编辑](panel-reference-evidence-2026-11-26/macos/link-preview-edit.png) · [取消](panel-reference-evidence-2026-11-26/macos/link-preview-cancelled.png) | 同名截图待采集 |

Windows 先绘制已有卡片摘要，再从本地索引读取完整网址，独立查询 Windows 的默认浏览器名称。预览设置变更复用已打开的视图。浏览器入口使用经过验证的完整 HTTP 或 HTTPS 网址，当前编辑草稿继续留在正文。候选对本地保存的网址显示指南针后备图示。Windows 从已存 HTML 的匹配锚点读取名称和嵌入图片，覆盖封面、方形图标和指南针三种状态。网页只提供外链时显示指南针。[原生内容](../../replica/Sources/Pasto/UI/ReplicaLinkPreviewContent.swift) · [本地 URL 读取](../../windows/src/Pasto.Windows/CardPreviewContent.cs) · [Windows 浏览器关联查询](https://learn.microsoft.com/windows/win32/api/shlwapi/nf-shlwapi-assocquerystringw)

本地仓库用 832 字符的合成网址验证读取。摘要限 600 字符，连续 1,000 次完整网址读取均保留参数和片段。macOS Arm64 上该读取的 P95 为 0.0815 毫秒，最大 0.4316 毫秒。

Windows 烟测使用系统鼠标输入，检查完整地址派发、超过 600 字符的网址、编辑草稿和取消恢复，也检查保存未修改的网址时保留 HTML 格式。用例记录开关到 WPF 首帧的时间。烟测已交叉编译，Windows 桌面的截图、默认浏览器实际打开和耗时待验证。[Windows 烟测](../../windows/tests/Pasto.Windows.Tests/LinkPreviewAppearance.cs)

## 预览标题栏的布局和按钮状态

macOS 26.2 原生视图采集 780 × 632 像素。合成图裁取顶部 50 点，并排显示同一张卡片的四个状态。测试直接向原生按钮派发悬停事件，并改变分享按钮的可用性。图中透明区使用展示底板，整窗合成效果待桌面验证。

![预览标题栏对照](panel-reference-evidence-2026-11-26/preview-header-comparison.png)

| 状态 | macOS 原图 | Windows 候选 |
| --- | --- | --- |
| 默认 | [浅色](panel-reference-evidence-2026-11-26/macos/preview-header-light-idle.png) · [深色](panel-reference-evidence-2026-11-26/macos/preview-header-dark-idle.png) | 同名截图待采集 |
| 悬停分享 | [浅色](panel-reference-evidence-2026-11-26/macos/preview-header-light-share-hover.png) · [深色](panel-reference-evidence-2026-11-26/macos/preview-header-dark-share-hover.png) | 同名截图待采集 |
| 悬停编辑 | [浅色](panel-reference-evidence-2026-11-26/macos/preview-header-light-edit-hover.png) · [深色](panel-reference-evidence-2026-11-26/macos/preview-header-dark-edit-hover.png) | 同名截图待采集 |
| 分享不可用 | [浅色](panel-reference-evidence-2026-11-26/macos/preview-header-light-share-disabled.png) · [深色](panel-reference-evidence-2026-11-26/macos/preview-header-dark-share-disabled.png) | 同名截图待采集 |

| 控件 | macOS 左边缘（点） | macOS 宽 × 高（点） |
| --- | ---: | ---: |
| 关闭 | 10 | 15 × 15 |
| 标题 | 33 | 30 × 16（本例） |
| 分组 | 249 | 43 × 22 |
| 分享 | 300 | 32 × 22 |
| 编辑 | 340 | 42 × 22 |

Windows 的附着预览和独立窗口共用模板，并按参考值调整文字位置、右侧间距、胶囊描边和关闭符号。分享禁用时保留布局。文件预览点击编辑后留在原预览。悬停、按下与禁用由本地 WPF 样式触发。烟测通过系统鼠标输入取悬停与按下画面，用文件预览确认按钮事件与内容身份，并测量悬停到首个准备好的 WPF 帧。效果与耗时等待 Windows 桌面验证。[macOS 按钮](../../replica/Sources/PastoCore/OriginalToolbarButton.swift) · [Windows 样式](../../windows/src/Pasto.Windows/PreviewHeaderStyles.xaml) · [Windows 烟测](../../windows/tests/Pasto.Windows.Tests/PreviewHeaderAppearance.cs)

## RTF 正文提取与搜索

给 macOS 的具名私有剪贴板只写入一段两行 RTF。AppKit 提供对应纯文本，Pasto 原生卡片显示两行，数据查询可命中第二行，写回的 RTF 与原样本逐字节相同。离屏原生搜索框输入第二行后，卡片未出现在搜索结果中。本轮对照采用历史卡片画面。上图为本轮的 macOS 原生卡片，下图为 Windows 旧包的其他正文卡片。macOS 卡片显示首行粗体。该节对应的 Windows 旧包卡片摘要使用统一字重，原字重可在富文本预览中读取。[macOS 原图](panel-reference-evidence-2026-11-26/macos/rtf-only-card.png) · [Windows 旧包原图](panel-wheel-evidence-2026-11-26/windows/file-link-previews.png)

![macOS 富文本正文与 Windows 旧包卡片上下对照](panel-reference-evidence-2026-11-26/rtf-only-card-comparison.png)

Windows 在后台从 RTF 提取正文，原始 RTF 继续用于普通复制，新增的纯文本表示可用于纯文本复制和检索。去重仍按收到的原始格式计算。首屏就绪后分批补齐旧摘要，写入前核对原记录版本，保留卡片 ID 和历史时间。Core 以可控的正文提取结果验证真实 SQLite；Windows 桌面用例使用系统剪贴板，核对正文、第二段搜索、普通复制和纯文本复制。Windows 会话仍停在安装许可页，当前候选实拍待测。[后台提取](../../windows/src/Pasto.Windows/ClipboardSnapshot.cs) · [旧数据与正文索引](../../windows/src/Pasto.Core/ClipboardRepository.RichText.cs) · [Windows 桌面用例](../../windows/tests/Pasto.Windows.Tests/RichPreviewAppearance.cs)

## 文本卡片摘要与全文字符数

macOS 原生样本包含 emoji、组合字符和 CRLF。数据层验证全文为 1560 个 UTF-16 单元，卡片正文样本为前 500 个。标准卡片底部显示「1,560 个字符」，同一份文本缩小后隐藏计数。对照图下方是 Windows 旧包的短文本示例。另一个含 120 行的 macOS 离屏样本中，正文盖住卡头和计数，该状态保留原图供桌面核对。[macOS 标准卡片](panel-reference-evidence-2026-11-26/macos/long-text-footer.png) · [macOS 紧凑卡片](panel-reference-evidence-2026-11-26/macos/long-text-footer-compact.png) · [macOS 多行原图](panel-reference-evidence-2026-11-26/macos/long-text-card.png) · [Windows 旧包原图](rounded-evidence-2026-11-20/windows/search.png)

![macOS 全文数字与 Windows 旧包卡片上下对照](panel-reference-evidence-2026-11-26/text-card-count-comparison.png)

Windows 候选使用正文样本与全文长度两个字段。长文本长度在写入和编辑时更新，副本保留长度，旧记录在首屏就绪后分批补齐。标准尺寸的文字区使用 32 点渐隐及 18 点底板，计数标签底边距为 10 点。紧凑尺寸隐藏计数。桌面用例使用同一份 1560 单元样本并检查首帧。Windows 会话仍在安装许可页，新版实际布局及响应耗时待测。[macOS 取样方法](../../replica/Sources/PastoCore/OriginalTextPreviewMetadata.swift) · [Windows 长度存储](../../windows/src/Pasto.Core/ClipboardRepository.TextLengths.cs) · [Windows 桌面用例](../../windows/tests/Pasto.Windows.Tests/TextCardEvidence.cs)

## 富文本卡片样式与滚动复用

macOS 取证与 Windows 候选版桌面用例采用同一段两行 RTF。macOS 原生卡片的第一行是蓝色粗体，第二行有黄色高亮和下划线，浅深色均保留白色正文底。对照图下方为 Windows 旧包的普通文本卡片，位于搜索结果中。[macOS 浅色原图](panel-reference-evidence-2026-11-26/macos/rich-card-light.png) · [macOS 深色原图](panel-reference-evidence-2026-11-26/macos/rich-card-dark.png) · [Windows 旧包原图](rounded-evidence-2026-11-20/windows/search.png)

![macOS 带格式卡片与 Windows 旧包普通文本卡片上下对照](panel-reference-evidence-2026-11-26/rich-card-style-comparison.png)

Windows 候选在可见卡片后台读取最多 128 KiB 的 RTF，按 macOS 的样本长度渲染前 500 个 UTF-16 单元。正文保留字重、斜体、字号、下划线、删除线、文字色和背景高亮。WPF 将 RTF 字号解析为排版点，卡片按该字号匹配 macOS 逻辑尺寸。显式配色按可见文字覆盖量选择正文底色和渐隐色。普通文本、解析失败或超出读取上限的条目沿用摘要。[macOS 卡片样本](../../replica/Sources/PastoCore/OriginalTextPreviewMetadata.swift) · [WPF RTF 字号解析](https://github.com/dotnet/wpf/blob/main/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/RtfToXamlReader.cs#L4561) · [Windows 卡片正文](../../windows/src/Pasto.Windows/RichTextCardBody.cs)

同一 RTF 的并发请求共享一次解析，最多缓存 64 份结果。卡片离开视口时取消等待，控件只接收当前条目的结果。编辑样式改变内容路径后自然读取新版本。缓存回归和 589 项 Core 测试通过。Windows 测试会话仍在安装许可页，当前候选的像素、同数据实拍和滚动帧时间待测。[Windows 桌面用例](../../windows/tests/Pasto.Windows.Tests/RichPreviewAppearance.cs) · [共享缓存用例](../../windows/tests/Pasto.Windows.Tests/FileCardPreviewCacheTests.cs)

## 富文本深色配色与选区导出

用 Pasto 的 AppKit 原生独立预览分别绘制四种富文本，浅色和深色各一张。每张图按 390 × 316 像素采集，合成时为透明外围加展示底板。对照中，局部高亮随字色转换，整段高亮会影响整块正文底色，未指定字色的粗体在 AppKit 深色下仍用浅字，白色原文则转用深字。

![富文本原生深浅色对照](panel-reference-evidence-2026-11-26/rich-preview-appearance-comparison.png)

| 状态 | macOS 26.2 实际原图 | Windows 0.1.0 候选 |
| --- | --- | --- |
| 彩色正文及局部高亮 | [浅色](panel-reference-evidence-2026-11-26/macos/preview-detached-rich-palette-light.png) · [深色](panel-reference-evidence-2026-11-26/macos/preview-detached-rich-palette-dark.png) | 同名截图待采集 |
| 高亮覆盖整段 | [浅色](panel-reference-evidence-2026-11-26/macos/preview-detached-rich-highlight-light.png) · [深色](panel-reference-evidence-2026-11-26/macos/preview-detached-rich-highlight-dark.png) | 同名截图待采集 |
| 未指定字色 | [浅色](panel-reference-evidence-2026-11-26/macos/preview-detached-rich-uncolored-light.png) · [深色](panel-reference-evidence-2026-11-26/macos/preview-detached-rich-uncolored-dark.png) | 同名截图待采集 |
| 白色文字 | [浅色](panel-reference-evidence-2026-11-26/macos/preview-detached-rich-white-light.png) · [深色](panel-reference-evidence-2026-11-26/macos/preview-detached-rich-white-dark.png) | 同名截图待采集 |

Windows 的颜色转换使用在 macOS 26.2 上采集的 4,913 个 sRGB 网格点，映射数据约 14.4 KiB，按临近的八个点插值。生产 C# 算法在 macOS Arm64 的 .NET 环境核对 279 个验证样本，逐样本的最大通道偏差 P95 为 2，最大为 5（以 0 到 255 计）。600 次批量计时中，每批计算 279 个颜色的 P95 为 0.0389 毫秒。此处测量颜色计算，WPF 绘制和端到端交互耗时待 Windows 采集。[采样脚本](panel-reference-evidence-2026-11-26/MeasureMacRichTextColors.swift) · [验证样本](panel-reference-evidence-2026-11-26/rich-colors-macos26_2.csv) · [映射算法](../../windows/src/Pasto.Windows/RichPreviewColors.cs) · [Apple 自适应色彩接口](https://developer.apple.com/documentation/appkit/nstextview/usesadaptivecolormappingfordarkappearance)

Windows 复用已加载的文档和颜色画刷。烟测同时检查换色后保留选区和焦点，通过系统键盘复制仍输出原始颜色，核对拖出所用的 WPF 数据事件和存储的 RTF 字节。Windows 许可仍待确认，烟测已交叉编译，结果待桌面执行。[富文本预览](../../windows/src/Pasto.Windows/RichCardPreview.cs) · [Windows 烟测](../../windows/tests/Pasto.Windows.Tests/RichPreviewAppearance.cs)

## 卡片预览深浅色

macOS 26.2 通过原生视图分别取图，覆盖卡片旁纯文本和独立窗口中的同一纯文本、富文本、带透明网格背景的图片。上排浅色，下排深色。每张对照图的底板用于展示透明像素，毛玻璃及窗口叠放由后续桌面实拍核对。附着图 390 × 316，独立图 780 × 632。

![卡片预览深浅色对照](panel-reference-evidence-2026-11-26/preview-appearance-comparison.png)

| 状态 | macOS 原图 | Windows 0.1.0 候选截图 |
| --- | --- | --- |
| 卡片旁纯文本 | [浅色](panel-reference-evidence-2026-11-26/macos/preview-anchored-text-light.png) · [深色](panel-reference-evidence-2026-11-26/macos/preview-anchored-text-dark.png) | `preview-anchored-text-light.png` · `preview-anchored-text-dark.png`，待采集 |
| 独立纯文本 | [浅色](panel-reference-evidence-2026-11-26/macos/preview-detached-text-light.png) · [深色](panel-reference-evidence-2026-11-26/macos/preview-detached-text-dark.png) | `preview-detached-text-light.png` · `preview-detached-text-dark.png`，待采集 |
| 独立富文本 | [浅色](panel-reference-evidence-2026-11-26/macos/preview-detached-rich-text-light.png) · [深色](panel-reference-evidence-2026-11-26/macos/preview-detached-rich-text-dark.png) | `preview-appearance-detached-rich-text-light.png` · `preview-appearance-detached-rich-text-dark.png`，待采集 |
| 独立图片 | [浅色](panel-reference-evidence-2026-11-26/macos/preview-detached-image-light.png) · [深色](panel-reference-evidence-2026-11-26/macos/preview-detached-image-dark.png) | `preview-detached-image-light.png` · `preview-detached-image-dark.png`，待采集 |

Windows 两种只读预览均更新标题栏、纯文本、页脚和图片网格。窗口在打开及拖离后复用正文和位图。本节候选中，带显式颜色的 Windows 富文本使用原始字色和独立正文底色。深色富文本的后续对齐见「富文本深色配色与选区导出」。[原生预览实现](../../replica/Sources/Pasto/UI/OriginalReplicaPreviewAdapter.swift) · [Apple NSTextView 自适应色彩](https://developer.apple.com/documentation/appkit/nstextview/usesadaptivecolormappingfordarkappearance)

烟测包含两种只读窗口换色、正文选区和图片位图复用，并记录首次准备好的 WPF 帧。Windows 安装界面仍待确认许可，运行截图和响应时间待采集。[Windows 烟测](../../windows/tests/Pasto.Windows.Tests/Program.cs)

## 1. 新建标签与提交名称

| macOS 行内命名 | Windows 行内命名 |
| --- | --- |
| ![macOS 点加号后编辑组名](interaction-evidence-2026-11-19/macos/07-group-create.png) | ![Windows 点加号后编辑组名](panel-response-evidence-2026-11-26/windows/07-group-create.png) |

已验证包通过 Enter 和点击工具栏空白两条路径保存名称。[macOS 提交后](interaction-evidence-2026-11-19/macos/08-group-named.png) · [Windows 按 Enter 后](panel-response-evidence-2026-11-26/windows/08-group-named.png) · [Windows 点击空白后](panel-response-evidence-2026-11-26/windows/interactions-group-after-click.png)

候选包提交时只替换正在编辑的标签，保留旁边已有标签。新增使用系统按键提交，以及单击卡片结束命名并选中该卡片的验收。

后续候选版在开始编辑、创建和提交时都保留相邻标签控件。新建和读取更新后的分组列表合在一次数据库事务内。提交时先显示输入的名称，异步保存，失败时恢复已保存的名称。Windows 烟测新增实际点击相邻标签，检查名称已保存、该分组已选中、卡片区保留焦点，并在该状态取图。Windows 桌面执行待补。[标签实现](../../windows/src/Pasto.Windows/PanelWindow.Groups.cs) · [Windows 烟测](../../windows/tests/Pasto.Windows.Tests/Program.cs)

当前候选在编辑框外按下鼠标时保留编辑中的标签及其宽度。鼠标松开后完成目标点击，再提交名称，避免改名提前引起重排。Enter 继续直接提交。新增用例在按住相邻标签时核对其位置，松开后核对新名称已落库、目标分组已选中。Windows 桌面执行和截图待采集。[macOS 名称提交](../../replica/Sources/Pasto/UI/OriginalPinboardTabTitle.swift#L385) · [Windows 实现](../../windows/src/Pasto.Windows/PanelWindow.Groups.cs)

新取证使用临时库，调用 macOS 原生新建分组入口，再向 AppKit 编辑器发送回车命令或将焦点交回卡片区。两条路径均验证本地库保存了完整名称。四张 2560 × 332 的离屏原生视图记录输入中和保存后，桌面玻璃材质沿用上表的实拍参考。[Enter 输入中](panel-reference-evidence-2026-11-26/macos/group-key-enter-editing.png) · [Enter 保存后](panel-reference-evidence-2026-11-26/macos/group-key-enter-saved.png) · [失焦前](panel-reference-evidence-2026-11-26/macos/group-key-outside-editing.png) · [失焦后](panel-reference-evidence-2026-11-26/macos/group-key-outside-saved.png)

Apple 芯片 macOS 本机在同一个预置 48 个分组的临时库中交替采样，每种路径预热后测量 60 次。先读列表、创建并再次读取的 P95 为 3.042 毫秒，单事务创建并读取的 P95 为 2.866 毫秒。Windows 从点击加号到编辑框可输入的耗时待实测。[分组事务](../../windows/src/Pasto.Core/ClipboardRepository.cs)

### 2026-11-27 新建分组先录入再保存

![macOS 原生控件与上一轮 Windows 的行内录入和 Enter 提交对照](panel-reference-evidence-2026-11-26/group-draft-commit-comparison.png)

Windows 候选点击「+」即显示可输入的标签。按 Enter 或点击编辑框外以后，先显示输入的名称，随后用该名称创建分组并读回新列表。保存完成后标签可选，失败时移除临时标签。空名称或按 Esc 仍使用「未命名」。如果别的进程在保存前用了预览中的颜色，数据库会优先分配仍空闲的颜色。[实现](../../windows/src/Pasto.Windows/PanelWindow.Groups.cs) · [分组事务](../../windows/src/Pasto.Core/ClipboardRepository.cs)

上图配对的是两端已有的 Enter 截图。Windows 图来自早期候选，macOS 原图为原生控件离屏取图。两端名称和桌面底色随采样环境而异。

![macOS 编辑框失焦和早期 Windows 点击工具栏空白的分组命名对照](panel-reference-evidence-2026-11-26/group-draft-outside-comparison.png)

第二张图配对焦点移出前后的状态。macOS 通过原生控件切换焦点，Windows 通过实际点击工具栏空白提交。[macOS 录入](panel-reference-evidence-2026-11-26/macos/group-key-outside-editing.png) · [macOS 焦点移出后](panel-reference-evidence-2026-11-26/macos/group-key-outside-saved.png) · [Windows 录入](panel-response-evidence-2026-11-26/windows/interactions-group-edit.png) · [Windows 点击外部后](panel-response-evidence-2026-11-26/windows/interactions-group-after-click.png)

Windows x64 应用和桌面用例交叉编译通过。614 项 Core 检查通过，新增检查覆盖最终名称只创建一条记录和颜色冲突后的分配。桌面用例在写锁持有期间分别触发 Enter 和点击空白，检查文本框可输入并在提交后先显示名称，放开写锁后检查标签启用和名称落库。Windows 测试机仍在系统许可页，候选截图与输入、提交首帧耗时待实测。[桌面用例](../../windows/tests/Pasto.Windows.Tests/PrimaryPanelEvidence.cs) · [编译、Core 与打包日志](panel-reference-evidence-2026-11-26/group-draft-commit.log)

新版测试盘从现有安装盘读取完整安装包和测试依赖。新版应用、Core、测试程序及启动脚本放在 3.1 MiB 的独立 ISO，五项内容已逐字校验。Windows 会话可直接挂载两张盘以执行当前候选的安装检查和交互测试。[测试介质与验证方式](../../windows/VALIDATION.md#分盘测试介质) · [归档校验日志](panel-reference-evidence-2026-11-26/group-draft-overlay-validation.log)

#### 完整安装包候选的验收范围

![新建分组的 Enter 和焦点移出两条路径，macOS 原生控件与早期 Windows 截图](panel-reference-evidence-2026-11-26/group-draft-install-parity-comparison.png)

上图合并两种提交方式的历史参考。两条路径的最新版 Windows 代码已一起封装为独立 x64 安装程序，1,608 个文件从包内逐项核对。单盘测试脚本核对安装后应用和 Core 的哈希，再运行原生桌面用例。Windows 测试机仍停在系统许可页，安装验收、新版截图与耗时尚待测量。[完整安装包与单盘测试记录](../../windows/VALIDATION.md#最新完整安装程序)

#### macOS 同数据验收基准

![macOS 本轮录入与保存画面及 Windows 历史运行截图](panel-reference-evidence-2026-11-26/group-name-matched-comparison.png)

macOS 原生面板使用 Windows 当前用例中的「标签对照 · 第一张卡片」「标签对照 · 第二张卡片」和「回车标签」「点空白标签」。通过 AppKit 字段编辑器分别提交回车命令和交出焦点，在临时历史库核对两个完整名称。四张原图均为 3024 × 664 像素，合图的工具栏裁切换算为同一逻辑宽度。[macOS 四张原图](panel-reference-evidence-2026-11-26/macos/group-name-matched/) · [用例源码](panel-reference-evidence-2026-11-26/CaptureMacGroupNames.swift) · [运行日志](panel-reference-evidence-2026-11-26/group-name-matched-macos.log)

图中 Windows 为同数据复测前的历史参考。最新版 Windows 的对应文件名与 macOS 四张原图一致，下节按这组文件名配对。

#### 2026-11-27 AppOnFly 同数据实测

![macOS 和 Windows Server 2025 实测的新建分组对比](apponfly-evidence-2026-11-27/group-name-comparison.png)

本轮在 Chrome 中使用 AppOnFly 的 Windows Server 2025 Standard，构建号 26100，原生 AMD64。已核对安装包及安装后应用组件的 SHA256。测试使用临时库，数值来自该云桌面单次运行。[环境](apponfly-evidence-2026-11-27/environment.json) · [安装包](apponfly-evidence-2026-11-27/installer.txt) · [安装后组件校验](apponfly-evidence-2026-11-27/candidate-files.json)

| 检查 | 实测结果 | 原始证据 |
| --- | --- | --- |
| 安装、启动、卸载与 MCP | 通过。已验证运行时保护、历史保留和 MCP 握手、保存、搜索、读取 | [安装记录](apponfly-evidence-2026-11-27/installer.txt) |
| 新建分组 | 通过。持写锁期间可输入并提交。Enter 的录入与提交首帧分别为 103.91 和 38.43 毫秒，点击空白分别为 39.32 和 47.12 毫秒。解锁后验证了名称落库和标签启用 | [Enter 录入](apponfly-evidence-2026-11-27/primary-group-name-enter-editing.png) · [Enter 保存](apponfly-evidence-2026-11-27/primary-group-name-enter-saved.png) · [外点录入](apponfly-evidence-2026-11-27/primary-group-name-outside-editing.png) · [外点保存](apponfly-evidence-2026-11-27/primary-group-name-outside-saved.png) · [计时](apponfly-evidence-2026-11-27/primary-group-name.txt) |
| 键盘切换 | 通过。验证双向、首尾循环和搜索焦点。四个有计时的状态为 14.90–88.28 毫秒 | [切换后](apponfly-evidence-2026-11-27/primary-group-keys-next.png) · [搜索焦点](apponfly-evidence-2026-11-27/primary-group-keys-search.png) · [计时](apponfly-evidence-2026-11-27/primary-group-keys.txt) |
| 滑入和滑出 | 首个滑入中间帧等待超时，四个动画状态均缺图。远程会话的系统动画开关为关闭，超时原因仍待定位 | [错误日志](apponfly-evidence-2026-11-27/primary-motion-error.txt) · [缺图清单](apponfly-evidence-2026-11-27/primary-motion-missing-screenshots.txt) · [系统动画状态](apponfly-evidence-2026-11-27/remote-animation.txt) |
| 双击回贴 | 原光标插入通过。第二轮双击卡头覆盖原文本选区的校验失败，缺少回贴后截图 | [光标插入后](apponfly-evidence-2026-11-27/native-paste-caret-after.png) · [选区操作前](apponfly-evidence-2026-11-27/native-paste-selection-before.png) · [错误日志](apponfly-evidence-2026-11-27/primary-native-paste-error.txt) |

同数据截图仍可见标签编辑描边和卡片选框的差异。macOS 参考由原生 AppKit 控件离屏取图，Windows 来自 WPF 控件取图，玻璃底色和实际桌面光照效果需继续用桌面截图核对。

云端校验了两项测试脚本修正。Windows PowerShell 5.1 需要通过带 BOM 的 UTF-8 解析安装烟测脚本。测试程序使用安装包已有的自包含运行时清单后成功启动，且安装包二进制哈希一致。终端结果和原图经远程剪贴板返回，R2 临时对象与临时桶已删除。[退出状态](apponfly-evidence-2026-11-27/exit-codes.json)

#### 2026-11-27 修订回贴和动画用例

回贴成功后，应用把用过的卡片移到历史首位。原用例两次都点第二张，导致第二次有选中另一条记录的可能。Core 回归通过两个数据库连接复现置顶，并验证恢复测试顺序后应用侧首屏缓存会更新。桌面用例现在每次先确认同一目标卡片位于第二张。校验失败会记录两个输入框的实际内容和焦点，原生输入框用例还会尝试保存失败画面。[回贴用例](../../windows/tests/Pasto.Windows.Tests/PastePerformance.cs) · [顺序回归](../../windows/tests/Pasto.Core.Tests/Program.cs)

动画用例分别记录 WPF 渲染帧位移和桌面像素露出比例。滑入或滑出缺少中间帧时，仍会尝试后续状态并保留失败结果。AppOnFly 试用已到期，修订后的原选区回贴、动画截图和响应耗时仍待 Windows 实测。上节对比图来自最近一次实际运行。[动画用例](../../windows/tests/Pasto.Windows.Tests/PrimaryPanelEvidence.cs)

#### 2026-11-27 分组编辑焦点环

![macOS 的完整焦点环与修复前 Windows 末尾标签的裁切](apponfly-evidence-2026-11-27/group-name-focus-outline-comparison.png)

两张 AppOnFly 实测图均显示末尾标签左侧约 3 个完整描边像素，右侧中段的对应像素被裁切。macOS 原生桌面图显示同样包住整枚标签的焦点环，左右边缘均可见。此前离屏 AppKit 图省略了系统焦点合成，焦点环颜色和卡片聚焦状态以相应的桌面操作画面为准。[macOS 原图](rounded-evidence-2026-11-20/macos/18-group-rename.png) · [Windows Enter 录入原图](apponfly-evidence-2026-11-27/primary-group-name-enter-editing.png) · [Windows 点击空白前原图](apponfly-evidence-2026-11-27/primary-group-name-outside-editing.png)

Windows 的 3 点焦点环画在标签布局框外。候选在编辑期间给视口内容两侧各预留 3 点，并在标签宽度变化时将焦点环整体纳入可见区。新建和双击改名用例在取图前核对整个描边位于视口内。候选已交叉编译，修订后的实拍和编辑首帧待 Windows 桌面复验。[Windows 绘制与焦点](../../windows/src/Pasto.Windows/PanelWindow.Groups.cs) · [截图断言](../../windows/tests/Pasto.Windows.Tests/PrimaryPanelEvidence.cs)

## 2. 键盘切换标签

| macOS 分组选中 | Windows 分组切换中保留搜索 |
| --- | --- |
| ![macOS 选中的分组](rounded-evidence-2026-11-20/macos/group-selected.png) | ![Windows 切换分组并保留搜索](panel-response-evidence-2026-11-26/windows/interactions-group-switch-search.png) |

macOS 默认 ⌘+← / →。Windows 默认 Ctrl+← / →，可在设置的键盘快捷键页修改。在 Chrome 云桌面使用 Mac 键盘时，按 ⌃ Control+← / →。上表的 Windows 图保留早期版本里搜索展开时也切换分组的行为。新候选按 macOS 限制触发条件。Chrome 转发 ⌘+方向键仍待验证。[macOS 快捷键设置](settings-evidence-2026-11-23/macos/shortcuts.png) · [Windows 清除搜索后的分组](panel-response-evidence-2026-11-26/windows/settings-group-shortcut.png)

本轮通过 `NSPanel.sendEvent` 分发真实 AppKit 类型的 Command 方向键事件。卡片区聚焦且搜索栏收起时，在剪贴板和本地分组之间循环。搜索栏展开后，分别聚焦搜索编辑器和卡片区，分组均保持原样。Windows 候选将 Ctrl+方向键的分组操作限定在同一状态，搜索框聚焦时由文本框处理光标移动。新增 Windows 截图名 `group-key-search-caret.png`，待桌面执行。[macOS 首跳尾](panel-reference-evidence-2026-11-26/macos/group-key-previous-wrap.png) · [macOS 尾跳首](panel-reference-evidence-2026-11-26/macos/group-key-next-wrap.png) · [macOS 进入下一组](panel-reference-evidence-2026-11-26/macos/group-key-next-group.png) · [macOS 搜索保留原组](panel-reference-evidence-2026-11-26/macos/group-key-search-retains-group.png)

候选包切换分组时复用可保留的卡片容器，更新内容和分组色等状态。已补充检查实际卡片文字的采样条件，性能收益待同机测量。

当前候选按显示顺序双向循环，历史也参与排序。烟测构造超出视口的标签，从首尾分别用 Ctrl+←、Ctrl+→ 切换，核对选中状态与最终滚动位置。Mac 键盘操作 Chrome 中的 Windows 时，用 Control+← / → 触发 Windows 默认快捷键。[Windows 切换实现](../../windows/src/Pasto.Windows/PanelWindow.Groups.cs)

### 2026-11-27 历史写入期间切换分组

![相同分组切换后的 macOS 与 Windows 既有截图及本轮首屏读取结果](apponfly-evidence-2026-11-27/group-first-page-lock-comparison.png)

已初始化的仓库使用独立的持久只读连接读取标签、剪贴板首屏、分组首屏和普通文本搜索首屏。SQLite 数据版本与这些缓存仍在同一个连接上比较。持写入互斥锁和未提交事务时，另一个串行读取仍等待，未缓存的分组首屏在 macOS Arm64 主机单次用 **2.97 毫秒**读出。缓存命中保留同一个首屏对象，另一连接提交后分组和剪贴板都会读取新结果。[仓库实现](../../windows/src/Pasto.Core/ClipboardRepository.cs) · [持锁回归](../../windows/tests/Pasto.Core.Tests/Program.cs)

Windows 桌面用例持有历史写锁，用键盘在各 60 张卡片的两页之间切换，检查每次只更新一次列表、共有卡片复用、选中首项并保持卡片区焦点。用例记录按键到 WPF 准备帧的时间。图中为相同分组的一张卡片在两端的已有截图，新版持锁场景和端到端耗时待实测。[macOS 原图](panel-reference-evidence-2026-11-26/macos/group-marker-regular.png) · [Windows 原图](apponfly-evidence-2026-11-27/primary-group-keys-next.png) · [桌面用例](../../windows/tests/Pasto.Windows.Tests/GroupPageSwitchEvidence.cs)

## 3. 面板滑入、滑出

| macOS 展开后 | Windows 滑入中间帧 | Windows 滑出中间帧 |
| --- | --- | --- |
| ![macOS 面板已展开](interaction-evidence-2026-11-19/macos/01-history.png) | ![Windows 正从屏幕底部滑入](panel-response-evidence-2026-11-26/windows/interactions-sliding-in.png) | ![Windows 正从屏幕底部滑出](panel-response-evidence-2026-11-26/windows/interactions-sliding-out.png) |

两端源码均使用 150 毫秒滑入和 200 毫秒滑出。Windows 历史包通过位移动画与中途重新唤起测试。复查上表的历史滑入图，中央像素列显示面板已露出 321 / 324 像素（99.1%），滑出图则露出 258 / 324 像素（79.6%）。新烟测等待面板露出 12% 至 88% 再截图，并核对成像的中央列露出 10% 至 90%。当前 Windows 包和 Chrome 串流待桌面取帧。[macOS 动画源码](../../replica/Sources/Pasto/UI/ReplicaUIController.swift#L1085) · [Windows 烟测](../../windows/tests/Pasto.Windows.Tests/Program.cs)

### macOS 部分露出参考画面

| 阶段 | 滑入，可见区域扩大 | 滑出，可见区域收窄 |
| --- | --- | --- |
| 接近四分之一 | [30.9%，18.1 ms](panel-reference-evidence-2026-11-26/macos/panel-motion-open-near-25.png) | [25.8%，148.6 ms](panel-reference-evidence-2026-11-26/macos/panel-motion-close-near-25.png) |
| 接近一半 | [54.5%，28.2 ms](panel-reference-evidence-2026-11-26/macos/panel-motion-open-near-50.png) | [50.0%，119.0 ms](panel-reference-evidence-2026-11-26/macos/panel-motion-close-near-50.png) |
| 接近四分之三 | [75.8%，43.1 ms](panel-reference-evidence-2026-11-26/macos/panel-motion-open-near-75.png) | [73.9%，89.7 ms](panel-reference-evidence-2026-11-26/macos/panel-motion-close-near-75.png) |

以离屏 AppKit 原生面板为样本，用滑入时的生产动画调用和实际收起入口各运行 12 次。程序每约 4 毫秒读取 Core Animation 呈现层的位移。按首轮采到的真实位移，从 3024 × 664 像素的原生视图在统一底色上合成上述画面，供两端按露出比例对齐取帧。[展开参考](panel-reference-evidence-2026-11-26/macos/panel-motion-expanded.png) · [呈现层 API](https://developer.apple.com/documentation/quartzcore/calayer/presentation%28%29?language=objc)

| 离屏位移采样 | 滑入 | 滑出 |
| --- | ---: | ---: |
| 首次变化达到 0.5 点的中位耗时 | 5.5 ms | 26.0 ms |
| 距终点少于 0.5 点的中位耗时 | 140.5 ms | 216.1 ms |

滑出有一轮在最初两个采样点出现约 1.6 点的反向变化，原始数据保留。以上时间从动画调用计算，桌面合成、全局热键、串流和 Windows 输入延迟需在对应环境采样。[24 轮原始位移数据](panel-reference-evidence-2026-11-26/macos/panel-motion-samples.json)

后续候选版直接用新动画接替当前动画，反向时沿用当下的位移，结束后清理动画时钟。滑出期间，原生窗口样式允许鼠标点击交给下方窗口。Windows 烟测加入反向中间帧及位置连续性断言，再用真实鼠标点击验证下方窗口在滑出结束前收到事件。用例已交叉编译，Windows 桌面执行及截图仍待采集。[WPF 动画交接](https://learn.microsoft.com/en-us/dotnet/api/system.windows.media.animation.handoffbehavior?view=windowsdesktop-10.0) · [Win32 分层窗口](https://learn.microsoft.com/en-us/windows/win32/winmsg/window-features#layered-windows)

当前候选补上选中标签超出视口时的 150 毫秒缓出滚动，沿用 macOS 的 17 点边缘预留。标签选中、焦点和查询更新在切换时执行，滚动从第一个渲染帧开始。Windows 关闭界面动画时直接定位。新增烟测分别采集首尾切换前、滚动中间及完成后的画面。Chrome 远程会话的动画可见性及桌面帧间隔待实测。[macOS 标签定位源码](../../replica/Sources/Pasto/UI/OriginalPanelTabBar.swift#L254) · [Windows 烟测](../../windows/tests/Pasto.Windows.Tests/Program.cs)

从本机 QuartzCore 读取了 macOS 实际使用的曲线控制点。滑入为 (0.2, 0.8) 和 (0.2, 1)，滑出为 (0.42, 0) 和 (0.58, 1)，与 WPF 设置相符。主面板烟测改为核对真实的连续圆角路径，旧断言会因只接受普通圆角几何而在后续交互前停止。在一万条合成历史下，测试程序分别使用纯文本和混合卡片，通过热键各测 30 次滑入和滑出，记录首个移动准备帧、终点、帧间隔和超过 33.33 毫秒的次数。Windows 帧间隔及 Chrome 串流待实测。[macOS 滑出源码](../../replica/Sources/Pasto/UI/ReplicaUIController.swift#L1223) · [Windows 采样实现](../../windows/tests/Pasto.Windows.Tests/PanelPerformance.cs)

### 2026-11-27 桌面合成画面的中间帧

![macOS 原生位移合成与早期 Windows WPF 滑出中间帧](panel-reference-evidence-2026-11-26/panel-motion-composited-evidence-comparison.png)

两张参考图均处于滑出过程。macOS 参考以生产动画的实际位移合成，面板露出 73.9%。Windows 旧图来自 WPF 离屏取帧，面板露出 79.6%，工具栏仍为搜索展开状态。旧滑入图露出 99.1%，因此不纳入中间帧图组。[macOS 原图](panel-reference-evidence-2026-11-26/macos/panel-motion-close-near-75.png) · [Windows 旧版滑出原图](panel-response-evidence-2026-11-26/windows/interactions-sliding-out.png) · [历史图像像素检查](panel-reference-evidence-2026-11-26/panel-motion-archived-pixels.log)

新测试从 Windows 桌面读取候选面板的物理像素区域。程序先检查中央像素列，再复核实际保存的整张 PNG。滑入与滑出取 15% 至 85%，反向后要求露出增加，终态要求至少 99%。同一用例继续验证 WPF 动画反向时的位置连续性，并记录取帧耗时。测试工程交叉编译通过，Windows 测试机仍停在许可页，本轮候选的桌面实拍与实际帧间隔待测。[Windows 桌面用例](../../windows/tests/Pasto.Windows.Tests/PrimaryPanelEvidence.cs) · [测试补丁完整性](../../windows/VALIDATION.md#2026-11-27-滑动动画的桌面取帧)

## 4. 双击卡片贴回原输入位置

| macOS 回贴后 | Windows 回贴前 | Windows 回贴后 |
| --- | --- | --- |
| ![macOS 输入位置参考](interaction-evidence-2026-11-19/macos/16-paste-target.png) | ![Windows 记事本原光标](panel-wheel-evidence-2026-11-26/windows/notepad-before.png) | ![Windows 双击后插入原光标](panel-wheel-evidence-2026-11-26/windows/notepad-after.png) |

已验证包用合成文本复测。双击后回到同一个记事本编辑控件，选中的文本准确插入原光标，延迟复查仍只插入一次。根据设置的粘贴目标，双击后可直接回贴，也可只写入剪贴板。[Windows 记事本验证日志](panel-wheel-evidence-2026-11-26/windows/validation.txt)

早期候选在第二次松开鼠标时确认命中的卡片，随后才请求粘贴。当轮桌面用例放入两条合成内容，双击第二张，核对回贴内容。

后续补充了 100 次独立进程回贴采样，从第二次鼠标松开计时到输入框实际收到文本，排除两次单击之间的间隔。分组基准也增加了对界面首张卡片文本的核对。测试工程已交叉编译，样本仍待 Windows 运行。[测试命令](../../windows/README.md#测试命令)

本地 Windows 测试光盘另包含两个具有独立 HWND 的原生编辑控件用例。通过真实鼠标输入双击第二张卡片，分别测试光标处插入和覆盖选区，并核对原控件 HWND、另一个控件的内容和插入次数。用例为两条路径各保存操作前后截图，已交叉编译，待 Windows 桌面执行。[原生控件用例](../../windows/tests/Pasto.Windows.Tests/PastePerformance.cs)

候选同时支持单击标题改名和双击标题回贴。首击立即打开改名，若同一组点击的第二次按下命中同一卡片，则结束首击启动的改名并使用现有回贴流程。开始输入后的双击按编辑框规则选中文字。原生控件烟测分别双击正文和标题，并核对原光标插入及选区替换各只执行一次。[单击改名对比图](panel-response-2026-11-26.md#单击卡片标题与双击回贴) · [macOS 卡片双击](../../replica/Sources/Pasto/UI/ReplicaNativeCardCollection.swift#L552) · [Windows 双击实现](../../windows/src/Pasto.Windows/PanelWindow.cs)

### 2026-11-27 主动关闭时取消待处理回贴

![macOS 原生输入框和旧版 Windows 记事本正常回贴的历史对照](panel-reference-evidence-2026-11-26/paste-dismiss-comparison.png)

图中是两端正常回贴完成后的历史画面。Windows 候选在用户用 Esc 或唤起快捷键主动关闭面板时，先取消正在等待的直接回贴，再执行收起。若图片仍在准备，返回时不能发布到剪贴板或向输入框发送粘贴。Esc 先关闭预览或搜索的路径与普通复制继续按各自原有规则执行。[macOS 原图](interaction-evidence-2026-11-19/macos/16-paste-target.png) · [Windows 旧包原图](interaction-evidence-2026-11-19/windows/16-paste-target.png) · [Windows 取消入口](../../windows/src/Pasto.Windows/AppController.cs)

macOS 主机以实际的关闭和取消分支配合受控延迟任务完成八项检查。Windows 两个桌面用例分别按 Esc 和唤起快捷键，核对图片解码完成后未改变剪贴板、两个输入框均未改变、原应用未收到 Ctrl+V，并采集关闭前后的原输入框。测试机仍停在系统安装许可页，候选的取消截图和真实输入耗时待测。[受控检查日志](panel-reference-evidence-2026-11-26/paste-dismiss-controlled.log) · [Windows 桌面用例](../../windows/tests/Pasto.Windows.Tests/PasteReopenEvidence.cs) · [验证补丁](../../windows/VALIDATION.md#2026-11-27-关闭面板时取消待处理回贴)

### 第二次按下提交

macOS 离屏原生卡片集合收到合成鼠标事件。单击第二张只选择卡片，第二次按下立即按原生格式写入具名剪贴板。移出卡片后发送松开事件，剪贴板序列和内容均保持原样。两张原生截图记录选中与松开后的面板，具名剪贴板用于隔离生产剪贴板及目标应用。[单击选中](panel-reference-evidence-2026-11-26/macos/paste-press-first-selection.png) · [移出后松开](panel-reference-evidence-2026-11-26/macos/paste-press-after-release.png) · [macOS 双击派发](../../replica/Sources/Pasto/UI/ReplicaNativeCardCollection.swift#L566)

![macOS 双击回贴的两个操作状态](panel-reference-evidence-2026-11-26/paste-press-comparison.png)

Windows 改为在第二次按下时提交命中的卡片。直接回贴会在松开后恢复焦点。若窗口收到松开事件，会立即唤醒等待，落在窗口外时由键状态轮询补充。烟测按住第二次点击并等待剪贴板序列变化，再分别在卡片内和卡片外松开。两次均须回到原文本框且各插入一次。测试记录按下、松开、切回原窗口及文本到达的时间，并输出对应截图。[Windows 烟测](../../windows/tests/Pasto.Windows.Tests/PastePerformance.cs)

### 2026-11-27 历史写入期间准备单卡回贴

![历史回贴截图及本轮持锁读取实测](apponfly-evidence-2026-11-27/native-paste-storage-lock-comparison.png)

持跨进程存储锁和未提交的 SQLite 写事务时，原串行读取仍等待。新版在同一条件下通过只读连接读取已提交的卡片，macOS Arm64 主机的单次样本为 **1.48 毫秒**，Unicode 和 RTF 字节与原数据逐项一致。还核对了只取纯文本、释放写锁后读取以及内容文件已回收时的整套重读。数据文件按内容哈希保持不变，打开后可读完。若打开前文件已被回收，则在仓库锁内重新读取整套当前格式。[存储实现](../../windows/src/Pasto.Core/ClipboardRepository.cs) · [持锁回归](../../windows/tests/Pasto.Core.Tests/Program.cs)

Windows 桌面用例实际持有历史写锁，再双击正文贴到原光标、双击卡头覆盖原选区。检查两条路径都仅插入一次、原控件持有焦点、另一个编辑控件的内容保持，并记录从鼠标松开到文本变化的耗时。两端图为使用各自合成文本的历史回贴实拍，新版 Windows 锁定场景与端到端耗时仍待实测。[macOS 原图](interaction-evidence-2026-11-19/macos/16-paste-target.png) · [Windows 原图](apponfly-evidence-2026-11-27/native-paste-caret-after.png) · [端到端桌面用例](../../windows/tests/Pasto.Windows.Tests/PastePerformance.cs)

早期预读方案曾用同一份 Core 和 80 毫秒模拟间隔交替测量两种读取时机。每种卡片和时机各采样 30 次。从模拟松开到格式读取可用，短文本 P95 从 0.255 毫秒降到 0.001 毫秒以内，8 MiB 富文本从 1.808 毫秒降到 0.001 毫秒以内。新候选的剪贴板写入、焦点和文本插入时间需要在 Windows 独立测量。[历史原始数据](panel-response-evidence-2026-11-26/core/paste-press-core.json)

## 收起期间复制与重开

macOS 在收起期间收到新建历史记录时切回剪贴板，并取消清除旧搜索的计时。重复内容仍使用原记录身份，当前分组继续选中。Windows 从存储事务返回新建结果，复用同一事务内查到的内容身份，保存完成后无需再查。关闭时捕获新记录会将标签切回剪贴板，已有查询继续显示。若面板收起 10 秒而计时未被新捕获或重开取消，则清空查询并关闭搜索条。[macOS 收起状态](../../replica/Sources/Pasto/UI/ReplicaUIController.swift#L1238) · [Windows 闭合状态与采集](../../windows/src/Pasto.Windows/PanelWindow.CaptureRefresh.cs)

| 操作 | macOS 具名剪贴板及原生视图 | Windows 待取证 |
| --- | --- | --- |
| 收起前选中分组 | [原分组](panel-reference-evidence-2026-11-26/macos/closed-capture-group.png) | `closed-capture-group.png` |
| 收起期间重复复制 | [保持原分组](panel-reference-evidence-2026-11-26/macos/closed-capture-duplicate.png) | `closed-capture-duplicate.png` |
| 收起期间首次捕获新内容 | [首张为新内容](panel-reference-evidence-2026-11-26/macos/closed-capture-history.png) | `closed-capture-history.png` |
| 带查询收起 10 秒 | [搜索清除并保留分组](panel-reference-evidence-2026-11-26/macos/closed-search-expired.png) | `closed-search-expired.png` |

macOS 用隔离的具名剪贴板和实际捕获入口验证两种记录身份，并通过原生计时器验证清除搜索后保留分组。截图为离屏原生视图。Windows 的独立用例使用系统剪贴板与全局热键，还会采集新捕获后查询仍保留的状态。Windows 桌面动作、截图和耗时待采集。[Windows 用例](../../windows/tests/Pasto.Windows.Tests/ClosedPanelCapture.cs)

本机在同一个临时库中交替重复保存 8 条已存在的文本。两版各记录 480 次。数据层中位数均为 0.108 毫秒，P95 从 0.178 变为 0.218 毫秒。统计覆盖事务及内容存储。Windows 从系统剪贴板通知到面板出帧的耗时待测。[原始采样](panel-response-evidence-2026-11-26/core/repeat-capture-core.json)

## 主面板底色与顶部拖动

对照已有历史截图采样空白区和顶部边缘，候选版微调半透明灰底并增加高光。顶部拖动会同步调整卡片尺寸，双击恢复默认高度。候选版的同背景截图、拖动中间帧与响应耗时待 Windows 实测。[像素和尺寸对照](rounded-surfaces-2026-11-20.md#2026-11-26-底色采样与高度调整)

后续候选让面板随 Windows 透明效果切换灰底。合成取证补充实色、恢复透出和独立 Acrylic 窗口，记录相同背景下的 RGB 样本。Windows 11 客户端实测待补。[合成用例与截图清单](rounded-surfaces-2026-11-20.md#面板连续圆角与桌面合成)

## 删除当前分组后的标签与卡片

macOS 收到新标签列表时先按身份保留仍存在的标签。选中项消失后，按删除前的索引选择原位置的标签。索引超出列表时选中新末尾。Windows 在菜单删除完成和重新读取本地列表时采用同一规则，剪贴板参与标签顺序。[macOS 选中规则](../../replica/Sources/Pasto/UI/ReplicaUIController.swift#L530) · [Windows 实现](../../windows/src/Pasto.Windows/PanelWindow.Groups.cs)

| 操作 | macOS 原生视图 | Windows 待取证 |
| --- | --- | --- |
| 选中中间标签 B | [B 的卡片](panel-reference-evidence-2026-11-26/macos/group-removal-before.png) | `group-removal-before.png` |
| 删除 B | [右邻 C 的卡片](panel-reference-evidence-2026-11-26/macos/group-removal-next.png) | `group-removal-next.png` |
| 删除末尾标签 C | [左邻 A 的卡片](panel-reference-evidence-2026-11-26/macos/group-removal-last.png) | `group-removal-last.png` |

macOS 离屏图显示选中胶囊和卡片，标签文字未被离屏捕获。用例同时核对原生状态中的分组 ID 和唯一卡片 ID。Windows 测试从右键菜单确认删除 B，从独立连接删除 C 后重新唤起，并验证最后一个分组消失时回到剪贴板、保留搜索及焦点。Windows 桌面截图待采集。[macOS 取证代码](panel-reference-evidence-2026-11-26/CaptureMacReferences.swift) · [Windows 烟测](../../windows/tests/Pasto.Windows.Tests/Program.cs)

## 标签和卡片拖放

macOS 的标签排序将源标签移到目标的原位置。Windows 的剪贴板和本地分组进入同一个可滚动标签区，目标显示选中胶囊同色的落点底色。松开后先移动当前标签控件，随后保存 SQLite 顺序。切换快捷键按新顺序循环。旧数据库保留当前默认排列，新加入的分组追加到末尾。[macOS 标签顺序](../../replica/Sources/Pasto/UI/OriginalPanelTabBar.swift#L199) · [Windows 标签拖放](../../windows/src/Pasto.Windows/PanelWindow.DragDrop.cs)

卡片拖到分组后更新同一记录的分组归属。拖到剪贴板则刷新时间并恢复到历史顶部，保留分组和原格式。Core 覆盖旧库、两个连接、排序、删除、恢复历史及重开。Windows 烟测准备实际落点和结果截图、选中状态及键盘顺序检查。[macOS 卡片落点](../../replica/Sources/PastoCore/ClipboardPersistence.swift#L691) · [Windows 数据写入](../../windows/src/Pasto.Core/ClipboardRepository.cs)

新版拖放从已经呈现的标签或卡片取一张位图，沿用按下时的抓取位置。卡片缩略图去掉选中描边，多选合成可见项。缩略图跟随指针，遵守屏幕共享设置，在放下或取消时关闭。Windows 标签区借用 macOS 卡片区的 30 点边缘范围，按靠近边缘的程度滚动。Windows 烟测加入缩略图、真实落点、固定指针下的边缘滚动与 Esc 取消。候选版实拍和拖动延迟待 Windows 执行。[macOS 拖动图像](../../replica/Sources/Pasto/UI/OriginalPinboardTabTitle.swift#L211) · [macOS 卡片区边缘计算](../../replica/Sources/Pasto/UI/ReplicaNativeCardCollection.swift#L698) · [Windows 分层窗口命中](https://learn.microsoft.com/en-us/windows/win32/winmsg/window-features#layered-windows) · [Windows 拖动缩略图实现](../../windows/src/Pasto.Windows/DragPreviewWindow.cs)

## 候选安装包

当前候选增加正文拼写检查及建议面板、离线翻译、查词、语音朗读与选区分享，已补齐正文右键选词和拷贝，支持滚到长文本末尾，已对齐文本预览页脚，补齐搜索失败与重试，显示已存链接名称和嵌入图片，在快贴后选中操作前的首张卡片，按住修饰键时显示卡片快捷提示，在数字和修饰键松开后快速回贴一次，直接回贴准备期间保留新复制的剪贴板内容，在重新打开时清退旧回贴，响应大图等待时的后发卡片操作，对齐文本样本、全文字符数和富文本卡片样式，补齐 RTF 正文和检索，立即注册快捷键并在后台保存设置，允许文件写回期间继续生成预览，在后台按顺序更新写回卡片的历史位置，将大图采集编码和写回解码移到后台，并在后台补齐来源图标，加入复制浮层与通用设置后台保存，补齐卡片右键菜单操作，包含面板高度归位动画与后台保存、暂停与继续浮层，并让采集暂停、隐私开关和忽略应用名单先在会话生效再后台保存，包含本报告的主面板修复、从卡片选区直接编辑、预览改名、分组、分享和新建富文本。应用和烟测已交叉编译。Windows 11 安装向导停在软件许可条款页，候选版桌面操作、逐项截图和实测耗时待采集。[当前 x64 候选安装包](../../windows/dist/Pasto-Windows-0.1.0-x64-Setup-tab-menu-snapshot-qa.exe) · [主面板四项候选包](../../windows/dist/Pasto-Windows-0.1.0-x64-Setup-panel-interactions-qa.exe)

已验证的安装包为 **Pasto-Windows-0.1.0-x64-Setup.exe**，对应 Windows Server 2025 上的 98 项烟测、安装、卸载、MCP 和原光标回贴日志。Windows 10／11 客户端、候选包性能及动画的同分辨率双端逐帧对照仍待测试。[已验证包的日志与性能数据](panel-wheel-2026-11-26.md)

## 从卡片直接键入搜索

macOS 1.0.8 隔离实例中，卡片获得焦点时按 0，搜索框出现并聚焦，输入值为 0。继续键入后，搜索框保持焦点、完整显示 0124。该次合成数据未命中，窗口截图工具返回空白。已保存的匹配结果图来自之前的搜索测试。[macOS 键入入口](../../replica/Sources/Pasto/UI/ReplicaPanelContentView.swift#L56) · [既有 macOS 搜索结果截图](interaction-evidence-2026-11-19/macos/04-search-match.png)

Windows 候选包 **Pasto-Windows-0.1.0-x64-Setup-search-qa.exe** 从卡片区接受已提交的文字，自动展开搜索并保留首段文字，随后输入焦点交给原搜索框。新增烟测通过 Windows 键盘输入队列送入一个前导空格和查询 **合成记录 0124**，检查查询值、焦点和匹配卡片，并在 Windows 上运行时保存截图。候选包通过交叉编译和 484 个文件解包逐项校验。Windows 运行、中文输入法首段组合以及键入过程截图待验收。[Windows 键入入口](../../windows/src/Pasto.Windows/PanelWindow.cs#L276) · [WPF 文本输入事件](https://learn.microsoft.com/en-us/dotnet/api/system.windows.uielement.previewtextinput?view=windowsdesktop-10.0)

## 按住修饰键双击，以纯文本回贴

macOS 在第二次按下鼠标时读取纯文本模式修饰键。Windows 候选包 **Pasto-Windows-0.1.0-x64-Setup-mouse-qa.exe** 同样在此时读取配置，默认使用 Shift。松开鼠标时确认命中同一卡片，随后将文本或链接以纯文本贴回原输入位置。[macOS 双击实现](../../replica/Sources/Pasto/UI/ReplicaNativeCardCollection.swift#L553) · [Windows 双击实现](../../windows/src/Pasto.Windows/PanelWindow.cs#L319)

跨进程测试在同一张卡片里同时写入文本和 RTF，分别双击和 Shift+双击。两次均核对原输入框焦点、光标两侧的文本和插入次数，并读取剪贴板的实际 RTF 格式。用例包含普通与纯文本回贴截图。候选包通过交叉编译和 484 个文件解包逐项校验。Windows 执行、字段格式、截图及耗时待取证。[测试实现](../../windows/tests/Pasto.Windows.Tests/PastePerformance.cs)

## 卡片右键菜单

### 本轮条目与分组对齐

用生产 SwiftUI 卡片在隔离进程中获取文本、图片和文件对应的原生 NSMenu。三种浮窗均为 177 点宽，文本与图片为 344 点高，文件为 368 点高。截图接口未返回菜单像素，图中 macOS 一侧使用实际读取的条目排版，Windows 一侧使用 11 月 19 日文本卡片实拍。[原生菜单读取记录](panel-reference-evidence-2026-11-26/macos/card-menu-native-actions.txt) · [Windows 旧包原图](interaction-evidence-2026-11-19/windows/card-menu.png)

![实际读取的 macOS 菜单条目与 Windows 旧版菜单实拍对照](panel-reference-evidence-2026-11-26/card-context-menu-comparison.png)

Windows 候选补齐编辑、复制图中文字、打开或定位文件、全选及取消全选，文件操作读取当前卡片的全部路径。已有的 Ctrl+O 继续按卡片打开首个文件。右键已选项保留选区，预览与编辑使用被点击项。分组子菜单展开时使用内存中的分组和选区摘要，显示色点和混合选中，创建分组及归类在同一个事务完成。Windows 测试机仍停在安装许可页，新菜单实拍和首帧耗时待采集。[菜单代码](../../windows/src/Pasto.Windows/PanelWindow.CardMenu.cs) · [Windows 桌面用例](../../windows/tests/Pasto.Windows.Tests/CardMenuEvidence.cs)

### 既有纯文本入口验证

较早的候选包 **Pasto-Windows-0.1.0-x64-Setup-menu-qa.exe** 按 macOS 的顺序提供「拷贝」「复制为纯文本」「粘贴」「以纯文本粘贴」。文本和链接有已存储的 Unicode 文本时启用两个纯文本入口。该轮 Windows 烟测用例包括系统右键输入、链接和图片菜单顺序、可用状态、动作派发及截图。[macOS 卡片菜单](../../replica/Sources/Pasto/UI/PanelViews.swift#L630) · [Windows 纯文本烟测](../../windows/tests/Pasto.Windows.Tests/Program.cs)

### 交互所需的数据读取

先确定当前页记录 ID，再读取摘要、来源图标和格式标记。菜单开启时直接使用这一标记。执行纯文本复制或粘贴时，按条目与格式的联合索引读取 Unicode 文本。

| 本机 Core 测试 | 原路径 | 候选路径 |
| --- | ---: | ---: |
| 一万条记录的 125 次混合搜索 P95 | 6.93 ms | 4.65 ms |
| 含 16 MiB RTF 的同一条记录，60 次加载 P95 | 2.602 ms | 0.058 ms |
| 同条记录读取的内容字节数 | 16,777,243 | 14 |

搜索在首次增加格式检查时测得 P95 8.68 毫秒，完成分页优化后为 4.65 毫秒。格式加载采用同一候选程序，交替读取整条记录及其中的纯文本。数据来自 Apple 芯片 macOS 26.2 的本次数据层测试。Core 共通过 166 项，Windows 界面出帧、回贴耗时和菜单截图待实测。[分页和格式查询](../../windows/src/Pasto.Core/ClipboardRepository.cs)

## 卡片键盘复制与回贴

macOS 的 ⌘C 复制原格式，⌘ 加配置的纯文本修饰键再按 C 可复制纯文本，卡片聚焦时 ⌘V 明确回贴原应用。Windows 候选包 **Pasto-Windows-0.1.0-x64-Setup-keyboard-qa.exe** 将这些命令映射到 Ctrl，纯文本模式默认是 Shift。Enter 继续遵循常规粘贴目标，搜索框的 Ctrl+V 仍向查询输入文本。原窗口、原输入控件及剪贴板序列检查继续适用。[macOS 复制快捷键](../../replica/Sources/PastoCore/OriginalCollectionShortcutActions.swift#L10) · [macOS 直接回贴](../../replica/Sources/Pasto/UI/ReplicaUIController.swift#L2182) · [Windows 键盘实现](../../windows/src/Pasto.Windows/PanelWindow.cs#L636)

Windows 烟测包含原格式复制、纯文本复制、卡片 Ctrl+V 与搜索框 Ctrl+V。跨进程用例把常规粘贴目标设为剪贴板，先确认 Enter 只复制，再确认卡片上的 Ctrl+V 在同一输入框的原光标处插入一次。这些用例已交叉编译，Windows 运行与截图待取证。[跨进程用例](../../windows/tests/Pasto.Windows.Tests/PastePerformance.cs#L14)

## 卡片上方的预览

Windows 候选版加入空格和卡片右键「预览」。弹层宽 390 点、高 316 点，与 macOS 预览的最小内容尺寸及标题、内容、页脚分区对照实现。左右键切换卡片时更新位置和内容，空格或 Esc 关闭，切换分组和收起面板时一同关闭。预览窗口对照主面板应用屏幕捕获可见性设置。[macOS 入口](../../replica/Sources/Pasto/UI/ReplicaUIController.swift#L1533) · [macOS 尺寸](../../replica/Sources/PastoCore/OriginalItemPreviewView.swift#L35) · [Windows 弹层](../../windows/src/Pasto.Windows/PanelWindow.Preview.cs)

预览通过联合索引读取该卡片所需格式，图片解码与本地文件读取在后台执行。文本和链接可选取，链接显示保存的地址。图片按最长边 768 像素解码，过大的图片显示无预览状态。单个可读的本地文本或常见图片显示文件内容，其余文件显示路径。富文本和网页渲染、内联编辑及独立预览窗口待对齐。

Windows 烟测包含真实空格和方向键输入、右键打开、预览位置、重复空格和 Esc 关闭，并计划截取链接、图片和本地文件三种状态。用例已交叉编译，实机对照图、隐私设置在屏幕捕获中的表现，以及预览响应时间仍待测量。[Windows 烟测](../../windows/tests/Pasto.Windows.Tests/Program.cs)

macOS 1.0.8 隔离实例的辅助功能树显示了选中的合成文本卡片。界面采集返回白图，右键无法命中该卡片，此次没有采集到展开的预览。Chrome 重新申请 Windows 云桌面时仍遇到 AppOnFly 试用额度限制。候选安装包和烟测已加入本地 Windows 测试光盘。[候选包校验](../../windows/VALIDATION.md#2026-11-26-卡片弹层预览候选包)

### 预览标题栏、富文本和大文本读取

后续候选版按 macOS 的位置在标题左侧加入圆形关闭按钮。关闭后恢复当前卡片的焦点。预览在面板滑入结束时重新对齐卡片，切到其他应用时一同收起。文本页脚显示字符数、词数和行数，图片页脚显示格式与原始像素尺寸，文件页脚显示路径或数量。富文本使用 Windows 原生只读控件保留 RTF 样式，损坏或超过 128 KiB 的 RTF 回退至已有纯文本或摘要。HTML 网页渲染、预览内编辑和独立窗口仍待对齐。[macOS 文本页脚](../../replica/Sources/PastoCore/OriginalPreviewFooter.swift#L12) · [Windows 弹层](../../windows/src/Pasto.Windows/PanelWindow.Preview.cs) · [WPF 富文本加载](https://learn.microsoft.com/en-us/dotnet/api/system.windows.documents.textrange.load?view=windowsdesktop-10.0)

16 MiB 的合成 Unicode 文本用同一条记录交替测试，每种读取方式预热后计 60 次。测试在 Apple 芯片 macOS 上运行，测量从发出本地仓库请求到取回字节。

| 读取方式 | 返回字节数 | P95 |
| --- | ---: | ---: |
| 读取整个 Unicode 文本 | 16,777,216 | 2.945 ms |
| 仅取预览开头 | 32,768 | 0.206 ms |

Core 168 项通过。Windows 烟测加入仅含 RTF 的记录、粗体属性、页脚统计、关闭按钮和焦点还原，并设置富文本预览的截图点。Windows 运行和同数据双端截图仍待补齐。[读取实现](../../windows/src/Pasto.Core/ClipboardRepository.cs) · [Windows 烟测](../../windows/tests/Pasto.Windows.Tests/Program.cs)

### 文本与链接的独立编辑窗口

在附着预览中点「编辑」或按 Ctrl+E，候选版在预览位置打开独立窗口，关闭原弹层并聚焦正文。编辑栏左侧是取消，中间是文本格式，右侧是保存。Ctrl+S 与 Esc 分别保存和取消。链接省略协议时自动补全 HTTPS，Windows 链接编辑支持 HTTP 和 HTTPS。预览与编辑窗口跟随屏幕捕获可见性设置。[macOS 编辑转场](../../replica/Sources/PastoCore/OriginalPreviewPopover.swift#L139) · [Windows 编辑窗口](../../windows/src/Pasto.Windows/CardEditorWindow.xaml)

保存后，同一 ID 的内容、剪贴板格式和搜索索引在一个事务内更新，复制日期、来源和分组保留。两条卡片编辑成同样的内容时分别保留。另一窗口保存或删除记录后，旧草稿保存会提示冲突。Core 用例覆盖以上路径及两个数据库连接之间的读取结果。[数据层实现](../../windows/src/Pasto.Core/ClipboardRepository.cs) · [Core 用例](../../windows/tests/Pasto.Core.Tests/Program.cs)

Windows 烟测含实际点击「编辑」、Esc 取消、Ctrl+S 保存及重新打开面板查看原卡片，准备采集编辑中、保存前后截图。链接窗口实操、原生焦点、同数据双端截图和出帧性能仍待验证。[Windows 烟测](../../windows/tests/Pasto.Windows.Tests/Program.cs)

### 将卡片预览拖成独立窗口

拖动预览标题栏的空白区域，移动超过系统拖拽阈值后，预览从原位置跟随鼠标变成独立窗口。主面板关闭后仍可查看。窗口移交已渲染的文本、图片或文件内容，并接续尚未完成的读取。独立窗口遵守屏幕共享可见性设置。[macOS 原生拖离入口](../../replica/Sources/PastoCore/OriginalPreviewPopover.swift#L100) · [Windows 拖离实现](../../windows/src/Pasto.Windows/PanelWindow.Preview.cs) · [WPF 原生窗口移动](https://raw.githubusercontent.com/dotnet/wpf/v10.0.15/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Window.cs#L199-L234)

从独立预览点击「编辑」或按 Ctrl+E，会在原窗口显示编辑栏并聚焦正文。取消后立即恢复已显示的预览。保存后按同一记录 ID 更新摘要和正文，保留原位置、分组与复制时间。颜色的侧边调色窗口继续跟随屏幕共享设置。编辑栏按 macOS 参考尺寸调整按钮高度、格式按钮间距和正文圆角。[macOS 窗口保留规则](../../replica/Sources/PastoCore/OriginalPreviewPopover.swift#L114) · [Windows 独立窗口](../../windows/src/Pasto.Windows/CardPreviewWindow.xaml.cs) · [Windows 编辑布局](../../windows/src/Pasto.Windows/CardEditorView.xaml)

macOS 用同一段合成富文本采集了五个原生离屏视图。编辑后先取消一次，再用新内容保存，核对同一个窗口、同一张卡和持久化正文。Windows 烟测包含实际鼠标和键盘输入，检查编辑、取消和保存后 HWND 保持一致，另测调色窗口的归属与关闭。用例分别记录拖拽阈值到独立窗口首帧，以及点击或快捷键到正文可输入帧。Windows 实际耗时与桌面截图待采集。[macOS 取证程序](panel-reference-evidence-2026-11-26/CaptureMacReferences.swift) · [Windows 烟测](../../windows/tests/Pasto.Windows.Tests/Program.cs)

| 对照状态 | macOS 原生视图 | Windows 计划输出 |
| --- | --- | --- |
| 锚定卡片的预览 | ![拖离前](panel-reference-evidence-2026-11-26/macos/card-preview-before-detach.png) | `card-preview-before-detach.png` |
| 独立查看 | ![独立预览](panel-reference-evidence-2026-11-26/macos/card-preview-detached.png) | `card-preview-detached.png` |
| 编辑 | ![编辑独立预览](panel-reference-evidence-2026-11-26/macos/card-preview-detached-edit.png) | `card-preview-detached-edit.png` |
| 取消后查看 | ![取消后恢复原正文](panel-reference-evidence-2026-11-26/macos/card-preview-detached-cancelled.png) | `card-preview-detached-cancelled.png` |
| 保存后查看 | ![保存后显示更新的正文](panel-reference-evidence-2026-11-26/macos/card-preview-detached-saved.png) | `card-preview-detached-saved.png` |

### 在预览中修改标题

macOS 点击标题或按 ⌘R 开始编辑。Windows 对应点击标题或按 Ctrl+R，Enter 或失焦保存。清空标题恢复内容类型名，Esc 或点关闭按钮取消当前改动并关闭预览。拖动标题栏空白处仍可脱离主面板。[macOS 标题编辑](../../replica/Sources/PastoCore/OriginalPreviewTitleLabel.swift#L145) · [Windows 标题编辑](../../windows/src/Pasto.Windows/PreviewTitleEditor.cs)

macOS 离屏取证调用原生标题控件的编辑、提交和取消入口，确认三条路径使用同一条记录且已存正文相同。Windows 先更新原卡片与预览标题，再异步保存，复用已渲染的正文。桌面烟测使用实际点击和快捷键，核对独立预览保留同一 HWND，并记录改名入口到编辑框可输入的第一帧。目前仅采集 macOS 图，Windows 对照图及响应时间待实测。[macOS 取证程序](panel-reference-evidence-2026-11-26/CaptureMacReferences.swift) · [Windows 烟测](../../windows/tests/Pasto.Windows.Tests/Program.cs)

| 对照状态 | macOS 原生视图 | Windows 计划输出 |
| --- | --- | --- |
| 附着预览编辑标题 | ![预览标题编辑](panel-reference-evidence-2026-11-26/macos/card-preview-title-edit.png) | `card-preview-title-edit.png` |
| 附着预览保存标题 | ![保存后的标题](panel-reference-evidence-2026-11-26/macos/card-preview-title-saved.png) | `card-preview-title-saved.png` |
| 独立预览清空标题 | ![恢复类型名](panel-reference-evidence-2026-11-26/macos/card-preview-title-detached-cleared.png) | `card-preview-title-detached-cleared.png` |

### 从预览归类或取消固定

预览标题栏用虚线圆表示未固定，归类后改为分组色的实心圆。分组菜单按标签顺序显示颜色和当前勾选，可选择分组、选择「创建 Pasto...」生成未命名分组，或取消固定。「创建 Pasto...」把分组与归属一并写入。有历史记录的卡片取消固定后仍可预览。仅分组中的卡片会删除，对应预览会关闭。[macOS 标题栏](../../replica/Sources/Pasto/UI/OriginalReplicaPreviewAdapter.swift#L587) · [Windows 分组菜单](../../windows/src/Pasto.Windows/PanelWindow.PreviewGroups.cs) · [Windows 数据写入](../../windows/src/Pasto.Core/ClipboardRepository.cs)

macOS 离屏用例用同一条富文本记录核对未固定、归类和取消固定。Windows 复用已加载的分组快照生成菜单，预览归类后复用正文。烟测涵盖附着与独立窗口、同组勾选、新建并归类、取消固定和仅分组卡片删除，记录点开菜单到第一帧的时间。Windows 实拍和耗时待采集。[macOS 取证程序](panel-reference-evidence-2026-11-26/CaptureMacReferences.swift) · [Windows 烟测](../../windows/tests/Pasto.Windows.Tests/Program.cs)

| 对照状态 | macOS 原生视图 | Windows 计划输出 |
| --- | --- | --- |
| 未固定 | ![预览虚线分组标记](panel-reference-evidence-2026-11-26/macos/card-preview-group-unpinned.png) | `card-preview-group-unpinned.png` |
| 归类后 | ![预览分组色标记](panel-reference-evidence-2026-11-26/macos/card-preview-group-pinned.png) | `card-preview-group-pinned.png` |
| 分组菜单 | 原生菜单由标题栏按钮打开 | `card-preview-group-menu.png`、`card-preview-group-detached-menu.png` |

### 从预览打开系统分享

两端在预览标题栏的分组与编辑按钮之间显示分享图标。Windows 使用 `IDataTransferManagerInterop` 绑定主面板或独立预览，按当前平台显示系统分享面板。系统请求数据后才读取完整文本、网址或 PNG。文件在后台检查路径，保留本地文件和目录顺序，文件不可访问时禁用按钮。Windows 沿用本地文件预览的路径限制，网络卷、重解析路径和离线文件不会进入分享数据包。[macOS 内容来源](../../replica/Sources/PastoCore/OriginalPreviewSharing.swift) · [微软桌面应用分享接口](https://learn.microsoft.com/en-us/windows/apps/develop/windows-integration/integrate-sharesheet-send#implement-share-for-desktop-apps) · [Windows 内容准备](../../windows/src/Pasto.Windows/PreviewShareContent.cs)

macOS 原生离屏用例验证文本、颜色、链接、图片和本地文件的内容投影，并确认缺失文件与只有 RTF 的记录不可分享。Windows 编译的桌面用例通过 `DataPackage` 验证长文本、网址、原始 PNG 字节、文件目录顺序和剪贴板序列。单独的客户端用例用实际鼠标打开独立预览的系统分享，记录原生前台出现耗时并用 Esc 取消。Windows 原生界面实拍、附着预览焦点和系统目标列表待实测。[macOS 取证程序](panel-reference-evidence-2026-11-26/CaptureMacReferences.swift) · [Windows 分享用例](../../windows/tests/Pasto.Windows.Tests/PreviewSharing.cs)

| 对照状态 | macOS 原生视图 | Windows 计划输出 |
| --- | --- | --- |
| 可分享的文本预览 | ![macOS 预览分享图标](panel-reference-evidence-2026-11-26/macos/card-preview-share-enabled.png) | `card-preview-share-enabled.png` |
| 系统面板与取消 | 系统分享提供程序取决于本机 | `card-preview-share-system-sheet.png`、`card-preview-share-cancelled.png` |

### 新建富文本卡片

macOS 使用 ⌘N，Windows 使用 Ctrl+N，也可从更多菜单或托盘打开新建。窗口为 500 × 360 点，打开时正文可输入。使用原生参考图采样的灰底、计数文字及创建按钮颜色，保留粗体、斜体、下划线与删除线。按 Ctrl+S 或点击「创建」后保存 Unicode 文本与 RTF，标题取前 80 个完整字符。卡片进入历史，如果当时选中本地分组，也归入该组。Esc 丢弃草稿。[macOS 新建窗口及菜单](../../replica/Sources/Pasto/UI/ReplicaUIController.swift#L1751) · [macOS 富文本保存](../../replica/Sources/Pasto/UI/AuxiliaryViews.swift#L104) · [Windows 编辑视图](../../windows/src/Pasto.Windows/CardEditorView.xaml.cs)

macOS 离屏取证用同一份合成文本检查空白、粗体输入和实际保存快捷键。保存后验证分组、历史与 RTF，并采集结果。Windows 烟测含键盘新建、菜单新建、取消不落库、实际格式键和回到分组查看，另记录按键到正文可输入的第一帧。Core 验证 Unicode 标题边界、原始格式、重复内容和分组失效回滚。Windows 桌面截图和首帧数据待采集。[macOS 取证程序](panel-reference-evidence-2026-11-26/CaptureMacReferences.swift) · [Windows 烟测](../../windows/tests/Pasto.Windows.Tests/Program.cs)

| 对照状态 | macOS 原生视图 | Windows 计划输出 |
| --- | --- | --- |
| 空白新建 | ![macOS 空白编辑窗](panel-reference-evidence-2026-11-26/macos/new-text-editor-empty.png) | `new-text-editor-empty.png` |
| 输入粗体后 | ![macOS 可创建的草稿](panel-reference-evidence-2026-11-26/macos/new-text-editor-ready.png) | `new-text-editor-ready.png` |
| 分组里的新卡片 | ![macOS 创建后的卡片](panel-reference-evidence-2026-11-26/macos/new-text-editor-created.png) | `new-text-editor-created.png` |

### 从选区直接编辑卡片

卡片区聚焦时，macOS 用 ⌘E，Windows 用 Ctrl+E。多选会依选区顺序为可编辑的文本、链接、图片或颜色打开独立窗口。仅选文件时保留选区并发出系统提示音。Windows 窗口围绕面板所在显示器的工作区中心按 30 点错开，并限制在工作区边界内。[macOS 选区遍历及窗口定位](../../replica/Sources/Pasto/UI/ReplicaUIController.swift#L1607) · [Windows 选区编辑](../../windows/src/Pasto.Windows/PanelWindow.Preview.cs)

各窗口异步读取自己的正文。Windows 在打开多个窗口时让出调度，后台编辑器完成加载后保留当前窗口的焦点。再次编辑同一选区会聚焦已有草稿。每个窗口独立保存或取消。macOS 离屏用例以两张文本卡和一张文件卡制作参考，并调用原生编辑控件验证一张保存、另一张取消。Windows 桌面用例另核对文件单选、选区顺序、焦点、窗口复用及首次可输入帧。Windows 截图与性能数据待采集。[macOS 取证程序](panel-reference-evidence-2026-11-26/CaptureMacReferences.swift) · [Windows 烟测](../../windows/tests/Pasto.Windows.Tests/Program.cs)

| 对照状态 | macOS 原生视图 | Windows 计划输出 |
| --- | --- | --- |
| 仅选择文件 | ![文件单选](panel-reference-evidence-2026-11-26/macos/card-selection-editor-file-only.png) | `card-selection-editor-file-only.png` |
| 文本与文件混合选区 | ![混合选区](panel-reference-evidence-2026-11-26/macos/card-selection-editor-mixed-selection.png) | `card-selection-editor-mixed-selection.png` |
| 第一个原生编辑窗 | ![第一个文本编辑窗](panel-reference-evidence-2026-11-26/macos/card-selection-editor-first.png) | `card-selection-editor-first.png` |
| 最后一个原生编辑窗 | ![最后一个文本编辑窗](panel-reference-evidence-2026-11-26/macos/card-selection-editor-last.png) | `card-selection-editor-last.png` |

### 图片预览旋转

进入图片编辑后，标题栏显示左转和右转，页脚显示像素尺寸。点击按钮或按 Ctrl+L、Ctrl+R 旋转 90 度。Ctrl+Z 撤销，Ctrl+Shift+Z 或 Ctrl+Y 重做，回到原方向时禁用保存。透明区域沿用预览棋盘格。[macOS 图片编辑](../../replica/Sources/Pasto/UI/ReplicaImagePreviewContent.swift) · [Windows 图片编辑](../../windows/src/Pasto.Windows/CardEditorView.Image.cs)

旋转即时改变已加载预览的显示方向，保存时在后台读取原图并变换像素，再更新原卡片的 PNG、缩略图和搜索文本。存储版本核对阻止旧草稿覆盖已修改或删除的记录。取消后原始 PNG 保持原样。[WPF 位图旋转](https://learn.microsoft.com/en-us/dotnet/api/system.windows.media.imaging.transformedbitmap?view=windowsdesktop-10.0) · [图片写入](../../windows/src/Pasto.Core/ClipboardRepository.ImageEdit.cs)

macOS 原生离屏用例和 Windows 烟测使用相同的 120 × 80 透明图案。macOS 已验证撤销、重做、取消和保存，并采集七张状态图。Windows 用例检查点击至旋转首帧、保存后的像素位置、尺寸和剪贴板位图。Windows 桌面执行和截图待采集。[macOS 取证程序](panel-reference-evidence-2026-11-26/CaptureMacReferences.swift) · [Windows 烟测](../../windows/tests/Pasto.Windows.Tests/Program.cs)

| 状态 | macOS 原生视图 | Windows 计划输出 |
| --- | --- | --- |
| 打开预览 | ![原始图](panel-reference-evidence-2026-11-26/macos/image-preview-rotation-original.png) | `image-preview-rotation-original.png` |
| 编辑栏 | ![旋转工具](panel-reference-evidence-2026-11-26/macos/image-preview-rotation-tools.png) | `image-preview-rotation-tools.png` |
| 向左旋转 | ![左转后](panel-reference-evidence-2026-11-26/macos/image-preview-rotation-left.png) | `image-preview-rotation-left.png` |
| 向右旋转 | ![右转后](panel-reference-evidence-2026-11-26/macos/image-preview-rotation-right.png) | `image-preview-rotation-right.png` |
| 撤销 | ![撤销后](panel-reference-evidence-2026-11-26/macos/image-preview-rotation-undo.png) | `image-preview-rotation-undo.png` |
| 取消 | ![取消后](panel-reference-evidence-2026-11-26/macos/image-preview-rotation-cancelled.png) | `image-preview-rotation-cancelled.png` |
| 保存 | ![已保存图](panel-reference-evidence-2026-11-26/macos/image-preview-rotation-saved.png) | `image-preview-rotation-saved.png` |

### 图片预览缩放和平移

macOS 对照使用 380 × 240 点画布。120 × 80 的透明小图按原尺寸居中，960 × 600 大图缩小后完整显示。Windows 在预览和编辑中使用同一个绘制控件，Ctrl+滚轮或触屏双指捏合围绕指针或接触点缩放。图片超出画布后可拖动或滚动查看，Shift+滚轮水平移动。缩小至初始比例时重新居中。[macOS 缩放与裁剪](../../replica/Sources/Pasto/UI/OriginalImageTextSelection.swift) · [Windows 交互控件](../../windows/src/Pasto.Windows/ImagePreviewCanvas.cs) · [WPF 触摸操作](https://learn.microsoft.com/en-us/dotnet/desktop/wpf/advanced/input-overview#manipulation-events)

初次打开先解码最长边为 768 像素的预览。放大到当前位图采样不足时才后台解码原图，提升细节时延用同一个画布和缩放位置。六项新增 Core 检查覆盖初始尺寸、缩放上限、指针锚点、平移边界及旋转后的适配。Windows 烟测记录滚轮至首帧，核对高分辨率替换、拖动及复位。本版 Windows 桌面截图、耗时和触屏实际捏合仍待验收。[画布几何](../../windows/src/Pasto.Core/ImagePreviewViewport.cs) · [Windows 烟测](../../windows/tests/Pasto.Windows.Tests/Program.cs)

macOS 原生视图通过 AppKit 放大至初始比例的 2.0736 倍，平移后缩回初始比例，恢复完整的 380 × 240 点视口。Windows 烟测使用同尺寸图案和对应倍数。[macOS 取证程序](panel-reference-evidence-2026-11-26/CaptureMacReferences.swift)

| 状态 | macOS 原生视图 | Windows 计划输出 |
| --- | --- | --- |
| 小图居中 | ![120 × 80 小图](panel-reference-evidence-2026-11-26/macos/image-zoom-small.png) | `image-preview-rotation-original.png` |
| 大图完整显示 | ![大图初始化](panel-reference-evidence-2026-11-26/macos/image-zoom-initial.png) | `image-zoom-initial.png` |
| 放大 | ![放大后](panel-reference-evidence-2026-11-26/macos/image-zoom-in.png) | `image-zoom-in.png` |
| 平移 | ![平移后](panel-reference-evidence-2026-11-26/macos/image-zoom-pan.png) | `image-zoom-pan.png` |
| 缩回 | ![恢复初始比例](panel-reference-evidence-2026-11-26/macos/image-zoom-reset.png) | `image-zoom-reset.png` |

### 选取与复制图中文字

在图片预览中后台识别英文、简体中文和繁体中文。识别成功后，右下角显示文字入口。直接拖动可按词选取，按 Ctrl+C 或右键「复制文本」写入剪贴板。当前选区随图片缩放和平移，旋转编辑继续使用原编辑交互。切换图片或关闭预览会取消旧识别，最近的识别结果可在同次运行中复用。[Windows 画布交互](../../windows/src/Pasto.Windows/ImagePreviewCanvas.Text.cs) · [后台识别实现](../../windows/src/Pasto.Windows/ImageTextRecognition.cs)

候选安装包随附经 SHA-256 校验的 Tesseract 5.5.3 Windows 组件和三种语言模型。识别通过进程管道读取本地图像。macOS 参考使用 VisionKit。两端的识别引擎和语言覆盖不同，电话、地址等数据操作仍待对齐。[组件来源](https://github.com/UB-Mannheim/tesseract/wiki) · [Apple Live Text](https://developer.apple.com/documentation/visionkit/enabling-live-text-interactions-with-images)

macOS 同一合成图识别出「PASTO OCR TEST」和「剪贴板图中文字」，选取 `PASTO` 后放大仍保留选区。本机另用 WebAssembly 版 Tesseract 及相同模型复验合成图，英文一致，中文返回繁体字形「剪貼板圖中文字」。Windows 原生引擎已打包。桌面烟测包含安装依赖、实际识别、拖选、缩放后选词及剪贴板验证，识别首帧时间和 Windows 截图仍待采集。[macOS 取证程序](panel-reference-evidence-2026-11-26/CaptureMacReferences.swift) · [Windows 烟测](../../windows/tests/Pasto.Windows.Tests/Program.cs)

| 状态 | macOS 原生视图 | Windows 计划输出 |
| --- | --- | --- |
| 已识别 | ![识别成功](panel-reference-evidence-2026-11-26/macos/image-text-recognition.png) | `image-text-recognition.png` |
| 选取单词 | ![选取 PASTO](panel-reference-evidence-2026-11-26/macos/image-text-selection.png) | `image-text-selection.png` |
| 放大后保留选区 | ![缩放后文字选区](panel-reference-evidence-2026-11-26/macos/image-text-zoom-selection.png) | `image-text-word-snap-zoom.png` |

#### 单词边界与连贯高亮

在同一张合成图上，向 macOS 原生 VisionKit 请求单词 `PASTO` 中的 `AST`，实际选区为整词 `PASTO`。两种请求的截图逐字节相同，放大后仍保留整词。Windows 候选版同样将词内部的拖动起点和终点吸附到整词边界。[macOS 取证程序](panel-reference-evidence-2026-11-26/CaptureMacReferences.swift) · [Apple 选区 API](https://developer.apple.com/documentation/visionkit/imageanalysisoverlayview/selectedranges)

Windows 改为从一次 OCR 的 hOCR 输出读取字符坐标，再用于整词命中。合成图里，先前一个中文框延伸到了后续字符区。新版按相邻字符的左边界裁正重叠，跨词选区用连续高亮显示。位置计算随画布缩放和移动，文字结果留在内存中复用。Windows 烟测含单词内部拖选、缩放和 Ctrl+C，桌面运行及截图待补。[Tesseract 字符框](https://tesseract-ocr.github.io/tessapi/5.x/a00062_source.html) · [Windows 识别框与选区](../../windows/src/Pasto.Core/ImageTextLayout.cs) · [Windows 烟测](../../windows/tests/Pasto.Windows.Tests/Program.cs)

| 状态 | macOS 原生视图 | Windows 计划输出 |
| --- | --- | --- |
| 请求单词内部范围 | ![选区吸附到 PASTO](panel-reference-evidence-2026-11-26/macos/image-text-word-snap.png) | `image-text-word-snap.png` |
| 放大后 | ![放大后保留整词](panel-reference-evidence-2026-11-26/macos/image-text-word-snap-zoom.png) | `image-text-word-snap-zoom.png` |

#### 图片中的网页地址和邮箱

macOS 原生 VisionKit 在同一张合成图上确认了网址和邮箱两处检测区域，并完整选中 `https://example.com/pasto` 与 `pasto@example.com`。Windows 候选版利用 OCR 输出的字框定位。悬停在目标文字上显示操作箭头，右键也可打开菜单。菜单提供「打开链接」或「撰写邮件」及「复制文本」。[Apple 图片文字操作](https://support.apple.com/en-asia/guide/preview/prvw625a5b2c/mac) · [候选版检测与菜单](../../windows/src/Pasto.Windows/ImagePreviewCanvas.Text.cs)

目标在后台识别时同步解析，悬停和点击使用已缓存的目标。Windows 仅在用户选择菜单项后调用现有系统打开入口。网页目标使用 HTTP 或 HTTPS，邮箱目标使用收件人地址。用合成图的 Tesseract hOCR 样本测试后，解析得到与图中一致的网址和邮箱。Windows 桌面烟测会捕获菜单派发参数，实际窗口、菜单样式和响应耗时待桌面复验。[目标解析](../../windows/src/Pasto.Core/ImageTextTarget.cs) · [macOS 取证程序](panel-reference-evidence-2026-11-26/CaptureMacReferences.swift) · [Windows 烟测](../../windows/tests/Pasto.Windows.Tests/Program.cs)

| 目标 | macOS 选区 | Windows 计划输出 |
| --- | --- | --- |
| 网页地址 | ![完整网址](panel-reference-evidence-2026-11-26/macos/image-links-url.png) | `image-links-hover.png`、`image-links-url-menu.png` |
| 邮箱 | ![完整邮箱](panel-reference-evidence-2026-11-26/macos/image-links-email.png) | `image-links-email-menu.png` |

## Pasto Stack

macOS 的浮层宽 264 点，标题栏高 32 点，圆角 10 点。空态占一行，每行高 44 点，最多显示十行。浮层靠显示器工作区右上角，不主动抢占输入焦点。候选版按这些尺寸实现 Windows 窗口，标题可拖动，超出十行可滚动。Windows 使用透明灰底与系统类别图标，macOS 使用系统材质与本机类别图标。[macOS 浮层与队列源码](../../replica/Sources/Pasto/UI/AuxiliaryViews.swift#L202) · [Windows 浮层](../../windows/src/Pasto.Windows/StackWindow.xaml)

新采集项目默认插入顶部。反转会反转当前队列，之后的内容追加到底部，顺序偏好随设置保存。行菜单顺序为复制、粘贴、预览、移除。粘贴时重新识别原应用与焦点，指令成功发送后消耗该行。待复验项包括窗口位置、反转偏好、真实回贴和同内容截图。[macOS 队列控制器](../../replica/Sources/Pasto/UI/ReplicaUIController.swift#L787) · [Windows 调用链](../../windows/src/Pasto.Windows/AppController.cs#L197)

旧版在 Windows Server 2025 已采集基础队列。候选版的烟测通过系统鼠标打开行菜单，确认操作作用于点击的行，并检查打开浮层及点击反转前后的编辑焦点。已编译，Windows 截图待采集。[旧版 Windows 队列截图](settings-shortcuts-mcp-evidence-2026-11-23/settings-stack-queue.png) · [新烟测源码](../../windows/tests/Pasto.Windows.Tests/Program.cs)

macOS 在队列有项目时用 Cmd+V 粘贴队首。Windows 将这一操作映射为 Ctrl+V，在 V 松开时把捕获的目标交给 UI 线程。独立键盘线程仅处理外部应用的目标组合，并通过输入标记放行 Pasto 发送的粘贴键。空队列或焦点位于 Pasto 自身时放行普通粘贴。按住 Ctrl 可以使用当前修饰键继续发出粘贴。[macOS 键盘入口](../../replica/Sources/Pasto/AppMain.swift#L169) · [Win32 键盘回调](https://learn.microsoft.com/en-us/windows/win32/winmsg/lowlevelkeyboardproc) · [Windows 快捷键实现](../../windows/src/Pasto.Windows/StackPasteShortcut.cs)

新的独立进程测试用两条真实剪贴板采集触发队列，核对粘贴顺序、原光标、保留按住的 Ctrl、换焦点时取消、本次只写入一次及关闭后的普通粘贴，记录输入框变化延迟和前后截图。候选版 Windows 执行待验收。[回贴取证源码](../../windows/tests/Pasto.Windows.Tests/StackPastePerformance.cs)

Stack 行菜单的「预览」为对应记录打开独立窗口，同一记录再次预览会复用窗口。与主面板共用纯文本、RTF、链接、图片和文件的读取及显示逻辑。关闭窗口会取消读取，屏幕共享隐私设置同时应用到独立窗口。文本与链接可以从预览进入现有编辑器。[macOS 预览路由](../../replica/Sources/Pasto/UI/ReplicaUIController.swift#L1560) · [Windows 预览路由](../../windows/src/Pasto.Windows/PanelWindow.Preview.cs)

macOS Stack 的插入和队首消费动画为 150 毫秒。Windows 启用动画时，在下一帧完成布局后计算可见行的新位置，再对受影响的行应用 150 毫秒位移动画。读取和队列更新无需等动画结束。烟测新增真实鼠标打开链接预览、窗口复用和中间帧截图。五工程已交叉编译，实际取帧待 Windows 运行。[macOS Stack 表格](../../replica/Sources/PastoCore/OriginalStackTableController.swift#L90) · [WPF 出帧事件](https://learn.microsoft.com/en-us/dotnet/desktop/wpf/graphics-multimedia/how-to-render-on-a-per-frame-interval-using-compositiontarget) · [Windows 可见行实现](../../windows/src/Pasto.Windows/StackWindow.cs)

## 本地 Windows 测试环境

Windows 11 ARM64 安装镜像通过 SHA-256 校验，Chrome 已连接隔离虚拟机并打开安装向导。安装程序首次检查要求 Secure Boot，虚拟机随后切换到校验通过的 Debian AAVMF 固件及预置 Microsoft 密钥的变量模板。测试盘包含编辑候选包、旧版基线、独立编辑控件的回贴取证和逐项运行日志。该环境可用于 ARM64 上的 x64 应用兼容性和交互核对。原生 Windows 10／11 x64 的性能和兼容性仍需对应环境验收。[Debian 固件及校验值](https://packages.debian.org/trixie/all/qemu-efi-aarch64/download)

安装向导通过硬件检查后进入 Microsoft 软件许可条款页。Chrome 会话已交给用户审阅条款，Pasto 安装和桌面用例等待交还控制。

## 回贴焦点交接与分段计时

原输入控件就绪时直接继续回贴。需要等待时复用 Windows 前台和控件焦点事件，在事件到达时重新核对目标。仍定期检查未发出事件的目标控件。发送粘贴快捷键前再次核对原窗口、焦点、按键状态和剪贴板序列。[Windows 焦点检查实现](../../windows/src/Pasto.Windows/AppController.cs) · [Win32 焦点事件](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-setwineventhook)

100 次双击基准另外记录鼠标第二次松开至原窗口激活，以及窗口激活至文字插入。只统计成功观察到且顺序正确的激活事件，报告会分别给出样本数和 P95。同一测试盘包含焦点改动前的编辑候选包和焦点优化包，供同环境对照。Windows 运行结果、截图和耗时待采集。[分段计时代码](../../windows/tests/Pasto.Windows.Tests/PastePerformance.cs)

## 主面板多选与批量操作

Windows 用 Ctrl 增选，对应 macOS 的 Command。Shift 点击或 Shift+方向键按锚点方向选择连续卡片，右键已选项保留整组选区。Ctrl+A 加载并选中当前查询的所有页，复制和回贴会等待全选完成。Ctrl+Shift+A 清除选择。点击未选中的卡片立即切换到该卡。无修饰键点击多选中的已选正文先保留多选，约 450 毫秒后按原卡片恢复单选。按住移动会保留可拖动的选区。双击继续使用实际命中的卡片。[macOS 选择模型](../../replica/Sources/PastoCore/OriginalOrderedSelection.swift) · [Windows 选择模型](../../windows/src/Pasto.Windows/PanelWindow.Selection.cs)

批量拖回剪贴板按选择顺序放到历史顶部，并保留原分组。移到分组使用一次数据库事务。合并文本和链接时按选择顺序换行。普通复制保留可解析的 RTF，纯文本只读取 Unicode。多个文件路径可合并。Windows 标准剪贴板的位图格式只能携带一张位图，多张位图或文件与位图混合可通过 Stack 按选择顺序逐项粘贴。[macOS 合并规则](../../replica/Sources/PastoCore/OriginalPasteboardRestore.swift) · [Windows 剪贴板格式](../../windows/src/Pasto.Windows/ClipboardSelectionFormats.cs) · [批量归类事务](../../windows/src/Pasto.Core/ClipboardRepository.cs)

本机 Core 回归 191 项通过。另用一万条合成记录在 Apple 芯片 macOS 测得 Core 查询 P95 6.46 毫秒，最大 7.86 毫秒。Windows 烟测已加入反向选区、右键保留选区、跨页全选和合并 RTF 的检查，新增选区与菜单截图点。新版 Windows 截图、批量实贴及输入到界面反馈的延迟等待 Windows 桌面运行。[Windows 烟测](../../windows/tests/Pasto.Windows.Tests/Program.cs)

## 分组内卡片排序

macOS 在未搜索的本地分组内，按目标卡片的左右半区放到前面或后面。Windows 接入同样的左右半区规则和卡片区边缘滚动，小范围留白可从两侧解析到相邻卡片。多选块保留组内原相对顺序。拖动的卡片都已载入时先更新列表再保存，失败时恢复原序。剪贴板历史继续使用原顺序和复制时间。[macOS 落点实现](../../replica/Sources/Pasto/UI/ReplicaNativeCardCollection.swift) · [Windows 落点实现](../../windows/src/Pasto.Windows/PanelWindow.DragDrop.cs)

在一万条合成卡片的同组对照中，候选只写实际变位的记录，相邻重排 Core P95 从 17.60 降到 8.22 毫秒。首项移到末尾时，前后两版 Core P95 均约 18 毫秒。Windows 烟测会真实拖到卡片间隙和首尾留白，检查结果顺序、选择与截图。候选桌面取证仍待运行。[三种落点对照与基准](panel-response-2026-11-26.md#组内拖动落点与排序写入) · [Windows 烟测](../../windows/tests/Pasto.Windows.Tests/Program.cs)

## 跨应用拖放

macOS 通过拖放会话将卡片内容提供给外部目标。Windows 通过 WPF 和 OLE 提供已保存的 Unicode 文本、RTF、HTML、位图和文件路径。按住纯文本修饰键时，文本和链接只提供 Unicode 文本。格式查询直接使用列表中的格式标记。光标离开面板后在独立线程准备正文，内部分组拖放继续使用现有标记。系统剪贴板不参与传输。[macOS 拖放入口](../../replica/Sources/Pasto/UI/ReplicaNativeCardCollection.swift) · [Windows 拖放数据](../../windows/src/Pasto.Windows/ClipboardDragData.cs) · [WPF IDataObject](https://learn.microsoft.com/en-us/dotnet/api/system.windows.idataobject?view=windowsdesktop-10.0)

Windows 烟测包含独立进程的 OLE 接收窗口，使用真实鼠标分别拖出超过卡片摘要长度的富文本、纯文本、文件路径和 2×2 位图。每次记录鼠标松开到接收到数据的耗时并保留接收画面。对应的双端截图与时间仍待桌面运行。[跨进程接收用例](../../windows/tests/Pasto.Windows.Tests/ExternalDrop.cs)

## 反向多选、分组排序与搜索参考图

以下八张是当前 macOS 源码构建的原生窗口截图，均为 2560 × 332 像素。AppKit 测试进程使用临时历史和具名私有剪贴板，从原生选择、排序和搜索入口驱动状态，捕获前后核对前台应用未变化。排序截图展示实际面板的结果状态，未包含物理鼠标或拖动中间帧。Windows 用例拍摄相应状态，分组排序统一使用 A、B、C 三条内容，实际窗口宽度随 Windows 桌面而定。[macOS 取证脚本](panel-reference-evidence-2026-11-26/capture-macos.sh) · [Windows 输入用例](../../windows/tests/Pasto.Windows.Tests/Program.cs)

| 状态 | macOS 原图 | Windows 截图名 |
| --- | --- | --- |
| 从文件卡反向选到图片卡 | [三张卡片选中](panel-reference-evidence-2026-11-26/macos/cards-multi-selection-reverse.png) | `cards-multi-selection-reverse.png` |
| 分组排序前选中 C | [A、B、C](panel-reference-evidence-2026-11-26/macos/group-card-order-before.png) | `group-card-order-before.png` |
| 把 C 放到 A 前面 | [C、A、B](panel-reference-evidence-2026-11-26/macos/group-card-order-after.png) | `group-card-order-after.png` |
| 把 C 放回 B 后面 | [A、B、C](panel-reference-evidence-2026-11-26/macos/group-card-order-restored.png) | `group-card-order-restored.png` |
| 搜索「合成记录 0124」 | [单条命中](panel-reference-evidence-2026-11-26/macos/search.png) | `search.png` |
| 搜索「不存在的合成记录」 | [无结果](panel-reference-evidence-2026-11-26/macos/empty.png) | `empty.png` |
| 选中卡片后放宽再收窄搜索 | [保留选区与失焦灰框](panel-reference-evidence-2026-11-26/macos/search-selection-retained.png) | `search-selection-retained.png` |
| 从无结果改回「合成记录 0124」 | [重新命中且选区为空](panel-reference-evidence-2026-11-26/macos/search-selection-empty-return.png) | `search-selection-empty-return.png` |

macOS 原生用例核对了普通查询更新时保留仍命中的记录，以及空选区调用回贴入口不会派发粘贴。已有结果但暂无选区时，Windows 可点击卡片或从搜索框按 ↓ 选择，再按 Enter。表中的 Windows 文件名是待运行的产物。[macOS 选区模型](../../replica/Sources/Pasto/UI/ReplicaUIController.swift) · [Windows 选区更新](../../windows/src/Pasto.Windows/PanelWindow.cs)

### 跨页保留与完整集合重置

选择中的记录从首屏落到后续页时，Windows 仍可按 Enter 回贴。按 ↓ 时加载必要的页并定位选中的记录。判断完整结果变化时，读取 ID 和次序，无需读取各卡片的内容文件。插入、删除和移动合计超过 300 项时按 macOS 规则重置到首项。已知一侧结果较少时，只读取足够判断阈值的另一侧 ID。[macOS 差异阈值](../../replica/Sources/PastoCore/OriginalCollectionSnapshot.swift) · [Windows 数据实现](../../windows/src/Pasto.Core/ClipboardRepository.Selection.cs) · [键盘及分页选区实现](../../windows/src/Pasto.Windows/PanelWindow.Selection.cs)

253 项 Core 检查通过，覆盖 300／301 次移动的边界以及后续页仍匹配的记录。Apple 芯片 macOS 上使用一万条合成记录，每条路径采样 25 次。首屏查询加完整选区比较的 P95 分别为 21.53 毫秒（两个查询各匹配一万条）和 6.18 毫秒（一万条收窄到一条）。Windows 实际回贴、选框出现与出帧时间等待桌面运行。[基准及断言](../../windows/tests/Pasto.Core.Tests/Program.cs) · [Windows 烟测](../../windows/tests/Pasto.Windows.Tests/Program.cs)

macOS 原生用例先搜索并选中「合成记录 0062」，再放宽到「合成记录」，确认第 63 项仍被选中。最后用原生卡片集合入口定位该项。此次离屏窗口合成捕获不可用，补录的是 3024 × 664 像素的 AppKit 视图图像，用于对照卡片排列和选框。窗口玻璃底色留给桌面截图对比。Windows 用例使用同一记录与搜索词，分别取未定位和定位后状态。[macOS 跨页定位视图](panel-reference-evidence-2026-11-26/macos/search-selection-cross-page-view.png)

## 键盘跳转到首尾

macOS 使用 ⌘+↑ / ↓ 跳到完整结果的首尾。Windows 将此动作映射为 Home / End 和 Ctrl+↑ / ↓。同时按 Shift 从选区锚点向目标扩展，复制时保留这个方向。Ctrl+A 和跨页扩展按需读取完整的有序摘要，卡片沿用虚拟化渲染。全选调用 WPF 的批量选择入口。[macOS 卡片导航](../../replica/Sources/Pasto/UI/OriginalCollectionNavigation.swift) · [Windows 键盘选区](../../windows/src/Pasto.Windows/PanelWindow.Selection.cs) · [WPF 全选实现](https://raw.githubusercontent.com/dotnet/wpf/v10.0.15/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/Primitives/Selector.cs)

279 项 Core 检查通过。数据层在 Apple 芯片 macOS 上读取一万条匹配记录的完整摘要，25 次采样 P95 为 23.11 毫秒。用例核对了整批读取和逐页读取的结果顺序。新增 Windows 烟测使用系统键盘输入，检查首尾跳转、反向复制、跨页全选，记录按键到 WPF 渲染回调中出现对应选区的耗时并截图。当前完成交叉编译，Windows 桌面的耗时、运行结果及截图待实测。[数据层基准](../../windows/tests/Pasto.Core.Tests/Program.cs) · [Windows 烟测](../../windows/tests/Pasto.Windows.Tests/Program.cs)

macOS AppKit 用例验证末尾卡片和从末尾向首项扩展后的顺序，并采集了 3024 × 664 像素的视图图像。两端合成历史的条数不同。玻璃底色仍需桌面环境取证。

| 状态 | macOS 视图 | Windows 计划输出 |
| --- | --- | --- |
| 选中并滚动到历史末项 | [末项](panel-reference-evidence-2026-11-26/macos/cards-end-of-history-view.png) | `cards-end-of-history.png` |
| 从末项反向扩展到首项 | [反向范围](panel-reference-evidence-2026-11-26/macos/cards-shift-home-from-end-view.png) | `cards-shift-home-from-end.png` |

[Windows x64 候选安装包](../../windows/dist/Pasto-Windows-0.1.0-x64-Setup-keyboard-boundary-qa.exe) · [构建与安装包校验](../../windows/VALIDATION.md#2026-11-26-键盘跨页候选包)

### 单项末尾跳转

Windows 新候选版按当前分组、关键词和筛选器确定末项，最多读取末尾 120 张摘要。选中末项后仍可向前浏览，也可用 Home 回到首屏。新增 Windows 用例使用真实键盘输入，在 End 后紧接 Enter，核对派发的回贴记录 ID。也检查从末项按 Shift+Home 后，选区覆盖完整结果，并以从旧到新的顺序复制。[末页查询](../../windows/src/Pasto.Core/ClipboardRepository.CardLocation.cs) · [键盘烟测](../../windows/tests/Pasto.Windows.Tests/Program.cs)

已核对空结果、混合搜索和手动排序分组。Windows 测试盘的文本与混合卡片基准记录按 End 到末项可见的准备帧和摘要数量。Windows 桌面执行及截图仍待补。[Windows 性能程序](../../windows/tests/Pasto.Windows.Tests/PanelPerformance.cs) · [末页候选包](../../windows/VALIDATION.md#2026-11-26-键盘末页候选包)

在 Apple 芯片 Mac 上对同一万条匹配记录交替读取完整摘要和末页，各采样 25 次。独立运行时数据层 P95 分别为 25.60 和 10.41 毫秒。与打包并行时两项分别为 53.77 和 17.33 毫秒。每次都核对了末页摘要与完整结果末尾 120 张的顺序和内容。两轮均通过 481 项 Core 检查。[两轮采样](panel-reference-evidence-2026-11-26/core-end-page.json) · [查询验证](../../windows/tests/Pasto.Core.Tests/Program.cs)

## 键盘滚动与卡片预览

macOS 的相邻卡片跳转以视口交界判断滚动方向，过界后保留一段邻卡空间。Windows 采用同一计算方式和缓动控制点。选区在输入时更新。滚动动画最长 250 毫秒，相邻滚动请求间隔不超过 100 毫秒时直接定位。首尾跳转也直接定位。Windows 键盘焦点保留在卡片列表上，避免焦点移到卡片时触发 WPF 的第二次选区更新。[macOS 滚动与可见范围](../../replica/Sources/Pasto/UI/ReplicaNativeCardCollection.swift) · [macOS 滚动曲线](../../replica/Sources/Pasto/UI/OriginalCollectionScrollAnimator.swift) · [WPF 键盘焦点行为](https://raw.githubusercontent.com/dotnet/wpf/v10.0.15/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/ListBox.cs#L524-L549) · [Windows 滚动实现](../../windows/src/Pasto.Windows/PanelWindow.CardReveal.cs)

已有预览在目标卡片进入视口后改用新锚点和内容。新增 Windows 烟测使用系统键盘输入，检查选区、焦点、预览锚点和文本，并测量按键到 WPF 首次报告实际滚动的时间。对应的 Windows 桌面时间及截图待执行。[Windows 预览更新](../../windows/src/Pasto.Windows/PanelWindow.Preview.cs) · [Windows 烟测](../../windows/tests/Pasto.Windows.Tests/Program.cs)

macOS 离屏视图使用原生卡片导航，从「合成记录 0123」移到在右侧露出一部分的「合成记录 0122」。原生定位调用完成后，断言目标完全可见并核对了选区。图像为 3024 × 664 像素的 AppKit 视图，记录滚动前后位置。动画中间帧、系统玻璃和独立预览仍需桌面截图。Windows 用例从当前窗口右缘移到视口外的下一张卡片，具体记录随视口宽度变化。

| 状态 | macOS 参考图 | Windows 计划输出 |
| --- | --- | --- |
| 方向键移动前 | [选中 0123](panel-reference-evidence-2026-11-26/macos/keyboard-reveal-before-view.png) | `keyboard-preview-before-reveal.png` |
| 定位后 | [选中并显示完整的 0122](panel-reference-evidence-2026-11-26/macos/keyboard-reveal-after-view.png) | `keyboard-preview-after-reveal.png` |
| 预览跟随后 | 待采集 | `keyboard-preview-after-reveal-content.png` |

### 连续按方向键跨页

普通的页内移动继续在按键时完成选区更新。遇到页边界时，Windows 按输入顺序完成尚未处理的方向键。随后按 Enter 或空格，回贴请求和预览均使用最终命中的卡片。查询切换或改选会使旧请求失效。[macOS 相邻卡片导航](../../replica/Sources/Pasto/UI/OriginalCollectionNavigation.swift) · [Windows 相邻卡片导航](../../windows/src/Pasto.Windows/PanelWindow.Selection.cs)

Windows 用例从已加载卡片的首尾分别快速输入两次方向键。用例核对最终选区、回贴请求只派发一次，以及预览显示实际选中的文本，并记录从第一键到目标可见帧的时间。该用例在同一次 WPF 调度中注入按键，以稳定覆盖读取未完成时的情况。Windows 截图和采样值待桌面运行。[Windows 回归用例](../../windows/tests/Pasto.Windows.Tests/Program.cs)

| 状态 | macOS 参考图 | Windows 计划输出 |
| --- | --- | --- |
| 右方向键跨页 | [选中并显示相邻卡片](panel-reference-evidence-2026-11-26/macos/keyboard-reveal-after-view.png) | `cards-keyboard-cross-page-forward.png` |
| 左方向键跨页 | [相邻卡片导航参考](panel-reference-evidence-2026-11-26/macos/keyboard-reveal-before-view.png) | `cards-keyboard-cross-page-backward.png` |
| 跨页后预览 | [定位后打开的原生预览](panel-reference-evidence-2026-11-26/macos/keyboard-preview-open-after-reveal-view.png) | `cards-keyboard-cross-page-preview.png` |

### 下一页的目标卡片就绪时间

原候选包每次读取 60 张摘要，再以每批 12 张加入列表。方向键等最后一批加入后才提交选区。新候选包在每批实际加入卡片后通知等待中的方向键，目标进入列表即可选择。Enter 和空格继续等这次选择完成。余下卡片仍在后台优先级分批加入，窗口可继续处理输入和绘制。[Windows 分批加载](../../windows/src/Pasto.Windows/PanelWindow.cs) · [Windows 选区](../../windows/src/Pasto.Windows/PanelWindow.Selection.cs)

烟测检查连续两次右方向键后，Enter 在下一页全部加入之前就派发正确记录，随后核对完整页顺序。桌面性能用例会对同一万条数据使用 Windows 系统输入各采样 25 次，记录两次右方向键到选中第二张卡片的时间、到目标可见帧的时间，以及选中时的已加载卡片数。纯文本与混合卡片各跑一组。Windows 对照数据待运行。[Windows 性能用例](../../windows/tests/Pasto.Windows.Tests/PanelPerformance.cs)

## 滚动中打开与取消预览

macOS 的预览入口等待目标卡片和锚点可用，再构建对应内容。Windows 现在会记住按空格时选中的记录，并复用正在进行的滚动。目标在后续页时先定位到该记录。换卡、切换查询或收起面板会清除等待中的请求。连续换卡再返回原卡也需要重新按空格。[macOS 预览定位](../../replica/Sources/Pasto/UI/ReplicaNativeCardCollection.swift#L404) · [Windows 预览请求](../../windows/src/Pasto.Windows/PanelWindow.Preview.cs)

macOS 离屏用例在定位完成后调用原生预览入口，核对锚点属于面板且记录是「合成记录 0122」，再以同一个预览视图工厂生成 780 × 632 像素的参考图。参考图取自原生视图，附着位置和系统材质等待窗口实拍。[macOS 原生预览视图](panel-reference-evidence-2026-11-26/macos/keyboard-preview-open-after-reveal-view.png)

| 操作 | Windows 计划输出 |
| --- | --- |
| 输入方向键后立即按空格 | `keyboard-preview-open-after-reveal.png` |
| 等待预览期间换卡再返回 | `keyboard-preview-request-cancelled.png` |

首个用例用 Windows 系统输入发出方向键和空格。第二个用例在同一次界面调度内派发按键，验证旧预览的取消，减少帧时序对断言的影响。烟测已交叉编译，桌面运行、两端窗口截图和时间数据待补。[Windows 烟测](../../windows/tests/Pasto.Windows.Tests/Program.cs)

## 颜色卡片、预览与回贴

Windows 对齐 macOS 的六位十六进制识别规则。带井号时接受纯数字，不带井号时须含十六进制字母。卡片显示对应色块，根据色块亮度切换字色，并在正文中间显示大写色值。空格预览显示 RGB、HSL、HSB。界面与 MCP 可筛选颜色，回贴使用采集时的原始文本。下一节记录保存改色后的回贴行为。[macOS 识别规则](../../replica/Sources/PastoCore/OriginalPasteboardClassification.swift) · [macOS 颜色卡片](../../replica/Sources/Pasto/UI/ReplicaCanonicalCardContent.swift) · [Windows 色块与布局](../../windows/src/Pasto.Windows/PanelWindow.xaml)

旧版 Windows 数据库首次打开时升级至结构版本 3，原地识别已有颜色记录。升级保持原记录身份和内容文件。回退到旧候选需使用升级前的数据库备份。292 项 Core 回归及包含颜色筛选的 MCP 烟测通过。在 Apple 芯片 macOS 上，普通万条历史的混合搜索 P95 为 4.95 毫秒，测量范围为数据层。颜色预览从已有摘要构建。Windows 的首帧与回贴耗时待实测。[旧库升级及搜索用例](../../windows/tests/Pasto.Core.Tests/Program.cs) · [Windows MCP 烟测](../../windows/scripts/test-mcp.py)

macOS 离屏试验以原生接口写入 `#00a3fF` 和 `f8e9ac`，核对两项都被识别为颜色。预览通过原生视图工厂绘制。截图保留卡片和预览内容，窗口材质与位置需桌面实拍。

| 状态 | macOS 参考图 | Windows 计划输出 |
| --- | --- | --- |
| 深浅两个色块及字色 | [颜色卡片](panel-reference-evidence-2026-11-26/macos/color-cards-view.png) | `color-cards.png` |
| 蓝色预览 | [原生颜色预览](panel-reference-evidence-2026-11-26/macos/color-preview-view.png) | `color-preview.png` |
| 只看颜色类型 | [颜色筛选](panel-reference-evidence-2026-11-26/macos/color-search-filter-view.png) | `color-search-filter.png` |

## 颜色编辑

从主面板或 Stack 的颜色预览点「编辑」，原位置打开独立编辑窗口，旁边显示调色板。Windows 调色板朝工作区有空间的一侧放置，采用色轮、亮度滑块和 HEX 输入。有效改动实时更新正文色块和 RGB、HSL、HSB，色轮背景在进程内复用。保存或取消时，调色板随编辑窗口关闭。两个窗口都加入屏幕共享可见性的更新路径。[macOS 调色与提交](../../replica/Sources/Pasto/UI/ReplicaColorPreviewContent.swift) · [Windows 调色板](../../windows/src/Pasto.Windows/CardColorPickerWindow.xaml.cs) · [WPF 窗口所有权](https://learn.microsoft.com/en-us/dotnet/api/system.windows.window.owner?view=windowsdesktop-10.0)

Ctrl+S 或「保存」将大写 HEX 写回同一记录，保留原分组、来源与复制日期。更新后可通过新颜色查询，并回贴新的 Unicode 文本。Esc 或「取消」保留原色。298 项 Core 检查通过，覆盖无效输入、并发版本冲突、搜索重建及回贴字节。Windows 桌面烟测包含点击色轮到 WPF 出帧的计时，以及亮度、HEX、取消和保存断言。Windows 执行结果与截图待采集。[版本核对与存储测试](../../windows/tests/Pasto.Core.Tests/Program.cs) · [Windows 烟测](../../windows/tests/Pasto.Windows.Tests/Program.cs)

macOS 参考图使用原生编辑栏与系统调色板的离屏视图，色样为 `#00A3FF`。调色板的亮度从左向右降低，Windows 使用相同方向。图像未包含窗口组合位置。另在临时历史中验证原记录保存为 `#8A2BE2`。

| 状态 | macOS 参考视图 | Windows 计划输出 |
| --- | --- | --- |
| 编辑正文和提交栏 | [编辑视图](panel-reference-evidence-2026-11-26/macos/color-edit-view.png) | `color-edit.png` |
| 侧边调色板 | [调色板](panel-reference-evidence-2026-11-26/macos/color-picker-view.png) | `color-picker.png` |
| 调整亮度和色值 | 待采集 | `color-picker-brightness.png`、`color-edit-live.png` |

## 卡片删除与选区恢复

Windows 支持卡片区 Delete、Backspace 及右键菜单的「删除」。一张直接删除，多张使用主面板内的确认框。确认期间保留蓝色选区。Esc 保留原选区并恢复卡片区焦点，Enter 提交。选区完成后优先移到最后一张被删卡片后面，若不存在则选第一张被删卡片前面。后续页的相邻项按记录身份定位。[macOS 删除与邻选](../../replica/Sources/Pasto/UI/ReplicaUIController.swift#L662) · [Windows 删除和确认](../../windows/src/Pasto.Windows/PanelWindow.Deletion.cs)

历史页保留分组里的同一记录，分组页只删除当前归属，搜索结果中删除整条记录。数据层使用 ID 顺序寻找邻项，批量写入一次提交。被移除的记录不再能访问其格式，遗留的无引用文件沿用已有后台维护回收。[Windows 存储](../../windows/src/Pasto.Core/ClipboardRepository.Deletion.cs) · [Windows 弃用文件维护](../../windows/src/Pasto.Core/ClipboardRepository.cs)

macOS 使用隔离历史中的「删除对照 A／B／C」，从原生入口触发确认和取消，再单删 A，并验证 B 成为选中项。以下为 3024 × 664 像素的 AppKit 视图，系统窗口材质仍待实拍。

| 状态 | macOS 参考图 | Windows 计划输出 |
| --- | --- | --- |
| 多选 A、B 后请求删除 | [多选确认](panel-reference-evidence-2026-11-26/macos/card-deletion-confirmation-view.png) | `card-deletion-confirmation.png` |
| 取消并保留 A、B | [取消删除](panel-reference-evidence-2026-11-26/macos/card-deletion-cancelled-view.png) | `card-deletion-cancelled.png` |
| 删 A 后选中 B | [相邻卡片](panel-reference-evidence-2026-11-26/macos/card-deletion-neighbor-view.png) | `card-deletion-neighbor.png` |
| 右键删除所选 | 待采集 | `card-deletion-menu.png` |

329 项 Core 检查通过。Apple 芯片 macOS 上，从一万条合成搜索结果依次删除 25 条，数据层删除事务与邻项定位的 P95 为 9.89 毫秒。该次测试与交叉构建并行。Windows 烟测使用真实系统键和鼠标打开确认与菜单，并记录 Delete 至 WPF 渲染回调出现相邻卡片的耗时。桌面运行和截图待测。[Core 回归与基准](../../windows/tests/Pasto.Core.Tests/Program.cs) · [Windows 烟测](../../windows/tests/Pasto.Windows.Tests/Program.cs)

## 卡片重命名与副本

macOS 的 ⌘R 会在可见卡头中编辑标题，右键「重命名…」使用独立输入对话框。Windows 支持单击标题或 Ctrl+R。行内 Enter 或失焦保存，Esc 取消。清空后恢复默认类型名称。标题显示在卡片和预览上，并分别索引长短查询。复制、回贴和 MCP 读取保留原始正文。[macOS 编辑入口](../../replica/Sources/Pasto/UI/ReplicaNativeCardCollection.swift#L190) · [Windows 编辑入口](../../windows/src/Pasto.Windows/PanelWindow.CardMetadata.cs) · [标题索引](../../windows/src/Pasto.Core/ClipboardRepository.cs)

右键「副本」给当前卡片创建独立记录，复制标题、历史与分组归属、手动顺序、格式及缩略图引用。大图与富文本继续使用已有的内容文件，一次事务完成。已打开的旧重命名窗若遇到其他窗口更改标题，会提示冲突。标题库为新增表，历史库仍沿用结构版本 3。[macOS 副本](../../replica/Sources/PastoCore/ClipboardStore.swift#L1497) · [Windows 原子写入](../../windows/src/Pasto.Core/ClipboardRepository.CardMetadata.cs)

336 项 Core 检查通过，包括标题清空、短查询、重启、旧标题冲突、分组顺序和原格式复用。Apple 芯片 macOS 上，一万条记录的混合搜索 P95 为 7.67 毫秒。该数字只覆盖数据层。Windows 烟测通过系统按键进入行内编辑，检查灰色选框、标题索引和卡头更新，从右键打开重命名窗口并取消，再建立副本和读取其原格式。Windows 桌面截图与端到端性能待测。[Core 回归](../../windows/tests/Pasto.Core.Tests/Program.cs) · [Windows 烟测](../../windows/tests/Pasto.Windows.Tests/Program.cs)

macOS 离屏原生用例在「删除对照 B」卡片上启动行内编辑并提交「标题对照」。创建副本后，新卡排列在原卡前，原卡保持选中。两张卡的标题与正文分别相同。原生视图均为 3024 × 664 像素。Windows 卡头沿用透明编辑样式和灰色选框，单独的输入窗口居中于主面板。

| 状态 | macOS 参考视图 | Windows 计划输出 |
| --- | --- | --- |
| 行内编辑 | [透明编辑区与选框](panel-reference-evidence-2026-11-26/macos/card-title-inline-view.png) | `card-title-inline.png` |
| 标题保存后 | [新标题与原正文](panel-reference-evidence-2026-11-26/macos/card-title-renamed-view.png) | `card-title-renamed.png` |
| 右键重命名对话框 | 待采集 | `card-title-dialog.png` |
| 已建立副本 | [副本与被选中的原卡](panel-reference-evidence-2026-11-26/macos/card-duplicate-view.png) | `card-duplicate.png` |

## 定位卡片所在列表

在卡片区选中一张卡片后，macOS 用 ⌘G，Windows 用 Ctrl+G。搜索中优先定位剪贴板历史，否则定位所属分组。普通浏览时跳过当前列表。Windows 按目标列表的实际排序计算位置，直接读取目标及相邻页。切换后按记录 ID 选回目标，并在视口允许时保留原先的横向位置。[macOS 列表定位](../../replica/Sources/Pasto/UI/ReplicaUIController.swift#L598) · [Windows 数据定位](../../windows/src/Pasto.Core/ClipboardRepository.CardLocation.cs) · [Windows 界面定位](../../windows/src/Pasto.Windows/PanelWindow.CardReveal.cs)

两端用例均搜索「定位同组专属」并定位该分组第 66 张卡片。macOS 离屏原生视图核对了查询清空、分组切换和选中同一张卡片。最新 Windows 候选版在定位后保留空搜索框与紧凑标签。Windows 烟测已编译，桌面截图和按键到出帧的计时待采集。

| 状态 | macOS 原生视图 | Windows 烟测待采集 |
| --- | --- | --- |
| 搜索结果选中待定位卡片 | [定位前](panel-reference-evidence-2026-11-26/macos/card-location-before-view.png) | `card-location-before.png` |
| 切换到原分组并选中同一张卡片 | [定位后](panel-reference-evidence-2026-11-26/macos/card-location-after-view.png) | `card-location-after.png` |
| 在 188 条分组记录中定位末项 | [原生列表中的末项](panel-reference-evidence-2026-11-26/macos/card-deep-location-after-view.png) | `card-deep-location-after.png` |
| 定位到前一页的记录 | [原生列表中的同一条记录](panel-reference-evidence-2026-11-26/macos/card-deep-location-earlier-page-view.png) | `card-deep-location-earlier-page.png` |

首次读取最多覆盖三页，向前浏览时补齐前一页并保持视口位置，向后沿用原有预取。Windows 烟测新增同组第 188 项、跨越末页前的换页、按整组编号快速粘贴和 Home 回到首屏。刷新时按当前视口中的记录重新定位。深处的两张 macOS 参考图在独立 AppKit 视图调用原生列表定位方法，核对第 188 项和第 120 项的选中状态与横向位置。[翻页与视口](../../windows/src/Pasto.Windows/PanelWindow.cs) · [Windows 烟测](../../windows/tests/Pasto.Windows.Tests/Program.cs) · [macOS 截图用例](panel-reference-evidence-2026-11-26/CaptureMacReferences.swift)

新版 432 项 Core 检查通过。Apple 芯片 Mac 上，定位一万条合成历史的第 10,000 条时最多读取 120 张摘要，25 次操作的 P95 为 3.72 毫秒。采样与交叉构建和打包并行。上一候选版在独立复跑时读取前缀，P95 为 20.31 毫秒。两个数字取自各自的测试条件，Windows 从按键到出帧的时间待桌面采集。[回归与采样](../../windows/tests/Pasto.Core.Tests/Program.cs)

## 搜索工具栏与紧凑标签

搜索框保持居中。右侧复用原来的剪贴板和分组标签，搜索中隐藏标签名称、选中底色和新建按钮。点击本地分组保持当前查询和输入焦点。点击剪贴板清空搜索并展开标签。在狭窄的视口，超出范围的标签可以横向滚动。Windows 烟测检查标签实例复用，并分别测量 Ctrl+F 到搜索框可输入，以及点击剪贴板到清空查询并选中历史的首次出帧时间。[macOS 工具栏布局](../../replica/Sources/Pasto/UI/OriginalPanelToolbar.swift) · [macOS 紧凑标签](../../replica/Sources/Pasto/UI/OriginalPinboardTabTitle.swift) · [Windows 工具栏布局](../../windows/src/Pasto.Windows/PanelWindow.xaml) · [Windows 烟测](../../windows/tests/Pasto.Windows.Tests/Program.cs)

macOS 离屏用例通过原生标签的按下操作，核对了分组选择时保留查询和结果、切回历史时清空查询并恢复完整标签。两张图均为 3024 × 664 像素的 AppKit 窗口内容。合成分组和历史数据随平台用例设置，窗口材质、搜索框实际键盘焦点和出帧时间需桌面采集。

| 操作 | macOS 原生视图 | Windows 候选版待采集 |
| --- | --- | --- |
| 搜索中点击本地分组 | [搜索继续显示](panel-reference-evidence-2026-11-26/macos/search-compact-group-click-view.png) | `interactions-group-switch-search.png` |
| 点击紧凑剪贴板 | [恢复历史与完整标签](panel-reference-evidence-2026-11-26/macos/search-compact-history-click-view.png) | `search-compact-history-click.png` |

## 搜索工具栏过渡动画

macOS 源码用 AppKit 默认持续时间和 `easeOut` 执行工具栏布局。Apple 芯片 macOS 运行时读到默认持续时间为 0.25 秒，曲线中间两个控制点为 `(0, 0)` 和 `(0.58, 1)`。Windows 采用相同的持续时间和缓出曲线，重排成功后用渲染位移移动原标签，使后续动画帧复用布局。放大镜与搜索框交叉淡入淡出，搜索框在同一段动画中改变宽度。输入焦点、查询清理与列表切换在发起动画时执行。反向切换从标签当前位移开始，系统关闭动画时直接使用最终布局。[macOS 展开和收起](../../replica/Sources/Pasto/UI/OriginalPanelToolbar.swift#L164) · [Windows 动画实现](../../windows/src/Pasto.Windows/PanelWindow.SearchToolbar.cs)

Windows 烟测编译通过，包含 `search-toolbar-sliding-in.png` 和 `search-toolbar-sliding-out.png` 中间帧的采集，并在动画进行中检查输入、查询清空和历史选中。macOS 展开和收起的原生中间帧见交叉过渡对照。Windows 中间帧及出帧延迟待桌面采集。[Windows 烟测](../../windows/tests/Pasto.Windows.Tests/Program.cs)

## 从选区打开链接和文件

macOS 用 ⌘O，Windows 默认用 Ctrl+O。Windows 按选区顺序读取完整网页地址和每张文件卡的首个路径，在后台检查路径存在性，再收起面板并交给系统默认程序。选中项没有可打开目标时，面板停留在当前选区并发出提示音。已录入的自定义快捷键仍优先处理。[macOS 打开选区](../../replica/Sources/Pasto/UI/ReplicaUIController.swift#L2077) · [Windows 数据读取](../../windows/src/Pasto.Core/ClipboardRepository.OpenTargets.cs) · [Windows 按键入口](../../windows/src/Pasto.Windows/PanelWindow.OpenCards.cs)

Core 用例核对了超过 600 字符的完整链接、Windows 换行格式的首个路径、按选中顺序读取，以及忽略普通文本、非 HTTP／HTTPS 链接和已删除记录。Windows 烟测加入单选普通文本、混合多选和缺失文件，记录从实际按键到请求系统打开的时间，并检查面板收起。待 Windows 桌面运行，验收包含默认应用实际打开结果。[Core 用例](../../windows/tests/Pasto.Core.Tests/Program.cs) · [Windows 烟测](../../windows/tests/Pasto.Windows.Tests/Program.cs)

| 状态 | macOS 参考 | Windows 候选版待采集 |
| --- | --- | --- |
| 选中链接和文件 | [原生多选状态](panel-reference-evidence-2026-11-26/macos/cards-multi-selection-reverse.png) | `card-open-selection.png` |
| 单选普通文本后按打开键 | [原生 ⌘O 后保留选区](panel-reference-evidence-2026-11-26/macos/card-open-unsupported-view.png) | `card-open-unsupported.png` |
| 打开后默认应用显示目标 | 需采集 | 需采集 |

## 搜索组合筛选

Windows 将单列类型菜单改为 440 点宽的三列圆角弹层，优先放在搜索框上方，按可用空间调整。对照 macOS 实拍采样弹层和选项的灰色，分组显示颜色，已有图标的来源应用显示小图标。类型、来源应用、本地分组和日期可叠加。同类条件任一匹配，跨类条件与查询词同时匹配。日期按本地日历区间匹配记录的复制时间，只有分组归属而无历史时间的卡片可用分组或类型筛出。[macOS 筛选器实拍](rounded-evidence-2026-11-20/macos/search-filters.png) · [macOS 匹配规则](../../replica/Sources/PastoCore/OriginalSearchQuery.swift) · [Windows 匹配规则](../../windows/src/Pasto.Core/ClipboardRepository.Filters.cs)

Tab 和方向键移动选项，Enter 应用。按住 Ctrl 可让弹层保持打开，Esc 或 Ctrl+F 可关闭。每项条件在搜索框内显示可移除的标签。弹层打开时先构建可用选项，来源应用由数据库在后台读取。分页、全选、选区调整和删除使用同一个筛选范围。Windows 的该版本使用本机记录，没有采集跨设备来源。[Windows 弹层和键盘交互](../../windows/src/Pasto.Windows/PanelWindow.SearchFilters.cs) · [Core 回归](../../windows/tests/Pasto.Core.Tests/Program.cs) · [Windows 路径和截图用例](../../windows/tests/Pasto.Windows.Tests/Program.cs)

| 状态 | macOS 参考 | Windows 候选版待采集 |
| --- | --- | --- |
| 展开三列筛选器 | [原生弹层实拍](rounded-evidence-2026-11-20/macos/search-filters.png) | `search-filter-menu.png` |
| 组合筛选及标签 | [图片、颜色和今天](panel-reference-evidence-2026-11-26/macos/search-filter-combined-view.png) | `search-filter-combined.png` |
| 按本地分组筛选 | [仅分组记录](panel-reference-evidence-2026-11-26/macos/search-filter-group-view.png) | `search-filter-group.png` |

macOS 原生离屏用例验证了图片或颜色与当天日期的组合，以及仅保存到本地分组的 66 条记录。Windows 用例的组合包含应用选项，界面与键盘响应待桌面验收。仅分组记录的排序见下一节。

在 Apple 芯片 macOS 上，对一万条合成记录设置关键词、两个类型、来源应用和日期，读取首屏 25 次，数据层 P95 为 35.25 毫秒。该次采样与交叉编译、打包并行，实际 Windows 出帧时间待单独测量。[Core 采样](../../windows/tests/Pasto.Core.Tests/Program.cs)

## 搜索建议

输入 `Tex` 时，macOS 原生建议视图显示 `Text`。Windows 候选版会在搜索框下显示匹配的类型、来源应用、本地分组和日期建议，已应用的条件不再重复出现。匹配文字采用主色，其他文字降低对比度，当前选择显示蓝色背景。候选出现时焦点留在搜索框。按方向键选择，Enter、Tab、右方向键或点击可采纳，输入转为筛选标签。Esc 关闭建议并保留当前输入。[macOS 原生视图](panel-reference-evidence-2026-11-26/macos/search-suggestions-type-view.png) · [Windows 候选控件](../../windows/src/Pasto.Windows/PanelWindow.SearchSuggestions.cs)

建议匹配在后台进行，应用名列表可在多次输入间复用。查询改变、输入法组合、焦点切换或窗口关闭时会取消旧候选。正文仍走已有查询与筛选路径。Core 检查覆盖词首、词序、变音、普通标点、中文和高亮范围。Windows 烟测包含实际按键和鼠标输入，并记录输入到建议可见的 WPF 帧。Windows 桌面运行、两端菜单锚点及同背景材质对照待取证。[候选匹配](../../windows/src/Pasto.Core/ClipboardSuggestionQuery.cs) · [Windows 烟测](../../windows/tests/Pasto.Windows.Tests/Program.cs)

| 操作 | Windows 计划输出 |
| --- | --- |
| 输入类型前缀，方向键选择并接受 | `search-suggestions-type.png`、`search-suggestions-keyboard.png`、`search-suggestions-applied.png` |
| 点击来源应用建议 | `search-suggestions-app.png` |
| 接受分组或查看日期建议 | `search-suggestions-group.png`、`search-suggestions-date.png` |

## 搜索编辑撤销与重做

采纳建议、移除筛选条件或清空搜索后，Windows 用 Ctrl+Z 撤销，Ctrl+Shift+Z 或 Ctrl+Y 重做。每次恢复搜索文字、筛选标签及输入选区，并重新查询一次。连续输入按 macOS 的 400 毫秒编辑间隔合并，查询仍随输入更新。撤销完成时关闭旧建议，后续输入仍可触发候选。[Windows 搜索编辑实现](../../windows/src/Pasto.Windows/PanelWindow.SearchEditHistory.cs) · [编辑历史实现](../../windows/src/Pasto.Core/ClipboardSearchEditHistory.cs)

macOS 原生搜索编辑器验证了采纳类型建议后的撤销、重做，以及清空组合查询后的撤销。五项新增 Core 检查覆盖连续输入合并、独立操作、恢复选区、分支修改和结束会话。Windows 烟测已编译，包含实际按键操作及输入选区断言。Windows 桌面运行和对应状态截图待取证。[macOS 取证程序](panel-reference-evidence-2026-11-26/CaptureMacReferences.swift) · [Windows 烟测](../../windows/tests/Pasto.Windows.Tests/Program.cs)

| 操作 | macOS 原生视图 | Windows 计划输出 |
| --- | --- | --- |
| 撤销采纳类型建议 | ![恢复 Tex](panel-reference-evidence-2026-11-26/macos/search-history-undo-view.png) | `search-history-undo-suggestion.png` |
| 重做采纳类型建议 | ![恢复 Text 标签](panel-reference-evidence-2026-11-26/macos/search-history-redo-view.png) | `search-history-redo-suggestion.png` |
| 撤销清空查询 | ![恢复 Text 标签和 Lin](panel-reference-evidence-2026-11-26/macos/search-history-undo-clear-view.png) | `search-history-undo-clear.png` |

## 搜索结果排序

macOS 搜索的原生集合按可空的历史时间降序。用交替写入的四条记录复核后，顺序是「历史 B」「历史 A」「分组 A」「分组 B」。Windows 主面板使用对应规则。有历史时间的结果按最新在前，只有分组归属的结果随后按首次写入顺序排列。分页、全选、保留原选区及删除时的邻项查询共用排序。直接浏览分组继续使用保存的手动顺序，MCP 搜索继续按复制时间降序。[macOS 默认排序](../../replica/Sources/PastoCore/OriginalManagedItem.swift) · [Windows 排序](../../windows/src/Pasto.Core/ClipboardRepository.cs) · [分页和邻项回归](../../windows/tests/Pasto.Core.Tests/Program.cs)

本机内存 SQLite 用一万条记录，其中一千条只有分组归属。匹配同一关键词、类型和来源并取首屏 ID，25 次采样的 P95 从 5.23 毫秒变为 5.41 毫秒。查询计划两次均按记录 ID 查找后做结果排序，新加排序索引的试验也走相同计划，因此沿用现有数据库结构。此采样只覆盖排序查询。

使用同一份 Core 测试程序再跑一万条持久化记录。交叉构建、打包和截图同时进行的一轮中，桌面查询首屏 P95 为 9.78 毫秒，定位到历史末项 P95 为 105.40 毫秒。独立复跑时两项分别为 5.25 和 20.31 毫秒，组合筛选首屏 P95 为 6.77 毫秒。两轮均通过 431 项检查。Windows 的界面与出帧时间待桌面采集。[持久化数据和采样](../../windows/tests/Pasto.Core.Tests/Program.cs)

| 状态 | macOS 原生视图 | Windows 候选版待采集 |
| --- | --- | --- |
| 混合搜索的四条结果 | [历史 B、历史 A、分组 A、分组 B](panel-reference-evidence-2026-11-26/macos/search-mixed-order-view.png) | `search-mixed-order.png` |
| 仅分组结果按写入顺序 | [最早写入的卡片在首位](panel-reference-evidence-2026-11-26/macos/search-filter-group-view.png) | `search-filter-group.png` |

## 卡头时间与紧凑文本卡

以五张相同的文本卡对照。复制时间分别为约 13 秒、27 小时、196 小时和 35 天前，第五张只保存在分组。macOS 原生视图的常规卡头依次显示「13秒钟前」「昨天」「上周」「上个月」「现在」。紧凑尺寸使用短时间，例如「1天」「8天」「1个月」。标题和时间在同一行，分组色点位于右侧，底部隐藏字符数。正常尺寸保留彩色卡头和字符数。[macOS 截图用例](panel-reference-evidence-2026-11-26/CaptureMacReferences.swift) · [Windows 卡头模板](../../windows/src/Pasto.Windows/PanelWindow.xaml)

Windows 桌面列表读取现有的历史归属字段。仅分组卡片从首次呈现计时，时间悬停提示显示完整本地日期和时间。已呈现的卡头共用一个 30 秒计时器，隐藏面板后停止。卡片边长小于 200 点时使用短时间。日历边界用例覆盖跨月、夏令时和未来日期。[相对时间源码](../../windows/src/Pasto.Core/ClipboardCardTime.cs) · [共享计时器](../../windows/src/Pasto.Windows/CardDateLabel.cs) · [Windows 烟测](../../windows/tests/Pasto.Windows.Tests/Program.cs)

| 状态 | macOS 原生视图 | Windows 待采集 |
| --- | --- | --- |
| 常规卡片，时间在标题下方 | [3024 × 664](panel-reference-evidence-2026-11-26/macos/card-dates-regular-view.png) | `card-dates-regular.png` |
| 紧凑文本卡，标题与时间同排 | [3024 × 488](panel-reference-evidence-2026-11-26/macos/card-dates-compact-view.png) | `card-dates-compact.png` |

macOS 截图在独立分组采集。Windows 用例通过搜索隔离五条测试记录，截图里的工具栏状态会不同。当前已采集 macOS 参考图，Windows 实际渲染、定时刷新、其他类型的紧凑卡片布局及出帧时间仍待桌面验证。

## 图片、链接与文件的紧凑卡片

三种截图状态使用同一批合成记录，包括 2 × 2 的彩色图片、`https://example.com/pasto`、本机的「合成文件.txt」及文本。macOS 原生视图显示，紧凑图片铺到透明卡头下，隐藏尺寸牌。链接开启预览时，指南针和浅灰渐变延伸到卡头下方，地址留在页脚。关闭时，完整网址在卡头下面。文件保留单独的预览区域和路径。[macOS 参考采集](panel-reference-evidence-2026-11-26/CaptureMacReferences.swift) · [Windows 卡片模板](../../windows/src/Pasto.Windows/PanelWindow.xaml)

Windows 按上述布局调整，与紧凑文本卡共用 36 点卡头。图片宽高比接近可用区域时等比铺满，其余情况完整显示。尺寸变化时缩放使用已解码的缓存位图。文件预览在卡头与路径之间按可用空间等比缩小，继续按可见状态从本机读文件。[图片缩放与缓存](../../windows/src/Pasto.Windows/ThumbnailView.cs) · [文件预览](../../windows/src/Pasto.Windows/FileCardPreview.cs) · [Windows 烟测](../../windows/tests/Pasto.Windows.Tests/Program.cs)

| 状态 | macOS 原生视图 | Windows 待采集 |
| --- | --- | --- |
| 常规卡片 | [3024 × 664](panel-reference-evidence-2026-11-26/macos/media-cards-regular-view.png) | `file-link-previews.png` |
| 紧凑卡片，链接预览开启 | [3024 × 488](panel-reference-evidence-2026-11-26/macos/media-cards-compact-view.png) | `media-cards-compact.png` |
| 紧凑卡片，链接预览关闭 | [3024 × 488](panel-reference-evidence-2026-11-26/macos/media-cards-compact-link-off-view.png) | `media-cards-compact-link-off.png` |

对照覆盖无站点封面的链接。站点元数据、跨平台的来源图标和文件渲染细节仍有差异。Windows 候选版的渲染结果、图片缩放和拖动时的帧时间待桌面验收。
