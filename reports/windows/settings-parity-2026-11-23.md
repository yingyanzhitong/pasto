# Pasto Windows 设置页对照

2026-11-23 · macOS 1.0.8（macOS 26.2，2×）· Windows 0.1.0（Windows Server 2025 Standard，10.0.26100 x64，96 DPI）

本页记录当时安装包。可录入快捷键、MCP 和后续布局修复见[最新设置复测](settings-shortcuts-mcp-2026-11-23.md)。

Windows 可以从主面板「…」、系统托盘「设置…」或面板内按 **Ctrl+,** 打开设置。全局唤起键为 **Shift+Alt+V**。

| 状态 | macOS | Windows |
| --- | --- | --- |
| 通用 | [![Mac 通用](settings-evidence-2026-11-23/macos/general.png)](settings-evidence-2026-11-23/macos/general.png) | [![Windows 通用](settings-evidence-2026-11-23/windows/settings-general.png)](settings-evidence-2026-11-23/windows/settings-general.png) |
| 隐私 | [Mac 截图](settings-evidence-2026-11-23/macos/privacy.png) | [Windows 截图](settings-evidence-2026-11-23/windows/settings-privacy.png) |
| 键盘快捷键 | [Mac 截图](settings-evidence-2026-11-23/macos/shortcuts.png) | [Windows 截图](settings-evidence-2026-11-23/windows/settings-shortcuts.png) |
| MCP 与 AI 工具 | [Mac 截图](settings-evidence-2026-11-23/macos/mcp.png) | [Windows 截图](settings-evidence-2026-11-23/windows/settings-mcp.png) |

两端使用左侧分类、蓝色选中态、右侧圆角卡片和分组内分隔线。Windows 保留原生标题栏，复用了同一侧栏和设置样式。Mac 截图来自隔离运行的原生应用，Windows 截图由烟测在原生 WPF 窗口里捕获。

## Windows 交互

| 操作 | 行为 | 图片 |
| --- | --- | --- |
| 选择粘贴到剪贴板 | Enter 或双击把项目复制到系统剪贴板；可开启文本项目的纯文本粘贴 | [选中状态](settings-evidence-2026-11-23/windows/settings-clipboard-destination.png) |
| 缩短保留期限 | 该测试包默认「永久」，缩短期限时先确认。当前候选改为按 macOS 提交时机保存，并提供中间期限 | [该版确认弹层](settings-evidence-2026-11-23/windows/settings-retention-confirmation.png) · [当前对照](panel-interaction-retest-2026-11-26.md#保留历史滑条) |
| 删除历史 | 焦点默认在「取消」。确认后清空历史，已分组项目仍保存在分组中 | [确认弹层](settings-evidence-2026-11-23/windows/settings-clear-confirmation.png) · [完成后](settings-evidence-2026-11-23/windows/settings-after-clear.png) |
| 排除应用 | 选择应用可执行文件，后续采集按可识别的来源路径排除；启用独立的私密标记开关可跳过系统标记内容 | [隐私页](settings-evidence-2026-11-23/windows/settings-privacy.png) |

Windows 从托盘后台运行，登录启动使用当前用户的 Windows 启动项。屏幕共享开关只作用于历史面板，取决于共享工具是否支持 Windows 窗口捕获排除。来源应用需要主动标记私密内容，远程剪贴板转发可能只暴露中转进程。[Windows 窗口捕获文档](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-setwindowdisplayaffinity) · [Windows 剪贴板格式文档](https://learn.microsoft.com/en-gb/windows/desktop/dataxchg/clipboard-formats)

键盘页显示 Windows 当前快捷键。自定义录入、Stack、iCloud 同步和本地 MCP 服务尚未移植。

## 验证

Core 160 项通过，覆盖旧数据库升级、历史期限、分组保留和重新复制后恢复至历史。四个工程编译通过，NSIS 安装包解包后 480 个文件与 x64 发布目录逐项哈希一致。安装包名称为 `Pasto-Windows-0.1.0-x64-Setup.exe`，SHA256 为 `34d511553d9e71377ca0b03a6d1ff020dd439b8de4b2f7a7811b97d244c2cace`。

Windows Server 2025 上以最终安装包通过安装、启动、运行保护、卸载及 57 项烟测。设置覆盖打开窗口、四个标签、粘贴偏好写入、保留期限、确认和取消清空、私密剪贴板标记，以及实际发送 `Ctrl+,` 的设置命令。粘贴偏好的应用接线已实现，本轮 Windows 烟测验证了保存及原有剪贴板读写。[安装日志](settings-evidence-2026-11-23/windows/validation.txt) · [烟测日志](settings-evidence-2026-11-23/windows/smoke.txt)

Windows 10／11 客户端、实际登录启动、应用排除选择器与第三方会议软件的捕获结果、多屏 DPI 仍待复测。
