# Pasto Windows 与 macOS 逐项交互截图

2026-11-19 · Windows 0.1.0 x64 · macOS 1.0.8 及当前 AppKit 面板源码

此页保留灰底和「+」的首轮复测结果。来源图标、搜索框、分组选中标签与右键菜单的新版截图见 [四处界面修复对照](panel-controls-alignment-2026-11-19.md)。

Windows 工具栏已补上能创建本地分组的「+」。主面板由白底改为半透明灰色，卡片保持浅色。新版自包含安装程序已在 Windows Server 2025 Standard（10.0.26100 x64、96 DPI）通过安装、启动、运行保护、卸载及 27 项烟测。按 Enter 向记事本粘贴也已实拍。本轮覆盖 19 个双端截图状态，其他操作的截图缺口列于文末。

## 白底和「+」修复前后

| 修复前 Windows | 修复后 Windows |
| --- | --- |
| [![修复前的白底和分组入口](evidence-2026-11-19/windows-history.png)](evidence-2026-11-19/windows-history.png) | [![修复后的灰底和加号](interaction-evidence-2026-11-19/windows/01-history.png)](interaction-evidence-2026-11-19/windows/01-history.png) |

可点击任一截图查看原图。WPF 导出的面板 PNG 保留 Alpha 通道；云桌面实拍展示了底层窗口和壁纸透过灰底后的效果。

[Windows 桌面实拍](interaction-evidence-2026-11-19/windows/15-copy-selection.png) · [Windows 点「+」进入行内命名](interaction-evidence-2026-11-19/windows/group-create-desktop.png) · [macOS 1.0.8 安装版实拍](interaction-evidence-2026-11-19/macos/released-history.png)

## 双端截图

macOS 使用原生面板和临时数据库，截图为系统窗口捕获。多数操作通过面板的原生控件或控制器入口驱动。测试程序抑制了外部应用激活时的自动收起，以便采图。Windows 使用实际 Windows 上由测试程序驱动的 WPF 面板和同一候选包，另外通过云桌面鼠标及键盘走查。常规流程用同顺序的 2×2 图片、相同 URL、同名文本文件和合成剪贴板文本。测试源应用、缩放、系统字体和相对时间会影响截图。

### 1. 唤起与初始布局

底部圆角面板、居中工具栏及四类卡片同屏。Windows 用 Shift+Alt+V 唤起。macOS 使用系统玻璃材质，Windows 使用半透明灰底。

| macOS | Windows |
| --- | --- |
| [![唤起与初始布局 · macOS](interaction-evidence-2026-11-19/macos/01-history.png)](interaction-evidence-2026-11-19/macos/01-history.png) | [![唤起与初始布局 · Windows](interaction-evidence-2026-11-19/windows/01-history.png)](interaction-evidence-2026-11-19/windows/01-history.png) |

### 2. 左右切换卡片

两端均由第一张图片移到链接卡片并显示蓝色边框。Windows 烟测派发方向键，macOS 通过面板原生选择入口定位同一条。

| macOS | Windows |
| --- | --- |
| [![左右切换卡片 · macOS](interaction-evidence-2026-11-19/macos/02-card-selection.png)](interaction-evidence-2026-11-19/macos/02-card-selection.png) | [![左右切换卡片 · Windows](interaction-evidence-2026-11-19/windows/02-card-selection.png)](interaction-evidence-2026-11-19/windows/02-card-selection.png) |

### 3. 打开搜索并聚焦

两端都显示输入焦点。macOS 有放大镜、筛选入口与折叠后的剪贴板图标；Windows 为浅色输入框及提示词。

| macOS | Windows |
| --- | --- |
| [![打开搜索并聚焦 · macOS](interaction-evidence-2026-11-19/macos/03-search-focus.png)](interaction-evidence-2026-11-19/macos/03-search-focus.png) | [![打开搜索并聚焦 · Windows](interaction-evidence-2026-11-19/windows/03-search-focus.png)](interaction-evidence-2026-11-19/windows/03-search-focus.png) |

