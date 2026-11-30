# Pasto Windows 与 macOS 主面板对齐复核

2026-11-19 · Windows 0.1.0 x64 · macOS 1.0.8 · AppOnFly Windows Server 2025 Standard 10.0.26100 / AMD64

此页保留修复前的截图。新版分组入口、灰底与逐项交互请查看 [新旧版本截图对照](interaction-matrix-2026-11-19.md)。

**新版安装程序在 Windows 云桌面通过安装、启动、运行保护、卸载和 23 项系统及界面烟测。** 手动从记事本复制测试文本，用 **Shift+Alt+V** 打开已安装的 Pasto，再按 Enter 把原文粘回记事本。两端的主布局和常用操作已对照验证。Windows 10、Windows 11 客户端的原生 DPI、混合缩放和第三方应用兼容性仍待分别验收。

## 实拍对照

两端用同顺序的合成数据，依次为 2 × 2 图片、`https://example.com/pasto`、`合成文件.txt`、`虚拟卡片合成记录 0124`。macOS 使用临时数据目录和具名私有剪贴板，Windows 用临时数据库和 Windows 烟测。来源应用、相对时间和图片渲染会随会话而不同。

**macOS 1.0.8**。通过具名剪贴板实际采集，3024 × 664 px，2×。该窗口截图包含 macOS 的玻璃底色和 `+` 新建分组入口。

![macOS 实拍，四类合成卡片](evidence-2026-11-19/macos-history.png)

**Windows 0.1.0**。Windows 原生 WPF 渲染，1456 × 324 px，96 DPI。前三张为图片、链接、文件，后面为合成文本，第一张蓝框为默认选中态。

![Windows 实拍，四类合成卡片和蓝色选中框](evidence-2026-11-19/windows-history.png)

## 布局和交互

| 项目 | 对齐结果 | 保留差异 |
| --- | --- | --- |
| 窗口和卡片几何 | 两端工具栏 60 逻辑单位，普通方卡 232 × 232，卡头 48，卡片步距 256。实拍采样的首卡卡头上边为 macOS 68 pt、Windows 69 DIP。Windows 外框圆角 26 DIP，贴目标显示器工作区底部。 | macOS 使用玻璃和系统外观，Windows 为白底。Windows 可见高度和实际任务栏位置仍随 Windows 工作区变化。 |
| 卡片样式 | 卡头的类型、相对时间与来源区域对齐。文本底部保留字符数，链接地址用灰色，图片增加棋盘格和可用尺寸标记，文件增加图形和名称。手动用记事本采集验证了 Windows 原生来源图标。 | Windows 来源图标按本次进程缓存，取不到时用名称首字。链接富预览、文件缩略图和标题文案与 macOS 有差异，图片尺寸依赖既有摘要。 |
| 搜索与选择 | 点击放大镜聚焦，搜索结果实时更新。非空查询时 Esc 清空并返回历史，空搜索时 Esc 收起。左右键移动选中卡片，旧查询未更新时 Enter 不会粘贴旧结果。Windows 去掉了列表默认虚线框，保留蓝色卡片选中框。 | macOS 的搜索建议、筛选、分组和快捷预览未纳入这轮。macOS 源码搜索烟测在即时焦点断言处失败，未计为本轮通过。 |
| 粘贴、复制和窗口过渡 | 已安装应用的 Shift+Alt+V 唤起、左键选卡和 Enter 向记事本粘贴均实测成功。首轮也手动点了卡片右键拷贝并确认面板收起。Windows 入场为 150 ms 上滑，滚动条平时隐藏，悬停出现。 | macOS 收起有动画，Windows 立即收起。两端快捷键使用各自系统修饰键，Windows 全局唤起为 Shift+Alt+V。 |

[Windows 设计与布局](../../windows/src/Pasto.Windows/PanelWindow.xaml) · [Windows 键盘与窗口逻辑](../../windows/src/Pasto.Windows/PanelWindow.cs) · [macOS 面板](../../replica/Sources/Pasto/UI/PanelViews.swift) · [macOS 键盘和窗口逻辑](../../replica/Sources/Pasto/UI/ReplicaUIController.swift)

## 验证记录

| 验证 | 结果 |
| --- | --- |
| Windows 安装与卸载 | 通过。覆盖静默安装、Start 菜单入口、安装后启动、运行时禁止升级／卸载及卸载后历史和用户文件保留。使用 AppOnFly 临时会话的管理员账户执行，普通账户需另测。 |
| Windows 系统和界面 | 最终包通过 23 项，覆盖 Win32 热键、剪贴板通知和格式恢复、自写抑制、暂停、虚拟化、方向键、Enter 派发和搜索两种 Esc。保存历史、搜索命中和无结果三个截图。 |
| 已安装应用手动验证 | 通过。在记事本复制 `Pasto x64 paste verification`，打开面板并回填，记事本实际显示 `Destination: Pasto x64 paste verification`。 |
| 本地检查 | 四工程编译通过，146 项 Core 回归通过。最终安装程序解包后与发布目录的 480 个文件逐一核对。 |
| macOS 基准 | 1.0.8 采集合成数据并打开主面板。仓库当前 macOS 源码的 `test-search-button.sh` 在 Debug 和 Release 配置均未通过鼠标返回前即时获得焦点的断言。 |
| Windows 客户端 | Windows 10 22H2、Windows 11 x64、100%／150%／200% 缩放、中文输入法、多屏和额外目标应用待实测。 |

[Windows 安装及烟测记录](evidence-2026-11-19/windows-run.txt) · [搜索命中](evidence-2026-11-19/windows-search.png) · [搜索无结果](evidence-2026-11-19/windows-empty.png) · [快捷键打开已安装应用](evidence-2026-11-19/windows-hotkey.png) · [记事本实际粘贴](evidence-2026-11-19/windows-notepad-paste.png) · [首轮卡片右键菜单](evidence-2026-11-19/windows-context-first-build.png)

[最终安装程序](../../windows/dist/Pasto-Windows-0.1.0-x64-Setup.exe) · [SHA256 校验](../../windows/dist/Pasto-Windows-0.1.0-x64-Setup.exe.sha256) · [Windows 安装与操作说明](../../windows/README.md)
