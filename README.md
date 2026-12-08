# Color Identifier

A small Windows tray app for people with color blindness. It can:

- **Name any color on screen.** Point at it and the name appears next to the cursor.
- **Mark the colors of a chart with symbols.** Every series in a chart (bars, lines, pie slices) gets a shape, and its legend entry gets the same shape, so you can match a series to its legend without telling colors apart.

It works on anything on screen (Excel, PowerPoint, PDFs, web pages) because it reads pixels, not files. The interface is available in **Thai** and **English**.

![Symbols on a chart, with the legend box on the right](docs/images/symbols-on-chart.png)

---

## Download

Get the latest version from the **[Releases page](../../releases/latest)**. Download one file and double-click it:

| File | Size | Use it if… |
|---|---|---|
| **ColorIdentifier-standalone.exe** | ~70 MB | You just want it to work. Nothing else to install. |
| **ColorIdentifier.exe** | ~0.3 MB | You already have the [.NET 8 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/8.0) (x64). |

Requires Windows 10 (version 2004 or later) or Windows 11, 64-bit. Put the file somewhere permanent (for example `Documents\ColorIdentifier`) before turning on **Start with Windows**.

## Build from source

You need the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0).

```powershell
git clone https://github.com/KeetaGm/color-identifier.git
cd color-identifier
dotnet publish src/ColorIdentifier.App -c Release -o publish
.\publish\ColorIdentifier.exe
```

The result is a single file, `publish\ColorIdentifier.exe` (about 300 KB), which needs the .NET 8 Desktop Runtime.

New releases are built by GitHub Actions: pushing a tag such as `v1.1.0` runs the tests, builds both downloads and creates the release.

## Running it

When it starts, no window opens. The app lives in the **notification area** (system tray) next to the clock as a three-color circle icon. If you don't see it, click the **^** arrow. Only one copy runs at a time.

> **Note:** the exe is not code-signed. With **Smart App Control** turned on, Windows may refuse to run it, or refuse to load freshly built test DLLs. SmartScreen may also warn the first time it runs.

## Keyboard shortcuts

All four shortcuts work from any program and can be changed in Settings.

| Shortcut | Action |
|---|---|
| `Ctrl+Alt+C` | Identify a color |
| `Ctrl+Alt+S` | Mark a chart with symbols. Press again to clear the symbols. |
| `Ctrl+Alt+L` | Show or hide the symbol panel |
| `Ctrl+Alt+P` | Capture the marked chart with its symbols |

Everything is also in the tray icon's **right-click menu**. Double-clicking the icon identifies a color.

---

## Identify a color

![The live color card next to the cursor](docs/images/identify-color.png)

1. Press `Ctrl+Alt+C`. The screen freezes and a card follows the cursor, showing:
   - a magnifier, with the exact pixel framed in the middle
   - a swatch of the color under the cursor
   - the color's name, updated as you move
2. **Click** to copy the name to the clipboard. A small popup confirms it ("Copied") and disappears after 3 seconds.
3. **Esc** or **right-click** closes the picker without copying.

### How detailed the name is

Choose the detail level in Settings:

| Level | Example | What it is |
|---|---|---|
| 1 | `Red` | One of 12 basic colors: Red, Orange, Yellow, Green, Light blue, Blue, Purple, Pink, Brown, Gray, Black, White |
| 2 | `Indian Red` | The nearest of the ~140 standard web (CSS) color names |
| 3 | `Indian Red #CD5C5C` | Level 2 plus the exact hex code |

Colors are compared the way people see them (CIELAB / CIEDE2000), not by raw RGB values.

Levels 2 and 3 always stay in the same color family as level 1, so an orange is never given a name like "Chocolate" or "Sandy Brown". The one exception: a color that *is* exactly a standard web color keeps that color's own name.

---

## Mark a chart with symbols

1. Press `Ctrl+Alt+S` and **drag a box around the chart**. Esc cancels.
2. Every colored area or line inside the box gets a symbol. A **legend box** next to your selection lists each symbol with its color name.

How the symbols work:

- **Each basic color has its own shape**, for example Blue = ● and Orange = ◆. You can change the shapes in Settings. The same color always gets the same shape, in every chart.
- **Several shades of one color** are told apart from dark to light:

  | Shade | Example | Legend label |
  |---|---|---|
  | Darkest | ● filled | "Blue" |
  | Second | ○ outlined | "Blue shade 2" |
  | Third and on | ○ with a small number | "Blue shade 3", … |