### 4. 关键词命中

用「合成记录 0124」过滤，均返回一张相同标题的文本卡。macOS 搜索框内有清除按钮，Windows 通过 Esc 清空。

| macOS | Windows |
| --- | --- |
| [![关键词命中 · macOS](interaction-evidence-2026-11-19/macos/04-search-match.png)](interaction-evidence-2026-11-19/macos/04-search-match.png) | [![关键词命中 · Windows](interaction-evidence-2026-11-19/windows/04-search-match.png)](interaction-evidence-2026-11-19/windows/04-search-match.png) |

### 5. 搜索无结果

两端都隐藏卡片并显示「无结果」。Windows 与 macOS 的空态字号和对比度还有差异。

| macOS | Windows |
| --- | --- |
| [![搜索无结果 · macOS](interaction-evidence-2026-11-19/macos/05-search-empty.png)](interaction-evidence-2026-11-19/macos/05-search-empty.png) | [![搜索无结果 · Windows](interaction-evidence-2026-11-19/windows/05-search-empty.png)](interaction-evidence-2026-11-19/windows/05-search-empty.png) |

### 6. Esc 清除查询

工具栏恢复，历史卡片重新显示。焦点边框仍有差异。

| macOS | Windows |
| --- | --- |
| [![Esc 清除查询 · macOS](interaction-evidence-2026-11-19/macos/06-search-cleared.png)](interaction-evidence-2026-11-19/macos/06-search-cleared.png) | [![Esc 清除查询 · Windows](interaction-evidence-2026-11-19/windows/06-search-cleared.png)](interaction-evidence-2026-11-19/windows/06-search-cleared.png) |

### 7. 点「+」新建分组

保持在剪贴板页，同一工具栏增加「未命名」并选中名称。Windows 灰色标签内的输入边框比 macOS 焦点环细。

| macOS | Windows |
| --- | --- |
| [![点「+」新建分组 · macOS](interaction-evidence-2026-11-19/macos/07-group-create.png)](interaction-evidence-2026-11-19/macos/07-group-create.png) | [![点「+」新建分组 · Windows](interaction-evidence-2026-11-19/windows/07-group-create.png)](interaction-evidence-2026-11-19/windows/07-group-create.png) |

### 8. 保存分组名

输入「对照分组」后完成命名。两端显示名称和分组色点，首次自动分配的颜色可能不同。

| macOS | Windows |
| --- | --- |
| [![保存分组名 · macOS](interaction-evidence-2026-11-19/macos/08-group-named.png)](interaction-evidence-2026-11-19/macos/08-group-named.png) | [![保存分组名 · Windows](interaction-evidence-2026-11-19/windows/08-group-named.png)](interaction-evidence-2026-11-19/windows/08-group-named.png) |

### 9. 点击新分组

选中分组标签并显示「无结果」。两端均保留剪贴板标签，便于返回历史。

| macOS | Windows |
| --- | --- |
| [![点击新分组 · macOS](interaction-evidence-2026-11-19/macos/09-group-empty.png)](interaction-evidence-2026-11-19/macos/09-group-empty.png) | [![点击新分组 · Windows](interaction-evidence-2026-11-19/windows/09-group-empty.png)](interaction-evidence-2026-11-19/windows/09-group-empty.png) |

### 10. 卡片移入分组

切到分组后只显示已归类的图片，卡头随分组着色并显示标记。成对截图用合成数据建立归属，Windows 另实拍了从右键菜单加入分组。

| macOS | Windows |
| --- | --- |
| [![卡片移入分组 · macOS](interaction-evidence-2026-11-19/macos/10-group-member.png)](interaction-evidence-2026-11-19/macos/10-group-member.png) | [![卡片移入分组 · Windows](interaction-evidence-2026-11-19/windows/10-group-member.png)](interaction-evidence-2026-11-19/windows/10-group-member.png) |

### 11. 请求删除非空分组

