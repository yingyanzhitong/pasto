import AppKit

_ = NSApplication.shared
let out = URL(fileURLWithPath: CommandLine.arguments[1], isDirectory: true)
let steps = (0...16).map { min($0 * 16, 255) }
let columns = 17
let stride = 28.0
let font = NSFont.monospacedSystemFont(ofSize: 20, weight: .bold)
let pattern = "██ "
let cellWidth = (pattern as NSString).size(withAttributes: [.font: font]).width

func measure(_ colors: [(Int, Int, Int)]) -> [UInt8] {
    let rows = (colors.count + columns - 1) / columns
    let frame = CGRect(x: 0, y: 0, width: ceil(cellWidth * Double(columns)) + 16, height: stride * Double(rows))
    let textView = NSTextView(frame: frame)
    textView.appearance = NSAppearance(named: .darkAqua)
    textView.usesAdaptiveColorMappingForDarkAppearance = true
    textView.isVerticallyResizable = false
    textView.textContainerInset = .zero
    textView.textContainer?.lineFragmentPadding = 0
    textView.backgroundColor = .white
    let style = NSMutableParagraphStyle()
    style.minimumLineHeight = stride
    style.maximumLineHeight = stride
    let text = NSMutableAttributedString()
    for (index, (red, green, blue)) in colors.enumerated() {
        let endsRow = index % columns == columns - 1
        let color = NSColor(srgbRed: Double(red) / 255, green: Double(green) / 255, blue: Double(blue) / 255, alpha: 1)
        text.append(NSAttributedString(string: endsRow ? "██\n" : pattern, attributes: [
            .font: font, .foregroundColor: color, .paragraphStyle: style
        ]))
    }
    textView.textStorage?.setAttributedString(text)
    guard let bitmap = textView.bitmapImageRepForCachingDisplay(in: frame) else {
        fatalError("Could not allocate the AppKit capture.")
    }
    textView.cacheDisplay(in: frame, to: bitmap)
    let image = bitmap.cgImage!
    let raster = CGContext(data: nil, width: image.width, height: image.height, bitsPerComponent: 8,
        bytesPerRow: image.width * 4, space: CGColorSpace(name: CGColorSpace.sRGB)!,
        bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue)!
    raster.draw(image, in: CGRect(x: 0, y: 0, width: image.width, height: image.height))
    let bytes = raster.data!.assumingMemoryBound(to: UInt8.self)
    let scaleX = Double(image.width) / frame.width
    let scaleY = Double(image.height) / frame.height
    return colors.indices.flatMap { index -> [UInt8] in
        let x = Int((Double(index % columns) + 0.27) * cellWidth * scaleX)
        let y = Int((Double(index / columns) + 0.56) * stride * scaleY)
        let offset = (y * image.width + x) * 4
        return Array(UnsafeBufferPointer(start: bytes + offset, count: 3))
    }
}

var table = [UInt8]()
for r in steps {
    table += measure(steps.flatMap { g in steps.map { b in (r,g,b) } })
}
try Data(table).write(to: out.appendingPathComponent("dark-rich-text-srgb.bin"))
let handPicked = [(0,0,0), (255,255,255), (30,30,30), (31,71,173), (255,234,120), (255,0,0), (0,255,0)]
let validation = (0..<272).map { i in (i*173%256, (i*107+31)%256, (i*97+177)%256) }
let fixtures = handPicked + validation
let measured = measure(fixtures)
for (index, color) in fixtures.enumerated() {
    let offset = index * 3
    print(color.0, color.1, color.2, measured[offset], measured[offset + 1], measured[offset + 2], separator: ",")
}
