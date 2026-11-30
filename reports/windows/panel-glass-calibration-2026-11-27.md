# 主面板浅色玻璃校准

后续补充了深色同底校准，并给两种主题的桌面用例加入背景实时换色检查。[深色原图及响应检查](panel-dark-glass-2026-11-27.md)

![macOS 玻璃原生截图与 Windows 材质计算对照](panel-material-calibration-evidence-2026-11-27/panel-glass-calibration-comparison.png)

## 色彩与模糊

用先前亮暗及蓝橙底色确定浅色玻璃的颜色矩阵，再测 16 个追加底色作为验证集，包含灰阶、饱和色和混合色。macOS 捕获同一窗口、同一位置的纯底及玻璃合成帧，在各色块中心取样，采集前后的前台应用相同。重新采集旧的两组对照，取样行与上轮逐字节一致。使用测试代码中的同一组矩阵计算候选颜色。以 0 至 255 为单位，当前 Windows 半透明配方与 macOS 的平均通道误差为 **13.85**，最大 **88**。候选计算值的平均误差为 **0.21**，最大 **1**。图中的 Windows 色块由配方计算，既有 Windows 桌面实拍可在同底报告查看。[macOS 纯底](panel-material-calibration-evidence-2026-11-27/macos/panel-material-swatches-matte.png) · [macOS 合成原图](panel-material-calibration-evidence-2026-11-27/macos/panel-material-swatches-composed.png) · [逐色取样与模型值](panel-material-calibration-evidence-2026-11-27/calibration.json) · [既有场景复测](panel-material-calibration-evidence-2026-11-27/macos/baseline-regression.log) · [双端真实桌面同底报告](panel-material-2026-11-27.md)

颜色矩阵保留背景色相，将输入亮度与色度分别映射为浅色玻璃的透色。根据同底蓝橙阶跃的 22.2 像素过渡宽度，候选高斯模糊标准差设为 **8.66 DIP**。用离散高斯模拟验算 15 条新色块边界，每条在中心两侧各取 28 像素，平均通道误差 0.75，最大 12。该偏差出现在渐变内部，仍需结合 Windows 合成结果核对。[矩阵验算源码](../../windows/src/Pasto.Windows/PanelGlassMaterial.cs) · [取证程序](panel-reference-evidence-2026-11-26/CaptureMacReferences.swift) · [Direct2D 模糊](https://learn.microsoft.com/en-us/windows/win32/direct2d/gaussian-blur) · [Direct2D 矩阵](https://learn.microsoft.com/en-us/windows/win32/direct2d/color-matrix)

## Windows 验证范围

新增桌面用例按宿主背景画刷、高斯模糊、颜色矩阵的顺序创建 Windows Composition 效果。控制色确认圆角背景窗实际参与合成。切换到候选后保存同一场景，并在同一张截图核对圆角外的背景色、分界线和两端色值。用例还记录效果构造和挂接时间，并验证选区及键盘焦点。主机使用现有 CsWinRT 投影核对三个接口的导出以及该桥接的 9 个 ABI 槽位。Windows 应用和桌面用例交叉编译通过，0 个警告或错误。[Windows 探针](../../windows/src/Pasto.Windows/PanelHostComposition.cs) · [合成器接口桥接](../../windows/src/Pasto.Windows/CompositionEffectDescription.cs) · [像素验收](../../windows/tests/Pasto.Windows.Tests/PanelBackdropEvidence.cs) · [Windows SDK 接口](https://learn.microsoft.com/en-us/windows/win32/api/windows.graphics.effects.interop/nn-windows-graphics-effects-interop-igraphicseffectd2d1interop)

AppOnFly 本轮两次返回试用限额。Windows 新效果的实际合成、激活与首帧耗时仍待桌面验证。候选放在独立桌面用例中，安装程序沿用已验证的版本。本地复用同一张测试盘，SHA-256 为 `bc6fa16556daa3a4b589551924a7f35d7d27fb7459e407dc168c05f54f4fb074`。[已有安装版结果](apponfly-panel-background-2026-11-27.md)