两端都保留面板上下文，显示取消和红色删除按钮。确认框的大小、排版和文案仍有差异。

| macOS | Windows |
| --- | --- |
| [![请求删除非空分组 · macOS](interaction-evidence-2026-11-19/macos/11-group-delete-confirm.png)](interaction-evidence-2026-11-19/macos/11-group-delete-confirm.png) | [![请求删除非空分组 · Windows](interaction-evidence-2026-11-19/windows/11-group-delete-confirm.png)](interaction-evidence-2026-11-19/windows/11-group-delete-confirm.png) |

### 12. 取消删除

确认框消失，当前分组与其中的卡片仍在。Windows 使用 Esc，macOS 调用同一取消动作。

| macOS | Windows |
| --- | --- |
| [![取消删除 · macOS](interaction-evidence-2026-11-19/macos/12-group-delete-cancel.png)](interaction-evidence-2026-11-19/macos/12-group-delete-cancel.png) | [![取消删除 · Windows](interaction-evidence-2026-11-19/windows/12-group-delete-cancel.png)](interaction-evidence-2026-11-19/windows/12-group-delete-cancel.png) |

### 13. 确认删除分组

返回剪贴板页，分组入口移除，卡片仍在历史中。

| macOS | Windows |
| --- | --- |
| [![确认删除分组 · macOS](interaction-evidence-2026-11-19/macos/13-group-deleted.png)](interaction-evidence-2026-11-19/macos/13-group-deleted.png) | [![确认删除分组 · Windows](interaction-evidence-2026-11-19/windows/13-group-deleted.png)](interaction-evidence-2026-11-19/windows/13-group-deleted.png) |

### 14. 横向浏览历史

两端滚动到更早的合成记录。截图覆盖滚动后的卡片与工具栏。

| macOS | Windows |
| --- | --- |
| [![横向浏览历史 · macOS](interaction-evidence-2026-11-19/macos/14-horizontal.png)](interaction-evidence-2026-11-19/macos/14-horizontal.png) | [![横向浏览历史 · Windows](interaction-evidence-2026-11-19/windows/14-horizontal.png)](interaction-evidence-2026-11-19/windows/14-horizontal.png) |

### 15. 复制或粘贴前的选中态

两端均显示待恢复的合成文本。Windows 此帧之后按 Enter，macOS 将选中项拷贝到具名剪贴板。

| macOS | Windows |
| --- | --- |
| [![复制或粘贴前的选中态 · macOS](interaction-evidence-2026-11-19/macos/15-copy-selection.png)](interaction-evidence-2026-11-19/macos/15-copy-selection.png) | [![复制或粘贴前的选中态 · Windows](interaction-evidence-2026-11-19/windows/15-copy-selection.png)](interaction-evidence-2026-11-19/windows/15-copy-selection.png) |

### 16. 目标窗口中的恢复结果

Windows 按 Enter 将测试文本写入记事本并收起面板。macOS 在隔离 AppKit 文本框从具名剪贴板插入并检查内容。macOS 跨进程自动粘贴仍待补证。

| macOS | Windows |
| --- | --- |
| [![目标窗口中的恢复结果 · macOS](interaction-evidence-2026-11-19/macos/16-paste-target.png)](interaction-evidence-2026-11-19/macos/16-paste-target.png) | [![目标窗口中的恢复结果 · Windows](interaction-evidence-2026-11-19/windows/16-paste-target.png)](interaction-evidence-2026-11-19/windows/16-paste-target.png) |

### 17. 打开分组右键菜单

两端均提供重命名和删除。macOS 另外提供颜色子菜单，菜单采用圆角灰底。Windows 目前使用系统浅色菜单。

| macOS | Windows |
| --- | --- |
| [![打开分组右键菜单 · macOS](interaction-evidence-2026-11-19/macos/17-group-menu.png)](interaction-evidence-2026-11-19/macos/17-group-menu.png) | [![打开分组右键菜单 · Windows](interaction-evidence-2026-11-19/windows/17-group-menu.png)](interaction-evidence-2026-11-19/windows/17-group-menu.png) |

