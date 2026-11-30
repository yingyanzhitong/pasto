# 主面板动画与连续开关复测

在同一轮 AppOnFly Windows Server 2025 x64 会话中，先用已验证的安装包复跑新的全幅采样用例，再根据日志更新动画实现。两次均从真实桌面读取 Windows 像素。macOS 1.0.8 使用已采集的原生滑动参考。[macOS 原始采样](panel-reference-evidence-2026-11-26/macos/panel-motion-samples.json)

## 更新取证程序后的基线

![macOS 原生动画与 AppOnFly 基线的实际桌面帧](apponfly-motion-evidence-2026-11-27/panel-motion-comparison.png)

滑出取得露出 **54.0%** 的帧。反向从 WPF 准备位置的 **28.9%** 露出开始，重新打开后取得桌面露出 **60.2%** 的帧，距反向请求 **119.08 ms**。采样随桌面露出比例下降和再次上升确认方向。[滑出原图](apponfly-motion-evidence-2026-11-27/primary-motion-close.png) · [反向原图](apponfly-motion-evidence-2026-11-27/primary-motion-reverse.png)

滑入首个全幅样本为请求后 **117.0 ms**、露出 **91.7%**，已越过中间帧验收范围。WPF 观测在 68.7 和 68.9 ms 的两个回调中，位移分别为 182.6 和 27.9 点。两次观测间隔约 0.2 ms。连续开关也未通过，同一调度内先打开再关闭时，未能立即藏起面板。[逐帧日志](apponfly-motion-evidence-2026-11-27/primary-motion.txt) · [连续开关错误](apponfly-motion-evidence-2026-11-27/panel-instant-toggle-error.txt) · [退出状态](apponfly-motion-evidence-2026-11-27/exit-codes.json)

历史写锁期间，进入未缓存分组和返回剪贴板分别为 **111.40 ms** 和 **59.37 ms**。均为单次样本，和上次结果共同记录云桌面的波动。[分组耗时](apponfly-motion-evidence-2026-11-27/group-page-switch.txt)

## 动画计时与首次显示

滑动仍由 WPF 渲染回调更新，进度改用单调时钟的实际经过时间。同一批送到的渲染回调只推进实际经过的时间，沿用 150 ms 滑入、200 ms 滑出及对应缓动。首次显示前先放置隐藏位置，完成窗口显示和焦点准备后才启动滑入，保留首帧前连续开关的同步关闭路径。[面板实现](../../windows/src/Pasto.Windows/PanelWindow.cs) · [桌面动画用例](../../windows/tests/Pasto.Windows.Tests/PrimaryPanelEvidence.cs)

## 新安装包桌面复测

![macOS 与新版 Windows 的滑入、滑出、反向和展开状态](apponfly-motion-retest-evidence-2026-11-27/panel-motion-comparison.png)

同一 AppOnFly 会话中，新候选三项定向用例均通过。实拍取到滑入露出 **43.8%**、滑出露出 **68.8%**、反向露出 **54.9%** 的帧。反向从 WPF 准备位置的 **19.9%** 露出开始，反向请求至截图为 **83.29 ms**。macOS 左列滑入和滑出图片来自原生视图与呈现层位移，同条件的反向参考仍待采集。[逐帧日志](apponfly-motion-retest-evidence-2026-11-27/primary-motion.txt) · [滑入原图](apponfly-motion-retest-evidence-2026-11-27/primary-motion-open.png) · [滑出原图](apponfly-motion-retest-evidence-2026-11-27/primary-motion-close.png) · [反向原图](apponfly-motion-retest-evidence-2026-11-27/primary-motion-reverse.png)

![macOS 与新版 Windows 连续开关与滑入时搜索的对比](apponfly-motion-retest-evidence-2026-11-27/panel-instant-toggle-comparison.png)

首帧前立即关闭、同一调度内重复打开、滑入时直接输入搜索均通过。复开到有位移的卡片准备帧为 **32.74 ms**，搜索到匹配结果的准备帧为 **229.52 ms**。独立动画用例的滑入全幅中间帧采样为 **664.53 ms**，包含窗口打开与桌面读取，采样尚未分段。历史写锁期间首次切入分组为 **254.04 ms**，返回剪贴板为 **66.01 ms**。上述为单次云桌面数据。动画可见性通过，冷启动、搜索和首次分组响应仍有明显延迟。[连续开关日志](apponfly-motion-retest-evidence-2026-11-27/panel-instant-toggle.txt) · [分组日志](apponfly-motion-retest-evidence-2026-11-27/group-page-switch.txt) · [退出状态](apponfly-motion-retest-evidence-2026-11-27/exit-codes.json)

应用、桌面测试均交叉编译通过，安装包逐项核对 1,608 个文件。Windows 实测通过安装、启动、MCP 读写、卸载和历史保留。两轮 R2 桶及来宾测试盘已删除。本机只更新固定测试盘。新安装包 SHA-256 为 `9b8a1d8b50f3e97097454a6bd2b133079c10e671d3c1581bcadac9179241abfd`。[Windows x64 安装包](../../windows/dist/Pasto-Windows-0.1.0-x64-Setup.exe) · [安装日志](apponfly-motion-retest-evidence-2026-11-27/installer.txt)
