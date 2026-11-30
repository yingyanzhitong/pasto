# 主面板开合的玻璃背景

![macOS 原生参考帧与上一轮 Windows 实拍的滑入、展开及滑出对照](panel-glass-motion-evidence-2026-11-27/panel-glass-motion-comparison.png)

图中使用 macOS 原生面板参考帧及上一轮 AppOnFly Windows 安装版实拍。两端桌面和采样进度各自独立，图上的可见比例来自各自的采样日志。材质的同底颜色及模糊对照见上一轮报告。[macOS 位移和原图](panel-interaction-retest-2026-11-26.md#macos-部分露出参考画面) · [Windows 位移和原图](apponfly-panel-background-2026-11-27.md) · [同底材质](panel-glass-install-2026-11-27.md)

上轮候选到滑入结束才显示玻璃，并在滑出开始时恢复主题底色。新版让预热后的材质跟随滑入、滑出和反向重开。宿主窗口和玻璃画刷位置固定，按面板位移更新连续圆角裁切。同一个物理像素位置复用现有区域。完全收起或关闭屏幕共享显示时隐藏辅助窗口。改变面板尺寸时继续使用主题底色。[材质窗口实现](../../windows/src/Pasto.Windows/PanelAcrylicBackdrop.cs) · [开合调用](../../windows/src/Pasto.Windows/PanelWindow.cs) · [微软窗口裁切说明](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-setwindowrgn)

桌面用例新增滑入和滑出中间帧。它从同一张桌面截图检查面板露出比例、露出区域内的蓝橙玻璃颜色，以及上方未覆盖的原桌面。同时核对反向时的窗口句柄、当前位置和系统裁切区域，并在反向结束后检查卡片焦点。应用与用例 x64 交叉编译通过，0 个警告或错误。AppOnFly 当前仍提示试用额度已满，本轮候选的实际截图和输入到首帧的耗时待实测。[Windows 桌面用例](../../windows/tests/Pasto.Windows.Tests/PanelBackdropEvidence.cs)

[候选安装包](../../windows/dist/Pasto-Windows-0.1.0-x64-Setup.exe) SHA-256 为 `2f414fd496b016c2e39f3f968d77f09c8671d9628771d0611811eaf628fa73bb`。固定测试盘原位更新为 264,071,168 字节，SHA-256 为 `cc4b89c550ba1bde962a2c6fe7ba7ed7ec3055305589d99871f5d78fe24cf0f3`。
