# Pasto 设置页测试

2026-11-20 · macOS 1.0.8 · Windows 0.1.0 x64

Windows 安装包尚未实现设置页。面板和托盘菜单都没有设置入口，设置页的样式、布局和交互因此无法做双端验收。

| 检查项 | macOS | Windows |
| --- | --- | --- |
| 面板更多菜单 | 有「设置…」，菜单中标注 `⌘,`。[截图](rounded-evidence-2026-11-20/macos/19-more-menu.png) | 只有「刷新历史」「加载更多」「收起 Pasto」。[截图](settings-evidence-2026-11-20/windows-more-menu.png) |
| Windows 托盘菜单 | — | 只有「打开 Pasto」「暂停采集／恢复采集」「退出 Pasto」。[截图](rounded-evidence-2026-11-20/windows/win-tray-detail.png) |
| 设置快捷键 | 源码绑定 `⌘,`。[源码](../../replica/Sources/Pasto/UI/PanelViews.swift#L1031) | 源码未绑定 `Ctrl+,`，本轮未在 Windows 桌面实按。[源码](../../windows/src/Pasto.Windows/PanelWindow.cs#L348) |
| 设置窗口 | 实测打开后显示「通用」，侧栏可见「隐私」「键盘快捷键」「MCP 与 AI 工具」。[截图](settings-evidence-2026-11-20/macos-general.png) | 源码没有设置窗口，移植计划仍列为待实现。[移植计划](../../docs/WINDOWS_PORT_PLAN.md#L67) |

macOS 实测只覆盖打开设置窗口和查看默认页。通用页上的开关、粘贴选项和保留历史滑块，以及其他标签页的切换，均未计入本轮通过项。

![macOS 1.0.8 设置通用页](settings-evidence-2026-11-20/macos-general.png)

Windows 菜单使用同一安装包在 Windows Server 2025 Standard（10.0.26100 x64）上的实拍，本轮重新核对了截图和源码。新开的云桌面未完成安装，因此没有新增 Windows 运行截图。当前安装包 SHA256 为 `f5672dda4d4e78c059c7fe7afbd25c602cfa2f77844c751699c9cb7e0aa60ce4`。[原实测日志](rounded-evidence-2026-11-20/windows/terminal.txt)
