# 用 REA 反编译 Paste，做了个免费开源的 Pasto，支持分组迁移和 iCloud 同步

最近用 REA 反编译、分析了 Paste，再对照分析结果，用 Swift 重新实现了一些常用功能，做成了一个 Mac 剪贴板工具，叫 Pasto。项目已经开源，免费使用，不需要订阅。

Pasto 的底部卡片面板和操作习惯参考了 Paste。按 `⇧⌘V` 呼出面板，就能浏览和搜索之前复制的内容；常用的文字、链接可以放进分组，方便下次取用。

仓库里也保留了开发过程中的逆向分析和实现对照记录。如果你对 REA 或剪贴板工具的实现感兴趣，可以一起看看。

![Pasto 剪贴板面板](https://raw.githubusercontent.com/yingyanzhitong/pasto/main/docs/images/pasto-panel.png)

已经在用 Paste、存了不少常用内容的话，可以通过迁移入口导入本地分组和组内内容，保留分组颜色与顺序，换工具时不用重新整理。

iCloud 同步采用 iCloud Drive 文件同步，用于同步 Pasto 的历史记录和分组。默认关闭，需要时在「设置 → 通用」里开启。跨设备真实同步仍待完整验收。

目前支持 macOS 14 及以上，一个 DMG 同时兼容 Intel 和 Apple 芯片。交互细节和跨应用粘贴兼容性还在继续打磨，尚未完成全面验证。遇到问题可以在 GitHub 提 Issue，附上系统版本和复现步骤。

当前安装包使用临时签名，尚未经过 Apple 公证。更新后可能需要重新开启辅助功能授权。

## Paste 与 Pasto 功能对比

✅ 已提供 · ❌ 未提供

| 核心功能 | Paste | Pasto |
| --- | :---: | :---: |
| 剪贴板历史与内容预览 | ✅ | ✅ |
| 搜索与筛选 | ✅ | ✅ |
| 收藏分组 | ✅ | ✅ |
| 单条与批量复制、粘贴 | ✅ | ✅ |
| Stack 顺序粘贴 | ✅ | ✅ |
| 图片文字识别（OCR） | ✅ | ✅ |
| 自定义快捷键 | ✅ | ✅ |
| AI 工具接入（MCP） | ✅ | ✅ |
| 系统“快捷指令” | ✅ | ❌ |
| iCloud 同步 | ✅ | ✅ |
| iPhone / iPad 应用 | ✅ | ❌ |
| 分组共享与协作 | ✅ | ❌ |
| 联网链接预览 | ✅ | ❌ |

表中的 ✅ 表示已有实现，不代表完整交互和跨应用粘贴均已验证。Pasto 另提供前文提到的 Paste 本地分组迁移；iCloud 同步使用 iCloud Drive 文件同步，跨设备真实同步仍待完整验收。

Pasto 是独立实现，不隶属于 Paste 原厂。第三方材料的许可范围见仓库中的 NOTICE.md。

[官网](https://yingyanzhitong.github.io/pasto/) · [下载安装包](https://github.com/yingyanzhitong/pasto/releases/latest) · [GitHub 源码与逆向记录](https://github.com/yingyanzhitong/pasto) · [许可范围](https://github.com/yingyanzhitong/pasto/blob/main/NOTICE.md)
