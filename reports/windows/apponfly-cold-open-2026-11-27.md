# Windows 主面板首次打开分段复测

在同一 AppOnFly Windows Server 2025 x64 会话运行安装版 Pasto。窗口阶段以进入打开调用为起点，逐段记录原生句柄、工作区定位、显示、激活、键盘钩子和焦点。真实热键用例经过正式控制器与预读路径。直接面板用例另以桌面像素记录滑动过程。两种路径分别保留耗时。[来宾环境](apponfly-cold-open-stages-evidence-2026-11-27/environment.json)

## 基线

![macOS 原生参考与 Windows 首开基线](apponfly-cold-open-stages-evidence-2026-11-27/panel-open-comparison.png)

| 路径 | 原生句柄 | 定位 | 显示 | 激活 | 键盘钩子 | 焦点 | 启动滑入 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 正式热键，首屏预读完成 | 0.56 ms | 0.00 ms | **97.27 ms** | 16.95 ms | 0.84 ms | 8.81 ms | 6.06 ms |
| 直接打开，首屏预读完成 | 0.59 ms | 0.01 ms | 19.94 ms | 0.04 ms | 0.58 ms | 0.78 ms | 0.25 ms |

正式热键到第一张卡片移动准备帧为 **216.16 ms**。直接打开用时 **22.63 ms**，第一移动准备帧 **43.54 ms**。此路径第一次全幅桌面复制另耗时 **54.82 ms**，取到露出 **43.8%** 的滑入截图是请求后 **130.33 ms**。连续开关、滑入、滑出和反向在本批通过。相同安装版不同打开方式与云桌面负载产生的差异较大。[正式热键分段](apponfly-cold-open-stages-evidence-2026-11-27/global-hotkey-priority.txt) · [直接打开与桌面像素记录](apponfly-cold-open-stages-evidence-2026-11-27/primary-motion.txt) · [退出状态](apponfly-cold-open-stages-evidence-2026-11-27/exit-codes.json)

## 提前挂接视图

WPF 的 `EnsureHandle` 预建原生句柄，首次 `Show` 仍负责挂接根视图并初始化布局。候选在首屏读出后以后台优先级挂接视图。准备过程让窗口保持全透明、鼠标穿透、不激活，完成后隐藏。实际唤起时如果窗口已激活，直接交接卡片或搜索焦点。[WPF 首次挂接路径](https://github.com/dotnet/wpf/blob/v10.0.0/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Window.cs#L4933) · [Windows 面板打开及预热代码](../../windows/src/Pasto.Windows/PanelWindow.cs)

## 预热版桌面结果

![macOS 原生参考与 Windows 预热版打开、连续开关和输入](apponfly-cold-open-warmup-evidence-2026-11-27/panel-open-comparison.png)

真实热键用例确认根视图在首个热键前已挂接。预热过程未激活面板，原窗口始终保有前台焦点。连续开关、滑入滑出、反向、分组切换均通过。[热键日志](apponfly-cold-open-warmup-evidence-2026-11-27/global-hotkey-priority.txt) · [桌面帧日志](apponfly-cold-open-warmup-evidence-2026-11-27/primary-motion.txt)

| 单次采样 | 基线 | 预热版 |
| --- | ---: | ---: |
| 正式热键至卡片移动准备帧 | 216.16 ms | 105.14 ms |
| 正式热键路径的窗口显示 | 97.27 ms | 62.22 ms |
| 直接打开调用 | 22.63 ms | 5.76 ms |
| 直接打开至移动准备帧 | 43.54 ms | 10.89 ms |
| 直接打开至中间画面截图 | 130.33 ms | 77.59 ms |

预热版独立进程回贴用例在唤起阶段超时，未进入双击操作。原用例固定等待 210 ms 后可能再次发送切换热键。后续检查延长首次唤起的观测时间，并在重试前区分窗口存在、窗口可见及前台焦点。实际激活条件使用原生前台句柄。[独立进程错误](apponfly-cold-open-warmup-evidence-2026-11-27/primary-native-paste-error.txt) · [五项退出状态](apponfly-cold-open-warmup-evidence-2026-11-27/exit-codes.json)

## 独立进程焦点复跑

原会话内，前台句柄修正版从真实热键到卡片移动准备帧为 **119.04 ms**，窗口显示为 **58.96 ms**。本次前台激活仍用时 **25.72 ms**。独立进程双击准确回到原光标与原选区，各输入一次，松开鼠标到原控件文字变化分别为 **123.23 ms** 和 **50.90 ms**。两条路径均有前后原图。用例清理时临时 `history.db` 遇到共享冲突，退出码仍为 1。测试清理增加只针对 Windows 文件共享或锁冲突的限时重试。[正式热键日志](apponfly-cold-open-focus-evidence-2026-11-27/global-hotkey-priority.txt) · [回贴日志](apponfly-cold-open-focus-evidence-2026-11-27/primary-native-paste.txt) · [清理错误](apponfly-cold-open-focus-evidence-2026-11-27/primary-native-paste-error.txt)

## 最终安装包复验

![macOS 与最终 Windows 安装包的打开和输入截图](apponfly-cold-open-final-evidence-2026-11-27/panel-open-comparison.png)

在新的 AppOnFly 会话复验同一个前台句柄修正版。真实热键协同、首帧前关闭与连续唤起、分组切换、独立进程双击回贴及测试目录清理均通过。视图预热仍保留原窗口焦点。热键至移动准备帧为 **122.88 ms**，窗口显示 **34.61 ms**，前台激活 **24.55 ms**。直接打开至移动准备帧为 **37.91 ms**，取到滑入全幅帧为 **131.59 ms**。这些是另一台云桌面的单次样本。[阶段日志](apponfly-cold-open-final-evidence-2026-11-27/global-hotkey-priority.txt) · [桌面动画](apponfly-cold-open-final-evidence-2026-11-27/primary-motion.txt) · [退出状态](apponfly-cold-open-final-evidence-2026-11-27/exit-codes.json)

双击原光标插入和替换原选区的松键到文字变化分别为 **171.94 ms** 和 **46.79 ms**，焦点与相邻输入框均通过检查。[热键与回贴对比图](apponfly-cold-open-final-evidence-2026-11-27/panel-focus-comparison.png) · [光标前](apponfly-cold-open-final-evidence-2026-11-27/native-paste-caret-before.png) · [光标后](apponfly-cold-open-final-evidence-2026-11-27/native-paste-caret-after.png) · [选区前](apponfly-cold-open-final-evidence-2026-11-27/native-paste-selection-before.png) · [选区后](apponfly-cold-open-final-evidence-2026-11-27/native-paste-selection-after.png)

最终批次取得滑入、滑出和完全展开截图，反向用例未满足中间位置触发条件，导致五项定向检查通过四项。基线与预热版曾取得反向原图，稳定性仍待验证。[最终批次的缺图清单](apponfly-cold-open-final-evidence-2026-11-27/primary-motion-missing-screenshots.txt) · [预热版反向原图](apponfly-cold-open-warmup-evidence-2026-11-27/primary-motion-reverse.png)

最终安装包通过安装、启动、MCP 读写、卸载与历史保留，1,608 个包内文件逐项校验通过。最终测试盘只更新测试清理用例，安装程序哈希保持一致。四批私有 R2 临时桶和来宾测试盘在回传后移除。本机继续使用同一个固定测试盘。[Windows x64 安装包](../../windows/dist/Pasto-Windows-0.1.0-x64-Setup.exe) · [安装日志](apponfly-cold-open-final-evidence-2026-11-27/installer.txt)
