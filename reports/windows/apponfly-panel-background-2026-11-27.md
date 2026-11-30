# Windows 主面板底色对齐

## 差异来源

分组对照图的浅色面板留白在 macOS 三张原图中为 `#FFFFFF`。旧版 Windows 对应 PNG 的同一区域使用 RGB `#B4B4B4`、Alpha 235。旧版 Windows 的桌面合成用例在 `#F0F0F0` 背景上取样为 `#B9B9B9`。这三个分组状态均存在同样的配色偏差。macOS 在另一张隔离原生窗口截图中为 `#ACACAC`，表明浅色外观的实际表现也受采集背景影响。[macOS 分组原图](panel-reference-evidence-2026-11-26/macos/group-page-switch-history.png) · [旧版 Windows 分组原图](apponfly-card-reuse-evidence-2026-11-27/group-page-switch-history.png) · [旧版 Windows 桌面取样](apponfly-candidate-evidence-2026-11-27/panel-composed-light.png) · [macOS 另一背景原图](apponfly-panel-reversal-evidence-2026-11-27/macos/panel-motion-expanded.png)

## 修改

浅色模式打开透明效果时，使用白色基色与 176／255 的不透明度，明亮背景上接近白色，暗底保留透色。关闭透明效果时，浅色使用 `#FAFAFA` 实色。首次构建与后续外观更新共用同一绘制入口。背景来自冻结的 WPF 画刷，沿现有 26 点连续圆角裁剪，无需截图、逐帧取色或额外等待。深色仍使用对应的独立配色。[绘制入口](../../windows/src/Pasto.Windows/PanelWindow.Backdrop.cs) · [桌面像素检查](../../windows/tests/Pasto.Windows.Tests/PanelBackdropEvidence.cs)

默认路径提供半透明合成，Windows 试验亚克力曾在 AppOnFly 合成为均一灰色。该材质保持测试开关。后续在相同底色下复拍 macOS，量出了两端的模糊和颜色差值。[试验亚克力像素记录](apponfly-candidate-2026-11-27.md#圆角背景) · [同底实测](panel-material-2026-11-27.md)

## Windows 实测

![剪贴板、首次切入分组和返回剪贴板的双端对照](apponfly-panel-background-evidence-2026-11-27/panel-background-comparison.png)

AppOnFly 使用 Windows Server 2025 x64。在亮暗分屏的真桌面截图里，亮区 `#F0F0F0` 上的面板由旧版的 `#B9B9B9` 改为 `#FAFAFA`。同一个新版面板在暗区 `#101010` 上实测 `#B5B5B5`，两个圆角外的像素与各自原背景一致。深色实色在蓝橙背景两边均为 `#2C2C2C`。透明度及深浅色切换后保留选区、键盘焦点和连续圆角。默认透明层在双色交界处保留清晰边界，玻璃模糊仍有差异。[亮暗分屏原图](apponfly-panel-background-evidence-2026-11-27/windows/shell-light-neutral-desktop.png) · [像素日志](apponfly-panel-background-evidence-2026-11-27/windows/shell-appearance-pair.txt)

分组图的 Windows PNG 来自安装版实际 WPF 控件，透明区域统一用 `#F0F0F0` 合成。三种状态的面板空白分别从旧版 `#B9B9B9` 变为新版 `#FAFAFA`，macOS 原生参考为 `#FFFFFF`。背景实拍与控件图都保留原文件。首次切入分组 **57.41 毫秒**，首次返回 **35.30 毫秒**。后续各八次切换的中位数为 **13.15** 和 **12.38 毫秒**。全局热键到卡片移动准备帧 **117.93 毫秒**。这些计时在 Windows 内采集。[三状态取样](apponfly-panel-background-evidence-2026-11-27/panel-pixels.json) · [分组日志](apponfly-panel-background-evidence-2026-11-27/windows/group-page-switch.txt) · [热键日志](apponfly-panel-background-evidence-2026-11-27/windows/global-hotkey-priority.txt)

安装、MCP 读写、外观、分组、全局热键、三次动画反向及卸载检查均通过。首次打包沿用了旧 MCP 组件，其读写烟测失败。重新构建后，应用和 MCP 的 Core 程序集哈希一致。原会话到期后，在独立试用桌面完整复测。应用与桌面用例编译通过，Core 630 项、MCP 本机烟测、官网和 OpenSpec 检查通过。临时 R2 对象及桶已删除。来宾已核对测试盘、回传压缩包、工作目录和安装注册项均已清理。本机复用固定测试盘。[首次打包失败日志](apponfly-panel-background-evidence-2026-11-27/package-retry/runner-error.txt) · [复验退出状态](apponfly-panel-background-evidence-2026-11-27/windows/exit-codes.json) · [安装日志](apponfly-panel-background-evidence-2026-11-27/windows/installer.txt) · [动画日志](apponfly-panel-background-evidence-2026-11-27/windows/primary-motion.txt)

[Windows x64 安装包](../../windows/dist/Pasto-Windows-0.1.0-x64-Setup.exe) SHA-256 为 `d3b0cf155ee544fee9cb9f8bab9bbfca98724439b3203cdfcb89b2882782360b`。
