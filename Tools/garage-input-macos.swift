import AppKit
import CoreGraphics

// Only drive the foreground window of the specific player launched by the runner.
let args = CommandLine.arguments
guard args.count >= 3, let pid = Int32(args[1]),
      let app = NSRunningApplication(processIdentifier: pid),
      app.executableURL?.lastPathComponent == "PC Shop Empire 3D" else { exit(2) }

func isActive() -> Bool {
    app.isActive && NSWorkspace.shared.frontmostApplication?.processIdentifier == pid
}

func windows() -> [[String: Any]] {
    CGWindowListCopyWindowInfo([.optionOnScreenOnly, .excludeDesktopElements],
                               kCGNullWindowID) as? [[String: Any]] ?? []
}

func bounds(_ window: [String: Any]) -> CGRect? {
    guard let rect = window[kCGWindowBounds as String] as? [String: Any] else { return nil }
    return CGRect(dictionaryRepresentation: rect as CFDictionary)
}

if args[2] == "focus" {
    guard args.count == 4, app.executableURL?.resolvingSymlinksInPath().path == args[3] else { exit(9) }
    if !isActive() { _ = app.activate(options: []) }
    exit(0)
}

guard isActive(), let window = windows().first(where: {
    $0[kCGWindowOwnerPID as String] as? Int32 == pid &&
        $0[kCGWindowLayer as String] as? Int == 0 && (bounds($0)?.width ?? 0) >= 300
}), let id = window[kCGWindowNumber as String] as? UInt32,
    let rect = bounds(window) else { exit(3) }

// This route is calibrated for a 1280 x 720 window at 2x Retina scale.
guard abs(rect.width - 640) < 3, abs(rect.height - 388) < 4 else { exit(4) }
if args[2] == "window" {
    print(id)
    exit(0)
}

if args[2] == "quit" {
    guard isActive(), args.count == 4, app.executableURL?.resolvingSymlinksInPath().path == args[3],
          let down = CGEvent(keyboardEventSource:nil,virtualKey:12,keyDown:true),
          let up = CGEvent(keyboardEventSource:nil,virtualKey:12,keyDown:false) else { exit(9) }
    down.flags = [.maskCommand]
    up.flags = [.maskCommand]
    down.postToPid(pid)
    Thread.sleep(forTimeInterval: 0.09)
    up.postToPid(pid)
    exit(0)
}

if args[2] == "click" {
    let point = CGPoint(x: rect.midX, y: rect.maxY - 180)
    var pressed = false
    for phase: CGEventType in [.mouseMoved, .leftMouseDown, .leftMouseUp] {
        let front = windows().first {
            $0[kCGWindowLayer as String] as? Int == 0 && bounds($0)?.contains(point) == true
        }
        guard isActive(), front?[kCGWindowNumber as String] as? UInt32 == id,
              let event = CGEvent(mouseEventSource: nil, mouseType: phase,
                                  mouseCursorPosition: point, mouseButton: .left) else {
            if pressed {
                CGEvent(mouseEventSource: nil, mouseType: .leftMouseUp,
                        mouseCursorPosition: point, mouseButton: .left)?.postToPid(pid)
            }
            exit(5)
        }
        event.setIntegerValueField(.mouseEventClickState, value: 1)
        event.post(tap: .cghidEventTap)
        pressed = phase == .leftMouseDown
        Thread.sleep(forTimeInterval: 0.19)
    }
    exit(0)
}

let keys: [String: CGKeyCode] = ["w": 13, "a": 0, "s": 1, "d": 2, "e": 14, "g": 5, "r": 15, "esc": 53, "f5": 96]
guard args.count == 6, let x = Int64(args[3]), let y = Int64(args[4]),
      let ms = Int(args[5]), (-2000...2000).contains(x), (-500...500).contains(y),
      (0...1100).contains(ms), keys[args[2]] != nil || args[2] == "look" else { exit(6) }

func move() -> Bool {
    let key = keys[args[2]]
    guard isActive() else { return false }
    if let key = key { CGEvent(keyboardEventSource: nil, virtualKey: key, keyDown: true)?.postToPid(pid) }
    defer {
        if let key = key { CGEvent(keyboardEventSource: nil, virtualKey: key, keyDown: false)?.postToPid(pid) }
    }
    if x != 0 || y != 0 {
        let steps = max(1, max(abs(x), abs(y)) / 125)
        let point = CGEvent(source: nil)?.location ?? CGPoint.zero
        for i in 0..<steps {
            guard isActive(), let event = CGEvent(mouseEventSource: nil, mouseType: .mouseMoved,
                mouseCursorPosition: point, mouseButton: .left) else { return false }
            for (field, delta) in [(CGEventField.mouseEventDeltaX, x), (.mouseEventDeltaY, y)] {
                event.setIntegerValueField(field, value: delta * (i + 1) / steps - delta * i / steps)
            }
            event.post(tap: .cghidEventTap)
            Thread.sleep(forTimeInterval: 0.085)
        }
    }
    Thread.sleep(forTimeInterval: Double(ms) / 1000)
    return isActive()
}

if !move() { exit(7) }
