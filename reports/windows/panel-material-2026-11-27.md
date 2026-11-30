# 主面板材质同底对照

用同底数据建立的颜色矩阵已在额外 16 种底色上验算，并接入 Windows 合成器测试用例。[校准及验证范围](panel-glass-calibration-2026-11-27.md)

![macOS 与 Windows 同底合成截图及蓝橙分界放大](panel-material-evidence-2026-11-27/panel-material-comparison.png)

## 同底结果

两端分别使用亮暗和蓝橙底层窗口，面板内都是两张合成文本卡片。macOS 26.2 使用 Pasto 的实际 AppKit 面板与系统玻璃。在 1× 显示器上对齐面板和纯色窗口，只捕获这两扇窗口。采到了纯底和配对合成帧，并验证前台应用及焦点未被改变。Windows 为已经跑过安装、卸载和交互验证的 AppOnFly x64 桌面实拍，比例为 96 DPI。两端窗口总宽不同，下方局部图均裁同样宽度的交界像素。Windows 原图右下角有测试通知，取样区域位于工具栏留白内。[macOS 亮暗原图](panel-material-evidence-2026-11-27/macos/panel-material-neutral-composed.png) · [macOS 蓝橙原图](panel-material-evidence-2026-11-27/macos/panel-material-split-composed.png) · [Windows 亮暗原图](apponfly-panel-background-evidence-2026-11-27/windows/shell-light-neutral-desktop.png) · [Windows 蓝橙原图](apponfly-panel-background-evidence-2026-11-27/windows/shell-light-translucent.png)

| 底层 | macOS 远离边界的底色 | Windows 远离边界的底色 | macOS 过渡宽度 | Windows 过渡宽度 |
| --- | --- | --- | ---: | ---: |
| `#F0F0F0` / `#101010` | `#F2F2F2` / `#B1B1B1` | `#FAFAFA` / `#B5B5B5` | 22.0 px | 0.8 px |
| `#144696` / `#B4783C` | `#A2C2F6` / `#F3CCA5` | `#B6C6DE` / `#E8D5C3` | 22.2 px | 0.8 px |

在距上缘 15 像素的同一水平线上，把像素的 RGB 投影到左右端点连线上，用相邻像素线性插值求 10% 到 90% 的距离。两个 macOS 场景各有 22 个中间像素，Windows 直边没有中间像素，0.8 px 来自相邻两个像素的插值。四个圆角外均保留各自的背景原色。匹配这两组 macOS 颜色需要不同的叠色与透出量。[逐像素取样](panel-material-evidence-2026-11-27/samples.json) · [取证程序](panel-reference-evidence-2026-11-26/CaptureMacReferences.swift) · [Apple 窗口筛选文档](https://developer.apple.com/documentation/screencapturekit/sccontentfilter/init%28display%3Aincluding%3A%29)

## Windows 合成器探针

桌面用例复用现有连续圆角的背景窗，关闭该测试窗的系统亚克力后，挂接 Windows Composition 目标。先用纯色验证目标确实画到面板下方，再改用宿主背景画刷，记录圆角、颜色和交界过渡。像素取样在桌面用例里进行。该测试还修复了原生材质回退检查引用旧灰底透明度的问题，现在检查是否恢复同一个主题画刷。[合成器探针](../../windows/src/Pasto.Windows/PanelHostComposition.cs) · [桌面用例](../../windows/tests/Pasto.Windows.Tests/PanelBackdropEvidence.cs) · [微软宿主画刷说明](https://learn.microsoft.com/en-us/uwp/api/windows.ui.composition.compositor.createhostbackdropbrush)

应用和测试交叉编译通过，0 个警告或错误。AppOnFly Portal 返回试用额度已用尽，没有运行新探针。已确认来宾未收到本轮测试盘，临时 R2 对象和桶已清除。正式测试安装包仍为上一轮已经验收的同一文件。本轮只更新同名固定测试盘，镜像 SHA-256 为 `e33f5372f3b554eb01743e51aee37e88c711f179d0fc24c31585f767aa759583`。背景画刷能否在 Windows 桌面保留实际模糊、合成角部及打开速度，仍需桌面实测。[已有安装版验证](apponfly-panel-background-2026-11-27.md)
