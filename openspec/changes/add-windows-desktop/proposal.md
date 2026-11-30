## 背景与动机

Pasto 需要面向 Windows 10 和 Windows 11 提供响应迅速、滚动流畅的本地剪贴板工具。现有 Swift、AppKit、Core Data 实现依赖 macOS，需要独立的 Windows 系统接入与界面。

## 变更内容

- 新增 C#、WPF、Win32、SQLite 的 Windows 实现，首轮以 Windows 10 22H2 x64 和 Windows 11 x64 为验收基线。
- 按计划实现本地存储、事件采集、全局唤起、横向虚拟卡片、搜索、复制和直接粘贴的核心版本。
- 将分组、Stack、编辑、OCR、迁移与同步拆成后续阶段，分别记录实现与实机验收状态。
- 提供自包含 win-x64 构建命令、自动构建检查及兼容性和性能验收方法。
- 同步中英文 README 和官网，明确 Windows 开发状态及实际验证边界。

## 能力范围

### 新增能力

- `windows-clipboard`，事件驱动采集与恢复文本、富文本、图片、文件，支持本地持久化和重复内容更新。
- `windows-panel`，托盘常驻、全局快捷键、横向虚拟列表、分页搜索和目标窗口粘贴。
- `windows-delivery`，x64 自包含构建、隔离数据测试、系统兼容与性能验收。

### 修改能力

本次新增 Windows 能力，详细范围和分期记录于 `docs/WINDOWS_PORT_PLAN.md`。

## 影响范围

新增 `windows/`、Windows 构建工作流和计划文档。依赖 .NET 10 LTS、WPF、Microsoft.Data.Sqlite 和 Windows 系统 API。Windows 数据存于独立的本地应用数据目录。正式版兼容声明以 Windows 实测结果为依据。
