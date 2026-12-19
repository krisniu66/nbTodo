<div align="center">

<h1>nbTodo</h1>

<p><strong>A minimalist, zero-dependency, iOS-styled floating todo widget for Windows</strong></p>

<p><strong>English</strong> · <a href="README_zh.md">简体中文</a></p>

<p>
  <img src="https://img.shields.io/badge/Platform-Windows%2010%20%2F%2011-007AFF?style=flat-square" alt="Platform" />
  <img src="https://img.shields.io/badge/Tech-WPF%20%2F%20.NET%204.x-5856D6?style=flat-square" alt="Tech" />
  <img src="https://img.shields.io/badge/Size-~270%20KB%20Single%20EXE-34C759?style=flat-square" alt="Size" />
  <img src="https://img.shields.io/badge/i18n-EN%20%7C%20%E4%B8%AD%E6%96%87-AF52DE?style=flat-square" alt="Bilingual EN/ZH" />
  <img src="https://img.shields.io/badge/Dependencies-Zero-FF9500?style=flat-square" alt="Zero Dependencies" />
  <a href="LICENSE">
    <img src="https://img.shields.io/badge/License-MIT-00C7BE?style=flat-square" alt="MIT License" />
  </a>
  <a href="https://github.com/krisniu66/nbTodo/issues">
    <img src="https://img.shields.io/badge/Feedback-Issues%20Welcome-FF2D55?style=flat-square" alt="Issues Welcome" />
  </a>
</p>

<p>
  <a href="#-screenshots">Screenshots</a> ·
  <a href="#-features">Features</a> ·
  <a href="#-shortcuts">Shortcuts</a> ·
  <a href="#-quick-start--build">Build from Source</a> ·
  <a href="#-feedback--contributing">Feedback &amp; Contributing</a>
</p>

</div>

---

## ✨ Why nbTodo?

Most desktop todo apps are either 200 MB Electron wrappers packed with ads and logins, or they lock away creation/completion dates so you can't adjust them when backlogging work. Spreadsheets give you full control over dates and filtering, but automating checkmarks and static timestamps in Excel quickly turns messy.

**nbTodo** is built to stay out of your way: a **~270 KB single-file native Windows app** compiled directly with Windows' built-in `.NET Framework 4.x` WPF compiler. No installer, no account, no third-party dependencies — just a clean iOS-inspired floating todo list with live English/Chinese switching, local JSON storage, and one-click Excel-friendly CSV export.

---

## 🖼 Screenshots

<table>
  <tr>
    <td align="center" width="50%">
      <img src="docs/screenshots/full-dark.png" alt="Full Mode - Dark" width="100%" /><br />
      <sub><b>Full Mode (Dark)</b> · Excel-style interactive column headers &amp; project groups</sub>
    </td>
    <td align="center" width="50%">
      <img src="docs/screenshots/full-light.png" alt="Full Mode - Light" width="100%" /><br />
      <sub><b>Full Mode (Light)</b> · iOS inset grouped cards &amp; circular checkboxes</sub>
    </td>
  </tr>
  <tr>
    <td align="center" width="50%">
      <img src="docs/screenshots/compact-dark.png" alt="Compact Floating Mode" width="66%" /><br />
      <sub><b>Compact Floating Widget</b> · Hidden from taskbar, collapsible groups &amp; anti-misclick lock</sub>
    </td>
    <td align="center" width="50%">
      <img src="docs/screenshots/settings-dark.png" alt="iOS-Styled Settings" width="100%" /><br />
      <sub><b>iOS-Styled Settings</b> · Follow system theme, live EN/中文 toggle, color presets &amp; start with Windows</sub>
    </td>
  </tr>
</table>

---

## 🚀 Features

### 1. Dual Modes with Flicker-Free Switching
* **Compact Mode (Floating Widget)**:
  * Automatically hides its Windows taskbar button so it lives purely as a calm desktop widget;
  * Minimal 4-icon header (`Expand to Full` / `Lock` / `Always on Top` / `Collapse`) with zero footer clutter;
  * Shows **unfinished tasks only**, grouped into collapsible project cards; checking a task records today's completion date and smoothly hides it (with a 4-second Undo bar);
  * **One-click Lock (`🔓 / 🔒`)**: prevents accidental dragging, resizing, or clicking checkboxes while keeping mouse-wheel scrolling active.
* **Full Mode (Management View)**:
  * Atomic Win32 `SetWindowPos` moves and resizes in a single frame for flicker-free switching;
  * Remembers independent window positions and dimensions for Compact and Full modes, with smooth 8-edge resizing.