- **Where symbols go:**
  - Bars, pie slices and legend swatches get one symbol in their middle.
  - Lines get a symbol every so often along the line.
  - Legend line samples get one each.
- **What is ignored:** background, text, gridlines, axes, chart borders, anti-aliasing fringes, and the glow or soft shadow around a line.
- **Too many colors:** if the box contains something like a photo, you get a message ("Too many colors in this area") instead of hundreds of symbols. Drag a tighter box around the chart.

The symbols sit on top of the screen without getting in the way. Clicks go straight through them to the program underneath.

They disappear by themselves when the content under them changes, for example when you scroll or switch windows, so they are never left pointing at the wrong thing. You can also clear them with **Esc**, with `Ctrl+Alt+S` again, or with **Clear symbols** in the tray menu.

### Remove unwanted symbols

Sometimes a symbol lands on something that isn't data, such as the gray field buttons of a PivotChart. Under the legend box there are two buttons:

- **Capture with symbols**: see the next section.
- **Remove symbols…**: turns on remove mode.

In remove mode (the button turns red and reads **Done**):

- **Click a symbol** to remove just that one.
- **Click a row in the legend box** to remove that color everywhere.
- Press **Done** or **Esc** to leave remove mode.

When the last symbol of a color is removed, its legend row disappears too.

### Capture with symbols

Ordinary screenshot tools **cannot see the symbols**. This is on purpose: it is how the app notices when the content under the symbols changes.

To save what you see, press **Capture with symbols**, `Ctrl+Alt+P`, or the same item in the tray menu. The app then:

- saves a PNG of the marked area with its symbols and legend to `Pictures\ColorIdentifier\`
- copies the image to the clipboard, ready to paste into a document or chat

Click the notification to open the image.

---

## Symbol panel

![The floating symbol panel](docs/images/symbol-panel.png)

`Ctrl+Alt+L` shows a small floating panel that lists every color with its filled and outlined symbol. It's handy as a permanent key.

- Drag it by its title bar to move it.
- Use the **–**/**+** button to collapse or expand it.

The app remembers its position and whether it was open.

---

## Settings

![The settings window](docs/images/settings.png)

Open Settings from the tray icon: **right-click → Settings…**. Changes apply as soon as you press **Save**.

| Section | What you can change |
|---|---|
| **Language** | Thai or English. The window switches language right away and keeps your other edits. |
| **Shortcuts** | Click a box and press a new key combination. Backspace clears it. Each shortcut needs Ctrl, Alt or Win, and shortcuts can't repeat. |
| **Color name detail** | Level 1, 2 or 3 (see above) |
| **Symbol panel** | Panel opacity |
| **Startup** | **Start with Windows.** Starts the app when you sign in. This adds the app to your own user's start-up list (`HKCU\…\Run`), with no admin rights needed. If you move the exe, tick it again from the new location. |
| **Symbol for each color** | One of 12 shapes per basic color, or "No symbol". Two colors can't share a shape. Black and White have no symbol by default. |

**Restore defaults** resets everything except the language and "Start with Windows".

Settings are stored in `%AppData%\ColorIdentifier\settings.json`. If the file is missing or damaged, the app falls back to the defaults for the broken parts instead of failing to start. If a shortcut is already taken by another program, the app tells you and opens Settings so you can choose another.

---

## Tips and limitations

- The app reads what is on screen. A chart that is partly hidden, very small or zoomed far out may get fewer symbols.
- Analysis judges the background from the edges of the box you drag, so leave a little background around the chart.
- Gradient fills can be split into a few shades. Use **Remove symbols…** to tidy up.
- Very large boxes, such as a whole 4K screen, can take about half a second to analyze.
- Multiple monitors and mixed display scaling (100%, 125%, 150%, …) are supported.

## Project layout

```
src/ColorIdentifier.Core    Color math, naming, chart analysis, settings, texts (no UI; unit-tested)
src/ColorIdentifier.App     WinForms tray app: shortcuts, screen capture, overlays, settings window
tests/ColorIdentifier.Core.Tests   xUnit tests
docs/superpowers            Design and implementation plan
```

Run the tests with:

```powershell
dotnet test
```

## License

[MIT](LICENSE) © 2026 KeetaGm. You may use, copy, modify and distribute this software, including commercially, as long as the copyright notice and license text are kept.
