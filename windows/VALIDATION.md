# Windows 验证记录

每轮交付直接展示带平台、版本和状态标注的对比图，报告保留原图链接。优先配对同一操作状态的双端截图。只有一端的截图时，图上标明实际平台和对应状态，报告记录另一端待采集的截图。

## 2026-11-30 Windows 0.1.1 预览版

Windows 应用、MCP 和桌面烟测工程 x64 构建通过。安装包包含 .NET 桌面运行时，未签名。已交叉编译的新增桌面用例检查拖动、越界回弹与双击归位时的玻璃区域、颜色和窗口焦点。深浅色玻璃仍为显式启用候选，其合成效果与交互耗时待 Windows 实测。[面板尺寸参考对照](../reports/windows/panel-interaction-retest-2026-11-26.md#主面板高度与归位动画) · [Windows 预览版](https://github.com/yingyanzhitong/pasto/releases/tag/windows-v0.1.1)

## 2026-11-27 主面板开合材质

候选玻璃随滑入、滑出及反向重开更新裁切，沿用同一个宿主窗口和画刷。Windows 应用和桌面用例 x64 交叉编译通过，新增滑入、滑出像素取证及反向裁切检查。1,608 个安装文件和固定镜像清单已校验。AppOnFly 试用额度已满，候选实际动效和首帧耗时待测。[参考对照图与测试边界](../reports/windows/panel-glass-motion-2026-11-27.md)

## 2026-11-27 主面板玻璃候选安装包

深浅色玻璃已接入 Windows 11 22H2 及以上调试安装版。隐藏预热建立原生合成器，展开到位后再显示。固定测试盘新增首次打开、主题切换和反向重开的桌面截图用例。Windows 应用与桌面用例交叉编译通过，Core 630 项检查、安装清单及网站检查通过。AppOnFly 试用额度受限，候选材质的真实合成截图和延迟待测。[背景对比图、实现与包校验](../reports/windows/panel-glass-install-2026-11-27.md)

## 2026-11-27 深色玻璃与实时换色

macOS 深色实拍的蓝橙过渡 22.52 像素。在 16 种同底的中心，候选计算平均通道误差 0.10、最大 1，当前深色半透明配方相应为 34.73 和 131。深浅候选都接入首次显色和换底色验证。交叉编译 0 个警告或错误。AppOnFly 试用限额，Windows 实际合成及耗时待测。固定测试盘 SHA-256 `3b74e91ca37e2226760c1fea853134d607d4bbd843bbdf74689d39fed2fc900b`。[对照截图与测量](../reports/windows/panel-dark-glass-2026-11-27.md)

## 2026-11-27 浅色玻璃颜色校准

追加采集 macOS 同底的 16 个色块。计算候选对原生合成的中心通道平均误差 0.21、最大 1，既有配方相应为 13.85 和 88。候选颜色矩阵与模糊已接入 Windows 桌面探针，应用和用例交叉编译通过。AppOnFly 试用限额，Windows 实际合成与打开耗时待测。现有安装程序对应 SHA-256 `d3b0cf155ee544fee9cb9f8bab9bbfca98724439b3203cdfcb89b2882782360b`，固定测试盘对应 SHA-256 `bc6fa16556daa3a4b589551924a7f35d7d27fb7459e407dc168c05f54f4fb074`。[对照图、像素与验证范围](../reports/windows/panel-glass-calibration-2026-11-27.md)

## 2026-11-27 主面板玻璃同底取证

macOS 新取证在同一显示器让合成底层窗和原生面板重叠，与 AppOnFly 上一轮安装版实拍的亮暗和蓝橙底色配对。蓝橙交界的 10% 到 90% 过渡宽度，macOS 为 22.2 像素，Windows 为 0.8 像素插值，零个实际中间像素。Windows 合成器宿主画刷探针编译通过，AppOnFly 当前试用限额，探针待桌面实测。[同底截图、像素及采集范围](../reports/windows/panel-material-2026-11-27.md)

## 2026-11-27 主面板浅色底色

新版 AppOnFly 浅色面板在 `#F0F0F0` 和 `#101010` 桌面上分别实测 `#FAFAFA` 和 `#B5B5B5`，旧版亮底为 `#B9B9B9`。三种分组状态重新取证，亮暗透明合成、圆角、焦点、全局热键和动画三次反向均通过。首次切入分组 57.41 毫秒，热键到卡片移动准备帧 117.93 毫秒。安装、MCP 读写、卸载和历史保留通过。默认背景仍待系统玻璃模糊对齐。[三状态对比图和像素实测](../reports/windows/apponfly-panel-background-2026-11-27.md)

[Windows x64 安装包](dist/Pasto-Windows-0.1.0-x64-Setup.exe) SHA-256 为 `d3b0cf155ee544fee9cb9f8bab9bbfca98724439b3203cdfcb89b2882782360b`，自包含目录核对 1,608 个文件。固定测试盘 264,036,352 字节，SHA-256 为 `e698750d9e6d453718d84c865b5bc00bb7993fd66725e8b989562d80207bc52f`。

## 2026-11-27 主面板反向复验

AppOnFly 定向复验保留三次独立的 Windows 反向桌面帧。测试跟随滑出位移实际变化触发重开，并检查重开后位置保留、桌面画面反向和重新展开。macOS 隔离面板用实际控制器复验三次，演示层保留当前位移。安装、MCP 读写、全局热键、连续开关和卸载通过。[双端对照与本轮日志](../reports/windows/apponfly-panel-reversal-2026-11-27.md)

## 2026-11-27 首次热键窗口预热

应用和桌面测试交叉编译 0 警告、0 错误。官网和 OpenSpec 验证通过。AppOnFly 同一 Windows Server 2025 x64 会话测得正式热键至移动准备帧 216.16 → 119.04 ms。另一会话复验为 122.88 ms，确认预热期间原窗口保留前台焦点。最新一批安装、MCP 读写、卸载和四项桌面用例通过，反向中间帧仍缺失。独立进程回贴及测试清理通过。[分段实测和双端图](../reports/windows/apponfly-cold-open-2026-11-27.md)

[Windows x64 安装包](dist/Pasto-Windows-0.1.0-x64-Setup.exe) SHA-256 为 `045ff8014b30e6e1e51ba3e1d8de5687ca2d0df16910a03efe0d0eb68944279e`，已核对 1,608 个安装文件。固定测试盘共 264,034,304 字节，SHA-256 为 `152228391e612a8ebaa307f7767070c041fcb9ff0bcc078c1f63eddb79628679`。

## 2026-11-27 分组首屏控件复用

应用和测试交叉编译 0 警告、0 错误。宿主执行生产卡片更新代码，2,002 组顺序、长度与对象身份检查通过。AppOnFly 同一 Windows Server 2025 x64 会话分别测两版各 18 次分组切换，新版首屏容器及正文模板复用通过。首次切入 136.12 → 64.60 ms，列表更新到准备帧 85.62 → 6.88 ms。命名、键盘换组、复制增量刷新及满载首屏切换共四项通过。安装、MCP 读写、卸载及历史保留通过。冷滑入打开调用的独立基线样本为 312.25 ms。[状态对比及完整分段日志](../reports/windows/apponfly-response-stages-2026-11-27.md)

[Windows x64 安装包](dist/Pasto-Windows-0.1.0-x64-Setup.exe) SHA-256 为 `4de2c95468aff72a652e5787d82902f17888d3163864566c17d4133cfe7c714a`，已核对 1,608 个安装文件。固定测试盘 264,026,112 字节，SHA-256 为 `bb6235c27bb3234f7a81c2be47f7e0cdfc7d2a8cca5270b93f04238f82eda074`。

## 2026-11-27 单调时钟与首次滑入

应用和桌面用例交叉编译 0 警告、0 错误，Core 通过 630 项，官网和 OpenSpec 检查通过。受控时钟检查覆盖冷首帧、0.2 ms 连续回调、同一时刻、暖首帧和两种终态。新版在同一 AppOnFly Windows Server 2025 x64 会话通过安装、MCP 读写、卸载及三项定向桌面用例。滑入、滑出、反向和展开均保留实际桌面 PNG，复开到移动准备帧 32.74 ms。冷滑入中间图采样 664.53 ms，写入期间首次进入未缓存分组 254.04 ms，仍待进一步拆解和优化。[双端截图和逐项日志](../reports/windows/apponfly-motion-2026-11-27.md)

[Windows x64 安装包](dist/Pasto-Windows-0.1.0-x64-Setup.exe) SHA-256 为 `9b8a1d8b50f3e97097454a6bd2b133079c10e671d3c1581bcadac9179241abfd`，已核对 1,608 个安装文件。固定测试盘 264,022,016 字节，SHA-256 为 `434d1053bb82fa5c3d77252e71d0fbefed0dba5df299b846d9cbd1bdce8d52aa`。

## 2026-11-27 最新候选 AppOnFly 实测

Windows Server 2025 Standard x64（10.0.26100）校验并运行 SHA-256 为 `f91df481e111574bbb8c3bc0b91349956b0cbea9577314321f8da7130cb6ce93` 的安装程序。安装、MCP 读写、卸载及历史保留通过。15 项桌面检查通过 13 项。滑入与反向的全幅中间截图仍缺失，远程亚克力合成仍为均一灰色。历史写锁期间首次切入分组和返回剪贴板为 149.21 ms 和 49.88 ms。回传后删除临时 R2 桶和来宾测试介质。[本轮双端对齐报告](../reports/windows/apponfly-candidate-2026-11-27.md)

## 2026-11-27 主面板亚克力圆角

上轮 AppOnFly 默认灰底仍露出原桌面色，亚克力合成图四角全为 `#D3D3D3`。候选先定位隐藏的背景窗口并设置连续圆角区域，再启用 DWM 材质。macOS 宿主执行生产调用顺序，验证首次显示、复用、缩放变化、圆角变化和失败分支。Windows x64 应用和桌面用例编译 0 个警告和错误。OpenSpec 和官网检查通过。新候选的实际透色、边界模糊和远程桌面合成仍待 Windows 复测。[圆角对比和像素读数](../reports/windows/panel-interaction-retest-2026-11-26.md#亚克力窗口的圆角初始化与取证)

[Windows x64 安装包](dist/Pasto-Windows-0.1.0-x64-Setup.exe) SHA-256 为 `f91df481e111574bbb8c3bc0b91349956b0cbea9577314321f8da7130cb6ce93`，已核对全部 1,608 个安装文件。固定测试盘为 264,019,968 字节，SHA-256 为 `82a4b975f259be6c73e4eb2526a0b7fac1c4bb90d86fefc56703e2687baff82b`。

## 2026-11-27 MCP 弹窗配色与键盘焦点

按 macOS 实拍取样更新浅色与深色弹窗和代码区的颜色。宿主执行候选的实际打开、关闭和按键处理方法，检查即时聚焦、布局后的焦点重试、用户主动移动焦点、关闭后恢复焦点及长按 Enter。Windows x64 应用和桌面测试编译 0 个警告和错误。OpenSpec、官网链接和中英文文案检查通过。窗口实拍及交互耗时待 Windows 桌面复测。[图片与检查说明](../reports/windows/settings-shortcuts-mcp-2026-11-23.md#2026-11-27-mcp-弹窗配色与键盘焦点)

[Windows x64 安装包](dist/Pasto-Windows-0.1.0-x64-Setup.exe) SHA-256 为 `58da4e78d9718f716726ce2d71ceaac8458ac81877a4d085201a68ad9214756c`，1,608 个包内文件逐项核对通过。固定测试盘为 264,017,920 字节，SHA-256 为 `3728e7ea6ce9c697d21788566f752604a2f15557515db1250d013eff7a7a2047`。

## 2026-11-27 面板滑入首帧与反向

候选的逐帧位移代码通过 macOS 宿主的受控时间验证。以 122.3 ms 的冷启动样本注入首个渲染时间，计算的首帧露出 43.6%。暖启动、同一帧时间戳、滑出、反向和取消后释放回调检查通过。Windows x64 应用和桌面用例交叉编译 0 个警告和错误。OpenSpec、官网链接和中英文文案检查通过。Windows 新候选的合成帧、实际顺滑度和首帧时延待桌面验证。[上轮实拍和候选校验](../reports/windows/panel-interaction-retest-2026-11-26.md#滑入首帧与反向修正)

[Windows x64 安装包](dist/Pasto-Windows-0.1.0-x64-Setup.exe) SHA-256 为 `f3a5a7a54fcf49fc4bae87b0617e99b4ff8bc5d381dfbe083cde590da4bc2ebb`，包内 1,608 个文件逐项核对通过。固定测试盘为 264,013,824 字节，SHA-256 为 `8be6975fc4dedfde2518f1f08c17e590005802f3878ba0962a0b0dbc07efc787`。

## 2026-11-27 AppOnFly 复测与工具栏修复

Chrome 的 AppOnFly Windows Server 2025 x64 实际安装了 SHA-256 为 `80e5f0ec009614aee0ca2c01b1b472ae722afb47c3aadc9d3ce6fab94ed4df2d` 的候选。两批共 16 项交互，10 项自动通过。手动操作验证加号中心可唤起行内编辑，以及输入名称后按 Enter 或点击空白均可创建分组。回贴到原光标和替换原选区分别为 128.37 ms 和 83.86 ms。滑出抓到中间画面，滑入及反向状态仍缺图。系统亚克力和 MCP 配置弹窗未通过。[逐项结果与对比图](../reports/windows/panel-interaction-retest-2026-11-26.md#2026-11-27-apponfly-安装版复测)

本地修复工具栏圆角按钮角部的点击区域、紧凑卡头的未知来源占位和 Stack 启动时的鼠标事件绑定。Windows x64 应用和桌面用例交叉编译通过，0 个错误和警告。PowerShell 宿主验证按用例执行，安装烟测已在来宾验证轮询隔离数据库就绪。OpenSpec、官网链接和中英文文案检查通过。

[修复版 x64 安装程序](dist/Pasto-Windows-0.1.0-x64-Setup.exe)的 SHA-256 为 `8b6ba98c26a4bb7956bca6a59615a717dfb8ee5db094eaa6f2d104609bef9f94`，解包后 1,608 个文件逐项校验通过。固定测试盘为 264,011,776 字节，SHA-256 为 `4d150a64a89085a70d46e3ce9387bd75a4a54dc93ed8fa0450a46056dc03baed`。修复版的 Windows 安装和交互待复验。

## 2026-11-27 历史写入期间的分组首屏

630 项 Core 回归通过。持历史写锁读取未缓存分组首页的 macOS 主机样本为 2.97 毫秒，覆盖持锁时的剪贴板、分组、标签及普通搜索首屏和提交后的缓存失效。Windows x64 应用及桌面用例编译通过，0 个错误和警告。MCP 标准输入输出、OpenSpec 和网站检查通过。Windows 持锁切换满载分组的画面和按键至可见首帧耗时待测。[双端参考截图与采样范围](../reports/windows/panel-interaction-retest-2026-11-26.md#2026-11-27-历史写入期间切换分组)

[当前完整安装程序](dist/Pasto-Windows-0.1.0-x64-Setup.exe)的 SHA256 为 `80e5f0ec009614aee0ca2c01b1b472ae722afb47c3aadc9d3ce6fab94ed4df2d`，1,608 个解包文件逐项校验通过。固定测试盘为 263,999,488 字节，SHA256 为 `8338e7837efb83917a48e620150b9fcee370a440a23d1124d7ddc928d9a657a7`。

## 2026-11-27 单卡回贴的持锁读取

625 项 Core 回归通过，单张卡片在后台写事务持锁期间读取完整格式的主机样本为 1.48 毫秒。Windows x64 应用及桌面用例交叉编译无警告或错误，MCP 隔离数据标准输入输出烟测通过。OpenSpec、网站及中英文文案检查通过。已编译持锁时向原光标插入和覆盖选区的 Windows 用例，新版桌面截图与端到端耗时待测。[回贴截图、计时范围与回归说明](../reports/windows/panel-interaction-retest-2026-11-26.md#2026-11-27-历史写入期间准备单卡回贴)

[当前完整安装程序](dist/Pasto-Windows-0.1.0-x64-Setup.exe)的 SHA256 为 `14e8f0b42528143f34193db6f5bd75b2b9cde32c6aaee3dfb564eb0e9ce5c9a3`，1,608 个解包文件逐项校验通过。固定测试盘为 263,997,440 字节，SHA256 为 `2516487ee51a75972a8ad44f19ccc87068a0a1323d3e5e6162a0edb9e169adc0`。

## 2026-11-27 工具栏图形和点击区域

原图测得 macOS 加号宽约 13.5 点，多操作菜单圆点直径约 3 点。Windows 候选已调整对应图形，并将新建分组桌面用例的点击位置移到按钮内的字形外区域。Windows x64 交叉编译 0 个警告和错误。OpenSpec、网站链接、中英文文案和 PowerShell 语法检查通过。新版 Windows 截图、缩放及点击到首帧仍待复验。[图形对比和原图](../reports/windows/rounded-surfaces-2026-11-20.md#2026-11-27-工具栏图形与点击区域)

[当前完整安装程序](dist/Pasto-Windows-0.1.0-x64-Setup.exe)的 SHA256 为 `65fa2d1734c5304b6ec20186c555f5ba56d8e0735389e2aeb5f4c78016b6f008`，1,608 个解包文件逐项校验通过。固定测试盘为 263,995,392 字节，SHA256 为 `543d0c5dd51594e0e75e080966b90daeaf07c0da458aacda7c39efa5c7dc7e00`。

## 2026-11-27 卡头分组标记与来源图标

macOS 原生视图同数据取图确认常规分组标记露出右缘 4 点，紧凑标记完整宽 12 点。Windows x64 应用及桌面用例编译通过，0 个警告和错误。OpenSpec、网站链接和中英文文案检查通过。新版 Windows 的视觉、移出分组后图标恢复和首帧耗时待测。[裁切对比、像素与原图](../reports/windows/source-icons-2026-11-19.md#2026-11-27-常规和紧凑卡头的分组标记)

[当前完整安装程序](dist/Pasto-Windows-0.1.0-x64-Setup.exe)的 SHA256 为 `1f837040690f24f96aff451f10bef3fd23bb831568d86f6fc68f76d67f5e27f7`。解包后 1,608 个文件逐项校验通过。固定测试盘为 263,995,392 字节，SHA256 为 `bb77be7de4e1ab4957ba74b7c28e4f8a3ebe56f46eef66d04376177dae16f7a2`。

## 2026-11-27 深浅外观的卡片选框

macOS 原生控件已采集同一卡片在两种外观下的聚焦与失焦状态，失焦描边均为 `#7C7C7C`。已验证 AppOnFly 浅色卡片的两种选框颜色。Windows x64 应用及桌面用例交叉编译通过，0 个错误和警告。OpenSpec、网站链接和中英文文案检查通过。新版 Windows 深色截图和响应时间待测。[同数据对比、原图与采样](../reports/windows/rounded-surfaces-2026-11-20.md#2026-11-27-深浅外观的卡片选框)

[当前完整安装程序](dist/Pasto-Windows-0.1.0-x64-Setup.exe)的 SHA256 为 `ca89b9aa311c4ab247793704dee1c7213d3861eb6bfbfc46e9bc8ebfbb8249af`。解包后 1,608 个文件逐项比对通过。固定测试盘为 263,993,344 字节，SHA256 为 `de7ab6147a67103f1dd858d6712cc3f60f9fabe7ca49a0efce58de2a3346b2f5`。

## 2026-11-27 分组编辑焦点环

AppOnFly 的两张原图显示末尾标签右侧焦点环被裁，macOS 原生桌面图的轮廓闭合。Windows 候选给编辑中的焦点环预留 3 点边距，增加取图前的视口范围断言。Windows x64 应用与桌面用例交叉编译通过，0 个警告和错误。OpenSpec、网站链接和中英文文案检查通过。新版桌面截图和编辑首帧待测。[焦点环对比与原图](../reports/windows/panel-interaction-retest-2026-11-26.md#2026-11-27-分组编辑焦点环)

[当前完整安装程序](dist/Pasto-Windows-0.1.0-x64-Setup.exe)的 SHA256 为 `33766de8fff387768942b6824ba3af09939d4d46e4e23d7f04e7d0d3880ef319`，解包后 1,608 个文件与自包含目录逐项一致。固定测试盘为 263,989,248 字节，SHA256 为 `31c7afb6d3ef6e1287ea51b33551670f5cc965fbd85c5b620f9076e5e1b4075a`。

## 2026-11-27 新建分组先录入再保存

Windows x64 应用和桌面测试交叉编译无警告或错误。614 项 Core 检查通过，新增覆盖最终名称单次创建和预览颜色被占用后的选择。桌面用例覆盖写锁持有时录入、Enter 或外部点击提交、显示临时标签，以及解锁后核对保存结果。Windows 测试机仍在系统许可页，新候选截图和首帧耗时待采集。[对比图、原图及日志](../reports/windows/panel-interaction-retest-2026-11-26.md#2026-11-27-新建分组先录入再保存)

[本轮验证补丁](dist/Pasto-Windows-0.1.0-x64-create-group-draft-qa.zip) 为 1,011,128 字节，SHA256 `61858430fbc22ffe97d977d808eb38bb2c086e5f24e36129aec56cab12aaceb3`，归档内五个文件逐字校验通过。PowerShell 语法和截图清单检查通过，完整模式 76 个用例、323 个状态，优先模式 27 个用例、116 个状态。补丁沿用[已校验的 Windows x64 安装包](dist/Pasto-Windows-0.1.0-x64-Setup-tab-menu-snapshot-qa.exe)，在测试副本内更新应用、Core 和测试程序。

### 最新完整安装程序

最新版完整 Windows x64 安装包为 262,197,489 字节，SHA256 `4f8f06de7563691d0748db4ab23d98fca2f680997001ac62654ddbdfd9001359`。使用此前核验的自包含运行时和离线资源封装最新应用及 Core。1,608 个文件已从安装程序解包并逐项核对 SHA256，包内含 MCP、OCR、词库和离线翻译。Windows 实际安装、启动、卸载及交互仍待桌面验证。[完整安装包和测试盘日志](../reports/windows/panel-reference-evidence-2026-11-26/group-draft-full-installer-validation.log)

单盘测试介质为 389,890,048 字节，SHA256 `0de9dd08f28de8443b620afd30ba8acf023ed1da43559e0bacd62edaaaf3bf38`，20 个文件逐项核验。脚本运行完整安装程序，核对安装后的 `Pasto.dll` 和 `Pasto.Core.dll`，再执行 76 项用例和 323 个截图状态的清单。优先模式覆盖 27 项与 116 个状态。

磁盘清理后，本地隔离虚拟机从安装介质启动并进入 Windows 11 许可页。换回 AppOnFly 后，本地虚拟机已关闭。Windows 11 客户端的兼容、交互和性能验收仍待进行。[本地虚拟机的安装页面](../reports/windows/panel-reference-evidence-2026-11-26/windows-11-install-license-restart.png)

[最新完整安装程序](dist/Pasto-Windows-0.1.0-x64-Setup.exe)使用项目发布流程的固定版本文件名。本机 Pasto Windows QA 目录通过下节的固定槽位保存最新测试盘。

### 本地固定槽位复核

以当前安装包重复构建，宿主机只保留一个 `pasto-qa-current.iso`，约 264 MB。已验证安装包和测试程序集逐项哈希、同路径替换、模拟打包失败保留上一次测试盘、文件占用检查、并发锁与容量上限。旧候选的重复测试盘已移除。

PowerShell 语法、76 个桌面用例及 323 个截图状态的清单已校验。完整清单的运行结果仍待补齐。[本地运行与保留规则](README.md#本地-windows-测试产物保留)

AppOnFly 的 Windows Server 2025 x64 已完成安装烟测及四项优先交互。Windows PowerShell 5.1 通过 UTF-8 BOM 读取安装烟测脚本，桌面测试复用已安装应用的自包含运行时。四项用例均实际运行，分组命名与切换通过，动画采样超时，覆盖文本选区的双击回贴校验失败。远程结果 ZIP 已校验并保存在固定的最新结果槽位。[同数据对比与原始证据](../reports/windows/panel-interaction-retest-2026-11-26.md#2026-11-27-apponfly-同数据实测)

### 回贴顺序和动画诊断

Windows x64 测试工程交叉编译通过，0 个警告和错误。618 项 Core 回归通过，其中 4 项验证历史置顶和跨连接恢复卡片顺序。恢复顺序在端到端计时开始前完成。PowerShell 语法通过，测试清单含 76 个用例和 323 个截图状态。

固定槽位更新为 263,991,296 字节的测试盘，SHA256 为 `26969dd090ab3c8e27249314e12dc8294f657e2e0f6095fdf3b97f4910eb14b2`。已核对盘内文件及其对应的安装包应用组件。AppOnFly 页面显示试用已到期，修订用例的原选区回贴、桌面动画截图和响应耗时待复测。[用例修订与对比图](../reports/windows/panel-interaction-retest-2026-11-26.md#2026-11-27-修订回贴和动画用例)

### 分盘测试介质

[候选测试盘](dist/Pasto-Windows-0.1.0-x64-create-group-draft-qa-overlay.iso) 为 3,215,360 字节，SHA256 `939747620b1e9c23288da4e5e53dbb74831bab5f583ce804591a7aaf7a4627a8`。现有 `pasto-tab-menu-snapshot-tests.iso` 提供配套安装包和其余依赖，已核对盘内安装包哈希与文件清单。新盘含最新应用、Core、测试程序及读取配套盘的脚本，五个文件与构建产物逐字匹配。[测试盘校验日志](../reports/windows/panel-reference-evidence-2026-11-26/group-draft-overlay-validation.log)

在独立 Windows 桌面同时挂载两张盘。以下示例中 `D:` 对应现有安装盘，`E:` 对应候选测试盘。优先模式运行 27 项。去掉 `-Priority` 会运行全部 76 项及其后的烟测与性能检查。

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File E:\run.ps1 -BaseMedia D:\ -Priority
```

脚本检查安装包哈希，记录候选四个二进制文件的哈希，在隔离目录启动测试，并把结果位置打印到终端。若存在卷标为 `PASTOOUT` 的结果盘，脚本同时复制结果。隔离 Windows 会话仍在系统许可页，双盘运行待验证。

## 2026-11-27 深色标签的选中、悬停与按压

Windows x64 应用与桌面用例交叉编译无警告或错误。macOS 原生控件分别在 Aqua 和 Dark Aqua 采集选中、选中悬停、分组悬停和按住画面。读回原生画刷的透明度，并核对 Windows 浅色和深色资源的整数透明度及模板优先级。Windows 测试机仍停在系统许可页，新版运行截图和输入到首帧耗时待测。[对比图、原图及日志](../reports/windows/rounded-surfaces-2026-11-20.md#2026-11-27-深色标签的选中悬停与按压)

[本轮验证补丁](dist/Pasto-Windows-0.1.0-x64-toolbar-tab-shades-qa.zip) 为 937,625 字节，SHA256 `0bf24ceec2c1833ba774b7cda4038e5bb15d0dbacb9d39fbec909d3d9bd433a8`。归档四个文件逐字校验通过。PowerShell 语法及固定截图清单检查通过，完整模式包括 76 个用例及 323 个截图状态，优先模式包括 27 个用例及 116 个截图状态。使用同一已校验的安装候选和测试盘。

## 2026-11-27 隐私分组圆角、迷你开关与滚动

Windows x64 应用与桌面用例交叉编译无警告或错误。macOS 原生隐私页采集空态和九项名单滚动后的末项选中画面，复测迷你开关尺寸、列表行距与内容区上限。XAML 检查通过，覆盖连续圆角、分隔线、开关轨道和分组子控件。Windows 测试机仍在系统许可页，候选的原生滚动、选区和切换画面与首帧耗时待取证。[对比图、原图与日志](../reports/windows/settings-shortcuts-mcp-2026-11-23.md#2026-11-27-隐私分组圆角迷你开关与滚动)

[本轮验证补丁](dist/Pasto-Windows-0.1.0-x64-settings-privacy-corners-qa.zip) 为 936,338 字节，SHA256 `dcca54d9fd3c4d945333bd5cc2c822b9f74c41ffcd76d293ab8b51c52b005c99`，归档四个文件逐字校验。PowerShell 语法与固定截图清单检查通过，完整模式 75 个用例和 318 个截图状态，优先模式 26 个用例和 111 个截图状态。使用同一已校验的安装候选和测试盘。

## 2026-11-27 快捷键录入框的连续圆角

Windows x64 应用和桌面用例交叉编译无警告或错误。XAML 校验通过，覆盖单层底色、24 点高度、6 点连续圆角、1 点描边、焦点样式和清除按钮。macOS 原生控件已采集录入、取消和 F9 提交后的三态，白色底面中央跨距都是 238 × 46 像素，按 2× 取图并除去描边。Windows 测试机仍在系统许可页，当前候选实拍及响应时间待测。[对比图与日志](../reports/windows/settings-shortcuts-mcp-2026-11-23.md#2026-11-27-快捷键录入框的连续圆角)

[本轮验证补丁](dist/Pasto-Windows-0.1.0-x64-settings-recorder-surface-qa.zip) 为 935,260 字节，SHA256 `ba142e9d6fc5718bfa1665960782ca6655712f549d7ee929b05d772e4ced49d9`。归档四个文件均已逐字校验。桌面脚本与上一轮检查通过的脚本逐字相同，使用同一已校验的安装候选和测试盘。

## 2026-11-27 仅提供小图标的来源窗口

Windows x64 应用和桌面用例交叉编译无警告或错误。八项受控窗口图标查询检查通过。macOS 原生常规与紧凑卡头完成重新取图和像素测量。Windows 测试机仍停在系统许可页，窗口小图标补齐前后截图及复制到首帧耗时待测。[对比图、原图与日志](../reports/windows/source-icons-2026-11-19.md#2026-11-27-仅提供小图标的来源窗口)

[本轮验证补丁](dist/Pasto-Windows-0.1.0-x64-source-window-icon-qa.zip) 为 934,476 字节，SHA256 `2c74d2f9463fcdcd317c1250ac8702682f001afa2f8eaeb0148416f939c33cb2`，归档四个文件逐字校验通过。桌面脚本与已解析通过的上一轮脚本逐字相同，包含 75 个用例和 317 个固定截图状态。完整安装程序和测试盘沿用已校验的候选，使用方法见下节。

## 2026-11-27 关闭面板时取消待处理回贴

Windows x64 应用和桌面用例交叉编译无警告或错误。八项宿主受控检查通过，包含 Esc 和唤起快捷键的取消顺序、迟到结果、普通复制及预览和搜索。PowerShell 语法检查通过，桌面脚本包含 75 个用例、317 个固定截图状态，优先模式包含 25 个用例、105 个固定截图状态。Windows 测试机仍停在系统许可页，新增四张输入框截图待采集。[对比图和原始记录](../reports/windows/panel-interaction-retest-2026-11-26.md#2026-11-27-主动关闭时取消待处理回贴)

[本轮验证补丁](dist/Pasto-Windows-0.1.0-x64-paste-dismiss-qa.zip) 为 934,028 字节，SHA256 `1db43ccb922a185437160767c4d3e0cd3c7235b9f9924627286be704dc09d705`。归档含应用 DLL、测试程序及脚本，共四个文件，均已逐字校验。当前主机存储空间不足以重新生成完整安装程序和测试盘。验证补丁使用[已校验的 x64 安装程序](dist/Pasto-Windows-0.1.0-x64-Setup-tab-menu-snapshot-qa.exe)和对应的 `pasto-tab-menu-snapshot-tests.iso`。将测试盘内容复制到可写位置并解压补丁覆盖，运行 `run.ps1 -Priority`。脚本校验候选安装程序哈希，仅在本次隔离安装的测试目录应用补丁。

## 2026-11-27 滑动动画的桌面取帧

Windows 测试工程交叉编译无警告或错误。既有 Windows 滑入图的中央像素列露出 321／324 像素，新测试要求完整桌面截图露出 15% 至 85%。候选仍在系统许可页等待安装，Windows 实际截图和帧间隔待测。[中间帧对比、原图与像素日志](../reports/windows/panel-interaction-retest-2026-11-26.md#2026-11-27-桌面合成画面的中间帧)

[动画验证补丁](dist/Pasto-Windows-0.1.0-x64-motion-evidence-qa.zip) 为 400,169 字节，SHA256 `eb6011f12252f59ce3b3ae14ee63d67bac339f4d7c002207578a8ee70b5bf788`。ZIP 仅含新构建的 `Pasto.Windows.Tests.dll`，解包逐字比较通过。与上一轮候选的应用 DLL、Core DLL、测试依赖清单与运行时配置匹配。交付沿用[已校验的 x64 安装程序](dist/Pasto-Windows-0.1.0-x64-Setup-tab-menu-snapshot-qa.exe)。

## 2026-11-27 写入期间的标签右键菜单

Windows x64 应用和桌面用例交叉编译无警告或错误，612 项 Core 检查通过。macOS Arm64 主机持有 SQLite 写入事务和仓储互斥锁时，旧查询在受控持锁 250 毫秒后返回，共用时 253.38 毫秒。候选交替读取两种标签 40 次，全部读到已提交状态，P95 为 0.26 毫秒。Windows 测试机仍停在系统安装许可页，候选实拍和菜单首帧耗时待测。[双端原图和受控测试记录](../reports/windows/panel-interaction-retest-2026-11-26.md#写入期间的标签右键菜单)

OpenSpec、网站和 i18n 检查通过。桌面脚本与上一轮通过 PowerShell 语法检查的脚本逐字相同。[候选安装程序](dist/Pasto-Windows-0.1.0-x64-Setup-tab-menu-snapshot-qa.exe) 为 262,195,518 字节，SHA256 `b9b8853bc08325ef93fd410fc17b10a1c4f1c4255ed5427395d1b25ad16feb26`，1608 个安装文件逐项校验通过。测试盘 `pasto-tab-menu-snapshot-tests.iso` 为 389,869,568 字节，SHA256 `62375cbec9bb3697939c50346ea718470f424d754e48df14777458206f9033a4`，20 个文件逐项校验通过，含 73 个桌面用例和 313 个固定截图状态。

## 2026-11-27 删除历史的查询与焦点

Windows x64 应用和桌面用例交叉编译无警告或错误。610 项 Core 检查和八项受控检查通过。受控检查覆盖离开控件、迟到结果、新请求和持有存储锁期间取消。在 macOS 主机的单次样本中，存储锁保持占用，查询在取消后 35.57 毫秒返回。Windows 测试机仍停在系统安装许可页，切换焦点和新确认框的实拍及首帧耗时待测。[本轮对比图、原图和日志](../reports/windows/settings-shortcuts-mcp-2026-11-23.md#2026-11-27-删除历史的查询与焦点)

OpenSpec、网站和 PowerShell 检查通过。[候选安装程序](dist/Pasto-Windows-0.1.0-x64-Setup-settings-history-focus-qa.exe) 为 262,194,901 字节，SHA256 `456091d4675971da6b2f067e637a37e2c61393d8bb29a47c673168e3928eaf37`，1608 个安装文件逐项校验通过。测试盘 `pasto-settings-history-focus-tests.iso` 为 389,865,472 字节，SHA256 `737904553690ed1c44f293cfa17be149062c700a725f62de93f9f26c5b078858`，20 个文件逐项校验通过。测试盘包含 73 个桌面用例及 313 个固定截图状态，本轮新增 `clear-history-check-focus-kept.png` 和 `clear-history-check-current-sheet.png`。

## 2026-11-27 MCP 配置复制与弹层重开

Windows x64 应用及桌面用例交叉编译通过。本机 MCP 标准输入输出烟测及五项复制反馈受控检查通过。macOS 原生表单采集复制完成状态。Windows 测试机仍停在系统安装许可页，系统剪贴板占用、重开弹层截图与真实响应时间待测。[对比图、原图及日志](../reports/windows/settings-shortcuts-mcp-2026-11-23.md#2026-11-27-mcp-配置复制与弹层重开)

OpenSpec、网站和 PowerShell 检查通过。[候选安装程序](dist/Pasto-Windows-0.1.0-x64-Setup-mcp-copy-feedback-qa.exe) 为 262,194,805 字节，SHA256 `43d72110cae07bbca2e040378d27929b8a2dc18d826415d4d2ced9cceae002ae`，1608 个安装文件逐项校验通过。测试盘 `pasto-mcp-copy-feedback-tests.iso` 为 389,859,328 字节，SHA256 `b81b56602dfe7e10a4011a540a72dbadc36ae31111f904fa2795aeb5e2a1169b`，20 个文件逐项校验通过，含 73 个桌面用例和 311 个固定截图状态。

## 2026-11-27 组内重排首帧与后台保存

Windows x64 应用及桌面用例通过交叉编译。macOS 主机用生产代码和受控后台任务通过八项排序状态检查，另通过 610 项 Core 检查。候选先重排已载入卡片，后台写入失败时恢复原顺序。完整桌面用例包含实际 SQLite 锁和失败写入，Windows 测试机仍停在安装许可页，实拍及松手到出帧耗时待测。[双端对比图、原图与验证记录](../reports/windows/panel-response-2026-11-26.md#组内重排首帧与后台保存)

OpenSpec、网站和 PowerShell 检查通过。[候选安装程序](dist/Pasto-Windows-0.1.0-x64-Setup-group-reorder-first-frame-qa.exe) 为 262,194,866 字节，SHA256 `100fdfeb5d7fe9a4e1025e9c58e6728a234b44939529563d1cb4bf0b17afdaa4`，1608 个安装文件逐项校验通过。测试盘 `pasto-group-reorder-first-frame-tests.iso` 为 389,853,184 字节，SHA256 `d579d309be158d738a5a50fe361107f095bd6f1e1e479b6e951425780ebb3a62`，20 个文件逐项校验通过，含 73 个桌面用例和 309 个固定截图状态。完整烟测另采集锁定时重排及回滚。

## 2026-11-27 组内拖动落点与排序写入

Windows x64 应用与桌面用例交叉编译无警告或错误。609 项 Core 检查通过。万条组内相邻重排 P95 从 17.60 降到 8.22 毫秒，首项移到末尾约 18 毫秒。macOS 用原生排序入口记录三个结果，Windows 测试机仍在安装许可页，三个真实落点及松手至出帧耗时待实测。[对比图、原图和基准](../reports/windows/panel-response-2026-11-26.md#组内拖动落点与排序写入)

OpenSpec、网站和 PowerShell 检查通过。[候选安装程序](dist/Pasto-Windows-0.1.0-x64-Setup-group-reorder-drop-range-qa.exe) 为 262,194,437 字节，SHA256 `7f8ced5b6fd6d115787c95a26e56bc50dd421524ee56bc098f491c6713e744d2`，1608 个安装文件逐项校验通过。测试盘 `pasto-group-reorder-drop-range-tests.iso` 为 389,849,088 字节，SHA256 `430360be23a69a6dd2e77a0f06f9d68c10cf9a8cd5fc2ca6e22f3da970c591c4`，20 个文件逐项校验通过，含 73 个桌面用例和 309 个固定截图状态。完整烟测另覆盖三个组内留白落点及排序结果。

## 2026-11-27 单卡与多卡拖动缩略图

macOS 原生拖动缩略图验证单卡和多选图的中心不透明度分别为 80% 和 100%，采集后保留源面板选区。Windows x64 应用及桌面用例交叉编译零警告、零错误，新增核对三张合成缩略图、位图冻结和 Esc 取消。Windows 测试机仍在安装许可页，Windows 截图、指针锚点和拖动耗时待测。[对比图、原图及采集记录](../reports/windows/panel-response-2026-11-26.md#单卡与多卡拖动缩略图)

OpenSpec、网站及 PowerShell 检查通过。[候选安装程序](dist/Pasto-Windows-0.1.0-x64-Setup-multiple-card-drag-preview-qa.exe) 为 262,193,667 字节，SHA256 `f82dae4197bca13d022145f383d002df4cf16560f313d133b782de19b544fa92`，1608 个安装文件逐项校验通过。测试盘 `pasto-multiple-card-drag-preview-tests.iso` 为 389,847,040 字节，SHA256 `983d6f1c18756d06d1fb400c022faed45af0d93e2fa9af45b861cdcb9b942412`，逐项核对 20 个文件，含 73 个桌面用例和 309 个固定截图状态。

## 2026-11-27 多选卡片的按下与拖动

交叉编译 Windows x64 应用及桌面用例，零警告、零错误。macOS 原生用例确认松开后保留多选、约 458 毫秒后恢复单选，以及移动 1 点取消收起。候选跳过普通按下的选区数组分配，旧逻辑在万条样本上平均每次分配 80,096 字节。Windows 测试机仍停在安装许可页，候选选区、拖动和耗时待测。[对比图、原图、测试用例和测量原始记录](../reports/windows/panel-response-2026-11-26.md#多选卡片的按下与拖动)

OpenSpec、网站和 PowerShell 检查通过。[候选安装程序](dist/Pasto-Windows-0.1.0-x64-Setup-card-selection-press-qa.exe) 为 262,192,948 字节，SHA256 `46de80862c3c837bae7b553a92300b276b08fc53bb22c1dec24d34300abcdbac`，1608 个安装文件逐项校验通过。测试盘 `pasto-card-selection-press-tests.iso` 为 389,844,992 字节，SHA256 `2bcacee7cd61125842d10704ee08ed723dbf8881472574d3772cfe5d669add36`，20 个文件逐项校验通过，含 73 个桌面用例和 308 个固定截图状态。

## 2026-11-27 单击卡片标题与双击回贴

macOS 离屏原生卡片验证单击标题后进入编辑并保留所输草稿。Windows x64 应用和桌面用例交叉编译零警告、零错误。用例核对单击改名首帧、编辑框内双击选词，以及双击卡头只向原输入框回贴一次。Windows 测试机仍停在系统安装许可页，实际截图及耗时待测。[对比图、原图和用例](../reports/windows/panel-response-2026-11-26.md#单击卡片标题与双击回贴)

OpenSpec、网站和 PowerShell 检查通过。[候选安装程序](dist/Pasto-Windows-0.1.0-x64-Setup-card-title-pointer-qa.exe) 为 262,191,945 字节，SHA256 `9bbc40d36adec16cf7024eb72926b7ee6652184056577576deb5a83f7f076ea4`，1608 个安装文件逐项校验通过。测试盘 `pasto-card-title-pointer-tests.iso` 为 389,842,944 字节，SHA256 `e5937c3886d7006b929e8c7c9fcedeae700fbd38925d359c94efe32093510f3a`，20 个文件逐项校验通过，含 73 个桌面用例和 306 个固定截图状态。

## 2026-11-27 卡头字重与行内改名

Windows x64 应用和新增桌面用例交叉编译零警告、零错误。macOS 同一链接的原生卡片采集常规卡头和紧凑行内输入，确认原生编辑器持有草稿。Windows 用例覆盖常规和紧凑字重以及编辑中的图案变化、焦点、草稿、光标与取消。测试机仍停在系统安装许可页，Windows 截图及出帧耗时待测。[对比图、原图与用例](../reports/windows/panel-response-2026-11-26.md#卡头字重与行内改名)

OpenSpec、网站和 PowerShell 检查通过。[候选安装程序](dist/Pasto-Windows-0.1.0-x64-Setup-card-header-editor-style-qa.exe) 为 262,191,727 字节，SHA256 `649957b49d6d76c4f143e3e96a2b83056dcade62580e9dece3d6e405ed2cb458`，1608 个安装文件逐项校验通过。测试盘 `pasto-card-header-editor-style-tests.iso` 为 389,842,944 字节，SHA256 `b8dbd4141f39873da118d30970863ccfb54fd85056a018edadc47225fb264b54`，20 个文件逐项校验通过，含 73 个桌面用例和 306 个固定截图状态。

## 2026-11-27 紧凑链接卡头配色

Windows x64 应用和桌面用例交叉编译零警告、零错误。静态核对长方形封面的判定、预览开关、紧凑条件及标题与时间的白色透明度。新增用例核对三类紧凑链接的配色、标准卡头、复用方形图标以及关闭后重新开启预览。Windows 测试机仍停在安装许可页，实际配色和首帧耗时待测。[双端对比图、原图和用例](../reports/windows/panel-response-2026-11-26.md#紧凑链接卡头配色)

OpenSpec、网站和 PowerShell 检查通过。[候选安装程序](dist/Pasto-Windows-0.1.0-x64-Setup-compact-link-cover-ink-qa.exe) 为 262,192,017 字节，SHA256 `c04ee527f1ba83196419afa098765bf36451aa8244c72af9a4f981b7604acb6f`，1608 个安装文件逐项校验通过。测试盘 `pasto-compact-link-cover-ink-tests.iso` 为 389,838,848 字节，SHA256 `83ec8838bafdc790a50acf4c96d27fc13a8b4eb4b3824e7a2670363ebc58dcd3`，20 个文件逐项校验通过，含 73 个桌面用例和 304 个固定截图状态。

## 2026-11-27 剪贴板占用时的双击回贴

候选版直接回贴遇到系统剪贴板忙碌时异步重试，核对请求、序号和对象归属。Windows x64 应用和桌面用例交叉编译零警告、零错误。macOS 主机的五项受控重试检查通过。Windows 测试机仍停在安装许可页，系统剪贴板锁定用例、实际插入耗时和候选截图待测。[双端历史图、原图及受控日志](../reports/windows/panel-response-2026-11-26.md#剪贴板占用时的双击回贴)

OpenSpec、网站及 PowerShell 脚本检查通过。[候选安装程序](dist/Pasto-Windows-0.1.0-x64-Setup-direct-paste-busy-retry-qa.exe) 为 262,191,520 字节，SHA256 `4be4122a1b8abdec2eb2947c8261aac87ebbf9aa4f704faa0b8dd27c1db50db2`，1608 个安装文件逐项校验通过。测试盘 `pasto-direct-paste-busy-retry-tests.iso` 为 389,836,800 字节，SHA256 `76b5386da7d1f7a27a522dd4e27513274abecf5fc254e4b3a33933d3f73ef1f0`，20 个文件逐项校验通过。测试盘含 73 个界面用例和 304 个固定截图状态，完整测试另运行剪贴板占用用例。

## 2026-11-27 键盘跳到末项的末页读取

候选直接从末端取最多 120 张摘要，使用同一读取快照取得总数和末页位置。万条历史的 Core 末页读取 P95 从 1.84 降到 0.82 毫秒，混合搜索从 9.72 降到 7.69 毫秒。Windows x64 应用和桌面用例交叉编译零警告、零错误。测试机仍停在系统许可页，按键到可见选区的时间和回贴待实测。[末项对照图、原图与 A/B 数据](../reports/windows/panel-response-2026-11-26.md#键盘跳到末项的末页读取)

Core 608 项检查及 OpenSpec、网站与 PowerShell 脚本校验通过。[候选安装程序](dist/Pasto-Windows-0.1.0-x64-Setup-end-tail-reverse-read-qa.exe) 为 262,190,752 字节，SHA256 `9197c5db5e41b323344d06124c300885a1915b28daf4e5ddf6337e14ea103e3a`，1608 个安装文件逐项校验通过。测试盘 `pasto-end-tail-reverse-read-tests.iso` 为 389,828,608 字节，SHA256 `5bb6ce889c4fe2d5708a1bee457e292d52019038dcbe141de02331b2cad4b85d`，20 个文件逐项校验通过。测试盘含 73 个界面用例和 304 个固定截图状态，完整烟测另采集末项选区、跨页和回贴状态。

## 2026-11-27 多页搜索收窄与选区

在同一万条合成记录上，历史收窄至 100 条时，首屏加选区比较 P95 从 6.51 毫秒降至 2.75 毫秒。Core 605 项检查通过，包含 300／301 项差异、跨页选区和位置。Windows x64 应用与桌面用例交叉编译零警告、零错误。Windows 测试机仍停在安装许可页，候选的键入出帧和实际截图待采集。[对照图、原图及 A/B 测量](../reports/windows/panel-response-2026-11-26.md#多页搜索收窄与选区更新)

本轮 [候选安装程序](dist/Pasto-Windows-0.1.0-x64-Setup-search-prefix-selection-qa.exe) 为 262,190,474 字节，SHA256 `e2825079d34516377865353720951e931001e04eddc0dcb7d751da2ac511e266`，1608 个安装文件逐项校验通过。测试盘 `pasto-search-prefix-selection-tests.iso` 为 389,828,608 字节，SHA256 `4a770174eb55a93db5fe2274365c73fd3241fa2ffe8bdf41a215c9a4f5bdcc28`，20 个文件逐项校验通过。打包时遇到历史文件名重名，旧安装程序已按原哈希恢复，并与历史测试盘内的安装程序核对一致。新测试盘的完整烟测另采集 `search-selection-multipage-narrowed.png`。

## 2026-11-27 全局热键的窗口调度

Windows x64 候选将主面板与 Stack 的全局热键命令按输入优先级调度。应用和桌面用例交叉编译零警告、零错误。测试盘的真实热键用例检查两扇窗口与已排队后台工作的先后顺序，并采集首帧耗时和展开画面。Windows 测试机仍停在安装许可页，两种实际耗时和候选截图待测。[对比图、原图与用例](../reports/windows/panel-response-2026-11-26.md#全局热键唤起的调度顺序)

Core 602 项检查、OpenSpec、网站和 PowerShell 脚本校验通过。[候选安装程序](dist/Pasto-Windows-0.1.0-x64-Setup-hotkey-priority-qa.exe) 为 262,190,878 字节，SHA256 `95a8c8832a76b46ddcebad79d5cefcce257c5f8ad45a62dc69865f9e6ea474fa`，1608 个安装文件逐项校验通过。测试盘 `pasto-hotkey-priority-tests.iso` 为 389,828,608 字节，SHA256 `3f09b212898e7fb1100c806e58e3c341ed7e8dbcc9cbc9fb790f9363f2009ab1`，20 个文件逐项校验通过。测试盘含 73 个界面用例和 304 个固定截图状态。

## 2026-11-27 横向滚动的离屏卡片缓存

候选版将 WPF 卡片视口两侧的离屏控件缓存设为各两张。完整桌面采样在同一安装包内切换两种缓存策略，比较容器数量与一万条混合记录上的滚动帧间隔。Windows x64 应用及桌面用例已交叉编译通过，零警告、零错误。Windows 测试机仍停在系统许可页，候选版的截图、长帧和滚动回程的焦点待桌面实测。[对比图、原图和历史数据](../reports/windows/panel-wheel-2026-11-26.md#离屏卡片缓存与滚动长帧)

Core 602 项检查、OpenSpec、网站和 PowerShell 测试脚本检查通过。候选 [Pasto-Windows-0.1.0-x64-Setup-scroll-card-cache-qa.exe](dist/Pasto-Windows-0.1.0-x64-Setup-scroll-card-cache-qa.exe) 为 262,190,441 字节，SHA256 `9c500d537877a6f57d11f1314bbb186f57a2d2a9723518e92bb5db5b25888cb4`，1608 个安装文件逐项校验通过。测试盘 `pasto-scroll-card-cache-tests.iso` 为 389,820,416 字节，SHA256 `667f1033258078e8d47a14b236aad7e7d2be0a0cd626d22d94ef316f5fc564e2`，20 个文件逐项校验通过。测试盘含 72 个界面用例、302 个固定截图状态和混合滚动的两种缓存策略采样。

## 2026-11-27 主面板系统亚克力

候选版在 Windows 11 22H2 及以上可启用 DWM 亚克力，默认使用现有灰底。Windows x64 应用及桌面用例交叉编译零警告、零错误，Core 602 项检查通过。网站链接与中英文文案、OpenSpec 和 PowerShell 测试脚本已通过本地检查。[本轮背景对比图、原图与源码](../reports/windows/panel-response-2026-11-26.md#主面板系统亚克力)

候选 [Pasto-Windows-0.1.0-x64-Setup-native-backdrop-qa.exe](dist/Pasto-Windows-0.1.0-x64-Setup-native-backdrop-qa.exe) 为 262,190,852 字节，SHA256 `c22032b2275270e59e3c9f90e6e959f065cdb6d2b28b5d93e715b4b1c6863ddc`。1608 个安装文件的哈希逐项与构建目录一致。测试盘 `pasto-native-backdrop-tests.iso` 为 389,816,320 字节，SHA256 `79032042175400f9778ec8b6975785a7e9cc52a404de1c8c4762e6f60427e75f`，20 个文件逐项核对通过。桌面计划包含 72 个界面用例及 302 个固定截图状态。支持系统材质时另采集亚克力合成图。

Windows 测试机仍停在安装许可页。候选的背景合成、交互截图、帧间隔和输入响应待 Windows 桌面复测。

## 2026-11-27 搜索过渡中的标签名称

macOS 26.2 的原生过渡帧显示剪贴板和分组名称同步淡化，两者在隐藏名称后仍保留 78／88 点宽。在 12 标签场景重新测量这两项，得到相同宽度。Windows 候选让两类标签共用一个透明度时钟，保留布局宽度、图标位置和搜索期间的点击规则。Windows x64 应用和桌面用例交叉编译零警告、零错误，Core 602 项检查通过。[对比图、原图和源码](../reports/windows/panel-response-2026-11-26.md#搜索过渡中的标签名称)

候选 **Pasto-Windows-0.1.0-x64-Setup-group-title-fade-qa.exe** 为 262,187,440 字节，SHA256 **3e6f730f34576f92b15bb0429848b134e70304b0ac20939aa79d1abdd385dfd5**。1608 个安装文件逐项核对通过。测试盘 **pasto-group-title-fade-tests.iso** 为 389,814,272 字节，SHA256 **363996053875904661d20d4854e820605ad34a87fd2101976b8dbbb7db474b18**，20 个文件逐项核对通过。测试计划含 71 项桌面用例与 299 个截图状态，标签淡入和淡出的中间帧由完整烟测采集。

Windows 会话仍停在系统安装许可页，搜索打开与收起的中间帧、点击耗时和终态间距待桌面复测。

## 2026-11-27 搜索工具栏交叉过渡

macOS 26.2 采集同一面板的展开和收起原生过渡帧，展开采样为放大镜 69%／搜索框 31%，收起采样为 28%／72%。Windows x64 应用和桌面用例交叉编译零警告、零错误，Core 602 项检查通过。桌面用例覆盖两个控件的透明度、搜索框中间宽度、输入焦点、鼠标命中和查询重置。[对比图、原图及源码](../reports/windows/panel-response-2026-11-26.md#搜索工具栏交叉过渡)

候选 **Pasto-Windows-0.1.0-x64-Setup-search-toolbar-transition-qa.exe** 为 262,187,485 字节，SHA256 **6411bfff100389e2cdf7e4e5d405acac328be6623ced9619a6b8ef655735e706**。1608 个安装文件逐项核对通过。测试盘 **pasto-search-toolbar-transition-tests.iso** 为 389,812,224 字节，SHA256 **6b7eae0a2255f52af543e8fabd89608512db5d6c740e15e8af705e628dff65a7**，20 个文件逐项核对通过。测试计划含 71 项桌面用例和 299 个截图状态，搜索工具栏两张中间帧由完整烟测采集。

Windows 会话仍停在系统安装许可页，实际中间帧、背景叠色和输入耗时待桌面采集。两端过渡期间的标签名称显示仍有差异。

## 2026-11-27 新复制取代旧回贴后的面板焦点

macOS 26.2 原生离屏面板保留新复制的文本和图片选区，具名剪贴板在松手后仍保留新文本。Windows x64 应用和桌面用例交叉编译零警告、零错误。受控运行对照生产流程，覆盖旧请求在按住时失效、松开前已有失败结果、正常回贴、普通复制和 Stack。新增 Windows 桌面用例验证真实鼠标、焦点、剪贴板序号和独立输入框。[对比图、原图和用例](../reports/windows/panel-response-2026-11-26.md#新复制取代旧回贴后的面板焦点)

候选 **Pasto-Windows-0.1.0-x64-Setup-paste-superseded-focus-qa.exe** 为 262,186,421 字节，SHA256 **98a84460e32c3d58799d90378eb2e9838fbe1bfbe4940386bb6f3929d9ed6681**。1608 个安装文件逐项核对通过。测试盘 **pasto-paste-superseded-focus-tests.iso** 为 389,810,176 字节，SHA256 **e70a06467435d0e817600aa2735d45adad4485b9b8efa21aa086cfa1662d80c4**，20 个文件逐项核对通过。测试计划含 71 项桌面用例和 299 个截图状态，优先复测为 21 项和 91 个状态。Core 602 项检查通过。

Windows 会话仍停在系统安装许可页。新用例的三个原生截图、前台焦点与旧请求结束耗时待采集。

## 2026-11-27 向左跨页的选区和回贴

macOS 26.2 原生面板以 189 条合成记录验证 0058 → 0059 → 0060，采集同一面板的移动前后截图。Windows x64 应用与桌面用例交叉编译零警告、零错误，Core 602 项检查通过。独立的 SQLite 合成记录检查得到同样的边界和相邻三项。桌面用例校验上一页分批补入时两次方向键与 Enter 的顺序、回贴次数及最终页顺序。[对比图、原图和用例](../reports/windows/panel-response-2026-11-26.md#向左跨页的选区和回贴)

候选 **Pasto-Windows-0.1.0-x64-Setup-earlier-card-page-qa.exe** 为 262,185,750 字节，SHA256 **b45d76dc5af1140672d10f46cb8a3a7a0aeeac1d5431bdadb13cbd5712757644**。1608 个安装文件逐项核对通过。测试盘 **pasto-earlier-card-page-tests.iso** 为 389,808,128 字节，SHA256 **34d188ead86b8cb9ed8ac89e898c1ffb3cae7cdd02dafae9465f94d623a90a76**，20 个文件逐项核对通过。测试计划含 70 项桌面用例与 296 个截图状态，向左跨页在完整烟测中运行。

Windows 会话仍停在系统安装许可页。候选版的视口、回贴请求分批时序和首帧耗时待桌面复测。

## 2026-11-27 图片和来源图标换入时的测量

Windows x64 应用和桌面用例交叉编译零警告、零错误。Core 602 项检查通过。卡片缩略图与来源图标通过只影响绘制的属性更新，来源取色继续跟随当前位图和应用。已有普通图片预览的尺寸计算保留。桌面用例核对换绑前后的测量标记、实际尺寸、图标位置和颜色，并保留 `card-bitmaps-rebound.png` 截图点。[对比图、原图和用例](../reports/windows/panel-response-2026-11-26.md#图片和来源图标换入时的测量)

候选 **Pasto-Windows-0.1.0-x64-Setup-card-render-only-qa.exe** 为 262,186,288 字节，SHA256 **95746b731bafc2bb552787d55134a8d164b5c211531bceb03abc8b967f8ea277**。1608 个安装文件逐项核对通过。测试盘 **pasto-card-render-only-tests.iso** 为 389,808,128 字节，SHA256 **536bbce4c8368375262b1a10ab9743e6a4b29d5933c805bb2d44474ddb33910f**，20 个文件逐项核对通过。测试计划含 70 项桌面用例与 296 个截图状态，优先复测为 20 项与 88 个状态。

Windows 会话仍停在系统安装许可页。换绑截图、到准备帧的耗时和混合媒体滚动帧间隔待采集。

## 2026-11-27 紧凑卡头的未知来源占位

macOS 26.2 原生面板取得来源未知、应用已识别但暂无图标和加入分组三种选中状态。Windows 候选分别显示灰色剪贴板图标、空位和分组色点。六项受控来源判定和 XAML 绑定检查通过。Windows x64 应用和桌面用例交叉编译零警告、零错误，Core 602 项检查通过。[对比图、原图和日志](../reports/windows/panel-response-2026-11-26.md#紧凑卡头的未知来源占位)

候选 **Pasto-Windows-0.1.0-x64-Setup-source-icon-placeholder-qa.exe** 为 262,186,254 字节，SHA256 **6fe5ffcc03dca73879945f8f3cca5d4cc03937d7e60ed3408099e6bf108fbf0e**。1608 个安装文件逐项核对通过。测试盘 **pasto-source-icon-placeholder-tests.iso** 为 389,806,080 字节，SHA256 **b17951adc78fb394798ba655c0cfb76cfad831411677f3a94c9466584732714d**，20 个文件逐项核对通过。测试计划含 70 项桌面用例与 295 个截图状态，优先复测为 20 项与 87 个状态。

Windows 会话仍在系统安装许可页。三个状态的 Windows 原生截图、切换时的实际画面和耗时待桌面复测。

## 2026-11-27 卡头来源图标的尺寸和裁切

macOS 26.2 原生面板用同一来源图标测得常规 62 × 48 点可见区域及紧凑 20 × 20 点图标。Windows 候选同步为贴右裁切与紧凑 8 点右距。七项受控尺寸检查与 XAML 绑定核对通过。Windows x64 应用与桌面用例交叉编译零警告、零错误。Core 602 项检查通过。

候选 **Pasto-Windows-0.1.0-x64-Setup-source-icon-layout-qa.exe** 为 262,184,950 字节，SHA256 **fdd6f9d0d72b42f9e12c5803db0859eaa57b5a6fc9e8b2892047d5631f6ab14e**。1608 个安装文件逐项核对通过。测试盘 **pasto-source-icon-layout-tests.iso** 为 389,801,984 字节，SHA256 **ee71c5f2002cbea0f97ca4bdcbec87eef99fe3eb730a785a520a5678f84b8058**，20 个文件逐项核对通过。测试计划含 70 项桌面用例与 292 个截图状态，优先复测为 20 项与 84 个状态。

Windows 会话仍在安装许可页。实际裁切、紧凑图标右距和跨 DPI 截图待验证，紧凑卡片在未识别来源时仍有占位差异。[对比图、原图与日志](../reports/windows/panel-response-2026-11-26.md#卡头来源图标的尺寸和裁切)

## 2026-11-27 图片卡片来源图标和卡头颜色

macOS 26.2 原生面板采集 Chrome 预设、来源图标取色和无图标三种选中状态，原生计算得到两种有图标的色值。九项受控检查执行生产换绑与缩略图逻辑，覆盖缓存换绑一次提交目标颜色、缺图回退、旧读取取消和完成释放。图标尺寸仍有双端差异。Windows x64 应用及桌面用例交叉编译零警告、零错误。Core 602 项检查通过。

候选 **Pasto-Windows-0.1.0-x64-Setup-source-icon-rebind-qa.exe** 为 262,184,321 字节，SHA256 **4539ac579c1b7faa7955f1f7275d5181e40158d2e45552ec8002ca3389e67120**。1608 个安装文件逐项核对通过。测试盘 **pasto-source-icon-rebind-tests.iso** 为 389,797,888 字节，SHA256 **b87a8114faff6cf801a9e4a750befaa7e39b230df2935638c130786ec5ed2f9a**，20 个文件逐项核对通过。测试计划含 70 项桌面用例与 291 个截图状态，优先复测为 20 项与 83 个状态。

Windows 会话仍在系统安装许可页。Windows 三种原生截图、实际颜色事件和缓存换绑耗时等待桌面验证。[对比图、原图与日志](../reports/windows/panel-response-2026-11-26.md#图片卡片来源图标和卡头颜色)

## 2026-11-27 链接封面和名称换绑

macOS 26.2 原生面板采集链接图案开启、关闭和重新开启，重新开启后封面采样区逐像素一致。宿主执行生产缓存与换绑路径，十项检查通过，确认已缓存的图案和名称各更新一次，无图结果恢复占位。Windows x64 应用及桌面用例交叉编译零警告、零错误。Core 602 项检查通过。

候选 **Pasto-Windows-0.1.0-x64-Setup-link-artwork-rebind-qa.exe** 为 262,184,657 字节，SHA256 **3e6a46f82df7bcbc0e45935f2637913e0bd1e4f1ffc4b918a72b30c5bf66d355**。1608 个安装文件逐项核对通过。测试盘 **pasto-link-artwork-rebind-tests.iso** 为 389,791,744 字节，SHA256 **62ca136530ff8d0ed05f9f221cb31b598719f8e47ba66a18f7a790c6845ce08c**，20 个文件逐项核对通过。测试计划含 69 项桌面用例与 288 个截图状态，优先复测为 19 项与 80 个状态。

Windows 会话仍在系统安装许可页。真实控件换绑及设置切换的三个原生画面、首次出图和缓存恢复耗时等待桌面验证。[对比图、原图与日志](../reports/windows/panel-response-2026-11-26.md#链接封面和名称换绑)

## 2026-11-27 富文本卡片滚回首屏

macOS 26.2 原生面板采集首屏、列表末尾和返回首屏。返回后格式化正文和字符数区域与原图逐像素一致。九项宿主检查使用生产换绑逻辑和缓存，核对旧请求取消、空格式回退和缓存直接提交。Windows x64 应用及桌面用例交叉编译零警告、零错误。Core 602 项检查通过。

候选 **Pasto-Windows-0.1.0-x64-Setup-rich-card-rebind-qa.exe** 为 262,184,016 字节，SHA256 **b2ef317094885e010585ccb171c827d6c7c7509248caaadeef5065613916d28e**。1608 个安装文件逐项核对通过。测试盘 **pasto-rich-card-rebind-tests.iso** 为 389,789,696 字节，SHA256 **4506bfb1a85af48390daeb2f2c353d48db8d9dc90e8024096d60cb89bce7fc03**，20 个文件逐项核对通过。测试计划含 69 项桌面用例与 287 个截图状态，优先复测为 18 项与 75 个状态。

Windows 会话仍在系统安装许可页。完整 Windows 截图、真实控件换绑和返回首个格式化帧的耗时等待桌面验证。[对比图、原图与日志](../reports/windows/panel-response-2026-11-26.md#富文本卡片滚回首屏)

## 2026-11-27 满页分组切换

macOS 26.2 原生面板用 Cmd+→ 切换两个各 60 张卡片的首页并返回，始终选择目标首页首项且保留焦点。受控执行实际 SQLite 仓库和列表更新代码通过七项检查。相同样本的跨记录属性变更从 60 次降到 0 次，复用共有卡片。Windows x64 应用及桌面用例交叉编译零警告、零错误。Core 602 项检查通过。

候选 **Pasto-Windows-0.1.0-x64-Setup-group-page-switch-qa.exe** 为 262,184,118 字节，SHA256 **3da3bf539da5494c6023a6218eaa600d8a0cd6068a1edc8c306921926ca2d382**。1608 个安装文件逐项核对通过。测试盘 **pasto-group-page-switch-tests.iso** 为 389,789,696 字节，SHA256 **0ae9e42a5a7fad1e755d5b85b0c62cc10457d93b5a3ab7c2b59f6e4be9516bbe**，20 个文件逐项核对通过。测试计划含 69 项桌面用例与 286 个截图状态，优先复测为 17 项与 70 个状态。

Windows 会话仍在系统安装许可页，三个对应状态的截图、原生集合事件、焦点与输入到准备帧的耗时待验证。[对比图、原图与日志](../reports/windows/panel-response-2026-11-26.md#满页分组切换)

## 2026-11-27 搜索建议的键鼠交接

macOS 26.2 原生控件验证了初次 End 高亮首项、立即悬停和离开时保留高亮、稍后允许鼠标改选，以及按下鼠标时采纳。Windows x64 应用和桌面用例交叉编译零警告、零错误。受控时钟验证十四项代码分支，覆盖 99／100 毫秒边界、导航和采纳。Core 602 项检查通过。

候选 **Pasto-Windows-0.1.0-x64-Setup-suggestion-handoff-qa.exe** 为 262,183,754 字节，SHA256 **feded05c4d1877f93c377d0a26f7f11222d89dce3d80a0d9f223585487b11518**。1608 个安装文件逐项核对通过。测试盘 **pasto-suggestion-handoff-tests.iso** 为 389,781,504 字节，SHA256 **ee3ef5f53468e6fc50e33345fc4f0aa1b9fb4d0af8468f8541a03a2b829ddcf1**，20 个文件逐项核对通过。测试计划含 68 项桌面用例与 283 个截图状态，优先复测为 16 项与 67 个状态。

Windows 会话仍在系统安装许可页，三个建议状态的截图、鼠标按下采纳和 End 到准备帧的耗时待验证。[对比图、原图与日志](../reports/windows/panel-response-2026-11-26.md#搜索建议的键鼠交接)

## 2026-11-27 设置页快捷键录入

macOS 26.2 使用原生录入控件采集提示、Esc 取消及 F9 按下后的状态。Windows x64 应用和桌面用例交叉编译零警告、零错误。八项受控代码路径检查与 Core 602 项检查通过。有效绑定一次刷新录入框。长按 Esc 取消后，设置窗口保持打开。

候选 **Pasto-Windows-0.1.0-x64-Setup-shortcut-recording-qa.exe** 为 262,184,135 字节，SHA256 **56aafb1b4b2895e8a78307fe523b12ec04fd7366f669b30ad5fb67e9ea0e5aad**。1608 个安装文件逐项核对通过。测试盘 **pasto-shortcut-recording-tests.iso** 为 389,773,312 字节，SHA256 **c20ff1c5bd5f9331db24285e41713e76ae6a64fefe1c5b6f5a5ce738e048e5bd**。盘内 20 个文件的散列全部核对。测试计划包括 67 项桌面用例和 280 个截图状态，优先复测为 15 项和 64 个状态。

Windows 会话仍在安装许可页。三个 Windows 原生截图、Esc 长按和录入到准备帧的耗时等待桌面验证。[对比图、原图与日志](../reports/windows/panel-response-2026-11-26.md#设置页快捷键录入)

## 2026-11-27 首帧前关闭与立即重开

macOS 26.2 离屏复验了内容未显示时调用收起、正常滑入重开与复开后搜索。Windows x64 应用和桌面用例交叉编译零警告、零错误。十个受控调度检查通过，覆盖首帧前关闭、重复打开、无位移的完成路径、原有滑入滑出和过期回调。

候选 **Pasto-Windows-0.1.0-x64-Setup-instant-toggle-qa.exe** 为 262,184,105 字节，SHA256 **67b9e3961febe867ada75c2ba83d97533320a389e91d0fa0ab8aadb86a887f8a**。1608 个安装文件逐项核对通过。测试盘 **pasto-instant-toggle-tests.iso** 为 389,769,216 字节，SHA256 **b2de584eae77a7df49ee20aab637c0d9e4fc5473d499e5527e3bd637806f2ee8**。盘内 20 个文件的散列全部核对。测试计划包括 66 项桌面用例和 277 个截图状态，优先复测为 14 项和 61 个状态。

Windows 会话仍在安装许可页。两个原生截图、真实输入焦点及重开和搜索的准备帧耗时等待桌面验证。[对照图和原图](../reports/windows/panel-response-2026-11-26.md#首帧前关闭与立即重开)

## 2026-11-27 主面板外观切换与圆角复用

macOS 26.2 离屏验证了浅色、深色和恢复浅色，三态原生玻璃控件及选区保持。深色离屏图出现白底，本轮对比图采用恢复浅色状态。Windows x64 应用和桌面用例交叉编译零警告、零错误。受控测试中 100 条并发外观通知只排队一次读取，两个尺寸交替请求 202 次只创建两条冻结圆角路径。

候选 **Pasto-Windows-0.1.0-x64-Setup-shell-appearance-qa.exe** 为 262,183,900 字节，SHA256 **960cbd44b3468ac8b72c7b4eb53f5694c5b9797db06ee9c6463ffeb4da1784ad**。1608 个安装文件逐项核对通过。测试盘 **pasto-shell-appearance-tests.iso** 为 389,763,072 字节，SHA256 **b1e4e72d3e6c2edb89f6f45e62dbb8adee8e257bc2cbe240536dc1b96a52a346**。盘内 20 个文件的散列全部核对。测试计划包括 65 项桌面用例和 275 个截图状态，优先复测为 13 项和 59 个状态。

Windows 会话仍在安装许可页。桌面实拍、相同背景下的系统玻璃和叠色对照、外观切换准备帧等待桌面验证。[对照图和原图](../reports/windows/panel-response-2026-11-26.md#主面板外观切换与圆角复用)

## 2026-11-27 同页卡片刷新的删除与插入

macOS 26.2 原生面板在移除一条记录及移除并采集同时发生后，均保留编号 13 选区和 512 点偏移。Windows x64 应用和桌面用例交叉编译零警告、零错误。受控同页删除由 178 个集合通知降至 1 个，删除并采集由 179 个降至 2 个。500 个生成样本核对了顺序、实例复用及整页替换。

候选 **Pasto-Windows-0.1.0-x64-Setup-capture-page-qa.exe** 为 262,183,199 字节，SHA256 **77ceaed1e312dfc0395e70d70193e47d4a8e463e5dea0dc4373100b9950706ca**。1608 个安装文件逐项核对通过。测试盘 **pasto-capture-page-tests.iso** 为 389,758,976 字节，SHA256 **a4a6802a34af69633000b34f05c497e4eaef8590459d0c9be69e90dca08d0f70**。盘内 20 个文件的散列全部核对。测试计划包括 64 项桌面用例和 272 个截图状态，优先复测为 12 项和 56 个状态。

Windows 会话仍在安装许可页。卡片焦点、三种 Windows 原生画面及首个准备帧耗时等待桌面验证。[对照图和原图](../reports/windows/panel-response-2026-11-26.md#同页卡片刷新的删除与插入)

## 2026-11-27 双击回贴的面板外松开

macOS 26.2 的原生卡片集合在第二次按下时向具名剪贴板写入第二张卡片一次。窗口外松开后，剪贴板内容和序列保持。Windows 候选在双击期间捕获鼠标，按系统主副键映射核对释放状态。Windows x64 应用和桌面用例交叉编译零警告、零错误，十项受控输入检查与 Core 602 项检查通过。

候选 **Pasto-Windows-0.1.0-x64-Setup-paste-capture-qa.exe** 为 262,183,059 字节，SHA256 **e58dcd60c5b540e3189d419d161d153688a2f6304c34db12e1d856d12ee24ad8**。1608 个安装文件逐项核对通过。测试盘 **pasto-paste-capture-tests.iso** 为 389,750,784 字节，SHA256 **f1600f8113f898e34ea830b948ff1550fd88b1bfb79ff1a43582cdb05af6ed12**。盘内 20 个文件的散列全部核对。测试计划包括 63 项桌面用例和 269 个截图状态，优先复测为 11 项和 53 个状态。

Windows 会话仍在安装许可页。窗口外松开的实际捕获、原焦点与文本插入、三种画面和分段耗时等待桌面验证。[对照图和 macOS 原图](../reports/windows/panel-response-2026-11-26.md#双击回贴的面板外松开)

## 2026-11-27 从标签横滚切换到键盘定位

macOS 26.2 原生分组切换验证了首个可见分组、循环至末尾、返回剪贴板。标签偏移依次为 0、407.5、0 点。Windows x64 应用及用例交叉编译零警告、零错误。18 项受控行为验证通过。模拟一批待提交的 20,000 次滚轮增量，累计路径的托管分配从 640,000 字节降至 0 字节。

候选 **Pasto-Windows-0.1.0-x64-Setup-group-wheel-handoff-qa.exe** 为 262,183,198 字节，SHA256 **03beb3ac2fb7413456936aad870466fe0598145effd6aa8c720aa938c17ff38d**。1608 个安装文件逐项核对通过。测试盘 **pasto-group-wheel-handoff-tests.iso** 为 389,744,640 字节，SHA256 **07275572619b68d2a99e1876ad4425bb054903d030150b9afd49dacc68229ecf**。盘内 20 个文件的散列全部核对。测试计划包括 62 项桌面用例和 266 个截图状态，优先复测为 10 项和 50 个状态。

Windows 会话仍在安装许可页。真实输入交接、四个状态截图和按键到首个移动帧的耗时等待桌面验证。[对照图和 macOS 原图](../reports/windows/panel-response-2026-11-26.md#从标签横滚切换到键盘定位)

## 2026-11-27 主面板标签横向浏览

macOS 26.2 用原生标签视口采集 0、128、64 点偏移。当剪贴板标签滚出视口时，选中的卡片及其蓝框保持。Windows 候选支持两类滚轮，标签条与卡片区共用偏移累加与反向抵消逻辑。Windows x64 应用和桌面用例交叉编译零警告、零错误，同一份偏移代码的十项受控调度验证通过。

候选 **Pasto-Windows-0.1.0-x64-Setup-group-wheel-qa.exe** 为 262,183,097 字节，SHA256 **a3d641f4955e3697d62391b678df64cf99d4aceaf37f8afde3c6fb80744163ce**。1608 个安装文件逐项核对通过。测试盘 **pasto-group-wheel-tests.iso** 为 389,740,544 字节，SHA256 **ab3aaa1319617771f5af86f06341bc5f3f529436e985142e515ed5cd2b706cfe**。盘内 20 个文件的散列全部核对。测试计划包括 61 项桌面用例和 262 个截图状态，优先复测为 9 项和 46 个状态。

Windows 会话仍在安装许可页，标签横滚原生截图、选区与焦点保持、回退和键盘定位及首个移动帧耗时等待桌面验证。[对照图及 macOS 三个原图](../reports/windows/panel-response-2026-11-26.md#主面板标签横向浏览)

## 2026-11-27 预览正文拼写语言

macOS 26.2 采集了附着和独立预览的自动识别与手动法语状态。Windows 候选在后台识别主要语言，并提供已安装的词典下拉列表。应用与桌面用例交叉编译零警告、零错误。11 项词典选择及回退、两项检测边界和三项 Windows SDK x64 结构布局通过校验。Core 602 项检查通过。

候选 **Pasto-Windows-0.1.0-x64-Setup-preview-spelling-language-qa.exe** 为 262,182,494 字节，SHA256 **1c2f74a8e5759ec89001b6d53d8357542d86539738692a93393a49b456b23eb5**。1608 个安装文件逐项核对通过。测试盘 **pasto-preview-spelling-language-tests.iso** 为 389,732,352 字节，SHA256 **b6c45e22f2c6ce529091f54d4a4d83b9a25470f4db423f470b2edf6b113b18c0**。盘内 20 个文件的散列全部核对。测试计划包含 60 项桌面用例与 259 个截图状态，其中优先复测为 8 项与 43 个状态。

Windows 测试机仍显示系统安装许可页，真实词典切换、四个 Windows 截图状态及打开首帧耗时等待桌面验证。[对照图与原图](../reports/windows/panel-response-2026-11-26.md#预览正文拼写语言)

## 2026-11-27 预览正文拼写面板

macOS 26.2 的附着和独立预览均有打开、下一处、忽略后和再次回绕的原生图。Windows 选区逻辑对照同一原生范围通过，忽略只作用于当前预览。Windows x64 应用和界面用例交叉编译通过，零警告、零错误。

候选 **Pasto-Windows-0.1.0-x64-Setup-preview-spelling-panel-qa.exe** 为 262,177,703 字节，SHA256 **17c2a318fad341312f9859a21e81d03c8ce7063664a30504ed82771c7ecf4254**。1608 个安装文件逐项核对通过。测试盘 **pasto-preview-spelling-panel-tests.iso** 为 389,720,064 字节，SHA256 **b74fe3f551c87c3e06ceb2d2b5d202452199a0b6a87f64041488cd35aa1995ae**，20 个文件逐项核对通过。首批 7 项用例准备了 39 个截图状态，完整优先套件为 59 项和 255 个截图状态。[当前候选安装包](dist/Pasto-Windows-0.1.0-x64-Setup-preview-spelling-panel-qa.exe)

Windows 测试机仍停在安装许可页，候选建议词、原生截图与首帧待桌面实测。[对照图及验证日志](../reports/windows/panel-response-2026-11-26.md#预览正文拼写面板)

## 2026-11-27 预览正文检查文稿

macOS 26.2 通过原生命令依次选中 `reciept`、`mispelled`、`reciept`，附着和独立预览均保留正文。Windows 同一份选区选择代码使用原生样本范围验证三次选择及四个边界条件。应用与桌面用例交叉编译通过，零警告、零错误。

候选 **Pasto-Windows-0.1.0-x64-Setup-preview-spelling-qa.exe** 为 262,173,319 字节，SHA256 **45eb4d6984465f4c40357ab2562844e7d44fc7dff1757289dfcf4002b44bcff2**。1608 个安装文件逐项核对通过。测试盘 **pasto-preview-spelling-tests.iso** 为 389,705,728 字节，SHA256 **9dff1e49db7182c71e9ae9458ac67fdf8211fb0c3bd9006f7cf3e2ae7b16ed3c**，20 个文件逐项核对通过。首批 6 项用例准备了 32 个截图状态。完整优先套件为 58 项用例与 248 个截图状态。[当前候选安装包](dist/Pasto-Windows-0.1.0-x64-Setup-preview-spelling-qa.exe)

Windows 测试机仍停在系统安装许可页，本机词典、跨格式选区、桌面截图与响应耗时待实测。[本轮对比图和原图](../reports/windows/panel-response-2026-11-26.md#预览正文检查文稿)

## 2026-11-27 桌面复测准备

只读查询确认 Windows 11 虚拟机正在运行，画面停在 Microsoft 软件许可条款页。虚拟系统盘为 64 GiB。逐项核对测试缓存和生成的光盘镜像后，将可共享的磁盘块改为 APFS 写时复制，保留原路径、内容及时间戳。主机可用空间从约 475 MiB 恢复到约 26 GiB。许可由用户在 Chrome 会话里阅读和决定。[测试机原图](../reports/windows/panel-reference-evidence-2026-11-26/windows-11-install-license-live.png)

新测试盘 `pasto-preview-translation-tests.iso` 为 389,691,392 字节，SHA256 为 `146e2c8f43ff8e61bdc3cd699c01b4922bec6dac4836cad01bdbaffe8d199e4d`。20 个归档文件逐项解包比对通过，含当前候选安装程序和微软官方 Visual C++ x64 运行时安装程序。PowerShell 语法已检查。首批用例核对标签命名、键盘换标签、面板动画、双击回贴和正文翻译，准备了 27 个截图状态。完整优先套件为 57 项用例和 243 个截图状态。[Visual C++ x64 官方下载](https://learn.microsoft.com/en-us/cpp/windows/latest-supported-vc-redist/)

![macOS 原生参考和 Windows 测试机的系统许可页](../reports/windows/panel-reference-evidence-2026-11-26/desktop-qa-readiness-comparison.png)

应用安装、原生截图和操作耗时均待进入 Windows 桌面后实测。性能记录将注明虚拟机及 x64 应用执行环境。[主面板优先实测范围](../reports/windows/panel-interaction-retest-2026-11-26.md#四项主面板优先复测)

## 2026-11-27 预览正文翻译

附着与独立预览已接入正文翻译。Windows 应用和用例交叉编译通过，零警告、零错误。Apple 芯片 Mac 上使用相同 C# 调用和真实中英模型验证单进程复用、取消、接续新请求及运行时缺失后重试。一次冷请求和随后一次热请求分别为 408.35 毫秒和 119.72 毫秒。

候选 **Pasto-Windows-0.1.0-x64-Setup-preview-translation-qa.exe** 为 262,167,569 字节，SHA256 **bccda5bae2d0075ec5fc7facf7425f974b9786455927ad14582bca852f9eb629**。1608 个安装文件逐项核对通过。测试脚本语法通过，含 57 项优先用例和 243 个截图状态，其中新增 6 个翻译状态。翻译使用 Microsoft Visual C++ x64 运行时。[当前 x64 候选安装包](dist/Pasto-Windows-0.1.0-x64-Setup-preview-translation-qa.exe)

Windows 会话仍停在系统安装许可页，候选在 Windows 的运行、原生截图和首帧耗时待测。[本轮对比图、原图及用例](../reports/windows/panel-response-2026-11-26.md#预览正文翻译)

## 2026-11-27 预览正文翻译后端

macOS 26.2 独立预览的原生菜单可调度翻译命令。附着与独立预览的英文、中文选区截图已归档。Windows x64 离线翻译后端装配目录有 1065 个文件，其中 56 个 PE 文件架构均为 x64。装配前校验所有依赖和模型归档的 SHA256。CTranslate2 本机扩展需要可用的 Visual C++ x64 运行时。

用同一份进程代码在 Apple 芯片 Mac 验证中英双向、UTF-8、多段、CRLF、长段、错误请求后复用及退出。短句英文到中文热测 P95 为 59.28 毫秒，中文到英文为 47.30 毫秒，英文到中文首次加载和响应合计 173.22 毫秒。Windows 桌面仍停在系统许可页，翻译后端的 Windows 启动、应用接入及桌面性能待验证。[本轮对比图和测量](../reports/windows/panel-response-2026-11-26.md#预览正文翻译)

## 2026-11-27 预览正文查词

macOS 26.2 的独立预览原生菜单包含 Look Up “beta”。归档了附着和独立窗口的选区截图，采集时未出现原生释义弹层。英文与中文 SQLite 词库完整性校验通过，可从上游归档逐字节重建。Apple 芯片 Mac 上运行与 Windows 候选相同的查询代码，英文、词形还原、全角、简繁中文、未命中和取消通过。连续 300 次混合热查询的 P95 为 0.045 毫秒。

Windows 应用及桌面用例交叉编译通过，零警告、零错误。候选 **Pasto-Windows-0.1.0-x64-Setup-preview-lookup-qa.exe** 为 84,609,322 字节，SHA256 **6446dd8f84aa93431a6275f931ee131b1fc645e4ea55fd08bd1afa6deb7bdf76**，543 个安装文件逐项核对通过。测试盘 **pasto-preview-lookup-tests.iso** 为 193,245,184 字节，SHA256 **4f25d337fd9b53befa2e1047f7ff7b8fbe1963f269b0ff3f26259c1ef8fda263**，18 个文件逐项核对通过。PowerShell 语法通过，含 56 项优先用例和 237 个截图状态。

Windows 会话停在系统安装许可页，四个新增原生释义截图和点击到首帧的时间待测。[本轮对比图、原图及用例](../reports/windows/panel-response-2026-11-26.md#预览正文查词)

## 2026-11-27 预览正文语音朗读

macOS 26.2 原生菜单验证空闲时的开始和停止状态，以及附着和独立预览中右键空白处定位到句号。主机使用实际后台状态机与替代引擎，连续通过 20 轮懒加载、冷初始化取消、接替、自然结束、停止、重试和释放测试。Windows 应用与新增桌面用例交叉编译通过，零警告、零错误。打包中的 Core 与通过 602 项检查的候选逐字节一致。

候选 **Pasto-Windows-0.1.0-x64-Setup-preview-speech-qa.exe** 为 75,737,231 字节，SHA256 **256e2618c9560f44fa9087a1a27d4dcd88951f5d0c84b6fe0de0f4e170134424**，538 个安装文件逐项核对通过。测试盘 **pasto-preview-speech-tests.iso** 为 184,365,056 字节，SHA256 **847a83c9d089035e3172581f4578e5a8abccbaa3f4c5a34566f5f628a87e9021**，18 个文件逐项核对通过。PowerShell 语法通过，含 55 项优先用例和 233 个截图状态。

Windows 会话仍停在系统安装许可页。新版的五个菜单截图状态、SAPI 实际出声和点击到出声的耗时待实测。[本轮对比图、原图及用例](../reports/windows/panel-response-2026-11-26.md#预览正文语音朗读)

## 2026-11-27 预览正文选区分享

macOS 26.2 原生附着及独立预览的正文分享回调均收到「Alpha beta」选区。富文本回调保留原作蓝色 RGB 34、68、170 及粗体，系统剪贴板序号未变化。Windows 新增用例覆盖原文与富文本数据包、两种窗口的系统面板，以及取消后的选区。应用及用例交叉编译通过，零警告、零错误。安装包内 Core 与通过 602 项检查的前一候选逐字节一致。

候选 **Pasto-Windows-0.1.0-x64-Setup-preview-selection-share-qa.exe** 为 75,693,603 字节，SHA256 **64b0f291600fd0d66f549729e81640ad3651ad2835cacecd2b6681de63d85770**，538 个安装文件逐项核对通过。测试盘 **pasto-preview-selection-share-tests.iso** 为 184,309,760 字节，SHA256 **1ffc497e256d7b4d44507d0ca631563b101358c40251a81b1aa85ac6b18fcb4a**，18 个文件逐项核对通过。PowerShell 语法通过，含 54 项优先用例和 228 个截图状态。

Windows 会话仍停在系统安装许可页。新版选区分享的五个截图状态、Windows DataPackage 和系统面板实际耗时待测。[本轮对比图及原图](../reports/windows/panel-response-2026-11-26.md#预览正文选区分享)

## 2026-11-27 文本预览右键选区

macOS 26.2 原生附着预览和独立窗口用合成右键事件验证无选区选词、选区内保留整段、选区外改选及四个只读命令的可用状态。隔离剪贴板收到完整的 Alpha beta。Windows 应用与新增桌面用例交叉编译通过，零警告、零错误。安装包内 Core 与通过 602 项检查的上一候选逐字节一致。

候选 **Pasto-Windows-0.1.0-x64-Setup-preview-selection-menu-qa.exe** 为 75,705,249 字节，SHA256 **108007f996f5fa377afc301e00bd977c564e6227efda598e28e715758342490a**，538 个安装文件逐项核对通过。测试盘 **pasto-preview-selection-menu-tests.iso** 为 184,311,808 字节，SHA256 **cfc64de8b74c76ba0aea1281d0cee3dbba96d92a01aa7b117b666ca6495d415d**，18 个文件逐项核对通过。PowerShell 语法通过，含 53 项优先用例和 223 个截图状态。

Windows 会话仍停在系统安装许可页。普通文本和两种独立预览的四个原生菜单状态、Windows 剪贴板输出和首帧待实测。[本轮对比图与原图](../reports/windows/panel-response-2026-11-26.md#文本预览右键选区)

## 2026-11-27 长文本预览

macOS 26.2 原生预览对 76,859 字节的合成样本验证开头、文末选区和独立窗口。预览为 390 × 567 点，页脚为 36,825 个字符、4 单词、3,202 行。主机运行实际数据层和计数代码，完整恢复同一段原文。151 次采样的读取和解码 P95 为 0.100 毫秒，统计 P95 为 0.658 毫秒。Core 602 项通过，Windows 应用和桌面用例交叉编译通过，零警告、零错误。

候选 **Pasto-Windows-0.1.0-x64-Setup-long-text-preview-qa.exe** 为 75,714,551 字节，SHA256 **926503a464159e7a08e310b5ac57e7ca0a76c46d9a039d74b753fa94d347ab75**，538 个安装文件逐项核对通过。测试盘 **pasto-long-text-preview-tests.iso** 为 184,309,760 字节，SHA256 **4cfc9cb2b853eb6d401d28ca0a401aa1264159fea7c007bb597029e2c4912a75**，18 个文件逐项核对通过。PowerShell 语法通过，含 52 项优先用例和 219 个截图状态。

Windows 会话仍在系统安装许可页。新版的开头、文末选区及拖离窗口三张截图，连同复制、首帧与导航耗时待实测。[本轮对比图、原图及用例](../reports/windows/panel-response-2026-11-26.md#长文本预览)

## 2026-11-27 文本预览页脚

macOS 26.2 原生附着预览和独立窗口采用同一段含制表符和 CRLF 的文本，均显示 14 个字符、2 单词、4 行。主机运行生产 C# 计数与 Foundation 20 组边界样本一致，RTF 段落转换检查通过。30,510 字节样本经 301 次计时，算法 P95 为 0.324 毫秒。Core 599 项通过。Windows x64 应用与桌面用例交叉编译通过，零警告、零错误。

候选 **Pasto-Windows-0.1.0-x64-Setup-preview-text-counts-qa.exe** 为 75,726,164 字节，SHA256 **2eb03556d3bec41df25a4c015bc1617dab393fb2bdf4fcdf5379a9b734c67b83**，538 个安装文件逐项核对通过。测试盘 **pasto-preview-text-counts-tests.iso** 为 184,313,856 字节，SHA256 **eca131c40d7fb3c7d25b7d9bb23e46ebe7ef10db5cf933891c7fc30905a4ed8b**，18 个文件逐项核对通过。PowerShell 语法通过，含 51 项优先用例和 216 个截图状态。

Windows 会话仍在系统安装许可页。附着预览、拖成独立窗口后切换深色、多段富文本的截图和页脚首帧待测。[本轮对比图、原图与用例](../reports/windows/panel-response-2026-11-26.md#文本预览页脚)

## 2026-11-27 搜索失败与重试

macOS 离屏原生面板通过隔离故障注入验证索引读取失败和重试恢复。重试保持查询，结果区回到正常无结果状态。主机用 Windows 实际状态方法和替代窗口控件通过 8 项检查，覆盖隐藏旧卡、拒绝过期范围、重试期间禁止重复请求和恢复焦点。Windows x64 应用与桌面用例交叉编译通过，零警告、零错误。

候选 **Pasto-Windows-0.1.0-x64-Setup-search-failure-qa.exe** 为 75,679,604 字节，SHA256 **2b34fb2790a3bbe82cdd1bc209b0f6f76bb51940c3475432699031361d3f4638**，538 个安装文件与发布目录逐项一致。测试盘 **pasto-search-failure-tests.iso** 为 184,262,656 字节，SHA256 **892cc3676fbe9894cb69ad2904ca61893ee9e5bb9a6e225bfef288b50a4092ee**，18 个文件与测试目录逐项一致。PowerShell 语法通过，包含 50 项优先用例和 213 个不同的截图状态。

Windows 会话仍在系统安装许可页。候选的五个截图状态、实机焦点和首帧耗时待测。本轮对比图下方取自旧包的普通无结果状态。[对比图与原图](../reports/windows/panel-response-2026-11-26.md#搜索失败与重试)

## 2026-11-27 链接封面、图标与占位

macOS 原生视图使用同尺寸和像素色块的封面及方形图，采集常规、关闭图案、紧凑和独立预览四个状态。Core 599 项通过。主机用实际解析、缓存代码和替代位图解码器验证并发复用、按完整 URL 和片段分别匹配及指南针回退。Windows x64 应用与桌面用例交叉编译通过，零警告、零错误。候选 **Pasto-Windows-0.1.0-x64-Setup-saved-link-artwork-qa.exe** 为 75,673,293 字节，SHA256 **b18e2b5a1be6cc54484fd045db520a165c64ac771523bfd01e263cd9407b0322**，538 个安装文件一致。测试盘 **pasto-saved-link-artwork-tests.iso** 为 184,248,320 字节，SHA256 **f4f39ccdf74bc99aa77fbe676bc1f6492bc2f5b8ea4346f9f5e6c9ea6ff0c003**，18 个文件一致。PowerShell 语法通过，含 49 项优先用例和 208 个截图状态。

Windows 会话仍在安装许可页。候选版四张截图、WPF 实际解码和首帧耗时待测。[对比图、原图及用例](../reports/windows/panel-response-2026-11-26.md#链接封面图标与占位)

## 2026-11-27 已保存的链接名称

macOS 使用具名剪贴板验证指定 URL 和名称，采集浅深色卡片、关闭图案及深色独立预览两种状态。Core 598 项通过，覆盖旧网址、保存的 HTML、UTF-8 字节偏移、实体、完整长地址和原格式保留。Windows x64 应用和桌面用例交叉编译通过，零警告、零错误。候选 **Pasto-Windows-0.1.0-x64-Setup-saved-link-name-qa.exe** 为 75,709,987 字节，SHA256 **f4d16a42e1b64b10aea77733289e97fe4b1ed4b616c2edfa7dacb4748247c6c0**，538 个安装文件一致。测试盘 **pasto-saved-link-name-tests.iso** 为 184,276,992 字节，SHA256 **28d9d5d0198e68a663e69c5d87ad25bdaba35c9f7ecab7bce1f6855d166ad1c7**，18 个文件一致。PowerShell 语法通过，含 48 项优先用例和 204 个截图状态。

Windows 测试会话仍停在安装许可页。候选版五张对应截图和名称首帧待测。[对比图、原图及桌面用例](../reports/windows/panel-response-2026-11-26.md#已保存的链接名称)

## 2026-11-27 快贴后的选区与历史顺序

macOS 离屏原生面板确认第二张置顶后，选区在重开时仍指向原第一张。Windows 的主机替代环境使用真实 SQLite，验证首页无需读取、尾页只读一次、原首张身份和迟到结果丢弃。预热后各采样 100 次，旧的 9 条查询 P95 为 0.123 毫秒，命中标准首屏缓存 P95 为 0.009 毫秒。Windows x64 应用和桌面用例交叉编译通过。候选 **Pasto-Windows-0.1.0-x64-Setup-quick-paste-selection-qa.exe** 为 75,689,853 字节，SHA256 **225e6a7e8d3abd3864b48513557e4b57a4c3d3e6078eb1b88d70be1955314339**，538 个安装文件一致。测试盘 **pasto-quick-paste-selection-tests.iso** 为 184,248,320 字节，SHA256 **4df7ee4cb8b543199d8dfc916684a615332c312b98c186c63691e998a0d32ae8**，18 个文件一致。PowerShell 语法通过，含 47 项优先用例和 199 个截图状态。

Windows 会话仍在安装许可页。五个快贴相关桌面状态及首屏和尾页的界面首帧待测。[对比图、原图及桌面用例](../reports/windows/panel-response-2026-11-26.md#快贴后的选区与历史顺序)

## 2026-11-27 卡片快捷键提示

macOS 原生视图验证标准及深色紧凑卡片上的释放、快贴编号、纯文本图标和组合状态。两种尺寸的提示高 19 点、圆角 4 点、右侧及底部间距 8 点。主机替代环境执行生产状态和编号逻辑，覆盖修饰键组合、停用、改键、结果失效、焦点离开及尾页编号。Windows x64 应用与桌面用例交叉编译通过。候选 **Pasto-Windows-0.1.0-x64-Setup-card-shortcut-hints-qa.exe** 为 75,679,494 字节，SHA256 **8c17afe8ec930d9b62599f5f11ef2791f4a2b3a9a57e871a7cd55291952a5137**，538 个安装文件一致。测试盘 **pasto-card-shortcut-hints-tests.iso** 为 184,229,888 字节，SHA256 **57faacf35189b4eb6347ac0d391db13d67319c5b4d888dad7b347e1253f465eb**，18 个文件一致。PowerShell 语法通过，含 46 项优先用例和 194 个截图状态。

Windows 会话仍停在安装许可页。候选版七个状态的截图和改变修饰键到提示首帧的耗时待测。[对比图、原图与桌面用例](../reports/windows/panel-response-2026-11-26.md#卡片快捷键提示)

## 2026-11-26 数字键快速回贴的释放顺序

主机替代环境执行生产释放等待和派发逻辑，覆盖主键区 2 和小键盘 2、先松开 Ctrl、重复键、分页时从历史开头按编号选卡及单次派发。macOS 原生面板的 ⌘2 写回第二张卡片，使用具名剪贴板核对文本。Windows x64 应用和桌面用例交叉编译通过。候选 **Pasto-Windows-0.1.0-x64-Setup-quick-paste-release-qa.exe** 为 75,668,086 字节，SHA256 **e389214cf5af556f3304511a108aa3e25bb16f650f472914cff6b511f51a5134**，538 个安装文件一致。测试盘 **pasto-quick-paste-release-tests.iso** 为 184,211,456 字节，SHA256 **baeacbf30f9b734549f7e82386a436dd8552c3125d963f0447d2ccb0a6244420**，18 个文件一致。PowerShell 语法通过，含 45 项优先用例和 187 个截图状态。

Windows 会话仍停在安装许可页。候选版主键区和小键盘的四张截图、实际回贴位置及松键到文字出现的耗时待测。[对比图、原图与桌面用例](../reports/windows/panel-response-2026-11-26.md#数字键快速回贴的释放顺序)

## 2026-11-26 准备回贴时保留新复制

主机替代环境验证生产派发和提交逻辑，覆盖新系统复制、正常回贴、写入重试、显式复制及 Stack 快捷键。macOS 在隔离的 AppKit 进程中验证写回图片再复制文本，采集两个状态。Windows x64 应用和桌面用例交叉编译通过。候选 **Pasto-Windows-0.1.0-x64-Setup-panel-system-copy-qa.exe** 为 75,693,516 字节，SHA256 **3f11af7197b8ef08d4c237ff34290177f524bd1298df451f75bf563708918a83**，538 个安装文件一致。测试盘 **pasto-panel-system-copy-tests.iso** 为 184,231,936 字节，SHA256 **6d537dc9734770e3dc80955a74925a17950aa11c5b43c664f88f478cd4bab8c5**，18 个文件一致。PowerShell 语法通过，含 44 项优先用例和 183 个截图状态。

Windows 会话仍停在安装许可页。候选系统剪贴板回归、桌面实拍和耗时待测。[对照图、原图和用例](../reports/windows/panel-response-2026-11-26.md#准备回贴时保留新复制)

## 2026-11-26 重新打开面板时保护回贴焦点

主机替代环境验证旧图片解码挂起时重开面板，核对目标重捕获、旧回贴退出和新面板保留。macOS 在隔离进程中采集原生面板隐藏前、重新显示后和换选文本三张截图，并核对私有剪贴板。Windows x64 应用及桌面用例交叉编译通过。候选 **Pasto-Windows-0.1.0-x64-Setup-panel-paste-reopen-qa.exe** 为 75,690,829 字节，SHA256 **acb13a52195d4c4b68d4ddab0515388c7d42cb45831d04a06d6f1b85d78d9861**，538 个安装文件一致。测试盘 **pasto-panel-paste-reopen-tests.iso** 为 184,227,840 字节，SHA256 **116b219c9a6553ab5857bb933cf983e7f20c3c4f39fe480aa5a7cfcce7224a81**，18 个文件一致。PowerShell 语法通过，含 44 项优先用例和 182 个截图状态。

Windows 测试会话仍停在安装许可页。新版四个桌面状态、实际回贴位置和重新打开的首帧耗时待测。[对照图、原图和用例](../reports/windows/panel-response-2026-11-26.md#重新打开面板时保护回贴焦点)

## 2026-11-26 后发卡片复制与回贴

主机替代环境验证面板请求替换、独立保存目标、旧请求退出、Stack 读取顺序、取消 COM 重试及提交回调。macOS 原生卡片依次写回 1600 × 1200 图片和文本，图片字节完整，后发文本移到历史首位。Windows x64 应用及桌面用例交叉编译通过。候选 **Pasto-Windows-0.1.0-x64-Setup-panel-copy-supersession-qa.exe** 为 75,694,100 字节，SHA256 **caa070748df2a70f71cc16a34e9a789bd6761c76179592b4b8a64d7f6266ddc2**，538 个安装文件一致。测试盘 **pasto-panel-copy-supersession-tests.iso** 为 184,221,696 字节，SHA256 **935719f5a4f3b430749247018114544b810532599f54579933c0900a81220352**，18 个文件一致。PowerShell 语法通过，含 43 项优先用例和 178 个待采集截图状态。

Windows 测试会话仍停在安装许可页。实际快捷键、原窗口回贴、复制反馈首帧和新版实拍待验证。[对照图、原图和用例](../reports/windows/panel-response-2026-11-26.md#后发卡片复制与回贴)

## 2026-11-26 文本卡片摘要与全文字符数

Core 593 项通过，覆盖 UTF-16 全文计数、副本、编辑和旧记录补全。macOS 同一份 1560 单元的样本验证 500 单元正文截取，采集含「1,560 个字符」的标准卡片及隐藏计数的紧凑卡片。Windows x64 应用与桌面用例交叉编译通过。候选 **Pasto-Windows-0.1.0-x64-Setup-text-card-count-qa.exe** 为 75,666,471 字节，SHA256 **efc3eff2c18731b2bbf8d2e20cf10753c1e6fb6522f1cbce1317a94eba0390ad**，538 个安装文件匹配。测试盘 **pasto-text-card-count-tests.iso** 为 184,186,880 字节，SHA256 **5d6f25986ae0f7dbde5c974fc8ac596becadea825e557de2426243973e287839**，18 个文件匹配。PowerShell 语法通过，含 42 项优先用例和 175 个待采集截图状态。

Windows 测试会话仍停在安装许可页。候选版相同样本的渐隐、底部边距、字号及首帧耗时待桌面复测。[对照图、原图和用例](../reports/windows/panel-interaction-retest-2026-11-26.md#文本卡片摘要与全文字符数)

## 2026-11-26 富文本卡片样式与滚动复用

Core 589 项通过，核对搜索摘要读取时取得正确的原始 RTF 内容路径。共享缓存回归覆盖并发合并、取消、迟到请求、最近使用淘汰与重试。macOS 使用与 Windows 桌面用例相同的 RTF 采集浅深色卡片，用私有剪贴板验证原始字节。Windows x64 应用及桌面用例交叉编译通过。候选 **Pasto-Windows-0.1.0-x64-Setup-rich-card-style-qa.exe** 为 75,709,351 字节，SHA256 **aeb10424dd906b95f71e31645b5161e026167075ed0a3da1561288a8c7d9e67c**，538 个安装文件匹配。测试盘 **pasto-rich-card-style-tests.iso** 为 184,225,792 字节，SHA256 **ee81f46a97304d5b2548d0ccc3e881ae746595c6f48f19d569a8e62d1d788090**，18 个文件匹配。PowerShell 语法通过，含 41 项优先用例和 173 个待采集截图状态。

Windows 测试机仍停在安装许可页。当前候选的 WPF 卡片像素、首次显示、滚动返回后的首帧耗时与实拍待测。[对照图、原图与桌面用例](../reports/windows/panel-interaction-retest-2026-11-26.md#富文本卡片样式与滚动复用)

## 2026-11-26 RTF 正文提取与搜索

Core 589 项通过，涵盖旧卡片补全、查询命中、标识和历史时间、原格式及去重。macOS 原生卡片和私有剪贴板实测保留两行正文及原始 RTF。Windows x64 应用与桌面用例交叉编译通过。候选 **Pasto-Windows-0.1.0-x64-Setup-rtf-only-qa.exe** 为 75,684,196 字节，SHA256 **f078d0cc3ee37cd18b14f6fcf66977de0448cdf948b3bd3fd7bb600bbb4abacc**，538 个安装文件逐一匹配。测试盘 **pasto-rtf-only-tests.iso** 为 184,195,072 字节，SHA256 **2c32d96b4fb0fb5573c2a3d0a765918e22fbbce0d04932180d69bacdd89ddee5**，18 个文件一致。PowerShell 语法检查通过，包含 40 项优先用例和 169 个待采集截图状态。

Windows 测试机仍停在安装许可页。实际 WPF RTF 提取、系统复制、首帧耗时和新版实拍待测。[对照图、原图与用例](../reports/windows/panel-interaction-retest-2026-11-26.md#rtf-正文提取与搜索)

## 2026-11-26 快捷键立即生效与后台保存

Windows x64 应用和桌面用例交叉编译通过。候选 **Pasto-Windows-0.1.0-x64-Setup-shortcut-save-qa.exe** 大小 75,674,524 字节，SHA256 **46eab9b3e2cfc607b0caca73668fe95fb9c8f3db86430fbcf404f25e1d04c8ef**，538 个安装文件逐项匹配。测试盘 **pasto-shortcut-save-tests.iso** 大小 184,178,688 字节，SHA256 **a4255e33ef8384fa2df4d70a2a5a90d8be52d74e371cf635e4ab5c91d3b0f920**，18 个文件匹配。PowerShell 语法通过，包含 39 项优先用例和 167 个待采集截图状态。

主机以替代原生控件和注册器执行生产设置逻辑，验证暂停写入时继续应用快捷键及保留期限、系统冲突、写入顺序和失败保留会话。Windows 测试机仍停在安装许可页，实际注册与唤起、首帧耗时及新版截图待测。[对照图、原图及桌面用例](../reports/windows/settings-shortcuts-mcp-2026-11-23.md#快捷键立即生效与后台保存)

## 2026-11-26 写回期间保留文件预览

Core 584 项通过。文件卡片两次写回期间，大小和缩略图仍按原采集时间完成保存；真正重新采集同一路径后，过期任务无法写入。Windows x64 应用及桌面用例交叉编译通过。候选 **Pasto-Windows-0.1.0-x64-Setup-file-preview-restore-qa.exe** 为 75,662,769 字节，SHA256 **88692e20ea7e670e80f587cfa82e1f58700b9d026e5d17a60a73b847df5f1b1e**，逐一校验了 538 个安装文件。测试盘 **pasto-file-preview-restore-tests.iso** 为 184,160,256 字节，SHA256 **8febe5d24391e125ef8288ba6e0a4bcc0e09c872f0e1b85c503ee60cc3906217**，18 个文件匹配。PowerShell 语法通过，包含 38 项优先用例和 163 个待采集截图状态。

macOS 当前锁屏，Windows 测试会话仍停在安装许可页。同背景材质、文件卡片实际写回和桌面耗时待验证。本轮对照图使用 macOS 历史桌面截图和 Windows 旧包 WPF 图。[对照图与原图](../reports/windows/rounded-surfaces-2026-11-20.md#面板底色和文件卡片复核)

## 2026-11-26 写回后更新历史顺序

Windows x64 应用和桌面用例交叉编译通过。候选 **Pasto-Windows-0.1.0-x64-Setup-restore-history-qa.exe** 大小 75,649,919 字节，SHA256 **c6f6b37c72e2edefd0c1b9671aec91b95b0348d32933de09bd03afe0b3a49e3c**，538 个安装文件逐项匹配。测试盘 **pasto-restore-history-tests.iso** 大小 184,147,968 字节，SHA256 **d52a8f11cf7437402b19fb56124106397c1f71bf0584bc381d5745974f8ad3f8**，18 个文件哈希一致。PowerShell 语法通过，包含 38 项优先用例和 163 个待采集截图状态。

Core 583 项通过。主机以真实 SQLite 和替代剪贴板通知验证生产入库队列，覆盖暂停编码期间的提交、采集与写回顺序、多选置顶、组内顺序及清空代际。Windows 测试机仍停在安装许可页，新版截图、直接回贴与桌面耗时待测。[对照图、原图及桌面用例](../reports/windows/panel-response-2026-11-26.md#写回后更新历史顺序)

## 2026-11-26 大图写回和剪贴板响应

Windows x64 应用和桌面用例交叉编译通过。候选 **Pasto-Windows-0.1.0-x64-Setup-image-transfer-qa.exe** 大小 75,685,592 字节，SHA256 **985b123a3c031f34972808bceca73caa59769ce88d12a0c8784ab8cec0a56e27**，538 个安装文件逐项与发布目录匹配。测试盘 **pasto-image-transfer-tests.iso** 大小 184,215,552 字节，SHA256 **85d737a8aa3ef69c7f8797bb9633f6c158c2f2bbc744f9aa61024ed5df6b8303**，18 个文件哈希一致。PowerShell 语法检查通过，测试盘包含 38 项优先用例和 161 个待采集截图状态。

主机替代环境验证通过，检查格式、顺序、COM 重试、取消及 Stack 的剪贴板提交。macOS 原生测试确认私有剪贴板写回的 1600 × 1200 PNG 与原图逐字节相同，图片写回后移至历史首位。Windows 测试机仍停在安装许可页。实际 Windows 图像像素、剪贴板响应、界面首帧耗时及候选版截图待验证。[对比图、原图及桌面用例](../reports/windows/panel-response-2026-11-26.md#大图写回和剪贴板响应)

## 2026-11-26 大图采集和历史顺序

Windows x64 应用和桌面用例交叉编译通过。候选 **Pasto-Windows-0.1.0-x64-Setup-image-capture-qa.exe** 大小 75,682,694 字节，SHA256 **d489446b2f6cb5447b8f8be7e83897e96de70f1c44b88e14d25626f4e8fe3e69**，538 个安装文件逐项与发布目录匹配。测试盘 **pasto-image-capture-tests.iso** 大小 184,207,360 字节，SHA256 **6ebece04e4d7df0de59b4f95eb74bc38645afaac9f6a5a149d71736f3da5ca3b**，18 个文件哈希一致，PowerShell 语法检查通过，包含 37 项优先用例和 158 个待采集截图状态。

7 项主机格式检查及 4 项调用顺序检查通过，覆盖格式保留、图片与文件缩略图差异、长度上限、冻结快照和保存顺序。主机测试使用替代图片编码器，实际 Windows PNG 和缩略图像素由桌面用例验证。macOS 已采集同尺寸合成图片和前后文本的原生历史。Windows 测试机仍停在安装许可页，新版图像采集、写回和首帧耗时待实测。[对比图、原图及桌面用例](../reports/windows/panel-response-2026-11-26.md#大图采集和历史顺序)

## 2026-11-26 连续复制与来源图标

Windows x64 应用和桌面用例交叉编译通过。候选 **Pasto-Windows-0.1.0-x64-Setup-capture-source-qa.exe** 大小 75,680,135 字节，SHA256 **d8a2e2aa6a2106e9650cd615d69cc56771e3709cb1bab27c4367caa9204e8a24**，538 个安装文件逐项与发布目录匹配。测试盘 **pasto-capture-source-tests.iso** 大小 184,197,120 字节，SHA256 **1e5a4c4440f8c08164d9d0a79ee11ed4b256d75eabf4e8d9752198c56c240d61**，18 个文件哈希一致，PowerShell 语法检查通过，包含 36 项优先用例和 155 个待采集截图状态。

9 项主机检查覆盖阻塞图标读取时继续保存、记录顺序、来源请求合并、重复图标、取消及退出。完整 Core 回归通过 583 项，含万条历史场景。Windows 测试机停在安装许可页，待采集新版内容首帧、选区和图标补齐截图及耗时。[两端既有实拍、macOS 原生历史与桌面用例](../reports/windows/source-icons-2026-11-19.md#2026-11-26-连续复制与来源图标)

## 2026-11-26 复制浮层与通用设置

Windows x64 应用和桌面用例交叉编译通过。候选 **Pasto-Windows-0.1.0-x64-Setup-copy-feedback-qa.exe** 大小 75,681,013 字节，SHA256 **6f124ab9259ab708b2f476b878ad38832b7d7f4554521e3fc8658ee281cf6cf2**。安装包中的 538 个文件与发布目录逐项匹配。测试盘 **pasto-copy-feedback-tests.iso** 大小 184,193,024 字节，SHA256 **c172594f02cc501d02a78266d5b38a74e9e97e5edff223251cf56608ec2fb7d2**，18 个文件哈希一致，PowerShell 语法检查通过，包含 35 项优先用例和 152 个待采集截图状态。

14 项主机检查覆盖保存分支、普通复制和纯文本路由、显式回贴及新资料库音效默认值，另核对了后台保存与事件顺序。macOS 原生代码采集四个深浅色浮层，测得尺寸为 200 × 200 点，距屏幕底部 140 点。Windows 11 仍在安装许可页，浮层实拍、点击启用、剪贴板格式、音效和首帧耗时待桌面复测。[对比图、原图与桌面用例](../reports/windows/settings-shortcuts-mcp-2026-11-23.md#2026-11-26-复制浮层与通用设置)

## 2026-11-26 卡片右键菜单条目与分组

Windows x64 应用和桌面用例交叉编译通过。候选 **Pasto-Windows-0.1.0-x64-Setup-card-menu-parity-qa.exe** 大小 75,698,434 字节，SHA256 **c0545049164ef5f47058d91f181fbb429b47513887bb6b3b385096a87b0d9f11**，安装包中 538 个文件与发布目录逐一匹配。测试盘 **pasto-card-menu-parity-tests.iso** 大小 184,199,168 字节，SHA256 **c5143e27eb0912dbddcac0ad6065c10d67c7f31919b6a4f4a63409c190945773**，18 个文件的哈希一致。PowerShell 语法检查通过，测试盘包含 34 项优先用例和 148 个待采集截图状态。

五项专项 Core 检查通过，覆盖整组选区归类、失效卡片触发事务回滚、批量取消固定、读取所有文件路径及 Ctrl+O 首文件行为。完整 Core 回归重试后通过 579 项，包含万条历史场景。macOS 原生菜单的三种条目顺序和窗口尺寸已记录，系统未返回浮窗截图。Windows 11 测试机停在安装许可页，新菜单截图、首帧和桌面动作待实测。[对比图、原生菜单记录及桌面用例](../reports/windows/panel-interaction-retest-2026-11-26.md#本轮条目与分组对齐)

## 2026-11-26 主面板高度与归位动画

Windows x64 应用和桌面用例交叉编译通过。候选 **Pasto-Windows-0.1.0-x64-Setup-panel-resize-qa.exe** 大小 75,688,114 字节，SHA256 **d762560499f8cbbf407e12796afdce3376c3869567e6c004ad900c49aa945541**。解包后的 538 个文件与发布目录逐项一致。测试盘 **pasto-panel-resize-tests.iso** 大小 184,176,640 字节，SHA256 **2cae6c09127f823c403ac0fac9f686048ddc9f0d44441788b86a63b3c13a91fa**，18 个文件的哈希与测试目录一致，PowerShell 语法检查通过。测试盘包含 33 项优先用例和 143 个待采集截图状态。

主机通过 8 项回弹计算、9 项 AppKit 建议时长对照和 5 项保存检查，另核对渲染订阅清理及收起顺序。Windows 测试机仍停在安装许可页。候选的上下限拖动回弹、双击首帧、选区和焦点须用桌面操作验证。[对比图与桌面用例](../reports/windows/panel-interaction-retest-2026-11-26.md#主面板高度与归位动画)

## 2026-11-26 暂停与恢复采集浮层

Windows x64 应用和桌面用例交叉编译通过。候选 **Pasto-Windows-0.1.0-x64-Setup-capture-pause-feedback-qa.exe** 大小 75,666,343 字节，SHA256 **6a3660f2209990dddcd4d17094d7b08c04eebb36397816b4b6a0f7409324232d**。解包后的 538 个文件与发布目录逐项一致。测试盘 **pasto-capture-pause-feedback-tests.iso** 大小 184,145,920 字节，SHA256 **84ff4fe8253e4587bea2d49a0dbb90a3be92165525a6eb36594d7848038ebca8**，解包和 PowerShell 语法检查通过，包含 32 项优先用例和 137 个待采集截图状态。

生产逻辑通过 10 项主机检查，覆盖阻塞后台保存时仍应用暂停和继续、持久化顺序、失败后保留会话状态及下一次写入恢复。macOS 在隔离进程渲染深浅色浮层，确认 200 点窗口、140 点底部偏移和前台应用保持。Windows 安装许可页画面未变，候选的浮层截图、采集行为与首帧耗时待桌面复测。[对比图与桌面用例](../reports/windows/panel-interaction-retest-2026-11-26.md#暂停与恢复采集浮层)

## 2026-11-26 忽略应用与采集时机

Windows x64 应用和桌面用例交叉编译通过。候选 **Pasto-Windows-0.1.0-x64-Setup-settings-exclusion-save-qa.exe** 大小 75,656,875 字节，SHA256 **247acc141d44b1dae3d780fb2cf5a1b7e3811548e60df7a7537225813a163938**。解包后的 538 个文件与发布目录逐项一致。测试盘 **pasto-settings-exclusion-save-tests.iso** 大小 184,131,584 字节，SHA256 **b13cff561ba2f0be157721a0965e249d5ab62d60fbd584f5e0e593f05f930acb**，解包和 PowerShell 语法检查通过，含 32 项优先用例和 135 个待采集截图状态。

主机通过 9 项生产逻辑检查和 2 项调用顺序检查。Windows 用例准备验证占用设置文件时的名单增删与实际采集，再解除占用核对保存。测试机仍停在安装许可页，名单截图、采集结果和首帧耗时待实测。[对比图、原图及桌面用例](../reports/windows/settings-shortcuts-mcp-2026-11-23.md#2026-11-26-忽略应用与采集时机)

## 2026-11-26 隐私开关与采集时机

Windows x64 应用和桌面用例交叉编译通过。候选 **Pasto-Windows-0.1.0-x64-Setup-settings-privacy-save-qa.exe** 大小 75,644,151 字节，SHA256 **7b225a39b4937f7ad019cc91f568356d925f179fa87a57c01db728f477600d2b**，538 个安装文件与构建输出逐项一致。测试盘 **pasto-settings-privacy-save-tests.iso** 大小 184,111,104 字节，SHA256 **28580b70f68732ae8c86259ea87a7c94ae3007556a44e005e19b9f41283b73a1**，解包及 PowerShell 语法检查通过，含 31 项优先用例和 130 个待采集截图状态。

主机用生产分支判断验证十种设置改变，并确认采集规则的会话更新先于后台保存调用。Windows 桌面用例占用设置文件，验证可见开关状态、带瞬时标记的实际采集及解除占用后的写入。测试机仍停在安装许可页，同状态 WPF 截图和首帧耗时待实测。[对比图、原图及桌面用例](../reports/windows/settings-shortcuts-mcp-2026-11-23.md#2026-11-26-隐私开关与采集时机)

## 2026-11-26 MCP 配置弹层

Windows x64 应用及桌面用例交叉编译通过。候选 **Pasto-Windows-0.1.0-x64-Setup-settings-mcp-qa.exe** 大小 75,668,434 字节，SHA256 **0db3cd90243175e371382a840c1a6c2f9103aa239201b29d911a3d030f6a0a15**，538 个安装文件与构建输出逐项一致。测试盘 **pasto-settings-mcp-tests.iso** 大小 184,129,536 字节，SHA256 **8ee15d62ca280db69d1dcf50a6d0ce49d6ea55d3128feb07d925e894bc7fbe85**，解包及 PowerShell 语法检查通过，含 30 项优先用例和 127 个待采集截图状态。

使用 macOS 生产 SwiftUI 表单的布局在隔离 AppKit 窗口采集浅色和深色原图，大小均为 420 × 342 点。对照图保留 11 月 23 日 Windows 旧包的实际画面。当前 Windows 11 测试机仍停在安装许可页，候选的页面和弹层截图、实际复制、焦点及打开和换色首帧耗时待实测。[对照图、原图和桌面用例](../reports/windows/settings-shortcuts-mcp-2026-11-23.md#2026-11-26-mcp-配置弹层)

## 2026-11-26 Stack 松手与位置保存

Windows x64 应用及桌面用例交叉编译通过。候选 **Pasto-Windows-0.1.0-x64-Setup-stack-async-placement-qa.exe** 大小 75,660,148 字节，SHA256 **dde3cd751bd7de5ec8e2248a9409389880b060b4eaa60e8c9a96dcfb5877bdea**，538 个安装文件与构建输出逐项一致。测试盘 **pasto-stack-async-placement-tests.iso** 大小 184,115,200 字节，SHA256 **f4cefb5decdfb720015887f47e2c1017b0dfa0017bcafd6509d2841a24847e6d**，解包及 PowerShell 语法检查通过，含 29 项优先用例和 121 个待采集截图状态。

主机运行生产位置更新及保存逻辑的五项检查通过，覆盖后台受阻时立即获得新位置、空队列恢复顶边、再次拖动、失败后提交最新位置及跟踪最后一次保存。macOS 参考使用 AppKit 实测首开位置、移动后的恢复及第二次移动的持久化坐标，图中按该坐标摆放原生面板截图。Windows 测试机仍停在安装许可页，对应 WPF 实拍、锁文件时的重开位置、实际保存和耗时待验收。[对照图、原图与桌面用例](../reports/windows/panel-interaction-retest-2026-11-26.md#stack-松手与位置保存)

## 2026-11-26 Stack 反转与顺序保存

Windows x64 应用和桌面用例交叉编译通过。候选 **Pasto-Windows-0.1.0-x64-Setup-stack-async-reverse-qa.exe** 大小 75,675,901 字节，SHA256 **e5652462c4c74d43494c0c9a885c5e32f97c40c50f148f0cb63f37b4d49be189**，538 个安装文件与构建输出逐项一致。测试盘 **pasto-stack-async-reverse-tests.iso** 大小 184,129,536 字节，SHA256 **5e277f28424bed30e8343e0be9968a0a7d096ab98de9721a80dea5de6fcaf7f0**，解包及 PowerShell 语法检查通过，含 29 项优先用例和 120 个待采集截图状态。

主机执行生产保存队列逻辑的五项检查通过，覆盖后台写入阻塞时提交返回、快照顺序、与同步设置保存共用提交顺序、前项失败后继续保存及跟踪最后一次提交。macOS 原生视图已采集反转和恢复前后的状态。Windows 11 测试机仍停在安装许可页，文件被占用时的 WPF 画面、点击到可见变化的耗时及解除占用后的实际保存待测。[对照图、原图与桌面用例](../reports/windows/panel-interaction-retest-2026-11-26.md#stack-反转与顺序保存)

## 2026-11-26 Stack 改序与滚动位置

Windows x64 应用及桌面用例交叉编译通过。候选 **Pasto-Windows-0.1.0-x64-Setup-stack-viewport-qa.exe** 大小 75,649,229 字节，SHA256 **12d5a3f6765eb5c04ea8fb3fa2bad60e3f8d243cb9ee7bf781f115ec6695633b**，538 个安装文件与构建输出逐项一致。测试盘 **pasto-stack-viewport-tests.iso** 大小 184,096,768 字节，SHA256 **62a38235149c7df257282292c4ca16587c4208700b39e531ab3eaf92cd8a3f42**，解包及 PowerShell 语法检查通过，含 28 项优先用例和 117 个待采集截图状态。

macOS 原生视图在反转和移除可见行后均保持 324 点，反转状态追加后定位到 890 点，恢复正序后插入定位到 0 点。主机以模拟滚动视口执行生产反转逻辑，通过四项检查，覆盖中段、待提交的小数偏移、顶部及视口未加载。Windows 测试机仍停在安装许可页，实际 WPF 滚动位置、焦点、状态截图及首帧耗时待采集。[对照图、原图和桌面用例](../reports/windows/panel-interaction-retest-2026-11-26.md#stack-改序与滚动位置)

## 2026-11-26 Stack 队首留白

Windows x64 应用及桌面用例交叉编译通过。候选 **Pasto-Windows-0.1.0-x64-Setup-stack-insets-qa.exe** 大小 75,654,599 字节，SHA256 **78fd6d920effd4f98105154b94c881631d61b3394d938e88c6315d5fe39be1c3**，538 个安装文件与构建输出逐项一致。测试盘 **pasto-stack-insets-tests.iso** 大小 184,092,672 字节，SHA256 **bed3d24f7488abd0c668cf0ea38fc1d622ed5c79d088052ef1df380847d507c6**，解包及 PowerShell 语法检查通过，含 27 项优先用例和 112 个待采集截图状态。

macOS AppKit 实测首行前 10 点、行高 44 点、末行后 0 点，30 行的滚动范围为 890 点。主机队首状态逻辑七项检查通过。Windows 11 测试机仍停在系统安装许可页，候选桌面测试尚需核对运行时的实际滚动范围、位置变化后的首行留白及对应截图。[对比图、原图与桌面用例](../reports/windows/panel-interaction-retest-2026-11-26.md#stack-队首留白)

## 2026-11-26 Stack 长队列滚动

Windows x64 应用及桌面用例交叉编译通过。候选 **Pasto-Windows-0.1.0-x64-Setup-stack-scroll-qa.exe** 大小 75,652,455 字节，SHA256 **8218c20d0b5545199092e2efa658ff46244e10464432dffb9905af84f3e22eba**，538 个安装文件与构建输出逐项一致。测试盘 **pasto-stack-scroll-tests.iso** 大小 184,090,624 字节，SHA256 **b1c382a262f7e1ef38ac3ff874ffb3befd30734acab5d61dbdfae374cdd66f8e**，解包与 PowerShell 语法检查通过，含 27 项优先用例和 112 个待采集截图状态。

桌面用例核对从细小滚轮位移到新视口位置的检测时间，随后在队列底部发出 Ctrl+V，查看原编辑器和新队首。Windows 11 测试机仍停在系统安装许可页，候选版实际滚动、滚动条拖动、回贴及对应实拍待验收。[对照图、原图与桌面用例](../reports/windows/panel-interaction-retest-2026-11-26.md#stack-长队列滚动)

## 2026-11-26 Stack 自动收录文件

Windows x64 应用与桌面用例交叉编译通过。候选 **Pasto-Windows-0.1.0-x64-Setup-stack-file-rows-qa.exe** 大小 75,668,306 字节，SHA256 **e0e0dd0eb0ac9d52ca937449b9f3a0891ad1206496991521519e4b59cef530cb**。安装包内 538 个文件与构建输出逐项一致。测试盘 **pasto-stack-file-rows-tests.iso** 大小 184,096,768 字节，SHA256 **b199260304ba632f6efdc1756aa640b189025a3596220d3c8dd34e2ab118715b**，通过解包及 PowerShell 语法检查，含 26 项优先用例和 107 个待采集截图状态。

Core 回归通过 577 项。macOS ARM64 主机交替执行打开和关闭 Stack 两种保存路径，预热后各 60 次虚构文本采集。读取卡片摘要的路径 P95 为 4.37 毫秒，跳过摘要时为 4.30 毫秒。这个采样只覆盖保存与摘要读取。原生 macOS 文件队列已采集三个状态，主机也确认重命名保留行身份并只对变动的值发出更新。Windows 11 会话仍在安装许可页，实际标签更新耗时和同状态截图待采集。[对比图、原图与桌面用例](../reports/windows/panel-interaction-retest-2026-11-26.md#stack-自动收录文件)

## 2026-11-26 Stack 保留已选粘贴行

Windows x64 应用及桌面用例交叉编译通过。候选 **Pasto-Windows-0.1.0-x64-Setup-stack-reservation-qa.exe** 大小 75,655,501 字节，SHA256 **4a9c06f96acac5150de8dc26ed5fefbd8182b75eea1e2fb30b194a1dd540e914**，538 个安装文件与构建输出的 SHA256 逐项一致。测试盘 **pasto-stack-reservation-tests.iso** 大小 184,078,336 字节，SHA256 **aa7174346f1c0cb85d99c67d663e5d0dc72ab1dcee604428253f5ca395f97e71**，通过解包和 PowerShell 语法检查，含二十五项优先用例和 104 个待采集截图状态。

主机直接运行候选的粘贴队列源文件，七项检查通过，覆盖重复行、移除、反转、新复制和释放已占用的行。macOS 原生视图与隔离剪贴板核对了两次插入及保留的最旧一行。Windows 11 测试机仍停在系统安装许可页，候选版安装、同状态截图及从释放剪贴板到输入框更新的耗时待测。[对比图、原图与用例](../reports/windows/panel-interaction-retest-2026-11-26.md#stack-反转时保留已选粘贴行)

## 2026-11-26 Stack 切换窗口

Windows x64 应用和桌面用例交叉编译通过。候选 **Pasto-Windows-0.1.0-x64-Setup-stack-focus-qa.exe** 大小 75,690,676 字节，SHA256 **cab8db1d4b7029c496469cb50a61eaeb268e0e8fd73522ccc5e26fff984ef4fa**，538 个安装文件解包逐项一致。测试盘 **pasto-stack-focus-tests.iso** 大小 184,109,056 字节，SHA256 **0800c3438b7953e7d7710ccad883d71883afddcb3263868891eb25ebb6542bfb**，通过解包与 PowerShell 语法检查，含二十四项优先用例及 101 个待采集截图状态。

macOS 双输入框参考验证了仅切换目标时输入和队列保持，并验证新粘贴只写入 B。主机直接运行候选 Windows 时间判断和队列源文件，通过七项检查，覆盖切回、较早事件、计时回绕及新目标。Windows 测试机仍停在系统安装许可页，两个独立窗口之间的实际焦点事件、原剪贴板保留和新目标的按键至文字耗时待测。[对比图、原图与用例](../reports/windows/panel-interaction-retest-2026-11-26.md#stack-切换窗口)

## 2026-11-26 Stack 连续粘贴

Windows x64 应用和桌面用例交叉编译通过。候选 **Pasto-Windows-0.1.0-x64-Setup-stack-burst-qa.exe** 大小 75,663,698 字节，SHA256 **4762e561687e55ee8d7cc579be22d6686bc1a28976d0626df95f4c6813ce7b5e**，538 个安装文件解包逐项一致。测试盘 **pasto-stack-burst-tests.iso** 大小 184,076,288 字节，SHA256 **5fa1acd65cced6c8c0c644869824ca5cda3916cc36a89fd3d5ca69ce2c9170e6**，通过解包与 PowerShell 语法检查，含二十三项优先用例及 98 个待采集截图状态。

macOS 隔离 AppKit 窗口验证了从原生队列按顺序消费，命名剪贴板提供内容，两次插入均在原文本框的连续光标位置。主机直接运行候选 Windows 队列源码，验证五项独立检查。Windows 测试机仍停在系统安装许可页，跨进程 OLE 数据读取、真实快速粘贴与两阶段耗时待实测。[对比图、原图与用例](../reports/windows/panel-interaction-retest-2026-11-26.md#stack-连续粘贴)

## 2026-11-26 Stack 拖动与位置恢复

Windows x64 应用与桌面用例交叉编译通过。候选 **Pasto-Windows-0.1.0-x64-Setup-stack-placement-qa.exe** 大小 75,644,222 字节，SHA256 **22e4809ec7b28d5396c9e3ff47e3887294288042429b1d04cf66cae7964aefc2**，538 个安装文件解包逐项一致。测试盘 **pasto-stack-placement-tests.iso** 大小 184,051,712 字节，SHA256 **ee2b4547c93cb84475ac3a98e7f16b5870e7f392a716183af31bdb7a02844314**，通过解包与 PowerShell 语法检查，含二十二项优先用例及 95 个待采集截图状态。

macOS 隔离 AppKit 窗口验证背景和表格正文可移动的配置、帧位置保存与重开。首次右、上各相距 20 点，样例移动后右距 180 点、上距 120 点，重开空队列保持同一左上角。主机直接运行 Windows 位置计算和设置源文件，通过八项检查，覆盖 100%、125%、150% 缩放、负坐标、工作区缩小、旧设置及位置往返。Windows 测试机仍停在系统安装许可页，桌面拖动、跨显示器、真实焦点和首帧耗时待实测。[对比图与原图](../reports/windows/panel-interaction-retest-2026-11-26.md#stack-拖动与位置恢复)

## 2026-11-26 Stack 重复入栈与外观

Windows x64 应用及桌面用例交叉编译通过。候选 **Pasto-Windows-0.1.0-x64-Setup-stack-occurrences-qa.exe** 大小 75,644,722 字节，SHA256 **5c4f5a3b2168d9c064fccfced48f1fe7f9f908764d8e712a8ce7cedd56d57b42**，538 个安装文件解包逐项一致。测试盘 **pasto-stack-occurrences-tests.iso** 大小 184,045,568 字节，SHA256 **c712f0487afa065bab48b6cc13dc3c62032c2ac44f138046413ab235e744f417**，通过解包和 PowerShell 语法校验，含二十一项优先用例与 92 个待采集截图状态。

macOS 离屏原生浮层验证了重复记录位置、移除指定行、反转后追加和前台焦点保留。窗口主体为 264 点宽，三行高 164 点。Windows 桌面用例对重复行和换色测量首帧，检查右键操作中的独立行及前台编辑框。候选复用此前的 Core、MCP 和 OCR 组件。Windows 测试机仍停在系统安装许可页，当前候选的实拍和首帧耗时待采集。[对照和原图](../reports/windows/panel-interaction-retest-2026-11-26.md#stack-重复入栈与外观)

## 2026-11-26 主面板更多操作

Windows x64 应用和桌面用例交叉编译通过。候选 **Pasto-Windows-0.1.0-x64-Setup-more-menu-qa.exe** 大小 75,636,176 字节，SHA256 **7c07a6b6e24c8a8e6d000bc69613294d5f2ee302ab20890038b6acf79272c5e0**，538 个安装文件解包逐项一致。测试盘 **pasto-more-menu-tests.iso** 大小 184,029,184 字节，SHA256 **ca88c02f35fafcfc69fb50f10292d1fca3d4b5b3548051394db6d86c78fb732d**，通过解包和 PowerShell 语法校验，含二十项优先用例与 87 个待采集截图状态。

原生菜单实拍用于对照锚点、菜单尺寸及分隔。macOS 主机直接执行 Windows 设置源文件的 13 项读写检查，覆盖旧设置、持续暂停、五档截止时间、到期恢复和主动继续。200 次原子保存的 P50 为 3.868 毫秒，P95 为 4.361 毫秒。候选沿用此前验证通过的 Core、MCP 和 OCR 组件。Windows 测试机仍停在系统安装许可页，候选菜单、关于窗口、暂停和继续的桌面截图及首帧耗时待实测。[对比图、原图与用例](../reports/windows/panel-interaction-retest-2026-11-26.md#主面板更多操作)

## 2026-11-26 剪贴板标签右键菜单

Windows x64 应用与桌面用例交叉编译通过。候选 **Pasto-Windows-0.1.0-x64-Setup-history-tab-menu-qa.exe** 大小 75,648,086 字节，SHA256 **80dbd4797c43403372299ffb5273b8b690e1a2c7aa101346e0bcc8276803cafc**，538 个安装文件解包逐项一致。测试盘 **pasto-history-tab-menu-tests.iso** 大小 184,029,184 字节，SHA256 **23304f5f61ab57f84386c194be379f5bfc45cac72d8083655d04a50464498b5a**，通过解包比对和 PowerShell 语法检查，包含十九项优先用例及 82 个待采集截图状态。

macOS 离屏原生验证了菜单随历史状态变化、重命名全选、Esc 取消、Enter 保存、卡片与选区保留。主机通过 574 项 Core 检查及 MCP stdio 烟测。在含 10,000 条合成记录的测试库各取 500 次热样本。检查空历史 P95 为 0.896 毫秒，检查到一条历史 P95 为 0.380 毫秒，保存标题 P95 为 8.304 毫秒。Windows 测试机仍停在安装许可页，候选的同状态桌面截图和菜单首帧耗时待实测。[对比图与原图](../reports/windows/panel-interaction-retest-2026-11-26.md#剪贴板标签右键菜单)

## 2026-11-26 设置中的删除历史

Windows x64 应用与桌面用例交叉编译通过。候选 **Pasto-Windows-0.1.0-x64-Setup-history-clear-settings-qa.exe** 大小 75,629,680 字节，SHA256 **f116d0a3be6a58bad1a351b05fe9839110df496d44bfe6b2b49e6885a21bef31**，538 个安装文件解包逐项一致。测试盘 **pasto-history-clear-settings-tests.iso** 大小 183,998,464 字节，SHA256 **e2e26ff041514e12f2065b7945eb25d78b00d78ce3caf599fb3b7ffc3e270f21**，通过解包比对和 PowerShell 语法校验，含十八项优先用例及 73 张待采集状态图。

macOS 原生表单验证了取消响应，测得内容 260 × 139 点，取消与删除按钮均为 110 × 28 点。macOS Arm64 主机通过 572 项 Core 检查及 MCP stdio 烟测。每轮使用 1,000 条历史和 4,000 个内容文件，丢弃首次预热后各测六次。计时到数据库接口返回，旧同步清理上中位样本为 239.378 毫秒，新事务加后台队列为 10.383 毫秒。Windows 测试机仍停在安装许可页，同状态桌面截图和确认至首帧待实测。[原生表单、旧版截图及 Windows 桌面用例](../reports/windows/panel-interaction-retest-2026-11-26.md#设置中的删除历史)

## 2026-11-26 保留历史滑条

Windows x64 应用和桌面用例交叉编译通过。候选 **Pasto-Windows-0.1.0-x64-Setup-settings-retention-qa.exe** 大小 75,677,200 字节，SHA256 **425be149c898cf202d97c744af195ceab8a3a788410c227c53ef39d926cc4e2b**，538 个文件解包逐项一致。测试盘 **pasto-settings-retention-tests.iso** 大小 184,037,376 字节，SHA256 **506d709f8f2ff0c3fd1d47debc53d7aa4938e0b1e5c42f9a424d16afb9b95044**，通过解包比对和 PowerShell 语法校验，含十七项优先用例和 68 张待采集状态图。

主机通过 1,630 项检查，包括 1,601 个位置与 macOS 原生映射比较、22 个期限往返以及七项持久化与兼容检查。macOS 原生控件采集一周、14 天、60 天和 1 天，外观以设置页实拍为参照。macOS 主机上 100 次设置文件写入 P50 为 2.235 毫秒，P95 为 4.044 毫秒。Core 和 MCP 组件沿用上轮产物。Windows 测试机仍停在安装许可页，拖动、键盘、深色截图及界面耗时待实测。[原图、对照和 Windows 用例](../reports/windows/panel-interaction-retest-2026-11-26.md#保留历史滑条)

## 2026-11-26 历史自动清理

Windows x64 应用及桌面用例已交叉编译。候选 **Pasto-Windows-0.1.0-x64-Setup-automatic-retention-qa.exe** 大小 75,680,359 字节，SHA256 **376140ecf031dd6a06aead6a2204c90ace911804012bc24de9281cebd04504f4**，538 个安装文件解包逐项一致。测试盘 **pasto-automatic-retention-tests.iso** 大小 184,037,376 字节，SHA256 **4e733cae20fae1c4829b5d534d5bde68161bf5526f5ffc0f4be857bf835182e3**，通过解包比对和 PowerShell 语法校验，含十六项优先用例和 62 张待采集状态图。

macOS Arm64 主机通过 567 项 Core 检查和 MCP stdio 烟测。在一万条历史记录上交替采样各 100 次，带 1 天期限且无过期项的普通复制 P50 为 0.162 毫秒、P95 为 1.130 毫秒。复制并清理一条过期未分组卡片的 P50 为 0.304 毫秒、P95 为 2.038 毫秒。Windows 测试机仍停在系统安装许可页，首次唤起、系统剪贴板输入至首帧与桌面截图待测。[历史对照图和原图](../reports/windows/panel-interaction-retest-2026-11-26.md#历史自动清理)

## 2026-11-26 拖回剪贴板时的过期清理

Windows x64 应用及桌面用例交叉编译通过。候选 **Pasto-Windows-0.1.0-x64-Setup-history-drop-retention-qa.exe** 大小 75,641,101 字节，SHA256 **fa5951dab59875c31a2fafae9866a782ab6621d2e8a9c569603a9d712b2f7c80**。538 个文件解包逐项一致。测试盘 **pasto-history-drop-retention-tests.iso** 大小 183,992,320 字节，SHA256 **dcc458ec1887d170348168bfa6e5210d70e1a7e93c7e16acb6b638d37721ea97**，通过解包比对和 PowerShell 语法校验，含十五项优先用例和 59 张待采集状态图。

macOS 原生截图记录启用 1 天保留期限时拖回前后。macOS Arm64 主机通过 564 项 Core 检查和 MCP stdio 烟测。在一万条历史记录中各采样 100 次，置顶并清理一条过期未分组记录的事务 P50 为 0.385 毫秒、P95 为 1.522 毫秒。无限期保留的置顶事务 P95 为 0.704 毫秒。Windows 测试机仍在系统安装许可页，桌面截图及松手至屏幕首帧耗时待测。[对照图、原图及桌面用例](../reports/windows/panel-interaction-retest-2026-11-26.md#拖回剪贴板时的过期清理)

## 2026-11-26 卡片拖回剪贴板

Windows x64 应用及桌面用例交叉编译通过。候选 **Pasto-Windows-0.1.0-x64-Setup-history-drop-qa.exe** 大小 75,645,248 字节，SHA256 **7df5da9ad325e1905dd473ddc6c4c600293545129a0fbe5b220aae0fcfd16859**。538 个安装文件解包逐项一致。测试盘 **pasto-history-drop-tests.iso** 大小 183,990,272 字节，SHA256 **56ed7231296c01e16b857a749307f076051084818c2f4ac87908be4ba060d363**，通过解包比对和 PowerShell 语法校验，含十四项优先用例和 57 张待采集状态图。

macOS Arm64 主机通过 559 项 Core 检查和 MCP stdio 烟测。对一万条记录的分组交替采样各 100 次，置顶两张卡片后再读取 60 张摘要的 P50 为 8.035 毫秒、P95 为 13.743 毫秒。直接使用事务返回时间的 P50 为 0.276 毫秒、P95 为 0.934 毫秒。Windows 11 测试机仍停在安装许可页，拖放高亮、滚动恢复及鼠标松开到首帧待实测。[操作对照与原图](../reports/windows/panel-interaction-retest-2026-11-26.md#卡片拖回剪贴板)

## 2026-11-26 拖入分组后的原地更新

Windows x64 应用和桌面用例已交叉编译。候选 **Pasto-Windows-0.1.0-x64-Setup-group-drop-refresh-qa.exe** 大小 75,639,414 字节，SHA256 **ea4e4065b783fc0bab683279ef4322c26858d584347ed0804ca96339e6363227**。538 个文件解包逐项一致。测试盘 **pasto-group-drop-refresh-tests.iso** 大小 183,977,984 字节，SHA256 **8ab01bbe2ea5aa70c40e1c929120c4689e2ef5926b1b7a46e1b6d8371fab7935**，通过解包比对和 PowerShell 语法校验，含十三项优先用例和 53 张待采集状态图。

macOS 原生截图核对同一独立预览归类前后的色点、窗口与正文。macOS Arm64 主机通过 552 项 Core 检查和 MCP stdio 烟测。在一万条历史记录上归类两张卡片，交替计时各 100 次。同一事务后重读 60 张摘要的 P50 为 0.343 毫秒、P95 为 1.352 毫秒，直接使用事务返回结果的 P50 为 0.096 毫秒、P95 为 0.535 毫秒。Windows 11 虚拟机仍停在安装许可页，桌面截图和鼠标松开到首帧待测。[截图和桌面用例](../reports/windows/panel-interaction-retest-2026-11-26.md#拖入分组后的原地更新)

## 2026-11-26 卡片拖入分组

Windows x64 应用及桌面用例已交叉编译。候选 **Pasto-Windows-0.1.0-x64-Setup-group-drop-order-qa.exe** 大小 75,657,670 字节，SHA256 **ee04ce42b95e548c0f821a564dbe0a4905415e381725061a61eccd83ede9ff82**，538 个文件解包逐项一致。测试盘 **pasto-group-drop-order-tests.iso** 大小 183,994,368 字节，SHA256 **7cbe8a4b225533b70047b8de951fab80c662f1ce019f59d56be238fa7d2cd1cc**，通过解包比对及 PowerShell 语法校验，含十三项优先用例和 51 张待采集状态图。

macOS 原生落点前后截图验证了拖入两张较旧卡片后的组内顺序。macOS Arm64 主机通过 552 项 Core 检查及 MCP stdio 烟测。向一万条旧记录的分组移入两张卡片，100 次计时样本的数据库事务 P50 为 0.143 毫秒，P95 为 0.334 毫秒。同组重复拖入的事务 P95 为 0.195 毫秒。Windows 虚拟机仍停在安装许可页，待采集目标高亮及前后状态，并测量鼠标松开到首帧。[原图、对照与桌面用例](../reports/windows/panel-interaction-retest-2026-11-26.md#卡片拖入分组)

## 2026-11-26 快捷键标点显示

Windows x64 应用和桌面用例交叉编译通过。候选 **Pasto-Windows-0.1.0-x64-Setup-shortcut-punctuation-qa.exe** 大小 75,647,160 字节，SHA256 **c2dafb20f7e8ed988049403a6c4fe192be5abd376f22ff9ef154d2d15c5d8d8e**。538 个安装文件解包逐项一致。Core 和 MCP 沿用上一候选。测试盘 **pasto-shortcut-punctuation-tests.iso** 大小 183,977,984 字节，SHA256 **d37f561d136a35e7cd27c6121e1869a25f38629f9a4d71e99471ec640481b8dc**，通过解包比对和 PowerShell 语法校验，含十二项用例和 48 张待采集的状态图。

macOS 原生设置图采集 Control 加分号、减号。模拟 Win32 接口的 14 项测试通过，覆盖两种布局的同一键位、死键和数字键名。Windows 11 虚拟机仍在安装许可页，Windows 版录入、实际切换布局、操作耗时和新版截图待采集。[原图和键名对照](../reports/windows/panel-interaction-retest-2026-11-26.md#快捷键标点显示)

## 2026-11-26 快捷键录入框布局

Windows x64 应用和桌面用例交叉编译通过。候选 **Pasto-Windows-0.1.0-x64-Setup-shortcut-layout-qa.exe** 大小 75,653,521 字节，SHA256 **57c38e9af3c04f1921987012078b64cf70563551a133dc38c6d41f63eadb75ee**，538 个安装文件解包逐项一致。Core 和 MCP 与上一候选逐字节一致。测试盘 **pasto-shortcut-layout-tests.iso** 大小 183,980,032 字节，SHA256 **a02653498b57d8f0e516e3a65d454f42c331a92763ac56d42679ae1e3eba7cfb**，通过解包比对和 PowerShell 语法校验，含十一项用例和 46 张待采集的状态图。

原生 macOS 图已采集三修饰键加 F10。Windows 检查了四行共享宽度、完整键名和九项模拟注册及标签测试。新版实际文本与清除按钮的位置、深色窄窗口和同状态桌面截图仍待采集，Windows 虚拟机停在系统安装许可页。[长组合对照和桌面用例](../reports/windows/panel-interaction-retest-2026-11-26.md#快捷键录入框布局)

## 2026-11-26 全局快捷键生效状态

Windows x64 应用及桌面用例交叉编译通过。候选 **Pasto-Windows-0.1.0-x64-Setup-shortcut-availability-qa.exe** 大小 75,643,781 字节，SHA256 **84a5eaa0da7dbd321f719f7688522c0f223d78f73a31a8325f0bc19e364c70cb**，538 个安装文件解包逐项一致。Core 与 MCP 和上一候选逐字节一致。测试盘 **pasto-shortcut-availability-tests.iso** 大小 183,963,648 字节，SHA256 **0ad0b0ef64830506a33d93d4183913f1a71d14996a6c53778c60ac638e256de9**，通过解包比对和 PowerShell 语法校验，含十项用例和 43 张待采集的状态图。

本机编译实际 `Shortcuts.cs` 并模拟 Win32 注册结果，通过八项检查，覆盖旧占用与新修改独立、拒绝新占用、保存失败回滚、释放重试和实际分派逻辑。macOS 原生图采集 Stack 使用 F9 的设置页面。Windows 11 虚拟机仍在系统安装许可页，Windows 系统注册、真实键盘输入及新版设置四态截图待验证。[快捷键对照及桌面用例](../reports/windows/panel-interaction-retest-2026-11-26.md#全局快捷键生效状态)

## 2026-11-26 预览内换组

Windows x64 应用、MCP 和桌面用例交叉编译通过。候选 **Pasto-Windows-0.1.0-x64-Setup-preview-membership-qa.exe** 大小 75,638,938 字节，SHA256 **a6264e99264d2f510e14d59298901571a4103fd913a1624f729faa56d39e54a0**，538 个安装文件解包逐项一致。测试盘 **pasto-preview-membership-tests.iso** 大小 183,951,360 字节，SHA256 **a54564249096060c84973c3af354fd1975b18bccba0b4622b51bb29f80b253eb**，通过解包比对和 PowerShell 语法校验，含九项独立用例和 39 张待采集的状态图。

macOS Arm64 主机通过 547 项 Core 检查及 MCP stdio 烟测，覆盖同事务返回归属、取消固定保留历史以及仅分组记录删除。macOS 原生附着预览完成四个归属状态取证，正文控件和卡片标识一致。本机仓库换组的 P50 为 0.386 毫秒，P95 为 5.042 毫秒。Windows 11 虚拟机仍在系统安装许可页，桌面截图与交互耗时待测。[四个预览状态及仓库基准](../reports/windows/panel-interaction-retest-2026-11-26.md#预览内换组)

## 2026-11-26 分组原地改色

Windows x64 应用、MCP 和桌面用例交叉编译通过。候选 **Pasto-Windows-0.1.0-x64-Setup-group-recolor-qa.exe** 大小 75,621,060 字节，SHA256 **0fce93ad737198764a1240b0dd12f2d8990d0e84e5ab1cb6ece3ff5354b53bf5**，538 个安装文件解包逐项一致。测试盘 **pasto-group-recolor-tests.iso** 大小 183,926,784 字节，SHA256 **c8ffb65c8199ec222043684666139ea7d9db32e59e65c7160b084efe1926ef68**，通过解包比对和 PowerShell 语法校验，含八项用例和 35 张待采集的状态图。

macOS Arm64 本机通过 545 项 Core 检查及 MCP stdio 烟测。含一万张卡片的分组中，Windows 数据层 P95 从改色后读取首批 60 张的 12.395 毫秒降至仅写颜色的 4.398 毫秒。macOS AppKit 已采集原生分组改色前后和同一附着预览。Windows 虚拟机仍在系统安装许可页，同状态桌面图和交互耗时待实测。[改色对照和基准](../reports/windows/panel-interaction-retest-2026-11-26.md#分组原地改色)

## 2026-11-26 分组深浅色板

Windows x64 应用和桌面用例交叉编译通过。候选 **Pasto-Windows-0.1.0-x64-Setup-group-palette-qa.exe** 大小 75,660,205 字节，SHA256 **a543472ce6ba97e5009c358117cd8bb8a1e1d66b078ec0eca55d751a462d793f**，逐项比对 538 个安装文件。Core 和 MCP 与上一候选逐字节一致。测试盘 **pasto-group-palette-tests.iso** 大小 183,959,552 字节，SHA256 **eb13e1b7bead0714085779f2f38c81ce42deac072b51c674076fe750c474a8f9**，通过解包和 PowerShell 解析，含七项独立用例和 31 张待采集的状态图。

从 macOS 26.2 AppKit 原生分组色板读出浅深两种外观的 16 个 sRGB 值，逐项与 Windows 常量核对。原生新建分组颜色分配复测通过。Windows 11 测试机仍停留在系统安装许可页，待采集 Windows 同状态截图及实测外观切换到可见帧的时间。[分组深浅色板截图和色值](../reports/windows/panel-interaction-retest-2026-11-26.md#分组深浅色板)

## 2026-11-26 分组菜单布局

Windows x64 应用和专项目录交叉编译通过。候选 **Pasto-Windows-0.1.0-x64-Setup-group-menu-layout-qa.exe** 大小 75,625,454 字节，SHA256 **7ec947405018eb4160533d1ddb378b194ca486bf1693027202cafc3ae2ae30b2**，538 个安装文件解包逐项一致。应用和烟测使用相同 Core 程序集。Core 和 MCP 与上一候选逐字节一致。

测试盘 **pasto-group-menu-layout-tests.iso** 大小 183,912,448 字节，SHA256 **93ea74a899328965142c4baa05b24085c00324e8aa14ea4e5ab46ba2edebda6a**，通过解包比对和 PowerShell 语法检查，含六项独立用例和 27 张待采集的状态图。源码配置核对主菜单 102 × 93、颜色子菜单 84 × 202、色点直径 12 和左缘 24。Windows 虚拟机仍停留在系统安装许可页。运行时尺寸、不同 DPI、重复点选和同状态截图等待桌面验证。[分组菜单原图和尺寸](../reports/windows/panel-interaction-retest-2026-11-26.md#分组菜单布局)

## 2026-11-26 分组右键菜单

Windows x64 应用、MCP 和桌面烟测交叉编译通过。候选 **Pasto-Windows-0.1.0-x64-Setup-group-menu-qa.exe** 大小 75,633,032 字节，SHA256 **b7f7e1ceed4d37eee6b1a4936208f9f8927d6b346e2a9823af44ccd14702e6c0**，538 个安装文件解包逐项一致。测试盘 **pasto-group-menu-tests.iso** 大小 183,918,592 字节，SHA256 **50b4ce5787914549adf350387596f99c77ad29dd1343bb32ed185ffdb9ec693a**，解包与 PowerShell 语法检查通过，包含六个独立用例和 26 张要求采集的状态图。

macOS Arm64 通过 544 项 Core 检查及 MCP stdio 烟测。原生 AppKit 验证空分组「删除」、非空分组「删除…」及八种颜色。SQLite 执行计划确认仅按现有覆盖索引查找首条分组成员。分组含 9,999 张卡片时，本机仓库读取 P95 从 12.126 毫秒降至 0.157 毫秒。Windows 虚拟机仍停在系统安装许可页，候选安装、桌面出帧耗时及同状态截图待测试。[菜单截图对照与基准](../reports/windows/panel-interaction-retest-2026-11-26.md#分组右键菜单)

## 2026-11-26 新建分组默认颜色

Windows x64 应用、MCP 和桌面烟测交叉编译通过。候选包 **Pasto-Windows-0.1.0-x64-Setup-group-color-qa.exe** 大小 75,644,817 字节，SHA256 **23e2457f913f1af0ac2e7445e04a08a8f33876f7c67d79bf967afc21cf404d2a**，逐项核对 538 个解包文件。测试盘 **pasto-group-color-tests.iso** 大小 183,922,688 字节，SHA256 **4c3deb7d110b676e216e5c2ef1a6df4427f2b5ed4d2e54f49c9eebd34667b7ab**，解包比对通过，包含五个独立的桌面优先用例和 23 个要求采集的截图。PowerShell 脚本解析通过。

macOS Arm64 本机通过 540 项 Windows Core 检查及 MCP stdio 烟测。颜色用例覆盖八色去重、八色用完、改色后重用和双连接并发创建。macOS 原生参考与新版 Windows 建组语句使用相同的七色数据，唯一空闲的紫色分配给新组。Windows 测试机仍在系统安装许可页。实际安装、同状态桌面截图和点击到进入编辑耗时待测。[分组颜色对照和 SQLite 微基准](../reports/windows/panel-interaction-retest-2026-11-26.md#新建分组默认颜色)

## 2026-11-26 双击分组标题

Windows x64 应用及烟测交叉编译通过，538 个安装文件逐项解包校验。候选包 **Pasto-Windows-0.1.0-x64-Setup-group-title-qa.exe** 大小 75,656,594 字节，SHA256 **d06e1ac46d9680f277fe2f557c1a4d4eeee17a94eb703364d207f867208594e0**。测试盘 **pasto-group-title-tests.iso** 大小 183,930,880 字节，SHA256 **841b4d507aaebe9a48abee15cc7482b5552e882f24f9af958d111c1f659d69b9**，通过解包以及 PowerShell 语法和 21 个截图状态核验。macOS 离屏原生视图记录单击选中、双击原名全选、取消和保存。图下文字来自原生状态断言。Windows 测试机仍停在系统安装许可页，双击到编辑准备帧和同状态实拍待测。[四个状态对照](../reports/windows/panel-interaction-retest-2026-11-26.md#双击分组标题)

## 2026-11-26 主面板优先复测

主面板独立烟测交叉编译通过。测试盘 **pasto-primary-panel-tests.iso** 大小 183,916,544 字节，SHA256 **b9b8b1de407d82cd2b5766c010b757da078d26ae1e6ec0e816a410384871cb17**，已逐项核对解包内容。盘内的安装程序与当前 x64 候选逐字节一致。PowerShell 语法和四个独立用例的 17 个截图状态已检查。宿主可用空间从约 7 GiB 增至 26 GiB。只对 `/private/tmp` 中文件内容及权限元数据均匹配的临时构建副本使用写时复制，原路径和内容可继续读取。Windows 11 虚拟机仍在系统安装许可页，新版桌面截图和延迟尚未采集。[四项主面板图对照](../reports/windows/panel-interaction-retest-2026-11-26.md#四项主面板优先复测)

## 2026-11-26 PDF 文字读取器

Windows x64 应用及烟测交叉编译通过，538 个安装文件逐项解包校验。候选包 **Pasto-Windows-0.1.0-x64-Setup-pdf-text-reader-qa.exe** 大小 75,629,825 字节，SHA256 **89db0cbe2b047fc51765edb6ded9fd8878e5aba838439bc37e798a1ada190339**。测试盘 `pasto-pdf-text-reader-tests.iso` 含 384 页样本，解包比对通过，SHA256 **ef38414cc06b0ce40858f160a15822cd6c9c33e6c70188ebbdfc8be3f54c1b0b**。macOS Arm64 运行 Windows 文字读取源码，每轮读取 14 个不同页的平均时间从 141.95 毫秒降到 41.48 毫秒。缓存命中在其他页面读取期间同步返回。单独验证了取消时隔离和关闭后释放句柄。Windows 测试机仍停在系统安装许可页，桌面翻页与复制时延待测。[PDF 文字读取器对照](../reports/windows/panel-interaction-retest-2026-11-26.md#pdf-文字读取器)

## 2026-11-26 PDF 跨页选区

Windows x64 应用及烟测交叉编译通过，538 个安装文件逐项解包校验。候选包 **Pasto-Windows-0.1.0-x64-Setup-pdf-cross-page-qa.exe** 大小 75,648,596 字节，SHA256 **57bfc1e5ca94da750a894ffb0a72efdd5397ce7ec287ce508be0b18276e4e55e**。测试盘 `pasto-pdf-cross-page-tests.iso` 解包比对通过，SHA256 **b734ea69b0be19e20a2b9b975bd3d11a85156d5475e19c8b8a143a544b1c019f**。本机用 Windows 文本范围源码完成六项数据测试，正反向选区得到与 PDFKit 相同的三行文本。10 万次更新并切分四页的范围处理为 6.13 毫秒。Windows 测试机仍停在系统安装许可页，实际正反向拖选、自动滚动、复制和出帧待测。[PDF 跨页选区对照](../reports/windows/panel-interaction-retest-2026-11-26.md#pdf-跨页选区)

## 2026-11-26 PDF 原文选区

Windows x64 应用及烟测通过依赖锁定还原和交叉编译，538 个安装文件逐项解包校验。候选包 **Pasto-Windows-0.1.0-x64-Setup-pdf-text-selection-qa.exe** 大小 75,646,089 字节，SHA256 **15b01a9a1b5cec5bffed43768eea1b8a6204fceae8b9b129b164e2d03a993a33**。安装包包含 PdfPig 0.1.16 的七个程序集与许可证、声明。测试盘 `pasto-pdf-text-selection-tests.iso` 解包比对通过，SHA256 **f0d4fc5afd98713409d358c89d680d2e175caf484539615814de75b69db79ee7**。macOS Arm64 用同一 Windows 提取源码读取第二页的 206 个字符，验证整行原文、词内字符及归一化坐标。25 次预热后提取耗时 P95 为 1.73 毫秒。Windows 测试机仍停在系统安装许可页，端到端截图、复制和文字准备时间待实测。[PDF 原文选区对照](../reports/windows/panel-interaction-retest-2026-11-26.md#pdf-原文选区)

## 2026-11-26 PDF 缩放

Windows x64 应用和烟测交叉编译通过，529 个安装文件逐项解包校验。候选包 **Pasto-Windows-0.1.0-x64-Setup-pdf-zoom-qa.exe** 大小 74,574,556 字节，SHA256 **c9588fe55f037c30db20cab3824d47048b5f3e388e9ed6b03aeafb2b82467252**。测试盘 `pasto-pdf-zoom-tests.iso` 解包比对通过，SHA256 **6f578a2f370b51b10829fc9534a1cb7c45231ffe0358a99ecd23d4c3e89e3cf8**。macOS PDFKit 同页的放大一步为 118.92%，缩小后回到适配倍率。测试机仍停在系统安装许可页，Windows 键盘与滚轮缩放、首帧耗时和对照实拍均待桌面执行。[PDF 缩放对照](../reports/windows/panel-interaction-retest-2026-11-26.md#pdf-缩放)

## 2026-11-26 文件预览定位

候选包 **Pasto-Windows-0.1.0-x64-Setup-file-locator-qa.exe** 大小 74,593,660 字节，SHA256 **722e13dfffcb9c46e79e35c2035d9f6a0046684076f75002435dc21487783307**。Windows x64 应用与烟测交叉编译，529 个安装文件逐项解包校验。相对上一候选仅应用程序集及调试符号变化。测试盘 `pasto-file-locator-tests.iso` 通过解包比对，SHA256 **cc7f0ccb82f5b12a38b0d01341be76321e8d234af4706a8d5bf69ca96e1f20e4**。已加入从开始加载就触发定位、无记录路径和实鼠标点击到关闭三个验收点。Windows 测试机实时画面仍为系统安装许可页，安装、截图和窗口关闭耗时待测。[文件预览定位对照](../reports/windows/panel-interaction-retest-2026-11-26.md#文件预览定位)

macOS Arm64 本机通过 536 项 Core 检查，同一万条测试记录的普通查询 P95 为 6.07 毫秒。定位点击到关窗及 Windows Shell 选中耗时需分别实测。

## 2026-11-26 文件预览文档图示

候选包 **Pasto-Windows-0.1.0-x64-Setup-file-preview-art-qa.exe** 大小 74,591,412 字节，SHA256 **5af8d6506a9db49ab50e3cfea0a3e05ca111c9a8366ba799653d0711a08d282f**。Windows x64 应用和烟测交叉编译通过，529 个应用文件逐项校验。Core 与 MCP 和上一候选字节一致。测试盘 `pasto-file-preview-art-tests.iso` 解包校验通过，SHA256 **f88a68e094891f9026133dbf14e47ab548ce886f75833cf082319f611ebbab16**。macOS 参考图的叠页和失效文档可见轮廓分别约为 96 × 123 点和 164 × 220 点。Windows 测试机仍停在系统安装许可页，图示实拍、窄视口缩小和换色耗时待验证。[文件预览文档图示对照](../reports/windows/panel-interaction-retest-2026-11-26.md#文件预览文档图示)

## 2026-11-26 文件预览页脚大小

候选包 **Pasto-Windows-0.1.0-x64-Setup-file-saved-size-qa.exe** 大小 74,586,820 字节，SHA256 **c4336b94a356500ceeeeaf47a2cc002e366a24100b7507a31679b603ee6b683a**。应用和烟测交叉编译通过，529 个应用文件解包逐项校验。测试盘 `pasto-file-saved-size-tests.iso` 解包校验通过，SHA256 **e6469a501a7577e2af29fcc981aefeab296ada0594ddada9c84ecb490e2e9898**。本机 536 项 Core 检查与 MCP 烟测通过，覆盖同读路径和大小、字节上限、副本、重复复制、冷开及清空。macOS Arm64 的万条合成历史普通查询 P95 为 5.92 毫秒。Windows 仍在系统安装许可页，页脚及正文就绪耗时与同状态实拍待验证。[文件预览页脚大小对照](../reports/windows/panel-interaction-retest-2026-11-26.md#文件预览页脚大小)

## 2026-11-26 首屏文件卡片预读

候选包 **Pasto-Windows-0.1.0-x64-Setup-file-card-first-frame-qa.exe** 大小 74,579,035 字节，SHA256 **a978933dde0f748df6bee7e9f32b7e053ddeca8b3760e1eeffb7d4dddbf54883**。应用与烟测交叉编译通过，529 个安装文件逐项一致。Core 与 MCP 和上一候选字节一致。测试盘 `pasto-file-card-first-frame-tests.iso` 解包校验通过，SHA256 **38995acd2244956ee410172908e969a19f01ab95d062d027e0535ecf24b56354**。macOS 归档了底板、首张卡片出现和稳定布局，后两张 680 × 332 像素原图逐字节一致。同一缓存实现通过本机 100 轮共享读取、取消、重试和淘汰检查。Windows 仍在系统安装许可页，首帧截图、唤起耗时及损坏快照回退待桌面执行。[首屏文件卡片预读对照](../reports/windows/panel-interaction-retest-2026-11-26.md#首屏文件卡片预读)

## 2026-11-26 重启后恢复文件卡片

候选包 **Pasto-Windows-0.1.0-x64-Setup-file-card-reload-qa.exe** 大小 74,578,601 字节，SHA256 **b3055d2ff83a27f53be130fbca68fe633b21128869c8bd62af841a45d80dcb75**。应用和烟测交叉编译通过，529 个应用文件解包后逐项一致。测试盘 `pasto-file-card-reload-tests.iso` 解包校验通过，SHA256 **9d17c126ed91d16776bcd8d56741c2c78e50d008dc6f3bdb08292f8cb99136f3**。同一份源代码在 macOS Arm64 通过 533 项 Core 检查和 MCP 烟测，覆盖冷开库、重复复制时的旧任务、防止清空后的回写及临时文件清理。万条合成历史的数据层查询 P95 为 5.83 毫秒。Windows 测试机仍在系统安装许可页，Windows 前后截图、桌面首帧和实际安装待验证。[重启后恢复文件卡片对照](../reports/windows/panel-interaction-retest-2026-11-26.md#重启后恢复文件卡片)

## 2026-11-26 重新显示文件卡片

候选包 **Pasto-Windows-0.1.0-x64-Setup-file-card-revisit-qa.exe** 大小 74,569,189 字节，SHA256 **975949bc895ecb3a2280c78208dc4ebf68dc29dcad52a0c3100503e651a0c8c8**。应用及烟测交叉编译通过，529 个应用文件逐项校验一致，Core 与 MCP 和上一候选字节一致。测试盘 `pasto-file-card-revisit-tests.iso` 对照解包检查通过，SHA256 **6f992b4f3dd3631a1a7bcf9f16017d0efb003661ab3a8b372d6672a57222e9c3**。macOS 原生取证的两张截图逐字节一致。原样编译的缓存逻辑通过 100 轮并发、取消、版本、上限及重试检查，预热后在约 10.3 毫秒内完成十万次缓存查找，仅加载一次。Windows 桌面截图、切换到缩略图首帧和实际安装等待测试机完成系统安装。[重新显示文件卡片对照](../reports/windows/panel-interaction-retest-2026-11-26.md#重新显示文件卡片)

## 2026-11-26 文件卡片路径与叠页

候选包 **Pasto-Windows-0.1.0-x64-Setup-file-card-captions-qa.exe** 大小 74,553,599 字节，SHA256 **ef66b7e7e50a233bb7e9e242a7dcb95784e1585582902b6b9e329b619afd77ff**。x64 应用与专项烟测交叉编译通过，529 个安装文件逐项核对。测试盘 `pasto-file-card-captions-tests.iso` 解包校验通过，SHA256 **a5582f8e0fef3bed18248d48831a64492c704d162f1b957faa486f86ff6dec6e**。本机 Core 通过 528 项检查，包含单文件完整长路径及 600 字符摘要回归。macOS Arm64 的一万条合成历史查询 P95 为 5.55 毫秒。Windows 界面截图和悬停、排版耗时待桌面验证。[文件卡片路径与叠页对照](../reports/windows/panel-interaction-retest-2026-11-26.md#文件卡片路径与叠页)

## 2026-11-26 PDF 首页缩略图

候选包 **Pasto-Windows-0.1.0-x64-Setup-pdf-card-qa.exe** 大小 74,557,083 字节，SHA256 **fb57ada90c96ee2abfaf39c85fb402c772ddf32622e34a61c20d16dd43118506**。应用和桌面烟测通过 Windows x64 交叉编译，529 个安装文件解包逐项校验一致。Core 与 MCP 和上一候选字节一致。测试盘 `pasto-pdf-card-tests.iso` 解包核对通过，SHA256 **c5a2af90f168af33daaa358a5526e0f17f726de6b26cc51c63b6fce9f37b9bba**。macOS 归档了常规与紧凑两张原生图。Windows 测试机仍在系统安装许可页，同状态截图、缩略图和翻页耗时等待桌面执行。[PDF 首页缩略图对照](../reports/windows/panel-interaction-retest-2026-11-26.md#pdf-首页缩略图)

## 2026-11-26 PDF 浏览

候选包 **Pasto-Windows-0.1.0-x64-Setup-pdf-preview-qa.exe** 大小 74,568,056 字节，SHA256 **9dd1465638bd44ae322c20791f0af0e2cd6925adfa30fbc31490f64f16f14b21**。Windows x64 应用及烟测交叉编译通过，529 个应用文件逐项校验。测试盘 `pasto-pdf-preview-tests.iso` 解包核对通过，SHA256 **7bdf7c60e442d7030837d710901d7526ff86732486134a3044813a5002504706**。Poppler 已核对四页测试 PDF，macOS 已归档两张 Quick Look 页框及四张 PDFKit 正文图。Windows 安装、滚动翻页、损坏文件回退、截图和响应耗时待桌面验证。[PDF 预览对照](../reports/windows/panel-interaction-retest-2026-11-26.md#本机-pdf-浏览和翻页)

## 2026-11-26 文件预览与资源管理器定位

候选包 **Pasto-Windows-0.1.0-x64-Setup-file-preview-qa.exe** 大小 74,543,879 字节，SHA256 **1236a614912e332cf625e07144a2e9ffb45b1a3ddaf780bf24318aedc0662285**。Windows x64 应用及烟测交叉编译通过，529 个应用文件逐项校验。测试盘 `pasto-file-preview-tests.iso` 解包核对通过，SHA256 **9d3ae7f89cdcfb606e329814a6c97154348b8584bbf2cbcd6559a9ebbb5ed465**，含 Windows 客户端的资源管理器选择用例。AppKit 归档六张原图。macOS Arm64 的本地仓库连续 600 次读取及解析 128 条路径，P95 为 0.283 毫秒。Windows 安装、同状态图、Explorer 选择和操作耗时待桌面验证。[文件预览对照](../reports/windows/panel-interaction-retest-2026-11-26.md#单文件多文件和失效路径预览)

## 2026-11-26 链接预览与打开入口

候选包 **Pasto-Windows-0.1.0-x64-Setup-link-preview-qa.exe** 大小 74,565,252 字节，SHA256 **686773eb375d5e09fa3e7938aa86db228b402e970f6db8ec8cb7a786a8ef8780**。Windows x64 应用及烟测交叉编译通过，529 个应用文件逐项校验。测试盘 `pasto-link-preview-tests.iso` 解包核对通过，SHA256 **95896d8be56c8c1c82f12ea34535636034c59b38a093ed616d247ca3c42f1fb5**。AppKit 归档六张对应状态。macOS Arm64 的本地仓库通过 1,000 次完整地址读取验证，832 字符链接的读取 P95 为 0.0815 毫秒。Windows 安装、浏览器打开、同状态截图和界面首帧待桌面验证。[链接预览对照](../reports/windows/panel-interaction-retest-2026-11-26.md#链接预览浏览器入口和编辑)

## 2026-11-26 预览标题栏

候选包 **Pasto-Windows-0.1.0-x64-Setup-preview-header-qa.exe** 大小 74,567,850 字节，SHA256 **32a42a07ccaadd7d417264607d76ce98094ccadafdac0586239faf0504a4feba**。Windows x64 应用和烟测通过交叉编译，529 个应用文件逐项核对。测试盘 `pasto-preview-header-tests.iso` 解包核对通过，SHA256 **2c53fd1a5c07d1a3b216c81d2057cfcc762af8d1b9042608b7ca9dd938e92c99**。AppKit 归档八张浅色和深色截图。Windows 安装、同状态截图、实际鼠标输入和悬停耗时待桌面验证。[标题栏对照](../reports/windows/panel-interaction-retest-2026-11-26.md#预览标题栏的布局和按钮状态)

## 2026-11-26 富文本深色配色

候选包 **Pasto-Windows-0.1.0-x64-Setup-rich-preview-colors-qa.exe** 大小 74,540,235 字节，SHA256 **bf90952942dbfcbf80a856d276de6372b9770a661affdcdd348b366dad37e9fd**。Windows x64 应用与烟测通过交叉编译，529 个应用文件逐项校验，Core 和 MCP 与前一候选字节一致。测试盘 `pasto-rich-preview-colors-tests.iso` 通过解包校验，SHA256 **f649dcbe50638b501e85c90e2bc2efd6d6c9de9f3f77f9a406bd41975c872686**。

macOS 26.2 归档了八张原生预览图。映射数据重采样与项目资源字节一致。生产颜色算法在 macOS Arm64 的 .NET 对 279 个验证样本实测，最大通道偏差的 P95 为 2，最大值为 5。每批 279 色计算 P95 为 0.0389 毫秒。Windows 安装、预览截图、富文本复制与拖出和实际换色耗时待桌面实测。[图与数据](../reports/windows/panel-interaction-retest-2026-11-26.md#富文本深色配色与选区导出)

## 2026-11-26 卡片预览深浅色

候选包 **Pasto-Windows-0.1.0-x64-Setup-preview-theme-qa.exe** 大小 74,517,658 字节，SHA256 **127b836a9694b07425b69dd8ef49089fefbabbc86abc2e6243fe355594aa2049**。应用和桌面烟测交叉编译通过，安装包 529 个应用文件逐项一致。Core 与 MCP 和上一候选字节一致。测试盘 `pasto-preview-theme-tests.iso` 已解包核对。macOS 已归档 8 张原生视图参考图。Windows 预览截图、系统换色响应和实际安装待桌面验证。[预览对照](../reports/windows/panel-interaction-retest-2026-11-26.md#卡片预览深浅色)

Core 本轮在 macOS 26.2 Arm64 通过 527 项检查。一万条合成记录的普通查询 P95 为 5.62 毫秒。该数据测量本地查询，Windows 界面换色等待桌面取样。

## 2026-11-26 双击按下提交

候选包 **Pasto-Windows-0.1.0-x64-Setup-paste-down-qa.exe** 大小 74,559,629 字节，SHA256 **faaac9f8e59aa1875b45d9e87f1ff25ab4ca2ca65676c933aedc9a6e3f32f344**。应用和烟测交叉编译通过，安装包 529 个文件逐项一致。Core 与 MCP 和上一候选字节一致。测试盘 `pasto-paste-down-tests.iso` 已解包对照，包含第二次按住、移到卡片外后松开、原光标位置只插入一次及分段计时用例。macOS 原生卡片事件与具名剪贴板通过，Windows 客户端截图及耗时待实测。[双击触发对照](../reports/windows/panel-interaction-retest-2026-11-26.md#第二次按下提交)

## 2026-11-26 主面板深浅色

候选包 **Pasto-Windows-0.1.0-x64-Setup-panel-appearance-qa.exe** 大小 74,508,578 字节，SHA256 **a6f9bbe581b2e4612b50898c5fc3f73a6ab297b57e64a61f1a8d96267472f323**。应用和烟测通过交叉编译，安装包 529 个文件逐项校验，Core 与 MCP 和上一候选字节一致。测试盘 `pasto-panel-appearance-tests.iso` 已解包核对，覆盖主面板换色、透明效果、搜索和打开的分组菜单。五张 macOS 原生参考图已归档。Windows 桌面截图、系统换色通知和响应耗时待实测。[主面板对照](../reports/windows/rounded-surfaces-2026-11-20.md#2026-11-26-主面板深浅色)

## 2026-11-26 设置页深浅色

候选包 **Pasto-Windows-0.1.0-x64-Setup-settings-theme-qa.exe** 大小 74,551,618 字节，SHA256 **8d4179b9d4eb332b64798f8e6f22d4be60f95eb17d0af844291f6be67e37e24f**。应用和烟测通过交叉编译，安装包 529 个文件逐项校验一致。Core 与 MCP 和上一候选字节一致。测试盘 `pasto-settings-theme-tests.iso` 通过解包校验，保留最新的分组、动画与回贴用例并包含设置四页及弹层的深浅色复测。macOS 深色截图五张已归档。Windows 系统换色、标题栏、窗口截图和响应时间仍待桌面实测。[深色对照](../reports/windows/settings-shortcuts-mcp-2026-11-23.md#2026-11-26-设置页深浅色)

## 2026-11-26 面板动画取帧

`pasto-motion-evidence-tests.iso` 已交叉编译、生成及解包核对，SHA256 **dec4d053f79e0dade8b9117239f5dd740465032e49e995283e58556afc548d82**。测试盘沿用分组焦点候选安装包，更新 Windows 烟测，取图时面板须部分露出并核对中央像素列。macOS 已归档 12 次滑入、12 次滑出的离屏位移数据和对应参考画面。当前 Windows 包的配对截图和串流帧间隔待桌面复测。[动画取证](../reports/windows/panel-interaction-retest-2026-11-26.md#3-面板滑入滑出)

## 2026-11-26 分组快捷键与搜索焦点

候选包 **Pasto-Windows-0.1.0-x64-Setup-group-key-focus-qa.exe** 大小 74,517,867 字节，SHA256 **acd9ceb3cf0149ad3b97db2ff8a2d0475f730564a633e0831e28eb00738dd1c3**。Windows 应用和桌面测试交叉编译通过，安装包 529 个文件逐项一致。Core 与 MCP 和上一候选字节一致。测试盘 `pasto-group-key-focus-tests.iso` 已通过解包比对，含上一版、当前版、窗口截图及原光标粘贴用例。macOS 临时库和原生事件验证了 Enter 提交、失焦提交、标签键盘循环和搜索展开时的焦点限制，归档 8 张离屏视图。Windows 键盘事件、截图和端到端耗时待桌面运行。[四项交互对照](../reports/windows/panel-interaction-retest-2026-11-26.md)

## 2026-11-26 分组动画及双击回贴

候选包 **Pasto-Windows-0.1.0-x64-Setup-panel-feedback-qa.exe** 大小 74,528,462 字节，SHA256 **075bc91df658d9db143594955136c18ec1229e2bdd28be4b7ce419a3b8ac4c6b**。应用和桌面测试交叉编译通过，安装包 529 个文件逐项校验一致。Core 与 MCP 二进制和已通过 527 项 Core 检查的设置候选包一致。测试盘 `pasto-panel-feedback-tests.iso` 解包校验通过。该盘包含本次候选和上一候选，收集标签命名、组合键切换、滑入滑出中间帧和两种原光标回贴路径。Windows 11 安装向导仍待确认许可条款，本次候选的 Windows 桌面执行、截图和耗时仍待采集。[四项交互对照](../reports/windows/panel-interaction-retest-2026-11-26.md)

## 2026-11-26 设置页粘贴目标插图

候选包 **Pasto-Windows-0.1.0-x64-Setup-settings-destination-qa.exe** 大小 74,529,087 字节，SHA256 **a57146a25c21e4e64451ef50ddba37788c3b19bd19903af0f1b3875d8e3ce6f1**。Windows 应用和桌面烟测交叉编译通过，安装包 529 个文件逐项一致。Core 与 MCP 和通过 527 项检查的上一包二进制一致。测试盘 `pasto-settings-destination-tests.iso` 已解包核对，含正常与窄窗口、快捷键和鼠标切换用例。已归档两张 macOS 原生参考图并测量尺寸。Windows 截图、像素偏移和切换耗时待桌面实测。[设置对照](../reports/windows/settings-shortcuts-mcp-2026-11-23.md#2026-11-26-通用页的粘贴目标)

## 2026-11-26 双击第二次按下预读

候选包 **Pasto-Windows-0.1.0-x64-Setup-paste-press-qa.exe** 大小 74,530,425 字节，SHA256 **2c50187be8012a7835f1b0dfa01cddd34906543710db2419b82342b9f7a91a45**。Windows 应用和桌面烟测交叉编译通过，安装包 529 个文件逐项一致。Core 与 MCP 和通过 527 项检查的上一包二进制一致。测试盘 `pasto-paste-press-tests.iso` 已解包核对，包含长按、移出取消、原位置释放和回贴耗时用例。macOS 本机 Core 的模拟按住采样已执行，端到端回贴与截图待 Windows 桌面实测。[双击预读报告](../reports/windows/panel-interaction-retest-2026-11-26.md#第二次按下提交)

## 2026-11-26 媒体卡片滚动与换绑

候选包 **Pasto-Windows-0.1.0-x64-Setup-media-scroll-qa.exe** 大小 74,524,406 字节，SHA256 **34c8000ec3c9ff7aefe0103afa9a183ddc55e2610dcc6b780ecb961b56f4e80c**。Windows 应用和桌面烟测交叉编译通过，安装包 529 个文件逐项一致。MCP 及 Core 与通过 527 项检查的上一包二进制一致。测试盘 `pasto-media-scroll-tests.iso` 已解包核对。测试盘含旧版、新版、同一混合负载和媒体卡片前后截图用例。Windows 滚动帧间隔和截图待桌面实测。[媒体卡片复测](../reports/windows/panel-render-2026-11-26.md#横向滚动时的媒体卡片换绑)

## 2026-11-26 收起期间复制及搜索状态

候选包 **Pasto-Windows-0.1.0-x64-Setup-closed-capture-qa.exe** 大小 74,523,164 字节，SHA256 **c1ba27a0cbfb843162d6d4adfd235c436d5a2557c2e83f0542bc4b6593b1a5da**。应用、MCP 及桌面烟测交叉编译通过。527 项 Core 检查、本机 MCP 读写以及 529 个安装文件逐项校验通过。测试盘 `pasto-closed-capture-tests.iso` 已解包核对，包含真实全局热键与系统剪贴板用例。macOS 具名剪贴板已验证首次捕获与重复捕获，并用原生计时器验证 10 秒清除搜索。归档四张离屏原生截图。Windows 重开状态、焦点、计时及截图待桌面实测。[收起与重开对照](../reports/windows/panel-interaction-retest-2026-11-26.md#收起期间复制与重开)

## 2026-11-26 删除分组后恢复相邻选中项

候选包 **Pasto-Windows-0.1.0-x64-Setup-group-removal-qa.exe** 大小 74,537,618 字节，SHA256 **5a6caef376353107be4b7866d9b8ce294cf5dfb1c9c681037e47492a8fd49fba**。应用与桌面烟测交叉编译通过，安装包 529 个文件逐项校验通过。MCP 与 Core 和上一轮通过 525 项检查的包一致。抽取实际选择方法作本机隔离验证，覆盖 288 种直接删除及 20,352 组外部布局。测试盘 `pasto-group-removal-tests.iso` 已解包核对。macOS 原生状态和三张离屏图已核对，Windows 的菜单、焦点与截图待桌面实测。[交互对照](../reports/windows/panel-interaction-retest-2026-11-26.md#删除当前分组后的标签与卡片)

## 2026-11-26 常驻重开读取复用

候选包 **Pasto-Windows-0.1.0-x64-Setup-warm-reopen-qa.exe** 大小 74,527,265 字节，SHA256 **6c0f3afb5c98e13242f0e974472a79925e56ef2bcbe6e746a9b0fa19e31ed3d7**。应用、MCP 及桌面烟测交叉编译通过。525 项 Core 检查、本机 MCP 读写和 529 个安装文件的逐项校验通过。测试盘 `pasto-warm-reopen-tests.iso` 已解包核对，包含关闭期间有写入和无更新两条重开路径。Windows 端热键到首帧、截图和 Chrome 远程显示效果待采集。[重开基准与截图计划](../reports/windows/panel-response-2026-11-26.md#常驻重新唤起)

## 2026-11-26 面板动画逐帧采样

交叉编译新版桌面烟测，通过字节比较确认测试引用的应用和 Core 对应当前系统透明候选。新测试盘 `pasto-panel-motion-tests.iso` 为 175,507,456 字节，SHA256 为 `b32d77750d2d2d8f149563e1e46e36a5714b0b976c41e29ab6ad84d16a6ad7d4`，已解包逐项比较。修正综合烟测的连续圆角断言，并增加每种负载 60 次实际热键动画采样。macOS 和 Windows 的动画时长与控制点已核对。Windows 桌面和 Chrome 显示帧仍待采集。[动画复测](../reports/windows/panel-interaction-retest-2026-11-26.md#3-面板滑入滑出)

## 2026-11-26 系统透明效果和主面板交互

候选包 **Pasto-Windows-0.1.0-x64-Setup-panel-material-qa.exe** 大小 74,517,293 字节，SHA256 **c178d9e7506c5358e45f5054e4b10e699709bd5f3907e44b5a627a1a2450edce**。Windows 应用、MCP 与桌面烟测交叉编译通过。519 项 Core 检查、本机 MCP 读写和 529 个安装文件逐项校验通过。测试盘 `pasto-panel-material-tests.iso` 解包核对通过，包含标签提交、快捷键双向切换、滑动中间帧、原生文本框回贴、灰底切换和合成采样。当前候选的 Windows 桌面截图及耗时待采集。[四项交互截图](../reports/windows/panel-interaction-retest-2026-11-26.md) · [桌面合成用例](../reports/windows/rounded-surfaces-2026-11-20.md#面板连续圆角与桌面合成)

## 2026-11-26 从卡片选区直接编辑

候选包 **Pasto-Windows-0.1.0-x64-Setup-selection-edit-qa.exe** 大小 74,517,338 字节，SHA256 **851e35c90f24521ce20797f12db8b879028c85a84b75d2ffbb4491151b97d621**。应用、MCP 与桌面烟测交叉编译通过，519 项 Core 检查、本机 MCP 握手和 529 个安装文件的逐项校验通过。测试盘 `pasto-selection-edit-tests.iso` 解包核对通过。macOS 原生对照归档四张图，验证混合选区及分别保存和取消。Windows 客户端待执行 Ctrl+E、文件过滤、窗口错开、已有草稿复用和首次可输入帧采样。[选区编辑对照](../reports/windows/panel-interaction-retest-2026-11-26.md#从选区直接编辑卡片)

## 2026-11-26 新建富文本与预览编辑快捷键

候选包 **Pasto-Windows-0.1.0-x64-Setup-new-text-qa.exe** 大小 74,567,297 字节，SHA256 **e8875d33cb6af8dd3cde5f9168b7f046427360ec357ffabb81a8a473f75bf1ba**。应用、Windows 烟测和 MCP 交叉编译通过，519 项 Core 检查及本机 MCP 握手通过，安装包 529 个文件逐项校验一致。测试盘 `pasto-new-text-tests.iso` 解包核对通过。macOS 离屏原生用例验证空白编辑、带格式输入、快捷键保存以及历史和当前分组，并归档三张图。Windows 客户端待实测新建、取消、附着预览 Ctrl+E 及首次可输入帧。[新建富文本对照](../reports/windows/panel-interaction-retest-2026-11-26.md#新建富文本卡片)

## 2026-11-26 预览系统分享

候选包 **Pasto-Windows-0.1.0-x64-Setup-preview-share-qa.exe** 大小 74,518,665 字节，SHA256 **e3b95a23bffd415d5ad50309ff5c6276095fb7ba333026f214da83e0b3f4c0b6**。应用、MCP 与 Windows 烟测已交叉编译，514 项 Core 检查及本机 MCP 握手通过。应用与 MCP 自包含运行时均为 .NET 10.0.14，安装包 529 个文件逐项校验与发布目录一致。测试盘 `pasto-preview-share-tests.iso` 含 WinRT 数据包和客户端原生分享面板用例，解包核对通过。macOS 原生分享图与内容类型已验，Windows 10／11 桌面实拍与耗时待采集。[分享对照](../reports/windows/panel-interaction-retest-2026-11-26.md#从预览打开系统分享)

## 2026-11-26 预览分组

候选包 **Pasto-Windows-0.1.0-x64-Setup-preview-groups-qa.exe** 大小 70,915,237 字节，SHA256 **4c2696b56b7848df42c49297b74e0d5b82b14abbd73ef1d7bdeef7d7a2c69838**。应用、MCP 和 Windows 烟测已交叉编译，514 项 Core 检查和本机 MCP 握手通过，解包逐项核对 527 个文件。测试盘 `pasto-preview-groups-tests.iso` 解包核对通过。两张 macOS 原生图对照未固定和已归类。Windows 11 待系统许可确认后实测菜单、分组状态及点击到首帧的耗时。[预览分组对照](../reports/windows/panel-interaction-retest-2026-11-26.md#从预览归类或取消固定)

## 2026-11-26 预览标题改名

候选包 **Pasto-Windows-0.1.0-x64-Setup-preview-title-qa.exe** 大小 70,911,136 字节，SHA256 **62ebe1ed80fa447c4ec17f544efaf07ef233aae6afc447781c9c2d6589980efa**。应用、MCP 和 Windows 烟测交叉编译通过，510 项 Core 检查和本机 MCP 握手通过，解包逐项核对 527 个文件。测试盘 `pasto-preview-title-tests.iso` 解包核对通过。macOS 离屏用例确认保存、清空和取消并归档三张原生视图。Windows 11 待系统许可确认后复验键盘和鼠标、标题同步、预览正文复用及首次可输入帧。[预览标题对照](../reports/windows/panel-interaction-retest-2026-11-26.md#在预览中修改标题)

## 2026-11-26 主面板四项交互复测

候选包 **Pasto-Windows-0.1.0-x64-Setup-panel-interactions-qa.exe** 大小 70,897,648 字节，SHA256 **68a4fb6d7cf77c9e7a04a2de2a7f58d03c953e0726d3bc4c2533f12c0324e5c0**。应用、MCP 与 Windows 烟测交叉编译通过，510 项 Core 检查、本机 MCP 握手和工具列表通过，解包逐项核对 527 个文件。测试盘 `pasto-panel-interactions-tests.iso` 解包核对通过，包含相邻标签按下及松开、首尾循环、标签滚动中间帧与双击卡头覆盖原生文本框选区用例。Windows 11 安装向导停在软件许可条款页，桌面烟测、截图和响应时间待采集。[四项交互对照](../reports/windows/panel-interaction-retest-2026-11-26.md)

## 2026-11-26 图片网址与邮箱候选包

候选包 **Pasto-Windows-0.1.0-x64-Setup-image-links-qa.exe** 大小 70,909,991 字节，SHA256 **17b2bdf04e4c03b9777626da429d9997baf3cf8e356910e34dc739767ddd248d**。Windows 应用、MCP 和烟测已交叉编译，510 项 Core 检查及本机 MCP 烟测通过。安装包 527 个文件逐项校验一致。测试盘 `pasto-image-links-tests.iso` 已解包核对，含同图菜单派发用例。macOS VisionKit 与本机 hOCR 样本均验证了两种目标。Windows 11 待系统许可确认后复验菜单、打开目标和截图。[网址与邮箱对照](../reports/windows/panel-interaction-retest-2026-11-26.md#图片中的网页地址和邮箱)

## 2026-11-26 图中文字整词选区候选包

候选包 **Pasto-Windows-0.1.0-x64-Setup-image-text-word-selection-qa.exe** 大小 70,896,807 字节，SHA256 **046659dae106637272777d53c7d8a54b9e9d8a005068b526f3895eb343678849**。Windows 应用、MCP 和烟测已交叉编译，508 项 Core 检查及本机 MCP 烟测通过。安装包 527 个文件逐项校验一致。使用实际 hOCR 样本验证了整词边界及重叠字框。测试盘 `pasto-image-word-selection-tests.iso` 已解包核对，包含单词内部拖动、缩放和复制测试。Windows 11 待系统许可确认后运行桌面用例。[macOS 选区对照](../reports/windows/panel-interaction-retest-2026-11-26.md#单词边界与连贯高亮)

## 2026-11-26 图片文字识别候选包

候选包 **Pasto-Windows-0.1.0-x64-Setup-image-text-qa.exe** 大小 70,942,810 字节，SHA256 **ecfb1df1299de3bb2bd01b6b087e4cca228a50cc23348e7328cf387c8fccaa81**。Windows 应用、MCP 和烟测已交叉编译，506 项 Core 检查及本机 MCP 烟测通过。解包后 526 个文件逐项校验一致，包含 42 个 OCR 组件、模型与说明文件。测试盘 `pasto-image-text-tests.iso` 已解包核对。macOS VisionKit 与本机 WebAssembly Tesseract 均识别了合成图中的中英文，中文用字差异已记录。Windows 11 待系统许可确认后测量识别首帧并采集选取和复制截图。[图片文字对照](../reports/windows/panel-interaction-retest-2026-11-26.md#选取与复制图中文字)

## 2026-11-26 图片缩放候选包

候选包 **Pasto-Windows-0.1.0-x64-Setup-image-zoom-qa.exe** 大小 53,176,536 字节，SHA256 **bcf55938207bd3f26d87329c1d0f000e061662453a44d72dde5a06af1b5bf6d7**。Windows 应用、MCP 和烟测已交叉编译，503 项 Core 检查及本机 MCP 烟测通过，解包后 484 个文件逐项校验一致。测试盘 `pasto-image-zoom-tests.iso` 解包校验通过，包含缩放、拖动、清晰度替换和复位，并记录滚轮输入到首帧的耗时。Windows 11 待系统许可确认后运行桌面用例，触屏捏合待设备实测。[图片缩放对照](../reports/windows/panel-interaction-retest-2026-11-26.md#图片预览缩放和平移)

## 2026-11-26 图片旋转候选包

候选包 **Pasto-Windows-0.1.0-x64-Setup-image-rotation-qa.exe** 大小 53,179,615 字节，SHA256 **5909ad2eabc821a15297a5dbda08506b2795b86fb3a9c8041d1bf71d7f7d74cc**。Windows 应用、MCP 和烟测已交叉编译，497 项 Core 检查及本机 MCP 烟测通过，解包后 484 个文件逐项校验一致。测试盘 `pasto-image-rotation-tests.iso` 解包校验通过，包含旋转、撤销、重做、取消、保存、回贴和首帧采集用例。macOS 原生图片编辑的七张参考图已归档。Windows 11 待系统许可确认后运行桌面用例。[图片旋转对照](../reports/windows/panel-interaction-retest-2026-11-26.md#图片预览旋转)

## 2026-11-26 独立预览窗口内编辑候选包

候选包 **Pasto-Windows-0.1.0-x64-Setup-inline-preview-edit-qa.exe** 大小 53,172,977 字节，SHA256 **440abf3ff613c1d2480f59c884ef7085a3a32571ee0af39bfbbe017ed46f583e**。Windows 应用和烟测已交叉编译，491 项 Core 检查及本机 MCP 烟测通过，解包后 484 个文件逐项校验一致。测试盘 `pasto-inline-preview-edit-tests.iso` 已校验，含同一 HWND 的进入、取消、保存、颜色调色窗口与首帧测试。macOS 原生预览已完成同一条富文本的取消和保存验收。Windows 11 待系统许可确认后运行桌面用例。[独立预览对照](../reports/windows/panel-interaction-retest-2026-11-26.md#将卡片预览拖成独立窗口)

## 2026-11-26 独立预览候选包

候选包 **Pasto-Windows-0.1.0-x64-Setup-detached-preview-qa.exe** 大小 53,182,576 字节，SHA256 **02108606538d3bf251b708cbb9ee4111845f065bdf2bef086b544181bb102498**。Windows 应用、MCP 与烟测已交叉编译，491 项 Core 检查及本机 MCP 烟测通过，解包后 484 个文件逐项校验一致。测试盘 `pasto-detached-preview-tests.iso` 已解包核对。Windows 11 待系统许可确认后执行鼠标拖离、保存和取消编辑用例，并采集复用内容后的首帧时间和截图。[独立预览对照](../reports/windows/panel-interaction-retest-2026-11-26.md#将卡片预览拖成独立窗口)

## 2026-11-26 搜索编辑撤销与重做候选包

候选包 **Pasto-Windows-0.1.0-x64-Setup-search-history-qa.exe** 大小 53,166,322 字节，SHA256 **f0dcf8303f2f454e6595446dbea4272175e84d205064d32dfa4dd6de50fc0f26**。Windows 应用、MCP 与烟测已交叉编译，490 项 Core 检查及本机 MCP 烟测通过，解包后 484 个文件逐项校验一致。测试盘 `pasto-search-history-tests.iso` 已解包核对，包含键盘采纳后撤销重做、撤销删除条件和撤销清空的桌面用例。macOS 原生编辑器的三张状态图已归档。Windows 11 待系统许可确认后执行用例并采集桌面截图。[撤销与重做对照](../reports/windows/panel-interaction-retest-2026-11-26.md#搜索编辑撤销与重做)

## 2026-11-26 搜索建议候选包

候选包 **Pasto-Windows-0.1.0-x64-Setup-search-suggestions-qa.exe** 大小 53,163,373 字节，SHA256 **fd3019732f1c08a85c59eceddd7603c121cff06cf5268fdb8ab4c6f8158b6ec7**。应用、自包含 MCP 和烟测已交叉编译，485 项 Core 检查及本机 MCP 烟测通过。解包后 484 个文件逐项校验一致。测试盘 `pasto-search-suggestions-tests.iso` 已解包核对，并包含建议选中、采纳、关闭和过时查询的桌面用例。macOS 原生类型建议参考图已采集。Windows 11 待系统许可确认后测量候选出帧、鼠标与键盘交互并取截图。[搜索建议对照](../reports/windows/panel-interaction-retest-2026-11-26.md#搜索建议)

## 2026-11-26 功能键录入候选包

候选包 **Pasto-Windows-0.1.0-x64-Setup-shortcut-function-qa.exe** 大小 53,154,670 字节，SHA256 **c946613514d146766ee079a746dadb2c355dfb3a8a41e6ee931861f0c3d061ee**。应用和烟测交叉编译通过，481 项 Core 检查、本机 MCP 烟测和 15 项规则及配置检查通过。解包后 484 个文件逐项校验一致。测试盘 `pasto-shortcut-function-tests.iso` 已解包核对。macOS 的 F9 参考图已采集，Windows 11 待系统许可确认后运行录入、实际唤起、冲突和取消重置用例。[快捷键交互对照](../reports/windows/settings-shortcuts-mcp-2026-11-23.md#2026-11-26-功能键与面板冲突)

## 2026-11-26 面板连续轮廓候选包

候选包 **Pasto-Windows-0.1.0-x64-Setup-panel-outline-qa.exe** 大小 53,156,775 字节，SHA256 **d09f0cbd1fcf1ac3d207e53e7ef3b90d0ad9f3ef2afa2352e7b49c11650e1eb4**。应用和烟测交叉编译通过，481 项 Core 检查和本机 MCP 烟测通过，解包后 484 个文件逐项校验一致。边角裁剪和内描边各 10 个坐标与 SwiftUI 原生路径核对。测试盘 `pasto-panel-outline-tests.iso` 已解包校验，附新旧包的三种桌面背景取证用例。Windows 11 仍待系统许可确认，实际合成截图和玻璃模糊差异待验收。[轮廓和背景对照](../reports/windows/rounded-surfaces-2026-11-20.md#面板连续圆角与桌面合成)

## 2026-11-26 来源图标取色候选包

候选包 **Pasto-Windows-0.1.0-x64-Setup-source-accents-qa.exe** 大小 53,154,057 字节，SHA256 **67dc7cd8292c81dd4bfca76532336e15c14346ec6bdde680d4f5b7384b4f1d29**。应用和烟测交叉编译通过，481 项 Core 检查和本机 MCP 烟测通过，解包后 484 个文件逐项校验一致。6 组 AppKit 与 Windows 取色结果一致，AppKit 卡头参考图已归档。测试盘 `pasto-source-accents-tests.iso` 已解包核对。Windows 11 仍待系统许可确认，WPF 渲染截图及滚动中图标复用待桌面实测。[来源图标对照](../reports/windows/source-icons-2026-11-19.md#2026-11-26-卡头取色)

## 2026-11-26 下一页目标就绪候选包

候选包 **Pasto-Windows-0.1.0-x64-Setup-page-ready-qa.exe** 大小 53,157,934 字节，SHA256 **5f95ad7c0936be835985b4b63d27433149c794a9d821a56d9fc2ca4e8caf6cc4**。应用与烟测已交叉编译，481 项 Core 检查及本机 MCP 烟测通过，解包后 484 个文件逐项校验一致。测试盘 `pasto-page-ready-tests.iso` 已解包核对，包含本版、上一轮连续方向键跨页版及两版共用的桌面采样程序。Windows 11 仍待系统许可确认。新旧包的选区时延、可见帧和截图待采集。[下一页就绪测试口径](../reports/windows/panel-interaction-retest-2026-11-26.md#下一页的目标卡片就绪时间)

## 2026-11-26 连续方向键跨页候选包

候选包 **Pasto-Windows-0.1.0-x64-Setup-page-keyboard-qa.exe** 大小 53,150,982 字节，SHA256 **41103e22392285b2058b52a8f2baed4f3f86cffb90b453172ff997d8a924cbd2**。Windows 应用、烟测程序和 MCP 均已交叉编译，解包后 484 个文件逐项校验一致。481 项 Core 检查及本机 MCP 烟测通过。测试盘 `pasto-page-keyboard-tests.iso` 已解包核对，包含安装程序、上一轮末页候选包、跨页方向键、紧接 Enter 和空格的用例。Windows 11 待完成系统许可确认后采集界面截图和出帧时间。[跨页交互对照](../reports/windows/panel-interaction-retest-2026-11-26.md#连续按方向键跨页)

## 2026-11-26 键盘末页候选包

候选包 **Pasto-Windows-0.1.0-x64-Setup-tail-navigation-qa.exe** 大小 53,142,879 字节，SHA256 **d30b0afc1f0227d21078f49657698494bbb149dc530031fb57010ad2a48287d9**。五工程交叉编译无警告或错误，解包后 484 个文件逐项校验一致。481 项 Core 检查和 MCP 烟测通过。测试盘 `pasto-tail-navigation-tests.iso` 已校验，含单项末尾、连续 End 和 Enter、反向扩展及出帧采样。Windows 11 桌面仍待系统许可确认。[首尾导航对照](../reports/windows/panel-interaction-retest-2026-11-26.md#键盘跳转到首尾)

## 2026-11-26 保留期限启动候选包

候选包 **Pasto-Windows-0.1.0-x64-Setup-startup-retention-qa.exe** 大小 53,152,977 字节，SHA256 **e54d96c5372e3b09df5f56a259d5fe8a01de9161a1b6ba653222c9a20bf2626f**。五工程交叉编译无警告或错误，解包后 484 个文件逐项校验一致。454 项 Core 检查和 MCP 烟测通过。测试盘 `pasto-startup-retention-tests.iso` 已校验，含预设保留期限的首次唤起采样。Windows 11 桌面仍待系统许可确认，热键注册和首次可见卡片帧待实测。[Core 对照和 Windows 启动口径](../reports/windows/panel-render-2026-11-26.md#启用保留期限时的首次启动)

## 2026-11-26 细粒度滚轮与缩略图候选包

候选包 **Pasto-Windows-0.1.0-x64-Setup-fine-scroll-qa.exe** 大小 53,162,270 字节，SHA256 **9f967af93c1a0430f699921d50326c159e2cef39cac031a59a51ad5cf5735e3a**。五工程交叉编译无警告或错误，解包后 484 个文件逐项校验一致。449 项 Core 检查和 MCP 烟测通过。测试盘 `pasto-fine-scroll-tests.iso` 已校验，含纯文本及混合卡片滚动用例。Windows 11 桌面仍待系统许可确认，滚轮累计、缩略图共享及移动帧耗时待实测。[滚轮参考和测试口径](../reports/windows/panel-wheel-2026-11-26.md#细粒度滚轮和缩略图复用)

## 2026-11-26 连续复制刷新候选包

候选包 **Pasto-Windows-0.1.0-x64-Setup-capture-burst-qa.exe** 大小 53,146,726 字节，SHA256 **575605aaec855adfec56a72df164bf7807fb2315d5a3800b69aa7c4d27662eb7**。五工程交叉编译无警告或错误，解包后 484 个文件逐项校验一致。449 项 Core 检查和 MCP 烟测通过。测试盘 `pasto-capture-burst-tests.iso` 已校验。Windows 11 桌面仍待完成系统许可确认，新版浏览响应和截图待实测。[连续复制用例](../reports/windows/panel-response-2026-11-26.md#连续复制期间的浏览响应)

## 2026-11-26 隐私列表与快捷键录入候选包

候选包 **Pasto-Windows-0.1.0-x64-Setup-settings-controls-qa.exe** 大小 53,154,650 字节，SHA256 **7e1c0caf78d974c9c924ae5a0cbd82bed65f07cd4a84a1f8d650ee7fdca5b7e9**。五工程交叉编译无警告或错误，解包后 484 个文件逐项校验一致。449 项 Core 检查和 MCP 烟测通过。测试盘 `pasto-settings-controls-tests.iso` 已校验。Windows 11 桌面仍待通过系统许可确认后复验。[设置对照与测试边界](../reports/windows/settings-shortcuts-mcp-2026-11-23.md#2026-11-26-隐私与录入控件复测)

## 2026-11-26 卡片轮廓候选包

候选包 **Pasto-Windows-0.1.0-x64-Setup-selection-outline-qa.exe** 大小 53,136,306 字节，SHA256 **53b9f9d40757093f1937fba545385033f043be1c306fc43010a85a176039919b**。五工程交叉编译无警告或错误，解包后 484 个文件逐项校验一致。449 项 Core 检查和 MCP 烟测通过。测试盘 `pasto-selection-outline-tests.iso` 已校验。已采集 macOS 悬停和搜索焦点视图，Windows 11 桌面仍待通过系统许可确认后复验。[选区和圆角对照](../reports/windows/rounded-surfaces-2026-11-20.md#卡片连续圆角与悬停选区)

## 2026-11-26 紧凑图片、链接与文件候选包

候选包 **Pasto-Windows-0.1.0-x64-Setup-compact-media-qa.exe** 大小 53,139,451 字节，SHA256 **910d878f77ed4a485e6d3aeebd127de784e3fd102aeca96c7b5ec2bb5a122909**。五工程交叉编译无警告或错误，解包后 484 个文件逐项校验一致。449 项 Core 检查和 MCP 烟测通过。测试盘 `pasto-compact-media-tests.iso` 已校验，包含图片缩放、链接预览开关、文件预览的桌面用例及截图。Windows 11 虚拟机停在系统许可确认页，桌面用例待运行。[紧凑卡片对照](../reports/windows/panel-interaction-retest-2026-11-26.md#图片链接与文件的紧凑卡片)

## 2026-11-26 卡头时间候选包

候选包 **Pasto-Windows-0.1.0-x64-Setup-card-dates-qa.exe** 大小 53,142,999 字节，SHA256 **d5176d830459318afb7a3a0b6370a700e5eb5287e75b7e86f8809bb4ee716fe5**。五工程交叉编译无警告或错误，解包后 484 个文件逐项校验一致。449 项 Core 检查和 MCP 烟测通过。测试盘 `pasto-card-dates-tests.iso` 已校验，包含常规卡头、紧凑文本卡和仅分组时间的 Windows 烟测及截图用例。Windows 11 虚拟机停在系统许可确认页，候选包的桌面运行待验收。[卡头对照报告](../reports/windows/panel-interaction-retest-2026-11-26.md#卡头时间与紧凑文本卡)

## 2026-11-26 深处卡片定位候选包

候选包 **Pasto-Windows-0.1.0-x64-Setup-card-window-qa.exe** 大小 53,147,194 字节，SHA256 **60e8fc0a129daca4270444cbf9def35a9158a430a335248f8ebdfa893cf03c24**。五工程交叉编译无警告或错误，解包后 484 个文件逐项校验一致。432 项 Core 检查与 MCP 烟测通过。测试盘 `pasto-card-window-tests.iso` 已校验，包含深处定位、前后补页、快速粘贴编号及 Home 截图用例。Windows 桌面待运行。[定位和数据层测量](../reports/windows/panel-interaction-retest-2026-11-26.md#定位卡片所在列表)

## 2026-11-26 搜索排序候选包

候选包 **Pasto-Windows-0.1.0-x64-Setup-search-order-qa.exe** 大小 53,141,787 字节，SHA256 **a85b0cb899686085604094ce9409914333913e12c03302c0ac7ff91cf1396590**。五工程交叉编译无警告或错误，解包后 484 个文件逐项校验一致。431 项 Core 检查与 MCP 烟测通过。测试盘 `pasto-search-order-tests.iso` 已校验，包含四条混合结果与仅分组排序的验证和截图用例。Windows 桌面验收待执行。[排序对照报告](../reports/windows/panel-interaction-retest-2026-11-26.md#搜索结果排序)

## 2026-11-26 组合筛选候选包

候选包 **Pasto-Windows-0.1.0-x64-Setup-filter-browser-qa.exe** 大小 53,134,684 字节，SHA256 **2ac01116159f66ff1b4fb87ffd36d059d3c3978e7ad5a44844e94cae3b65d9bb**。五工程交叉编译无警告或错误，解包后 484 个文件逐项校验一致。399 项 Core 检查与 MCP 烟测通过。测试盘 `pasto-filter-browser-tests.iso` 已校验，包含键盘应用、组合筛选、分组筛选、返回输入焦点和截图用例。Windows 桌面验收待运行。[组合筛选对照](../reports/windows/panel-interaction-retest-2026-11-26.md#搜索组合筛选)

## 2026-11-26 打开所选卡片候选包

候选包 **Pasto-Windows-0.1.0-x64-Setup-open-cards-qa.exe** 大小 53,144,008 字节，SHA256 **96f129899a607eaea5187501ab1fff43835d7c60ce9af025da68077910e825df**。五工程交叉编译无警告或错误，解包后 484 个文件逐项校验一致。368 项 Core 检查与 MCP 烟测通过。测试盘 `pasto-open-cards-tests.iso` 已校验，包含 Ctrl+O 用例、选区截图与分派计时。Windows 实际打开结果和端到端延迟待桌面验证。[打开选区对照报告](../reports/windows/panel-interaction-retest-2026-11-26.md#从选区打开链接和文件)

## 2026-11-26 搜索工具栏动画候选包

候选包 **Pasto-Windows-0.1.0-x64-Setup-search-motion-qa.exe** 大小 53,120,003 字节，SHA256 **a7974ebd824115f14d87e8c97562ed006fcfe495e65afa1c1ed8a135d06c390b**。五工程交叉编译无警告或错误，解包后 484 个文件逐项校验一致。366 项 Core 检查与 MCP 烟测通过。测试盘 `pasto-search-motion-tests.iso` 包含动画双向中间帧和过渡期间输入焦点、清空查询的用例。Windows 实测待执行。[搜索工具栏过渡报告](../reports/windows/panel-interaction-retest-2026-11-26.md#搜索工具栏过渡动画)

## 2026-11-26 搜索工具栏候选包

候选包 **Pasto-Windows-0.1.0-x64-Setup-search-tabs-qa.exe** 大小 53,124,958 字节，SHA256 **220bece0bfe49597ff89a57641200a3128553be3398e19824faaf6691124fcd9**。五工程交叉编译无警告或错误，解包后 484 个文件逐项校验一致。366 项 Core 检查与 MCP 烟测通过。测试盘 `pasto-search-tabs-tests.iso` 已校验，包含 Ctrl+F 展开、紧凑分组点击、返回剪贴板和 Ctrl+G 后保留空搜索框的测试。Windows 出帧时间与桌面截图待采集。[搜索工具栏报告](../reports/windows/panel-interaction-retest-2026-11-26.md#搜索工具栏与紧凑标签)

## 2026-11-26 卡片定位候选包

候选包 **Pasto-Windows-0.1.0-x64-Setup-card-location-qa.exe** 大小 53,133,437 字节，SHA256 **1625f548eddc7183d5581e2bdf501544c1bb79dfda90d23e1733179be3e89761**。五工程交叉编译无警告或错误，解包后 484 个文件逐项校验一致。366 项 Core 检查与 MCP 烟测通过。独立测试盘 `pasto-card-location-tests.iso` 已校验，包含 Ctrl+G 跨页定位前后截图与出帧计时用例。Windows 桌面待运行。[卡片定位对照](../reports/windows/panel-interaction-retest-2026-11-26.md#定位卡片所在列表)

## 2026-11-26 卡片标题与副本候选包

候选包 **Pasto-Windows-0.1.0-x64-Setup-card-metadata-qa.exe** 大小 53,122,739 字节，SHA256 **c984d58f32748f27d1c4ad911e4e1c99d3297c93527b33bcd01b21c68c53b2e4**。五工程交叉编译无警告或错误，解包后 484 个文件逐项校验一致。336 项 Core 检查与 MCP 烟测通过。独立测试盘 `pasto-card-metadata-tests.iso` 已校验，包含重命名、取消、建副本、原内容回贴及截图用例。Windows 桌面待运行。[卡片重命名与副本对照](../reports/windows/panel-interaction-retest-2026-11-26.md#卡片重命名与副本)

## 2026-11-26 卡片删除候选包

候选包 **Pasto-Windows-0.1.0-x64-Setup-card-deletion-qa.exe** 大小 53,110,615 字节，SHA256 **d14fc1e3209d464dc8aab4cb0212b4d55e42ed07278debfe9e7eb3f55e9a083c**。五工程交叉编译无警告或错误，解包后 484 个文件逐项校验一致，329 项 Core 检查与 MCP 烟测通过。独立测试盘 `pasto-card-deletion-tests.iso` 可用于右键删除、按键确认、取消、邻选截图和出帧计时。Windows 桌面待运行。[卡片删除对照](../reports/windows/panel-interaction-retest-2026-11-26.md#卡片删除与选区恢复)

## 2026-11-26 颜色编辑候选包

候选包 **Pasto-Windows-0.1.0-x64-Setup-color-edit-qa.exe** 大小 53,127,432 字节，SHA256 **240197a10b8bc917bbc12f4a3f203bda510fa88a72b6a6d1dd8877b4733a9e38**。五工程交叉编译无警告或错误，解包后 484 个文件逐项校验一致。298 项 Core 检查和 MCP 烟测通过。独立测试盘 `pasto-color-edit-tests.iso` 通过完整性检查，包含调色、保存、取消、回贴和色轮点击到 WPF 出帧的用例。Windows 桌面待运行。[颜色编辑对照](../reports/windows/panel-interaction-retest-2026-11-26.md#颜色编辑)

## 2026-11-26 颜色卡片候选包

候选包 **Pasto-Windows-0.1.0-x64-Setup-color-cards-qa.exe** 大小 53,119,943 字节，SHA256 **1ae764b61a0ef38d7cd360ef70e302156cfd34bc9a2f1f2d5de84936a94876d5**。五工程交叉编译无警告或错误，解包后 484 个文件逐项校验一致。292 项 Core 检查和 MCP 烟测通过。测试盘 `pasto-color-cards-tests.iso` 通过完整性校验，含色块、预览和类型筛选截图用例。macOS 的三个原生参考状态已采集，Windows 桌面执行待测。[颜色卡片对照](../reports/windows/panel-interaction-retest-2026-11-26.md#颜色卡片预览与回贴)

## 2026-11-26 滚动中打开预览候选包

候选包 **Pasto-Windows-0.1.0-x64-Setup-preview-request-qa.exe** 大小 53,108,150 字节，SHA256 **29957c30bc1c60312fcdc3459239aa67e36279553c1d09f56f71d68e898068b4**。五工程交叉编译无警告或错误，解包后 484 个文件逐项校验一致。Core 二进制与已通过 279 项检查的候选一致，MCP 协议烟测通过。测试盘 `pasto-preview-request-tests.iso` 通过完整性校验，含系统按键打开预览、快速换卡取消及两种状态的截图用例。macOS 原生预览内容图已采集，Windows 桌面烟测待执行。[滚动中预览对照](../reports/windows/panel-interaction-retest-2026-11-26.md#滚动中打开与取消预览)

## 2026-11-26 卡片滚动与预览候选包

候选包 **Pasto-Windows-0.1.0-x64-Setup-card-reveal-qa.exe** 大小 53,104,513 字节，SHA256 **b474a6dfaa678278f148c08fea082bd1ce195f8663bdd33df4d65478f7810082**。五工程交叉编译无警告或错误，484 个安装文件逐项校验一致。Core 和 MCP 二进制与通过 279 项 Core 检查及 MCP 烟测的上一候选一致。独立测试盘 `pasto-card-reveal-tests.iso` 含物理方向键、预览锚点、首个滚动帧及截图测试。Windows 桌面执行待测。[键盘滚动对照](../reports/windows/panel-interaction-retest-2026-11-26.md#键盘滚动与卡片预览)

## 2026-11-26 键盘跨页候选包

候选包 **Pasto-Windows-0.1.0-x64-Setup-keyboard-boundary-qa.exe** 大小 53,100,987 字节，SHA256 **2efe10957a41e55db248517a5f7afb897c9ba0998acc94876cf315c05c9e0315**。五工程交叉编译通过，484 个安装文件逐项校验一致，279 项 Core 检查及 MCP 烟测通过。Apple 芯片 macOS 上，一万条匹配记录的完整摘要读取 P95 为 23.11 毫秒。测试盘 `pasto-keyboard-boundary-tests.iso` 准备了物理键位、反向复制顺序、首帧时间和截图用例。Windows 桌面运行待测。[键盘跨页对照](../reports/windows/panel-interaction-retest-2026-11-26.md#键盘跳转到首尾)

## 2026-11-26 跨页选区候选包

候选包 **Pasto-Windows-0.1.0-x64-Setup-cross-page-selection-qa.exe** 大小 53,099,698 字节，SHA256 **95082530bbbd6bc4b1574ea499021696a64780a3ff567d3472322dc0b249072b**。五工程交叉编译无警告或错误，253 项 Core 检查及 MCP 烟测通过。安装包 484 个文件逐项校验一致，独立测试盘 `pasto-cross-page-selection-tests.iso` 含测试包、基线、跨页回贴和定位截图用例。Windows 桌面的输入、出帧及分组键盘切换等待实测。[跨页选区对照](../reports/windows/panel-interaction-retest-2026-11-26.md#跨页保留与完整集合重置)

## 2026-11-26 搜索选区候选包

候选包 **Pasto-Windows-0.1.0-x64-Setup-search-selection-qa.exe** 大小 53,089,404 字节，SHA256 **9974cccaa007a5302e3724ef2b3d8e7d67ae6d4d16eb38e35705b96d16cc7ba9**。五工程交叉编译无警告或错误，Core 二进制与通过 201 项回归的基线一致。解包后核对 484 个文件及测试盘 `pasto-search-selection-tests.iso`。macOS 原生用例核对了搜索选区保留、空选区不触发回贴及结果重新出现，补充两张选区截图。Windows 对应场景、跨页查询和端到端截图待桌面实测。[搜索选区对照](../reports/windows/panel-interaction-retest-2026-11-26.md#反向多选分组排序与搜索参考图)

## 2026-11-26 搜索空态与失焦颜色候选包

候选包 **Pasto-Windows-0.1.0-x64-Setup-search-palette-qa.exe** 大小 53,085,721 字节，SHA256 **262d87a302f62f7d89642dc39066cb59aca87750d58976b2f210a73641883625**。五工程交叉编译无警告或错误，解包后 484 个文件逐项校验一致。Core 二进制与通过 201 项回归和 MCP 烟测的上一包一致。独立测试盘 `pasto-search-palette-tests.iso` 通过校验，含搜索提示、失焦选框和同内容分组拖放的截图用例。Windows 新截图待桌面执行。[搜索配色](../reports/windows/rounded-surfaces-2026-11-20.md#搜索空态与失焦选框)

## 2026-11-26 启动维护候选包

候选包 **Pasto-Windows-0.1.0-x64-Setup-startup-maintenance-qa.exe** 大小 53,095,982 字节，SHA256 **b9671ce9c63fc3835f6acdecdfc4d88f259b91a732879e79a6eb452dcac8ab74**。五工程交叉编译无警告或错误。201 项 Core 回归和 MCP stdio 烟测通过，解包后 484 个文件逐项校验一致。已检查独立测试盘 `pasto-startup-maintenance-tests.iso`，含前一版本、新版和同一份带遗留文件的启动测试程序。Windows 热键至出帧与桌面截图待采集。[启动性能对照](../reports/windows/panel-render-2026-11-26.md#启动维护与首屏)

## 2026-11-26 跨应用拖放候选包

候选包 **Pasto-Windows-0.1.0-x64-Setup-external-drag-qa.exe** 大小 53,088,769 字节，SHA256 **dcb0718d4241d6d258156e0bcacdcdf17529ffb57cd058ebd20abf3fbc7ccda7**。五工程交叉编译无警告或错误，199 项 Core 回归和 MCP stdio 烟测通过，解包后 484 个文件 SHA256 与发布目录逐项一致。一万条合成数据的 Core 查询在 Apple 芯片 macOS 上测得 P95 5.07 毫秒。独立测试盘 `pasto-external-drag-tests.iso` 已校验，含跨进程接收、计时与截图用例。Windows 实际拖放、双端截图和耗时待测。[跨应用拖放对照](../reports/windows/panel-interaction-retest-2026-11-26.md#跨应用拖放)

## 2026-11-26 分组内卡片排序候选包

候选包 **Pasto-Windows-0.1.0-x64-Setup-group-card-order-qa.exe** 大小 53,094,967 字节，SHA256 **2792f2fcf2f98b0ca6a9237dde742aae98ba06961381966ab9f128eb9766e015**。五工程交叉编译无警告或错误，197 项 Core 回归及 MCP stdio 烟测通过，解包后 484 个文件与发布目录逐项一致。独立测试盘 `pasto-group-card-order-tests.iso` 已校验，含前后半区落点和选区截图用例。Windows 桌面运行、两端截图和端到端延迟待测。[落点与数据测量](../reports/windows/panel-interaction-retest-2026-11-26.md#分组内卡片排序)

## 2026-11-26 主面板多选候选包

候选包 **Pasto-Windows-0.1.0-x64-Setup-multi-select-qa.exe** 大小 53,082,850 字节，SHA256 **7c8a188eeb6dc4225b6c82561d413cc45e13858d5004a4c573833acc122f7aac**。五工程交叉编译无警告或错误，Core 回归 191 项及 MCP stdio 烟测通过。解包后 484 个文件的 SHA256 与发布目录逐项一致。独立测试盘 `pasto-multi-select-tests.iso` 通过归档校验，含候选包、上一版和系统烟测。Windows 端回贴、截图与实际响应时间待测。[多选源码和对照](../reports/windows/panel-interaction-retest-2026-11-26.md#主面板多选与批量操作)

## 2026-11-26 拖动缩略图与标签边缘滚动候选包

候选包 **Pasto-Windows-0.1.0-x64-Setup-tab-feedback-qa.exe** 大小 53,096,465 字节，SHA256 **1c4753d76a5d08593979360813b671217126a52187451e7381c525ba2f897824**。五工程交叉编译无警告或错误，解包后 484 个文件逐项校验一致。Core 和 MCP 与通过 187 项 Core 回归及 MCP 协议烟测的版本相同。测试盘含标签与卡片拖动缩略图、长标签区边缘停留、Esc 取消及释放窗口用例。Windows 鼠标实测、帧率和双端截图待采集。[拖动对照](../reports/windows/panel-interaction-retest-2026-11-26.md#标签和卡片拖放)

## 2026-11-26 标签和卡片拖放候选包

候选包 **Pasto-Windows-0.1.0-x64-Setup-tab-drag-qa.exe** 大小 53,080,904 字节，SHA256 **a680ed8655a2c802caf19cf20222f30b98b5536aec612f42dbf1e7e51d880a26**。五工程交叉编译无警告或错误，Core 共 187 项通过，MCP 标准输入输出协议烟测通过，解包后 484 个文件逐项校验一致。Windows 主程序、烟测和 MCP 发布目录使用同一份 Core。测试盘含两版安装程序，以及真实鼠标落点、排序后键盘切换和卡片拖入／拖回的用例。Windows 交互运行和截图待采集。[拖放对照](../reports/windows/panel-interaction-retest-2026-11-26.md#标签和卡片拖放)

## 2026-11-26 主面板底色与顶部调整候选包

候选包 **Pasto-Windows-0.1.0-x64-Setup-panel-size-qa.exe** 大小 53,077,294 字节，SHA256 **72b34e2069513322f6beb15d73d270feed20fd43c30824ebe7cefc37562cfc1a**。五工程交叉编译无警告或错误，解包后 484 个文件逐项校验一致。Core 与通过 178 项回归的版本二进制一致。测试盘含真实鼠标拖动、底边和选中项检查、保存高度及复位截图。新版同背景截图与 Windows 拖动性能待验证。[像素和尺寸对照](../reports/windows/rounded-surfaces-2026-11-20.md#2026-11-26-底色采样与高度调整)

## 2026-11-26 Stack 预览与队列动画候选包

候选包 **Pasto-Windows-0.1.0-x64-Setup-stack-preview-qa.exe** 大小 53,080,354 字节，SHA256 **c8d94b9c1bbb22a3568486b12bc7e12fe1a849e85f8a9a467a18ba67181748be**。五工程交叉编译无警告或错误，解包后 484 个文件逐项校验一致。独立测试盘包含真实鼠标打开行预览、同记录窗口复用、入栈中间帧和队列回贴的用例。Windows 端实测及双端截图待采集。[Stack 对照](../reports/windows/panel-interaction-retest-2026-11-26.md#pasto-stack)

## 2026-11-26 Stack 键盘粘贴候选包

候选包 **Pasto-Windows-0.1.0-x64-Setup-stack-shortcut-qa.exe** 大小 53,076,249 字节，SHA256 **520be568ac7c599c87f6508b2f8e3323817ecb041f13b377857c089abd968590**。五工程交叉编译无警告或错误，解包后 484 个文件逐项校验一致。测试盘含两版安装程序和独立进程的 Ctrl+V 队列、按住 Ctrl、原输入焦点和普通粘贴用例。新版 Windows 运行结果和截图待采集。[Stack 对照](../reports/windows/panel-interaction-retest-2026-11-26.md#pasto-stack)

## 2026-11-26 Stack 浮层候选包

候选包 **Pasto-Windows-0.1.0-x64-Setup-stack-qa.exe** 大小 53,062,609 字节，SHA256 **431e607cd2ff3de33c85b49545cff543ae46e4f3c5bbb2887a8173f0be61cfbb**。五工程交叉编译无警告或错误，解包后 484 个文件逐项校验一致，Core 与通过 178 项回归的上一版二进制一致。测试盘包含两版安装程序、真实鼠标操作及浮层、队列、行菜单的截图用例，新版运行结果待 Windows 执行。[Stack 对齐](../reports/windows/panel-interaction-retest-2026-11-26.md#pasto-stack)

## 2026-11-26 首屏一次绑定与启动采样候选包

候选包 **Pasto-Windows-0.1.0-x64-Setup-startup-qa.exe** 大小 53,071,978 字节，SHA256 **a25660cd93f871c16edeeb120053d68aa066b584d46b9d7cdb7bbec4867f38b9**。五工程交叉编译无警告或错误，解包后 484 个文件逐项校验一致。Core 与通过 178 项回归的上一版二进制一致。独立测试盘已加入新版、上一版及使用生产控制器启动和真实热键的采样程序。窗口首次显示、截图及分段耗时待 Windows 执行。[首开采样对照](../reports/windows/panel-render-2026-11-26.md#首屏绑定与启动采样)

## 2026-11-26 卡片正文渲染候选包

候选包 **Pasto-Windows-0.1.0-x64-Setup-card-body-qa.exe** 大小 53,058,809 字节，SHA256 **5090b1cc98bd77060cb48c71cdacc62e8547e18aae745db4ea0bd6959b20af34**。五工程交叉编译无警告或错误，Core 178 项通过，解包后的 484 个文件逐项校验一致。候选版和动画基线的 Core、.NET 配置和关键 WPF 运行库一致。独立测试光盘包含两版安装程序和同一份采样程序，Windows 运行、截图和出帧耗时待验收。[卡片渲染与采样说明](../reports/windows/panel-wheel-2026-11-26.md#卡片按类型创建正文)

## 2026-11-26 面板反向滑入与滑出点击候选包

候选包 **Pasto-Windows-0.1.0-x64-Setup-animation-qa.exe** 大小 53,066,068 字节，SHA256 **5963de5c90a9927cdf77e6219f25602ccf9a66244448ad3ad2aa4251ec38a0da**。WPF 和 Windows 烟测工程交叉编译无警告或错误，解包后的 484 个文件逐项校验一致。Core 二进制与通过 178 项检查的标签交互候选包一致。独立测试光盘包含两版安装程序以及反向滑入、滑出时点击下方窗口的烟测。Windows 截图、功能复测和出帧耗时待验收。[面板动画对照](../reports/windows/panel-interaction-retest-2026-11-26.md#3-面板滑入滑出)

## 2026-11-26 标签交互候选包

候选包 **Pasto-Windows-0.1.0-x64-Setup-group-tabs-qa.exe** 大小 53,063,953 字节，SHA256 **cfca583ccaab0ad2a546d8c4205fd67d261c7c278ade54ea7d26a7d3612e5848**。五个工程交叉编译无警告或错误，178 项 Core 检查通过，解包后的 484 个文件逐项核对一致。测试镜像包含实际点击相邻标签提交名称、切换分组和焦点保持的烟测。Windows 运行、截图及出帧耗时待验收。[标签交互对照](../reports/windows/panel-interaction-retest-2026-11-26.md#1-新建标签与提交名称)

## 2026-11-26 回贴焦点候选包

候选包 **Pasto-Windows-0.1.0-x64-Setup-paste-focus-qa.exe** 大小 53,061,167 字节，SHA256 **871ec2df986a7f97f3a2581e6e7d86b2f49109243e4f438846b0d9b2df58ef53**。五个工程交叉编译无警告或错误，自包含发布目录和安装包内 484 个文件逐项校验一致。测试镜像包含改动前后的安装包与分段计时用例。Windows 双击回贴延迟和截图待实测。[焦点交接与测试范围](../reports/windows/panel-interaction-retest-2026-11-26.md#回贴焦点交接与分段计时)

## 2026-11-26 独立预览编辑候选包

候选包 **Pasto-Windows-0.1.0-x64-Setup-preview-editor-qa.exe** 大小 53,051,323 字节，SHA256 **9a4a2828a2148ff2dd1dbf507bf87ae79971d1402c1d25c674718afabc41354c**。五工程交叉编译无警告或错误，177 项 Core 回归通过，解包后的 484 个文件与发布目录逐项一致。测试光盘包含新版安装包和使用系统输入的编辑烟测。Windows 桌面运行、截图及响应时间待验收。[独立编辑对照](../reports/windows/panel-interaction-retest-2026-11-26.md#文本与链接的独立编辑窗口)

## 2026-11-26 富文本预览候选包

候选包 **Pasto-Windows-0.1.0-x64-Setup-rich-preview-qa.exe** 大小 53,043,346 字节，SHA256 **a766a4d8127275be042421859be213020dfb3cb058497d3a73a9f3fb3d61e9b5**。五个工程交叉编译无警告或错误，Core 168 项通过，解包后的 484 个文件逐项核对一致。测试光盘包含该候选包、RTF 样式与预览关闭焦点的烟测。Windows 实际出帧和双端截图待验收。[预览对照与本机数据层采样](../reports/windows/panel-interaction-retest-2026-11-26.md#预览标题栏富文本和大文本读取)

## 2026-11-26 卡片弹层预览候选包

候选安装程序 **Pasto-Windows-0.1.0-x64-Setup-preview-qa.exe** 大小 53,041,052 字节，SHA256 **5f799fc04659fdd93b1a720730438df8314a45a4e4ca05c1b3a25c523fb172e4**。五工程交叉编译无警告或错误，Core 166 项通过，解包后的 484 个文件逐项校验一致。测试光盘已更新候选包和链接、图片、文件预览的烟测。Windows 界面运行、双端截图和耗时待实测。[预览交互对照](../reports/windows/panel-interaction-retest-2026-11-26.md#卡片上方的预览)

## 2026-11-26 键盘复制与回贴候选包

候选安装程序 **Pasto-Windows-0.1.0-x64-Setup-keyboard-qa.exe** 大小 53,049,086 字节，SHA256 **fd7b9c603d950862a65f09b35a33a555414b1bd0168a4ecef401000d5ca68e33**。五工程交叉编译无警告或错误，解包后的 484 个文件与发布目录逐项一致。测试光盘已加入卡片快捷复制、搜索框 Ctrl+V，以及常规目标设为剪贴板时的 Enter 和 Ctrl+V 对照测试。Windows 运行和截图待补。[键盘交互对照](../reports/windows/panel-interaction-retest-2026-11-26.md#卡片键盘复制与回贴)

## 2026-11-26 卡片右键菜单与分页候选包

候选安装程序 **Pasto-Windows-0.1.0-x64-Setup-menu-qa.exe** 大小 53,045,685 字节，SHA256 **d6293265ecb550cb36d34d4e1f2fadc95f82e0c4af76858fb1d9cb7432d3b20c**。五工程交叉编译、166 项 Core 回归及 484 个解包文件校验通过。主程序和 MCP 发布使用相同的 Core 二进制。候选包与相应烟测已更新到本地虚拟机的测试光盘。Windows 运行和菜单截图待补。[右键菜单对照和数据层测试](../reports/windows/panel-interaction-retest-2026-11-26.md#卡片右键菜单)

## 2026-11-26 双击纯文本回贴候选包

候选安装程序 **Pasto-Windows-0.1.0-x64-Setup-mouse-qa.exe** 大小 53,047,834 字节，SHA256 **f3811b2c709ab30e80de53f52b1b7771f14a750c3f09ee23d839b7b60ad2f017**。五工程交叉编译通过。解包后的 484 个文件与自包含发布目录逐项一致。独立进程的 RTF 保留／去除测试、原焦点回贴和截图待 Windows 运行。[鼠标交互对照](../reports/windows/panel-interaction-retest-2026-11-26.md#按住修饰键双击以纯文本回贴)

## 2026-11-26 卡片区直接键入候选包

候选安装程序 **Pasto-Windows-0.1.0-x64-Setup-search-qa.exe** 大小 53,051,784 字节，SHA256 **f45e70a8431a6ac29b655fbb4d74ef3c52378c4a851791586782aef6e2183bec**。五工程交叉编译通过，安装包解包后与自包含发布目录 484 个文件逐项一致。候选包和相应烟测已写入本地虚拟机的测试光盘。界面与性能数据待 Windows 运行。[直接键入对照](../reports/windows/panel-interaction-retest-2026-11-26.md#从卡片直接键入搜索)

## 2026-11-26 四项交互候选包

候选安装程序 **Pasto-Windows-0.1.0-x64-Setup-interaction-qa.exe** 通过五工程编译、164 项 Core 回归和 484 个文件解包校验。云桌面在下载后断开，未采得此包的 Windows 安装、界面烟测和性能结果。[四项交互截图对照及证据范围](../reports/windows/panel-interaction-retest-2026-11-26.md)

## 2026-11-26 滚轮、翻页与分组响应

安装程序 `dist/Pasto-Windows-0.1.0-x64-Setup.exe` 为 53,043,991 字节，SHA256 `55e50eacc01f685c28723bbac13145196747b238766722c93c4aecf3ba181603`。五工程编译通过，Core 164 项通过，解包后与自包含目录 484 个文件逐项匹配。Windows Server 2025 上通过安装、卸载、MCP 保存和读取、98 项界面烟测和记事本原光标回贴。同机测试中列表收到分组数据的 P95 为 38.89 → 21.89 毫秒，卡片准备帧 P95 为 68.09 → 68.48 毫秒，滚动移动帧 P95 为 46.29 → 45.70 毫秒。首开和滚动尚未达标。[滚轮、翻页与分组对照](../reports/windows/panel-wheel-2026-11-26.md)

## 2026-11-26 首次布局和卡片预览

安装程序 `dist/Pasto-Windows-0.1.0-x64-Setup.exe` 为 53,033,877 字节，SHA256 `24d4f21b6dabf1968d25a650b6ca5849e0a12694ba652725910d3a1e5b46e304`。五工程编译通过，Core 161 项通过，NSIS 解包后与自包含目录 484 个文件逐项匹配。Windows Server 2025 上通过安装、启动、运行保护、卸载、MCP 读写、93 项烟测和记事本原光标双击回贴。同机定速测试首开为 152.00 → 110.14 毫秒，滚动 P95 为 48.66 → 45.93 毫秒。其他路径及验收边界见下方报告。[首屏和卡片渲染报告](../reports/windows/panel-render-2026-11-26.md)

## 2026-11-26 首屏、分组和搜索响应复测

安装程序 `dist/Pasto-Windows-0.1.0-x64-Setup.exe` 为 53,032,766 字节，SHA256 为 `b2aba6298a2229e73105636bf5819df345273068964f5b045658aeafab260c87`。五工程编译通过，Core 回归 160 项通过，484 个文件与解包结果逐项匹配。Windows Server 2025 Standard（10.0.26100 x64）通过安装、MCP 数据读写、卸载和 87 项烟测。记事本实测双击时贴回原光标且只插入一次。12 张取证图已核查。同一安装包在一万条记录的远程软件渲染环境中，常驻唤起 P95 57.69 毫秒，搜索 P95 26.45 毫秒，切换分组到卡片 P95 68.68 毫秒。首次打开 420.09 毫秒，滚动帧间隔 P95 63.83 毫秒，仍待优化。Windows 10／11 待验收。[截图、日志和响应测量](../reports/windows/panel-response-2026-11-26.md)

## 2026-11-23 行内分组、标签切换、面板动画和双击回贴

当轮安装程序 `dist/Pasto-Windows-0.1.0-x64-Setup.exe` 为 53,032,192 字节，SHA256 为 `b4048bd7819d5ebb7cff8c41c2376816c08e640bfdd27c74ecd519092441922f`。五个工程构建通过，0 个警告、0 个错误。Core 回归 160 项通过，NSIS 解包后 484 个文件与自包含发布目录逐项匹配。AppOnFly 在回传测试结果时断开并限制新建试用会话。本轮 Windows 实机安装、四项界面交互和对照截图待复验。[主面板交互对照](../reports/windows/panel-interactions-2026-11-23.md)

## 2026-11-23 隐私、可录入快捷键和 MCP

最终安装程序 `dist/Pasto-Windows-0.1.0-x64-Setup.exe` 为 53,025,536 字节，SHA256 为 `832c58b042a63040ca3f43f6f1e466e354ef5dd7eb8e148f7d80a7689a885552`。五个工程构建通过，Core 回归 160 项通过。NSIS 解包后 484 个文件与自包含发布目录逐项匹配。Windows Server 2025 Standard（10.0.26100 x64）通过安装、MCP 数据读写、卸载和 76 项烟测。已验证实际改键唤起、Stack、分组切换、修饰键和设置配置弹层。Win10／11 客户端及具体 AI 客户端接入仍待实测。[对照截图和日志](../reports/windows/settings-shortcuts-mcp-2026-11-23.md)

## 2026-11-23 基础设置页（上一轮）

安装程序 `dist/Pasto-Windows-0.1.0-x64-Setup.exe` 为 52,955,481 字节，SHA256 为 `34d511553d9e71377ca0b03a6d1ff020dd439b8de4b2f7a7811b97d244c2cace`。四个工程构建通过，Core 回归 160 项通过。NSIS 解包后，480 个文件与自包含发布目录逐项哈希一致。Windows Server 2025 Standard（10.0.26100 x64）通过安装、启动、运行保护、卸载及 57 项烟测，包含实际输入 Ctrl+, 和设置交互。Windows 10／11 客户端和实际登录启动仍待复测。[设置页对照和测试日志](../reports/windows/settings-parity-2026-11-23.md)

## 2026-11-20 圆角背景与状态复测

该轮安装程序为 `dist/Pasto-Windows-0.1.0-x64-Setup.exe`，52,900,778 字节，SHA256 `f5672dda4d4e78c059c7fe7afbd25c602cfa2f77844c751699c9cb7e0aa60ce4`。Windows Server 2025 上安装、启动、卸载及 44 项烟测通过。实拍覆盖剪贴板胶囊、按钮悬停及按下、搜索焦点、分组编辑、卡片、菜单、托盘与删除确认。480 个安装文件与自包含目录逐项核对一致。见[圆角背景对照报告](../reports/windows/rounded-surfaces-2026-11-20.md)。

## 2026-11-19 来源应用图标复测（上一轮）

当时的安装程序为 `dist/Pasto-Windows-0.1.0-x64-Setup.exe`，52,910,139 字节，SHA256 `751bf9ded874134c8686c9a41c3573adcc49c1d62c3081dcf6239e55132b6a00`。NSIS 解包后 480 个文件与自包含发布目录逐项一致。Windows Server 2025 上通过安装、卸载和 36 项烟测，并实际从 Edge、资源管理器和记事本复制，确认三张卡片显示对应来源图标。见[来源图标复测报告](../reports/windows/source-icons-2026-11-19.md)。

## 2026-11-19 四处面板控件修正（上一轮）

当时的安装程序为 `dist/Pasto-Windows-0.1.0-x64-Setup.exe`，52,919,138 字节，SHA256 `ea522e08fbed37f54dd300caec83cd16c3261806ea0ae24dbba2faff1ffdebfb`。NSIS 解包后 480 个文件与自包含目录逐项哈希一致。Windows Server 2025 Standard 上通过安装、启动、运行保护、卸载和 34 项烟测。Core 155 项通过。来源应用图标、搜索条和清除筛选、分组标签及右键调色均已采图。已安装版使用记事本真实复制、重启并恢复来源图标，鼠标点选分组颜色后圆点和卡头同步更新。见[四处界面修复对照](../reports/windows/panel-controls-alignment-2026-11-19.md)。

## 2026-11-19 分组与半透明灰底复测（上一轮）

当时的安装程序为 `dist/Pasto-Windows-0.1.0-x64-Setup.exe`，52,928,872 字节，SHA256 `4eda04b4275090d9e7c2b2c78431b1954b65120bcc90cc39f4cbdfeae7a31b1d`。Core 通过 151 项检查，NSIS 解包后 480 个文件与自包含发布目录的 SHA256 逐项一致。Windows Server 2025 Standard（10.0.26100 / AMD64）已通过安装、启动、运行保护、卸载和 27 项烟测，并手动验证加号建组、分组重命名、卡片归类及记事本粘贴。19 组双端截图及未取证项见 [逐项交互截图报告](../reports/windows/interaction-matrix-2026-11-19.md)。Windows 10、Windows 11 客户端验收待执行。

## 2026-11-19 主面板对齐复核（修复前）

当时的安装程序为 `dist/Pasto-Windows-0.1.0-x64-Setup.exe`，52,929,981 字节，SHA256 `4722ff601f9340251b9afd61c03b226d992538d50557f89dfa89400360f26885`。四工程构建和 146 项 Core 检查通过，NSIS 解包后 480 个文件与自包含目录一致。该包在 AppOnFly 的 Windows Server 2025 Standard（10.0.26100 / AMD64）通过安装／卸载和 23 项系统及界面烟测，另手动验证了 Shift+Alt+V 及向记事本粘贴。实际截图与验证范围见 [样式与交互复核报告](../reports/windows/parity-test-2026-11-19.md)。

## 2026-11-18 快捷键、样式和安装程序

开发主机为 Apple 芯片 Mac、macOS 26.2，工具为 .NET SDK 10.0.404、PowerShell 7.7.0、NSIS 3.13。Windows 版本仍为独立开发版 0.1.0，macOS 正式版版本号保持不变。

| 验证项 | 结果 | 范围 |
| --- | --- | --- |
| Core 隔离回归 | 通过，146 项检查 | 合成数据、临时目录；一万条记录的 125 次混合查询 P95 5.75 ms，最大 11.45 ms，仅仓库微基准 |
| 四工程解决方案编译 | 通过，0 警告、0 错误 | Core、WPF 主程序、Core 测试、Windows 烟测；最终 XAML 在自包含发布时再次编译通过 |
| 自包含发布与依赖检查 | 通过 | 480 个文件、174.16 MiB；应用、SQLite、CLR 和 WPF 原生库均为 x64，包含两项 .NET 运行时 |
| NSIS 安装程序构建 | 通过 | 包含运行时、应用图标、当前用户安装、桌面与开始菜单入口、卸载入口、运行中安装保护；安装引导为 NSIS 标准 x86 PE，应用及依赖为 x64 |
| 安装包内容完整性 | 通过 | 7-Zip 解包后逐文件核对 480 个发布文件的 SHA256，外部校验文件与安装包一致 |
| PowerShell 脚本语法 | 通过 | 发布与安装/卸载烟测脚本的 PowerShell 解析 |
| 官网资源、链接与 i18n | 通过 | 52 个链接、19 项 i18n 检查、153 个中英文键 |
| 既有正式版下载与 macOS 打包契约 | 通过 | 下载同步 7 项、打包契约 4 项 |
| OpenSpec 严格校验 | 通过 | add-windows-desktop |
| Windows 快捷键与界面烟测 | pending | 已加入 Shift+Alt+V 合成输入、搜索展开/退出、三种状态截图；本机不能运行 Windows WPF |
| Windows 安装与卸载烟测 | pending | 已配置安装后启动、运行中阻止安装/卸载、快捷方式、卸载、历史与非程序文件保留检查；尚未执行 |
| Win10、Win11 与视觉验收 | pending | 快捷键、实际显示、中文输入法、第三方应用粘贴、DPI、多屏和性能仍需对应系统实测 |

安装程序：`dist/Pasto-Windows-0.1.0-x64-Setup.exe`，大小 52,923,670 字节（50.47 MiB）。校验文件：`dist/Pasto-Windows-0.1.0-x64-Setup.exe.sha256`。

```text
SHA256 45f775249542698a0565abfd30d935243450e1196544f14a011b93dad3d31df1
```

主样式依据 `website/assets/pasto-panel.png` 和 macOS `PanelViews.swift` / `OriginalPanelToolbar.swift` 实现：底部圆角面板、居中工具栏、按需展开搜索、232 点方卡、48 点彩色标题、内容页脚、蓝色选中框及细滚动条。Windows 字体采用 Segoe UI / Microsoft YaHei UI，来源标识暂用名称首字，未声明图标、系统玻璃效果或逐像素一致。

发布脚本的默认输出已改为安装程序加自包含目录；仅需目录时使用 `-DirectoryOnly`。修复了新 SDK 下自包含发布需要在锁定还原阶段传入 `SelfContained=true` 的问题。现有 GitHub 工作流已配置安装程序构建、Windows 烟测及产物上传，本轮未推送或触发远程工作流。

复现命令和 Windows 烟测影响见 [README](README.md)。当前安装程序未做 Windows 代码签名。

---

# 2026-11-10 首轮实现记录

日期为 2026-11-10。开发主机为 Apple 芯片 Mac、macOS 26.2，使用 .NET SDK 10.0.403。

## 本轮结果

| 验证项 | 结果 | 范围 |
| --- | --- | --- |
| Core 隔离回归 | 通过，146 项检查 | 格式完整恢复、顺序无关去重、重复提升、中文/英文/标点/Unicode 搜索、分页、取消、重启、孤立内容清理 |
| 一万条合成数据查询 | P95 7.32 ms，最大 14.30 ms | 125 次混合查询，仅 Core 仓库调用 |
| 四工程解决方案编译 | 通过，0 警告、0 错误 | Core、WPF 主程序、Core 测试、Windows 烟测工程 |
| 锁定依赖还原 | 通过 | 四个 packages.lock.json，Microsoft.Data.Sqlite 固定为 10.0.14 |
| PowerShell 发布脚本 | 通过 | macOS 使用 PowerShell 7.6.9 执行 publish.ps1 -SkipTests，交叉编译 win-x64 |
| 自包含目录 | 通过 | 480 个文件，共 173.44 MiB，包含 .NET 桌面运行时与 SQLite 原生库 |
| 原生依赖架构 | 通过 | Pasto.exe、e_sqlite3.dll、coreclr.dll、PresentationNative_cor3.dll、wpfgfx_cor3.dll 均为 PE x64 |
| 官网资源和链接 | 通过 | 52 个链接检查 |
| 官网 i18n | 通过 | 19 项检查，153 个中英文翻译键 |
| 正式版下载同步测试 | 通过 | 7 项既有测试 |
| macOS 打包契约测试 | 通过 | 4 项既有测试 |
| OpenSpec 严格校验 | 通过 | add-windows-desktop 规格与任务 |
| Windows 系统烟测执行 | pending | 需要可运行 WPF 的独立 Windows 会话 |
| Windows 10 22H2 x64 验收 | pending | 核心交互、第三方应用粘贴、DPI、多屏、睡眠与远程桌面 |
| Windows 11 x64 验收 | pending | 核心交互、第三方应用粘贴、DPI、多屏、睡眠与远程桌面 |
| Windows 端到端性能 | pending | 唤起、输入到结果显示、滚动长帧、空闲 CPU、缓存与工作集 |

## 复现命令

在 `windows` 目录执行数据测试与解决方案编译。

```sh
dotnet run --project tests/Pasto.Core.Tests -c Release
dotnet build Pasto.slnx -c Release -p:RestoreLockedMode=true
```

在 PowerShell 中执行发布，随后校验实际目录。

```powershell
./scripts/publish.ps1 -SkipTests
python scripts/verify-publish.py dist/win-x64
```

Windows 系统烟测命令及其剪贴板影响见 `README.md`。CI 在 Windows Server 2022 执行该烟测，其结果在工作流实际运行后记录。双系统测试按计划书矩阵独立验收。

## 已知边界

本轮交付为 Windows 0.1.0 核心开发版源码和可供实测的自包含产物。Windows 10 最低版本暂定 22H2 x64。分组、Stack、多选、编辑、OCR、迁移、同步、MCP、自定义快捷键、开机启动和应用内更新按后续阶段移植。标准剪贴板格式之外的应用私有格式需要单独验证。纯富文本缺少纯文本表示时使用通用摘要。

默认操作界面采用简体中文。首次启动、托盘和 Windows Shell 交互、前台激活策略、管理员窗口输入限制、中文输入法与渲染效果都需要 Windows 运行验证。当前发布产物采用普通背景，Windows 系统特效和代码签名随对应交付阶段验证。

## 本地产物

目录为 `dist/win-x64`，便携测试压缩包为 `dist/Pasto-Windows-0.1.0-dev-x64.zip`，校验文件为同名 `.sha256`。解压整个目录后运行 `Pasto.exe`，运行时随目录分发。