### 2. Excel-Style Column Header Filtering & Sorting
* **Status Column (`○ ⌄`)**: filter by All / Unfinished / Completed right from the checkbox header;
* **Project Column (`Project / Task ⌄`)**: filter by project with color indicators and live counts;
* **Date Columns (`Created ↑` / `Completed`)**: click to toggle sorting by created or completed date (chronological earliest-first by default; completed tasks stay in place rather than jumping to the bottom);
* Inline search bar and circular `+` modal trigger (`Ctrl + N`) integrated cleanly into the top bar, plus a one-click filter reset when any filter is active.

### 3. Automatic & Editable Dates
* Automatically records creation date on add and completion date on check (clears on uncheck);
* Click any date to open a custom iOS-style circular calendar popover with `Today` / `Yesterday` / `Clear` shortcuts and direct `YYYY-MM-DD` manual input;
* Double-click any task title (or click `✎`) to edit title, project, and both dates in one sheet.

### 4. Apple HIG Visual Polish, Bilingual UI & System Integration (`⚙`)
* **Appearance**: `Light`, `Dark`, or `Auto` (automatically follows Windows Dark/Light mode in real time);
* **Color Customization**: 7 iOS system accent colors and 6 adaptive window background tints;
* **Bilingual UI (`EN` | `中文`)**: defaults to English with live switching between English and Simplified Chinese directly in Settings (including system tray menu and CSV headers) — no restart needed;
* **System Options**: Start with Windows (`HKCU\...\Run`, no admin rights needed), customizable Close (`×`) behavior (`Minimize to Taskbar` / `Hide to Tray` / `Exit`), 45%–100% opacity slider, and single-instance wake support.

### 5. Local-First Storage & Excel Compatibility
* Saved atomically to `todos.json` right next to `nbTodo.exe` (human-readable UTF-8 with automatic `.bak` backup);
* One-click UTF-8 BOM `.csv` export that opens cleanly in Microsoft Excel and WPS without garbled characters.

---

## ⌨️ Shortcuts

| Action | Effect |
| :--- | :--- |
| `Ctrl + N` | Open the Add Task sheet in Full Mode |
| Double-click title bar | Collapse window to a slim title strip / expand |
| Double-click a task | Open the Edit Task sheet |
| Click any date | Open calendar popover to edit or clear date |
| Click column headers | Filter by status/project or toggle date sorting |
| Click `🔓 / 🔒` in Compact Mode | Toggle anti-misclick lock |
| `Esc` | Dismiss active calendar, edit sheet, or settings |

---

## 🛠 Quick Start & Build

**No Visual Studio, no .NET SDK, and no NuGet packages required.**

On Windows 10 / 11, clone the repository and build the standalone executable in one second using the built-in .NET compiler:

```powershell
git clone https://github.com/krisniu66/nbTodo.git
cd nbTodo
powershell -ExecutionPolicy Bypass -File .\src\build.ps1
```

This generates the multi-resolution app icon and outputs `nbTodo.exe` in the project root. Double-click `nbTodo.exe` to run — `todos.json` will be created automatically in the same folder.

<details>
<summary>📂 Project Structure (5 pure C# source files)</summary>

```text
nbTodo/
├── src/
│   ├── Program.cs          # Entry point & single-instance wake handling
│   ├── L10n.cs             # Lightweight built-in English / Simplified Chinese localization
│   ├── Models.cs           # Data models, atomic JSON store, CSV export & Windows startup helper
│   ├── ThemeManager.cs     # iOS HIG palettes, live system theme detection & custom WPF styles
│   ├── MainWindow.cs       # Dual-mode window, Excel-style column filters, calendar & Settings sheet
│   ├── app.manifest        # High-DPI awareness manifest
│   └── build.ps1           # Generates multi-res icon and compiles single-file nbTodo.exe via csc.exe
├── docs/screenshots/       # Showcase screenshots
├── .github/ISSUE_TEMPLATE/ # Issue templates
├── LICENSE                 # MIT License
├── README.md               # English documentation
└── README_zh.md            # Simplified Chinese documentation
```

</details>

---

## 💬 Feedback & Contributing

**nbTodo is actively refined around real daily desktop workflows — your feedback genuinely shapes it!**

* 🐛 **Found a bug or DPI/multi-monitor quirk?** → [Open a Bug Report](https://github.com/krisniu66/nbTodo/issues/new?template=bug_report.md)
* 💡 **Have an idea or UI nitpick?** → [Share a Suggestion](https://github.com/krisniu66/nbTodo/issues/new?template=feature_request.md) — even a tiny layout tweak or UX thought is welcome!
* 🔧 **Want to contribute code?** The entire codebase is 5 dependency-free C# files that rebuild in 1 second with `.\src\build.ps1`. Forks and Pull Requests are always welcome.

If **nbTodo** keeps your desktop a little calmer, consider giving it a **⭐ Star**!
