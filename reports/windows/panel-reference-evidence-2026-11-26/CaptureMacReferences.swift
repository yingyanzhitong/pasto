import AppKit
import Carbon
import Combine
import Foundation
import QuartzCore
import ScreenCaptureKit
import VisionKit
import PastoCore
import SwiftUI

@main
struct CaptureMacReferences {
    @MainActor static func main() async throws {
        let app = NSApplication.shared
        app.setActivationPolicy(.accessory)
        let originalForeground = NSWorkspace.shared.frontmostApplication?.processIdentifier
        let output = URL(fileURLWithPath: CommandLine.arguments[1], isDirectory: true)
        let directory = FileManager.default.temporaryDirectory.appendingPathComponent("PastoParity-" + UUID().uuidString)
        defer { try? FileManager.default.removeItem(at: directory) }
        let store = try ClipboardStore(directoryURL: directory)
        if ProcessInfo.processInfo.environment["PASTO_REFERENCE_PANEL_MATERIAL"] == "1" {
            let dark = ProcessInfo.processInfo.environment["PASTO_REFERENCE_PANEL_MATERIAL_DARK"] == "1"
            store.preferences.appearance = dark ? "dark" : "light"
            for title in ["外壳对照 02", "外壳对照 01"] {
                _ = try store.add(textRecord(title, at: .now))
            }
            try await capturePanelMaterial(ui: ReplicaUIController(store: store),
                                           originalForeground: originalForeground, output: output, dark: dark)
            return
        }
        let board = NSPasteboard(name: .init("PastoParity-" + UUID().uuidString))
        defer { board.releaseGlobally() }
        let png = try makeImage()
        let nativeImage = OriginalPasteboardItem()
        nativeImage.f_10037d8c8(png, forType: "public.png")
        let file = directory.appendingPathComponent("合成文件.txt")
        try Data("Synthetic data".utf8).write(to: file)
        let clock = Date()
        let items = [
            ClipboardItem(createdAt: clock, kind: .image, sourceName: "Pasto", payloads: ["public.png": png],
                imagePreviewMetadata: OriginalImagePreviewMetadataGenerator.f_100313548([nativeImage])),
            ClipboardItem(createdAt: clock.addingTimeInterval(-1), kind: .link, plainText: "https://example.com/pasto",
                sourceName: "测试应用", payloads: ["public.utf8-plain-text": Data("https://example.com/pasto".utf8)]),
            ClipboardItem(createdAt: clock.addingTimeInterval(-2), kind: .files, sourceName: "测试应用",
                payloads: ["public.file-url": Data(file.absoluteString.utf8)]),
            textRecord("虚拟卡片合成记录 0124", at: clock.addingTimeInterval(-3))
        ] + (0..<62).map { textRecord("虚拟卡片合成记录 " + String(format: "%04d", 123 - $0), at: clock.addingTimeInterval(-10 - Double($0))) }
        let testingCaptureBurst = ProcessInfo.processInfo.environment["PASTO_REFERENCE_CAPTURE_BURST"] == "1"
        let testingSourceAccents = ProcessInfo.processInfo.environment["PASTO_REFERENCE_SOURCE_ACCENTS"] == "1"
        let testingHistoryDrop = ProcessInfo.processInfo.environment["PASTO_REFERENCE_HISTORY_DROP"] == "1"
        let testingDropRetention = ProcessInfo.processInfo.environment["PASTO_REFERENCE_DROP_RETENTION"] == "1"
        let testingHistoryTabMenu = ProcessInfo.processInfo.environment["PASTO_REFERENCE_HISTORY_TAB_MENU"] == "1"
        let automaticRetentionState = ProcessInfo.processInfo.environment["PASTO_REFERENCE_AUTO_RETENTION"]
        let testingAutomaticRetention = automaticRetentionState == "before" || automaticRetentionState == "after"
        if testingHistoryTabMenu {
            _ = try store.add(textRecord("标签对照 · 第一张卡片", at: clock.addingTimeInterval(-1)))
            _ = try store.add(textRecord("标签对照 · 第二张卡片", at: clock))
        } else if !testingCaptureBurst && !testingSourceAccents && !testingHistoryDrop && !testingDropRetention && !testingAutomaticRetention {
            for item in items.reversed() { _ = try store.add(item) }
        }
        let groups = ["分组内排序 A", "分组内排序 B", "分组内排序 C"]
        let group = try store.createPinboard(name: "点击卡片提交", colorHex: "#FF453A")
        var groupIDs: [UUID] = []
        for name in groups.reversed() {
            groupIDs.insert(try store.createIntentText(name, destination: .pinboard(group.id)).id, at: 0)
        }
        var automaticRetentionIDs: [UUID] = []
        if testingAutomaticRetention {
            if let initial = store.tabListTarget(identifier: group.id.uuidString) { try store.removeList(initial) }
            store.preferences.historyRetentionDays = 0
            try store.save()
            let source = try store.createPinboard(name: "自动清理对照", colorHex: "#FF383C")
            let ordinary = try store.add(textRecord("过期未分组卡片", at: clock.addingTimeInterval(-172_800)))
            let protected = try store.add(textRecord("过期已分组卡片", at: clock.addingTimeInterval(-172_799)))
            try store.assign(orderedIDs: [protected], to: source.id)
            let recent = try store.add(textRecord("原剪贴板卡片", at: clock))
            automaticRetentionIDs = [recent, protected, ordinary]
            if automaticRetentionState == "after" {
                store.preferences.historyRetentionDays = 1
                try store.save()
                guard !store.items.contains(where: { $0.id == ordinary }),
                      store.items.contains(where: { $0.id == protected && $0.isInHistory && $0.pinboardIDs.contains(source.id) }) else {
                    throw CaptureError("清理后未保留分组旧卡片")
                }
                automaticRetentionIDs.removeLast()
            }
        }
        let ui = ReplicaUIController(store: store)
        ui.pasteboard = board
        if ProcessInfo.processInfo.environment["PASTO_REFERENCE_STACK_OCCURRENCES"] == "1" {
            try await captureStackOccurrences(ui: ui, originalForeground: originalForeground, output: output)
            return
        }
        if ProcessInfo.processInfo.environment["PASTO_REFERENCE_STACK_FILE_ROWS"] == "1" {
            try await captureStackOccurrences(ui: ui, originalForeground: originalForeground, output: output,
                fileRows: true)
            return
        }
        if ProcessInfo.processInfo.environment["PASTO_REFERENCE_STACK_REVERSE"] == "1" {
            try await captureStackOccurrences(ui: ui, originalForeground: originalForeground, output: output,
                reversal: true)
            return
        }
        if ProcessInfo.processInfo.environment["PASTO_REFERENCE_STACK_SCROLL"] == "1" {
            try await captureStackScrolling(ui: ui, originalForeground: originalForeground, output: output)
            return
        }
        if ProcessInfo.processInfo.environment["PASTO_REFERENCE_STACK_VIEWPORT"] == "1" {
            try await captureStackScrolling(ui: ui, originalForeground: originalForeground, output: output,
                mutations: true)
            return
        }
        if ProcessInfo.processInfo.environment["PASTO_REFERENCE_STACK_PLACEMENT"] == "1" {
            try await captureStackPlacement(ui: ui, originalForeground: originalForeground, output: output)
            return
        }
        if ProcessInfo.processInfo.environment["PASTO_REFERENCE_STACK_BURST"] == "1" {
            try await captureStackBurst(ui: ui, pasteboard: board, originalForeground: originalForeground, output: output)
            return
        }
        if ProcessInfo.processInfo.environment["PASTO_REFERENCE_STACK_RESERVATION"] == "1" {
            try await captureStackBurst(ui: ui, pasteboard: board, originalForeground: originalForeground, output: output,
                reverseAfterSelection: true)
            return
        }
        if ProcessInfo.processInfo.environment["PASTO_REFERENCE_STACK_FOCUS"] == "1" {
            try await captureStackFocus(ui: ui, pasteboard: board, originalForeground: originalForeground, output: output)
            return
        }
        let state = ui.state
        let panel = ui.panel
        defer { panel.orderOut(nil) }
        panel.appearance = NSAppearance(named: .aqua)
        guard let screen = NSScreen.main, let view = panel.contentView else { throw CaptureError("没有原生面板") }
        panel.minSize = .zero
        panel.maxSize = NSSize(width: 10000, height: 10000)
        panel.setFrame(NSRect(x: screen.frame.maxX + 200, y: screen.frame.maxY + 200, width: 1456, height: 332), display: false)
        panel.orderBack(nil)
        try await settle(view)
        if testingAutomaticRetention, let phase = automaticRetentionState {
            state.chooseBoard(nil)
            try await waitFor { state.visibleItems.map(\.id) == automaticRetentionIDs }
            try await settle(view)
            try await capture(view, at: output.appendingPathComponent("auto-retention-\(phase).png"))
            try verifyBackground(panel, originalForeground)
            print("macOS retention reference \(phase) verified \(automaticRetentionIDs.count) history items.")
            return
        }
        if testingDropRetention {
            if let initial = store.tabListTarget(identifier: group.id.uuidString) { try store.removeList(initial) }
            store.preferences.historyRetentionDays = 1
            try store.save()
            let source = try store.createPinboard(name: "保留期限对照", colorHex: "#FF383C")
            let expiry = Date().addingTimeInterval(8)
            let expired = try store.add(textRecord("过期未分组卡片", at: expiry.addingTimeInterval(-86_400)))
            let protected = try store.add(textRecord("过期已分组卡片", at: expiry.addingTimeInterval(-86_399)))
            try store.assign(orderedIDs: [protected], to: source.id)
            let fresh = try store.add(textRecord("原剪贴板卡片", at: .now))
            let restore = try store.createIntentText("拖回置顶卡片", destination: .pinboard(source.id))
            guard let history = store.tabListTarget(identifier: ClipboardStore.historyListIdentifier) else {
                throw CaptureError("缺少剪贴板标签")
            }
            state.chooseBoard(nil)
            let before = [fresh, protected, expired]
            try await waitFor { state.visibleItems.map(\.id) == before }
            try await Task.sleep(for: .seconds(max(0, expiry.addingTimeInterval(1.2).timeIntervalSinceNow)))
            try await settle(view)
            guard state.visibleItems.map(\.id) == before else { throw CaptureError("拖回前历史已提前清理") }
            try await capture(view, at: output.appendingPathComponent("history-retention-before.png"))
            state.chooseBoard(source.id)
            try await waitFor { state.visibleItems.first?.id == restore.id }
            state.select(restore)
            state.dropItems(identifiers: [restore.nativeIdentifier ?? restore.id.uuidString], to: history)
            try await waitFor { store.items.contains { $0.id == restore.id && $0.isInHistory } }
            guard state.orderedSelectionIDs == [restore.id], store.items.contains(where: {
                $0.id == protected && $0.isInHistory && $0.pinboardIDs.contains(source.id)
            }) else { throw CaptureError("拖回后未保留分组选区或过期分组卡片") }
            state.chooseBoard(nil)
            try await waitFor { state.visibleItems.map(\.id) == [restore.id, fresh, protected] }
            try await settle(view)
            try await capture(view, at: output.appendingPathComponent("history-retention-after.png"))
            try verifyBackground(panel, originalForeground)
            print("macOS history drop with one-day retention kept the grouped record and removed only the expired ungrouped record.")
            return
        }
        if testingHistoryDrop {
            if let initial = store.tabListTarget(identifier: group.id.uuidString) { try store.removeList(initial) }
            let source = try store.createPinboard(name: "拖回对照组", colorHex: "#FF383C")
            let third = try store.createIntentText("分组卡片 C", destination: .pinboard(source.id)).id
            let second = try store.createIntentText("分组卡片 B", destination: .pinboard(source.id)).id
            let first = try store.createIntentText("分组卡片 A", destination: .pinboard(source.id)).id
            let previous = try store.add(textRecord("原剪贴板卡片", at: clock))
            guard let history = store.tabListTarget(identifier: ClipboardStore.historyListIdentifier) else {
                throw CaptureError("缺少剪贴板标签")
            }
            state.chooseBoard(source.id)
            try await waitFor { state.visibleItems.map(\.id) == [first, second, third] }
            try await settle(view)
            guard let picked = state.visibleItems.last?.item(), let neighbor = state.visibleItems[1].item() else {
                throw CaptureError("缺少拖动卡片")
            }
            state.select(picked)
            state.select(neighbor, modifiers: .shift)
            try await settle(view)
            guard state.orderedSelectionIDs == [third, second] else { throw CaptureError("拖回前的分组选区顺序错误") }
            try await capture(view, at: output.appendingPathComponent("history-drop-group-before.png"))
            state.dropItems(identifiers: [picked.nativeIdentifier ?? third.uuidString,
                                          neighbor.nativeIdentifier ?? second.uuidString], to: history)
            try await waitFor { state.visibleItems.map(\.id) == [first, second, third] }
            try await settle(view)
            guard state.orderedSelectionIDs == [third, second] else { throw CaptureError("拖回历史时分组选区改变") }
            try await capture(view, at: output.appendingPathComponent("history-drop-group-after.png"))
            state.chooseBoard(nil)
            try await waitFor { state.visibleItems.map(\.id) == [third, second, previous] }
            try await settle(view)
            try await capture(view, at: output.appendingPathComponent("history-drop-history-after.png"))
            try verifyBackground(panel, originalForeground)
            print("macOS history drop: selection C, B; group A, B, C; history C, B, previous.")
            return
        }
        if ProcessInfo.processInfo.environment["PASTO_REFERENCE_FILE_CARD_CAPTIONS"] == "1" {
            let short = URL(fileURLWithPath: "/Pasto.txt")
            let long = directory.appendingPathComponent("临时资料/已经归档/跨平台验收/剪贴板路径对照/归档报告 2026-11.txt")
            let fixtures = [[short, long], [short], [long]]
            let ids = try fixtures.map { urls in
                let encoded = try JSONEncoder().encode(urls.map { ["public.file-url": Data($0.absoluteString.utf8)] })
                return try store.add(ClipboardItem(kind: .files, sourceName: "测试应用",
                    payloads: ["com.pastereplica.internal.items+json": encoded]))
            }
            try await settle(view)
            guard state.visibleItems.prefix(3).map(\.id) == Array(ids.reversed()) else {
                throw CaptureError("文件卡片排序与合成样本不一致")
            }
            if let item = state.visibleItems.first?.item() { state.select(item) }
            for (name, height) in [("regular", 332.0), ("compact", 244.0)] {
                var frame = panel.frame
                frame.size = NSSize(width: 830, height: height)
                panel.setFrame(frame, display: false)
                try await settle(view)
                try await capture(view, at: output.appendingPathComponent("file-card-captions-\(name).png"))
            }
            try verifyBackground(panel, originalForeground)
            return
        }
        if let path = ProcessInfo.processInfo.environment["PASTO_REFERENCE_PDF_CARD_FILE"] {
            let file = directory.appendingPathComponent("PDF 首页缩略图.pdf")
            try FileManager.default.copyItem(at: URL(fileURLWithPath: path), to: file)
            let missing = directory.appendingPathComponent("无法读取的 PDF.pdf")
            let unavailable = try store.add(ClipboardItem(kind: .files, sourceName: "测试应用",
                payloads: ["public.file-url": Data(missing.absoluteString.utf8)]))
            let available = try store.add(ClipboardItem(kind: .files, sourceName: "测试应用",
                payloads: ["public.file-url": Data(file.absoluteString.utf8)]))
            try await settle(view)
            guard state.visibleItems.prefix(2).map(\.id) == [available, unavailable],
                  let item = state.visibleItems.first?.item(),
                  item.decodedFilePreviewMetadata?.previewData != nil else {
                throw CaptureError("缺少 PDF 卡片或原生缩略图")
            }
            state.select(item)
            if ProcessInfo.processInfo.environment["PASTO_REFERENCE_PDF_CARD_RELOAD"] == "1" {
                var frame = panel.frame
                frame.size = NSSize(width: 680, height: 332)
                panel.setFrame(frame, display: false)
                try await settle(view)
                try await capture(view, at: output.appendingPathComponent("file-card-reload-before.png"))
                panel.orderOut(nil)
                try FileManager.default.moveItem(at: file, to: file.appendingPathExtension("moved"))
                let reloadedStore = try ClipboardStore(directoryURL: directory)
                let reloadedUI = ReplicaUIController(store: reloadedStore)
                let reloaded = reloadedUI.panel
                defer { reloaded.orderOut(nil) }
                reloaded.appearance = NSAppearance(named: .aqua)
                reloaded.minSize = .zero
                reloaded.maxSize = NSSize(width: 10000, height: 10000)
                reloaded.setFrame(frame, display: false)
                reloaded.orderBack(nil)
                try await waitFor { reloadedUI.state.visibleItems.first?.id == available }
                guard let reloadedView = reloaded.contentView,
                    let restored = reloadedUI.state.visibleItems.first?.item(),
                    restored.decodedFilePreviewMetadata?.previewData == item.decodedFilePreviewMetadata?.previewData,
                    !FileManager.default.fileExists(atPath: file.path) else {
                    throw CaptureError("从同一个持久库重开后缺少原缩略图")
                }
                reloadedUI.state.select(restored)
                let captureInitialLayout = ProcessInfo.processInfo.environment["PASTO_REFERENCE_FILE_FIRST_FRAME"] == "1"
                if captureInitialLayout {
                    reloaded.setFrame(frame, display: false)
                    reloadedView.layoutSubtreeIfNeeded()
                    reloadedView.displayIfNeeded()
                    try await capture(reloadedView, at: output.appendingPathComponent("file-card-first-layout.png"))
                    try await waitFor { cardTitle(in: reloadedView, id: available)?.window === reloaded }
                    reloaded.setFrame(frame, display: false)
                    reloadedView.layoutSubtreeIfNeeded()
                    reloadedView.displayIfNeeded()
                    try await capture(reloadedView, at: output.appendingPathComponent("file-card-first-card.png"))
                }
                try await settle(reloadedView)
                reloaded.setFrame(frame, display: false)
                try await settle(reloadedView)
                guard abs(reloadedView.bounds.width - frame.width) < 1 else {
                    throw CaptureError("重开的参考窗口没有恢复取证宽度")
                }
                try await capture(reloadedView, at: output.appendingPathComponent(
                    captureInitialLayout ? "file-card-settled-layout.png" : "file-card-reload-after.png"))
                try verifyBackground(reloaded, originalForeground)
                return
            }
            if ProcessInfo.processInfo.environment["PASTO_REFERENCE_PDF_CARD_REVISIT"] == "1" {
                var frame = panel.frame
                frame.size = NSSize(width: 680, height: 332)
                panel.setFrame(frame, display: false)
                try await settle(view)
                try await capture(view, at: output.appendingPathComponent("file-card-revisit-before.png"))
                guard let groupTab = tab(in: view, title: group.name), groupTab.accessibilityPerformPress() else {
                    throw CaptureError("无法进入原生分组")
                }
                try await waitFor { !state.visibleItems.contains(where: { $0.id == available }) }
                try FileManager.default.moveItem(at: file, to: file.appendingPathExtension("moved"))
                guard let historyTab = tab(in: view, title: "剪贴板"), historyTab.accessibilityPerformPress() else {
                    throw CaptureError("无法返回原生剪贴板")
                }
                try await waitFor { state.visibleItems.first?.id == available }
                guard state.visibleItems.first?.item()?.decodedFilePreviewMetadata?.previewData == item.decodedFilePreviewMetadata?.previewData,
                    !FileManager.default.fileExists(atPath: file.path) else {
                    throw CaptureError("原生记录未保留之前的缩略图")
                }
                state.select(item)
                try await settle(view)
                try await capture(view, at: output.appendingPathComponent("file-card-revisit-returned.png"))
                try verifyBackground(panel, originalForeground)
                return
            }
            for (size, height) in [("regular", 332.0), ("compact", 244.0)] {
                var frame = panel.frame
                frame.size = NSSize(width: 680, height: height)
                panel.setFrame(frame, display: false)
                try await settle(view)
                try await capture(view, at: output.appendingPathComponent("pdf-card-\(size).png"))
            }
            try verifyBackground(panel, originalForeground)
            return
        }
        if ProcessInfo.processInfo.environment["PASTO_REFERENCE_FILE_PREVIEW"] == "1" {
            try await captureFilePreview(store: store, state: state, panel: panel, screen: screen, output: output)
            return
        }
        if ProcessInfo.processInfo.environment["PASTO_REFERENCE_LINK_PREVIEW"] == "1" {
            try await captureLinkPreview(store: store, state: state, panel: panel, screen: screen,
                originalForeground: originalForeground, output: output)
            return
        }
        if ProcessInfo.processInfo.environment["PASTO_REFERENCE_PREVIEW_HEADER"] == "1" {
            try await captureDetachedPreview(store: store, state: state, panel: panel,
                originalForeground: originalForeground, output: output, captureHeader: true)
            return
        }
        if ProcessInfo.processInfo.environment["PASTO_REFERENCE_PREVIEW_THEME"] == "1" {
            try await capturePreviewAppearance(state: state, panel: panel, screen: screen,
                originalForeground: originalForeground, output: output,
                richPalette: ProcessInfo.processInfo.environment["PASTO_REFERENCE_RICH_PALETTE"] == "1")
            return
        }
        if ProcessInfo.processInfo.environment["PASTO_REFERENCE_PASTE_PRESS"] == "1" {
            try await capturePastePress(ui: ui, board: board, view: view, originalForeground: originalForeground, output: output)
            return
        }
        if ProcessInfo.processInfo.environment["PASTO_REFERENCE_PANEL_DARK"] == "1" {
            try await captureDarkPanel(state: state, group: group, panel: panel, view: view,
                originalForeground: originalForeground, output: output)
            return
        }
        let testingReversal = ProcessInfo.processInfo.environment["PASTO_REFERENCE_PANEL_REVERSAL"] == "1"
        if testingReversal || ProcessInfo.processInfo.environment["PASTO_REFERENCE_PANEL_MOTION"] == "1" {
            try await capturePanelMotion(ui: ui, view: view, originalForeground: originalForeground, output: output,
                reversal: testingReversal)
            return
        }
        if ProcessInfo.processInfo.environment["PASTO_REFERENCE_GROUP_KEYS"] == "1" {
            if let target = store.tabListTarget(identifier: group.id.uuidString) { try store.removeList(target) }
            try await captureGroupKeys(ui: ui, view: view, originalForeground: originalForeground, output: output)
            return
        }
        if ProcessInfo.processInfo.environment["PASTO_REFERENCE_GROUP_TITLE_DOUBLE_CLICK"] == "1" {
            if let target = store.tabListTarget(identifier: group.id.uuidString) { try store.removeList(target) }
            try await captureGroupTitleDoubleClick(ui: ui, view: view, originalForeground: originalForeground, output: output)
            return
        }
        if ProcessInfo.processInfo.environment["PASTO_REFERENCE_GROUP_COLOR_ALLOCATION"] == "1" {
            if let target = store.tabListTarget(identifier: group.id.uuidString) { try store.removeList(target) }
            try await captureGroupColorAllocation(ui: ui, view: view, originalForeground: originalForeground, output: output)
            return
        }
        if ProcessInfo.processInfo.environment["PASTO_REFERENCE_GROUP_PALETTE"] == "1" {
            try await captureGroupPalette(at: output)
            try verifyBackground(panel, originalForeground)
            return
        }
        if ProcessInfo.processInfo.environment["PASTO_REFERENCE_GROUP_MENU"] == "1" {
            try await verifyGroupMenu(ui: ui, view: view, originalForeground: originalForeground)
            return
        }
        if testingHistoryTabMenu {
            if let target = store.tabListTarget(identifier: group.id.uuidString) { try store.removeList(target) }
            try await captureHistoryTabMenu(ui: ui, view: view, originalForeground: originalForeground, output: output)
            return
        }
        if ProcessInfo.processInfo.environment["PASTO_REFERENCE_GROUP_DROP"] == "1" {
            if let initial = store.tabListTarget(identifier: group.id.uuidString) { try store.removeList(initial) }
            let target = try store.createPinboard(name: "拖入对照组", colorHex: "#FF383C")
            let first = try store.add(textRecord("拖入对照 A", at: clock.addingTimeInterval(-1)))
            let second = try store.add(textRecord("拖入对照 B", at: clock))
            let existing = try store.createIntentText("分组原有卡片", destination: .pinboard(target.id)).id
            guard let list = store.tabListTarget(identifier: target.id.uuidString) else {
                throw CaptureError("缺少目标分组")
            }
            state.chooseBoard(nil)
            try await waitFor { state.visibleItems.contains(where: { $0.id == first }) }
            try await settle(view)
            guard let index = state.visibleItems.firstIndex(where: { $0.id == first }),
                  let collection = state.collectionOwner else { throw CaptureError("找不到历史卡片") }
            var reference: (ClipboardRestoreItem, NSView)?
            collection.previewItem(at: index) { reference = ($0, $1) }
            guard let (item, anchor) = reference, item.id == first else { throw CaptureError("找不到原生预览锚点") }
            let preview = makeOriginalReplicaNativePreview(state: state, input: item)
            let registry = OriginalPreviewWindowRegistry()
            let popover = OriginalPreviewPopover(registry: registry, isScreenSharingContentVisible: { true },
                visibilityChanges: Empty<Bool, Never>().eraseToAnyPublisher())
            popover.makeContentView = { makeOriginalReplicaNativePreview(state: state, input: $0) }
            defer { popover.close() }
            popover.show(itemIdentity: item.previewIdentity, itemIdentifier: item.previewIdentifier, input: item,
                contentView: preview, relativeTo: anchor)
            guard let window = popover.detachableWindow(for: popover) as? OriginalPreviewWindow,
                  let detached = window.contentViewController?.view as? OriginalItemPreviewView,
                  let controls = detached.previewHeader.subviews.compactMap({ $0 as? NSStackView }).first,
                  let pin = controls.arrangedSubviews.first as? OriginalToolbarButton else {
                throw CaptureError("缺少独立预览分组按钮")
            }
            defer { window.close() }
            window.setContentSize(detached.frame.size)
            try await settle(detached)
            let body = detached.itemContentView
            try await waitFor { pin.symbol == "circle.dashed" }
            try await capture(detached, at: output.appendingPathComponent("group-drop-preview-before.png"))
            state.chooseBoard(target.id)
            try await waitFor { state.visibleItems.map(\.id) == [existing] }
            try await settle(view)
            try await capture(view, at: output.appendingPathComponent("group-drop-before.png"))
            state.dropItems(identifiers: [second.uuidString, first.uuidString], to: list)
            try await waitFor { state.visibleItems.map(\.id) == [first, second, existing] }
            try await settle(view)
            try await waitFor { pin.symbol == "circle.fill" }
            guard window.contentViewController?.view === detached, detached.itemContentView === body else {
                throw CaptureError("拖入分组后独立预览未保留窗口或正文")
            }
            try await settle(detached)
            try await capture(detached, at: output.appendingPathComponent("group-drop-preview-after.png"))
            try await capture(view, at: output.appendingPathComponent("group-drop-after.png"))
            try verifyBackground(panel, originalForeground)
            print("macOS group drop: B, A payload produced A, B, existing.")
            return
        }
        if ProcessInfo.processInfo.environment["PASTO_REFERENCE_GROUP_RECOLOR"] == "1" {
            if let target = store.tabListTarget(identifier: group.id.uuidString) { try store.removeList(target) }
            try await captureGroupRecolor(ui: ui, view: view, originalForeground: originalForeground, output: output)
            return
        }
        if ProcessInfo.processInfo.environment["PASTO_REFERENCE_CLOSED_CAPTURE"] == "1" {
            try await captureClosedCapture(ui: ui, store: store, board: board, panel: panel, view: view, output: output)
            return
        }
        if ProcessInfo.processInfo.environment["PASTO_REFERENCE_GROUP_REMOVAL"] == "1" {
            guard let setupGroup = store.tabListTarget(identifier: group.id.uuidString) else {
                throw CaptureError("找不到参考分组")
            }
            try store.removeList(setupGroup)
            try await captureGroupRemoval(store: store, state: state, panel: panel, view: view,
                originalForeground: originalForeground, output: output)
            return
        }
        if ProcessInfo.processInfo.environment["PASTO_REFERENCE_NEW_TEXT"] == "1" {
            try await captureNewText(store: store, state: state, group: group, panel: panel,
                panelView: view, screen: screen, originalForeground: originalForeground, output: output)
            return
        }
        if ProcessInfo.processInfo.environment["PASTO_REFERENCE_SELECTION_EDIT"] == "1" {
            try await captureSelectedEditors(store: store, state: state, file: file, panel: panel, panelView: view,
                screen: screen, originalForeground: originalForeground, output: output)
            return
        }
        let darkSettings = ProcessInfo.processInfo.environment["PASTO_REFERENCE_SETTINGS_DARK"] == "1"
        if ProcessInfo.processInfo.environment["PASTO_REFERENCE_SETTINGS_CLEAR"] == "1" {
            try await captureClearHistoryConfirmation(state: state, screen: screen, output: output,
                originalForeground: originalForeground)
            return
        }
        if darkSettings || ProcessInfo.processInfo.environment["PASTO_REFERENCE_SETTINGS_DETAIL"] == "1" ||
            ProcessInfo.processInfo.environment["PASTO_REFERENCE_SETTINGS_RETENTION"] == "1" {
            try await captureSettingsDetail(state: state, screen: screen, originalForeground: originalForeground,
                output: output, dark: darkSettings)
            return
        }
        if testingCaptureBurst {
            try await captureBurst(store: store, state: state, panel: panel, view: view, output: output)
            try verifyBackground(panel, originalForeground)
            print("macOS AppKit capture burst references captured.")
            return
        }
        if testingSourceAccents {
            try await captureSourceAccents(store: store, state: state, view: view, output: output)
            try verifyBackground(panel, originalForeground)
            return
        }
        if ProcessInfo.processInfo.environment["PASTO_REFERENCE_SEARCH_SUGGESTIONS"] == "1" {
            try await captureSearchSuggestionReference(screen: screen, originalForeground: originalForeground, output: output)
            return
        }
        if ProcessInfo.processInfo.environment["PASTO_REFERENCE_SEARCH_HISTORY"] == "1" {
            try await captureSearchEditHistory(store: store, screen: screen, originalForeground: originalForeground, output: output)
            return
        }
        if ProcessInfo.processInfo.environment["PASTO_REFERENCE_DETACHED_PREVIEW"] == "1" {
            try await captureDetachedPreview(store: store, state: state, panel: panel,
                originalForeground: originalForeground, output: output)
            return
        }
        if ProcessInfo.processInfo.environment["PASTO_REFERENCE_PREVIEW_TITLE"] == "1" {
            try await captureDetachedPreview(store: store, state: state, panel: panel,
                originalForeground: originalForeground, output: output, captureTitles: true)
            return
        }
        if ProcessInfo.processInfo.environment["PASTO_REFERENCE_PREVIEW_GROUP"] == "1" {
            try await captureDetachedPreview(store: store, state: state, panel: panel,
                originalForeground: originalForeground, output: output, captureGroups: true)
            return
        }
        if ProcessInfo.processInfo.environment["PASTO_REFERENCE_PREVIEW_SHARE"] == "1" {
            try verifyPreviewShareFormats(file: file, png: png)
            try await captureDetachedPreview(store: store, state: state, panel: panel,
                originalForeground: originalForeground, output: output, captureShare: true)
            return
        }
        if ProcessInfo.processInfo.environment["PASTO_REFERENCE_IMAGE_ROTATION"] == "1" {
            try await captureImageRotation(store: store, state: state, panel: panel,
                originalForeground: originalForeground, output: output)
            return
        }
        if ProcessInfo.processInfo.environment["PASTO_REFERENCE_IMAGE_ZOOM"] == "1" {
            try await captureImageZoom(screen: screen, originalForeground: originalForeground, output: output)
            return
        }
        if ProcessInfo.processInfo.environment["PASTO_REFERENCE_IMAGE_TEXT"] == "1" {
            try await captureImageText(screen: screen, originalForeground: originalForeground, output: output)
            return
        }
        if ProcessInfo.processInfo.environment["PASTO_REFERENCE_IMAGE_LINKS"] == "1" {
            try await captureImageLinks(screen: screen, originalForeground: originalForeground, output: output)
            return
        }
        if ProcessInfo.processInfo.environment["PASTO_REFERENCE_FINE_WHEEL"] == "1" {
            guard let collection = state.collectionOwner,
                  let scroll = collection.subviews.compactMap({ $0 as? NSScrollView }).first else {
                throw CaptureError("缺少原生滚轮参考的滚动区域")
            }
            scroll.contentView.bounds.origin.x = 512
            try await settle(view)
            let original = scroll.contentView.bounds.origin
            try await capture(view, at: output.appendingPathComponent("wheel-fine-before.png"))
            // The background window has no WindowServer scroll-wheel event stream.
            scroll.contentView.bounds.origin.x += 16
            try await settle(view)
            let offset = scroll.contentView.bounds.origin
            guard abs(offset.x - original.x - 16) < 1, offset.y == original.y else {
                throw CaptureError("原生参考视图未达到目标横向位置")
            }
            try await capture(view, at: output.appendingPathComponent("wheel-fine-after.png"))
            try verifyBackground(panel, originalForeground)
            print("macOS 原生视图横向位置 \(original.x) → \(offset.x)")
            return
        }
        if ProcessInfo.processInfo.environment["PASTO_REFERENCE_DEEP_LOCATION"] == "1" {
            try await captureFarCards(store: store, state: state, panel: panel, view: view, output: output)
            try verifyBackground(panel, originalForeground)
            print("macOS AppKit deep location references captured.")
            return
        }
        if ProcessInfo.processInfo.environment["PASTO_REFERENCE_CARD_DATES"] == "1" {
            try await captureCardDates(store: store, state: state, panel: panel, view: view, output: output)
            try verifyBackground(panel, originalForeground)
            print("macOS AppKit card date references captured.")
            return
        }
        if ProcessInfo.processInfo.environment["PASTO_REFERENCE_COMPACT_MEDIA"] == "1" {
            guard state.visibleItems.prefix(4).map(\.id) == items.prefix(4).map(\.id) else {
                throw CaptureError("缺少图片、链接、文件、文本参考")
            }
            try await capture(view, at: output.appendingPathComponent("media-cards-regular.png"))
            var frame = panel.frame
            frame.size.height = 244
            panel.setFrame(frame, display: false)
            try await settle(view)
            guard view.bounds.height < 290 else { throw CaptureError("参考窗口没有切到紧凑尺寸") }
            try await capture(view, at: output.appendingPathComponent("media-cards-compact.png"))
            store.preferences.linkPreviewsEnabled = false
            try await settle(view)
            panel.setFrame(frame, display: false)
            try await settle(view)
            guard view.bounds.height < 290 else { throw CaptureError("关闭链接预览后未恢复紧凑尺寸") }
            try await capture(view, at: output.appendingPathComponent("media-cards-compact-link-off.png"))
            try verifyBackground(panel, originalForeground)
            print("macOS AppKit compact media references captured.")
            return
        }
        if ProcessInfo.processInfo.environment["PASTO_REFERENCE_SELECTION_OUTLINE"] == "1" {
            guard let collection = state.collectionOwner, panel.makeFirstResponder(collection),
                  let label = cardTitle(in: view, id: items[1].id) else {
                throw CaptureError("缺少原生卡片焦点或相邻卡片")
            }
            state.select(items[0])
            let point = label.convert(NSPoint(x: label.bounds.midX, y: label.bounds.midY), to: nil)
            let mouse = NSEvent.mouseEvent(with: .mouseMoved, location: point, modifierFlags: [],
                timestamp: ProcessInfo.processInfo.systemUptime, windowNumber: panel.windowNumber,
                context: nil, eventNumber: 0, clickCount: 0, pressure: 0)
            guard let mouse else { throw CaptureError("无法构造相邻卡片的悬停事件") }
            panel.acceptsMouseMovedEvents = true
            panel.sendEvent(mouse)
            try await settle(view)
            guard state.orderedSelectionIDs == [items[0].id] else { throw CaptureError("悬停修改了选区") }
            try await capture(view, at: output.appendingPathComponent("cards-selection-hover.png"))
            state.searchVisible = true
            state.query = "合成记录 0124"
            state.searchFocus = UUID()
            try await waitFor { state.visibleItems.map { $0.id } == [items[3].id] }
            state.select(items[3])
            try await settle(view)
            guard let field = searchField(in: view), panel.makeFirstResponder(field),
                  state.orderedSelectionIDs == [items[3].id] else {
                throw CaptureError("搜索焦点未保留原选区")
            }
            try await settle(view)
            try await capture(view, at: output.appendingPathComponent("cards-selection-search-focus.png"))
            try verifyBackground(panel, originalForeground)
            print("macOS AppKit selection outline references captured.")
            return
        }
        let history = state.visibleItems
        guard let imageIndex = history.firstIndex(where: { $0.id == items[0].id }),
              history.dropFirst(imageIndex).prefix(3).map(\.id) == items.prefix(3).map(\.id)
        else { throw CaptureError("多选测试的卡片顺序错误") }
        state.select(items[2])
        state.select(items[0], modifiers: .shift)
        try await settle(view)
        guard state.orderedSelectionIDs == [items[2].id, items[1].id, items[0].id] else { throw CaptureError("反向范围顺序错误") }
        try await capture(view, at: output.appendingPathComponent("cards-multi-selection-reverse.png"))
        state.select(items[3])
        try await settle(view)
        guard let nativePanel = panel as? ReplicaPanel, let openCollection = nativePanel.collectionFocusTarget,
              state.orderedSelectionIDs == [items[3].id], nativePanel.makeFirstResponder(openCollection),
              let openKey = NSEvent.keyEvent(with: .keyDown, location: .zero, modifierFlags: .command,
                  timestamp: ProcessInfo.processInfo.systemUptime, windowNumber: panel.windowNumber,
                  context: nil, characters: "o", charactersIgnoringModifiers: "o", isARepeat: false,
                  keyCode: UInt16(OriginalShortcutFunctions.f_1001e94d4("o"))),
              nativePanel.keyHandler?(openKey) == true else { throw CaptureError("原生打开快捷键未处理") }
        try await settle(view)
        guard panel.isVisible, state.orderedSelectionIDs == [items[3].id] else {
            throw CaptureError("尝试打开普通文本后未保留原选区")
        }
        try await capture(view, at: output.appendingPathComponent("card-open-unsupported.png"))
        state.chooseBoard(group.id)
        try await settle(view)
        guard state.visibleItems.map(\.id) == groupIDs else { throw CaptureError("组内初始排序错误") }
        guard let third = store.items.first(where: { $0.id == groupIDs[2] }) else { throw CaptureError("找不到被选中的合成卡片") }
        state.select(third)
        try await settle(view)
        try await capture(view, at: output.appendingPathComponent("group-card-order-before.png"))
        try store.reorderItems(ids: [groupIDs[2]], in: group.id, toOffset: 0)
        try await settle(view)
        guard state.visibleItems.map(\.id) == [groupIDs[2], groupIDs[0], groupIDs[1]],
              state.selection == Set([groupIDs[2]]) else { throw CaptureError("拖到分组首位后顺序或选择错误") }
        try await capture(view, at: output.appendingPathComponent("group-card-order-after.png"))
        try store.reorderItems(ids: [groupIDs[2]], in: group.id, toOffset: 3)
        try await settle(view)
        guard state.visibleItems.map(\.id) == groupIDs else { throw CaptureError("拖到分组末尾后顺序错误") }
        try await capture(view, at: output.appendingPathComponent("group-card-order-restored.png"))
        state.chooseBoard(nil)
        try await settle(view)
        state.searchVisible = true
        state.query = "合成记录 0124"
        state.searchFocus = UUID()
        try await waitFor { state.visibleItems.map(\.id) == [items[3].id] }
        try await settle(view)
        guard state.orderedSelectionIDs.isEmpty else { throw CaptureError("新命中的卡片被意外选中") }
        var pasteRequests = 0
        ui.pasteRestoreItemsHandler = { _, _, _ in pasteRequests += 1; return true }
        ui.pasteSelection(plainTextOnly: false)
        guard pasteRequests == 0 else { throw CaptureError("空选区触发了回贴") }
        try await capture(view, at: output.appendingPathComponent("search.png"))
        state.select(items[3])
        state.searchFocus = UUID()
        state.query = "合成记录"
        try await waitFor { state.visibleItems.count > 1 }
        try await settle(view)
        guard state.orderedSelectionIDs == [items[3].id] else { throw CaptureError("放宽搜索后丢失了原选区") }
        state.query = "合成记录 0124"
        try await waitFor { state.visibleItems.map(\.id) == [items[3].id] }
        try await settle(view)
        guard state.orderedSelectionIDs == [items[3].id] else { throw CaptureError("收窄搜索后丢失了原选区") }
        guard let field = searchField(in: view), panel.makeFirstResponder(field)
        else { throw CaptureError("无法将窗口内焦点交给搜索框") }
        try await settle(view)
        try await capture(view, at: output.appendingPathComponent("search-selection-retained.png"))
        let noMatch = "不存在的合成记录"
        state.query = noMatch
        try await waitFor { state.visibleItems.isEmpty }
        try await settle(view)
        try await capture(view, at: output.appendingPathComponent("empty.png"))
        state.query = "合成记录 0124"
        try await waitFor { state.visibleItems.map(\.id) == [items[3].id] }
        try await settle(view)
        guard state.orderedSelectionIDs.isEmpty else { throw CaptureError("从空结果恢复后意外选中了卡片") }
        try await capture(view, at: output.appendingPathComponent("search-selection-empty-return.png"))
        let oldest = items[items.count - 1]
        state.query = "合成记录 0062"
        try await waitFor { state.visibleItems.map(\.id) == [oldest.id] }
        try await settle(view)
        state.select(oldest)
        state.searchFocus = UUID()
        state.query = "合成记录"
        try await waitFor { state.visibleItems.count == 63 }
        try await settle(view)
        guard state.orderedSelectionIDs == [oldest.id], state.visibleItems.last?.id == oldest.id else {
            throw CaptureError("跨页结果中的选区错误")
        }
        guard let collection = state.collectionOwner,
              collection.previewAnchor(for: oldest.id, revealIfNeeded: true) != nil else {
            throw CaptureError("无法显示跨页选中的卡片")
        }
        panel.makeFirstResponder(collection)
        try await settle(view)
        try await capture(view, at: output.appendingPathComponent("search-selection-cross-page.png"))
        state.searchVisible = false
        state.query = ""
        try await waitFor { state.visibleItems.first?.id == items[0].id }
        try await settle(view)
        state.moveSelectionToBoundary(last: true)
        try await settle(view)
        guard state.orderedSelectionIDs == [oldest.id] else { throw CaptureError("跳到历史末尾时选区错误") }
        try await capture(view, at: output.appendingPathComponent("cards-end-of-history.png"))
        state.moveSelectionToBoundary(last: false, extending: true)
        try await settle(view)
        guard state.orderedSelectionIDs == items.reversed().map(\.id) else {
            throw CaptureError("从历史末尾反向扩展时顺序错误")
        }
        try await capture(view, at: output.appendingPathComponent("cards-shift-home-from-end.png"))
        let edge = items.indices.last { index in
            guard let offset = collection.horizontalOffsetForVisibleItem(items[index].id),
                  let cell = collection.previewAnchor(for: items[index].id, revealIfNeeded: false) else { return false }
            return offset >= 0 && offset + cell.frame.width <= collection.bounds.width
        }
        guard let edge, items.indices.contains(edge + 1) else { throw CaptureError("找不到视口右缘的卡片") }
        state.select(items[edge])
        try await settle(view)
        let start = collection.horizontalOffsetForVisibleItem(items[edge].id)
        try await capture(view, at: output.appendingPathComponent("keyboard-reveal-before.png"))
        state.moveSelection(1)
        // Render the destination in the offscreen view without waiting for a display-link frame.
        collection.revealSelection(state: state, itemID: items[edge + 1].id, animated: false) { _ in }
        try await waitFor {
            guard let start, let offset = collection.horizontalOffsetForVisibleItem(items[edge].id),
                  let next = collection.horizontalOffsetForVisibleItem(items[edge + 1].id),
                  let nextCell = collection.previewAnchor(for: items[edge + 1].id, revealIfNeeded: false) else { return false }
            return offset < start - 1 && next + nextCell.frame.width <= collection.bounds.width
        }
        try await settle(view)
        guard state.orderedSelectionIDs == [items[edge + 1].id] else { throw CaptureError("键盘滚动后选区错误") }
        try await capture(view, at: output.appendingPathComponent("keyboard-reveal-after.png"))
        var previewContent: OriginalItemPreviewView?
        collection.previewItem(at: edge + 1) { input, anchor in
            guard input.id == items[edge + 1].id, anchor.window === panel else { return }
            previewContent = makeOriginalReplicaNativePreview(state: state, input: input)
        }
        guard let previewContent else { throw CaptureError("原生预览未返回滚动后的卡片和锚点") }
        if ProcessInfo.processInfo.environment["PASTO_REFERENCE_VIEW_CAPTURE"] == "1" {
            let previewHost = NSWindow(contentRect: previewContent.frame, styleMask: .borderless,
                backing: .buffered, defer: false)
            previewHost.appearance = panel.appearance
            previewHost.contentView = previewContent
            try await settle(previewContent)
            try await capture(previewContent, at: output.appendingPathComponent("keyboard-preview-open-after-reveal.png"))
            guard !previewHost.isVisible else { throw CaptureError("预览参考窗意外显示") }
        }
        state.select(items[2])
        state.select(items[0], modifiers: .shift)
        ui.copySelection(plainTextOnly: true)
        guard board.string(forType: .string) == "https://example.com/pasto" else { throw CaptureError("私有剪贴板中的文本错误") }
        let light = try store.createIntentText("f8e9ac", destination: .history)
        let blue = try store.createIntentText("#00a3fF", destination: .history)
        guard light.kind == .color, blue.kind == .color else { throw CaptureError("原生颜色分类错误") }
        try await waitFor { state.visibleItems.prefix(2).map(\.id) == [blue.id, light.id] }
        try await settle(view)
        state.moveSelectionToBoundary(last: false)
        collection.revealSelection(state: state, itemID: blue.id, animated: false) { _ in }
        try await settle(view)
        try await capture(view, at: output.appendingPathComponent("color-cards.png"))
        var colorPreview: OriginalItemPreviewView?
        collection.previewItem(at: 0) { input, anchor in
            guard input.id == blue.id, anchor.window === panel else { return }
            colorPreview = makeOriginalReplicaNativePreview(state: state, input: input)
        }
        guard let colorPreview else { throw CaptureError("原生颜色预览未返回颜色记录") }
        if ProcessInfo.processInfo.environment["PASTO_REFERENCE_VIEW_CAPTURE"] == "1" {
            let colorHost = NSWindow(contentRect: colorPreview.frame, styleMask: .borderless, backing: .buffered, defer: false)
            colorHost.appearance = panel.appearance
            colorHost.contentView = colorPreview
            try await settle(colorPreview)
            try await capture(colorPreview, at: output.appendingPathComponent("color-preview.png"))
            guard !colorHost.isVisible else { throw CaptureError("颜色预览参考窗意外显示") }
            colorPreview.previewHeader.isHidden = true
            colorPreview.editorHeader.isHidden = false
            try await settle(colorPreview)
            try await capture(colorPreview, at: output.appendingPathComponent("color-edit.png"))
            let palette = NSColorPanel.shared
            palette.color = OriginalColorPreviewMetadataGenerator.color(0x00A3FF)
            guard !palette.isVisible, let paletteView = palette.contentView else { throw CaptureError("无法取得离屏调色板") }
            try await settle(paletteView)
            try await capture(paletteView, at: output.appendingPathComponent("color-picker.png"))
        }
        state.searchVisible = true
        let colorFilter = ReplicaSearchFilterChip.Selection.kind(.color)
        state.applySearchInput(nodes: [colorFilter.queryNode], text: "", filters: [colorFilter])
        try await waitFor { state.visibleItems.map(\.id) == [blue.id, light.id] }
        try await settle(view)
        try await capture(view, at: output.appendingPathComponent("color-search-filter.png"))
        let combinedFilters: [ReplicaSearchFilterChip.Selection] = [.kind(.image), colorFilter,
            .date(.init(title: "Today", range: OriginalSearchDateRanges.f_1002d7694()))]
        state.applySearchInput(nodes: combinedFilters.map(\.queryNode), text: "", filters: combinedFilters)
        try await waitFor { Set(state.visibleItems.map(\.id)) == Set([blue.id, light.id, items[0].id]) }
        try await settle(view)
        try await capture(view, at: output.appendingPathComponent("search-filter-combined.png"))
        try store.updateColorItem(id: blue.id, text: "#8A2BE2")
        try await waitFor { store.items.contains { $0.id == blue.id && $0.plainText == "#8A2BE2" } }
        state.searchVisible = false
        state.applySearchInput(nodes: [], text: "", filters: [])
        let thirdDeletion = try store.createIntentText("删除对照 C", destination: .history)
        let secondDeletion = try store.createIntentText("删除对照 B", destination: .history)
        let firstDeletion = try store.createIntentText("删除对照 A", destination: .history)
        try await waitFor {
            state.visibleItems.prefix(3).map(\.id) == [firstDeletion.id, secondDeletion.id, thirdDeletion.id]
        }
        try await settle(view)
        state.select(firstDeletion)
        state.select(secondDeletion, modifiers: .shift)
        state.deleteSelection()
        guard state.pendingItemDeletion?.ids == Set([firstDeletion.id, secondDeletion.id]) else {
            throw CaptureError("原生删除确认未保留选中记录")
        }
        try await settle(view)
        try await capture(view, at: output.appendingPathComponent("card-deletion-confirmation.png"))
        state.cancelItemDeletion()
        guard state.orderedSelectionIDs == [firstDeletion.id, secondDeletion.id] else { throw CaptureError("取消删除后选区错误") }
        try await settle(view)
        try await capture(view, at: output.appendingPathComponent("card-deletion-cancelled.png"))
        state.select(firstDeletion)
        state.deleteSelection()
        try await waitFor { state.orderedSelectionIDs == [secondDeletion.id] && state.visibleItems.first?.id == secondDeletion.id }
        try await settle(view)
        try await capture(view, at: output.appendingPathComponent("card-deletion-neighbor.png"))
        guard collection.renameSelection(state: state) else { throw CaptureError("原生行内重命名入口不可用") }
        try await settle(view)
        guard let titleView = cardTitle(in: view, id: secondDeletion.id), titleView.label.isEditing else {
            throw CaptureError("原生卡头未进入编辑状态")
        }
        try await capture(view, at: output.appendingPathComponent("card-title-inline.png"))
        titleView.label.f_1003d1cc0().f_10023b214("标题对照")
        titleView.label.f_1003d1dbc()
        try await waitFor { store.items.contains { $0.id == secondDeletion.id && $0.title == "标题对照" } }
        try await settle(view)
        try await capture(view, at: output.appendingPathComponent("card-title-renamed.png"))
        let copyID = try store.duplicateItem(id: secondDeletion.id)
        try await waitFor {
            state.visibleItems.first?.id == copyID &&
                store.items.contains { $0.id == copyID && $0.title == "标题对照" && $0.plainText == "删除对照 B" }
        }
        try await settle(view)
        try await capture(view, at: output.appendingPathComponent("card-duplicate.png"))
        let locationGroup = try store.createPinboard(name: "定位对照组")
        let locationCard = try store.createIntentText("定位同组专属", destination: .pinboard(locationGroup.id))
        for index in 0..<65 {
            _ = try store.createIntentText(String(format: "定位合成记录 %02d", index), destination: .pinboard(locationGroup.id))
        }
        state.searchVisible = true
        state.query = "定位同组专属"
        try await waitFor { state.visibleItems.map(\.id) == [locationCard.id] }
        try await settle(view)
        state.select(locationCard)
        panel.makeFirstResponder(collection)
        try await settle(view)
        let destinations = state.selectedItemTargetLists()
        guard destinations == [locationGroup.id] else { throw CaptureError("原生定位目标分组错误") }
        try await capture(view, at: output.appendingPathComponent("card-location-before.png"))
        state.pendingListFocus = .init(itemID: locationCard.id, pinboardID: locationGroup.id,
                                      horizontalOffset: collection.horizontalOffsetForVisibleItem(locationCard.id))
        state.chooseListForItemReveal(locationGroup.id)
        try await waitFor {
            state.query.isEmpty && state.pinboardID == locationGroup.id && state.visibleItems.count == 66 &&
                state.orderedSelectionIDs == [locationCard.id] && collection.horizontalOffsetForVisibleItem(locationCard.id) != nil
        }
        try await settle(view)
        try await capture(view, at: output.appendingPathComponent("card-location-after.png"))
        state.query = "合成记录 0124"
        state.searchFocus = UUID()
        try await waitFor { state.visibleItems.map(\.id) == [items[3].id] }
        try await settle(view)
        let queryBeforeGroupClick = state.searchQueryNodes
        guard let compactGroup = tab(in: view, title: "点击卡片提交"), compactGroup.isCollapsed,
              let compactHistory = tab(in: view, title: "剪贴板"), compactHistory.isCollapsed,
              compactGroup.accessibilityPerformPress() else { throw CaptureError("缺少原生紧凑标签") }
        try await waitFor { state.pinboardID == group.id && state.visibleItems.map(\.id) == [items[3].id] }
        try await settle(view)
        guard compactGroup.isCollapsed, !state.isSearchQueryEmpty, state.searchQueryNodes == queryBeforeGroupClick else {
            throw CaptureError("分组点击未保留查询")
        }
        try await capture(view, at: output.appendingPathComponent("search-compact-group-click.png"))
        guard compactHistory.accessibilityPerformPress() else { throw CaptureError("原生剪贴板标签无法点击") }
        try await waitFor { !state.searchVisible && state.query.isEmpty && state.pinboardID == nil && state.visibleItems.count > 1 }
        try await settle(view)
        guard !compactHistory.isCollapsed else { throw CaptureError("退出搜索后标签未展开") }
        try await capture(view, at: output.appendingPathComponent("search-compact-history-click.png"))
        state.searchVisible = true
        let boardFilter = ReplicaSearchFilterChip.Selection.pinboard(locationGroup.id.uuidString)
        state.applySearchInput(nodes: [boardFilter.queryNode], text: "", filters: [boardFilter])
        try await waitFor { state.visibleItems.count == 66 && state.visibleItems.contains { $0.id == locationCard.id } }
        try await settle(view)
        try await capture(view, at: output.appendingPathComponent("search-filter-group.png"))
        let firstHistory = try store.createIntentText("排序对照 历史 A", destination: .history)
        let firstSaved = try store.createIntentText("排序对照 分组 A", destination: .pinboard(locationGroup.id))
        let secondHistory = try store.createIntentText("排序对照 历史 B", destination: .history)
        let secondSaved = try store.createIntentText("排序对照 分组 B", destination: .pinboard(locationGroup.id))
        state.searchVisible = true
        state.applySearchInput(nodes: [.text("排序对照")], text: "排序对照", filters: [])
        try await waitFor { state.visibleItems.count == 4 }
        try await settle(view)
        let expectedOrder = [secondHistory.id, firstHistory.id, firstSaved.id, secondSaved.id]
        guard state.visibleItems.map(\.id) == expectedOrder else {
            let labels = [firstHistory.id: "历史 A", secondHistory.id: "历史 B", firstSaved.id: "分组 A", secondSaved.id: "分组 B"]
            throw CaptureError("原生混合搜索顺序为 \(state.visibleItems.compactMap { labels[$0.id] })")
        }
        try await capture(view, at: output.appendingPathComponent("search-mixed-order.png"))
        try verifyBackground(panel, originalForeground)
        print("macOS AppKit references captured. Drag states are driven by the original model operations.")
    }

