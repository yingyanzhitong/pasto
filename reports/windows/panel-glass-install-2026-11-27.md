# Windows 主面板背景对齐

![macOS 与 Windows 主面板背景实拍及深浅候选的参数对照](panel-glass-install-evidence-2026-11-27/panel-background-comparison.png)

## 同一底图的差异

截图中的灰白差异涉及底层内容、透色和模糊。使用同一蓝橙底图以及各自系统的桌面合成截图，macOS 浅色玻璃两端为 `#A2C2F6` 和 `#F3CCA5`，旧 Windows 半透明底为 `#B6C6DE` 和 `#E8D5C3`。以颜色变化的 10% 到 90% 计算，macOS 的交界宽度为 22.2 像素，Windows 为 0.8 像素。Windows 值来自相邻像素插值，实际没有中间过渡像素。[两端同底实拍及数据](panel-material-2026-11-27.md)

图中的 Windows 深色旧配方和深浅色候选色带均为参数计算。macOS 深色玻璃的同底交界实测为 22.52 像素。候选浅色标准差为 8.66 DIP，深色为 8.79 DIP。[浅色校准](panel-glass-calibration-2026-11-27.md) · [深色校准](panel-dark-glass-2026-11-27.md)

## Windows 候选安装版

面板在隐藏预热阶段建立辅助材质层。展开到位后，Windows Composition 对底层应用相应主题的模糊和颜色矩阵。材质层沿用面板连续圆角，进入收起、改变高度或禁止屏幕共享显示时立即隐藏。Windows 11 22H2 以上可用 `PASTO_QA_NATIVE_BACKDROP=calibrated` 启用候选。默认由系统深浅色和透明度控制主题底色。[实现](../../windows/src/Pasto.Windows/PanelWindow.Backdrop.cs) · [合成器](../../windows/src/Pasto.Windows/PanelHostComposition.cs) · [使用方法](../../windows/README.md)

固定测试盘的 `panel-calibrated-lifecycle` 用例覆盖隐藏预热、首次打开、深浅切换、屏幕共享开关及反向重开。截图采集自合成桌面，同时检查底色、模糊宽度、圆角和卡片焦点。应用和测试 x64 交叉编译通过，安装包的 1,608 个文件及固定镜像清单已校验。Chrome 中的 AppOnFly 提示试用额度已达上限，因此本轮没有新的 Windows 合成截图或响应数据。[桌面用例](../../windows/tests/Pasto.Windows.Tests/PanelBackdropEvidence.cs) · [候选安装程序](../../windows/dist/Pasto-Windows-0.1.0-x64-Setup.exe)

安装包 SHA-256 为 `08ddc27db4bdf49a2f170c6a0091c7e9c3c4e265c80db49561a2fae0a195e27a`。固定测试盘原位更新为 264,065,024 字节，SHA-256 为 `c0631c6a8804f2fa7251df761990403aaf29a3d2b5d8fbc71b5e6d909bba778b`。
