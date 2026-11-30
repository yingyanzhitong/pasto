<p align="center"><a href="README.md">简体中文</a> · <strong>English</strong></p>

<p align="center">
  <img src="replica/Assets/PastoIcon.png" width="112" alt="Pasto icon">
</p>

# Pasto

**A free, local clipboard manager for macOS.** Save what you copy, browse it as cards, and search and organize content you use often.

Pasto supports **macOS 14+, Intel (x86_64), and Apple silicon (arm64)**. It is built with Swift, AppKit, and SwiftUI and needs no account from the original vendor. Optional [iCloud Drive file sync](docs/ICLOUD_SYNC.md) is off by default. The source also retains [CloudKit migration code](docs/CLOUDKIT_MIGRATION.md) requiring signing configuration. Check each installer’s release notes for its features. Both linked guides are in Chinese.

[![Build and release](https://github.com/yingyanzhitong/pasto/actions/workflows/release.yml/badge.svg)](https://github.com/yingyanzhitong/pasto/actions/workflows/release.yml)

[Website](https://yingyanzhitong.github.io/pasto/) · [Download latest](https://github.com/yingyanzhitong/pasto/releases/latest) · [Feature comparison](#paste-vs-pasto) · [Build from source](#build-from-source) · [Contribute](CONTRIBUTING.md) · [License scope](NOTICE.md)

## Windows port progress

[Download Windows x64 preview 0.1.1](https://github.com/yingyanzhitong/pasto/releases/tag/windows-v0.1.1). The installer includes the .NET Desktop Runtime. Press **Shift+Alt+V** to open Pasto.

The Windows core development build uses C#, WPF, Win32, and SQLite, targeting validation on **Windows 10 22H2 x64 and Windows 11 x64**. Source entry points cover clipboard capture, local history, horizontal cards, search, copy, and paste. Isolated Core tests pass. Local collections support creating, renaming, recoloring, and deleting groups, and moving items in and out. Deleting the selected group selects the tab at its former position, or the new last tab. Drag the Clipboard or collection tab to reorder it. Drop cards onto a collection tab to insert each new card at the front. Cards already in the collection keep their relative order. Dragging from history updates the group indicators on the cards and open standalone previews in place. Dropping onto Clipboard moves the cards to the top of history while keeping their collection order and saved file snapshots. If a retention period is enabled, the drop removes expired ungrouped cards. A preview follows the pointer, and the tab strip scrolls near its edges. Pasto Stack is a floating queue that preserves input focus, supports reversing the order and animates queue changes. The queue and its row menus follow the system appearance. Repeated additions create separate rows, and pasting or removing affects only that occurrence. Drag the header or queue body to move the window. Stack restores the last position when reopened. Its row menu offers Paste and opens a separate preview. While the queue has items, press Ctrl+V in the target app to paste them one at a time. Rapid presses queue up, and Stack waits for a clipboard read before starting the next one. A focus change cancels pending presses for the old target. Each queued press keeps its assigned row through reversal or new captures. Removing that row cancels its press. Stack uses the saved card details when it captures files, showing the full filename for one file and the count or saved title for multiple files. For queues longer than ten rows, Stack preserves small wheel movements and shows a draggable scrollbar on hover. The 10-point inset preceding the first row scrolls with the content. Reversing the queue keeps the current scroll position. Stack applies the new order immediately and saves the preference in the background. A dragged Stack remembers its new position for the session as soon as the pointer is released and saves it in the background for the next launch. Keyboard paste returns the view to the new head. OCR, sync, and other features follow in later stages.

The Windows development build uses **Shift+Alt+V** by default. The panel follows the macOS layout, including a surface with continuous corners, centered toolbar, “+” collection button, colored card headers, and blue selection outline. Panel surfaces, cards, and search controls follow Windows light or dark appearance. The light panel looks near white over bright content and lets the desktop show through when transparency is enabled. The panel uses the macOS slide durations and easing curves, advances by elapsed time, and reverses from its current position if reopened. Dark toolbar hover, selection, and press tints follow the macOS values. The toolbar’s add and more icons use the macOS dimensions. The full bounds of the Add, Search, and More buttons respond to clicks. The panel background follows the system transparency setting. The panel and Stack update together when the theme and transparency change. The Windows 11 22H2 and later test build offers an opt-in glass backdrop calibrated from macOS light and dark captures. It prepares the material while hidden and keeps it with the panel during opening, closing, reversals, and height changes. The new backdrop still needs Windows desktop captures and latency measurements. The theme-aware backdrop remains the default. The global shortcuts for the panel and Stack are dispatched at input priority. Native composition and input latency are pending desktop verification. Cards use continuous corners, and outlines mark the selected cards. The tab pills, search focus ring, menus, and confirmation surface have been checked against macOS. Regular card headers crop source app icons at the trailing edge. Compact headers show the full 20-point icon. Compact cards show a gray clipboard mark when the source app is unknown and no icon is available. Clipboard records appear first. Source app icons are added in the background. Source windows that provide only a small icon can supply their app icon. When thumbnails and source icons arrive, the cards repaint using their measured size. Image capture snapshots the pixels first, then encodes the PNG and thumbnail in the background. Clipboard notifications and restoring saved content can continue while history saves in capture order. Restoring a saved image also decodes the PNG in the background. A newer Pasto write supersedes an older request that has yet to reach the clipboard. If a new copy supersedes a pending paste before focus returns, the panel keeps focus. Copying or pasting saved cards moves the original cards to the front of clipboard history in selection order. History updates run in the background and preserve group membership and order. A new panel copy or paste can take over while an earlier request is still preparing. Reopening the panel cancels pending work from the previous opening and captures the current target window and focus. Before writing for a direct paste, Pasto checks the clipboard sequence and keeps newer content copied while the paste was being prepared. Direct paste retries asynchronously when the clipboard is busy and drops superseded requests. Quick paste ignores key repeats and inserts once at the original caret after the digit and its modifiers are released. With the card list focused, holding the configured quick-paste or plain-text modifier shows numbers or an icon at the bottom right of each card. Numbers follow the first nine results. Quick paste selects the card that was first when the shortcut was pressed and keeps that selection when the pasted card moves to the top. Pending file size and thumbnail snapshots can finish saving after the file card is restored. RTF-only clipboard items show searchable body text. Visible cards load bold, italic, underline, text color, and highlights in the background. Returning to a cached rich-text card shows the formatted body and character count directly. Text cards show a 500-unit UTF-16 sample, and regular-size cards show the full character count. Normal copy preserves the original RTF, and plain-text copy uses the extracted text. Regular card headers use app presets or the icon’s dominant color. Recycled cards use the current record’s source name and icon together to update the header color. Card headers show relative copy times and the full local time on hover. Compact text cards put the title and short time on one line and hide the character count. The search bar supports clearing and filtering by type. The build produces a self-contained x64 installer with desktop and Start menu shortcuts and an uninstall entry; uninstalling preserves local history. Installation, uninstall, UI smoke tests, and pasting into Notepad passed on Windows Server 2025. Double-clicking restored the original Notepad caret during testing. See the [Windows panel comparison and timings](reports/windows/panel-response-2026-11-26.md), [rendering and card previews](reports/windows/panel-render-2026-11-26.md), [wheel scrolling and collection timings](reports/windows/panel-wheel-2026-11-26.md), and [four interaction comparisons](reports/windows/panel-interaction-retest-2026-11-26.md). Windows 10 and 11 client validation is pending.

New collections use an available color first and can reuse a color once all eight are in use. Click **+** to open the inline editor immediately. Press **Enter** or click outside the field to save the final name in one write. The name appears while saving. Clicking a card also selects it. Releasing a click on an adjacent tab saves the name and switches collections. Collection menus use 24-point rows to match the macOS reference. Collection tabs, card headers, and preview markers switch to the corresponding light or dark palette. Regular headers clip the collection marker at the right edge, while compact headers show the full marker. Changing a collection color updates the existing cards and open previews in place while retaining the selection and scroll position. Moving or unpinning a history card in its preview preserves the card and open content. The context menu shows Delete for empty collections and Delete… for collections that contain cards. Deleting a collection that contains cards requires confirmation. Double-click an existing collection title to rename it in place. The focus outline fits inside the scrolling row even at either end. Press Enter to save or Esc to cancel. When the card list has focus and the search bar is closed, **Ctrl+Left / Right** cycles through history and local collections. When switching between first pages, the panel reuses mounted card controls, keeps shared card identities, and selects the first card. The first page can load while history writes are in progress. Remote sessions that map Mac Command to Win can send Win+Left / Right in the same state. Ctrl+Left / Right moves the caret in the search field. The tab strip scrolls to reveal an offscreen selection. Use a vertical or horizontal mouse wheel over the tab strip to browse more tabs while keeping the current collection and card selection. Switching tabs takes over any wheel movement that has yet to appear. Drag the top edge to resize the panel and cards. Double-click the edge to restore the default. Type while the cards have focus to search history and local collections. The mouse wheel scrolls cards horizontally, and Pasto fetches the next page before the end. Fine wheel increments accumulate. The panel keeps two offscreen card controls on each side of the viewport. Switching to a cached thumbnail reuses its bitmap immediately. File cards combine preview requests when their bindings change together. Each card builds the controls for its content type. Before the first open, Pasto preloads the first page, binds the card list in one operation, and prepares the window visuals while transparent and inactive. When several items are copied in quick succession, the panel combines pending refreshes and keeps the scroll position, selection, and search focus. When records leave the current page, the panel reuses cards that remain in the same order. Link cards show a compass and the address without the protocol. File cards show the file count and can preview local text files and common image files. In compact cards, images extend beneath the header without the dimension badge and file previews scale down. Compact link cards show a translucent white title and timestamp over a rectangular cover. Standard card headers use a medium-weight title and translucent timestamp. The inline title editor follows the current header style. Click a card title to rename it. A double-click still pastes the card contents. Pressing a selected card preserves the multi-selection while a drag starts. The app prepares the selected entries when dragging begins. Drag previews omit selection outlines and layer the visible selected cards. Group reordering accepts drops between cards and in the leading and trailing gutters. Groups with contiguous ordering persist only changed positions. When the dragged cards are loaded, their new order appears while saving runs in the background. Turning link previews off shows the full URL. Press **Space** on a card or choose Preview from its context menu to view saved text, RTF, links, images, or local files above the card. Press Space again or click Close to dismiss the preview. Text and links open in a separate editor from the preview. Press Ctrl+S to save or Esc to cancel. The panel slides in and out along the bottom edge. Reopening during dismissal reverses the slide from its current position. Closing before the first frame hides the panel immediately. Clicks go to the window below while the panel slides out. Double-click a history card’s title or body to paste at the original caret or replace the active selection. Pasto commits the clicked card and starts writing to the clipboard on the second press. Single-card paste can read committed formats while history writes are in progress. Direct paste restores the original input focus when the primary mouse button and modifiers are released, including outside the panel. Closing the panel with Esc or the activation shortcut cancels any direct paste still in progress. Direct paste resumes on Windows focus notifications and checks the original target again before sending input. Hold the plain-text modifier (Shift by default) while double-clicking to paste text or links as plain text. The card context menu also offers plain-text copy and paste when the item contains a plain-text format. With a card focused, Ctrl+Shift+C copies plain text by default and Ctrl+V pastes the selected card directly into the original app.

Drag the empty space in a preview title bar to open a standalone window. Both previews follow the Windows light or dark appearance and keep the open content when the appearance changes. Read-only rich text adapts its text and highlight colors in dark appearance. Copying a selection uses the original colors. Text preview footers follow the macOS counting rules and use tabular numerals. Rich text counts are calculated in the background. Long clipboard text opens with its summary while the full text loads in the background. Scroll to the end and copy any selection with its original line endings. Right-clicking preview text selects the word under the pointer or preserves the current selection for copying or sharing. Rich text selections include their original formatting. Look Up shows an offline English or Chinese definition beside the selection. Translate opens a popover with the selection and its offline English or Simplified Chinese translation. You can switch directions and copy the result. Translation requires the Microsoft Visual C++ x64 runtime. The Speech submenu uses the local Windows voice to read selected text or the entire preview. Check Document Now detects the document language by default and uses a local Windows dictionary to select the next misspelling, wrapping at the end. In the spelling panel you can choose an installed dictionary, find the next issue, ignore a word in the open preview, or refresh suggestions. Anchored and standalone previews use the same header and outlined pill-shaped Edit button. Link previews keep the full URL and the system browser action in the footer. Cards and previews load matching names and embedded images from saved clipboard HTML in the background. Switching to a cached link shows its artwork and name directly. Square images appear as centered rounded icons. Covers scale to the preview. Turning off the preview artwork keeps the name and full address. The link preview setting controls the compass and shortened address. The file preview’s locator button closes the preview immediately. File Explorer then selects the original files that are still accessible. The preview centers stacked pages for multiple files and a folded document icon when a file is unavailable. The file preview footer shows the first file’s recorded size at capture. File cards show up to two lines of the path, keeping the end visible and showing the full path on hover if shortened. Cards with multiple files show stacked pages. Loaded file-card previews can reappear without reopening the source file. Previews saved after a system clipboard capture can also reappear after restarting Pasto. The hidden panel loads saved previews for the first screen in the background. Local PDF cards show a folded-corner thumbnail of the first page. Open the preview to scroll through pages rendered on demand. Click the page and press Ctrl+Plus or Ctrl+Minus to zoom. The current bitmap scales immediately while a sharper version renders in the background. For PDFs with a text layer, drag to select text across pages. Dragging near the viewport edge scrolls the document, and Ctrl+C copies the selection in page order. Page navigation and copying reuse the open preview’s document reader. Click the preview title or press Ctrl+R to rename it inline. Press Enter or move focus to save, clear the title to restore the type label, or press Esc to cancel and close the preview. Use the group button in the preview header to assign the card, create a group, or unpin it. The circle adopts the current group color. Use the share button to open Windows Share for original text, URLs, PNG images, and accessible local files and folders. Press Ctrl+N or select New Text Item in the panel menu to start a rich-text draft. The tray also has a New Text entry. Press Ctrl+S to create the card or Esc to discard it. The saved card appears in history and the current collection. Press Ctrl+E in the card list to edit the selection. Editable items open in their own windows, with separate save and cancel actions. File cards are skipped. It stays open when the panel closes. Click **Edit** or press **Ctrl+E** to edit in the same window. Press **Ctrl+S** to save or **Esc** to cancel. Use Ctrl+wheel to zoom a picture preview, then drag to pan. Picture editing supports left and right rotation, undo, and redo. Saving updates the original card and its thumbnail. The preview recognizes image text locally. Drag to select whole words and press Ctrl+C to copy. The image text menu can open a recognized web address or start an email draft.

Pausing or resuming from the panel menu takes effect immediately and shows a floating confirmation without changing focus. The pause state saves in the background. Drag the panel’s top edge to resize the cards. Dragging past either limit springs back on release. Double-click the top edge to animate back to the default height. Height saves in the background. Open Settings from the panel’s **…** menu, the system tray, or **Ctrl+,** while the panel is active. Settings follows the Windows light or dark appearance. General settings cover launch at sign-in, sounds, paste destination, and history retention. General settings show an illustration beside the selected paste destination. Paste destination, plain text, and sound changes apply immediately and save in the background. Copying shows a floating confirmation. Paste to Clipboard also offers Enable Direct Paste in that confirmation. Sounds are on by default in new libraries. Successful captures and clipboard restores play a Windows sound when enabled. Privacy settings can exclude selected apps and content marked private. Privacy switch and excluded app list changes take effect immediately in the session and save in the background. The keyboard page lets you record, clear, or reset shortcuts for opening Pasto and Pasto Stack and switching collections. Function keys such as F9 can be assigned on their own. The aligned recorder fields expand for longer chords, and punctuation labels follow the active keyboard layout. The four recorder fields are 24 points high and use continuous corners and a rounded keyboard focus outline. The settings page marks unavailable saved global shortcuts, and other shortcuts remain editable. Recording, clearing, and resetting shortcuts apply immediately and save in the background. The recorder shows a valid shortcut as soon as you press it. Holding Esc cancels recording and keeps Settings open. A chord that conflicts with a panel action leaves the current binding in place. Select multiple apps in the privacy exclusion list to remove them together. The privacy groups and exclusion list use continuous corners, with mini switches and 32-point app rows. Click the shortcut recorder again or press Esc to cancel recording. To connect a trusted MCP client to local clipboard search, reading, and organization, copy the configuration from MCP & AI Tools. The 420-point dialog has a 180-point rounded code area. Done receives focus on open. Enter or Escape closes the dialog and returns focus to Connect AI Tools. Copying retries clipboard contention in the background and preserves newer clipboard contents.

Ctrl-click to add cards to the selection, or Shift-click to select a range. **Home / End** or **Ctrl+Up / Down** moves to the first or last result. Hold **Shift** to extend the selection. Jumping to the last item reads up to 120 card summaries directly from the end of the results. Across page boundaries, arrow keys retain their input order and Enter pastes the final selection. When moving into an adjacent page in either direction, the target can be selected and pasted as soon as it is available. The remaining cards load in batches. **Ctrl+A** selects the current tab or all search results and **Ctrl+Shift+A** clears the selection. Copy, paste, move to a collection, or add to Pasto Stack in bulk. Text and links are merged in selection order. Use Stack to paste multiple bitmaps or a mix of files and bitmaps one at a time.

When Left or Right selects a card beyond the viewport, the panel scrolls it into view and any open preview follows the card. Press Space during the scroll to open the preview once the card appears. Rapid repeated navigation scrolls immediately.

Windows displays six-digit hex colors as swatches and supports filtering by Color. The preview shows RGB, HSL, and HSB values. Choose Edit to adjust the swatch in the color picker. Pasting uses the new value after saving.

With the cards focused, press Delete or Backspace, or choose Delete from the card menu. Deleting multiple cards asks for confirmation. Deleting from history keeps collection copies, deleting from a collection removes the card from that collection, and deleting from search removes the record everywhere.

Select a card and press Ctrl+R to rename it inline. The card menu also offers Rename and Duplicate. The card context menu opens the text editor, copies recognized image text, and opens or reveals all original files from a file card. It also offers collection assignment, collection creation, Select All, and Deselect All. Custom titles are searchable, and copying or pasting still uses the original clipboard content.

Search displays clipboard history and groups as compact icons. Clicking a group keeps the query, and clicking the history icon clears it and returns to history. With one card selected, press Ctrl+G (⌘G on macOS) to clear the query and locate the same card while keeping the search field open.

When locating a card deep in a list, Windows loads nearby cards first and fetches adjacent pages as you browse.

Filter by type, source app, local group, or date. Typing a matching name shows suggestions. Use the arrow keys to choose one, then press Enter or Tab to apply it. A mouse press also applies the suggestion directly. Keyboard selection briefly takes precedence over pointer hover. In the search field, Ctrl+Z undoes the last edit, and Ctrl+Shift+Z or Ctrl+Y redoes it with the query and filter chips together. Select multiple values in one category and combine filters across categories. Remove filters individually from the search field.

Search lists clipboard history cards newest first, followed by cards saved only to groups in insertion order.

If local search is temporarily unavailable, the results area offers Retry. Retrying keeps the query and filters, and responses from earlier queries cannot replace the current results.

Tabs move with a 250 ms ease-out transition when search opens or closes, while the search icon and field crossfade. The field changes width while tab names fade within their existing layout. The search field accepts input as soon as it opens.

Select link or file cards and press Ctrl+O (⌘O on macOS) to open them in their default apps. A file card opens its first file.

Within a collection, drag one or more cards to the first or second half of another card to reorder them. Collections remember the new order. Clipboard history stays in copy-time order.

Drag cards into other apps that accept drops. Pasto offers the saved text, rich text, bitmap, or file paths. Hold the plain-text modifier to drag text or links as plain text.

Reopening the panel reuses unchanged tabs and the first page of the most recent unfiltered text search. Writes from another process invalidate these snapshots. A new capture while the panel is closed returns the panel to Clipboard on reopen. A repeated capture keeps the current collection. A closed search clears after 10 seconds unless a new capture preserves it. The history slider offers five labeled marks and intermediate durations. New stores keep one week by default. Changes save on release or through the keyboard. With a history limit set, Pasto removes expired ungrouped entries at startup, during periodic maintenance, when changing the limit, and as part of new captures. Grouped entries remain in history. Pasto deletes unreferenced startup files in batches after preparing the first page. In Settings, Enter or Esc cancels the Clear History sheet. Moving focus away while the history check is pending cancels the check. After confirmation, collection items remain in their collections while history is cleared. Right-click the Clipboard tab to rename it and keep the current cards and selection. The same menu offers Clear History when there are history entries. Enter or Esc cancels the confirmation. Clipboard and collection menus use the latest committed state and can open during capture or cleanup. The top-right menu offers About, Settings, New Text Item, Quit, and Pause. Choose 15 or 30 minutes, 1, 3, or 8 hours, or pause until you resume manually.

The search empty state and unfocused card outlines use the macOS grayscale colors. Unfocused outlines use the same gray in light and dark appearance.

Search edits preserve selected cards that still match, including cards on later pages. When an extended query and the preceding query both span multiple pages, Pasto reads the new result IDs first to bound the previous result scan. Press Down to reveal the card or Enter to paste it. With an empty selection, click a card or press Down to select one. The first card is selected when the full result set changes by more than 300 items.

See the [Windows port plan](docs/WINDOWS_PORT_PLAN.md), [development build instructions](windows/README.md), and [rounded surface comparison](reports/windows/rounded-surfaces-2026-11-20.md), currently in Chinese. The downloads and feature comparison below describe the released macOS version.

The website and download information below are updated by GitHub Actions after a stable Release is published.

## Version 1.0.8 search interaction fixes

Fixes a transparent input layer intercepting clicks on the panel's search icon. The button follows the original native action path, activating search and input focus during the click action. Click the icon or press ⌘F inside the panel to search.

Targeted checks use isolated synthetic data on Apple silicon with macOS 26.2 and SDK 26.5. They cover 27 hit points, three mouse and keyboard cycles, filtering, and repeated transitions. Clicking and typing in the installed app also passed. Native Intel hardware and older macOS versions remain untested. Ad-hoc signed updates may still need Accessibility access enabled again.

## Version 1.0.7

This release gives 1.0.6 users a newer version to test in-app updates. Open **About Pasto → Check for Updates → Download and Install** to upgrade to 1.0.7. Accessibility access may still need to be enabled again after updating.

## Version 1.0.6 in-app updates

Version 1.0.6 adds **Check for Updates** and **Download and Install** to **About Pasto**. Opening About checks the latest stable GitHub Release asynchronously and reuses results for six hours. After confirmation, Sparkle downloads the complete Universal DMG, verifies Ed25519 signatures on the update feed and archive, installs it, and relaunches Pasto. The existing quit flow saves local data before installation. Ad-hoc signed updates may still require macOS Accessibility access to be enabled again.

The request contains only public release information. Offline and failed checks can be retried while clipboard features remain available. **Published installers through 1.0.5 do not contain this entry. Install 1.0.6 or a newer version manually first.**

A local isolated app completed a real Sparkle download, installation, and relaunch, but lost Accessibility authorization after the update. See the [test record](reports/replica/in-app-update-accessibility-test-2026-11-04.md) (Chinese).

## Version 1.0.5 compatibility fixes

Fixes resource-loading crashes when opening Settings after installation and failures importing some Paste collections. Updates resource lookup, older-system appearance branches, and universal packaging while preserving existing local history and collections.

Targeted arm64 and Rosetta x86_64 tests passed. Older macOS releases and native Intel hardware still need testing. Upgrade legacy v4/v5-old databases with a current Paste version before importing. See the [compatibility migration report](reports/replica/paste-compatibility-migration-2026-11-04.md) (Chinese).

## Screenshots

Actual app screenshots using isolated sample data, with no real clipboard history. The app interface shown is in Chinese.

Clipboard panel:

![Pasto clipboard panel](docs/images/pasto-panel.png)

Settings:

![Pasto settings](docs/images/pasto-settings.png)

## Features implemented in the source

- Clipboard history that preserves multiple content formats: text, images, files, links, and colors.
- A horizontal card panel, search and filters, multiple selection, previews, and local editing.
- Collections (Pinboard), a Pasto Stack queue, and archive import and export.
- Migration of local collections and their contents from Paste, preserving colors and order. Repeated imports do not overwrite existing edits. Open the More menu → Import collections from Paste…; see the [migration guide](replica/README.md#从-paste-迁移分组) (Chinese).
- Global keyboard shortcuts, configurable plain-text actions, recording pause, and local settings.
- Local Vision OCR and a separate `pasto-mcp` stdio service.

**Pasto is an independent implementation in development. Full one-to-one verification against the original is not complete.** The list above means source code and feature entry points exist; it does not mean every interaction or edge case has been verified. Cross-app direct paste has not been fully verified, so correct insertion at the cursor cannot be guaranteed in every app. When reporting copy or paste issues, include reproduction steps without private content.

## Paste vs. Pasto

**Pasto is free and open source, focused on local use on Mac.** ✅ Available · ❌ Not available

| Core feature | Paste | Pasto |
| --- | :---: | :---: |
| Clipboard history and content previews | ✅ | ✅ |
| Search and filters | ✅ | ✅ |
| Collections | ✅ | ✅ |
| Single and batch copy and paste | ✅ | ✅ |
| Sequential paste with Stack | ✅ | ✅ |
| Text recognition in images (OCR) | ✅ | ✅ |
| Custom keyboard shortcuts | ✅ | ✅ |
| AI tool integration (MCP) | ✅ | ✅ |
| Apple Shortcuts | ✅ | ❌ |
| iCloud sync between Macs | ✅ | ✅ |
| iPhone / iPad apps | ✅ | ❌ |
| Shared collections and collaboration | ✅ | ❌ |
| Online link previews | ✅ | ❌ |

Pasto also supports [importing local collections from Paste](replica/README.md#从-paste-迁移分组). ✅ means implemented; full interactions and cross-app paste still need comprehensive verification. See the [feature and testing scope](replica/TESTING.md) (Chinese). This comparison covers Paste 6.6.6 and Pasto 1.0.5. For Paste's sync and collaboration features, see the [Paste website](https://pasteapp.io/).

## iCloud sync

The primary option is **iCloud Drive file sync**, which does not require a paid developer membership. Turn on **iCloud sync** in **Settings → General**. Pasto automatically uses `iCloud Drive/Pasto`, with no folder picker or setup dialog. Use the same Apple ID and enable the switch on another Mac. It merges clipboard history, original content, and collections, including additions, edits, and deletions. It is off by default. See the [usage and verification guide](docs/ICLOUD_SYNC.md) (Chinese).

Properly signed builds can also show an advanced option migrated from the original CloudKit flow, using Pasto's own container and disabled by default. Valid Apple signing credentials and container configuration are currently missing, and live CloudKit testing is incomplete. It does not connect to the original vendor's cloud data or provide mobile apps or shared collaboration.

CloudKit remains an advanced option for properly signed builds and cannot run alongside file sync. File upload results do not verify CloudKit behavior. See the [CloudKit notes](docs/CLOUDKIT_MIGRATION.md) (Chinese) for migration evidence, isolated tests, and outstanding work. Pasto uses iCloud Drive file sync. End-to-end sync across real devices still needs full validation.

## Download and use

Download from the [latest stable Release](https://github.com/yingyanzhitong/pasto/releases/latest) and read its limitations. The installer is ad-hoc signed and has not been notarized by Apple.

<!-- pasto-download:start -->
Current stable version: **1.0.8**. One installer supports Intel and Apple silicon:

[Download Pasto-1.0.8-macos-universal.dmg](https://github.com/yingyanzhitong/pasto/releases/download/v1.0.8/Pasto-1.0.8-macos-universal.dmg)
<!-- pasto-download:end -->

The main app, Helper, and MCP executable all include both architectures. There is no need to choose a chip-specific download. Check each older release's notes for its package format and supported architectures.

Open the DMG and drag `Pasto.app` onto the adjacent `Applications` shortcut. Launch Pasto from Applications after copying, then eject the disk image in Finder. Do not run the app from the disk image for everyday use.

Direct paste into other apps requires macOS Accessibility access. Granting permission does not mean the feature has passed full compatibility testing.

Pasto stores clipboard content locally. Screenshots, logs, and archives may contain personal information; review them before sharing. Prefer fictional text and temporary files when reproducing an issue.

## Build from source

You need macOS 14+, an Intel or Apple silicon Mac, Xcode Command Line Tools (the Swift toolchain), and Python 3. Build with Xcode 26 or newer Command Line Tools for the native macOS 26 control design; the minimum runtime remains macOS 14. The first build downloads a checksum-pinned Sparkle binary framework through SwiftPM for in-app updates.

```sh
git clone https://github.com/yingyanzhitong/pasto.git
cd pasto
bash replica/scripts/build-app.sh
open replica/dist/Pasto.app
```

By default, the build creates a Universal app with Intel and Apple silicon architectures. Use `bash replica/scripts/build-app.sh debug native` to build a debug app for the current Mac only. The script creates `replica/dist/Pasto.app` with resources, a login helper, and the MCP executable, and checks local signatures.

Build one Universal DMG for both Apple silicon and Intel:

```sh
npm run build:dmg
```

This runs the release script's `release-ci.py package` command, builds both architectures, and combines them into one Universal DMG. To package an existing native-architecture app as a DMG:

```sh
bash replica/scripts/build-dmg.sh replica/dist/Pasto.app replica/dist/Pasto.dmg
```

DMG creation refuses to overwrite an existing destination file.

Compile for the current Mac without packaging an app:

```sh
swift build --package-path replica -c release
```

More development information is available in [replica/README.md](replica/README.md) and the [testing scope](replica/TESTING.md), both in Chinese.

## Automated builds and releases

Change `version` in the root `package.json` and push to `main` to trigger a GitHub Actions build and release when the version changes. You can also push a matching `v<version>` tag or run the workflow manually in Actions.

The workflow keeps a native Intel build check, then validates the Universal package's version, both architectures in all three executables, and signatures. Stable releases publish four assets, including `Pasto-<version>-macos-universal.dmg`, `SHA256SUMS.txt`, `release-manifest.json`, and the signed `appcast.xml` feed. Stable publishing requires the `PASTO_UPDATE_PRIVATE_KEY` Actions Secret. See [in-app updates](docs/APP_UPDATES.md) (Chinese). The Release becomes public only after upload verification succeeds. Versions ending in `-dev.N` are prereleases; stable releases are marked as latest. A version does not overwrite artifacts from another commit, and failed runs do not publish a stable Release.

The `Source code (zip)` and `Source code (tar.gz)` links on a Release page are generated by GitHub for the tag. They are not installers or additional assets uploaded by this workflow.

After a stable Release is published successfully, Actions reads the latest uploaded Universal DMG, updates both READMEs and the website download buttons and version labels, then deploys GitHub Pages. Failed builds and prereleases do not replace the stable download.

See the [release workflow](.github/workflows/release.yml). A successful build and release does not imply successful functional regression testing.

## Project origins and verification limits

Pasto is independently rewritten using **Paste 6.6.6** static reverse-engineering evidence from REA / Ghidra. Decompiled pseudocode is not a directly buildable original Swift project. This project is not affiliated with or endorsed by the original vendor, and does not modify the original app or its licensing.

The existing original machine-code analysis and address evidence are from **arm64**. Providing one Universal DMG with both architectures does not mean the original x86_64 app has been decompiled or that all features have passed regression testing on Intel and Apple silicon.

See the [reverse-engineering notes](docs/REVERSE_ENGINEERING.md) for the research process and the [consolidated feature audit](reports/replica/fast-coverage-audit.md) for current evidence and remaining differences; both are in Chinese. Binary address counts, exported pseudocode counts, and registered implementation counts cannot be converted into a product completion percentage. A successful build, installation, or individual action also does not constitute full interaction verification.

## Open-source license

The independently written implementation, tools, documentation, and newly created Pasto icon are open source under the [MIT License](LICENSE). **This license does not cover decompiled output from the original app, recovered assembly, original localization resources, or other original materials.** See [NOTICE.md](NOTICE.md) for the scope and rights applicable to each part.
