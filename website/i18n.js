// Local translations only; no network requests or external translation service.
(() => {
  const messages = {
  "zh-CN": {
    "meta.title": "Pasto — 复制过的，都值得留住。",
    "meta.description": "Pasto，免费开源的 Mac 剪贴板工具。保存复制记录，用搜索、收藏分组与 Stack 找回和整理常用内容。支持 Intel 与 Apple 芯片。",
    "meta.socialDescription": "免费的 Mac 剪贴板工具。历史、搜索、分组与 OCR，都留在自己的 Mac。",
    "a11y.skip": "跳到正文",
    "a11y.navigation": "主导航",
    "a11y.home": "Pasto 首页",
    "nav.features": "功能",
    "nav.compare": "与 Paste 对比",
    "nav.faq": "常见问题",
    "nav.download": "免费下载",
    "hero.title": "复制过的，\n都值得留住。",
    "hero.description.one": "一句灵感、一张图片、一段常用文字。",
    "hero.description.two": "让复制记录留在手边，下一次需要，轻松找回。",
    "download.mac": "免费下载 Mac 版",
    "hero.try": "看看怎么用",
    "compat.chips": "Intel 与 Apple 芯片",
    "common.openSource": "免费开源",
    "a11y.panel": "Pasto 实际面板，窄屏可左右滚动查看",
    "image.panel": "Pasto 实际剪贴板面板：横向浏览文本、图片和收藏分组，内容为演示数据",
    "image.caption": "实际软件界面，内容为演示数据",
    "hero.shortcut": "打开剪贴板",
    "hero.local": "内容保存在本地",
    "hero.source": "源码公开",
    "hero.account": "没有订阅，也无需账号",
    "features.title.one": "你的剪贴板，",
    "features.title.two": "可以多做一点。",
    "features.description": "把每天重复的小动作，变得更顺手。",
    "history.title": "复制记录，不用再找一遍",
    "history.description": "文字、图片、文件和链接，自动收进历史。需要时打开面板，再次使用。",
    "type.text": "文字",
    "type.image": "图片",
    "type.file": "文件",
    "type.link": "链接",
    "collections.title": "常用内容，放在一起",
    "collections.description": "用分组收藏常用片段，用 Stack 整理待粘贴的顺序。让重复工作少一点。",
    "collections.work": "工作常用",
    "collections.ideas": "灵感收藏",
    "ocr.title": "图片里的字，也能复制",
    "ocr.description": "本地识别图片文字，搜索已有识别结果。把截图里的内容，变成可用的文字。",
    "ocr.sample": "好想法，值得留下。",
    "search.title.one": "刚刚复制的，",
    "search.title.two": "和上次收藏的。",
    "search.description.one": "记不清放在哪里，记得一点内容就好。",
    "search.description.two": "搜索、切换类型，让需要的片段浮到眼前。",
    "search.more": "了解全部功能",
    "demo.heading": "试着找一条内容",
    "demo.disclaimer": "网页交互示意 · 演示数据",
    "demo.placeholder": "搜索复制记录…",
    "a11y.search": "搜索演示记录",
    "a11y.reset": "清空搜索和筛选",
    "demo.reset": "重置",
    "a11y.filters": "演示内容类型",
    "demo.all": "全部",
    "demo.note": "灵感备忘",
    "demo.now": "刚刚",
    "demo.sample.one": "少一次寻找，",
    "demo.sample.two": "多一点心流。",
    "demo.links": "实用链接",
    "demo.twoMinutes": "2 分钟前",
    "demo.design": "设计收藏",
    "demo.fiveMinutes": "5 分钟前",
    "image.demoIcon": "演示记录中的 Pasto 图标",
    "demo.empty": "没有找到这条记录，换个关键词试试。",
    "demo.initial": "3 条演示记录",
    "demo.noScript": "启用 JavaScript 后可试用搜索与筛选；上方是演示记录。",
    "privacy.caption": "保存在你的 Mac",
    "privacy.title.one": "你的内容，",
    "privacy.title.two": "留在自己手里。",
    "privacy.description.one": "Pasto 无需原厂账号，同步默认关闭。",
    "privacy.description.two": "内容保存在本机，可选 iCloud Drive 文件同步。",
    "privacy.description.three": "也可以暂停记录，或排除指定应用。",
    "privacy.note": "本地数据为明文存储，请妥善保管电脑及导出归档。",
    "privacy.source": "查看开源代码",
    "compare.title.one": "专注你在 Mac 上",
    "compare.title.two": "常用的那部分。",
    "compare.description": "参考 Paste 的本地使用体验，Pasto 免费开源。",
    "a11y.comparison": "Paste 与 Pasto 核心功能对比",
    "compare.column": "核心功能",
    "compare.history": "剪贴板历史与搜索",
    "common.supported": "支持",
    "common.implemented": "已有实现",
    "common.unsupported": "不支持",
    "compare.collections": "收藏分组与 Stack",
    "compare.paste": "复制粘贴与自定义快捷键",
    "compare.ocr": "图片文字识别（OCR）",
    "compare.mcp": "AI 工具接入（MCP）",
    "compare.shortcuts": "系统“快捷指令”",
    "compare.cloud": "Mac 间 iCloud 同步",
    "compare.mobile": "手机端与共享协作",
    "compare.preview": "联网链接预览",
    "compare.note.one": "✅ 表示已有实现，不代表全部场景已验证。跨应用直接粘贴及完整交互仍待全面回归。",
    "compare.note.two": "对照参考 Paste 6.6.6。Paste 使用 CloudKit，Pasto 使用可选的 iCloud Drive 文件同步，跨设备实测仍待完成。",
    "migration.title": "收藏的分组，一起带过来。",
    "migration.description.one": "保留分组名称、颜色、排列顺序与组内内容。",
    "migration.description.two": "只读导入，重复迁移不会覆盖你在 Pasto 中的编辑。",
    "migration.more": "查看迁移说明",
    "faq.title": "你可能想知道。",
    "faq.free.question": "Pasto 是免费的吗？",
    "faq.free.answer": "是。Pasto 的独立实现按 MIT 许可开源，无需订阅或原厂账号。原版研究材料的权利范围单独说明，详见仓库中的 NOTICE。",
    "faq.windows.question": "Windows 10 和 Windows 11 可以使用吗？",
    "faq.windows.download": "下载 Windows x64 预览版 0.1.1",
    "faq.windows.answer": "Windows 核心开发版计划验收 Windows 10 22H2 x64 和 Windows 11 x64。默认 Shift+Alt+V 唤起，主面板采用连续圆角，背景、卡片、搜索控件及只读卡片预览随 Windows 深浅色更新。浅色面板在明亮内容上接近白色，打开透明效果时保留桌面透色。Windows 11 22H2 及以上的调试候选可启用参照 macOS 取样校准的深浅色玻璃背景，材质跟随面板开合及高度调整。Windows 桌面合成与响应待实测。滑入、滑出沿用 macOS 的时长和缓动曲线，按真实经过时间更新位移，重新唤起从当前位移反向。深色工具栏的悬停、选中和按压底色与 Mac 对齐。工具栏的加号和更多菜单图形按 macOS 尺寸绘制，加号、搜索和更多菜单按钮的点击区域覆盖整个按钮。图片缩略图和来源图标就绪后按卡片现有尺寸绘制。本地搜索读取失败时，可在结果区保留当前查询和筛选并重试。深色富文本预览调整字色和高亮，复制选区使用原配色。文本预览页脚按 macOS 的规则显示字符、词和行数，富文本统计在后台完成。剪贴板长文本先显示摘要，后台读取全文，支持滚到文末并复制。只读正文右键可选词或保留已有选区，并拷贝或通过系统面板分享选区。查找在选区旁显示离线中英文释义。翻译支持离线中英互译、切换方向及复制译文，需要 Microsoft Visual C++ x64 运行时。语音子菜单使用 Windows 本机语音朗读正文。拼写检查默认识别正文语言，在 Windows 本机词典中查词。拼写面板可手动切换已安装的词典、查找下一处、忽略当前词和刷新建议。附着预览和独立窗口共用标题栏样式。链接预览页脚保留完整网址和默认浏览器入口。卡片和预览从已存 HTML 后台读取匹配的名称和嵌入图片。换到已缓存的链接时直接显示对应图案和名称。方形图居中显示为圆角图标，长方形图按预览比例适配。关闭图案时保留名称和完整网址。文件预览页脚显示复制时记录的首个文件大小。点击定位按钮立即关闭预览，文件资源管理器随后选中仍可访问的原文件。多文件预览居中显示叠页，失效文件显示折角文档图示。单文件卡按宽度保留路径末尾，悬停可查看被省略的完整路径。多个文件卡显示叠页。文件卡预览可在切回历史时复用，已经保存的单文件预览可在重启后恢复，首屏支持后台预读。本机 PDF 卡片显示带折角的首页缩略图，打开后可滚动翻页，点击正文后可用 Ctrl+加号或减号缩放。带文字层的 PDF 可跨页拖选原文，按 Ctrl+C 复制。翻页和复制共用当前预览的文字读取器。系统透明效果切换半透明与实色。主面板和 Stack 的全局热键按输入优先级处理。深浅色与透明度共同变化时一次更新。Windows 11 22H2 及以上的调试候选可单独启用系统亚克力背景，默认使用原有灰底。原生合成画面与交互耗时待桌面实测。标签、搜索焦点和菜单的圆角与 macOS 对照调整。卡片采用连续圆角，只有选中的卡片显示外框。卡头显示相对复制时间，悬停在时间上可查看完整本地时间。缩小面板后，文本卡片的标题和短时间同排，隐藏字符数。紧凑链接卡在长方形封面上显示半透明白色标题和时间。常规卡头使用中等字重和半透明时间，行内改名时输入框随卡头样式更新。单击卡片标题可改名，同一次双击仍会回贴卡片内容。在多选中按下已选卡片时先保留整组，拖动开始后再准备所选内容。拖动缩略图去掉选中描边，多选时叠放可见卡片。组内重排支持卡片之间和首尾留白落点，已有连续排序时只写入位置变化的卡片。所拖卡片均已载入时，松手先更新列表，再后台保存。紧凑尺寸下，图片铺到卡头并隐藏尺寸牌，文件预览随卡片缩小。关闭链接预览后显示完整网址。细粒度滚轮位移连续累加，切换到已缓存的缩略图时直接复用位图。文件卡片合并同一轮预览请求。视口两侧各预留两张离屏卡片的界面控件。连续复制时，待处理的卡片刷新会合并，保留当前浏览位置、已选卡片和搜索焦点。删除记录时，仍在当前页且顺序未变的卡片直接复用。再次唤起时复用未变动的标签和最近一次无筛选的文字搜索首屏。收起期间收到新复制内容时，重开进入剪贴板。重复复制保留当前分组。删除当前分组后切到原位置的标签，删除末尾时切到新的末尾。启用历史保留期限时，保留历史滑条支持五个主刻度和中间期限，新资料库默认一周，松手或按键调整后保存。启动、定时维护、调整期限和普通复制均只移除过期未分组卡片。首屏准备后再分批删除启动时清理的无引用内容文件。设置中的删除历史表单默认取消，确认后清空剪贴板并保留分组卡片。等待查询时移开焦点会取消本次检查。右键剪贴板标签可重命名并保留选区，有历史时也可打开同一删除确认。剪贴板和分组菜单读取最近已提交的状态，采集或清理期间也可打开。面板「…」可查看版本、打开设置、新建文本、退出或暂停采集。暂停时长为 15 分钟、30 分钟、1 小时、3 小时、8 小时，也可手动继续。从更多菜单暂停或继续采集会立即切换当前会话，并显示不抢焦点的提示浮层。暂停状态随后保存。隐私页可多选忽略的应用并批量移除。两组隐私开关和忽略应用列表使用连续圆角，开关及应用行高按 Mac 对齐。屏幕共享、链接预览、机密内容和瞬时内容开关以及忽略应用名单的修改在当前会话立即生效，随后后台保存。再次点击快捷键录入框或按 Esc 可取消录入。支持设置 F9 等单独功能键，长组合完整显示，标点键名随键盘布局更新，未生效的全局快捷键有提示。四个录入框高 24 点，使用连续圆角和键盘焦点描边。录入与面板现有操作冲突时保留原设置。录入、清空和重置成功后，新快捷键立即生效，随后后台保存。录入时按下有效组合键会直接显示新键名。长按 Esc 只取消当前录入。点击「+」立即进入分组命名，按 Enter 或点击编辑框外以最终名称一次保存。编辑中首尾标签也会显示完整焦点环。等待写入时先显示名称，点击卡片时也会选中该卡片，点击相邻标签，在松开鼠标后保存名称并切换分组。新建分组优先使用空闲颜色。分组标签、卡头和预览色点同步随深浅外观换色。常规卡头在右缘裁切同色分组标记，紧凑卡头显示完整圆点。调整分组颜色时原地更新已打开的预览，从历史预览换组或取消固定时保留正文。分组菜单使用与 macOS 对齐的 24 点行高，右键删除非空分组需要确认。双击已有分组标题可原地改名，按 Enter 保存或按 Esc 取消。搜索栏收起且卡片区聚焦时，默认用 Ctrl+← / → 切换分组。首屏切换时复用已有卡片控件，按记录保留共有卡片的身份，并选中目标列表第一张。分组和剪贴板首屏可在历史后台写入期间读取已提交的卡片。若远程会话将 Mac Command 传为 Win，同一状态也可使用 Win+← / →。搜索框聚焦时，Ctrl+← / → 移动输入光标。目标标签在视口之外时会滑动定位。指针在标签栏时可用滚轮横向浏览，保留当前分组和卡片选区。紧接滚轮切换标签时，最新操作决定位置。按住 Ctrl 点击可增选，按住 Shift 点击可选连续范围。Home / End 或 Ctrl+↑ / ↓ 跳到完整结果首尾，同时按 Shift 可扩展选区。单独跳到末尾时从结果末端直接读取最多 120 张卡片摘要。方向键跨页时按输入顺序移动，紧接着按 Enter 会回贴最终选中的卡片。向左或向右跨页时，目标卡片一就绪即可选中和回贴，余下卡片继续分批加载。Ctrl+A 全选当前结果，Ctrl+Shift+A 清除选择。可批量复制、回贴、归类或加入 Pasto Stack。卡片区可用 Delete、Backspace 或右键菜单删除，多张需确认。历史页保留分组副本，分组页只移出当前组，搜索结果中删除整条记录。选中卡片后按 Ctrl+R 可行内改名，卡片菜单支持重命名和创建副本。右键文本卡片可编辑，图片卡片可复制识别出的文字，文件卡片可打开所有原始文件或在资源管理器中显示。菜单还提供添加到分组、创建分组、全选和取消全选。标题可搜索，回贴使用原始内容。搜索时标签保留原宽度并隐藏名称，点击分组保留查询，点击剪贴板返回历史。搜索展开和收起时标签以 250 毫秒缓出位移，放大镜与搜索框交叉淡入淡出，框体宽度随动画变化，标签名称在原有宽度内逐渐隐藏或恢复，开始展开后即可输入。选中一张卡片后，按 Ctrl+G 可清空查询并定位到剪贴板历史或所属分组，已展开的搜索框保持打开。定位到靠后的卡片时先加载它附近的页。剪贴板和分组标签可以拖动排序，卡片拖到分组标签时逐张置顶，在历史中原地更新卡头和独立预览的分组色点。拖回剪贴板会置顶历史，保留分组顺序和文件快照。启用保留期限时，同一次拖放清理过期的未分组卡片。组内可拖到其他卡片前后调整顺序。拖动时显示缩略图并支持边缘滚动。也可拖到支持拖放的其他应用，传递已保存的内容。拖动面板顶部可调整高度，卡片同步缩放。拖过上下限会回弹，双击顶部平滑恢复默认高度，松手后后台保存。卡片有焦点时可直接键入搜索。鼠标滚轮可横向浏览卡片，下一页会提前加载。按左右方向键选中视口外的卡片时会滑动定位，已有预览随目标卡片更新。滚动中按空格可在目标可见后打开预览。每张卡片按内容类型创建正文控件。卡片可用空格或右键菜单打开预览，查看已保存的文本、RTF、链接、图片、本地文件或颜色。颜色卡片显示色块和色值，支持类型筛选与原样回贴。拖动卡片预览标题栏的空白处可打开独立窗口，主面板收起后仍可查看。在卡片预览中点击标题或按 Ctrl+R 可行内改名。按 Enter 或移开焦点可保存，清空后恢复类型名称，按 Esc 取消当前修改并关闭预览。点预览标题栏的分组按钮可选择已有分组、创建新组或取消固定，圆形图标随分组颜色更新。点分享按钮可用 Windows 系统分享原始文本、网址、PNG 或可访问的本地文件与目录。在面板按 Ctrl+N 或点「… → 新文本项」可新建富文本，托盘也有新建入口。按 Ctrl+S 创建，按 Esc 丢弃草稿。保存后可在历史和当前分组找到同一卡片。在卡片区按 Ctrl+E 可直接编辑选区。多个可编辑项各开一个窗口，跳过文件卡片，保存和取消分别作用于当前窗口。独立预览内可点「编辑」或按 Ctrl+E 编辑文本、链接、颜色或图片，保存或取消后在原窗口继续查看。图片支持 Ctrl+滚轮缩放和拖动查看，可在编辑时左右旋转、撤销与重做。预览可在本机识别图中文字，拖选整词后按 Ctrl+C 复制。识别出的网址或邮箱可从预览菜单打开。回贴会在发送前核对原窗口与输入焦点。首次唤起前会预读首屏卡片，并在后台预热窗口视图与布局，保留原应用焦点。旧的无引用文件在快捷键注册后分批清理。链接卡片显示指南针和地址，文件卡头显示数量并支持预览本地文本和常见图片文件。面板从底部滑入和滑出，滑入从首个渲染帧开始。滑出时可直接点击下方应用，再次唤起会反向滑入。首帧前关闭立即收起。双击卡片的标题或正文，可将内容贴回原应用的光标或选区。双击在第二次按下时确定卡片并开始写入剪贴板。单张卡片可在历史后台写入期间读取已提交的原格式。松开鼠标主键和修饰键后会回到原输入位置，指针移出面板时同样生效。回贴尚在准备时，按 Esc 收起面板或用唤起快捷键关闭面板会取消本次回贴。设置页面和应用内弹层随 Windows 浅色或深色外观更新。通用页会显示所选粘贴目标的插图。粘贴目标、纯文本和音效开关在会话立即生效并后台保存。普通复制显示「已复制」浮层，「到剪贴板」模式还可从浮层启用直接粘贴。新资料库默认开启音效，成功采集或恢复剪贴板内容会播放 Windows 系统提示音。按住纯文本模式修饰键（默认 Shift）双击，可纯文本回贴文本和链接。常规卡头在右缘裁切来源图标，紧凑卡头完整显示 20 点图标。来源未知且无图标时，紧凑卡头显示灰色剪贴板标记。剪贴板记录先保存并显示，来源应用图标随后在后台补齐。只提供小图标的来源窗口也可显示应用图标。图片采集先取得像素快照，PNG 和缩略图在后台生成。后续剪贴板通知与已存内容的写回可以继续处理，历史按采集顺序保存。写回已存图片时，PNG 解码也在后台完成。后发的 Pasto 写入会替代尚未提交的旧请求。若一次新复制让旧回贴在交还焦点前失效，面板保留焦点。成功复制或回贴已存卡片时，原卡片按选取顺序移到剪贴板历史首位，保留所属分组和组内顺序。历史更新在后台处理。前一次面板复制或回贴仍在准备时，可以操作另一张卡片，后发操作接手。重新打开面板会取消上一轮仍在准备的动作，并重新记录目标窗口和焦点。直接回贴在写入前核对剪贴板序号，准备期间从其他应用复制的新内容会保留。剪贴板被占用时，直接回贴异步重试，过期请求可退出。快速粘贴在触发数字及相关修饰键松开后向原输入位置回贴一次，按住数字时忽略连发。卡片列表获得焦点时，按住配置的快贴或纯文本修饰键会在卡片右下角显示编号或图标，编号沿用当前结果的前九张。快贴后选区回到操作前的第一张，已贴卡片置顶时仍保留同一张选中卡片。文件卡片写回后，仍在后台生成的文件大小和缩略图可以继续保存。只有 RTF 的剪贴板内容也可显示和搜索正文。可见卡片在后台读取富文本样式，显示粗体、斜体、下划线、字色和高亮。滚回已缓存的富文本卡片时，直接显示格式化正文和字符数。文本卡片显示前 500 个 UTF-16 单元，标准尺寸的底部显示全文字符数。普通复制保留原始 RTF，纯文本复制使用提取的正文。普通卡头按应用预设或实际图标主色着色。复用卡片时按当前记录一并更新来源名称、图标和卡头颜色。搜索支持一键清除，可组合内容类型、来源应用、本地分组和日期。输入匹配的名称时会显示筛选建议，按方向键选择，按 Enter 或 Tab 应用，也可按下鼠标直接应用。键盘导航后短暂保留高亮，避免鼠标经过时改变选择。搜索支持 Ctrl+Z 撤销和 Ctrl+Shift+Z 重做，可同时恢复查询和筛选标签。结果中有历史时间的卡片按复制时间降序，随后按首次写入顺序显示仅分组卡片。搜索框聚焦时再次按 Ctrl+F 可打开筛选。空态与失焦选框使用 macOS 的灰阶颜色。浅色和深色外观中的失焦选框使用同一灰色。搜索更新可保留仍命中的选择，包括后续页。追加搜索词且两边结果都跨页时，先读取新查询的记录 ID，用它限制旧结果的比较范围。空选区按 Enter 不会回贴，完整结果变化超过 300 项时选择首项。卡片右键菜单提供纯文本复制与粘贴，分组右键菜单支持改色。卡片聚焦时，Ctrl+V 可明确回贴原应用。Ctrl+O 用默认应用打开已选链接和文件卡的首个路径。在面板「…」、托盘菜单或面板内按 Ctrl+, 可打开设置，配置隐私、粘贴及可自定义快捷键，并在 MCP 连接弹层复制本机配置。弹层宽 420 点，使用 180 点圆角代码区。打开时聚焦「完成」，按 Enter 或 Esc 关闭并返回连接按钮。剪贴板被占用时会在后台重试复制配置，保留等待期间的新复制。提供自带运行时的 x64 安装程序构建，支持桌面、开始菜单和卸载入口，卸载保留历史。Windows Server 2025 已通过安装、卸载、界面烟测和记事本原光标回贴。Windows 10／11 客户端待实机验收。Pasto Stack 使用不抢焦点的浮动队列，支持反转顺序、入栈动画、行菜单粘贴和独立预览。 浮层和行菜单跟随系统深浅外观。重复加入同一张卡会保留每一行，粘贴或移除只消费指定行。 拖动标题栏或队列正文可移动浮层，关闭重开后恢复窗口位置。队列有内容时，在原应用按 Ctrl+V 逐项粘贴。 快速连续按键会排队，前一项被读取后再处理下一项。 切换输入目标时取消发往旧位置的待处理按键。连续按键各自绑定当时的待粘贴行，反转或新增内容不改派，已移除的行跳过。Stack 自动收录文件时使用历史卡片的摘要，单文件显示完整文件名，多文件显示数量或已保存的标题。队列超过十行时，滚轮累加细小位移，悬停可拖动右侧滚动条。队首前保留 10 点随内容滚走的留白。反转队列后保留当前滚动位置。反转立即更新队列，顺序偏好在后台保存。拖动 Stack 松手后，当前会话立即采用新位置，后台保存供下次启动恢复。快捷粘贴后队列定位到新的队首。OCR、同步等按阶段移植。目前下载按钮对应 macOS 正式版。",
    "faq.mac.question": "我的 Mac 可以使用吗？",
    "faq.search.question": "搜索按钮点不开或响应慢怎么办？",
    "faq.search.answer": "1.0.8 已修复搜索按钮点击被拦截及展开延迟的问题。点击放大镜或在面板内按 ⌘F 即可搜索。macOS 26.2 Apple 芯片 Mac 已完成合成数据及本机点击输入验证，Intel 真机和旧系统待验证。",
    "faq.updates.question": "软件如何检查更新？",
    "faq.updates.answer": "1.0.6 起可在“关于 Pasto”中检查更新和下载并安装。确认后，Sparkle 验证签名并下载完整通用安装包、安装和重启。当前临时签名构建在实测更新后丢失辅助功能授权，仍需重新开启。1.0.5 及更早版本需先手动安装 1.0.6 或更新版本。",
    "faq.mac.answer": "支持 macOS 14 及以上。一个 Universal DMG 同时包含 Intel 与 Apple 芯片架构，无需区分下载。构建通过不代表两个架构的所有功能均已完成回归。",
    "faq.install.question": "怎么安装？为什么需要辅助功能权限？",
    "faq.install.answer": "下载并打开 DMG，将 Pasto.app 拖入 Applications，从应用程序目录启动，再推出安装镜像。直接粘贴到其他应用需要 macOS 辅助功能权限；仅保存和复制内容无需通过此权限发送按键。当前安装包采用临时签名，尚未经过 Apple 公证，请先阅读 Release 中的安装说明。",
    "faq.cloud.question": "会把我的剪贴板上传到云端吗？",
    "faq.cloud.answer": "默认保存在本机。在设置 → 通用开启 iCloud 同步后，历史和分组会通过你的 iCloud Drive 文件合并，需要同一 Apple ID 并开启 iCloud Drive。真实多设备同步仍待完整验收。MCP 是可选的本地接口，第三方 AI 客户端如何使用所读取的内容取决于它自己的设置。",
    "faq.parity.question": "和 Paste 完全一样吗？",
    "faq.parity.answer": "Pasto 依据 Paste 6.6.6 的 REA / Ghidra 逆向证据独立实现，全部原函数和交互的一比一验收仍在进行。提供可选 iCloud Drive 文件同步，手机端、共享协作、联网预览和系统“快捷指令”尚未提供。直接粘贴等交互的完整兼容性仍在完善。",
    "image.appIcon": "Pasto 图标",
    "download.title.one": "给复制，",
    "download.title.two": "多一点记忆。",
    "download.start": "从下一次",
    "download.end": "开始。",
    "download.meta": "v1.0.8 · macOS 14+ · Intel / Apple 芯片",
    "download.releases": "更新日志与所有版本",
    "footer.tagline": "免费的本地 Mac 剪贴板工具。",
    "footer.feedback": "反馈问题",
    "footer.license": "许可说明",
    "footer.legal": "© 2026 Pasto · 独立开源项目，与 Paste 原厂无关联。",
    "language.label": "显示语言",
    "language.system": "跟随系统",
    "demo.result.one": "{count} 条演示记录",
    "demo.result.other": "{count} 条演示记录",
    "demo.keywords.text": "文字 灵感 少一次寻找 多一点心流",
    "demo.keywords.link": "链接 github pasto 开源 软件",
    "demo.keywords.image": "图片 pasto 图标 设计",
    "hero.release": "Pasto 1.0.8 现已发布",
    "release.note": "修复面板搜索按钮点击无响应和展开延迟，点击后即可输入。临时签名更新仍可能需要重新开启辅助功能授权。",
    "hero.title.one": "复制过的，",
    "hero.title.two": "都值得",
    "hero.title.mark": "留住。",
    "a11y.stage": "Pasto 在 Mac 上的界面示意",
    "stage.idea": "刚才的灵感，还在。",
    "stage.local": "只在你的 Mac 上。",
    "stage.file": "文件",
    "stage.edit": "编辑",
    "stage.date": "周四 10:28",
    "stage.eyebrow": "给下一个灵感",
    "stage.description.one": "常用的文字、收藏的链接、",
    "stage.description.two": "还没来得及整理的好想法。",
    "stage.shortcut": "复制记录，随叫随到。",
    "features.eyebrow": "从复制，到再次使用",
    "search.eyebrow": "找回，只需要一个关键词",
    "privacy.eyebrow": "本地优先，简单就好",
    "compare.eyebrow": "熟悉的用法，更轻的选择",
    "migration.eyebrow": "已经在用 Paste？",
    "faq.eyebrow": "开始之前",
    "language.trigger": "切换语言：{language}"
  },
  "en": {
    "meta.title": "Pasto | Copy once. Keep it close.",
    "meta.description": "Pasto is a free, open-source clipboard manager for Mac. Save your copy history, search, organize collections, and queue items with Stack. For Intel and Apple silicon.",
    "meta.socialDescription": "A free clipboard manager for Mac. History, search, collections, and OCR stay on your Mac.",
    "a11y.skip": "Skip to content",
    "a11y.navigation": "Main navigation",
    "a11y.home": "Pasto home",
    "nav.features": "Features",
    "nav.compare": "Compare with Paste",
    "nav.faq": "FAQ",
    "nav.download": "Free download",
    "hero.title": "Copy once.\nKeep it close.",
    "hero.description.one": "An idea, an image, a snippet you use every day.",
    "hero.description.two": "Keep what you copy handy, ready for next time.",
    "download.mac": "Download for Mac",
    "hero.try": "See how it works",
    "compat.chips": "Intel and Apple silicon",
    "common.openSource": "Free and open source",
    "a11y.panel": "Actual Pasto panel. Scroll horizontally on smaller screens.",
    "image.panel": "Actual Pasto clipboard panel in Chinese, showing sample text, images, and collections.",
    "image.caption": "Actual app interface in Chinese, with sample data",
    "hero.shortcut": "Open clipboard",
    "hero.local": "Stored on your Mac",
    "hero.source": "Source available",
    "hero.account": "No subscription or account",
    "features.title.one": "Your clipboard,",
    "features.title.two": "with more to offer.",
    "features.description": "Make everyday copy and paste a little easier.",
    "history.title": "Find what you copied",
    "history.description": "Automatically save text, images, files, and links to your history. Open the panel to use them again.",
    "type.text": "Text",
    "type.image": "Images",
    "type.file": "Files",
    "type.link": "Links",
    "collections.title": "Keep the useful things together",
    "collections.description": "Save your favorite snippets in collections. Queue items with Stack to paste them in order.",
    "collections.work": "Work essentials",
    "collections.ideas": "Saved ideas",
    "ocr.title": "Copy text from images",
    "ocr.description": "Recognize text in images locally and search the results. Turn the words in a screenshot into usable text.",
    "ocr.sample": "Good ideas are worth keeping.",
    "search.title.one": "Just copied.",
    "search.title.two": "Or saved for later.",
    "search.description.one": "Remember a few words, even if you forget where.",
    "search.description.two": "Search and filter by type to find the right snippet.",
    "search.more": "Explore all features",
    "demo.heading": "Try finding an item",
    "demo.disclaimer": "Interactive example · Sample data",
    "demo.placeholder": "Search clipboard history…",
    "a11y.search": "Search sample items",
    "a11y.reset": "Clear search and filters",
    "demo.reset": "Reset",
    "a11y.filters": "Sample content types",
    "demo.all": "All",
    "demo.note": "Idea note",
    "demo.now": "Just now",
    "demo.sample.one": "Less searching.",
    "demo.sample.two": "More doing.",
    "demo.links": "Useful link",
    "demo.twoMinutes": "2 minutes ago",
    "demo.design": "Design pick",
    "demo.fiveMinutes": "5 minutes ago",
    "image.demoIcon": "Pasto icon in a sample item",
    "demo.empty": "No matching items. Try a different keyword.",
    "demo.initial": "3 sample items",
    "demo.noScript": "Enable JavaScript to try search and filters. The items above are samples.",
    "privacy.caption": "Stored on your Mac",
    "privacy.title.one": "Your content.",
    "privacy.title.two": "In your hands.",
    "privacy.description.one": "Pasto needs no vendor account. Sync is off by default.",
    "privacy.description.two": "Content stays on your Mac, with optional iCloud Drive file sync.",
    "privacy.description.three": "Pause recording or exclude specific apps whenever you need.",
    "privacy.note": "Local data is stored as plain text. Keep your Mac and exported archives secure.",
    "privacy.source": "View the source",
    "compare.title.one": "Focused on what you",
    "compare.title.two": "use on your Mac.",
    "compare.description": "Inspired by the local Paste experience. Free and open source.",
    "a11y.comparison": "Paste and Pasto core feature comparison",
    "compare.column": "Core features",
    "compare.history": "Clipboard history and search",
    "common.supported": "Supported",
    "common.implemented": "Implemented",
    "common.unsupported": "Not supported",
    "compare.collections": "Collections and Stack",
    "compare.paste": "Copy, paste, and custom shortcuts",
    "compare.ocr": "Text recognition (OCR)",
    "compare.mcp": "AI tool integration (MCP)",
    "compare.shortcuts": "Apple Shortcuts",
    "compare.cloud": "iCloud sync between Macs",
    "compare.mobile": "Mobile apps and shared collaboration",
    "compare.preview": "Online link previews",
    "compare.note.one": "✅ means implemented, not tested in every scenario. Cross-app direct paste and full interactions still need comprehensive regression testing.",
    "compare.note.two": "Comparison uses Paste 6.6.6. Paste uses CloudKit, while Pasto offers optional iCloud Drive file sync. Cross-device validation is still pending.",
    "migration.title": "Bring your collections with you.",
    "migration.description.one": "Keep collection names, colors, order, and contents.",
    "migration.description.two": "Read-only import. Importing again will not overwrite your edits in Pasto.",
    "migration.more": "Read the migration guide",
    "faq.title": "A few things to know.",
    "faq.free.question": "Is Pasto free?",
    "faq.free.answer": "Yes. The independent Pasto implementation is open source under the MIT license, with no subscription or original vendor account required. Rights to the original research materials are described separately in the repository NOTICE.",
    "faq.windows.question": "Does Pasto work on Windows 10 and Windows 11?",
    "faq.windows.download": "Download Windows x64 preview 0.1.1",
    "faq.windows.answer": "The Windows core development build targets validation on Windows 10 22H2 x64 and Windows 11 x64. Shift+Alt+V opens a panel with continuous corners. The light panel appears near white over bright content and lets the desktop show through when transparency is enabled. The panel uses the macOS slide durations and easing curves, advances by elapsed time, and reverses from its current position if reopened. Panel surfaces, cards, search controls, and read-only card previews follow Windows light or dark appearance. The optional Acrylic backdrop applies the panel’s continuous corner region before enabling the material. Dark toolbar hover, selection, and press tints follow the macOS values. The toolbar’s add and more icons use the macOS dimensions. The full bounds of the Add, Search, and More buttons respond to clicks. Thumbnails and source icons repaint at the existing card dimensions when ready. If local search fails, Retry keeps the current query and filters. Dark rich text previews adapt text and highlight colors. Copying a selection uses its original colors. Text preview footers follow macOS counting rules. Rich text counts run in the background. Long clipboard text shows a summary while the full text loads in the background, with scrolling and selection available throughout the loaded document. Right-clicking read-only preview text opens Copy and Share actions for the word or current selection, plus a Speech submenu for the local Windows voice. Look Up shows an offline English or Chinese definition beside the selection. Translate supports offline English and Simplified Chinese, switching directions and copying the result. Spelling checks detect the document language by default and use a local Windows dictionary. In the spelling panel, choose an installed dictionary, find the next issue, ignore a word in the open preview, or refresh suggestions. Translation requires the Microsoft Visual C++ x64 runtime. Anchored and standalone previews share their header styling. Link previews keep the full URL and the default browser action in the footer. Cards and previews load matching names and embedded images from saved clipboard HTML in the background. Switching to a cached link shows its artwork and name directly. Square images appear as centered rounded icons. Covers scale to the preview. Turning off the preview artwork keeps the name and full address. The file preview footer shows the first file’s recorded size at capture. Clicking its locator closes the preview immediately, then File Explorer selects the original files that are still accessible. Previews center stacked pages for multiple files or a folded document icon for an unavailable file. File cards keep the path ending visible when space is limited. Hover over a shortened path to see the full path. Multi-file cards show stacked pages. Loaded file-card previews can be reused when returning to history, and saved single-file previews can reappear after a restart. Saved previews for the first screen can load in the background. Local PDF cards show a folded-corner first-page thumbnail. Open the preview to scroll through the document. Click the page and press Ctrl+Plus or Ctrl+Minus to zoom. Drag to select embedded text across pages and press Ctrl+C to copy it. Page navigation and copying reuse the open preview’s text reader. The panel background follows the system transparency setting. When color mode and transparency change, the panel updates both together. The Windows 11 22H2 and later test build offers an opt-in glass backdrop calibrated from macOS light and dark captures. The glass follows panel motion and height changes. Windows desktop composition and latency measurements are pending. The global shortcuts for the panel and Stack are dispatched at input priority. Native composition and input latency are pending desktop verification. Reopening reuses unchanged tabs and the first page of the most recent unfiltered text search. A new capture while the panel is closed returns the panel to Clipboard on reopen. A repeated capture keeps the current collection. Deleting the selected group selects the tab at its former position, or the new last tab. The tab pills, search focus ring, and menu corners follow the macOS reference. Cards use continuous corners, and outlines mark the selected cards. Card headers show relative copy times and the full local time on hover. Compact text cards put the title and short time on one line and hide the character count. In compact cards, images extend beneath the header without the dimension badge and file previews scale down. Compact link cards show a translucent white title and timestamp over a rectangular cover. Standard card headers use a medium-weight title and translucent timestamp. The inline title editor follows the current header style. Click a card title to rename it. A double-click still pastes the card contents. Pressing a selected card preserves the multi-selection while a drag starts. The app prepares the selected entries when dragging begins. Drag previews omit selection outlines and layer the visible selected cards. Group reordering accepts drops between cards and in the leading and trailing gutters. Groups with contiguous ordering persist only changed positions. When the dragged cards are loaded, their new order appears while saving runs in the background. Turning link previews off shows the full URL. Fine wheel increments accumulate. The panel keeps two offscreen card controls on each side of the viewport. Switching to a cached thumbnail reuses its bitmap immediately. File cards combine preview requests when their bindings change together. Select multiple apps in the privacy exclusion list to remove them together. The privacy groups and exclusion list use continuous corners, with mini switches and 32-point app rows. Click the shortcut recorder again or press Esc to cancel recording. Click “+” to open the collection name editor immediately. Press Enter or click outside the field to save the final name in one write. The name appears while saving. Clicking a card also selects it. Releasing a click on an adjacent tab saves the name and switches collections. New collections use an available color first. Collection tabs, card headers, and preview markers follow the light and dark palettes. Regular headers clip the collection marker at the right edge, while compact headers show the full marker. Editing a collection color updates open previews in place. Moving or unpinning a history card preserves its preview content. Collection menus use 24-point rows to match the macOS reference. Deleting a collection that contains cards requires confirmation. Double-click a collection title to rename it in place. The focus outline fits inside the scrolling row even at either end. Press Enter to save or Esc to cancel. With the card list focused and the search bar closed, Ctrl+Left / Right cycles through collections. When switching between first pages, the panel reuses mounted card controls, keeps shared card identities, and selects the first card. The first page can load while history writes are in progress. Remote sessions that map Mac Command to Win can send Win+Left / Right in the same state. Ctrl+Left / Right moves the caret in the search field. The tab strip scrolls to reveal an offscreen selection. Use the mouse wheel over the tab strip to browse more tabs while keeping the current collection and card selection. Switching tabs takes over any wheel movement that has yet to appear. Ctrl-click to add cards, or Shift-click to select a range. Home / End or Ctrl+Up / Down moves to the first or last result. Jumping to the last item reads up to 120 card summaries directly from the end of the results. Across page boundaries, arrow keys retain their input order and Enter pastes the final selection. When moving into an adjacent page in either direction, the target can be selected and pasted as soon as it is available. The remaining cards load in batches. Hold Shift to extend the selection. Ctrl+A selects all results and Ctrl+Shift+A clears the selection. Copy, paste, organize, or add the selection to Pasto Stack in bulk. Press Delete or Backspace or use the card menu to delete cards. Deleting several cards asks for confirmation. History deletion keeps collection copies, collection deletion removes the membership, and search deletion removes the record everywhere. Edit the card title inline, or use Rename or Duplicate from the card menu. Custom titles are searchable, and pasting uses the original content. Search hides tab names and retains their existing widths. Tabs slide into position over 250 ms when search opens or closes. The search icon and field crossfade as the field changes width. Tab names fade within their existing widths. The field accepts input immediately. Clicking a group keeps the query, and clicking history clears it and restores the full toolbar. With one card selected, press Ctrl+G to clear the query and locate the card while keeping the search field open. Locating a card deep in a list loads nearby cards first. Drag the Clipboard or collection tab to reorder it. Drop cards onto a collection tab to insert each new card at the front. From history, the card and standalone preview update their group indicators in place. Dropping onto Clipboard puts the cards at the top of history and preserves their collection order and saved file snapshots. If a retention period is enabled, the drop removes expired ungrouped cards. Within a collection, drag cards before or after another card to reorder them. A preview follows the pointer and the tab strip scrolls near its edges. Drag cards into other apps that accept drops to transfer saved content. Drag the panel’s top edge to resize the cards. Dragging past either limit springs back on release. Double-click the top edge to animate back to the default height. Height saves in the background. Type while the cards have focus to search. The mouse wheel scrolls cards horizontally, with the next page loaded ahead. Left and Right scroll the selected card into view, and an open preview follows once the card becomes visible. Press Space during the scroll to open the preview once the card appears. Each card builds the controls for its content type. Press Space or choose Preview from the card menu to view saved text, RTF, links, images, local files, or colors. Color cards show a swatch and value, can be filtered by type, and paste the original text. Drag the empty space in the preview title bar to keep it open in a standalone window after the panel closes. Click Edit or press Ctrl+E to edit text, links, colors, or images in the same standalone preview. Click the preview title or press Ctrl+R to rename it inline. Press Enter or move focus to save, clear the title to restore the type label, or press Esc to cancel and close the preview. Use the group button in the preview header to assign the card, create a group, or unpin it. The circle adopts the current group color. Use the share button to open Windows Share for original text, URLs, PNG images, and accessible local files and folders. Press Ctrl+N or select New Text Item in the panel menu to start a rich-text draft. The tray also has a New Text entry. Press Ctrl+S to create the card or Esc to discard it. The saved card appears in history and the current collection. Press Ctrl+E in the card list to edit the selection. Editable items open in their own windows, with separate save and cancel actions. File cards are skipped. Use Ctrl+wheel to zoom and drag to pan. Image editing supports rotation, undo, and redo. The preview recognizes image text locally and lets you select and copy whole words. A menu opens recognized web and email addresses. The color picker updates the swatch live before saving. Direct paste checks the original window and input focus before sending the shortcut. Before the first open, Pasto prepares the first page and the native window visuals in the background while transparent and inactive. When several items are copied in quick succession, the panel combines pending refreshes and keeps the scroll position, selection, and search focus. When records leave the current page, the panel reuses cards that remain in the same order. The history slider offers five marks and intermediate durations. New stores default to one week. Changes save on release or by keyboard. With a history limit set, startup, maintenance, retention changes, and ordinary captures remove expired ungrouped cards. Grouped cards remain in history. Startup file cleanup runs in batches after preparing the first page and registering the shortcuts. The Clear History sheet defaults to cancel. Confirming clears history and preserves grouped cards in their collections. Moving focus away during the history check cancels the check. Right-click the Clipboard tab to rename it while preserving the current selection. The same menu opens the clear confirmation when history contains items. Clipboard and collection menus use the latest committed state and can open during capture or cleanup. The panel menu offers About, Settings, New Text Item, Quit, and Pause. Pause for 15 or 30 minutes, 1, 3, or 8 hours, or until you resume manually. Pausing or resuming from the panel menu takes effect immediately and shows a floating confirmation without changing focus. The pause state saves in the background. Link cards show a compass and address. File cards show the count and can preview local text files and common image files. The panel slides in and out from the bottom edge. The opening slide starts as the first render is prepared. Clicks reach the app beneath during dismissal, and reopening reverses the slide. Closing before the first frame hides the panel immediately. Double-click a card’s title or body to paste at the original caret or replace the active selection. Pasto commits the clicked card and starts writing to the clipboard on the second press. Single-card paste can read committed formats while history writes are in progress. Direct paste restores the original input focus when the primary mouse button and modifiers are released, including outside the panel. Closing the panel with Esc or the activation shortcut cancels any direct paste still in progress. Settings pages and in-app dialogs follow the Windows light or dark appearance. General settings illustrate the selected paste destination. Paste destination, plain text, and sound changes apply immediately and save in the background. Copying shows a floating confirmation. Paste to Clipboard also offers Enable Direct Paste in that confirmation. Sounds are on by default in new libraries. Successful captures and clipboard restores play a Windows sound when enabled. Hold the plain-text modifier (Shift by default) while double-clicking to paste text or links as plain text. Regular card headers crop source app icons at the trailing edge. Compact headers show the full 20-point icon. Compact cards show a gray clipboard mark when the source app is unknown and no icon is available. Clipboard records appear first. Source app icons are added in the background. Source windows that provide only a small icon can supply their app icon. Image capture snapshots the pixels first, then encodes the PNG and thumbnail in the background. Clipboard notifications and restoring saved content can continue while history saves in capture order. Restoring a saved image also decodes the PNG in the background. A newer Pasto write supersedes an older request that has yet to reach the clipboard. If a new copy supersedes a pending paste before focus returns, the panel keeps focus. Copying or pasting saved cards moves the original cards to the front of clipboard history in selection order. History updates run in the background and preserve group membership and order. A new panel copy or paste can take over while an earlier request is still preparing. Reopening the panel cancels pending work from the previous opening and captures the current target window and focus. Before writing for a direct paste, Pasto checks the clipboard sequence and keeps newer content copied while the paste was being prepared. Direct paste retries asynchronously when the clipboard is busy and drops superseded requests. Quick paste ignores key repeats and inserts once at the original caret after the digit and its modifiers are released. With the card list focused, holding the configured quick-paste or plain-text modifier shows numbers or an icon at the bottom right of each card. Numbers follow the first nine results. Quick paste selects the card that was first when the shortcut was pressed and keeps that selection when the pasted card moves to the top. Pending file size and thumbnail snapshots can finish saving after the file card is restored. RTF-only clipboard items show searchable body text. Visible cards load bold, italic, underline, text color, and highlights in the background. Returning to a cached rich-text card shows the formatted body and character count directly. Text cards show a 500-unit UTF-16 sample, and regular-size cards show the full character count. Normal copy preserves the original RTF, and plain-text copy uses the extracted text. Regular card headers use app presets or the icon’s dominant color. Recycled cards use the current record’s source name and icon together to update the header color. Search supports clearing the query and combining type, source app, local group, and date filters. Typing a matching name shows suggestions. Choose with the arrow keys and press Enter or Tab to apply, or press the mouse button on a suggestion. Keyboard selection briefly takes precedence over pointer hover. Ctrl+Z and Ctrl+Shift+Z undo and redo search edits together with their filter chips. History cards appear newest first, followed by group-only cards in insertion order. Empty states and unfocused card outlines use macOS grayscale colors. Unfocused outlines use the same gray in light and dark appearance. Search updates can preserve matching selections across pages. When an extended query and the preceding query both span multiple pages, Pasto reads the new result IDs first to bound the previous result scan. Enter only pastes selected cards. Changes to more than 300 results select the first card. Card context menus offer plain-text copy and paste, and the collection context menu supports changing colors. The card context menu opens the text editor, copies recognized image text, and opens or reveals all original files from a file card. It also offers collection assignment, collection creation, Select All, and Deselect All. With a card focused, Ctrl+V pastes directly into the original app. Ctrl+O opens selected links and the first file in each selected file card using their default apps. Builds produce a self-contained x64 installer with desktop, Start menu, and uninstall entries; uninstalling preserves history. Open Settings from the panel or tray menu, or press Ctrl+, in the panel to configure privacy, pasting, and customizable shortcuts. Privacy switch and excluded app list changes take effect immediately in the session and save in the background. Function keys such as F9 can be assigned by themselves, and longer chords remain fully visible. Punctuation labels follow the active keyboard layout. The four recorder fields are 24 points high and use continuous corners and a rounded keyboard focus outline. Settings identify saved global shortcuts that are currently unavailable. Assigning a chord reserved by the panel leaves the current binding in place. Recording, clearing, and resetting shortcuts apply immediately and save in the background. The recorder shows a valid shortcut as soon as you press it. Holding Esc cancels recording and keeps Settings open. MCP & AI Tools provides a configuration for the bundled local MCP service. The 420-point dialog has a 180-point rounded code area. Done receives focus on open. Enter or Escape closes the dialog and returns focus to Connect AI Tools. Copying retries clipboard contention in the background and preserves newer clipboard contents. Installation, uninstall, UI smoke tests, and pasting at the original Notepad caret passed on Windows Server 2025. Windows 10 and 11 client validation is pending. Pasto Stack is a floating queue that preserves input focus, supports reversing the order and animates queue changes. The queue and its row menus follow the system appearance. Repeated additions create separate rows, and pasting or removing affects only that occurrence. Drag the header or queue body to move the window. Stack restores the last position when reopened. Its row menu offers Paste and opens a separate preview. While the queue has items, press Ctrl+V in the target app to paste them one at a time. Rapid presses queue up, and Stack waits for a clipboard read before starting the next one. A focus change cancels pending presses for the old target. Each queued press keeps its assigned row through reversal or new captures. Removing that row cancels its press. Stack uses the saved card details when it captures files, showing the full filename for one file and the count or saved title for multiple files. For queues longer than ten rows, Stack preserves small wheel movements and shows a draggable scrollbar on hover. The 10-point inset preceding the first row scrolls with the content. Reversing the queue keeps the current scroll position. Stack applies the new order immediately and saves the preference in the background. A dragged Stack remembers its new position for the session as soon as the pointer is released and saves it in the background for the next launch. Keyboard paste returns the view to the new head. OCR and sync follow in later stages. Download buttons currently provide the stable macOS release.",
    "faq.mac.question": "Will it work on my Mac?",
    "faq.search.question": "What if the search button is unresponsive or slow?",
    "faq.search.answer": "Version 1.0.8 fixes blocked clicks and delayed activation of the search icon. Click the icon or press ⌘F inside the panel to search. Synthetic-data checks and installed-app clicks passed on Apple silicon and macOS 26.2. Native Intel hardware and older macOS versions remain untested.",
    "faq.updates.question": "How do I check for updates?",
    "faq.updates.answer": "Starting with 1.0.6, About Pasto provides Check for Updates and Download and Install. After confirmation, Sparkle verifies signatures, downloads the complete Universal installer, installs it, and relaunches the app. The current ad-hoc signed build lost Accessibility authorization in testing and needs it enabled again. Versions through 1.0.5 need a manual upgrade to 1.0.6 or newer first.",
    "faq.mac.answer": "Pasto supports macOS 14 and later. One Universal DMG includes both Intel and Apple silicon builds. A successful build does not mean every feature has been regression-tested on both architectures.",
    "faq.install.question": "How do I install it, and why Accessibility access?",
    "faq.install.answer": "Download and open the DMG, drag Pasto.app into Applications, launch it there, then eject the disk image. Direct paste into other apps requires macOS Accessibility access to send keystrokes; saving and copying content does not. The current package is ad-hoc signed and has not been notarized by Apple. Read the Release installation notes first.",
    "faq.cloud.question": "Is my clipboard uploaded to the cloud?",
    "faq.cloud.answer": "Content is stored locally by default. Turn on iCloud sync in Settings → General to merge history and collections through your iCloud Drive files. Macs need the same Apple ID and iCloud Drive enabled. End-to-end sync across real devices still needs full validation. MCP is an optional local interface, and third-party AI clients use the content they read according to their own settings.",
    "faq.parity.question": "Is it exactly the same as Paste?",
    "faq.parity.answer": "Pasto is independently implemented using REA / Ghidra reverse-engineering evidence from Paste 6.6.6. Full parity validation of the original functions and interactions is ongoing. Optional iCloud Drive file sync is available. Mobile apps, shared collaboration, online previews, and Apple Shortcuts are still unavailable. Compatibility for direct paste and other interactions is still being improved.",
    "image.appIcon": "Pasto icon",
    "download.title.one": "Give your clipboard",
    "download.title.two": "a memory.",
    "download.start": "Starting with your next",
    "download.end": ".",
    "download.meta": "v1.0.8 · macOS 14+ · Intel / Apple silicon",
    "download.releases": "Release notes and all versions",
    "footer.tagline": "A free, local clipboard manager for Mac.",
    "footer.feedback": "Report an issue",
    "footer.license": "License notes",
    "footer.legal": "© 2026 Pasto · An independent open-source project, not affiliated with Paste.",
    "language.label": "Display language",
    "language.system": "System language",
    "demo.result.one": "{count} sample item",
    "demo.result.other": "{count} sample items",
    "demo.keywords.text": "text idea note inspiration less searching more doing",
    "demo.keywords.link": "link github pasto open source software",
    "demo.keywords.image": "image pasto icon design",
    "hero.release": "Pasto 1.0.8 is here",
    "release.note": "Fixes unresponsive search clicks and delayed activation, so typing can begin immediately. Ad-hoc signed updates may still need Accessibility access enabled again.",
    "hero.title.one": "Copy once.",
    "hero.title.two": "Keep it ",
    "hero.title.mark": "close.",
    "a11y.stage": "Illustration of Pasto on Mac, with an actual Chinese interface and sample data",
    "stage.idea": "That idea is still here.",
    "stage.local": "On your Mac.",
    "stage.file": "File",
    "stage.edit": "Edit",
    "stage.date": "Thu 10:28",
    "stage.eyebrow": "For your next idea",
    "stage.description.one": "Useful snippets, saved links,",
    "stage.description.two": "and ideas to come back to.",
    "stage.shortcut": "Your clipboard, on call.",
    "features.eyebrow": "From copy to reuse",
    "search.eyebrow": "One keyword away",
    "privacy.eyebrow": "Local first. Keep it simple.",
    "compare.eyebrow": "Familiar tools. A lighter choice.",
    "migration.eyebrow": "Already using Paste?",
    "faq.eyebrow": "Before you start",
    "language.trigger": "Change language: {language}"
  }
};

  const storageKey = 'pasto.website.language';
  const isSupported = value => Object.prototype.hasOwnProperty.call(messages, value);
  let preference = 'system';
  try {
    const saved = localStorage.getItem(storageKey);
    if (isSupported(saved)) preference = saved;
  } catch { /* Language selection still works when browser storage is unavailable. */ }

  function systemLanguage() {
    const languages = navigator.languages?.length ? navigator.languages : [navigator.language];
    for (const requested of languages) {
      const base = String(requested).toLowerCase().split(/[-_]/)[0];
      if (base === 'zh') return 'zh-CN';
      if (base === 'en') return 'en';
    }
    return 'en';
  }

  let language = preference === 'system' ? systemLanguage() : preference;
  function t(key, values = {}) {
    const text = messages[language][key] ?? messages['zh-CN'][key] ?? key;
    return text.replace(/\{(\w+)\}/g, (match, name) => values[name] === undefined ? match : String(values[name]));
  }

  function applyLanguage() {
    language = preference === 'system' ? systemLanguage() : preference;
    document.documentElement.lang = language;
    for (const element of document.querySelectorAll('[data-i18n]')) {
      element.textContent = t(element.dataset.i18n);
    }
    for (const attribute of ['alt', 'aria-label', 'placeholder', 'content']) {
      const marker = `data-i18n-${attribute}`;
      for (const element of document.querySelectorAll(`[${marker}]`)) {
        element.setAttribute(attribute, t(element.getAttribute(marker)));
      }
    }
    for (const card of document.querySelectorAll('[data-i18n-search]')) {
      const key = card.dataset.i18nSearch;
      card.dataset.search = `${messages['zh-CN'][key]} ${messages.en[key]}`;
    }
    document.querySelector('meta[property="og:locale"]').content = language === 'en' ? 'en_US' : 'zh_CN';
    const label = t('language.trigger', { language: language === 'en' ? 'English' : '简体中文' });
    const trigger = document.querySelector('#language-trigger');
    trigger.setAttribute('aria-label', label);
    trigger.setAttribute('title', label);
    for (const option of document.querySelectorAll('[data-language]')) {
      option.setAttribute('aria-pressed', String(option.dataset.language === preference));
    }
    document.dispatchEvent(new CustomEvent('pasto:languagechange', { detail: { language } }));
  }

  function setPreference(value) {
    preference = isSupported(value) ? value : 'system';
    try {
      if (preference === 'system') localStorage.removeItem(storageKey);
      else localStorage.setItem(storageKey, preference);
    } catch { /* Keep the choice for this visit without requiring persistent storage. */ }
    applyLanguage();
  }

  window.PastoI18n = { t, get language() { return language; } };
  const switcher = document.querySelector('.language-switch');
  const trigger = document.querySelector('#language-trigger');
  for (const option of document.querySelectorAll('[data-language]')) {
    option.addEventListener('click', () => {
      setPreference(option.dataset.language);
      switcher.open = false;
      trigger.focus();
    });
  }
  document.addEventListener('click', event => {
    if (!switcher.contains(event.target)) switcher.open = false;
  });
  document.addEventListener('keydown', event => {
    if (event.key === 'Escape' && switcher.open) {
      switcher.open = false;
      trigger.focus();
    }
  });
  window.addEventListener('languagechange', () => { if (preference === 'system') applyLanguage(); });
  applyLanguage();
})();
