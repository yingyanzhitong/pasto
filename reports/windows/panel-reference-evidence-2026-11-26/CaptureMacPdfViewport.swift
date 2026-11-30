import AppKit
import PDFKit

@main
struct CaptureMacPdfViewport {
    @MainActor static func main() async throws {
        let app = NSApplication.shared
        app.setActivationPolicy(.accessory)
        let fixture = URL(fileURLWithPath: CommandLine.arguments[1])
        let destination = URL(fileURLWithPath: CommandLine.arguments[2], isDirectory: true)
        guard let document = PDFDocument(url: fixture), document.pageCount == 4, let screen = NSScreen.main else {
            throw CocoaError(.fileReadCorruptFile)
        }

        // Match the viewport measured in the app's Quick Look preview at 1512 × 982 points.
        let dimensions = NSSize(width: 756, height: 474.5)
        let viewport = PDFView(frame: .init(origin: .zero, size: dimensions))
        viewport.document = document
        viewport.displayMode = .singlePageContinuous
        viewport.displaysPageBreaks = true
        viewport.pageBreakMargins = NSEdgeInsets(top: 4, left: 8, bottom: 4, right: 8)
        viewport.autoScales = false
        let pageHeight = document.page(at: 0)!.bounds(for: .cropBox).height
        let fittedScale = (dimensions.height - 16) / pageHeight
        viewport.scaleFactor = fittedScale
        let window = NSWindow(contentRect: .init(x: screen.frame.maxX + 200, y: screen.frame.maxY + 200,
                width: dimensions.width, height: dimensions.height),
            styleMask: .borderless, backing: .buffered, defer: false)
        window.contentView = viewport
        window.orderBack(nil)
        defer { window.orderOut(nil) }

        func capture(_ name: String, page: PDFPage, activeSelection: PDFSelection? = nil) async throws {
            try await Task.sleep(for: .milliseconds(280))
            viewport.layoutSubtreeIfNeeded()
            viewport.displayIfNeeded()
            guard viewport.currentPage === page,
                let bitmap = viewport.bitmapImageRepForCachingDisplay(in: viewport.bounds) else {
                throw CocoaError(.fileReadUnknown)
            }
            viewport.cacheDisplay(in: viewport.bounds, to: bitmap)
            if let activeSelection {
                // Use PDFKit's focused-selection painter without activating the evidence window.
                let graphics = NSGraphicsContext(bitmapImageRep: bitmap)!
                NSGraphicsContext.saveGraphicsState()
                NSGraphicsContext.current = graphics
                let context = graphics.cgContext
                for selectedPage in activeSelection.pages {
                    let origin = viewport.convert(CGPoint.zero, from: selectedPage)
                    context.saveGState()
                    context.translateBy(x: origin.x, y: viewport.isFlipped ? viewport.bounds.height - origin.y : origin.y)
                    context.scaleBy(x: viewport.scaleFactor, y: viewport.scaleFactor)
                    activeSelection.draw(for: selectedPage, with: .cropBox, active: true)
                    context.restoreGState()
                }
                NSGraphicsContext.restoreGraphicsState()
            }
            guard let png = bitmap.representation(using: .png, properties: [:]) else { throw CocoaError(.fileWriteUnknown) }
            try png.write(to: destination.appendingPathComponent(name + ".png"), options: .atomic)
            print("\(name) \(bitmap.pixelsWide) × \(bitmap.pixelsHigh) scale=\(viewport.scaleFactor)")
        }

        for (dark, appearance) in [(false, NSAppearance.Name.aqua), (true, .darkAqua)] {
            viewport.appearance = NSAppearance(named: appearance)
            viewport.backgroundColor = dark ? NSColor(srgbRed: 0.14, green: 0.14, blue: 0.14, alpha: 1) :
                NSColor(srgbRed: 0.94, green: 0.94, blue: 0.94, alpha: 1)
            for (index, label) in [(0, "first"), (1, "second")] {
                let page = document.page(at: index)!
                viewport.go(to: page)
                try await capture("pdfkit-\(label)-\(dark ? "dark" : "light")", page: page)
            }
        }
        let page = document.page(at: 1)!
        viewport.appearance = NSAppearance(named: .aqua)
        viewport.backgroundColor = NSColor(srgbRed: 0.94, green: 0.94, blue: 0.94, alpha: 1)
        viewport.go(to: page)
        try await capture("pdfkit-zoom-fit", page: page)
        viewport.zoomIn(nil)
        guard viewport.scaleFactor > fittedScale else { throw CocoaError(.fileReadUnknown) }
        try await capture("pdfkit-zoom-in", page: page)
        viewport.zoomOut(nil)
        guard abs(viewport.scaleFactor - fittedScale) < 0.001 else { throw CocoaError(.fileReadUnknown) }
        try await capture("pdfkit-zoom-out", page: page)
        let phrase = "Page 2 sample text line 01"
        guard let selection = document.findString(phrase, withOptions: []).first, selection.pages.first === page,
            selection.string == phrase else { throw CocoaError(.fileReadUnknown) }
        viewport.setCurrentSelection(selection, animate: false)
        try await capture("pdfkit-text-selected", page: page, activeSelection: selection)
        viewport.zoomIn(nil)
        guard viewport.currentSelection?.string == phrase else { throw CocoaError(.fileReadUnknown) }
        try await capture("pdfkit-text-selected-zoom", page: page, activeSelection: selection)
        viewport.zoomOut(nil)
        let first = document.page(at: 0)!
        let start = (first.string! as NSString).range(of: "Page 1 sample text line 08")
        let end = (page.string! as NSString).range(of: "SECOND PAGE")
        guard start.location != NSNotFound, end.location != NSNotFound,
            let crossPage = document.selection(from: first, atCharacterIndex: start.location, to: page,
                                               atCharacterIndex: NSMaxRange(end) - 1),
            crossPage.pages.count == 2, let text = crossPage.string,
            text.hasPrefix("Page 1 sample text line 08"), text.hasSuffix("SECOND PAGE"),
            let content = viewport.documentView, let scroll = content.enclosingScrollView else {
            throw CocoaError(.fileReadUnknown)
        }
        viewport.setCurrentSelection(crossPage, animate: false)
        viewport.layoutSubtreeIfNeeded()
        let seam = content.convert(viewport.convert(CGPoint.zero, from: first), from: viewport)
        let clip = scroll.contentView
        clip.scroll(to: .init(x: clip.bounds.minX, y: seam.y - clip.bounds.height / 2))
        scroll.reflectScrolledClipView(clip)
        try await Task.sleep(for: .milliseconds(120))
        viewport.clearSelection()
        try await capture("pdfkit-text-across-pages-before", page: viewport.currentPage!)
        viewport.setCurrentSelection(crossPage, animate: false)
        try await capture("pdfkit-text-across-pages", page: viewport.currentPage!, activeSelection: crossPage)
        print("pdfkit-cross-page: \(text.debugDescription)")
        guard !window.isKeyWindow, !app.isActive else { throw CocoaError(.userCancelled) }
    }
}
