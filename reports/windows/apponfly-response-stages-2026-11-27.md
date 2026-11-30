# Windows 分组与冷滑入分段测速

在 Chrome 的 AppOnFly Windows Server 2025 x64 上使用已安装的 Pasto 0.1.0。分组用例持有历史写锁，往返两个各 60 张卡片的首屏，验证共有记录、原选区规则和键盘焦点。数据读取从请求仓库到后台返回，列表更新从仓库返回算到最后一笔集合通知，准备帧为 WPF 首次准备显示正确卡片的画面。[测试环境](apponfly-response-stages-evidence-2026-11-27/environment.json) · [18 次切换日志](apponfly-response-stages-evidence-2026-11-27/group-page-switch.txt)

## 分组切换基线

![既有 macOS 原生参考与 Windows 分段测速版的首屏切换](apponfly-response-stages-evidence-2026-11-27/group-page-comparison.png)

| 场景 | 按键至标签 | 标签至读页 | 读页 | 读完至列表更新 | 列表更新至准备帧 | 总耗时 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 第一次切入分组 | 23.44 ms | 0.49 ms | 5.27 ms | 21.30 ms | 85.62 ms | 136.12 ms |
| 第一次返回剪贴板 | 6.54 ms | 0.12 ms | 4.98 ms | 19.92 ms | 73.85 ms | 105.41 ms |
| 暖切入分组中位数（8 次） | 2.59 ms | 0.10 ms | 0.91 ms | 10.03 ms | 61.17 ms | 76.37 ms |
| 暖返回剪贴板中位数（8 次） | 3.42 ms | 0.12 ms | 5.00 ms | 17.23 ms | 52.55 ms | 93.12 ms |

首次切入的主要耗时集中在列表更新到可显示卡片的准备帧，占 **85.62 ms**。暖切换的各列中位数独立计算，合计使用每次切换的总时长。上轮的 254.04 ms 样本仅有总耗时。[上轮样本](apponfly-motion-retest-evidence-2026-11-27/group-page-switch.txt)

## 冷滑入和连续开关

一次样本中，打开调用用时 **312.25 ms**，首个产生位移的 WPF 准备帧为 **321.94 ms**，取到露出 43.8% 的全幅画面为 **397.09 ms**。第一次全幅桌面拷贝耗时 **42.99 ms**。打开调用已占这次主要耗时，仍需进一步区分创建／显示窗口、前台激活和焦点准备。连续开关通过，复开到移动准备帧 **19.71 ms**，复开搜索匹配 **290.81 ms**。本次滑出取得中间图，反向触发条件未满足。[逐帧及分段记录](apponfly-response-stages-evidence-2026-11-27/primary-motion.txt) · [连续开关记录](apponfly-response-stages-evidence-2026-11-27/panel-instant-toggle.txt) · [退出状态](apponfly-response-stages-evidence-2026-11-27/exit-codes.json)

## 首屏控件复用

切换两个已显示的首屏时，保留绑定的列表，逐位置更新记录。WPF 对单项替换可复用已创建的容器。同一记录换位置时保留原卡片对象，也检查任一中间通知都没有重复记录。首项选中、原焦点及滚动回到首屏等规则继续使用既有处理。[WPF 容器复用实现](https://github.com/dotnet/wpf/blob/main/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/ItemContainerGenerator.cs#L2361) · [卡片列表更新实现](../../windows/src/Pasto.Windows/CardPageReconciler.cs)

![macOS 与 Windows 控件复用版的分组切换](apponfly-card-reuse-evidence-2026-11-27/group-page-comparison.png)

该图用于核对分组结果、焦点和首屏时序。浅色面板底色有明显差异。Windows 控件图使用旧灰底，macOS 窗口参考在上述场景为白底。后续已修订浅色底色并复拍三个状态。[新版背景对照与合成像素](apponfly-panel-background-2026-11-27.md)

| 场景 | 更新前总耗时 | 更新后总耗时 | 更新前列表至准备帧 | 更新后列表至准备帧 |
| --- | ---: | ---: | ---: | ---: |
| 第一次切入分组 | 136.12 ms | **64.60 ms** | 85.62 ms | **6.88 ms** |
| 第一次返回剪贴板 | 105.41 ms | **15.20 ms** | 73.85 ms | **5.16 ms** |
| 暖切入分组中位数（各 8 次） | 76.37 ms | **18.16 ms** | 61.17 ms | **4.79 ms** |
| 暖返回剪贴板中位数（各 8 次） | 93.12 ms | **14.14 ms** | 52.55 ms | **5.06 ms** |

同一云桌面各执行一批。新版在 18 次切换中保留了原列表、首张卡片容器和正文模板，共有记录保持相同对象。分组命名、快捷键切换、连续复制后的卡片增量更新均通过。首次切入中按键到标签选中仍用了 **35.58 ms**，最慢的暖切入样本为 **62.26 ms**。冷滑入及反向稳定性沿用上面的基线，不计入本次分组优化收益。[新版 18 次切换日志](apponfly-card-reuse-evidence-2026-11-27/group-page-switch.txt) · [分组命名日志](apponfly-card-reuse-evidence-2026-11-27/primary-group-name.txt) · [键盘切换日志](apponfly-card-reuse-evidence-2026-11-27/primary-group-keys.txt) · [退出状态](apponfly-card-reuse-evidence-2026-11-27/exit-codes.json)

应用和测试交叉编译无警告或错误。宿主用生产卡片更新代码通过 2,002 组扩展、缩减和排序用例。新版程序通过 Windows 安装、启动、MCP 数据读写及卸载保留历史检查，安装包共核对 1,608 个文件。两批测试盘及回传文件用 SHA-256 校验，传输后的 R2 桶和来宾测试盘已清除。Mac 仅替换固定测试盘，保留日志和对比图。[Windows x64 安装包](../../windows/dist/Pasto-Windows-0.1.0-x64-Setup.exe) · [安装日志](apponfly-card-reuse-evidence-2026-11-27/installer.txt)
