# Pasto Windows 主面板交互对齐

2026-11-23。对照 macOS 1.0.8 的既有实拍和面板实现，更新 Windows 0.1.0 开发版。Windows 新包已构建，云端实测结果待补录。

| 操作 | macOS 对照 | Windows 本轮行为 | 实测缺口 |
| --- | --- | --- | --- |
| 添加标签 | [行内命名](interaction-evidence-2026-11-19/macos/07-group-create.png) · [已命名](interaction-evidence-2026-11-19/macos/08-group-named.png) | 点「+」进入行内命名，Enter 或点击编辑框外提交。点到不可聚焦的工具栏空白也提交，Esc 保留默认名称。 | 待回收 Enter 和点击空白两条路径的 Windows 截图及数据库断言。 |
| 切换标签 | [已选分组](rounded-evidence-2026-11-20/macos/group-selected.png) · [⌘+← / → 配置](settings-evidence-2026-11-23/macos/shortcuts.png) | 面板内默认 Ctrl+← / → 循环切换，可在设置里自定义。搜索框有焦点时也可切换。用 Mac 键盘操作 Chrome 云桌面时，可用 ⌃ Control 加方向键。若远程会话把 ⌘ 转成 Windows 键且将组合交给 Pasto，面板也接受该组合。 | 待回收双向切换截图。Chrome 远程转发 ⌘ 未验证。 |
| 面板动画 | [面板展开后的状态](interaction-evidence-2026-11-19/macos/01-history.png) · [进出动画源码](../../replica/Sources/Pasto/UI/ReplicaUIController.swift) | 沿屏幕下边缘滑入 150 毫秒、滑出 200 毫秒。收起途中重新唤起时，旧动画完成回调不会隐藏新打开的面板。 | macOS 引用帧是展开后的状态。Windows 入场和出场中间帧与流畅度待实测。 |
| 双击贴回原文本框 | [输入位置参考](interaction-evidence-2026-11-19/macos/16-paste-target.png) | 按双击命中的卡片取内容，回到唤起前的窗口并确认原输入焦点后再粘贴。目标已切换或系统阻止自动输入时保留复制结果。 | 待取得 Windows 记事本光标前后截图及单次插入断言。 |

后续构建已在 Windows Server 2025 收回安装、87 项界面烟测和记事本回贴证据，详见[后续复测](panel-response-2026-11-26.md)。

## 验证记录

- 五个工程构建通过，0 个警告、0 个错误。Core 回归通过 160 项。
- NSIS 包与 x64 自包含发布目录的 484 个文件逐项匹配。
- [Windows 界面烟测](../../windows/tests/Pasto.Windows.Tests/Program.cs) 覆盖双击命中的卡片、点击工具栏空白保存名称、搜索框内的双向切换、进出动画中间状态和收起途中重新打开。
- AppOnFly 在回传结果时断开，重新申请会话触发试用额度限制。未收到 Windows 测试日志或截图，本轮界面烟测、实机安装、记事本光标和动画截图待验收。上一版实测见[设置与 MCP 对照](settings-shortcuts-mcp-2026-11-23.md)和[双端逐项交互截图](interaction-matrix-2026-11-19.md)。

记事本复测使用合成文本 `before|after`，打开面板前将光标置于竖线之后。双击 `QA-paste-caret-2026` 卡片，预期文本严格等于 `before|QA-paste-caret-2026after`，焦点回到同一个输入控件。
