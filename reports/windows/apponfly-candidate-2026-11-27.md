# Pasto Windows 样式、交互和性能对齐报告

后续已在同一 AppOnFly 会话对新候选复测动画与连续开关。见[最新动画复测与实际帧](apponfly-motion-2026-11-27.md)。

2026 年 11 月 27 日在 Chrome 的 AppOnFly 桌面测试 Pasto 0.1.0 x64 安装版。系统为 Windows Server 2025 Standard，构建号 26100。对照图左侧使用已采集的 macOS 1.0.8 原生参考，右侧使用本轮 Windows 截图。每张图标明两端数据、背景或取样条件的差异。[测试环境](apponfly-candidate-evidence-2026-11-27/environment.json) · [Windows x64 安装包](../../windows/dist/Pasto-Windows-0.1.0-x64-Setup.exe)

## 安装与测试范围

15 项桌面用例通过 **13 项**。未通过的是滑入与反向的中间帧取证，以及远程桌面的试验亚克力合成。安装、启动、MCP 握手与数据读写、运行中卸载保护、卸载和本地历史保留均通过。Windows 校验了测试盘、安装程序和已安装组件的 SHA-256。Windows 10／11 实机兼容性和性能仍待验收。[逐项退出状态](apponfly-candidate-evidence-2026-11-27/exit-codes.json) · [安装与 MCP 日志](apponfly-candidate-evidence-2026-11-27/installer.txt) · [安装后组件哈希](apponfly-candidate-evidence-2026-11-27/candidate-files.json)

## 分组创建和改名

![两端新建分组的编辑、Enter 保存和点击空白保存](apponfly-candidate-evidence-2026-11-27/group-create-comparison.png)

现在点击加号按钮边缘也能进入行内编辑。输入后按 Enter 和点击面板空白均保存，提交至准备帧分别为 **24.06 ms** 和 **41.33 ms**。双击现有标签改名、Escape 取消、再次编辑并保存也通过。[原始日志](apponfly-candidate-evidence-2026-11-27/primary-group-name.txt) · [改名中](apponfly-candidate-evidence-2026-11-27/primary-group-name-double-click-editing.png) · [取消后](apponfly-candidate-evidence-2026-11-27/primary-group-name-double-click-canceled.png) · [保存后](apponfly-candidate-evidence-2026-11-27/primary-group-name-double-click-saved.png)

## 快捷键切换分组

![历史写锁期间，两端剪贴板与分组的首屏切换](apponfly-candidate-evidence-2026-11-27/group-page-comparison.png)

Windows 用 Ctrl+← / →，macOS 用 Command+← / →。Windows 双向切换、首尾循环、搜索框继续接收方向键均通过。普通切换至准备帧为 **20.49–60.62 ms**。历史写锁期间，切入未缓存分组为 **149.21 ms**，返回剪贴板为 **49.88 ms**。上轮分别为 165.56 ms 和 69.08 ms。两个批次各取单次样本，首次切入仍存在可感知延迟。[键盘状态对比](apponfly-candidate-evidence-2026-11-27/group-navigation-comparison.png) · [普通切换日志](apponfly-candidate-evidence-2026-11-27/primary-group-keys.txt) · [持锁切换日志](apponfly-candidate-evidence-2026-11-27/group-page-switch.txt)

## 面板动画

![滑入、滑出、反向与完全展开的已采集状态](apponfly-candidate-evidence-2026-11-27/panel-motion-comparison.png)

滑入在 **28.6 ms** 的 WPF 准备帧已露出约 **24.4%**，之后又记录到多个中间位置。桌面列探测先读到 **84.6%**，随后全幅采样已到 **99.7%**，未保存滑入中间图。滑出保存了露出 **28.4%** 的中间图。反向用例未在桌面露出比例和 WPF 位移同时满足条件时触发反向，因此也缺少截图。两条路径的桌面动画验收仍待通过。[WPF 位移与桌面读数](apponfly-candidate-evidence-2026-11-27/primary-motion.txt) · [缺失截图清单](apponfly-candidate-evidence-2026-11-27/primary-motion-missing-screenshots.txt)

## 双击回贴

![原编辑控件插入文字和替换选区的前后图](apponfly-candidate-evidence-2026-11-27/native-paste-comparison.png)

