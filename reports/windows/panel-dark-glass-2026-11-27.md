# 主面板深色玻璃校准

![macOS 深色玻璃实拍与 Windows 两种配方计算对照](panel-material-dark-evidence-2026-11-27/panel-dark-calibration-comparison.png)

## 原生取样和拟合

在显示器的同一位置，用 Pasto 原生 Dark Aqua 面板覆盖纯色窗口并采集系统合成帧。采集前后前台应用一致。亮暗底上的面板实测为 `#606060` 与 `#252525`，蓝橙底上的面板实测为 `#153569` 与 `#643D16`。在 1× 屏两种底的 10% 到 90% 过渡分别为 23.20、22.52 像素。候选用蓝橙测量确定高斯标准差 8.79 DIP，沿用浅色候选的 8.66 DIP 和原颜色矩阵。[亮暗原图](panel-material-dark-evidence-2026-11-27/macos/panel-material-neutral-composed.png) · [蓝橙原图](panel-material-dark-evidence-2026-11-27/macos/panel-material-split-composed.png) · [像素与浅色回归数据](panel-material-dark-evidence-2026-11-27/calibration.json) · [Direct2D 高斯模糊](https://learn.microsoft.com/en-us/windows/win32/direct2d/gaussian-blur)

在 16 种灰阶、饱和与混合底色的中心，当前 Windows 深色半透明配方的计算平均通道误差为 34.73，最大 131。用测试代码里的深色矩阵计算，平均误差 0.10，最大 1。对 15 条色块分界各取中心两侧 28 像素，模拟的平均误差为 0.89，最大 13。图中两条 Windows 色带来自配方计算，macOS 色带来自原生截图取样。[纯底原图](panel-material-dark-evidence-2026-11-27/macos/panel-material-swatches-matte.png) · [macOS 原图](panel-material-dark-evidence-2026-11-27/macos/panel-material-swatches-composed.png) · [验算日志](panel-material-dark-evidence-2026-11-27/calibration.log) · [浅色验证](panel-glass-calibration-2026-11-27.md)

## Windows 桌面用例

深浅色都先采集控制色，再挂接对应矩阵和模糊。对颜色首次到达范围内及交换蓝橙后首次到达范围内分别计时，检查实际合成截图、两侧颜色、过渡宽度和圆角外像素。换底色复用同一个原生背景窗、画刷、键盘焦点和卡片选区。计时是已打开面板上对材料变化的观测，每 20 毫秒检查一次两侧像素。热键到面板首帧由实际启动用例另测。[Windows 桌面用例](../../windows/tests/Pasto.Windows.Tests/PanelBackdropEvidence.cs) · [深浅色矩阵](../../windows/src/Pasto.Windows/PanelGlassMaterial.cs)

应用和桌面用例交叉编译通过，0 个警告或错误。AppOnFly 仍返回试用限额，深浅候选的 Windows 合成图和响应耗时待实测。安装程序沿用已验证的 `d3b0cf155ee544fee9cb9f8bab9bbfca98724439b3203cdfcb89b2882782360b`。固定测试盘原位更新为 264,060,928 字节，SHA-256 为 `3b74e91ca37e2226760c1fea853134d607d4bbd843bbdf74689d39fed2fc900b`。[已验收安装版](apponfly-panel-background-2026-11-27.md)