    @MainActor static func captureClosedCapture(ui: ReplicaUIController, store: ClipboardStore, board: NSPasteboard,
        panel: NSWindow, view: NSView, output: URL) async throws {
        var gainedKeyWindow = false
        let observer = NotificationCenter.default.addObserver(forName: NSWindow.didBecomeKeyNotification,
            object: panel, queue: .main) { _ in
                MainActor.assumeIsolated { gainedKeyWindow = true }
            }
        defer { NotificationCenter.default.removeObserver(observer) }
        let suite = "local.pasto.closed-capture." + UUID().uuidString
        guard let defaults = UserDefaults(suiteName: suite) else { throw CaptureError("无法创建测试偏好") }
        defer { defaults.removePersistentDomain(forName: suite) }
        let monitor = ClipboardMonitor(store: store, pasteboard: board, initialChangeCount: 1, defaults: defaults)
        var lastID: UUID?
        monitor.onCapture = { lastID = $0 }
        func captureText(_ text: String) throws -> UUID {
            lastID = nil
            let item = OriginalPasteboardItem()
            item.f_10037e6b0(Data(text.utf8), forType: "public.utf8-plain-text")
            monitor.f_10037ae9c([item])
            guard let lastID else { throw CaptureError("具名剪贴板采集失败") }
            return lastID
        }
        let group = try store.createPinboard(name: "关闭复制对照", colorHex: "#FF3B30")
        let card = try store.createIntentText("关闭前的分组卡片", destination: .pinboard(group.id))
        let existingText = "关闭期间已存在文本"
        let existingID = try captureText(existingText)
        ui.state.chooseBoard(group.id)
        try await waitFor { ui.state.visibleItems.map(\.id) == [card.id] }
        try await settle(view)
        try await capture(view, at: output.appendingPathComponent("closed-capture-group.png"))
        ui.hidePanel()
        try await Task.sleep(for: .milliseconds(250))
        guard try captureText(existingText) == existingID, ui.state.pinboardID == group.id else {
            throw CaptureError("重复捕获意外离开当前分组")
        }
        try await settle(view)
        try await capture(view, at: output.appendingPathComponent("closed-capture-duplicate.png"))
        let incomingID = try captureText("关闭期间新复制文本")
        try await waitFor { ui.state.pinboardID == nil && ui.state.visibleItems.first?.id == incomingID }
        try await settle(view)
        try await capture(view, at: output.appendingPathComponent("closed-capture-history.png"))

        panel.orderBack(nil)
        ui.state.chooseBoard(group.id)
        ui.state.searchVisible = true
        ui.state.applySearchInput(nodes: [.text(existingText)], text: existingText, filters: [])
        try await settle(view)
        guard panel.isVisible && !ui.state.isCollectionSearchQueryEmpty else {
            throw CaptureError("未进入带搜索的收起前状态")
        }
        ui.hidePanel()
        try await Task.sleep(for: .milliseconds(10250))
        guard ui.state.isCollectionSearchQueryEmpty && !ui.state.searchVisible && ui.state.pinboardID == group.id else {
            throw CaptureError("原生收起计时未清除查询并保留分组")
        }
        try await settle(view)
        try await capture(view, at: output.appendingPathComponent("closed-search-expired.png"))
        guard !gainedKeyWindow && !panel.isKeyWindow && !NSApp.isActive else {
            throw CaptureError("参考面板进入了前台")
        }
        print("已验证重复捕获保留分组，新内容回到剪贴板并排在首位，收起 10 秒后清除查询。")
    }

