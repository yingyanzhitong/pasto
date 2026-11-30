import AppKit
import QuartzCore
import PastoCore
@testable import Pasto

@main
struct GroupNameReference {
    @MainActor static func main() async throws {
        NSApplication.shared.setActivationPolicy(.accessory)
        let frontmost = NSWorkspace.shared.frontmostApplication?.processIdentifier
        let root = FileManager.default.temporaryDirectory.appendingPathComponent("PastoGroupNameFixture-" + UUID().uuidString)
        defer { try? FileManager.default.removeItem(at: root) }
        let store = try ClipboardStore(directoryURL: root)
        let output = URL(fileURLWithPath: CommandLine.arguments[1], isDirectory: true)
        let now = Date()
        let samples = ["标签对照 · 第一张卡片", "标签对照 · 第二张卡片"]
        for (index, text) in samples.enumerated() {
            _ = try store.add(ClipboardItem(createdAt: now.addingTimeInterval(Double(index)), kind: .text,
                plainText: text, sourceName: "", payloads: ["public.utf8-plain-text": Data(text.utf8)]))
        }
        let ui = ReplicaUIController(store: store)
        let panel = ui.panel
        panel.appearance = NSAppearance(named: .aqua)
        guard let screen = NSScreen.main, let view = panel.contentView else {
            throw CocoaError(.fileReadUnknown)
        }
        panel.setFrame(NSRect(x: screen.frame.maxX + 200, y: screen.frame.maxY + 200,
                              width: 1280, height: 332), display: false)
        panel.orderBack(nil)
        defer { panel.orderOut(nil) }

        func wait(_ acceptance: () -> Bool) async throws {
            for _ in 0..<180 {
                if acceptance() { return }
                try await Task.sleep(for: .milliseconds(8))
            }
            throw CocoaError(.fileReadCorruptFile)
        }

        func editableField(_ root: NSView) -> NSTextField? {
            if let field = root as? NSTextField, field.isEditable, field.currentEditor() != nil { return field }
            return root.subviews.lazy.compactMap(editableField).first
        }

        func snapshot(_ filename: String) throws {
            view.layoutSubtreeIfNeeded()
            view.displayIfNeeded()
            guard let bitmap = view.bitmapImageRepForCachingDisplay(in: view.bounds) else {
                throw CocoaError(.fileReadUnknown)
            }
            view.cacheDisplay(in: view.bounds, to: bitmap)
            try bitmap.representation(using: .png, properties: [:])!.write(to: output.appendingPathComponent(filename + ".png"))
            print(filename, bitmap.pixelsWide, bitmap.pixelsHigh)
        }

        try await wait { ui.state.toolbarOwner != nil && ui.state.visibleItems.count == samples.count }
        let displayed = ui.state.visibleItems.compactMap { $0.item()?.plainText }
        guard displayed == Array(samples.reversed()) else {
            throw CocoaError(.fileReadCorruptFile)
        }
        print("Clipboard fixture:", displayed)
        for (title, trigger) in [("回车标签", "enter"), ("点空白标签", "outside")] {
            let clicked = CACurrentMediaTime()
            ui.createPinboard()
            try await wait { editableField(view) != nil }
            guard let field = editableField(view), let editor = field.currentEditor() as? NSTextView else {
                throw CocoaError(.fileReadCorruptFile)
            }
            let ready = CACurrentMediaTime()
            editor.insertText(title, replacementRange: NSRange(location: 0, length: editor.string.utf16.count))
            try await Task.sleep(for: .milliseconds(80))
            guard editor.string == title else { throw CocoaError(.fileReadCorruptFile) }
            try snapshot("primary-group-name-" + trigger + "-editing")
            if trigger == "enter" {
                editor.doCommand(by: #selector(NSResponder.insertNewline(_:)))
            } else {
                guard panel.makeFirstResponder(nil) else { throw CocoaError(.fileReadCorruptFile) }
            }
            try await wait { editableField(view) == nil && store.pinboards.contains { $0.name == title } }
            try snapshot("primary-group-name-" + trigger + "-saved")
            print(trigger, "native editor observed after ms", (ready - clicked) * 1000, "stored name", title)
        }
        guard NSWorkspace.shared.frontmostApplication?.processIdentifier == frontmost && !panel.isKeyWindow else {
            throw CocoaError(.fileReadCorruptFile)
        }
    }
}