历史写锁期间，双击卡片正文在原光标插入，双击卡头替换原选区，两条路径均只贴一次且恢复原编辑框焦点。鼠标松开到文字改变为 **110.78 ms** 和 **58.09 ms**。准备回贴时按 Escape 或再次按面板唤起键，原编辑框和选区保留。[回贴日志](apponfly-candidate-evidence-2026-11-27/primary-native-paste.txt) · [取消回贴前后图](apponfly-candidate-evidence-2026-11-27/paste-dismiss-comparison.png)

## 圆角背景

![macOS 玻璃与 Windows 默认灰底、试验亚克力的桌面截图](apponfly-candidate-evidence-2026-11-27/native-backdrop-comparison.png)

默认灰底通过了圆角、蓝橙桌面透色、透明效果关闭和恢复的检查。试验亚克力窗口的原生裁剪区已排除四角，焦点和选区保持。AppOnFly 的屏幕合成仍把四角显示为 `#D3D3D3`，11 个边界采样点均为 `#C5C5C5`，看不到模糊过渡。实际玻璃材质尚未与 macOS 对齐。[圆角与像素日志](apponfly-candidate-evidence-2026-11-27/panel-native-backdrop.txt) · [默认实色](apponfly-candidate-evidence-2026-11-27/panel-composed-opaque.png) · [恢复默认半透明](apponfly-candidate-evidence-2026-11-27/panel-composed-restored.png)

## 工具栏、分组菜单和卡片来源

| 检查 | Windows 实测 | 对比图 |
| --- | --- | --- |
| 工具栏圆角底色 | 深浅选中、悬停和按压通过。悬停 31.58 ms，按压 15.40 ms | [工具栏](apponfly-candidate-evidence-2026-11-27/toolbar-comparison.png) |
| 分组右键菜单 | 空分组、有卡片分组、删除确认和颜色子菜单通过。菜单准备帧为 97.28 ms 和 14.70 ms | [分组菜单](apponfly-candidate-evidence-2026-11-27/group-menu-comparison.png) |
| 来源应用图标 | 预设色、采样色、图标缺失及紧凑卡头通过。已有位图和来源图标回绑为 17.48 ms | [来源图标](apponfly-candidate-evidence-2026-11-27/source-icon-comparison.png) |
| 主面板与 Stack 热键 | 有后台任务排队时两种热键均能唤起，准备帧为 156.72 ms 和 115.89 ms | [唤起状态](apponfly-candidate-evidence-2026-11-27/global-hotkey-comparison.png) |

## 设置与 Windows MCP

![MCP 设置页、深浅色配置弹窗和复制完成状态](apponfly-candidate-evidence-2026-11-27/settings-mcp-comparison.png)

配置弹窗的焦点、复制、窄窗、取消及重新打开通过。Windows 版包含本地 MCP 服务，安装检查执行了握手和数据读写。快捷键支持录制、取消和保存，默认 **Shift+Alt+V**。隐私设置的排除应用用例通过添加、滚动、选择、删除和后台保存，添加与移除的准备帧分别为 11.79 ms 和 11.02 ms。[快捷键对比](apponfly-candidate-evidence-2026-11-27/settings-shortcuts-comparison.png) · [隐私对比](apponfly-candidate-evidence-2026-11-27/settings-privacy-comparison.png) · [MCP 设置日志](apponfly-candidate-evidence-2026-11-27/settings-mcp.txt)

## 测试介质与空间

测试盘为 264,019,968 字节，SHA-256 为 `82a4b975f259be6c73e4eb2526a0b7fac1c4bb90d86fefc56703e2687baff82b`。R2 临时对象在来宾机校验后即删除，签名下载地址已失效。回传 ZIP 为 1,106,025 字节，共 103 项证据，SHA-256 `504f29bbe13ca1ecc5b0836076d9031c605630b3f31c5f311a1f9d5aaaed9925` 和来宾端一致。回传完成后临时 R2 桶、来宾测试盘和结果 ZIP 均已删除。本机继续使用同一个固定测试盘，仅在报告目录保留日志和截图。[R2 私有桶说明](https://developers.cloudflare.com/r2/buckets/create-buckets/) · [R2 限时下载链路](https://developers.cloudflare.com/r2/api/s3/presigned-urls/)