    @MainActor static func capturePastePress(ui: ReplicaUIController, board: NSPasteboard, view: NSView,
        originalForeground: pid_t?, output: URL) async throws {
        let group = try ui.store.createPinboard(name: "双击对照", colorHex: "#FF453A")
        let targetText = "合成第二张卡片"
        let target = try ui.store.createIntentText(targetText, destination: .pinboard(group.id))
        let first = try ui.store.createIntentText("合成第一张卡片", destination: .pinboard(group.id))
        ui.state.chooseBoard(group.id)
        try await waitFor { ui.state.visibleItems.map(\.id) == [first.id, target.id] }
        try await settle(view)
        guard let collection = ui.state.collectionOwner, let anchor = collection.previewAnchor(for: target.id) else {
            throw CaptureError("找不到原生第二张卡片")
        }
        board.clearContents()
        let initialChange = board.changeCount
        var requests: [UUID] = []
        ui.pasteRestoreItemsHandler = { items, plain, _ in
            requests += items.map(\.id)
            do {
                try ui.store.writeToPasteboard(restoreItems: items, pasteboard: board, options: plain ? .plainText : [])
                return true
            } catch { return false }
        }
        defer { ui.pasteRestoreItemsHandler = nil }
        func event(_ type: NSEvent.EventType, count: Int, location: NSPoint) throws -> NSEvent {
            guard let event = NSEvent.mouseEvent(with: type, location: location, modifierFlags: [],
                timestamp: ProcessInfo.processInfo.systemUptime, windowNumber: ui.panel.windowNumber, context: nil,
                eventNumber: count, clickCount: count, pressure: type == .leftMouseDown ? 1 : 0) else {
                throw CaptureError("无法构造卡片鼠标事件")
            }
            return event
        }
        let point = anchor.convert(NSPoint(x: anchor.bounds.midX, y: anchor.bounds.midY), to: nil)
        collection.mouseDown(with: try event(.leftMouseDown, count: 1, location: point))
        collection.mouseUp(with: try event(.leftMouseUp, count: 1, location: point))
        guard requests.isEmpty && board.changeCount == initialChange else { throw CaptureError("首次点击意外提交") }
        try await capture(view, at: output.appendingPathComponent("paste-press-first-selection.png"))
        collection.mouseDown(with: try event(.leftMouseDown, count: 2, location: point))
        guard requests == [target.id] && board.string(forType: .string) == targetText else {
            throw CaptureError("第二次按下未立即提交命中的卡片")
        }
        let committedChange = board.changeCount
        let away = view.convert(NSPoint(x: 25, y: view.bounds.height - 15), to: nil)
        collection.mouseUp(with: try event(.leftMouseUp, count: 2, location: away))
        guard requests == [target.id] && board.changeCount == committedChange else {
            throw CaptureError("移出卡片松开改写了已提交的剪贴板")
        }
        try await capture(view, at: output.appendingPathComponent("paste-press-after-release.png"))
        try verifyBackground(ui.panel, originalForeground)
        print("AppKit commits the second card once on second mouse-down. Releasing elsewhere leaves the isolated pasteboard payload unchanged.")
    }

    @MainActor static func captureDarkPanel(state: ReplicaUIState, group: Pinboard, panel: NSPanel,
        view: NSView, originalForeground: pid_t?, output: URL) async throws {
        func save(_ name: String) async throws {
            try await settle(view)
            try await capture(view, at: output.appendingPathComponent("panel-\(name).png"))
        }
        state.store.preferences.appearance = "dark"
        panel.appearance = NSAppearance(named: .darkAqua)
        try await save("dark-history")
        state.chooseBoard(group.id)
        try await waitFor { state.pinboardID == group.id && state.visibleItems.count == 3 }
        try await save("dark-group")
        state.searchVisible = true
        let query = "合成记录 0124"
        state.applySearchInput(nodes: [.text(query)], text: query, filters: [])
        try await waitFor { state.visibleItems.count == 1 && state.visibleItems.first?.requiredItem().plainText?.contains("0124") == true }
        try await save("dark-search")
        let noResult = "深色空态合成关键词"
        state.applySearchInput(nodes: [.text(noResult)], text: noResult, filters: [])
        try await waitFor { state.visibleItems.isEmpty }
        try await save("dark-empty")
        state.store.preferences.appearance = "light"
        panel.appearance = NSAppearance(named: .aqua)
        try await save("light-empty")
        try verifyBackground(panel, originalForeground)
        print("Captured Mac history, group, search and empty states in Dark Aqua, then the same empty state in Aqua.")
    }

    @MainActor static func capturePanelMaterial(ui: ReplicaUIController, originalForeground: pid_t?,
                                                output: URL, dark: Bool) async throws {
        guard CGPreflightScreenCaptureAccess() else { throw CaptureError("屏幕捕获权限不可用") }
        guard let screen = NSScreen.screens.min(by: { $0.backingScaleFactor < $1.backingScaleFactor }),
              let displayNumber = screen.deviceDescription[NSDeviceDescriptionKey("NSScreenNumber")] as? NSNumber,
              let view = ui.panel.contentView else { throw CaptureError("缺少参考显示器或面板") }
        let width = min(1512, screen.visibleFrame.width - 48)
        let height: CGFloat = 332
        let frame = NSRect(x: floor(screen.visibleFrame.midX - width / 2), y: floor(screen.visibleFrame.midY - height / 2),
                           width: width, height: height)
        let panel = ui.panel
        // Drain the controller's pending appearance update before placing either window.
        try await settle(view)
        let matte = NSWindow(contentRect: frame, styleMask: .borderless, backing: .buffered, defer: false)
        matte.hasShadow = false
        matte.ignoresMouseEvents = true
        matte.level = .normal
        panel.ignoresMouseEvents = true
        panel.level = .normal
        panel.minSize = .zero
        panel.maxSize = NSSize(width: 10000, height: 10000)
        panel.setFrame(frame, display: true)
        let appearance: NSAppearance.Name = dark ? .darkAqua : .aqua
        panel.appearance = NSAppearance(named: appearance)
        let matteContent = NSView(frame: NSRect(origin: .zero, size: frame.size))
        func surface(_ red: Int, _ green: Int, _ blue: Int) -> CGColor {
            NSColor(srgbRed: CGFloat(red)/255, green: CGFloat(green)/255, blue: CGFloat(blue)/255, alpha: 1).cgColor
        }
        let swatchMode = ProcessInfo.processInfo.environment["PASTO_REFERENCE_PANEL_SWATCHES"]
        var phases: [(String, [CGColor])] = []
        if swatchMode != "1" {
            phases = [
                ("neutral", [surface(240, 240, 240), surface(16, 16, 16)]),
                ("split", [surface(20, 70, 150), surface(180, 120, 60)])
            ]
        }
        if swatchMode == "1" || swatchMode == "combined" {
            phases.append(("swatches", [
                surface(0, 0, 0), surface(64, 64, 64), surface(128, 128, 128), surface(192, 192, 192),
                surface(255, 255, 255), surface(255, 0, 0), surface(0, 255, 0), surface(0, 0, 255),
                surface(255, 255, 0), surface(0, 255, 255), surface(255, 0, 255), surface(128, 65, 168),
                surface(199, 114, 137), surface(61, 146, 104), surface(39, 69, 110), surface(186, 202, 213)
            ]))
        }
        matte.contentView = matteContent
        matte.orderBack(nil)
        panel.order(.above, relativeTo: matte.windowNumber)
        defer {
            panel.orderOut(nil)
            matte.orderOut(nil)
        }
        try await settle(view)
        guard panel.frame == frame, matte.frame == frame else {
            throw CaptureError("配对合成窗位置不一致，面板 \(panel.frame)，背景 \(matte.frame)")
        }
        guard view.effectiveAppearance.bestMatch(from: [.aqua, .darkAqua]) == appearance else {
            throw CaptureError("配对合成窗外观与请求不符")
        }
        let windows = try await SCShareableContent.excludingDesktopWindows(true, onScreenWindowsOnly: false)
        guard let display = windows.displays.first(where: { $0.displayID == displayNumber.uint32Value }),
              let panelWindow = windows.windows.first(where: { $0.windowID == CGWindowID(panel.windowNumber) }),
              let matteWindow = windows.windows.first(where: { $0.windowID == CGWindowID(matte.windowNumber) }) else {
            throw CaptureError("未找到两扇合成测试窗")
        }
        let config = SCStreamConfiguration()
        config.showsCursor = false
        config.ignoreShadowsDisplay = true
        config.colorSpaceName = CGColorSpace.sRGB
        config.sourceRect = CGRect(x: frame.minX - screen.frame.minX, y: screen.frame.maxY - frame.maxY,
                                   width: width, height: height)
        config.width = Int(width * screen.backingScaleFactor)
        config.height = Int(height * screen.backingScaleFactor)
        let matteOnly = SCContentFilter(display: display, including: [matteWindow])
        let composite = SCContentFilter(display: display, including: [panelWindow, matteWindow])
        print("Controlled matte \(matteWindow.frame), panel \(panelWindow.frame), visible \(panel.isVisible), view \(view.frame)")
        for (name, colors) in phases {
            for (index, color) in colors.enumerated() {
                let start = (CGFloat(index) * width / CGFloat(colors.count)).rounded()
                let end = (CGFloat(index + 1) * width / CGFloat(colors.count)).rounded()
                let tile = matteContent.subviews.indices.contains(index) ? matteContent.subviews[index] :
                    NSView(frame: .zero)
                tile.frame = NSRect(x: start, y: 0, width: end - start, height: height)
                tile.wantsLayer = true
                tile.layer?.backgroundColor = color
                if tile.superview == nil { matteContent.addSubview(tile) }
            }
            try await settle(matteContent)
            try verifyBackground(panel, originalForeground)
            var capturedMatte: Data?
            for (suffix, filter) in [("matte", matteOnly), ("composed", composite)] {
                let image = try await SCScreenshotManager.captureImage(contentFilter: filter, configuration: config)
                let bitmap = NSBitmapImageRep(cgImage: image)
                guard let png = bitmap.representation(using: .png, properties: [:]) else {
                    throw CaptureError("无法编码合成取证图")
                }
                if suffix == "matte" {
                    capturedMatte = png
                } else if png == capturedMatte {
                    throw CaptureError("配对合成帧缺少面板")
                }
                try png.write(to: output.appendingPathComponent("panel-material-\(name)-\(suffix).png"), options: .atomic)
            }
        }
        try verifyBackground(panel, originalForeground)
        print("Captured \(appearance.rawValue) matte and native panel for \(phases.map(\.0).joined(separator: ", ")) at \(config.width) x \(config.height), without activating either window.")
    }

    private struct MotionPoint: Encodable {
        let elapsedMilliseconds: Double
        let displacementPoints: CGFloat
    }

    private struct MotionReference: Encodable {
        let panelHeightPoints: CGFloat
        let sampleIntervalMilliseconds: Int
        let opening: [[MotionPoint]]
        let closing: [[MotionPoint]]
    }

    private struct MotionReversal: Encodable {
        let closingBeforeReopen: [MotionPoint]
        let openingAfterReopen: [MotionPoint]
    }

    @MainActor static func capturePanelMotion(ui: ReplicaUIController, view: NSView,
        originalForeground: pid_t?, output: URL, reversal: Bool = false) async throws {
        let panel = ui.panel
        view.wantsLayer = true
        try await settle(view)
        let expanded = view.frame
        let height = expanded.height
        let hidden = expanded.offsetBy(dx: 0, dy: -height)
        let imageURL = output.appendingPathComponent("panel-motion-expanded.png")
        try await capture(view, at: imageURL)
        guard let bitmap = NSBitmapImageRep(data: try Data(contentsOf: imageURL)), let image = bitmap.cgImage else {
            throw CaptureError("无法读取展开的 AppKit 面板图像")
        }

        if reversal {
            func sample(since start: CFTimeInterval) -> MotionPoint? {
                guard let frame = view.layer?.presentation()?.frame else { return nil }
                return MotionPoint(elapsedMilliseconds: (CACurrentMediaTime() - start) * 1000,
                    displacementPoints: min(height, max(0, expanded.minY - frame.minY)))
            }
            var attempts: [MotionReversal] = []
            for _ in 0..<3 {
                panel.orderBack(nil)
                view.frame = expanded
                try await Task.sleep(for: .milliseconds(50))
                let closeStart = CACurrentMediaTime()
                ui.hidePanel()
                var closing: [MotionPoint] = []
                while CACurrentMediaTime() - closeStart < 0.24 {
                    try await Task.sleep(for: .milliseconds(4))
                    guard let point = sample(since: closeStart) else { continue }
                    closing.append(point)
                    if point.displacementPoints >= height * 0.30 { break }
                }
                guard let turning = closing.last, panel.isVisible,
                      turning.displacementPoints >= height * 0.30, turning.displacementPoints <= height * 0.85 else {
                    throw CaptureError("AppKit 滑出未取得反向触发点")
                }
                let openStart = CACurrentMediaTime()
                ui.showPanel()
                var reopening: [MotionPoint] = []
                if let point = sample(since: openStart) { reopening.append(point) }
                while CACurrentMediaTime() - openStart < 0.28 {
                    try await Task.sleep(for: .milliseconds(4))
                    if let point = sample(since: openStart) { reopening.append(point) }
                }
                guard panel.isVisible, let last = reopening.last, last.displacementPoints < 0.5 else {
                    throw CaptureError("AppKit 反向后未回到展开位置")
                }
                attempts.append(MotionReversal(closingBeforeReopen: closing, openingAfterReopen: reopening))
            }
            let turn = attempts[0].closingBeforeReopen.last!
            let firstOpeningFrame = attempts[0].openingAfterReopen.first {
                $0.displacementPoints > height * 0.12 && $0.displacementPoints < height * 0.88
                    && abs($0.displacementPoints - turn.displacementPoints) > 2
            }
            try save(turn, file: "panel-motion-reverse-before.png")
            if let firstOpeningFrame {
                try save(firstOpeningFrame, file: "panel-motion-reverse-after.png")
            }
            let encoder = JSONEncoder()
            encoder.outputFormatting = [.prettyPrinted, .sortedKeys]
            try encoder.encode(attempts).write(to: output.appendingPathComponent("panel-motion-reversal-samples.json"),
                options: .atomic)
            try verifyBackground(panel, originalForeground)
            print("AppKit measured \(attempts.count) reversals without making the reference window key.")
            return
        }

        func measure(opening: Bool, trigger: () -> Void) async throws -> [MotionPoint] {
            let start = CACurrentMediaTime()
            let firstDisplacement = opening ? height : 0
            let lastDisplacement = opening ? 0 : height
            var points = [MotionPoint(elapsedMilliseconds: 0, displacementPoints: firstDisplacement)]
            trigger()
            while CACurrentMediaTime() - start < 1 {
                try await Task.sleep(for: .milliseconds(4))
                let elapsed = (CACurrentMediaTime() - start) * 1000
                let displacement: CGFloat
                if !opening && !panel.isVisible {
                    displacement = height
                } else if let frame = view.layer?.presentation()?.frame {
                    displacement = min(height, max(0, expanded.minY - frame.minY))
                } else {
                    continue
                }
                let previous = points[points.count - 1].displacementPoints
                if abs(displacement - previous) >= 0.5 || abs(displacement - lastDisplacement) < 0.5 {
                    points.append(MotionPoint(elapsedMilliseconds: elapsed, displacementPoints: displacement))
                }
                if abs(displacement - lastDisplacement) < 0.5,
                   points.contains(where: { $0.displacementPoints > height * 0.12 && $0.displacementPoints < height * 0.88 }) {
                    return points
                }
            }
            throw CaptureError(opening ? "滑入未取得中间位移和终点" : "滑出未取得中间位移和终点")
        }

        var opening: [[MotionPoint]] = []
        var closing: [[MotionPoint]] = []
        for _ in 0..<12 {
            panel.orderBack(nil)
            view.frame = hidden
            try await Task.sleep(for: .milliseconds(40))
            // Use the production opening animator in the offscreen window to avoid moving the main panel onscreen.
            opening.append(try await measure(opening: true) {
                OriginalViewAnimation.f_10021cadc(duration: 0.15,
                    timingFunction: CAMediaTimingFunction(controlPoints: 0.2, 0.8, 0.2, 1), animated: true,
                    animations: { view.animator().frame = expanded })
            })
            try await Task.sleep(for: .milliseconds(40))
            closing.append(try await measure(opening: false) { ui.hidePanel() })
            try await waitFor { !panel.isVisible }
        }

        // AppKit cacheDisplay captures model geometry. Place the native image at the sampled
        // presentation offset so the capture represents the measured visible portion.
        func save(_ point: MotionPoint, file: String) throws {
            let width = image.width, pixels = image.height
            guard let context = CGContext(data: nil, width: width, height: pixels, bitsPerComponent: 8, bytesPerRow: 0,
                space: CGColorSpace(name: CGColorSpace.sRGB)!, bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue) else {
                throw CaptureError("无法创建动画参考画布")
            }
            context.setFillColor(NSColor(srgbRed: 0.16, green: 0.17, blue: 0.18, alpha: 1).cgColor)
            context.fill(CGRect(x: 0, y: 0, width: width, height: pixels))
            let offset = (point.displacementPoints * CGFloat(pixels) / height).rounded()
            context.draw(image, in: CGRect(x: 0, y: -offset, width: CGFloat(width), height: CGFloat(pixels)))
            guard let frame = context.makeImage(), let bytes = NSBitmapImageRep(cgImage: frame).representation(using: .png, properties: [:]) else {
                throw CaptureError("无法保存动画参考画面")
            }
            try bytes.write(to: output.appendingPathComponent(file), options: .atomic)
        }
        for (name, points) in [("open", opening[0]), ("close", closing[0])] {
            for visiblePercent in [25, 50, 75] {
                let target = height * (1 - CGFloat(visiblePercent) / 100)
                let closest = points.min { abs($0.displacementPoints - target) < abs($1.displacementPoints - target) }!
                try save(closest, file: "panel-motion-\(name)-near-\(visiblePercent).png")
            }
        }
        let encoder = JSONEncoder()
        encoder.outputFormatting = [.prettyPrinted, .sortedKeys]
        let data = try encoder.encode(MotionReference(panelHeightPoints: height, sampleIntervalMilliseconds: 4,
            opening: opening, closing: closing))
        try data.write(to: output.appendingPathComponent("panel-motion-samples.json"), options: .atomic)
        try verifyBackground(panel, originalForeground)
        print("AppKit measured \(opening.count) opening and \(closing.count) closing transitions, without making the reference window key.")
    }