### 18. 重命名分组

两端进入已存在分组的行内编辑并选中旧名。Windows 由右键菜单进入，macOS 截图驱动相同的原生编辑入口。

| macOS | Windows |
| --- | --- |
| [![重命名分组 · macOS](interaction-evidence-2026-11-19/macos/18-group-rename.png)](interaction-evidence-2026-11-19/macos/18-group-rename.png) | [![重命名分组 · Windows](interaction-evidence-2026-11-19/windows/18-group-rename.png)](interaction-evidence-2026-11-19/windows/18-group-rename.png) |

### 19. 保存重命名

输入新名称并结束编辑，工具栏显示新名称。两端使用不同的合成名称。

| macOS | Windows |
| --- | --- |
| [![保存重命名 · macOS](interaction-evidence-2026-11-19/macos/group-rename-saved.png)](interaction-evidence-2026-11-19/macos/group-rename-saved.png) | [![保存重命名 · Windows](interaction-evidence-2026-11-19/windows/group-rename-saved.png)](interaction-evidence-2026-11-19/windows/group-rename-saved.png) |

## 其他操作和证据缺口

| 操作 | 已取得的截图或验证 |
| --- | --- |
| 右键卡片、移入分组 | Windows 实拍[卡片菜单](interaction-evidence-2026-11-19/windows/card-menu.png)、[移到分组子菜单](interaction-evidence-2026-11-19/windows/assign-submenu.png)、[历史中已着色](interaction-evidence-2026-11-19/windows/assign-history.png)和[进入分组](interaction-evidence-2026-11-19/windows/assign-group.png)。macOS 同结果见第 10 项，打开菜单及选择目标尚缺截图。 |
| 移出分组 | Windows 实现保留原历史记录，Core 通过删除分组后保留历史的回归。右键独立移出流程尚缺双端截图。 |
| Ctrl+F、向下键转移焦点、双击、Ctrl+C 和右键拷贝或粘贴 | 上面的画面覆盖共享的搜索焦点、选中态与恢复结果。各快捷键、鼠标入口的独立截图与端到端断言待补。 |
| 空搜索时 Esc 收起 | Windows 烟测验证面板关闭，双端桌面截图待补。 |
| 「…」更多菜单、刷新、加载更多与收起 | [macOS 更多菜单](interaction-evidence-2026-11-19/macos/19-more-menu.png)。Windows 的菜单包含刷新、加载更多和收起，菜单及三项触发后状态待拍。macOS 菜单提供设置、暂停、退出等操作。 |
| 托盘或菜单栏唤起、暂停、继续、退出，外部点击收起 | Windows 烟测覆盖暂停后忽略剪贴板更新、程序启动/停止。两端菜单与状态变化尚缺截图。 |
| 安装向导、快捷方式和卸载 | Windows 静默安装与卸载、快捷方式、运行保护及历史保留已实测。安装向导和 macOS 安装步骤尚缺截图。 |

AppOnFly 试用会话在补拍时结束。Windows 10／11 客户端、混合 DPI、多屏和暗色桌面待实测。macOS 的高级筛选与建议、卡片详情及编辑、多选、分组调色和拖放、Stack、OCR 与同步仍有交互差距。

## 安装程序与日志

- 安装包 Pasto-Windows-0.1.0-x64-Setup.exe 为 52,928,872 字节。SHA256 为 4eda04b4275090d9e7c2b2c78431b1954b65120bcc90cc39f4cbdfeae7a31b1d。自包含包尚无 Windows 代码签名，解包的 480 个文件与发布目录逐文件哈希一致。
- Windows 安装与 27 项烟测通过，Core 151 项通过。[Windows 安装与烟测日志](interaction-evidence-2026-11-19/windows/terminal.txt) · [Windows 终端实拍](interaction-evidence-2026-11-19/windows/smoke-desktop.png) · [Core 检查数据](interaction-evidence-2026-11-19/core.json)
