import AppKit
import PastoCore
@testable import Pasto

@main
struct CaptureMacCardOutline {
    private struct ReferenceError: Error {
        let reason: String
    }

    @MainActor static func main() async throws {
        NSApplication.shared.setActivationPolicy(.accessory)
        let foreground = NSWorkspace.shared.frontmostApplication?.processIdentifier
        let directory = FileManager.default.temporaryDirectory.appendingPathComponent("PastoCardOutline-" + UUID().uuidString)
        defer { try? FileManager.default.removeItem(at: directory) }
        let store = try ClipboardStore(directoryURL: directory)
        let output = URL(fileURLWithPath: CommandLine.arguments[1], isDirectory: true)
        let green = String(format: "#%06llX", OriginalPinboardColor.green.canonicalColorCode)
        let group = try store.createPinboard(name: "对照分组", colorHex: green)
        let time = Date()
        var ids: [UUID] = []
        for (index, text) in ["标签对照 · 第一张卡片", "标签对照 · 第二张卡片"].enumerated() {
            ids.append(try store.add(ClipboardItem(createdAt: time.addingTimeInterval(Double(index)),
                kind: .text, plainText: text, sourceName: "",
                payloads: ["public.utf8-plain-text": Data(text.utf8)])))
        }
        let selected = ids[1]
        try store.assign(orderedIDs: [selected], to: group.id)
        let ui = ReplicaUIController(store: store)
        let panel = ui.panel
        let state = ui.state
        let screen = NSScreen.main!
        let view = panel.contentView!
        panel.setFrame(.init(x: screen.frame.maxX + 200, y: screen.frame.maxY + 200, width: 1280, height: 332),
            display: false)
        panel.orderBack(nil)
        defer { panel.orderOut(nil) }

        func wait(_ description: String, _ accept: () -> Bool) async throws {
            let deadline = ContinuousClock.now + .seconds(5)
            while !accept() {
                if ContinuousClock.now >= deadline { throw ReferenceError(reason: description) }
                try await Task.sleep(for: .milliseconds(20))
            }
        }
        func searchField(in root: NSView) -> ReplicaSearchEditor.SearchField? {
            (root as? ReplicaSearchEditor.SearchField) ?? root.subviews.lazy.compactMap(searchField).first
        }
        func record(_ name: String) async throws {
            try await Task.sleep(for: .milliseconds(180))
            view.layoutSubtreeIfNeeded()
            view.displayIfNeeded()
            guard state.orderedSelectionIDs == [selected] else {
                throw ReferenceError(reason: "选区异常 \(name)，选中 \(state.orderedSelectionIDs.count) 张，可见 \(state.visibleItems.count) 张")
            }
            guard let bitmap = view.bitmapImageRepForCachingDisplay(in: view.bounds) else {
                throw ReferenceError(reason: "截图缓冲区异常 \(name)")
            }
            view.cacheDisplay(in: view.bounds, to: bitmap)
            try bitmap.representation(using: .png, properties: [:])!.write(to: output.appendingPathComponent(name + ".png"))
            print(name, bitmap.pixelsWide, bitmap.pixelsHigh)
        }

        try await wait("历史卡片未载入") { state.collectionOwner != nil && state.visibleItems.count == 2 }
        state.chooseBoard(group.id)
        try await wait("分组卡片未载入") { state.visibleItems.map(\.id) == [selected] }
        if CommandLine.arguments.contains("--group-marker") {
            store.preferences.appearance = "light"
            NSApp.appearance = NSAppearance(named: .aqua)
            panel.appearance = NSApp.appearance
            try await wait("分组列表未应用") { state.collectionOwner?.appliedItems(for: state)?.map(\.id) == [selected] }
            state.selectAfterPressDelay(at: 0)
            try await record("group-marker-regular")
            var frame = panel.frame
            frame.size.height = 244
            panel.setFrame(frame, display: false)
            try await record("group-marker-compact")
            guard view.bounds.height < 260, !panel.isKeyWindow,
                  NSWorkspace.shared.frontmostApplication?.processIdentifier == foreground else {
                throw ReferenceError(reason: "没有保持紧凑尺寸及后台状态")
            }
            return
        }
        for (mode, name) in [("light", NSAppearance.Name.aqua), ("dark", .darkAqua)] {
            let appearance = NSAppearance(named: name)!
            store.preferences.appearance = mode
            NSApp.appearance = appearance
            panel.appearance = appearance
            appearance.performAsCurrentDrawingAppearance {
                for color in [NSColor.controlAccentColor,
                              OriginalSelectionAppearance.f_100218b08(.controlAccentColor)] {
                    let rgb = color.usingColorSpace(.sRGB)!
                    print(mode, [rgb.redComponent, rgb.greenComponent, rgb.blueComponent].map { Int(($0 * 255).rounded()) })
                }
            }
            state.searchVisible = false
            state.applySearchInput(nodes: [], text: "", filters: [])
            try await wait("分组未恢复 \(mode)") {
                state.collectionOwner?.appliedItems(for: state)?.map(\.id) == [selected]
            }
            guard let collection = state.collectionOwner, panel.makeFirstResponder(collection) else {
                throw ReferenceError(reason: "无法聚焦卡片区 \(mode)")
            }
            state.selectAfterPressDelay(at: 0)
            try await record("card-outline-\(mode)-focused")

            let query = "对照 第二张"
            state.searchVisible = true
            state.searchFocus = UUID()
            state.query = query
            try await Task.sleep(for: .milliseconds(360))
            try await wait("搜索结果或搜索框未显示 \(mode)") {
                state.query == query && state.visibleItems.map(\.id) == [selected] &&
                    state.collectionOwner?.appliedItems(for: state)?.map(\.id) == [selected] &&
                    searchField(in: view) != nil
            }
            guard let field = searchField(in: view), panel.makeFirstResponder(field) else {
                throw ReferenceError(reason: "无法聚焦搜索框 \(mode)")
            }
            state.selectAfterPressDelay(at: 0)
            try await record("card-outline-\(mode)-search-focused")
        }
        guard NSWorkspace.shared.frontmostApplication?.processIdentifier == foreground, !panel.isKeyWindow else {
            throw ReferenceError(reason: "程序改变了前台窗口")
        }
    }
}