    @MainActor static func captureGroupKeys(ui: ReplicaUIController, view: NSView,
        originalForeground: pid_t?, output: URL) async throws {
        guard let panel = ui.panel as? ReplicaPanel, let collection = panel.collectionFocusTarget else {
            throw CaptureError("缺少原生卡片区")
        }
        func capturePanel(_ name: String) async throws {
            try await settle(view)
            try await capture(view, at: output.appendingPathComponent("group-key-\(name).png"))
        }
        func createGroup(name: String, usingEnter: Bool) async throws -> UUID {
            let previous = Set(ui.store.pinboards.map(\.id))
            ui.createPinboard()
            try await waitFor {
                panel.tabTitleEditingOwner?.isEditing == true && panel.firstResponder is NSTextView
            }
            guard let editor = panel.firstResponder as? NSTextView else {
                throw CaptureError("缺少 AppKit 分组编辑器")
            }
            editor.insertText(name, replacementRange: editor.selectedRange())
            let action = usingEnter ? "enter" : "outside"
            try await capturePanel("\(action)-editing")
            if usingEnter {
                editor.doCommand(by: #selector(NSResponder.insertNewline(_:)))
            } else if !panel.makeFirstResponder(collection) {
                throw CaptureError("无法把焦点移至编辑框外")
            }
            func created() -> Pinboard? { ui.store.pinboards.first { !previous.contains($0.id) && $0.name == name } }
            try await waitFor { panel.tabTitleEditingOwner == nil && created() != nil }
            guard let saved = created() else { throw CaptureError("新分组名称未保存") }
            try await capturePanel("\(action)-saved")
            return saved.id
        }
        let first = try await createGroup(name: "回车保存对照", usingEnter: true)
        let last = try await createGroup(name: "外部失焦对照", usingEnter: false)
        _ = try ui.store.createIntentText("分组快捷键合成卡片", destination: .pinboard(first))
        ui.state.chooseBoard(nil)
        guard panel.makeFirstResponder(collection) else { throw CaptureError("无法聚焦原生卡片区") }
        func commandArrow(_ keyCode: UInt16, _ character: Int) throws -> NSEvent {
            let characters = String(UnicodeScalar(character)!)
            guard let event = NSEvent.keyEvent(with: .keyDown, location: .zero, modifierFlags: .command,
                timestamp: ProcessInfo.processInfo.systemUptime, windowNumber: panel.windowNumber,
                context: nil, characters: characters, charactersIgnoringModifiers: characters,
                isARepeat: false, keyCode: keyCode) else { throw CaptureError("不能构造方向键事件") }
            return event
        }
        let left = try commandArrow(123, NSLeftArrowFunctionKey)
        let right = try commandArrow(124, NSRightArrowFunctionKey)
        panel.sendEvent(left)
        try await waitFor { ui.state.pinboardID == last }
        try await capturePanel("previous-wrap")
        panel.sendEvent(right)
        try await waitFor { ui.state.pinboardID == nil }
        try await capturePanel("next-wrap")
        panel.sendEvent(right)
        try await waitFor { ui.state.pinboardID == first && ui.state.visibleItems.count == 1 }
        try await capturePanel("next-group")
        ui.state.searchVisible = true
        ui.state.applySearchInput(nodes: [.text("分组快捷键")], text: "分组快捷键", filters: [])
        try await settle(view)
        guard let field = searchField(in: view),
              let search = field.f_100045c2c().f_100041f9c() as? ReplicaSearchEditor.SearchTextView,
              panel.makeFirstResponder(search), panel.firstResponder === search else {
            throw CaptureError("无法聚焦原生搜索编辑器")
        }
        panel.sendEvent(left)
        guard ui.state.pinboardID == first, ui.state.query == "分组快捷键", panel.firstResponder === search else {
            throw CaptureError("搜索输入期间分组或焦点发生改变")
        }
        guard panel.makeFirstResponder(collection) else { throw CaptureError("搜索展开时无法聚焦卡片区") }
        panel.sendEvent(left)
        guard ui.state.pinboardID == first && ui.state.searchVisible else {
            throw CaptureError("搜索展开时 Cmd+左键切换了分组")
        }
        _ = panel.makeFirstResponder(search)
        try await capturePanel("search-retains-group")
        try verifyBackground(panel, originalForeground)
        print("AppKit verified Enter and outside focus commit, Command arrows wrap in cards, and expanded search keeps the selected group.")
    }

    @MainActor static func captureGroupTitleDoubleClick(ui: ReplicaUIController, view: NSView,
        originalForeground: pid_t?, output: URL) async throws {
        guard let panel = ui.panel as? ReplicaPanel else { throw CaptureError("缺少原生面板") }
        let original = "回车标签"
        let group = try ui.store.createPinboard(name: original, colorHex: "#FF453A")
        ui.state.chooseBoard(nil)

        func findTab(in node: NSView) -> OriginalPinboardTabView? {
            if let tab = node as? OriginalPinboardTabView, tab.accessibilityLabel() == original { return tab }
            return node.subviews.lazy.compactMap { findTab(in: $0) }.first
        }
        func capturePanel(_ state: String) async throws {
            try await settle(view)
            try await capture(view, at: output.appendingPathComponent("group-title-double-click-\(state).png"))
        }
        func event(_ type: NSEvent.EventType, count: Int, point: NSPoint) throws -> NSEvent {
            guard let input = NSEvent.mouseEvent(with: type, location: point, modifierFlags: [],
                timestamp: ProcessInfo.processInfo.systemUptime, windowNumber: panel.windowNumber, context: nil,
                eventNumber: count, clickCount: count, pressure: type == .leftMouseDown ? 1 : 0) else {
                throw CaptureError("无法构造标签鼠标事件")
            }
            return input
        }

        try await waitFor { findTab(in: view) != nil }
        try await settle(view)
        guard let tab = findTab(in: view) else { throw CaptureError("找不到原生分组标签") }
        let title = tab.titleView
        func titlePoint() -> NSPoint { title.convert(NSPoint(x: title.bounds.midX, y: title.bounds.midY), to: nil) }
        title.mouseDown(with: try event(.leftMouseDown, count: 1, point: titlePoint()))
        title.mouseUp(with: try event(.leftMouseUp, count: 1, point: titlePoint()))
        try await waitFor { ui.state.pinboardID == group.id && !title.isEditing }
        try await capturePanel("selected")

        func beginRename() async throws -> NSTextView {
            let currentTitle = findTab(in: view)?.titleView ?? title
            let point = currentTitle.convert(NSPoint(x: currentTitle.bounds.midX, y: currentTitle.bounds.midY), to: nil)
            currentTitle.mouseDown(with: try event(.leftMouseDown, count: 2, point: point))
            try await waitFor { currentTitle.isEditing && panel.firstResponder is NSTextView }
            guard let editor = panel.firstResponder as? NSTextView, editor.string == original,
                editor.selectedRange() == NSRange(location: 0, length: (original as NSString).length),
                ui.state.pinboardID == group.id else { throw CaptureError("双击未立即选中原标签名") }
            currentTitle.mouseUp(with: try event(.leftMouseUp, count: 2, point: point))
            return editor
        }
        let canceled = try await beginRename()
        try await capturePanel("editing")
        canceled.insertText("这次不保存", replacementRange: canceled.selectedRange())
        canceled.doCommand(by: #selector(NSResponder.cancelOperation(_:)))
        try await waitFor { panel.tabTitleEditingOwner == nil && ui.store.pinboards.contains { $0.id == group.id && $0.name == original } }
        try await capturePanel("canceled")

        let saved = try await beginRename()
        saved.insertText("双击修改后", replacementRange: saved.selectedRange())
        saved.doCommand(by: #selector(NSResponder.insertNewline(_:)))
        try await waitFor {
            panel.tabTitleEditingOwner == nil && ui.state.pinboardID == group.id &&
                ui.store.pinboards.contains { $0.id == group.id && $0.name == "双击修改后" }
        }
        try await capturePanel("saved")
        try verifyBackground(panel, originalForeground)
        print("AppKit group title verified first release, second press, Escape, Enter and stable selection.")
    }

    @MainActor static func captureGroupColorAllocation(ui: ReplicaUIController, view: NSView,
        originalForeground: pid_t?, output: URL) async throws {
        let colors: [(String, OriginalPinboardColor)] = [
            ("红", .red), ("橙", .orange), ("黄", .yellow), ("绿", .green),
            ("蓝", .blue), ("粉", .pink), ("灰", .gray)
        ]
        func hex(_ color: OriginalPinboardColor) -> String { String(format: "#%06llX", color.canonicalColorCode) }
        func captureTabs(_ boards: [Pinboard], state: String) async throws {
            let colors: [(String, OriginalPinboardColor)] = try boards.map { board in
                guard let code = UInt64(board.colorHex.dropFirst(), radix: 16) else {
                    throw CaptureError("无法读取原生分组颜色")
                }
                return (board.name, OriginalPinboardColor(canonicalColorCode: code))
            }
            try await captureGroupTabs(colors, appearance: .aqua,
                at: output.appendingPathComponent("group-color-tabs-\(state).png"))
        }
        var existing: [Pinboard] = []
        var blue: Pinboard?
        for (name, color) in colors {
            let group = try ui.store.createPinboard(name: name, colorHex: hex(color))
            existing.append(group)
            if color == .blue { blue = group }
        }
        ui.state.chooseBoard(nil)
        try await settle(view)
        try await capture(view, at: output.appendingPathComponent("group-color-allocation-before.png"))
        try await captureTabs(existing, state: "before")

        let created = try ui.store.createPinboard(name: "新组")
        guard created.colorHex == hex(.purple) else { throw CaptureError("新分组没有使用唯一空缺的紫色") }
        try await settle(view)
        try await capture(view, at: output.appendingPathComponent("group-color-allocation-after.png"))
        try await captureTabs(existing + [created], state: "after")

        guard let blue, let target = ui.store.tabListTarget(identifier: blue.id.uuidString) else {
            throw CaptureError("缺少预设蓝色分组")
        }
        try ui.store.removeList(target)
        let reused = try ui.store.createPinboard(name: "再次创建")
        guard reused.colorHex == hex(.blue) else { throw CaptureError("新分组没有使用删除后空出的蓝色") }
        try verifyBackground(ui.panel, originalForeground)
        print("macOS first group color: \(created.colorHex); after deleting the blue group: \(reused.colorHex)")
    }

    @MainActor static func captureGroupPalette(at output: URL) async throws {
        let colors: [(String, OriginalPinboardColor)] = [
            ("红", .red), ("橙", .orange), ("黄", .yellow), ("绿", .green),
            ("蓝", .blue), ("紫", .purple), ("粉", .pink), ("灰", .gray)
        ]
        for (suffix, name) in [("light", NSAppearance.Name.aqua), ("dark", .darkAqua)] {
            try await captureGroupTabs(colors, appearance: name,
                at: output.appendingPathComponent("group-palette-\(suffix).png"), printColors: true)
        }
    }

    @MainActor static func captureGroupTabs(_ colors: [(String, OriginalPinboardColor)], appearance name: NSAppearance.Name,
        at output: URL, printColors: Bool = false) async throws {
        guard let appearance = NSAppearance(named: name) else { throw CaptureError("无法切换原生外观") }
        let strip = NSView(frame: NSRect(x: 0, y: 0, width: 530, height: 38))
        strip.appearance = appearance
        appearance.performAsCurrentDrawingAppearance {
            let history = OriginalPinboardTabView()
            history.configure(title: "剪贴板", iconColor: nil, isSelected: true, beginRequest: nil,
                onSelect: {}, onEnd: {}, onCommit: { $0 })
            var tabs = [history]
            for (title, color) in colors {
                let displayed = color.color().usingColorSpace(.sRGB)!
                if printColors {
                    let rgb = [displayed.redComponent, displayed.greenComponent, displayed.blueComponent]
                        .map { Int(($0 * 255).rounded()) }
                    print(String(format: "%@ %@ #%02X%02X%02X", name.rawValue, title, rgb[0], rgb[1], rgb[2]))
                }
                let tab = OriginalPinboardTabView()
                tab.configure(title: title, iconColor: displayed, beginRequest: nil,
                    onSelect: {}, onEnd: {}, onCommit: { $0 })
                tabs.append(tab)
            }
            var x: CGFloat = 9
            for tab in tabs {
                let size = tab.measuredSize
                tab.frame = NSRect(x: x, y: (strip.bounds.height - size.height) / 2, width: size.width, height: size.height)
                strip.addSubview(tab)
                x += size.width + 6
            }
        }
        try await settle(strip)
        try await capture(strip, at: output,
            backdrop: name == .darkAqua ? NSColor(srgbRed: 0.17, green: 0.17, blue: 0.17, alpha: 1) : .white)
    }

    @MainActor static func verifyGroupMenu(ui: ReplicaUIController, view: NSView, originalForeground: pid_t?) async throws {
        let group = try ui.store.createPinboard(name: "菜单对照", colorHex: "#FF453A")
        ui.state.chooseBoard(nil)
        try await waitFor { tab(in: view, title: group.name) != nil }
        guard let target = tab(in: view, title: group.name),
              let event = NSEvent.mouseEvent(with: .rightMouseDown, location: .zero, modifierFlags: [],
                 timestamp: ProcessInfo.processInfo.systemUptime, windowNumber: ui.panel.windowNumber,
                 context: nil, eventNumber: 1, clickCount: 1, pressure: 1) else {
            throw CaptureError("无法构造分组右键事件")
        }
        func verifyMenu(deleteTitle: String) throws {
            guard let menu = target.menu(for: event),
                  menu.items.filter({ !$0.isSeparatorItem }).map(\.title) == ["重命名", deleteTitle, "颜色"],
                  let colors = menu.items.last?.submenu, colors.items.count == 8,
                  colors.items.filter({ $0.state == .on }).count == 1 else {
                throw CaptureError("分组原生菜单栏状态不正确")
            }
        }
        try verifyMenu(deleteTitle: "删除")
        _ = try ui.store.createIntentText("菜单打开后移入的卡片", destination: .pinboard(group.id))
        try verifyMenu(deleteTitle: "删除…")
        try verifyBackground(ui.panel, originalForeground)
        print("AppKit group menu: empty 删除, populated 删除…, eight colors and one checkmark.")
    }

    @MainActor static func captureStackFocus(ui: ReplicaUIController, pasteboard: NSPasteboard,
        originalForeground: pid_t?, output: URL) async throws {
        guard let screen = NSScreen.main else { throw CaptureError("缺少 Stack 焦点对照屏幕") }
        let state = ui.state
        let old = try ui.store.add(textRecord("Stack older", at: .now))
        let recent = try ui.store.add(textRecord("Stack newer", at: .now))
        for id in [old, recent] {
            guard let item = ui.store.items.first(where: { $0.id == id }) else { throw CaptureError("缺少 Stack 测试记录") }
            state.addToStack(item)
        }
        let frame = NSRect(x: screen.frame.maxX + 200, y: screen.frame.maxY + 200, width: 810, height: 170)
        let window = NSPanel(contentRect: frame, styleMask: [.borderless, .nonactivatingPanel], backing: .buffered, defer: false)
        window.appearance = NSAppearance(named: .aqua)
        window.setFrame(frame, display: false)
        defer { window.orderOut(nil) }
        let original = NSTextView(frame: .init(x: 17, y: 88, width: 490, height: 52))
        let other = NSTextView(frame: .init(x: 17, y: 12, width: 490, height: 52))
        for (editor, prefix) in [(original, "before|"), (other, "other|")] {
            editor.font = .systemFont(ofSize: 17)
            editor.textContainerInset = .init(width: 12, height: 12)
            editor.string = prefix + "after"
            editor.setSelectedRange(.init(location: prefix.utf16.count, length: 0))
        }
        func snapshot(_ status: String, focus: NSTextView, count: Int) async throws {
            let surface = NSView(frame: .init(x: 0, y: 0, width: 810, height: 170))
            surface.wantsLayer = true
            surface.layer?.backgroundColor = NSColor(srgbRed: 0.91, green: 0.92, blue: 0.94, alpha: 1).cgColor
            for (editor, name, y) in [(original, "输入框 A", 144.0), (other, "输入框 B", 68.0)] {
                let label = NSTextField(labelWithString: editor === focus ? "\(name) · 本次目标" : name)
                label.frame = .init(x: 17, y: y, width: 490, height: 18)
                editor.removeFromSuperview()
                surface.addSubview(label)
                surface.addSubview(editor)
            }
            let height = Double(32 + 44 * count)
            let stack = NSHostingView(rootView: ReplicaStackView(state: state))
            stack.frame = .init(x: 530, y: 154 - height, width: 264, height: height)
            surface.addSubview(stack)
            window.contentView = surface
            window.makeFirstResponder(focus)
            window.orderBack(nil)
            try await settle(surface)
            ui.stackTableController?.tableView.scrollRowToVisible(count - 1)
            try await settle(surface)
            try await capture(surface, at: output.appendingPathComponent("stack-focus-\(status).png"))
            try verifyBackground(window, originalForeground)
        }
        try await snapshot("before", focus: original, count: 2)
        window.makeFirstResponder(other)
        window.makeFirstResponder(original)
        guard state.stackItemIDs == [recent, old], original.string == "before|after", other.string == "other|after" else {
            throw CaptureError("仅切换测试输入位置时队列或文本发生变化")
        }
        try await snapshot("returned", focus: original, count: 2)
        window.makeFirstResponder(other)
        ui.consumeStackHead()
        try ui.store.writeToPasteboard(ids: [recent], pasteboard: pasteboard, options: [])
        guard let data = pasteboard.string(forType: .string) else { throw CaptureError("缺少隔离剪贴板内容") }
        other.insertText(data, replacementRange: other.selectedRange())
        guard state.stackItemIDs == [old], original.string == "before|after", other.string == "other|Stack newerafter" else {
            throw CaptureError("新的输入操作未作用于 B")
        }
        try await snapshot("fresh", focus: other, count: 1)
        print("AppKit Stack target reference: switching test editors preserved both rows; fresh transfer reached B only.")
    }

    @MainActor static func captureStackBurst(ui: ReplicaUIController, pasteboard: NSPasteboard,
        originalForeground: pid_t?, output: URL, reverseAfterSelection: Bool = false) async throws {
        guard let screen = NSScreen.main else { throw CaptureError("缺少连续粘贴对照屏幕") }
        let state = ui.state
        let old = try ui.store.add(textRecord("Stack older", at: .now))
        let middle = reverseAfterSelection ? try ui.store.add(textRecord("Stack middle", at: .now)) : nil
        let recent = try ui.store.add(textRecord("Stack newer", at: .now))
        for id in [old, middle, recent].compactMap({ $0 }) {
            guard let item = ui.store.items.first(where: { $0.id == id }) else { throw CaptureError("缺失 Stack 测试记录") }
            state.addToStack(item)
        }
        let height: CGFloat = reverseAfterSelection ? 196 : 152
        let window = NSPanel(contentRect: .init(x: screen.frame.maxX + 200, y: screen.frame.maxY + 200, width: 810, height: height),
            styleMask: [.borderless, .nonactivatingPanel], backing: .buffered, defer: false)
        let stackWindow = reverseAfterSelection ? NSPanel(
            contentRect: .init(x: screen.frame.maxX + 200, y: screen.frame.maxY + 450, width: 264, height: 164),
            styleMask: [.borderless, .nonactivatingPanel], backing: .buffered, defer: false) : nil
        stackWindow?.isOpaque = false
        stackWindow?.backgroundColor = .clear
        stackWindow?.appearance = NSAppearance(named: .aqua)
        window.backgroundColor = .windowBackgroundColor
        window.appearance = NSAppearance(named: .aqua)
        defer {
            window.orderOut(nil)
            stackWindow?.orderOut(nil)
        }

        let editor = NSTextView(frame: NSRect(x: 16, y: 16, width: 492, height: 92))
        editor.font = .systemFont(ofSize: 18)
        editor.textContainerInset = .init(width: 12, height: 15)
        editor.string = "before|after"
        editor.setSelectedRange(NSRange(location: "before|".utf16.count, length: 0))
        func snapshot(_ status: String, queue: [UUID], expected: String) async throws {
            guard state.stackItemIDs == queue && editor.string == expected else {
                throw CaptureError("Stack 消费顺序或原光标插入错误")
            }
            let surface = NSView(frame: .init(x: 0, y: 0, width: 810, height: height))
            surface.wantsLayer = true
            surface.layer?.backgroundColor = NSColor(srgbRed: 0.91, green: 0.92, blue: 0.94, alpha: 1).cgColor
            let title = NSTextField(labelWithString: "AppKit 文本框")
            title.frame = .init(x: 16, y: height - 35, width: 300, height: 20)
            editor.removeFromSuperview()
            editor.frame.origin.y = height - 136
            surface.addSubview(title)
            surface.addSubview(editor)
            if !queue.isEmpty, stackWindow == nil {
                let stackHeight = CGFloat(32 + 44 * queue.count)
                let stack = NSHostingView(rootView: ReplicaStackView(state: state))
                stack.frame = .init(x: 530, y: height - 16 - stackHeight, width: 264, height: stackHeight)
                surface.addSubview(stack)
            }
            window.contentView = surface
            window.setContentSize(surface.frame.size)
            window.orderBack(nil)
            try await settle(surface)
            if let table = ui.stackTableController?.tableView, !queue.isEmpty {
                table.scrollRowToVisible(queue.count - 1)
                try await settle(surface)
            }
            let prefix = reverseAfterSelection ? "stack-reservation" : "stack-burst"
            if let stackWindow, !queue.isEmpty {
                ui.store.preferences.appearance = "light"
                let stack = NSHostingView(rootView: ReplicaStackView(state: state))
                stackWindow.contentView = stack
                stackWindow.setContentSize(.init(width: 264, height: Double(32 + 44 * queue.count)))
                stackWindow.orderBack(nil)
                try await waitFor { ui.stackTableController?.tableView.numberOfRows == queue.count }
                try await settle(stack)
                guard let controller = ui.stackTableController else {
                    throw CaptureError("缺失用于截图的 Stack 表格")
                }
                // Offscreen AppKit can hold the animated constraint at its one-row initial height.
                controller.f_100082b90().constant = CGFloat(queue.count) * controller.tableView.rowHeight
                controller.scrollView.contentView.scroll(to: .zero)
                controller.scrollView.reflectScrolledClipView(controller.scrollView.contentView)
                try await settle(stack)
                let table = controller.tableView
                let visible = table.visibleRect
                guard queue.indices.allSatisfy({ index in
                    visible.contains(NSPoint(x: visible.midX, y: table.rect(ofRow: index).midY))
                }) else { throw CaptureError("Stack 截图裁掉了队列行 \(visible) / \(controller.scrollView.frame)") }
                try await capture(stack, at: output.appendingPathComponent("\(prefix)-\(status)-queue.png"))
                try verifyBackground(stackWindow, originalForeground)
            }
            try await capture(surface, at: output.appendingPathComponent("\(prefix)-\(status).png"))
            try verifyBackground(window, originalForeground)
        }
        try await snapshot("before", queue: [recent, middle, old].compactMap({ $0 }), expected: "before|after")
        if let middle {
            let selected = try [recent, middle].map { id in
                guard state.stackItemIDs.first == id else { throw CaptureError("粘贴请求没有选中当前队首") }
                let restore = state.stackRestoreItem(for: id)
                ui.consumeStackHead()
                return (id, restore)
            }
            state.reverseStack()
            for (id, restore) in selected {
                if let restore {
                    try ui.store.writeToPasteboard(restoreItems: [restore], pasteboard: pasteboard, options: [])
                } else {
                    try ui.store.writeToPasteboard(ids: [id], pasteboard: pasteboard, options: [])
                }
                guard let text = pasteboard.string(forType: .string) else { throw CaptureError("选定行没有写入隔离剪贴板") }
                editor.insertText(text, replacementRange: editor.selectedRange())
            }
            try await snapshot("result", queue: [old], expected: "before|Stack newerStack middleafter")
            print("AppKit Stack retained two selected rows through reversal, inserted both, and retained the older row.")
            return
        }
        for (index, id) in [recent, old].enumerated() {
            let restore = state.stackRestoreItem(for: id)
            ui.consumeStackHead()
            if let restore {
                try ui.store.writeToPasteboard(restoreItems: [restore], pasteboard: pasteboard, options: [])
            } else {
                try ui.store.writeToPasteboard(ids: [id], pasteboard: pasteboard, options: [])
            }
            guard let data = pasteboard.string(forType: .string) else { throw CaptureError("隔离剪贴板缺少队首内容") }
            editor.insertText(data, replacementRange: editor.selectedRange())
            let expected = index == 0 ? "before|Stack newerafter" : "before|Stack newerStack olderafter"
            try await snapshot(index == 0 ? "first" : "final", queue: index == 0 ? [old] : [], expected: expected)
        }
        print("AppKit Stack consumed newer then older, verified isolated pasteboard and two insertions at the same caret.")
    }

    @MainActor static func captureStackPlacement(ui: ReplicaUIController,
        originalForeground: pid_t?, output: URL) async throws {
        guard let screen = NSScreen.main else { throw CaptureError("缺少 Stack 显示器") }
        let workArea = screen.visibleFrame
        let frameName = OriginalStackWindowController.stackFrameAutosaveName
        defer { NSWindow.removeFrame(usingName: frameName) }
        func makeWindow(_ frame: NSRect) -> NSPanel {
            let panel = NSPanel(contentRect: frame, styleMask: [.borderless, .nonactivatingPanel],
                backing: .buffered, defer: false)
            panel.isOpaque = false
            panel.backgroundColor = .clear
            panel.setFrame(frame, display: false)
            return panel
        }
        let initial = NSRect(x: workArea.maxX - 284, y: workArea.maxY - 96, width: 264, height: 76)
        let original = makeWindow(initial)
        let controller = OriginalStackWindowController(window: original)
        controller.f_100011138()
        guard original.isMovableByWindowBackground, original.frame == initial else {
            throw CaptureError("原生 Stack 初始位置或背景拖动不匹配")
        }
        let moved = NSRect(x: initial.minX - 160, y: initial.maxY - 100 - 120, width: 264, height: 120)
        original.setFrame(moved, display: false)
        original.saveFrame(usingName: frameName)
        controller.close()
        let reopened = makeWindow(initial)
        guard reopened.setFrameUsingName(frameName), reopened.frame.minX == moved.minX,
            reopened.frame.maxY == moved.maxY else { throw CaptureError("AppKit 未恢复 Stack 保存位置") }
        reopened.setFrame(.init(x: reopened.frame.minX, y: reopened.frame.maxY - 76, width: 264, height: 76), display: false)
        guard reopened.frame.maxY == moved.maxY else { throw CaptureError("重开空队列时顶边发生偏移") }
        let restored = reopened.frame
        let movedAgain = restored.offsetBy(dx: -36, dy: -32)
        reopened.setFrame(movedAgain, display: false)
        reopened.saveFrame(usingName: frameName)
        let lastWindow = makeWindow(initial)
        guard lastWindow.setFrameUsingName(frameName), lastWindow.frame == movedAgain else {
            throw CaptureError("AppKit 未恢复第二次移动后的位置")
        }
        let positions = [initial, moved, restored, movedAgain]
        let data = positions.map { frame in
            [workArea.maxX - frame.minX, workArea.maxY - frame.maxY, frame.width, frame.height]
                .map { String(Int($0)) }.joined(separator: "\t")
        }.joined(separator: "\n")
        try data.write(to: output.appendingPathComponent("stack-placement-points.tsv"), atomically: true, encoding: .utf8)

        let captureWindow = makeWindow(.init(x: screen.frame.maxX + 220, y: screen.frame.maxY + 220, width: 264, height: 76))
        captureWindow.appearance = NSAppearance(named: .aqua)
        defer { captureWindow.orderOut(nil) }
        let body = try ui.store.add(textRecord("从队列正文拖动", at: .now))
        let hint = try ui.store.add(textRecord("松手后保存窗口位置", at: .now))
        for (status, height) in [("default", 76.0), ("dragged", 120.0), ("restored", 76.0), ("written", 76.0)] {
            ui.state.stackIDs = status == "dragged" ? [body, hint] : []
            let view = NSHostingView(rootView: ReplicaStackView(state: ui.state))
            captureWindow.contentView = view
            captureWindow.setContentSize(.init(width: 264, height: height))
            captureWindow.orderBack(nil)
            try await settle(view)
            guard view.bounds.size == NSSize(width: 264, height: height) else {
                throw CaptureError("Stack 截图窗口大小未匹配队列")
            }
            if status == "dragged" {
                guard let controller = ui.stackTableController, controller.tableView.mouseDownCanMoveWindow else {
                    throw CaptureError("原生 Stack 表格正文未接入拖动")
                }
                controller.f_100082b90().constant = 2 * controller.tableView.rowHeight
                controller.scrollView.contentView.scroll(to: .zero)
                controller.scrollView.reflectScrolledClipView(controller.scrollView.contentView)
                try await settle(view)
            }
            try await capture(view, at: output.appendingPathComponent("stack-placement-\(status).png"))
            try verifyBackground(captureWindow, originalForeground)
        }
        print("AppKit Stack position: top-right default, body drag enabled, saved origin and top restored.")
    }

    @MainActor static func captureStackScrolling(ui: ReplicaUIController,
        originalForeground: pid_t?, output: URL, mutations: Bool = false) async throws {
        guard let screen = NSScreen.main else { throw CaptureError("缺少 Stack 截图屏幕") }
        let state = ui.state
        var ids: [UUID] = []
        for index in 1...30 {
            let id = try ui.store.add(textRecord(String(format: "Stack %02d", index), at: .now))
            guard let item = ui.store.items.first(where: { $0.id == id }) else {
                throw CaptureError("缺少长队列测试记录")
            }
            ids.insert(id, at: 0)
            state.addToStack(item)
        }
        ui.store.preferences.appearance = "light"
        let window = NSPanel(contentRect: .init(x: screen.frame.maxX + 200, y: screen.frame.maxY + 200, width: 264, height: 472),
            styleMask: [.borderless, .nonactivatingPanel], backing: .buffered, defer: false)
        window.isOpaque = false
        window.backgroundColor = .clear
        window.appearance = NSAppearance(named: .aqua)
        defer { window.orderOut(nil) }
        let view = NSHostingView(rootView: ReplicaStackView(state: state))
        window.contentView = view
        window.setContentSize(.init(width: 264, height: 472))
        window.orderBack(nil)
        try await waitFor { ui.stackTableController?.tableView.numberOfRows == ids.count }
        try await settle(view)
        guard let controller = ui.stackTableController else { throw CaptureError("缺少原生 Stack 滚动视图") }
        let scroll = controller.scrollView
        let clip = scroll.contentView
        // The offscreen window can hold the animated constraint at its one-row initial height.
        controller.f_100082b90().constant = 10 * controller.tableView.rowHeight
        try await settle(view)
        let end = clip.constrainBoundsRect(clip.bounds.offsetBy(dx: 0, dy: controller.tableView.bounds.height)).minY
        let first = controller.tableView.rect(ofRow: 0)
        let last = controller.tableView.rect(ofRow: ids.count - 1)
        let trailing = controller.tableView.bounds.maxY - last.maxY
        guard abs(clip.bounds.height - 440) <= 1, abs(end - 890) <= 1,
            abs(first.minY - 10) <= 1, abs(first.height - 44) <= 1, abs(trailing) <= 1 else {
            throw CaptureError("长队列可视或滚动范围错误 \(clip.bounds) / \(controller.tableView.bounds)")
        }
        print("AppKit first row y=\(first.minY), row height=\(first.height), trailing inset=\(trailing), scroll range=\(end).")

        func snapshot(_ name: String, expected: CGFloat, showScroller: Bool) async throws {
            guard abs(clip.bounds.minY - expected) <= 1 else {
                throw CaptureError("Stack 滚动位置错误 \(clip.bounds.minY) / \(expected)")
            }
            if showScroller {
                scroll.flashScrollers()
                try await Task.sleep(for: .milliseconds(65))
            }
            let prefix = mutations ? "stack-viewport" : "stack-scroll"
            try await capture(view, at: output.appendingPathComponent("\(prefix)-\(name).png"))
            try verifyBackground(window, originalForeground)
        }

        if mutations {
            let offset = 324.0
            clip.scroll(to: .init(x: 0, y: offset))
            scroll.reflectScrolledClipView(clip)
            try await settle(view)
            try await snapshot("before", expected: offset, showScroller: true)

            state.reverseStack()
            ids.reverse()
            try await waitFor { controller.snippetIDs == ids }
            try await settle(view)
            print("Stack reverse offset \(clip.bounds.minY).")
            try await snapshot("reversed", expected: offset, showScroller: true)

            controller.removeRow(at: 10, expectedIDs: ids)
            ids.remove(at: 10)
            try await waitFor { controller.snippetIDs == ids }
            try await settle(view)
            print("Stack remove inside viewport offset \(clip.bounds.minY).")
            try await snapshot("removed", expected: offset, showScroller: true)

            func insert(_ number: Int) throws -> UUID {
                let id = try ui.store.add(textRecord(String(format: "Stack %02d", number), at: .now))
                guard let item = ui.store.items.first(where: { $0.id == id }) else {
                    throw CaptureError("缺少追加的长队列测试记录")
                }
                state.addToStack(item)
                return id
            }
            ids.append(try insert(31))
            try await waitFor { controller.snippetIDs == ids }
            try await settle(view)
            print("Stack append offset \(clip.bounds.minY).")
            try await snapshot("appended", expected: end, showScroller: true)

            state.reverseStack()
            ids.reverse()
            try await waitFor { controller.snippetIDs == ids }
            try await settle(view)
            ids.insert(try insert(32), at: 0)
            try await waitFor { controller.snippetIDs == ids }
            try await settle(view)
            // The row is revealed with the smallest required movement from the current view.
            let reveal = clip.bounds.minY
            print("Stack prepend offset \(reveal).")
            guard reveal >= 0, reveal <= 10 else { throw CaptureError("新队首未完整显示") }
            try await snapshot("prepended", expected: reveal, showScroller: true)
            return
        }

        try await snapshot("top", expected: 0, showScroller: false)
        clip.scroll(to: .init(x: 0, y: 16.5))
        scroll.reflectScrolledClipView(clip)
        view.displayIfNeeded()
        try await snapshot("fine", expected: 16.5, showScroller: true)
        clip.scroll(to: .init(x: 0, y: end))
        scroll.reflectScrolledClipView(clip)
        view.displayIfNeeded()
        try await snapshot("end", expected: end, showScroller: true)
        ui.consumeStackHead()
        try await settle(view)
        guard state.stackItemIDs == Array(ids.dropFirst()) else { throw CaptureError("队首消费结果错误") }
        try await snapshot("paste-head", expected: 0, showScroller: false)
        print("AppKit Stack verified 30 rows, ten visible rows, fractional offset, bottom at \(end), and head consumption.")
    }

    @MainActor static func captureStackOccurrences(ui: ReplicaUIController,
        originalForeground: pid_t?, output: URL, fileRows: Bool = false, reversal: Bool = false) async throws {
        guard let screen = NSScreen.main else { throw CaptureError("缺少 Stack 截图屏幕") }
        let state = ui.state
        let firstID = try ui.store.add(textRecord("Stack 第一项", at: .now))
        let address = "https://example.com/stack"
        let linkID = try ui.store.add(ClipboardItem(kind: .link, plainText: address, sourceName: "测试应用",
            payloads: ["public.utf8-plain-text": Data(address.utf8)]))
        guard let first = ui.store.items.first(where: { $0.id == firstID }),
            let link = ui.store.items.first(where: { $0.id == linkID }) else {
            throw CaptureError("缺少 Stack 测试资料")
        }
        let window = NSPanel(contentRect: .init(x: screen.frame.maxX + 200, y: screen.frame.maxY + 200, width: 264, height: 76),
            styleMask: [.borderless, .nonactivatingPanel], backing: .buffered, defer: false)
        window.isOpaque = false
        window.backgroundColor = .clear
        defer { window.orderOut(nil) }

        func screenshot(_ name: String, dark: Bool, ids: [UUID]) async throws {
            ui.store.preferences.appearance = dark ? "dark" : "light"
            let view = NSHostingView(rootView: ReplicaStackView(state: state))
            window.appearance = NSAppearance(named: dark ? .darkAqua : .aqua)
            window.contentView = view
            window.setContentSize(.init(width: 264, height: Double(32 + 44 * max(1, ids.count))))
            window.orderBack(nil)
            try await waitFor { state.stackItemIDs == ids && (ids.isEmpty || ui.stackTableController?.tableView.numberOfRows == ids.count) }
            try await settle(view)
            if !ids.isEmpty, let controller = ui.stackTableController {
                let table = controller.tableView
                if fileRows || reversal {
                    // Settle the full queue height in the offscreen test window before taking a frame.
                    controller.f_100082b90().constant = CGFloat(ids.count) * table.rowHeight
                    controller.scrollView.contentView.scroll(to: .zero)
                    controller.scrollView.reflectScrolledClipView(controller.scrollView.contentView)
                } else {
                    table.scrollRowToVisible(ids.count - 1)
                }
                try await settle(view)
                let visible = table.visibleRect
                guard ids.indices.allSatisfy({ index in
                    visible.contains(NSPoint(x: visible.midX, y: table.rect(ofRow: index).midY))
                }) else { throw CaptureError("Stack 裁掉了需要对照的记录") }
            }
            let prefix = fileRows ? "stack-file-rows" : reversal ? "stack-reverse" : "stack-occurrences"
            try await capture(view, at: output.appendingPathComponent("\(prefix)-\(name).png"))
            try verifyBackground(window, originalForeground)
        }

        if reversal {
            let older = try ui.store.add(textRecord("Stack older", at: .now))
            let newer = try ui.store.add(textRecord("Stack newer", at: .now))
            for id in [older, newer] {
                guard let item = ui.store.items.first(where: { $0.id == id }) else {
                    throw CaptureError("缺少反转测试记录")
                }
                state.addToStack(item)
            }
            try await screenshot("before", dark: false, ids: [newer, older])
            state.reverseStack()
            guard ui.store.preferences.stackReversed else { throw CaptureError("反转偏好未更新") }
            try await screenshot("reversed", dark: false, ids: [older, newer])
            state.reverseStack()
            guard !ui.store.preferences.stackReversed else { throw CaptureError("恢复顺序的偏好未更新") }
            try await screenshot("restored", dark: false, ids: [newer, older])
            print("AppKit verified two reverse actions and restored ordering.")
            return
        }

        if fileRows {
            let folder = FileManager.default.temporaryDirectory.appendingPathComponent("Pasto-" + UUID().uuidString)
                .appendingPathComponent(String(repeating: "p", count: 154), isDirectory: true)
            defer { try? FileManager.default.removeItem(at: folder.deletingLastPathComponent()) }
            try FileManager.default.createDirectory(at: folder, withIntermediateDirectories: true)
            let filename = "归档报告 2026-11.txt"
            let file = folder.appendingPathComponent(filename)
            let list = folder.appendingPathComponent("清单.txt")
            try Data("Stack file caption fixture".utf8).write(to: file)
            try Data("Stack second file fixture".utf8).write(to: list)

            func fileItem(_ urls: [URL]) throws -> ClipboardItem {
                let data = try JSONEncoder().encode(urls.map { ["public.file-url": Data($0.absoluteString.utf8)] })
                let id = try ui.store.add(ClipboardItem(kind: .files, sourceName: "测试应用",
                    payloads: ["com.pastereplica.internal.items+json": data]))
                guard let item = ui.store.items.first(where: { $0.id == id }) else {
                    throw CaptureError("缺少剪贴板文件记录")
                }
                return item
            }

            let single = try fileItem([file])
            guard file.path.count > 160, OriginalStackSnippetText.f_100051ec8(single) == filename else {
                throw CaptureError("长路径文件行未显示完整文件名")
            }
            state.addToStack(single)
            try await screenshot("single", dark: false, ids: [single.id])
            let multiple = try fileItem([file, list])
            guard multiple.decodedFilePreviewMetadata?.paths.count == 2 else { throw CaptureError("多文件元数据数量错误") }
            state.addToStack(multiple)
            try await screenshot("multiple", dark: false, ids: [multiple.id, single.id])
            try ui.store.updateItem(id: multiple.id, title: "归档资料", text: nil)
            guard let renamed = ui.store.items.first(where: { $0.id == multiple.id }),
                  OriginalStackSnippetText.f_100051ec8(renamed) == "归档资料" else {
                throw CaptureError("已改名的文件行未使用已保存标题")
            }
            state.addToStack(renamed)
            try await screenshot("renamed", dark: false, ids: [multiple.id, multiple.id, single.id])
            print("AppKit Stack file rows verified long filename, count, and saved title.")
            return
        }

        try await screenshot("empty", dark: false, ids: [])
        state.addToStack(first)
        state.addToStack(link)
        state.addToStack(first)
        let duplicates = [firstID, linkID, firstID]
        try await screenshot("light", dark: false, ids: duplicates)
        try await screenshot("dark", dark: true, ids: duplicates)
        ui.stackTableController?.removeRow(at: 2, expectedIDs: duplicates)
        try await screenshot("removed", dark: true, ids: [firstID, linkID])
        state.reverseStack()
        state.addToStack(link)
        state.addToStack(first)
        try await screenshot("reversed", dark: false, ids: [linkID, firstID, linkID, firstID])
        print("AppKit Stack verified repeated rows, single occurrence removal, and reversed append.")
    }

    @MainActor static func captureHistoryTabMenu(ui: ReplicaUIController, view: NSView,
        originalForeground: pid_t?, output: URL) async throws {
        guard let panel = ui.panel as? ReplicaPanel,
            let event = NSEvent.mouseEvent(with: .rightMouseDown, location: .zero, modifierFlags: [],
                timestamp: ProcessInfo.processInfo.systemUptime, windowNumber: ui.panel.windowNumber,
                context: nil, eventNumber: 1, clickCount: 1, pressure: 1) else {
            throw CaptureError("缺少剪贴板标签右键事件")
        }
        let original = "剪贴板"
        let saved = "工作剪贴板"
        func capturePanel(_ name: String) async throws {
            try await settle(view)
            try await capture(view, at: output.appendingPathComponent("history-tab-menu-\(name).png"))
        }
        func openMenu(_ name: String, _ expected: [String]) throws -> NSMenu {
            guard let menu = tab(in: view, title: name)?.menu(for: event),
                menu.items.map(\.title) == expected else {
                throw CaptureError("剪贴板标签菜单项不匹配")
            }
            return menu
        }
        func beginRename() async throws -> NSTextView {
            let menu = try openMenu(original, ["重命名", "删除历史…"])
            menu.performActionForItem(at: 0)
            try await waitFor { panel.tabTitleEditingOwner != nil && panel.firstResponder is NSTextView }
            guard let editor = panel.firstResponder as? NSTextView, editor.string == original,
                editor.selectedRange() == NSRange(location: 0, length: (original as NSString).length) else {
                throw CaptureError("未进入剪贴板标签编辑态")
            }
            return editor
        }
        ui.state.chooseBoard(nil)
        try await waitFor { ui.state.visibleItems.count == 2 && tab(in: view, title: original) != nil }
        if let id = ui.state.visibleItems.first?.id {
            let keep = try ui.store.createPinboard(name: "保留分组", colorHex: "#FF383C")
            try ui.store.assign(orderedIDs: [id], to: keep.id)
        }
        if let item = ui.state.visibleItems.last?.item() { ui.state.select(item) }
        let ids = ui.state.visibleItems.map(\.id)
        let selection = ui.state.orderedSelectionIDs
        try await capturePanel("before")
        let cancel = try await beginRename()
        try await capturePanel("editing")
        cancel.insertText("这次不保存", replacementRange: cancel.selectedRange())
        cancel.doCommand(by: #selector(NSResponder.cancelOperation(_:)))
        try await waitFor { panel.tabTitleEditingOwner == nil && tab(in: view, title: original) != nil }
        try await capturePanel("canceled")
        let commit = try await beginRename()
        commit.insertText(saved, replacementRange: commit.selectedRange())
        commit.doCommand(by: #selector(NSResponder.insertNewline(_:)))
        try await waitFor { panel.tabTitleEditingOwner == nil && tab(in: view, title: saved) != nil }
        guard ui.state.visibleItems.map(\.id) == ids && ui.state.orderedSelectionIDs == selection else {
            throw CaptureError("剪贴板标签改名影响了卡片或选区")
        }
        try await capturePanel("saved")
        try ui.store.eraseHistory()
        try await waitFor { ui.state.visibleItems.isEmpty }
        _ = try openMenu(saved, ["重命名"])
        try await capturePanel("empty")
        try verifyBackground(panel, originalForeground)
        print("AppKit history tab verified menu rows, rename selection, Escape, Return, and empty menu.")
    }

    @MainActor static func captureGroupRecolor(ui: ReplicaUIController, view: NSView,
        originalForeground: pid_t?, output: URL) async throws {
        let group = try ui.store.createPinboard(name: "改色对照", colorHex: "#F0554D")
        _ = try ui.store.createIntentText("同一张卡片 · 独立预览", destination: .pinboard(group.id))
        let item = try ui.store.createIntentText("同一张卡片 · 附着预览", destination: .pinboard(group.id))
        ui.state.chooseBoard(group.id)
        try await waitFor { ui.state.visibleItems.first?.id == item.id && tab(in: view, title: group.name) != nil }
        guard let collection = ui.state.collectionOwner, let anchor = collection.previewAnchor(for: item.id),
              let target = tab(in: view, title: group.name),
              let event = NSEvent.mouseEvent(with: .rightMouseDown, location: .zero, modifierFlags: [],
                 timestamp: ProcessInfo.processInfo.systemUptime, windowNumber: ui.panel.windowNumber,
                 context: nil, eventNumber: 1, clickCount: 1, pressure: 1) else {
            throw CaptureError("找不到原生标签与预览入口")
        }
        var input: ClipboardRestoreItem?
        collection.previewItem(at: 0) { current, _ in if current.id == item.id { input = current } }
        guard let input else { throw CaptureError("缺少分组卡片的原生预览输入") }
        let preview = makeOriginalReplicaNativePreview(state: ui.state, input: input)
        let popover = OriginalPreviewPopover(registry: OriginalPreviewWindowRegistry(),
            isScreenSharingContentVisible: { true }, visibilityChanges: Empty<Bool, Never>().eraseToAnyPublisher())
        popover.show(itemIdentity: input.previewIdentity, itemIdentifier: input.previewIdentifier,
            input: input, contentView: preview, relativeTo: anchor)
        defer { popover.close() }
        let originalIDs = ui.state.visibleItems.map(\.id)
        let originalSelection = ui.state.selection
        for (state, color, title) in [("before", OriginalPinboardColor.red, "红色"), ("after", .blue, "蓝色")] {
            if state == "after" {
                guard let colors = target.menu(for: event)?.items.last?.submenu, let action = colors.item(withTitle: title) else {
                    throw CaptureError("找不到原生蓝色菜单动作")
                }
                colors.performActionForItem(at: colors.index(of: action))
            }
            try await waitFor {
                input.previewPinboard()?.colorCode == color.canonicalColorCode &&
                ui.state.visibleItems.map(\.id) == originalIDs && ui.state.selection == originalSelection
            }
            try await settle(view)
            try await settle(preview)
            try await capture(view, at: output.appendingPathComponent("group-recolor-panel-\(state).png"))
            try await capture(preview, at: output.appendingPathComponent("group-recolor-preview-\(state).png"))
        }
        try verifyBackground(ui.panel, originalForeground)
        print("AppKit recolor: red to blue through original menu, preview still open, group cards and selection retained.")
    }

    @MainActor static func captureGroupRemoval(store: ClipboardStore, state: ReplicaUIState, panel: NSWindow,
        view: NSView, originalForeground: pid_t?, output: URL) async throws {
        var groups: [(board: Pinboard, cardID: UUID)] = []
        for suffix in ["A", "B", "C"] {
            let board = try store.createPinboard(name: "删除对照 \(suffix)", colorHex: "#FF3B30")
            let card = try store.createIntentText("分组 \(suffix) 的示例卡片", destination: .pinboard(board.id))
            groups.append((board, card.id))
        }
        func captureState(at index: Int, name: String) async throws {
            let current = groups[index]
            try await waitFor {
                state.pinboardID == current.board.id && state.visibleItems.map(\.id) == [current.cardID]
            }
            try await settle(view)
            try await capture(view, at: output.appendingPathComponent(name + ".png"))
        }
        state.chooseBoard(groups[1].board.id)
        try await captureState(at: 1, name: "group-removal-before")
        for (removed, expected, name) in [(1, 2, "group-removal-next"), (2, 0, "group-removal-last")] {
            let identifier = groups[removed].board.id.uuidString
            guard let target = store.tabListTarget(identifier: identifier) else {
                throw CaptureError("找不到待删除的标签")
            }
            try store.removeList(target)
            try await captureState(at: expected, name: name)
        }
        try verifyBackground(panel, originalForeground)
        print("原生分组快照验证通过。中间标签删除后选中右邻，末尾标签删除后选中左邻。")
    }

    @MainActor static func captureSelectedEditors(store: ClipboardStore, state: ReplicaUIState, file: URL,
        panel: NSWindow, panelView: NSView, screen: NSScreen, originalForeground: pid_t?, output: URL) async throws {
        let firstText = "多选编辑第一条原文"
        let secondText = "多选编辑第二条原文"
        let group = try store.createPinboard(name: "多选编辑对照", colorHex: "#FF3B30")
        let first = try store.createIntentText(firstText, destination: .pinboard(group.id))
        let second = try store.createIntentText(secondText, destination: .pinboard(group.id))
        let fileID = try store.add(ClipboardItem(createdAt: .now, kind: .files, sourceName: "合成编辑样本",
            payloads: ["public.file-url": Data(file.absoluteString.utf8)]))
        try store.assign(ids: [fileID], to: group.id)
        state.chooseBoard(group.id)
        try await waitFor { state.visibleItems.count == 3 }
        guard let collection = state.collectionOwner else { throw CaptureError("缺少原生卡片容器") }
        let items = state.visibleItems
        guard let fileItem = items.first(where: { $0.id == fileID }),
            fileItem.requiredRestoreItem().previewRawType() == 3
        else { throw CaptureError("缺少原始文件卡片") }
        state.select(fileItem.requiredItem())
        try await settle(panelView)
        try await capture(panelView, at: output.appendingPathComponent("card-selection-editor-file-only.png"))
        state.select(items[0].requiredItem())
        for item in items.dropFirst() { state.select(item.requiredItem(), modifiers: .command) }
        try await settle(panelView)
        guard state.orderedSelectionIDs == items.map(\.id) else { throw CaptureError("未保留混合选区次序") }
        try await capture(panelView, at: output.appendingPathComponent("card-selection-editor-mixed-selection.png"))
        var windows: [OriginalPreviewWindow] = []
        defer { windows.forEach { $0.close() } }
        let editItems = items.filter { $0.id == first.id || $0.id == second.id }
        let backdrop = NSColor(srgbRed: 0.95, green: 0.95, blue: 0.95, alpha: 1)
        for (index, item) in editItems.enumerated() {
            guard let itemIndex = items.firstIndex(where: { $0.id == item.id }) else { throw CaptureError("缺少原始卡片") }
            _ = collection.previewAnchor(for: item.id)
            var source: ClipboardRestoreItem?
            collection.previewItem(at: itemIndex) { source = $0; _ = $1 }
            guard let source else { throw CaptureError("缺少原始预览输入") }
            let content = makeOriginalReplicaNativePreview(state: state, input: source)
            let window = OriginalPreviewWindow()
            window.appearance = panel.appearance
            let offset = CGFloat(index * 30)
            window.setFrameOrigin(NSPoint(x: screen.frame.maxX + 200 + offset, y: screen.frame.maxY + 200 - offset))
            let controller = NSViewController()
            controller.view = content
            window.contentViewController = controller
            window.setContentSize(content.frame.size)
            windows.append(window)
            window.orderBack(nil)
            content.f_10007be8c()
            try await settle(content)
            let expected = item.id == first.id ? firstText : secondText
            guard !content.editorHeader.isHidden,
                let editor = (content.itemContentView as? NSScrollView)?.documentView as? NSTextView,
                editor.isEditable, editor.string == expected
            else { throw CaptureError("原生编辑器未显示所选文本") }
            let name = index == 0 ? "card-selection-editor-first.png" : "card-selection-editor-last.png"
            try await capture(content, at: output.appendingPathComponent(name), backdrop: backdrop)
            let changed = item.id == first.id ? "多选编辑第一条已保存" : "这条草稿被取消"
            editor.insertText(changed, replacementRange: NSRange(location: 0, length: editor.string.utf16.count))
            if item.id == first.id { content.f_10007c080() }
            else { content.f_10007c1fc() }
        }
        try await waitFor {
            store.items.contains { $0.id == first.id && $0.plainText == "多选编辑第一条已保存" } &&
                store.items.contains { $0.id == second.id && $0.plainText == secondText }
        }
        try verifyBackground(panel, originalForeground)
        print("macOS mixed selection and independent native text editor save/cancel verified.")
    }

    @MainActor static func captureNewText(store: ClipboardStore, state: ReplicaUIState, group: Pinboard,
        panel: NSWindow, panelView: NSView, screen: NSScreen, originalForeground: pid_t?, output: URL) async throws {
        state.chooseBoard(group.id)
        let frame = NSRect(x: screen.frame.maxX + 200, y: screen.frame.maxY + 200, width: 500, height: 360)
        let window = NSWindow(contentRect: frame, styleMask: [.borderless], backing: .buffered, defer: false)
        defer { window.close() }
        window.appearance = NSAppearance(named: .aqua)
        var closed = false
        let view = NSHostingView(rootView: ReplicaEditorView(state: state, item: nil, close: { closed = true }))
        window.contentView = view
        window.orderBack(nil)
        try await settle(view)
        try await capture(view, at: output.appendingPathComponent("new-text-editor-empty.png"))
        func findText(_ view: NSView) -> NSTextView? {
            if let text = view as? NSTextView { return text }
            return view.subviews.lazy.compactMap(findText).first
        }
        guard let text = findText(view), text.string.isEmpty else { throw CaptureError("没找到空白原生文本编辑器") }
        let sample = "合成文本新建对照"
        text.insertText(NSAttributedString(string: sample, attributes: [.font: NSFont.boldSystemFont(ofSize: 14)]),
                        replacementRange: NSRange(location: 0, length: 0))
        try await settle(view)
        try await capture(view, at: output.appendingPathComponent("new-text-editor-ready.png"))
        guard let save = NSEvent.keyEvent(with: .keyDown, location: .zero, modifierFlags: .command,
            timestamp: ProcessInfo.processInfo.systemUptime, windowNumber: window.windowNumber, context: nil,
            characters: "s", charactersIgnoringModifiers: "s", isARepeat: false, keyCode: 1),
            text.performKeyEquivalent(with: save), closed
        else { throw CaptureError("macOS 编辑器未处理保存快捷键") }
        try await waitFor {
            store.items.contains { $0.originalTitle == sample && $0.plainText == sample && $0.isInHistory &&
                $0.pinboardIDs.contains(group.id) && $0.payloads["public.rtf"] != nil }
        }
        try await settle(panelView)
        try await capture(panelView, at: output.appendingPathComponent("new-text-editor-created.png"))
        try verifyBackground(panel, originalForeground)
        print("macOS new text editor, native save shortcut, RTF, history and active group verified.")
    }

    @MainActor static func verifyBackground(_ panel: NSWindow, _ originalForeground: pid_t?) throws {
        let finalForeground = NSWorkspace.shared.frontmostApplication?.processIdentifier
        guard originalForeground == finalForeground, !panel.isKeyWindow else {
            throw CaptureError("前台焦点检查失败，开始 \(String(describing: originalForeground))，结束 \(String(describing: finalForeground))，参考窗为键盘焦点窗 \(panel.isKeyWindow)")
        }
    }

    @MainActor static func captureBurst(store: ClipboardStore, state: ReplicaUIState, panel: NSWindow, view: NSView,
                                      output: URL) async throws {
        let now = Date()
        let before = (0..<18).map { index in
            textRecord(String(format: "连续复制对照 %02d", index), at: now.addingTimeInterval(Double(index - 20)))
        }
        for item in before { _ = try store.add(item) }
        try await waitFor { state.visibleItems.count == before.count }
        try await settle(view)
        let selected = before[13]
        state.select(selected)
        try await settle(view)
        guard let collection = state.collectionOwner,
              let scroll = collection.subviews.compactMap({ $0 as? NSScrollView }).first,
              panel.makeFirstResponder(collection) else {
            throw CaptureError("缺少连续复制参考的滚动区域或卡片焦点")
        }
        scroll.contentView.bounds.origin.x = 512
        try await settle(view)
        let previousOffset = scroll.contentView.bounds.minX
        guard previousOffset > 0, state.orderedSelectionIDs == [selected.id] else {
            throw CaptureError("连续复制前未选中参考卡片或未离开首屏")
        }
        try await capture(view, at: output.appendingPathComponent("capture-burst-before.png"))
        let updates = (0..<3).map { index in
            textRecord(String(format: "连续复制对照 新项 %02d", index), at: now.addingTimeInterval(Double(index)))
        }
        for item in updates { _ = try store.add(item) }
        do {
            try await waitFor {
                state.visibleItems.count == before.count + updates.count &&
                    Set(state.visibleItems.map { $0.id }).isSuperset(of: updates.map { $0.id })
            }
        } catch {
            let newMatches = state.visibleItems.filter { entry in updates.contains { $0.id == entry.id } }.count
            throw CaptureError("连续复制后：已保存 \(store.items.count) 条，当前历史 \(state.visibleItems.count) 条，显示新项 \(newMatches) 条")
        }
        try await settle(view)
        try await capture(view, at: output.appendingPathComponent("capture-burst-after.png"))
        let retained = state.orderedSelectionIDs == [selected.id]
        print("连续复制：原选区保留 \(retained)，横向位置 \(previousOffset) → \(scroll.contentView.bounds.minX)")
        guard retained, abs(scroll.contentView.bounds.minX - previousOffset) < 1 else {
            throw CaptureError("连续复制后选区或视口移动")
        }
    }

    @MainActor static func captureClearHistoryConfirmation(state: ReplicaUIState, screen: NSScreen,
        output: URL, originalForeground: pid_t?) async throws {
        let settings = NSPanel(contentRect: NSRect(x: screen.frame.maxX + 200, y: screen.frame.maxY + 200,
                                                   width: 648, height: 600),
                               styleMask: [.titled, .closable, .fullSizeContentView, .nonactivatingPanel],
                               backing: .buffered, defer: false)
        settings.titleVisibility = .hidden
        settings.titlebarAppearsTransparent = true
        settings.appearance = NSAppearance(named: .aqua)
        settings.contentViewController = NSHostingController(rootView: ReplicaSettingsView(state: state)
            .frame(width: 648, height: 600))
        settings.orderBack(nil)
        defer { settings.orderOut(nil) }
        let alert = NSAlert()
        alert.messageText = "您确定要删除剪贴板历史记录吗？"
        alert.informativeText = "已固定的项目和 Pasto 不会被删除。此操作无法撤销。"
        let delete = alert.addButton(withTitle: "删除历史")
        delete.hasDestructiveAction = true
        delete.keyEquivalent = ""
        let cancel = alert.addButton(withTitle: "取消")
        cancel.keyEquivalent = "\r"
        alert.window.defaultButtonCell = cancel.cell as? NSButtonCell
        var response: NSApplication.ModalResponse?
        alert.beginSheetModal(for: settings) { response = $0 }
        guard let content = alert.window.contentView else { throw CaptureError("没有原生确认表单") }
        try await settle(content)
        guard settings.attachedSheet === alert.window, alert.window.defaultButtonCell === cancel.cell else {
            throw CaptureError("删除历史表单未设置取消为默认按钮")
        }
        try await capture(content, at: output.appendingPathComponent("settings-clear-history-sheet.png"),
            backdrop: NSColor(srgbRed: 0.965, green: 0.965, blue: 0.965, alpha: 1))
        print("native clear sheet:", content.bounds, "delete:", delete.frame, "cancel:", cancel.frame)
        cancel.performClick(nil)
        try await waitFor { response != nil && settings.attachedSheet == nil }
        guard response == .alertSecondButtonReturn else { throw CaptureError("原生取消按钮意外确认了删除") }
        settings.orderOut(nil)
        if NSApp.isActive { NSApp.deactivate() }
        try await waitFor { NSWorkspace.shared.frontmostApplication?.processIdentifier == originalForeground }
        try verifyBackground(settings, originalForeground)
        print("Native history clear sheet returned Cancel and restored foreground.")
    }

    @MainActor static func captureSettingsDetail(state: ReplicaUIState, screen: NSScreen, originalForeground: pid_t?,
                                                 output: URL, dark: Bool = false) async throws {
        let settings = NSWindow(contentRect: NSRect(x: screen.frame.maxX + 200, y: screen.frame.maxY + 200,
                                                    width: 648, height: 606),
                                styleMask: [.titled, .closable, .fullSizeContentView], backing: .buffered, defer: false)
        settings.titleVisibility = .hidden
        settings.titlebarAppearsTransparent = true
        settings.toolbar = NSToolbar(identifier: "PastoReferenceSettings")
        if dark { state.store.preferences.appearance = "dark" }
        settings.appearance = NSAppearance(named: dark ? .darkAqua : .aqua)
        settings.contentViewController = NSHostingController(rootView: ReplicaSettingsView(state: state)
            .frame(width: 648, height: 606)
            .background(Color(nsColor: .windowBackgroundColor)))
        guard let view = settings.contentView else { throw CaptureError("无法创建原生设置视图") }
        settings.orderBack(nil)
        defer { settings.orderOut(nil) }
        try await settle(view)
        guard view.bounds.height >= 600 else { throw CaptureError("设置窗口内容未展开到参考尺寸") }
        guard let sidebar = table(in: view, minimumRows: 4) else { throw CaptureError("没有原生设置侧栏") }
        if ProcessInfo.processInfo.environment["PASTO_REFERENCE_SETTINGS_RETENTION"] == "1" {
            sidebar.selectRowIndexes(IndexSet(integer: 0), byExtendingSelection: false)
            try await settle(view)
            func findRetention(in root: NSView) -> OriginalHistoryCapacityControl? {
                (root as? OriginalHistoryCapacityControl) ?? root.subviews.lazy.compactMap { findRetention(in: $0) }.first
            }
            guard let retention = findRetention(in: view),
                  state.store.preferences.historyRetentionDays == 7,
                  retention.slider.doubleValue == 2,
                  retention.slider.numberOfTickMarks == 5 else { throw CaptureError("原生设置未显示默认一周和五个刻度") }
            _ = retention.scrollToVisible(retention.bounds)
            try await settle(view)
            try await capture(retention, at: output.appendingPathComponent("settings-retention-week.png"),
                backdrop: NSColor(srgbRed: 0.955, green: 0.955, blue: 0.955, alpha: 1))
            for (position, days, file) in [(2.5, 14, "fortnight"), (3.14, 60, "two-months"), (1.0, 1, "one-day")] {
                retention.slider.doubleValue = position
                _ = retention.slider.sendAction(retention.slider.action, to: retention.slider.target)
                try await waitFor { state.store.preferences.historyRetentionDays == days }
                try await settle(view)
                try await capture(retention, at: output.appendingPathComponent("settings-retention-\(file).png"),
                    backdrop: NSColor(srgbRed: 0.955, green: 0.955, blue: 0.955, alpha: 1))
            }
            try verifyBackground(settings, originalForeground)
            print("macOS native retention slider committed 14, 60, then 1 days.")
            return
        }
        if dark {
            for (index, name) in ["general", "privacy", "shortcuts", "mcp"].enumerated() {
                sidebar.selectRowIndexes(IndexSet(integer: index), byExtendingSelection: false)
                try await settle(view)
                try await capture(view, at: output.appendingPathComponent("settings-dark-\(name).png"))
            }
            sidebar.selectRowIndexes(IndexSet(integer: 0), byExtendingSelection: false)
            state.store.preferences.pasteToActiveApp = false
            try await settle(view)
            try await capture(view, at: output.appendingPathComponent("settings-dark-clipboard.png"))
            try verifyBackground(settings, originalForeground)
            print("Captured all four macOS settings pages in Dark Aqua and the alternate paste destination.")
            return
        }
        sidebar.selectRowIndexes(IndexSet(integer: 0), byExtendingSelection: false)
        let previousDestination = state.store.preferences.pasteToActiveApp
        for (toActiveApp, name) in [(true, "settings-destination-active-view"), (false, "settings-destination-clipboard-view")] {
            state.store.preferences.pasteToActiveApp = toActiveApp
            try await settle(view)
            try await capture(view, at: output.appendingPathComponent(name + ".png"))
        }
        state.store.preferences.pasteToActiveApp = previousDestination
        sidebar.selectRowIndexes(IndexSet(integer: 1), byExtendingSelection: false)
        try await settle(view)
        try await capture(view, at: output.appendingPathComponent("settings-privacy-empty.png"))
        state.store.preferences.ignoreTransientContent = false
        try await settle(view)
        try await capture(view, at: output.appendingPathComponent("settings-privacy-toggle.png"))
        state.store.preferences.ignoreTransientContent = true
        state.store.preferences.excludedBundleIDs = ["com.apple.finder", "com.apple.TextEdit"]
        try await settle(view)
        guard let list = table(in: view, minimumRows: 2, excluding: sidebar), list.numberOfRows == 2 else {
            throw CaptureError("忽略应用列表未显示两项")
        }
        try await capture(view, at: output.appendingPathComponent("settings-privacy-apps.png"))
        list.selectRowIndexes(IndexSet(integersIn: 0..<2), byExtendingSelection: false)
        try await settle(view)
        try await capture(view, at: output.appendingPathComponent("settings-privacy-apps-selected.png"))
        sidebar.selectRowIndexes(IndexSet(integer: 2), byExtendingSelection: false)
        state.store.preferences.historyShortcut = nil
        try await settle(view)
        try await capture(view, at: output.appendingPathComponent("settings-shortcuts-cleared.png"))
        let bareF9 = UInt32(kVK_F9)
        guard OriginalShortcutFunctions.f_1001ebc2c(keyCode: bareF9, modifierRawValue: 0),
              OriginalShortcutFunctions.f_1001e7e50(keyCode: Int(bareF9)) == "F9" else {
            throw CaptureError("原生录入器未接受独立 F9")
        }
        state.store.preferences.historyShortcut = KeyboardShortcut(keyCode: bareF9, modifierRawValue: 0)
        try await settle(view)
        try await capture(view, at: output.appendingPathComponent("settings-shortcuts-function-key-view.png"))
        state.store.preferences.historyShortcut = .historyDefault
        state.store.preferences.stackShortcut = KeyboardShortcut(keyCode: bareF9, modifierRawValue: 0)
        try await settle(view)
        try await capture(view, at: output.appendingPathComponent("settings-shortcuts-stack-f9.png"))
        let modifiers: NSEvent.ModifierFlags = [.control, .shift, .option]
        state.store.preferences.historyShortcut = KeyboardShortcut(keyCode: UInt32(kVK_F10), modifierRawValue: modifiers.rawValue)
        try await settle(view)
        try await capture(view, at: output.appendingPathComponent("settings-shortcuts-long-chord.png"))
        let symbols: [UInt32] = [UInt32(kVK_ANSI_Semicolon), UInt32(kVK_ANSI_Minus)]
        state.store.preferences.historyShortcut = KeyboardShortcut(keyCode: symbols[0],
            modifierRawValue: NSEvent.ModifierFlags.control.rawValue)
        state.store.preferences.stackShortcut = KeyboardShortcut(keyCode: symbols[1],
            modifierRawValue: NSEvent.ModifierFlags.control.rawValue)
        try await settle(view)
        try await capture(view, at: output.appendingPathComponent("settings-shortcuts-punctuation.png"))
        print("AppKit shortcut base-key labels:", symbols.map { OriginalShortcutFunctions.f_1001e7e50(keyCode: $0) })
        try verifyBackground(settings, originalForeground)
        print("macOS AppKit settings state references captured.")
    }

    @MainActor static func table(in view: NSView, minimumRows: Int, excluding excluded: NSTableView? = nil) -> NSTableView? {
        if let table = view as? NSTableView, table !== excluded, table.numberOfRows >= minimumRows { return table }
        return view.subviews.lazy.compactMap { table(in: $0, minimumRows: minimumRows, excluding: excluded) }.first
    }

    @MainActor static func captureCardDates(store: ClipboardStore, state: ReplicaUIState, panel: NSWindow, view: NSView,
                                           output: URL) async throws {
        let board = try store.createPinboard(name: "定位对照组", colorHex: "#FF453A")
        let reference = Date()
        let fixtures: [(String, Double, Bool)] = [
            ("秒级", 13, true), ("昨天", 27 * 3600, true), ("上周", 196 * 3600, true),
            ("月份", 35 * 86400, true), ("仅分组", 180 * 86400, false)
        ]
        var ids: [UUID] = []
        for (name, seconds, inHistory) in fixtures {
            var item = textRecord("时间对照 " + name, at: reference.addingTimeInterval(-seconds))
            item.pinboardIDs = [board.id]
            item.pinboardOwnerID = board.id
            item.isInHistory = inHistory
            ids.append(try store.add(item))
        }
        state.chooseBoard(board.id)
        try await waitFor { state.visibleItems.map(\.id) == ids }
        try await settle(view)
        try await capture(view, at: output.appendingPathComponent("card-dates-regular.png"))
        var frame = panel.frame
        frame.size.height = 244
        panel.setFrame(frame, display: false)
        try await settle(view)
        guard view.bounds.height < 290 else { throw CaptureError("参考窗口没有切到紧凑尺寸") }
        try await capture(view, at: output.appendingPathComponent("card-dates-compact.png"))
    }

    @MainActor static func captureFarCards(store: ClipboardStore, state: ReplicaUIState, panel: NSWindow, view: NSView, output: URL) async throws {
        guard let collection = state.collectionOwner else { throw CaptureError("缺少原生卡片列表") }
        let board = try store.createPinboard(name: "定位对照组", colorHex: "#FF453A")
        let target = try store.createIntentText("定位同组专属", destination: .pinboard(board.id))
        for index in 0..<65 {
            _ = try store.createIntentText(String(format: "定位合成记录 %02d", index), destination: .pinboard(board.id))
        }
        for title in ["排序对照 分组 A", "排序对照 分组 B"] {
            _ = try store.createIntentText(title, destination: .pinboard(board.id))
        }
        let earlier = try store.createIntentText("深度定位组样本 000", destination: .pinboard(board.id))
        for index in 1..<120 {
            _ = try store.createIntentText(String(format: "深度定位组样本 %03d", index), destination: .pinboard(board.id))
        }
        panel.makeFirstResponder(collection)
        state.pendingListFocus = .init(itemID: target.id, pinboardID: board.id, horizontalOffset: nil)
        state.chooseListForItemReveal(board.id)
        try await waitFor {
            state.visibleItems.count == 188 && state.visibleItems.last?.id == target.id &&
                state.orderedSelectionIDs == [target.id] && collection.horizontalOffsetForVisibleItem(target.id) != nil
        }
        try await Task.sleep(for: .milliseconds(120))
        try await settle(view)
        try await capture(view, at: output.appendingPathComponent("card-deep-location-after.png"))
        state.pendingListFocus = .init(itemID: earlier.id, pinboardID: board.id, horizontalOffset: 60)
        state.chooseListForItemReveal(board.id)
        try await waitFor {
            state.visibleItems.count > 119 && state.visibleItems[119].id == earlier.id && state.orderedSelectionIDs == [earlier.id] &&
                collection.horizontalOffsetForVisibleItem(earlier.id).map { (0...100).contains($0) } == true
        }
        try await settle(view)
        try await capture(view, at: output.appendingPathComponent("card-deep-location-earlier-page.png"))
    }

    @MainActor static func captureFilePreview(store: ClipboardStore, state: ReplicaUIState, panel: NSPanel,
        screen: NSScreen, output: URL) async throws {
        var becameKey = false
        let observer = NotificationCenter.default.addObserver(forName: NSWindow.didBecomeKeyNotification, object: nil, queue: .main) { _ in
            MainActor.assumeIsolated { becameKey = true }
        }
        defer { NotificationCenter.default.removeObserver(observer) }
        let directory = FileManager.default.temporaryDirectory.appendingPathComponent("pasto-file-preview-" + UUID().uuidString.prefix(8))
        try FileManager.default.createDirectory(at: directory, withIntermediateDirectories: true)
        defer { try? FileManager.default.removeItem(at: directory) }
        let first = directory.appendingPathComponent("单个文件.txt")
        let second = directory.appendingPathComponent("另一个文件.txt")
        let missing = directory.appendingPathComponent("已移动的文件.txt")
        try Data("文件预览对照\n第二行文本".utf8).write(to: first)
        try Data("多项预览对照".utf8).write(to: second)
        let pdf = ProcessInfo.processInfo.environment["PASTO_REFERENCE_PDF_FILE"].map { URL(fileURLWithPath: $0) }
        let checkSavedSize = ProcessInfo.processInfo.environment["PASTO_REFERENCE_FILE_SAVED_SIZE"] == "1"
        let fixtures = checkSavedSize ? [("before", [first]), ("changed", [first]), ("removed", [first])] :
            pdf.map { [("pdf", [$0])] } ?? [("single", [first]), ("multiple", [first, second]), ("missing", [missing])]
        var sameRecord: UUID?
        var capturedSize: Int?
        var originalFooter: String?
        func descendants(_ view: NSView) -> [NSView] { [view] + view.subviews.flatMap(descendants) }
        for (kind, urls) in fixtures {
            let id: UUID
            if checkSavedSize, let sameRecord {
                id = sameRecord
                if kind == "changed" { try Data(repeating: 65, count: 2048).write(to: first, options: .atomic) }
                else { try FileManager.default.removeItem(at: first) }
            } else {
                let encoded = try JSONEncoder().encode(urls.map { ["public.file-url": Data($0.absoluteString.utf8)] })
                let source = ClipboardItem(createdAt: .now, kind: .files, sourceName: "测试应用",
                    payloads: ["com.pastereplica.internal.items+json": encoded])
                id = try store.add(source)
                if checkSavedSize { sameRecord = id }
            }
            try await waitFor { state.visibleItems.first?.id == id }
            guard let collection = state.collectionOwner, let anchor = collection.previewAnchor(for: id) else {
                throw CaptureError("无法找到文件卡片锚点")
            }
            var selected: ClipboardRestoreItem?
            collection.previewItem(at: 0) { item, _ in if item.id == id { selected = item } }
            guard let item = selected, item.resolvedItem().decodedFilePreviewMetadata?.paths.count == urls.count else {
                throw CaptureError("文件记录缺少对应路径")
            }
            let preview = makeOriginalReplicaNativePreview(state: state, input: item)
            let popup = OriginalPreviewPopover(registry: OriginalPreviewWindowRegistry(), isScreenSharingContentVisible: { true },
                visibilityChanges: Empty<Bool, Never>().eraseToAnyPublisher())
            defer { popup.close() }
            popup.show(itemIdentity: item.previewIdentity, itemIdentifier: item.previewIdentifier,
                input: item, contentView: preview, relativeTo: anchor)
            try await Task.sleep(for: .milliseconds(450))
            try await settle(preview)
            let labels = descendants(preview.footer).compactMap { $0 as? NSTextField }.map(\.stringValue)
            guard let reveal = descendants(preview.footer).compactMap({ $0 as? OriginalToolbarButton }).first,
                reveal.isEnabled, labels.contains(where: { value in
                    urls.count != 1 || value.contains(urls[0].lastPathComponent)
                }) else { throw CaptureError("文件预览页脚未准备好") }
            print("file-reference \(kind) screen=\(screen.frame.size) window=\(preview.bounds.size) body=\(preview.itemContentView.frame) footer=\(preview.footer.frame) labels=\(labels)")
            if checkSavedSize {
                guard let size = item.resolvedItem().decodedFilePreviewMetadata?.totalSize, size > 0,
                    let label = labels.first(where: { $0.contains(first.lastPathComponent) && $0.contains("  ·  ") })
                    else { throw CaptureError("缺少复制时的大小或页脚") }
                if let capturedSize, let originalFooter {
                    guard capturedSize == size, originalFooter == label else {
                        throw CaptureError("文件修改后，页脚没有保留复制时的大小")
                    }
                } else {
                    capturedSize = size
                    originalFooter = label
                }
                try await capture(preview, at: output.appendingPathComponent("file-saved-size-\(kind).png"),
                    backdrop: NSColor(srgbRed: 0.95, green: 0.95, blue: 0.95, alpha: 1))
                continue
            }
            for (appearance, mode) in [(NSAppearance.Name.aqua, "light"), (.darkAqua, "dark")] {
                preview.appearance = NSAppearance(named: appearance)
                let background = mode == "dark" ? NSColor(srgbRed: 0.18, green: 0.18, blue: 0.18, alpha: 1) :
                    NSColor(srgbRed: 0.95, green: 0.95, blue: 0.95, alpha: 1)
                try await settle(preview)
                let image = kind == "pdf" ? "pdf-quick-look-shell-\(mode).png" : "file-preview-\(kind)-\(mode).png"
                try await capture(preview, at: output.appendingPathComponent(image), backdrop: background)
            }
        }
        guard !becameKey, !panel.isKeyWindow, !NSApplication.shared.isActive else {
            throw CaptureError("文件取证窗口获得了焦点")
        }
        print("Captured file views without making a reference window key.")
    }

    @MainActor static func captureLinkPreview(store: ClipboardStore, state: ReplicaUIState, panel: NSPanel,
        screen: NSScreen, originalForeground: pid_t?, output: URL) async throws {
        let url = "https://www.example.com/pasto?mode=preview#copy"
        let fixture = ClipboardItem(createdAt: .now, kind: .link, plainText: url, sourceName: "测试应用",
            payloads: ["public.utf8-plain-text": Data(url.utf8)])
        let id = try store.add(fixture)
        try await waitFor { state.visibleItems.first?.id == id }
        guard let collection = state.collectionOwner, let anchor = collection.previewAnchor(for: id) else {
            throw CaptureError("无法找到链接卡片锚点")
        }
        var linked: ClipboardRestoreItem?
        collection.previewItem(at: 0) { item, _ in if item.id == id { linked = item } }
        guard let input = linked, input.previewLinkURL()?.absoluteString == url else {
            throw CaptureError("预览缺少完整链接")
        }
        func descendants(_ view: NSView) -> [NSView] { [view] + view.subviews.flatMap(descendants) }
        let view = makeOriginalReplicaNativePreview(state: state, input: input)
        let registry = OriginalPreviewWindowRegistry()
        let popup = OriginalPreviewPopover(registry: registry, isScreenSharingContentVisible: { true },
            visibilityChanges: Empty<Bool, Never>().eraseToAnyPublisher())
        popup.makeContentView = { makeOriginalReplicaNativePreview(state: state, input: $0) }
        defer { popup.close() }
        popup.show(itemIdentity: input.previewIdentity, itemIdentifier: input.previewIdentifier, input: input,
            contentView: view, relativeTo: anchor)
        try await settle(view)
        guard let open = descendants(view.footer).compactMap({ $0 as? OriginalToolbarButton }).first, open.isEnabled,
            descendants(view.footer).compactMap({ $0 as? NSTextField }).contains(where: { $0.stringValue == url }) else {
            throw CaptureError("链接页脚缺少浏览器按钮或完整地址")
        }
        print("link-reference screen=\(screen.frame.size), size=\(view.bounds.size) body=\(view.itemContentView.frame) footer=\(view.footer.frame) action-width=\(open.frame.width)")
        for (appearance, mode) in [(NSAppearance.Name.aqua, "light"), (.darkAqua, "dark")] {
            view.appearance = NSAppearance(named: appearance)
            let backdrop = mode == "dark" ? NSColor(srgbRed: 0.18, green: 0.18, blue: 0.18, alpha: 1) :
                NSColor(srgbRed: 0.95, green: 0.95, blue: 0.95, alpha: 1)
            for enabled in [true, false] {
                store.preferences.linkPreviewsEnabled = enabled
                try await settle(view)
                try await capture(view, at: output.appendingPathComponent("link-preview-\(mode)-\(enabled ? "on" : "off").png"),
                    backdrop: backdrop)
            }
        }
        store.preferences.linkPreviewsEnabled = true
        view.appearance = NSAppearance(named: .aqua)
        guard popup.popoverShouldDetach(popup),
            let window = popup.detachableWindow(for: popup) as? OriginalPreviewWindow,
            let detached = window.contentViewController?.view as? OriginalItemPreviewView else {
            throw CaptureError("无法生成独立链接预览")
        }
        defer { window.close() }
        window.setFrameOrigin(NSPoint(x: screen.frame.maxX + 200, y: screen.frame.maxY + 200))
        window.setContentSize(detached.frame.size)
        window.appearance = NSAppearance(named: .aqua)
        popup.close()
        detached.f_10007be8c()
        try await settle(detached)
        guard detached.previewHeader.isHidden,
            descendants(detached.itemContentView).compactMap({ $0 as? NSTextView }).contains(where: { $0.string == url }) else {
            throw CaptureError("链接编辑没有载入完整地址")
        }
        try await capture(detached, at: output.appendingPathComponent("link-preview-edit.png"),
            backdrop: NSColor(srgbRed: 0.95, green: 0.95, blue: 0.95, alpha: 1))
        detached.f_10007c1fc()
        try await settle(detached)
        try await capture(detached, at: output.appendingPathComponent("link-preview-cancelled.png"),
            backdrop: NSColor(srgbRed: 0.95, green: 0.95, blue: 0.95, alpha: 1))
        try verifyBackground(panel, originalForeground)
    }

    @MainActor static func capturePreviewAppearance(state: ReplicaUIState, panel: NSPanel, screen: NSScreen,
        originalForeground: pid_t?, output: URL, richPalette: Bool = false) async throws {
        let text = "同一张卡片\n切换深浅外观后保留正文。"
        let richText = NSAttributedString(string: "带蓝色文字的富文本",
            attributes: [.foregroundColor: NSColor(srgbRed: 0.12, green: 0.28, blue: 0.68, alpha: 1),
                         .font: NSFont.boldSystemFont(ofSize: 15)])
        let rich = try richText.data(from: NSRange(location: 0, length: richText.length),
            documentAttributes: [.documentType: NSAttributedString.DocumentType.rtf])
        let png = try makeImage()
        let imageItem = OriginalPasteboardItem()
        imageItem.f_10037d8c8(png, forType: "public.png")
        var fixtures: [(String, ClipboardItem)] = [
            ("text", ClipboardItem(createdAt: .now, plainText: text, sourceName: "测试应用",
                payloads: ["public.utf8-plain-text": Data(text.utf8)])),
            ("rich-text", ClipboardItem(createdAt: .now, plainText: richText.string, sourceName: "测试应用",
                payloads: ["public.utf8-plain-text": Data(richText.string.utf8), "public.rtf": rich])),
            ("image", ClipboardItem(createdAt: .now, kind: .image, sourceName: "测试应用",
                payloads: ["public.png": png], imagePreviewMetadata: OriginalImagePreviewMetadataGenerator.f_100313548([imageItem])))
        ]
        if richPalette {
            let blue = NSColor(srgbRed: 31 / 255.0, green: 71 / 255.0, blue: 173 / 255.0, alpha: 1)
            let yellow = NSColor(srgbRed: 1, green: 234 / 255.0, blue: 120 / 255.0, alpha: 1)
            let colored = NSMutableAttributedString(string: "蓝色正文保留其色相\n",
                attributes: [.foregroundColor: blue, .font: NSFont.boldSystemFont(ofSize: 16)])
            colored.append(NSAttributedString(string: "标注", attributes: [
                .foregroundColor: NSColor.black, .backgroundColor: yellow, .font: NSFont.systemFont(ofSize: 15)
            ]))
            let highlighted = NSAttributedString(string: "高亮覆盖整段文字",
                attributes: [.foregroundColor: NSColor.black, .backgroundColor: yellow, .font: NSFont.systemFont(ofSize: 16)])
            let uncolored = NSAttributedString(string: "粗体使用默认颜色",
                attributes: [.font: NSFont.boldSystemFont(ofSize: 16)])
            let white = NSAttributedString(string: "白色原文使用深色底",
                attributes: [.foregroundColor: NSColor.white, .font: NSFont.boldSystemFont(ofSize: 16)])
            fixtures = try [("palette", colored), ("highlight", highlighted), ("uncolored", uncolored), ("white", white)].map { name, sample in
                let encoded = try sample.data(from: NSRange(location: 0, length: sample.length),
                    documentAttributes: [.documentType: NSAttributedString.DocumentType.rtf])
                return ("rich-\(name)", ClipboardItem(createdAt: .now, plainText: sample.string, sourceName: "测试应用",
                    payloads: ["public.utf8-plain-text": Data(sample.string.utf8), "public.rtf": encoded]))
            }
        }
        for (name, fixture) in fixtures {
            let id = try state.store.add(fixture)
            try await waitFor { state.visibleItems.first?.id == id }
            guard let collection = state.collectionOwner, let anchor = collection.previewAnchor(for: id) else {
                throw CaptureError("无法找到预览参考卡片")
            }
            var input: ClipboardRestoreItem?
            collection.previewItem(at: 0) { item, _ in if item.id == id { input = item } }
            guard let input else { throw CaptureError("无法创建原生预览输入") }
            let view = makeOriginalReplicaNativePreview(state: state, input: input)
            let registry = OriginalPreviewWindowRegistry()
            let popover = OriginalPreviewPopover(registry: registry, isScreenSharingContentVisible: { true },
                visibilityChanges: Empty<Bool, Never>().eraseToAnyPublisher())
            popover.makeContentView = { makeOriginalReplicaNativePreview(state: state, input: $0) }
            defer { popover.close() }
            popover.show(itemIdentity: input.previewIdentity, itemIdentifier: input.previewIdentifier,
                input: input, contentView: view, relativeTo: anchor)
            if name == "text" {
                for (appearance, mode) in [(NSAppearance.Name.aqua, "light"), (.darkAqua, "dark")] {
                    view.appearance = NSAppearance(named: appearance)
                    try await settle(view)
                    try await capture(view, at: output.appendingPathComponent("preview-anchored-text-\(mode).png"))
                }
            }
            guard popover.popoverShouldDetach(popover),
                let window = popover.detachableWindow(for: popover) as? OriginalPreviewWindow,
                let detached = window.contentViewController?.view as? OriginalItemPreviewView else {
                throw CaptureError("无法生成独立原生预览")
            }
            defer { window.close() }
            window.setFrameOrigin(NSPoint(x: screen.frame.maxX + 200, y: screen.frame.maxY + 200))
            window.setContentSize(detached.frame.size)
            popover.close()
            for (appearance, mode) in [(NSAppearance.Name.aqua, "light"), (.darkAqua, "dark")] {
                window.appearance = NSAppearance(named: appearance)
                try await settle(detached)
                guard !detached.previewHeader.isHidden && registry.f_10008747c(itemIdentity: input.previewIdentity) === window else {
                    throw CaptureError("切换外观时原生预览失去当前卡片")
                }
                try await capture(detached, at: output.appendingPathComponent("preview-detached-\(name)-\(mode).png"))
            }
        }
        try verifyBackground(panel, originalForeground)
        if richPalette {
            print("AppKit captured four rich text palettes in light and dark appearance.")
        } else {
            print("AppKit captured anchored text and detached text, rich text, and image in light and dark appearance.")
        }
    }

    @MainActor static func captureDetachedPreview(store: ClipboardStore, state: ReplicaUIState, panel: NSWindow,
        originalForeground: pid_t?, output: URL, captureTitles: Bool = false, captureGroups: Bool = false,
        captureShare: Bool = false, captureHeader: Bool = false) async throws {
        let text = "编辑后仍是同一卡片"
        let bold = NSAttributedString(string: text, attributes: [.font: NSFont.boldSystemFont(ofSize: 13)])
        let rtf = try bold.data(from: NSRange(location: 0, length: bold.length),
            documentAttributes: [.documentType: NSAttributedString.DocumentType.rtf])
        let sampleID = try store.add(ClipboardItem(createdAt: .now, plainText: text, sourceName: "测试应用",
            payloads: ["public.utf8-plain-text": Data(text.utf8), "public.rtf": rtf]))
        try await waitFor { state.visibleItems.first?.id == sampleID }
        guard let collection = state.collectionOwner, collection.previewAnchor(for: sampleID) != nil else {
            throw CaptureError("原生卡片列表未显示合成富文本")
        }
        var reference: (ClipboardRestoreItem, NSView)?
        collection.previewItem(at: 0) { reference = ($0, $1) }
        guard let (item, anchor) = reference, item.id == sampleID else {
            throw CaptureError("原生预览锚点未选中合成富文本")
        }
        let anchored = makeOriginalReplicaNativePreview(state: state, input: item)

        let registry = OriginalPreviewWindowRegistry()
        let popover = OriginalPreviewPopover(registry: registry, isScreenSharingContentVisible: { true },
            visibilityChanges: Empty<Bool, Never>().eraseToAnyPublisher())
        popover.makeContentView = { makeOriginalReplicaNativePreview(state: state, input: $0) }
        defer { popover.close() }
        popover.show(itemIdentity: item.previewIdentity, itemIdentifier: item.previewIdentifier,
            input: item, contentView: anchored, relativeTo: anchor)
        try await settle(anchored)
        let backdrop = NSColor(srgbRed: 0.95, green: 0.95, blue: 0.95, alpha: 1)
        let editedTitle = "预览标题对照"
        if captureHeader {
            let header = anchored.previewHeader
            guard let close = header.subviews.compactMap({ $0 as? NSButton }).first,
                let title = header.subviews.compactMap({ $0 as? OriginalPreviewTitleLabel }).first,
                let row = header.subviews.compactMap({ $0 as? NSStackView }).first,
                let pin = row.arrangedSubviews.first as? OriginalToolbarButton,
                let share = row.arrangedSubviews.dropFirst().first as? OriginalToolbarButton,
                let edit = row.arrangedSubviews.last as? OriginalToolbarButton,
                let window = header.window, share.isEnabled else {
                throw CaptureError("预览标题栏尚未准备好")
            }
            func report(_ name: String, _ view: NSView) {
                let box = header.convert(view.bounds, from: view)
                print("preview-header \(name): x=\(box.minX), top=\(header.bounds.height-box.maxY), w=\(box.width), h=\(box.height)")
            }
            report("close", close); report("title", title); report("group", pin)
            report("share", share); report("edit", edit)
            func hover(_ kind: NSEvent.EventType, _ button: OriginalToolbarButton) {
                let point = button.convert(NSPoint(x: button.bounds.midX, y: button.bounds.midY), to: nil)
                let event = NSEvent.enterExitEvent(with: kind, location: point, modifierFlags: [], timestamp: 0,
                    windowNumber: window.windowNumber, context: nil, eventNumber: 0, trackingNumber: 0, userData: nil)!
                if kind == .mouseEntered { button.mouseEntered(with: event) }
                else { button.mouseExited(with: event) }
            }
            for (appearance, mode) in [(NSAppearance.Name.aqua, "light"), (.darkAqua, "dark")] {
                anchored.appearance = NSAppearance(named: appearance)
                let background = mode == "dark" ? NSColor(srgbRed: 0.18, green: 0.18, blue: 0.18, alpha: 1) : backdrop
                share.isEnabled = true
                hover(.mouseExited, share)
                hover(.mouseExited, edit)
                try await settle(anchored)
                try await capture(anchored, at: output.appendingPathComponent("preview-header-\(mode)-idle.png"), backdrop: background)
                hover(.mouseEntered, share)
                try await settle(anchored)
                try await capture(anchored, at: output.appendingPathComponent("preview-header-\(mode)-share-hover.png"), backdrop: background)
                hover(.mouseExited, share)
                hover(.mouseEntered, edit)
                try await settle(anchored)
                try await capture(anchored, at: output.appendingPathComponent("preview-header-\(mode)-edit-hover.png"), backdrop: background)
                hover(.mouseExited, edit)
                share.isEnabled = false
                try await settle(anchored)
                try await capture(anchored, at: output.appendingPathComponent("preview-header-\(mode)-share-disabled.png"), backdrop: background)
            }
            try verifyBackground(panel, originalForeground)
            return
        } else if captureShare {
            guard let sharing = item.previewSharingContent(), OriginalPreviewSharing.f_100320cc0(sharing),
                OriginalPreviewSharing.f_1003202f0(items: sharing.items, rawType: sharing.rawType) as? [String] == [text]
            else { throw CaptureError("原生预览未提供完整的纯文本分享内容") }
            _ = OriginalPreviewSharing.f_1000183e0([sharing])
            try await capture(anchored, at: output.appendingPathComponent("card-preview-share-enabled.png"), backdrop: backdrop)
            try verifyBackground(panel, originalForeground)
            print("macOS native preview share button and content projections verified.")
            return
        } else if captureGroups {
            let originalContent = anchored.itemContentView
            guard item.previewPinboard()?.isPinned == false else { throw CaptureError("新卡片应未固定") }
            try await capture(anchored, at: output.appendingPathComponent("card-preview-group-unpinned.png"), backdrop: backdrop)
            let board = try store.createPinboard(name: "预览归类对照", colorHex: "#FF3B30")
            try store.assign(items: [item], to: board.id)
            try await waitFor {
                item.previewPinboard()?.isPinned == true && store.items.contains { $0.id == sampleID && $0.plainText == text }
            }
            try await settle(anchored)
            try await capture(anchored, at: output.appendingPathComponent("card-preview-group-pinned.png"), backdrop: backdrop)
            let blue = try store.createPinboard(name: "第二分组", colorHex: "#62A9F5")
            try store.assign(items: [item], to: blue.id)
            try await waitFor {
                item.previewPinboard()?.colorCode == OriginalPinboardColor.blue.canonicalColorCode &&
                store.items.contains { $0.id == sampleID && $0.plainText == text }
            }
            try await settle(anchored)
            try await capture(anchored, at: output.appendingPathComponent("card-preview-group-moved.png"), backdrop: backdrop)
            try store.assign(items: [item], to: nil)
            try await waitFor { item.previewPinboard()?.isPinned == false && store.items.contains { $0.id == sampleID } }
            try await settle(anchored)
            guard anchored.itemContentView === originalContent else { throw CaptureError("更改归属后预览正文被替换") }
            try await capture(anchored, at: output.appendingPathComponent("card-preview-group-unpinned-again.png"), backdrop: backdrop)
            try verifyBackground(panel, originalForeground)
            print("macOS preview preserved the same content from unpinned to red, blue and unpinned again.")
            return
        } else if captureTitles {
            guard let title = anchored.previewHeader.subviews.compactMap({ $0 as? OriginalPreviewTitleLabel }).first
            else { throw CaptureError("附着预览缺少标题控件") }
            let field = title.f_100013084()
            title.f_100011c78()
            guard field.f_10023b3e0() else { throw CaptureError("标题未进入编辑") }
            field.f_10023b214(editedTitle)
            field.f_10023c01c()
            try await settle(anchored)
            try await capture(anchored, at: output.appendingPathComponent("card-preview-title-edit.png"), backdrop: backdrop)
            title.f_100013240()
            try await waitFor { store.items.contains { $0.id == sampleID && $0.originalTitle == editedTitle && $0.plainText == text } }
            field.f_10023c01c()
            try await settle(anchored)
            guard !field.f_10023b3e0(), field.f_10023b1a4() == editedTitle
            else { throw CaptureError("保存后同一预览未更新标题") }
            try await capture(anchored, at: output.appendingPathComponent("card-preview-title-saved.png"), backdrop: backdrop)
        } else {
            try await capture(anchored, at: output.appendingPathComponent("card-preview-before-detach.png"), backdrop: backdrop)
        }
        guard popover.popoverShouldDetach(popover),
              let window = popover.detachableWindow(for: popover) as? OriginalPreviewWindow,
              let detached = window.contentViewController?.view as? OriginalItemPreviewView
        else { throw CaptureError("原生预览未生成独立窗口") }
        defer { window.close() }
        window.appearance = panel.appearance
        window.setContentSize(detached.frame.size)
        popover.close()
        panel.orderOut(nil)
        try await settle(detached)
        guard !detached.previewHeader.isHidden, registry.f_10008747c(itemIdentity: item.previewIdentity) === window,
              registry.topmost?.isEditing == false else { throw CaptureError("独立预览未保留非编辑状态") }
        if captureTitles {
            guard let title = detached.previewHeader.subviews.compactMap({ $0 as? OriginalPreviewTitleLabel }).first
            else { throw CaptureError("独立预览缺少标题控件") }
            let field = title.f_100013084()
            try await waitFor { field.f_10023b1a4() == editedTitle }
            title.f_100011c78()
            field.f_10023b214("")
            title.f_100013240()
            let defaultTitle = OriginalPreviewTitles.f_100309008(rawType: 5)
            try await waitFor {
                field.f_10023b1a4() == defaultTitle &&
                    store.items.contains { $0.id == sampleID && $0.originalTitle == nil && $0.plainText == text }
            }
            title.f_100011c78()
            field.f_10023b214("取消预览标题")
            title.f_100011d28()
            try await settle(detached)
            guard field.f_10023b1a4() == defaultTitle, !field.f_10023b3e0()
            else { throw CaptureError("取消后没有恢复原显示标题") }
            try await capture(detached, at: output.appendingPathComponent("card-preview-title-detached-cleared.png"), backdrop: backdrop)
            try verifyBackground(panel, originalForeground)
            print("macOS native preview title save, clear and cancel verified.")
            return
        }
        try await capture(detached, at: output.appendingPathComponent("card-preview-detached.png"), backdrop: backdrop)
        detached.f_10007be8c()
        try await settle(detached)
        guard registry.topmost?.isEditing == true, !detached.editorHeader.isHidden,
              let editor = (detached.itemContentView as? NSScrollView)?.documentView as? NSTextView,
              editor.isEditable else {
            throw CaptureError("独立预览未进入编辑")
        }
        editor.insertText("取消独立编辑样本", replacementRange: NSRange(location: 0, length: editor.string.utf16.count))
        try await settle(detached)
        try await capture(detached, at: output.appendingPathComponent("card-preview-detached-edit.png"), backdrop: backdrop)
        detached.f_10007c1fc()
        guard registry.topmost?.isEditing == false, !detached.previewHeader.isHidden, editor.string == text,
              registry.f_10008747c(itemIdentity: item.previewIdentity) === window
        else { throw CaptureError("取消后未保留同一原生预览窗口") }
        try await settle(detached)
        try await capture(detached, at: output.appendingPathComponent("card-preview-detached-cancelled.png"), backdrop: backdrop)
        let saved = "独立预览保存后的合成文本"
        detached.f_10007be8c()
        editor.insertText(saved, replacementRange: NSRange(location: 0, length: editor.string.utf16.count))
        detached.f_10007c080()
        try await waitFor { store.items.first(where: { $0.id == sampleID })?.plainText == saved }
        try await settle(detached)
        guard registry.topmost?.isEditing == false, !editor.isEditable, editor.string == saved,
              registry.f_10008747c(itemIdentity: item.previewIdentity) === window
        else { throw CaptureError("保存后未在原窗口显示更新后的文本") }
        try await capture(detached, at: output.appendingPathComponent("card-preview-detached-saved.png"), backdrop: backdrop)
        try verifyBackground(panel, originalForeground)
        print("macOS native popover, standalone preview and edit references captured.")
    }

    @MainActor static func verifyPreviewShareFormats(file: URL, png: Data) throws {
        func sharing(_ type: String, _ data: Data, rawType: Int) -> OriginalPreviewSharing.Content {
            let item = OriginalPasteboardItem()
            item.f_10037d8c8(data, forType: type)
            return .init(items: [item], rawType: rawType)
        }
        let url = URL(string: "https://example.com/pasto?q=share#anchor")!
        let link = sharing("public.url", Data(url.absoluteString.utf8), rawType: 4)
        let image = sharing("public.png", png, rawType: 1)
        let color = sharing("public.utf8-plain-text", Data("#FF3B30".utf8), rawType: 2)
        let localFile = sharing("public.file-url", Data(file.absoluteString.utf8), rawType: 3)
        let missing = file.deletingLastPathComponent().appendingPathComponent("不存在.txt")
        let missingFile = sharing("public.file-url", Data(missing.absoluteString.utf8), rawType: 3)
        let rich = sharing("public.rtf", Data("{\\rtf1 test}".utf8), rawType: 5)
        guard [link, image, color, localFile].allSatisfy(OriginalPreviewSharing.f_100320cc0),
            !OriginalPreviewSharing.f_100320cc0(missingFile), !OriginalPreviewSharing.f_100320cc0(rich),
            OriginalPreviewSharing.f_1003202f0(items: link.items, rawType: link.rawType) as? [URL] == [url],
            OriginalPreviewSharing.f_1003202f0(items: image.items, rawType: image.rawType).first is NSImage
        else { throw CaptureError("macOS 分享类型或文件可用性对照失败") }
    }

    @MainActor static func captureImageLinks(screen: NSScreen, originalForeground: pid_t?, output: URL) async throws {
        let rect = NSRect(x: 0, y: 0, width: 380, height: 240)
        let window = NSWindow(contentRect: rect, styleMask: .borderless, backing: .buffered, defer: false)
        defer { window.close() }
        window.setFrameOrigin(NSPoint(x: screen.frame.maxX + 40, y: screen.frame.maxY + 40))
        window.appearance = NSAppearance(named: .aqua)
        let size = NSSize(width: 960, height: 480)
        let address = "https://example.com/pasto"
        let email = "pasto@example.com"
        let source = NSImage(size: size, flipped: true) { _ in
            NSColor.white.setFill()
            NSRect(origin: .zero, size: size).fill()
            let attributes: [NSAttributedString.Key: Any] = [.font: NSFont.monospacedSystemFont(ofSize: 50, weight: .regular),
                .foregroundColor: NSColor.black]
            (address as NSString).draw(at: CGPoint(x: 80, y: 130), withAttributes: attributes)
            (email as NSString).draw(at: CGPoint(x: 80, y: 285), withAttributes: attributes)
            return true
        }
        if let tiff = source.tiffRepresentation, let bitmap = NSBitmapImageRep(data: tiff),
           let png = bitmap.representation(using: .png, properties: [:]) {
            try png.write(to: output.appendingPathComponent("image-links-sample.png"))
        }
        let view = OriginalZoomableImageView()
        window.contentView = view
        view.f_100240a64(source)
        view.f_100240be8(false)
        let nativeImage = view.f_100240838()
        try await waitFor { nativeImage.subviews.compactMap { $0 as? ImageAnalysisOverlayView }.first?.analysis != nil }
        guard let overlay = nativeImage.subviews.compactMap({ $0 as? ImageAnalysisOverlayView }).first,
              let urlRange = overlay.text.range(of: address),
              let emailRange = overlay.text.range(of: email) else { throw CaptureError("原生预览未识别完整网址与邮箱") }
        try await settle(view)
        var hitRows = Set<Int>()
        for y in stride(from: 4, to: Int(overlay.bounds.height), by: 4) {
            if stride(from: 4, to: Int(overlay.bounds.width), by: 4).contains(where: { overlay.hasDataDetector(at: CGPoint(x: $0, y: y)) }) {
                hitRows.insert(y)
            }
        }
        guard let lower = hitRows.min(), let upper = hitRows.max(), upper - lower > 40 else {
            throw CaptureError("原生预览未同时标出网址和邮箱所在区域")
        }
        print("VisionKit data detector rows: \(hitRows.sorted())")
        try await capture(view, at: output.appendingPathComponent("image-links-recognition.png"), backdrop: .white)
        overlay.selectedRanges = [urlRange]
        try await settle(view)
        guard overlay.selectedText == address else { throw CaptureError("网址选区不完整") }
        try await capture(view, at: output.appendingPathComponent("image-links-url.png"), backdrop: .white)
        overlay.selectedRanges = [emailRange]
        try await settle(view)
        guard overlay.selectedText == email else { throw CaptureError("邮箱选区不完整") }
        try await capture(view, at: output.appendingPathComponent("image-links-email.png"), backdrop: .white)
        try verifyBackground(window, originalForeground)
    }

    @MainActor static func captureImageText(screen: NSScreen, originalForeground: pid_t?, output: URL) async throws {
        let rect = NSRect(x: 0, y: 0, width: 380, height: 240)
        let window = NSWindow(contentRect: rect, styleMask: .borderless, backing: .buffered, defer: false)
        defer { window.close() }
        window.setFrameOrigin(NSPoint(x: screen.frame.maxX + 40, y: screen.frame.maxY + 40))
        window.appearance = NSAppearance(named: .aqua)
        let imageSize = NSSize(width: 960, height: 480)
        let image = NSImage(size: imageSize, flipped: true) { _ in
            NSColor.white.setFill()
            NSRect(origin: .zero, size: imageSize).fill()
            let attributes: [NSAttributedString.Key: Any] = [.font: NSFont.systemFont(ofSize: 65, weight: .bold),
                .foregroundColor: NSColor.black]
            ("PASTO OCR TEST" as NSString).draw(at: CGPoint(x: 100, y: 100), withAttributes: attributes)
            ("剪贴板图中文字" as NSString).draw(at: CGPoint(x: 100, y: 245), withAttributes: attributes)
            return true
        }
        let view = OriginalZoomableImageView()
        window.contentView = view
        view.f_100240a64(image)
        view.f_100240be8(false)
        let nativeImageView = view.f_100240838()
        try await waitFor {
            nativeImageView.subviews.compactMap { $0 as? ImageAnalysisOverlayView }.first?.analysis != nil
        }
        guard let overlay = nativeImageView.subviews.compactMap({ $0 as? ImageAnalysisOverlayView }).first,
              let word = overlay.text.range(of: "PASTO") else { throw CaptureError("VisionKit 没有识别样本英文") }
        let recognitionText = overlay.text
        guard recognitionText.contains("剪贴板") else { throw CaptureError("VisionKit 没有识别样本中文") }
        try await settle(view)
        try await capture(view, at: output.appendingPathComponent("image-text-recognition.png"), backdrop: .white)
        overlay.preferredInteractionTypes = .textSelection
        overlay.selectedRanges = [word]
        guard overlay.hasActiveTextSelection, overlay.selectedText == "PASTO" else {
            throw CaptureError("VisionKit 未选取指定文字")
        }
        try await settle(view)
        try await capture(view, at: output.appendingPathComponent("image-text-selection.png"), backdrop: .white)
        let scroll = view.f_10024095c()
        scroll.setMagnification(1.5, centeredAt: CGPoint(x: 115, y: 155))
        guard overlay.selectedText == "PASTO", scroll.magnification == 1.5 else {
            throw CaptureError("缩放后 VisionKit 选区改变")
        }
        try await capture(view, at: output.appendingPathComponent("image-text-zoom-selection.png"), backdrop: .white)
        scroll.setMagnification(1, centeredAt: CGPoint(x: 190, y: 120))
        let first = recognitionText.index(after: word.lowerBound)
        let end = recognitionText.index(before: word.upperBound)
        overlay.selectedRanges = []
        overlay.selectedRanges = [first..<end]
        try await settle(view)
        let partial = overlay.selectedText
        FileHandle.standardError.write(Data("VisionKit requested AST; selected \(partial.debugDescription)\n".utf8))
        guard overlay.hasActiveTextSelection, partial == "PASTO" else { throw CaptureError("VisionKit 未吸附到整词") }
        try await capture(view, at: output.appendingPathComponent("image-text-word-snap.png"), backdrop: .white)
        scroll.setMagnification(1.5, centeredAt: CGPoint(x: 115, y: 155))
        guard overlay.hasActiveTextSelection, overlay.selectedText == partial else {
            throw CaptureError("缩放后 VisionKit 字符选区改变")
        }
        try await capture(view, at: output.appendingPathComponent("image-text-word-snap-zoom.png"), backdrop: .white)
        try verifyBackground(window, originalForeground)
        print("VisionKit: \(recognitionText.replacingOccurrences(of: "\n", with: " | "))")
    }

    @MainActor static func captureImageZoom(screen: NSScreen, originalForeground: pid_t?, output: URL) async throws {
        let rect = NSRect(x: 0, y: 0, width: 380, height: 240)
        let window = NSWindow(contentRect: rect, styleMask: .borderless, backing: .buffered, defer: false)
        defer { window.close() }
        window.setFrameOrigin(NSPoint(x: screen.frame.maxX + 40, y: screen.frame.maxY + 40))
        window.appearance = NSAppearance(named: .aqua)
        let host = NSView(frame: rect)
        window.contentView = host
        let checkerboard = OriginalImageCheckerboardView(frame: rect)
        var view = OriginalZoomableImageView()
        view.frame = rect
        host.addSubview(checkerboard)
        host.addSubview(view)
        func sample(width: CGFloat, height: CGFloat) -> NSImage {
            NSImage(size: NSSize(width: width, height: height), flipped: true) { _ in
                NSColor.red.setFill()
                NSRect(x: 0, y: 0, width: width / 2, height: height / 2).fill()
                NSColor.green.setFill()
                NSRect(x: width / 2, y: 0, width: width / 2, height: height / 2).fill()
                NSColor.blue.setFill()
                NSRect(x: 0, y: height / 2, width: width / 2, height: height / 2).fill()
                return true
            }
        }
        var scroll = view.f_10024095c()
        let backdrop = NSColor.white
        view.f_100240a64(sample(width: 120, height: 80))
        try await settle(host)
        view.f_1002411cc()
        let small = scroll.magnification
        print("small: \(small), min \(scroll.minMagnification), max \(scroll.maxMagnification), bounds \(scroll.documentVisibleRect)")
        try await capture(host, at: output.appendingPathComponent("image-zoom-small.png"), backdrop: backdrop)
        view.removeFromSuperview()
        view = OriginalZoomableImageView()
        view.frame = rect
        host.addSubview(view)
        scroll = view.f_10024095c()
        view.f_100240a64(sample(width: 960, height: 600))
        try await settle(host)
        view.f_1002411cc()
        let large = scroll.magnification
        let center = CGPoint(x: 190, y: 120)
        print("large: \(large), min \(scroll.minMagnification), max \(scroll.maxMagnification), bounds \(scroll.documentVisibleRect)")
        try await capture(host, at: output.appendingPathComponent("image-zoom-initial.png"), backdrop: backdrop)
        scroll.setMagnification(large * pow(1.2, 4), centeredAt: center)
        let zoomed = scroll.magnification
        guard zoomed > large else { throw CaptureError("原生图片无法放大") }
        print("zoomed: \(zoomed), bounds \(scroll.documentVisibleRect)")
        try await capture(host, at: output.appendingPathComponent("image-zoom-in.png"), backdrop: backdrop)
        let beforePan = scroll.contentView.bounds.origin
        scroll.contentView.scroll(to: CGPoint(x: beforePan.x - 55 / zoomed, y: beforePan.y + 20 / zoomed))
        scroll.reflectScrolledClipView(scroll.contentView)
        guard scroll.contentView.bounds.origin != beforePan else { throw CaptureError("原生缩放后无可平移范围") }
        try await capture(host, at: output.appendingPathComponent("image-zoom-pan.png"), backdrop: backdrop)
        scroll.setMagnification(large, centeredAt: center)
        let reset = scroll.documentVisibleRect
        FileHandle.standardError.write(Data("reset: \(scroll.magnification), bounds \(reset)\n".utf8))
        guard abs(scroll.magnification - large) < 0.000001, abs(reset.minX) <= 1, abs(reset.minY) <= 1 else {
            throw CaptureError("原生图片缩小后未恢复视口")
        }
        try await capture(host, at: output.appendingPathComponent("image-zoom-reset.png"), backdrop: backdrop)
        try verifyBackground(window, originalForeground)
    }

    @MainActor static func captureImageRotation(store: ClipboardStore, state: ReplicaUIState, panel: NSWindow,
        originalForeground: pid_t?, output: URL) async throws {
        let width = 120, height = 80
        guard let bitmap = NSBitmapImageRep(bitmapDataPlanes: nil, pixelsWide: width, pixelsHigh: height,
            bitsPerSample: 8, samplesPerPixel: 4, hasAlpha: true, isPlanar: false, colorSpaceName: .deviceRGB,
            bitmapFormat: [.alphaNonpremultiplied], bytesPerRow: width * 4, bitsPerPixel: 32),
            let pixels = bitmap.bitmapData else { throw CaptureError("合成 RGBA 位图失败") }
        pixels.update(repeating: 0, count: width * height * 4)
        for y in 0..<height {
            for x in 0..<width {
                if x >= 60 && y >= 40 { continue }
                let index = (y * width + x) * 4
                pixels[index + (y >= 40 ? 2 : x >= 60 ? 1 : 0)] = 255
                pixels[index + 3] = 255
            }
        }
        guard let png = bitmap.representation(using: .png, properties: [:]) else { throw CaptureError("合成 PNG 编码失败") }
        let nativeImage = OriginalPasteboardItem()
        nativeImage.f_10037d8c8(png, forType: "public.png")
        let id = try store.add(ClipboardItem(createdAt: .now, kind: .image, sourceName: "测试应用", payloads: ["public.png": png],
            imagePreviewMetadata: OriginalImagePreviewMetadataGenerator.f_100313548([nativeImage])))
        try await waitFor { state.visibleItems.first?.id == id }
        guard let collection = state.collectionOwner, collection.previewAnchor(for: id) != nil else {
            throw CaptureError("找不到合成图片卡片")
        }
        var item: ClipboardRestoreItem?
        collection.previewItem(at: 0) { input, _ in if input.id == id { item = input } }
        guard let item else { throw CaptureError("找不到合成图片原生记录") }
        let view = makeOriginalReplicaNativePreview(state: state, input: item)
        guard let image = view.itemContentView as? ReplicaImagePreviewContent,
              let tools = image.previewEditingToolbar as? NSStackView,
              let rotateLeft = tools.arrangedSubviews.first as? NSButton,
              let rotateRight = tools.arrangedSubviews.last as? NSButton else { throw CaptureError("原生旋转按钮缺失") }
        let window = OriginalPreviewWindow()
        defer { window.close() }
        let controller = NSViewController()
        controller.view = view
        window.contentViewController = controller
        window.setContentSize(view.frame.size)
        window.appearance = panel.appearance
        let backdrop = NSColor(srgbRed: 0.95, green: 0.95, blue: 0.95, alpha: 1)
        func save(_ name: String) async throws {
            try await settle(view)
            try await capture(view, at: output.appendingPathComponent("image-preview-rotation-\(name).png"), backdrop: backdrop)
        }
        try await save("original")
        view.f_10007be8c()
        try await save("tools")
        rotateLeft.performClick(nil)
        guard image.canCommit else { throw CaptureError("左转没有启用保存") }
        try await save("left")
        view.f_10007c1fc()
        view.f_10007be8c()
        rotateRight.performClick(nil)
        guard image.canCommit else { throw CaptureError("旋转后没有启用保存") }
        try await save("right")
        image.undoManager?.undo()
        guard !image.canCommit else { throw CaptureError("撤销没有恢复初始方向") }
        try await save("undo")
        image.undoManager?.redo()
        guard image.canCommit else { throw CaptureError("重做没有恢复旋转") }
        view.f_10007c1fc()
        guard item.previewImage()?.size == NSSize(width: width, height: height) else { throw CaptureError("取消后原图尺寸改变") }
        try await save("cancelled")
        view.f_10007be8c()
        rotateRight.performClick(nil)
        view.f_10007c080()
        guard !image.canCommit, !view.previewHeader.isHidden,
              item.previewImage().map({ $0.size.height > $0.size.width }) == true else {
            throw CaptureError("保存后未在原记录中显示纵向图片")
        }
        try await save("saved")
        try verifyBackground(panel, originalForeground)
    }

    @MainActor static func captureSearchEditHistory(store: ClipboardStore, screen: NSScreen,
                                                   originalForeground: pid_t?, output: URL) async throws {
        let literal: [OriginalSearchQueryNode] = [.text("Tex")]
        let filtered: [OriginalSearchQueryNode] = [.filter(1, "Text")]
        var nodes: [OriginalSearchQueryNode] = []
        let configuration = ReplicaSearchEditor(store: store, queryNodes: [],
            filters: [.init(selection: .kind(.text), title: "Text",
                           image: NSImage(systemSymbolName: "doc.text", accessibilityDescription: nil))],
            onInputChange: { _, _, query in nodes = query }, onLoadSuggestions: { _ in [] },
            onEnter: {}, onCancel: {}, onShowFilters: { _ in })
        let coordinator = ReplicaSearchEditor.Coordinator(configuration)
        let field = configuration.makeField(coordinator: coordinator)
        guard let editor = field.f_100045c2c().f_100041f9c() as? ReplicaSearchEditor.SearchTextView else {
            throw CaptureError("缺少原生搜索编辑器")
        }
        let window = NSWindow(contentRect: NSRect(x: screen.frame.maxX + 200, y: screen.frame.maxY + 200,
                                                  width: 408, height: 40),
                              styleMask: .borderless, backing: .buffered, defer: false)
        window.appearance = NSAppearance(named: .aqua)
        let host = NSView(frame: NSRect(x: 0, y: 0, width: 408, height: 40))
        host.wantsLayer = true
        host.layer?.backgroundColor = NSColor(srgbRed: 0.71, green: 0.71, blue: 0.71, alpha: 1).cgColor
        field.frame = NSRect(x: 4, y: 4, width: 400, height: 32)
        host.addSubview(field)
        window.contentView = host
        window.orderBack(nil)
        defer { window.orderOut(nil) }
        try await settle(host)
        coordinator.applyProgrammaticQuery(literal, field: field, editor: editor)
        coordinator.applyProgrammaticQuery(filtered, field: field, editor: editor)
        guard nodes == filtered, field.onUndo?() == true, nodes == literal,
              editor.selectedRange() == NSRange(location: 3, length: 0) else {
            throw CaptureError("原生撤销未恢复文字查询及光标")
        }
        try await settle(host)
        try await capture(host, at: output.appendingPathComponent("search-history-undo-view.png"))
        guard field.onRedo?() == true, nodes == filtered else { throw CaptureError("原生重做未恢复类型筛选") }
        try await settle(host)
        try await capture(host, at: output.appendingPathComponent("search-history-redo-view.png"))
        let combined = filtered + [.text("Lin")]
        coordinator.applyProgrammaticQuery(combined, field: field, editor: editor)
        field.f_100045e54()
        guard nodes.isEmpty, field.onUndo?() == true, nodes == combined else {
            throw CaptureError("原生撤销清除未恢复查询及筛选")
        }
        try await settle(host)
        try await capture(host, at: output.appendingPathComponent("search-history-undo-clear-view.png"))
        try verifyBackground(window, originalForeground)
    }

    @MainActor static func captureSearchSuggestionReference(screen: NSScreen, originalForeground: pid_t?,
                                                           output: URL) async throws {
        let rows = OriginalSearchSuggestions.f_1002df190(contextNode: .text("Tex"), currentNodes: [],
            provider: .init(app: { _ in [] }, device: { _ in [] }, pinboard: { _ in [] }))
        guard rows.count == 1, case let .filter(tag, value) = rows[0], tag == 1, value == "Text" else {
            throw CaptureError("原生类型建议与输入 Tex 不符")
        }
        let suggestions = ReplicaSearchSuggestionsMenu()
        suggestions.show(rows: [.init(title: OriginalSearchSuggestions.Suggestion.filter(tag, value).description,
            image: NSImage(systemSymbolName: "doc.text", accessibilityDescription: nil), matchQuery: "Tex")],
            anchorRect: .zero, in: NSView(), onAccept: { _ in }, onEscape: {})
        guard let view = Mirror(reflecting: suggestions).descendant("storedScroller") as? NSView else {
            throw CaptureError("原生建议内容未构造")
        }
        let size = view.fittingSize
        let window = NSWindow(contentRect: NSRect(origin: NSPoint(x: screen.frame.maxX + 200, y: screen.frame.maxY + 200),
                                                  size: NSSize(width: max(120, size.width), height: size.height)),
                              styleMask: .borderless, backing: .buffered, defer: false)
        window.appearance = NSAppearance(named: .aqua)
        window.backgroundColor = .clear
        window.isOpaque = false
        window.contentView = view
        window.orderBack(nil)
        defer { window.orderOut(nil) }
        try await settle(view)
        try await capture(view, at: output.appendingPathComponent("search-suggestions-type-view.png"))
        try verifyBackground(window, originalForeground)
    }

    @MainActor static func captureSourceAccents(store: ClipboardStore, state: ReplicaUIState, view: NSView,
                                               output: URL) async throws {
        guard let bitmap = NSBitmapImageRep(bitmapDataPlanes: nil, pixelsWide: 64, pixelsHigh: 64,
                  bitsPerSample: 8, samplesPerPixel: 4, hasAlpha: true, isPlanar: false, colorSpaceName: .deviceRGB,
                  bitmapFormat: .alphaNonpremultiplied, bytesPerRow: 64 * 4, bitsPerPixel: 32),
              let pixels = bitmap.bitmapData else { throw CaptureError("无法生成取色用的图标") }
        for y in 0..<64 {
            for x in 0..<64 {
                let rgba: (UInt8, UInt8, UInt8, UInt8)
                switch x {
                case ..<4: rgba = (30, 30, 180, 255)
                case ..<16: rgba = (32, 128, 80, 255)
                case ..<48: rgba = (170, 170, 170, 255)
                default: rgba = (255, 0, 0, 127)
                }
                let offset = (y * 64 + x) * 4
                pixels[offset] = rgba.0
                pixels[offset + 1] = rgba.1
                pixels[offset + 2] = rgba.2
                pixels[offset + 3] = rgba.3
            }
        }
        guard let png = bitmap.representation(using: .png, properties: [:]), let icon = NSImage(data: png) else {
            throw CaptureError("无法编码来源样本")
        }
        let bundleIDs = ["local.pasto.qa.sample-a", "local.pasto.qa.sample-b", "com.google.Chrome"]
        let appNames = ["Pasto 取色测试 A", "Pasto 取色测试 B", "Chrome", "未知应用"]
        let names = ["取色 A", "取色 B", "Chrome 固定色", "未知来源"]
        let clock = Date()
        var ids: [UUID] = []
        for index in names.indices.reversed() {
            let text = "来源颜色对照 " + names[index]
            let application: SourceApplicationRecord?
            if index < bundleIDs.count {
                let bundle = bundleIDs[index]
                let rawColor = OriginalSourceApplicationColors.rawColor(bundleIdentifier: bundle, image: icon)
                print("\(names[index]) #\(String(format: "%06llX", rawColor & 0xFFFFFF))")
                application = SourceApplicationRecord(bundleIdentifier: bundle, name: appNames[index],
                                                      rawIcon: png, rawColor: rawColor)
            } else { application = nil }
            let item = ClipboardItem(createdAt: clock.addingTimeInterval(-Double(index)), plainText: text,
                sourceName: appNames[index], payloads: ["public.utf8-plain-text": Data(text.utf8)])
            ids.insert(try store.add(item, sourceApplication: application), at: 0)
        }
        try await waitFor { state.visibleItems.map(\.id) == ids }
        try await settle(view)
        try await capture(view, at: output.appendingPathComponent("source-icon-accents-view.png"))
    }

    @MainActor static func tab(in view: NSView, title: String) -> OriginalPinboardTabView? {
        if let tab = view as? OriginalPinboardTabView, tab.accessibilityLabel() == title { return tab }
        return view.subviews.lazy.compactMap { tab(in: $0, title: title) }.first
    }

    @MainActor static func cardTitle(in view: NSView, id: UUID) -> ReplicaCardTitleView? {
        if let title = view as? ReplicaCardTitleView, title.itemID == id { return title }
        return view.subviews.lazy.compactMap { cardTitle(in: $0, id: id) }.first
    }

    @MainActor static func searchField(in view: NSView) -> ReplicaSearchEditor.SearchField? {
        (view as? ReplicaSearchEditor.SearchField) ?? view.subviews.lazy.compactMap { searchField(in: $0) }.first
    }

    @MainActor static func waitFor(_ state: () -> Bool) async throws {
        let deadline = ContinuousClock.now + .seconds(5)
        while !state() {
            if ContinuousClock.now >= deadline { throw CaptureError("等待窗口状态超时") }
            try await Task.sleep(for: .milliseconds(25))
        }
    }

    @MainActor static func settle(_ view: NSView) async throws {
        try await Task.sleep(for: .milliseconds(180))
        view.layoutSubtreeIfNeeded()
        view.displayIfNeeded()
    }

    @MainActor static func capture(_ view: NSView, at url: URL, backdrop: NSColor? = nil) async throws {
        if ProcessInfo.processInfo.environment["PASTO_REFERENCE_VERIFY_ONLY"] == "1" { return }
        if ProcessInfo.processInfo.environment["PASTO_REFERENCE_VIEW_CAPTURE"] == "1" {
            guard let bitmap = view.bitmapImageRepForCachingDisplay(in: view.bounds) else {
                throw CaptureError("无法创建 AppKit 视图捕获缓冲区")
            }
            view.cacheDisplay(in: view.bounds, to: bitmap)
            let result: NSBitmapImageRep
            if let backdrop, let image = bitmap.cgImage {
                guard let context = CGContext(data: nil, width: image.width, height: image.height,
                    bitsPerComponent: 8, bytesPerRow: 0, space: CGColorSpace(name: CGColorSpace.sRGB)!,
                    bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue)
                else { throw CaptureError("无法创建截图底色缓冲区") }
                let rect = CGRect(x: 0, y: 0, width: image.width, height: image.height)
                context.setFillColor(backdrop.cgColor)
                context.fill(rect)
                context.draw(image, in: rect)
                guard let composed = context.makeImage() else { throw CaptureError("无法合成截图") }
                result = NSBitmapImageRep(cgImage: composed)
            } else { result = bitmap }
            guard let bytes = result.representation(using: .png, properties: [:]) else {
                throw CaptureError("无法编码 AppKit 视图")
            }
            try bytes.write(to: url, options: .atomic)
            print("\(url.lastPathComponent): AppKit view, \(bitmap.pixelsWide) x \(bitmap.pixelsHigh)")
            return
        }
        guard let window = view.window else { throw CaptureError("窗口不可捕获") }
        for attempt in 0..<4 {
            if !window.isVisible { window.orderBack(nil) }
            let process = Process()
            process.executableURL = URL(fileURLWithPath: "/usr/sbin/screencapture")
            process.arguments = ["-x", "-o", "-l", String(window.windowNumber), url.path]
            try process.run()
            process.waitUntilExit()
            if process.terminationStatus == 0, let bytes = try? Data(contentsOf: url),
               let bitmap = NSBitmapImageRep(data: bytes),
               let pixel = bitmap.colorAt(x: bitmap.pixelsWide / 2, y: bitmap.pixelsHigh / 2),
               pixel.alphaComponent > 0.25 {
                print("\(url.lastPathComponent): composited window, \(bitmap.pixelsWide) x \(bitmap.pixelsHigh)")
                return
            }
            if attempt < 3 { try await Task.sleep(for: .milliseconds(100)) }
        }
        throw CaptureError("窗口截图为空 " + url.lastPathComponent)
    }

    static func textRecord(_ content: String, at date: Date) -> ClipboardItem {
        ClipboardItem(createdAt: date, plainText: content, sourceName: "测试应用",
            payloads: ["public.utf8-plain-text": Data(content.utf8)])
    }

    static func makeImage() throws -> Data {
        let bytes: [UInt8] = [255, 0, 0, 255, 0, 255, 0, 255, 0, 0, 255, 255, 0, 0, 0, 255]
        guard let bitmap = NSBitmapImageRep(bitmapDataPlanes: nil, pixelsWide: 2, pixelsHigh: 2,
            bitsPerSample: 8, samplesPerPixel: 4, hasAlpha: true, isPlanar: false, colorSpaceName: .deviceRGB,
            bitmapFormat: [.alphaNonpremultiplied], bytesPerRow: 8, bitsPerPixel: 32),
            let buffer = bitmap.bitmapData else { throw CaptureError("无法创建 2×2 图片") }
        buffer.update(from: bytes, count: bytes.count)
        guard let png = bitmap.representation(using: .png, properties: [:]) else { throw CaptureError("无法编码 2×2 图片") }
        return png
    }
}

struct CaptureError: Error, CustomStringConvertible {
    var description: String
    init(_ description: String) { self.description = description }
}
