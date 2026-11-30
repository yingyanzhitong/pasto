# 主面板反向动画复验

![滑出期间重新唤起的双端画面](apponfly-panel-reversal-evidence-2026-11-27/panel-reversal-comparison.png)

Windows 使用上一轮同一个安装程序，SHA-256 为 `045ff8014b30e6e1e51ba3e1d8de5687ca2d0df16910a03efe0d0eb68944279e`。用例在实际收起动画的位移更新后触发重开，保留 3 次独立的桌面像素取证。三次重开分别发生在关窗输入后 107.48、83.78、133.13 毫秒，截取到反向时分别露出 90.4%、80.2%、57.1%。验证了重开调用和同一次调度内重复重开都保留当前位移，随后桌面实际露出增加并恢复全幅。安装、全局热键、连续开关、MCP 读写和卸载均通过。[Windows 位移与像素日志](apponfly-panel-reversal-evidence-2026-11-27/windows/primary-motion.txt) · [退出状态](apponfly-panel-reversal-evidence-2026-11-27/windows/exit-codes.json)

macOS 在隔离 AppKit 窗口调用实际控制器，测试程序仅把窗口定位和排序改为后台采集。三次重开取样的首个演示层位置保留触发时的 100.11、103.17、103.20 点位移，分别在重开后约 134.4、135.0、138.7 毫秒回到展开位置。图中的 macOS 中间帧由原生面板截图按实测演示层位移裁取，Windows 中间帧为合成桌面实拍。背景和两端取样进度各自独立。[macOS 原始位移序列](apponfly-panel-reversal-evidence-2026-11-27/macos/panel-motion-reversal-samples.json)

本轮真实热键至 Windows 卡片移动准备帧 176.62 毫秒，直接打开至移动准备帧 34.07 毫秒。请求与第一帧的耗时受打开路径和云桌面当时的负载影响。两项计时均在 Windows 端采集，浏览器输入和回传延迟另计。[全局热键日志](apponfly-panel-reversal-evidence-2026-11-27/windows/global-hotkey-priority.txt)
