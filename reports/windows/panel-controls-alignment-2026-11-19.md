# Pasto Windows 主面板四处修复对照

2026-11-19 · Windows 0.1.0 x64 · 参考 macOS 1.0.8 和当前原生面板

按反馈复查卡头来源图标、搜索框、选中的分组标签和分组右键菜单。下方每组图可以点击查看原图。Windows 截图来自 Windows Server 2025（10.0.26100、96 DPI）。macOS 来源图标使用安装版截图，其余截图使用本机原生 AppKit 面板和隔离的合成数据。

## 1. 卡头来源图标

这一节保留当时的样式。新版完整图标与三款应用实际复制结果见[来源图标复测报告](source-icons-2026-11-19.md)。

卡头右缘直接显示真实来源图标，延续 macOS 的裁切布局。Windows 保存采集时取得的图标，重启后从本地加载。旧记录或系统无法提供图标时，卡头以灰色和通用剪贴板图形提示。Windows 烟测使用了 Pasto 的实际可执行文件图标及环境可读取的来源图标。

| macOS | Windows 修复后 |
| --- | --- |
| [![macOS 安装版来源图标](interaction-evidence-2026-11-19/macos/released-history.png)](interaction-evidence-2026-11-19/macos/released-history.png) | [![Windows 实际应用图标及通用标记](panel-controls-evidence-2026-11-19/windows/history.png)](panel-controls-evidence-2026-11-19/windows/history.png) |

[Windows 修复前的字母标记](interaction-evidence-2026-11-19/windows/01-history.png) · [记事本实际复制](panel-controls-evidence-2026-11-19/windows/notepad-source.png) · [重启后再次打开历史](panel-controls-evidence-2026-11-19/windows/notepad-source-restart.png)

## 2. 搜索框

展开后采用半透明圆角条。左侧显示放大镜，输入聚焦时出现蓝色焦点环，卡片选中轮廓转灰。右侧提供清除按钮、筛选入口和收起的剪贴板图标。清除重置关键词和类型并保留输入焦点。Windows 可在当前关键词、分组范围内筛选文本、链接、图片和文件。macOS 的日期、应用等附加维度尚未移植。

| macOS | Windows 修复后 |
| --- | --- |
| [![macOS 搜索聚焦](panel-controls-evidence-2026-11-19/macos/search-focus.png)](panel-controls-evidence-2026-11-19/macos/search-focus.png) | [![Windows 搜索聚焦](panel-controls-evidence-2026-11-19/windows/03-search-focus.png)](panel-controls-evidence-2026-11-19/windows/03-search-focus.png) |
| [![macOS 筛选入口](panel-controls-evidence-2026-11-19/macos/search-filters.png)](panel-controls-evidence-2026-11-19/macos/search-filters.png) | [![Windows 筛选类型及清除入口](panel-controls-evidence-2026-11-19/windows/search-filter-active.png)](panel-controls-evidence-2026-11-19/windows/search-filter-active.png) |

[Windows 修复前的搜索框](interaction-evidence-2026-11-19/windows/03-search-focus.png) · [Windows 类型选单](panel-controls-evidence-2026-11-19/windows/search-filter-menu.png) · [点清除后仍处于搜索](panel-controls-evidence-2026-11-19/windows/search-cleared-button.png)

## 3. 选中的分组标签

选中标签用约 10% 黑色叠在灰底上，保留彩色圆点。名称用常规字重，左右留白和圆点间距收紧。截图中的分组初始色由各平台分配。

| macOS | Windows 修复后 |
| --- | --- |
| [![macOS 选中分组](panel-controls-evidence-2026-11-19/macos/group-selected.png)](panel-controls-evidence-2026-11-19/macos/group-selected.png) | [![Windows 选中分组](panel-controls-evidence-2026-11-19/windows/10-group-member.png)](panel-controls-evidence-2026-11-19/windows/10-group-member.png) |

[Windows 修复前的选中标签](interaction-evidence-2026-11-19/windows/10-group-member.png)

## 4. 分组右键菜单和改色

分组右键菜单采用圆角灰底，包含重命名、删除和颜色子菜单。非空分组的删除项带省略号，选中后进入确认。颜色按红、橙、黄、绿、蓝、紫、粉、灰排列，勾选放在当前色点左侧。改色会立即更新标签和组内卡头，也会保存到本地。

| macOS | Windows 修复后 |
| --- | --- |
| [![macOS 右键菜单](panel-controls-evidence-2026-11-19/macos/group-menu.png)](panel-controls-evidence-2026-11-19/macos/group-menu.png) | [![Windows 右键菜单](panel-controls-evidence-2026-11-19/windows/group-menu.png)](panel-controls-evidence-2026-11-19/windows/group-menu.png) |
| [![macOS 颜色子菜单](panel-controls-evidence-2026-11-19/macos/group-colors.png)](panel-controls-evidence-2026-11-19/macos/group-colors.png) | [![Windows 颜色子菜单](panel-controls-evidence-2026-11-19/windows/group-color-menu.png)](panel-controls-evidence-2026-11-19/windows/group-color-menu.png) |
| [![macOS 改色后](panel-controls-evidence-2026-11-19/macos/group-recolored.png)](panel-controls-evidence-2026-11-19/macos/group-recolored.png) | [![Windows 改色后](panel-controls-evidence-2026-11-19/windows/group-color-changed.png)](panel-controls-evidence-2026-11-19/windows/group-color-changed.png) |

[Windows 修复前的系统菜单](interaction-evidence-2026-11-19/windows/17-group-menu.png) · [在已安装版打开颜色子菜单](panel-controls-evidence-2026-11-19/windows/manual-group-colors.png) · [鼠标选蓝色后的结果](panel-controls-evidence-2026-11-19/windows/manual-group-recolored.png)

## 验证与安装程序

- Core 155 项检查通过，包含图标留存、去重、类型筛选和分组颜色重启持久化。[Core 数据](panel-controls-evidence-2026-11-19/core.json)
- Windows 安装、启动、运行保护、卸载和 34 项烟测通过。已安装程序的记事本复制、重启后恢复图标、分组改色和 Enter 粘贴均已手动复测。[记事本粘贴实拍](panel-controls-evidence-2026-11-19/windows/manual-paste.png) · [云桌面日志](panel-controls-evidence-2026-11-19/windows/terminal.txt)
- 安装包解包后的 480 个文件与自包含发布目录逐项哈希一致。自包含 x64 安装程序为 `Pasto-Windows-0.1.0-x64-Setup.exe`，SHA256 为 `ea522e08fbed37f54dd300caec83cd16c3261806ea0ae24dbba2faff1ffdebfb`。Windows 10 与 Windows 11 客户端和混合 DPI 待实测。Windows 使用 WPF 的半透明材质和系统字体。
