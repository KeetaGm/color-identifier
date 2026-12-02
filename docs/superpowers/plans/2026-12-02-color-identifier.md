# Color Identifier Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** โปรแกรม Windows ที่ทำงานในถาดระบบ ช่วยคนตาบอดสีด้วย 3 อย่าง: กดคีย์ลัดแล้วคลิกเพื่อดูชื่อสี, ลากกรอบรอบกราฟเพื่อแปะสัญลักษณ์บนแต่ละสี และแผงลอยแสดงคู่สีกับสัญลักษณ์

**Architecture:** แยกเป็นสองชั้น ชั้นแรกคือ `ColorIdentifier.Core` (net8.0, ไม่มี UI) เก็บคณิตศาสตร์สี การตั้งชื่อสี การตั้งค่า และการวิเคราะห์ภาพทั้งหมด ซึ่งทดสอบด้วย xUnit ได้ ชั้นที่สองคือ `ColorIdentifier.App` (net8.0-windows, WinForms) ดูแลถาดระบบ คีย์ลัด การจับภาพจอ และหน้าต่าง overlay โดยเรียกใช้ Core เท่านั้น

**Tech Stack:** .NET 8 SDK, C# 12, WinForms, xUnit, System.Text.Json, Win32 P/Invoke (`RegisterHotKey`, `SetWindowDisplayAffinity`, `UpdateLayeredWindow`, `SetWindowsHookEx(WH_KEYBOARD_LL)`)

**Spec:** `docs/superpowers/specs/2026-12-02-color-identifier-design.md`

## Global Constraints

- **แพลตฟอร์ม:** Windows 10 (2004 ขึ้นไป) / 11, .NET 8, WinForms
- **DPI:** ใช้ `<ApplicationHighDpiMode>PerMonitorV2</ApplicationHighDpiMode>` ทุกพิกัดใน App เป็นพิกเซลจริงของ virtual screen ซึ่งอาจติดลบได้เมื่อมีจออยู่ทางซ้ายหรือด้านบน
- **ไฟล์ตั้งค่า:** `%AppData%\ColorIdentifier\settings.json`
- **คีย์ลัดเริ่มต้น:** ดูสี `Ctrl+Alt+C`, แปะสัญลักษณ์ `Ctrl+Alt+S`, เปิด/ปิดแผง `Ctrl+Alt+L`
- **ชื่อสีพื้นฐาน** (ตามลำดับ enum): แดง ส้ม เหลือง เขียว ฟ้า น้ำเงิน ม่วง ชมพู น้ำตาล เทา ดำ ขาว
- **ข้อความแต่ละระดับ:**
  - ระดับ 1 → `"สี" + ชื่อไทย` เช่น `สีแดง`
  - ระดับ 2 → ชื่อ CSS แบบเว้นวรรค Title Case เช่น `Indian Red`
  - ระดับ 3 → `Indian Red #CD5C5C` (hex ตัวพิมพ์ใหญ่)
- **สัญลักษณ์เริ่มต้น:** แดง=Square, เขียว=Triangle, น้ำเงิน=Circle, ฟ้า=TriangleDown, ส้ม=Diamond, เหลือง=Star, ม่วง=Hexagon, ชมพู=Heart, น้ำตาล=Pentagon, เทา=Plus, ดำ=ไม่แปะ, ขาว=ไม่แปะ
- **รูปทรงทั้ง 12 แบบ:** Square, Triangle, Circle, Diamond, Star, Plus, Cross, Heart, Pentagon, Hexagon, TriangleDown, Crescent
- **สีเฉดเดียวกัน:** เรียงจากเข้มไปอ่อน (L* น้อย → มาก) เฉดที่ 1 = ทึบ, เฉดที่ 2 = โปร่ง, เฉดที่ 3 ขึ้นไป = โปร่งมีตัวเลข (3, 4, …)
- **หน้าตาสัญลักษณ์:** วาดสีดำมีขอบขาว
- **เวลา:** ป๊อปอัปหายเองใน 3 วินาที ตรวจการเปลี่ยนแปลงของภาพทุก 500 ms
- **overlay:** มีกรอบสัญลักษณ์ได้ทีละกรอบ ทุก overlay ไม่ติดไปในภาพที่จับ (`WDA_EXCLUDEFROMCAPTURE = 0x11`)
- **รูปแบบไฟล์ปล่อย:** exe ไฟล์เดียวแบบ framework-dependent (`win-x64`) เครื่องที่ใช้ต้องมี .NET 8 Desktop Runtime

## Review Focus

1. **ตัวอักษรสีเทาและเส้นตาราง:** ตัวอักษรของ Excel (`#595959`) และเส้นตาราง/แกน/กรอบหนา 1 px (`#D9D9D9`) ต้องไม่ได้สัญลักษณ์ ทั้งที่ DPI 100% และ 150% → ทดสอบใน Task 6
2. **หลายจอและพิกัดติดลบ:** จุดที่คลิกบนจอที่อยู่ทางซ้ายของจอหลัก (พิกัดติดลบ) ต้องอ่านสีจากพิกเซลที่ถูกต้อง → `CoordinateMap` ทดสอบใน Task 5 และทดสอบด้วยมือใน Task 7
3. **ไฟล์ตั้งค่าเสียหาย:** ไฟล์หาย ไฟล์ JSON พัง หรือมีค่า enum ที่ไม่รู้จัก → ใช้ค่าเริ่มต้นเฉพาะส่วนที่เสีย โดยไม่ crash → ทดสอบใน Task 4
4. **คีย์ลัดชนกัน:** คีย์ลัดชนกับโปรแกรมอื่น หรือผู้ใช้ตั้งคีย์ลัดของโปรแกรมเองซ้ำกัน → ต้องแจ้งเตือนและโปรแกรมทำงานต่อได้ → `Validate` ทดสอบใน Task 4 และตรวจด้วยมือใน Task 7
5. **กรอบที่ไม่มีอะไรให้แปะ:** ลากกรอบเล็กมาก หรือกรอบที่มีแต่พื้นหลัง → ไม่ crash แต่แสดงข้อความ `ไม่พบสีที่ต้องแปะในกรอบนี้` → ทดสอบใน Task 6 และ Task 8

---

## File Structure

```
ColorIdentifier.sln
src/ColorIdentifier.Core/
  Colors/Rgb.cs, Lab.cs, ColorSpace.cs, DeltaE.cs
  Naming/BasicColor.cs, BasicPalette.cs, CssPalette.cs, DetailLevel.cs, ColorNamer.cs
  Symbols/SymbolShape.cs, SymbolMark.cs
  Settings/Hotkey.cs, AppSettings.cs, SettingsStore.cs
  Analysis/Geometry.cs (PointI, RectI, CoordinateMap), PixelImage.cs, AnalyzerOptions.cs,
           ColorClusterer.cs, RegionFinder.cs, SymbolAssigner.cs, SymbolPlacer.cs,
           ChartAnalyzer.cs, ChangeDetector.cs, LegendLayout.cs
src/ColorIdentifier.App/
  Program.cs, TrayApp.cs, app.manifest
  Native/NativeMethods.cs, LayeredWindow.cs, EscKeyWatcher.cs
  HotkeyManager.cs
  Capture/ScreenCapture.cs
  Picking/CaptureOverlayForm.cs, ColorPopupForm.cs
  Symbols/SymbolRenderer.cs, SymbolOverlayForm.cs
  KeyPanel/KeyPanelForm.cs
  SettingsUi/SettingsForm.cs
tests/ColorIdentifier.Core.Tests/
  ColorSpaceTests.cs, ColorNamerTests.cs, SettingsTests.cs,
  AnalysisPartsTests.cs, ChartAnalyzerTests.cs, TestImage.cs
```

---

### Task 1: ติดตั้งเครื่องมือและสร้างโครงโปรเจกต์ + `Rgb`

**Files:**
- Create: `ColorIdentifier.sln`, `.gitignore`, ทั้ง 3 โปรเจกต์ตามโครงด้านบน, `src/ColorIdentifier.Core/Colors/Rgb.cs`
- Test: `tests/ColorIdentifier.Core.Tests/ColorSpaceTests.cs`

**Interfaces:**
- Produces: `public readonly record struct Rgb(byte R, byte G, byte B)` มีเมธอด `string ToHex()` (คืน `#RRGGBB` ตัวพิมพ์ใหญ่) และ `static Rgb FromHex(string hex)` (รับทั้งแบบมีและไม่มี `#` ไม่สนตัวพิมพ์ ถ้ารูปแบบผิดโยน `FormatException`)

- [ ] **Step 1:** ติดตั้ง SDK: `winget install Microsoft.DotNet.SDK.8` แล้วเปิดเชลล์ใหม่ รัน `dotnet --list-sdks` ต้องเห็น `8.0.x`
- [ ] **Step 2:** รัน `git init` แล้วสร้างโครงโปรเจกต์:
  - `dotnet new sln -n ColorIdentifier`
  - `dotnet new classlib -n ColorIdentifier.Core -o src/ColorIdentifier.Core -f net8.0`
  - `dotnet new winforms -n ColorIdentifier.App -o src/ColorIdentifier.App -f net8.0`
  - `dotnet new xunit -n ColorIdentifier.Core.Tests -o tests/ColorIdentifier.Core.Tests -f net8.0`
  - เพิ่มทั้งสามโปรเจกต์เข้า sln และเพิ่ม reference: App→Core, Tests→Core
  - `dotnet new gitignore`
  - ใน csproj ของ App ตั้ง `<ApplicationHighDpiMode>PerMonitorV2</ApplicationHighDpiMode>`, `<Nullable>enable</Nullable>`, `<AssemblyName>ColorIdentifier</AssemblyName>`
  - ลบไฟล์ตัวอย่าง `Class1.cs`, `UnitTest1.cs`, `Form1*`
- [ ] **Step 3: เขียนเทสต์ที่ยังไม่ผ่าน**

```csharp
[Fact] public void Hex_roundtrip()
{
    Assert.Equal("#CD5C5C", new Rgb(205, 92, 92).ToHex());
    Assert.Equal(new Rgb(205, 92, 92), Rgb.FromHex("cd5c5c"));
    Assert.Equal(new Rgb(205, 92, 92), Rgb.FromHex("#CD5C5C"));
    Assert.Throws<FormatException>(() => Rgb.FromHex("#12"));
}
```

- [ ] **Step 4:** รัน `dotnet test` → ต้อง FAIL (ยังไม่มี `Rgb`)
- [ ] **Step 5:** สร้าง `Rgb` ตาม Interfaces
- [ ] **Step 6:** รัน `dotnet test` → ต้อง PASS และ `dotnet build` ต้องได้ 0 errors
- [ ] **Step 7:** Commit: `chore: scaffold solution and add Rgb`

---

### Task 2: แปลงสีเป็น CIELAB และคำนวณ CIEDE2000

**Files:**
- Create: `src/ColorIdentifier.Core/Colors/Lab.cs`, `ColorSpace.cs`, `DeltaE.cs`
- Test: `tests/ColorIdentifier.Core.Tests/ColorSpaceTests.cs`

**Interfaces:**
- Consumes: `Rgb`
- Produces:
  - `public readonly record struct Lab(double L, double A, double B)`
  - `public static class ColorSpace { public static Lab ToLab(Rgb c); }` (sRGB, D65)
  - `public static class DeltaE { public static double Ciede2000(Lab x, Lab y); }` (kL = kC = kH = 1)

- [ ] **Step 1: เขียนเทสต์ที่ยังไม่ผ่าน**

```csharp
[Theory]
[InlineData(255,255,255, 100.0, 0.0, 0.0)]
[InlineData(255,0,0, 53.24, 80.09, 67.20)]
[InlineData(0,0,0, 0.0, 0.0, 0.0)]
public void ToLab_matches_reference(byte r, byte g, byte b, double l, double a, double bb)
{
    var lab = ColorSpace.ToLab(new Rgb(r, g, b));
    Assert.Equal(l, lab.L, 1); Assert.Equal(a, lab.A, 1); Assert.Equal(bb, lab.B, 1);
}

// ค่าอ้างอิงจาก Sharma, Wu, Dalal (2005)
[Theory]
[InlineData(50, 2.6772, -79.7751, 50, 0, -82.7485, 2.0425)]
[InlineData(50, 2.8361, -74.0200, 50, 0, -82.7485, 3.4412)]
[InlineData(50, 0, 0, 50, -1, 2, 2.3669)]
[InlineData(50, 2.5, 0, 73, 25, -18, 27.1492)]
[InlineData(60.2574, -34.0099, 36.2677, 60.4626, -34.1751, 39.4387, 1.2644)]
public void Ciede2000_matches_sharma(double l1,double a1,double b1,double l2,double a2,double b2,double expected)
    => Assert.Equal(expected, DeltaE.Ciede2000(new Lab(l1,a1,b1), new Lab(l2,a2,b2)), 4);
```

- [ ] **Step 2:** รัน `dotnet test` → FAIL
- [ ] **Step 3:** ทำ `ToLab`: linearize sRGB → XYZ (D65) → Lab ส่วน `Ciede2000` ทำตามสูตรในเปเปอร์ของ Sharma (ระวังกรณีมุม hue และ C = 0)
- [ ] **Step 4:** รัน `dotnet test` → PASS
- [ ] **Step 5:** Commit: `feat(core): add CIELAB conversion and CIEDE2000`

---

### Task 3: ตั้งชื่อสี 3 ระดับ

**Files:**
- Create: `src/ColorIdentifier.Core/Naming/BasicColor.cs`, `BasicPalette.cs`, `CssPalette.cs`, `DetailLevel.cs`, `ColorNamer.cs`
- Test: `tests/ColorIdentifier.Core.Tests/ColorNamerTests.cs`

**Interfaces:**
- Consumes: `Rgb`, `ColorSpace.ToLab`, `DeltaE.Ciede2000`
- Produces:
  - `public enum BasicColor { Red, Orange, Yellow, Green, LightBlue, Blue, Purple, Pink, Brown, Gray, Black, White }`
  - `public static class BasicColorNames { public static string Thai(this BasicColor c); }` คืนชื่อไทยตาม Global Constraints
  - `public enum DetailLevel { Basic = 1, Named = 2, NamedWithHex = 3 }`
  - `public static class ColorNamer`
    - `BasicColor Basic(Rgb c)`
    - `string CssName(Rgb c)`
    - `string Describe(Rgb c, DetailLevel level)`

- [ ] **Step 1: เขียนเทสต์ที่ยังไม่ผ่าน**

```csharp
[Theory]
// สีธีม Office เริ่มต้นของ Excel (เกณฑ์ใน spec ข้อ 7.2)
[InlineData("#4472C4", BasicColor.Blue)]   [InlineData("#ED7D31", BasicColor.Orange)]
[InlineData("#A5A5A5", BasicColor.Gray)]   [InlineData("#FFC000", BasicColor.Yellow)]
[InlineData("#5B9BD5", BasicColor.LightBlue)] [InlineData("#70AD47", BasicColor.Green)]
// สีหลักชัด ๆ
[InlineData("#FF0000", BasicColor.Red)]    [InlineData("#8B0000", BasicColor.Red)]
[InlineData("#00FF00", BasicColor.Green)]  [InlineData("#006400", BasicColor.Green)]
[InlineData("#0000FF", BasicColor.Blue)]   [InlineData("#00008B", BasicColor.Blue)]
[InlineData("#FFFF00", BasicColor.Yellow)] [InlineData("#FFA500", BasicColor.Orange)]
[InlineData("#800080", BasicColor.Purple)] [InlineData("#FFC0CB", BasicColor.Pink)]
[InlineData("#FF69B4", BasicColor.Pink)]   [InlineData("#8B4513", BasicColor.Brown)]
[InlineData("#808080", BasicColor.Gray)]   [InlineData("#87CEEB", BasicColor.LightBlue)]
[InlineData("#000000", BasicColor.Black)]  [InlineData("#FFFFFF", BasicColor.White)]
public void Basic_names(string hex, BasicColor expected)
    => Assert.Equal(expected, ColorNamer.Basic(Rgb.FromHex(hex)));

[Fact] public void Describe_levels()
{
    var c = Rgb.FromHex("#CD5C5C");
    Assert.Equal("สีแดง", ColorNamer.Describe(c, DetailLevel.Basic));
    Assert.Equal("Indian Red", ColorNamer.Describe(c, DetailLevel.Named));
    Assert.Equal("Indian Red #CD5C5C", ColorNamer.Describe(c, DetailLevel.NamedWithHex));
}

[Fact] public void Css_nearest_and_dedup()
{
    Assert.Equal("Indian Red", ColorNamer.CssName(Rgb.FromHex("#CD5C5D")));
    Assert.Equal("Magenta", ColorNamer.CssName(Rgb.FromHex("#FF00FF")));
    Assert.Equal("Cyan", ColorNamer.CssName(Rgb.FromHex("#00FFFF")));
    Assert.Equal("Light Goldenrod Yellow", ColorNamer.CssName(Rgb.FromHex("#FAFAD2")));
}

[Fact] public void Thai_names()
    => Assert.Equal("แดง ส้ม เหลือง เขียว ฟ้า น้ำเงิน ม่วง ชมพู น้ำตาล เทา ดำ ขาว",
        string.Join(" ", Enum.GetValues<BasicColor>().Select(b => b.Thai())));
```

- [ ] **Step 2:** รัน `dotnet test` → FAIL
- [ ] **Step 3:** สร้าง `CssPalette` จากชื่อสีมาตรฐาน CSS ทั้งหมด (CSS Color Module Level 4) เก็บเป็นชื่อแบบเว้นวรรค Title Case
  - คู่ที่ค่าสีซ้ำกันให้เก็บไว้ชื่อเดียว: เก็บ `Cyan` (ไม่เก็บ Aqua), `Magenta` (ไม่เก็บ Fuchsia) และชื่อแบบ `Gray` (ไม่เก็บแบบ `Grey`)
- [ ] **Step 4:** สร้าง `BasicPalette` ให้แต่ละสีมีจุดอ้างอิงหลายจุด (อ่อน/กลาง/เข้ม) แล้วปรับค่าจนเทสต์ใน Step 1 ผ่านทั้งหมด
- [ ] **Step 5:** สร้าง `ColorNamer` ให้เลือกจุดอ้างอิงที่ CIEDE2000 น้อยที่สุด และ cache ค่า Lab ของตารางไว้ใน static field
- [ ] **Step 6:** รัน `dotnet test` → PASS
- [ ] **Step 7:** Commit: `feat(core): name colors at three detail levels`

---

### Task 4: คีย์ลัด การตั้งค่า และการบันทึก

**Files:**
- Create: `src/ColorIdentifier.Core/Symbols/SymbolShape.cs`, `SymbolMark.cs`, `src/ColorIdentifier.Core/Settings/Hotkey.cs`, `AppSettings.cs`, `SettingsStore.cs`
- Test: `tests/ColorIdentifier.Core.Tests/SettingsTests.cs`

**Interfaces:**
- Consumes: `BasicColor`, `DetailLevel`
- Produces:
  - `public enum SymbolShape { Square, Triangle, Circle, Diamond, Star, Plus, Cross, Heart, Pentagon, Hexagon, TriangleDown, Crescent }`
  - `public readonly record struct SymbolMark(SymbolShape Shape, bool Filled, int? Number)`
  - `[Flags] public enum KeyModifiers { None = 0, Alt = 1, Control = 2, Shift = 4, Win = 8 }` (ค่าตรงกับ `MOD_*` ของ Win32)
  - `public sealed record Hotkey(KeyModifiers Modifiers, int VirtualKey)`
    - `ToString()` คืนเช่น `Ctrl+Alt+C` เรียงเป็น Ctrl, Alt, Shift, Win
    - `static bool TryParse(string s, out Hotkey? hotkey)` รับปุ่ม A–Z, 0–9, F1–F24 (VK ของ A = 0x41, F1 = 0x70)
  - `public sealed class KeyPanelSettings { bool Visible = false; int? X; int? Y; double Opacity = 0.9; bool Collapsed = false; }`
  - `public sealed class AppSettings`
    - ฟิลด์: `Hotkey PickColor`, `Hotkey MarkSymbols`, `Hotkey ToggleKeyPanel`, `DetailLevel DetailLevel`, `Dictionary<BasicColor, SymbolShape?> Symbols`, `KeyPanelSettings KeyPanel`
    - `static AppSettings CreateDefault()`
    - `IReadOnlyList<string> Validate()` คืนรายการข้อความไทย ถ้าว่างแปลว่าถูกต้อง
  - `public sealed class SettingsStore`
    - `SettingsStore(string path)`
    - `static string DefaultPath`
    - `AppSettings Load()`
    - `void Save(AppSettings s)`
  - ใน JSON: `Hotkey` เก็บเป็น string, enum เก็บเป็นชื่อ

- [ ] **Step 1: เขียนเทสต์ที่ยังไม่ผ่าน**

```csharp
[Fact] public void Defaults_match_spec()
{
    var s = AppSettings.CreateDefault();
    Assert.Equal("Ctrl+Alt+C", s.PickColor.ToString());
    Assert.Equal("Ctrl+Alt+S", s.MarkSymbols.ToString());
    Assert.Equal("Ctrl+Alt+L", s.ToggleKeyPanel.ToString());
    Assert.Equal(DetailLevel.Basic, s.DetailLevel);
    Assert.Equal(SymbolShape.Square, s.Symbols[BasicColor.Red]);
    Assert.Equal(SymbolShape.Plus, s.Symbols[BasicColor.Gray]);
    Assert.Null(s.Symbols[BasicColor.Black]);
    Assert.Null(s.Symbols[BasicColor.White]);
    Assert.Empty(s.Validate());
}

[Fact] public void Hotkey_parse_roundtrip()
{
    Assert.True(Hotkey.TryParse("Alt+Ctrl+F5", out var h));
    Assert.Equal("Ctrl+Alt+F5", h!.ToString());
    Assert.False(Hotkey.TryParse("Ctrl+", out _));
}

[Fact] public void Validate_rejects_duplicates_and_bare_keys()
{
    var s = AppSettings.CreateDefault();
    s.Symbols[BasicColor.Green] = SymbolShape.Square;   // ซ้ำกับแดง
    s.MarkSymbols = s.PickColor;                         // คีย์ลัดซ้ำ
    s.ToggleKeyPanel = new Hotkey(KeyModifiers.Shift, 0x41); // ไม่มี Ctrl/Alt/Win
    Assert.Equal(3, s.Validate().Count);
}

[Fact] public void Store_roundtrip_and_survives_bad_files()
{
    var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + "/settings.json");
    var store = new SettingsStore(path);
    Assert.Equal("Ctrl+Alt+C", store.Load().PickColor.ToString());   // ไม่มีไฟล์ → ค่าเริ่มต้น
    var s = AppSettings.CreateDefault(); s.DetailLevel = DetailLevel.NamedWithHex;
    store.Save(s);                                                    // ต้องสร้างโฟลเดอร์ให้เอง
    Assert.Equal(DetailLevel.NamedWithHex, store.Load().DetailLevel);
    File.WriteAllText(path, "{ not json");
    Assert.Equal(DetailLevel.Basic, store.Load().DetailLevel);        // JSON พัง → ค่าเริ่มต้น
    File.WriteAllText(path, """{"DetailLevel":"NamedWithHex","PickColor":"Banana"}""");
    var partial = store.Load();
    Assert.Equal(DetailLevel.NamedWithHex, partial.DetailLevel);      // ส่วนที่ดีเก็บไว้
    Assert.Equal("Ctrl+Alt+C", partial.PickColor.ToString());         // ส่วนที่เสียใช้ค่าเริ่มต้น
    Assert.Equal(12, partial.Symbols.Count);                          // สีที่ขาดเติมค่าเริ่มต้น
}
```

- [ ] **Step 2:** รัน `dotnet test` → FAIL
- [ ] **Step 3:** ทำส่วนการตั้งค่าตาม Interfaces
  - `Load` อ่าน JSON เป็น `JsonDocument` แล้วดึงทีละฟิลด์ ฟิลด์ไหนอ่านไม่ได้ให้ใช้ค่าเริ่มต้น
  - ถ้า `Validate()` ไม่ว่าง ให้กลับไปใช้ค่าเริ่มต้นเฉพาะคีย์ลัดหรือสัญลักษณ์ที่มีปัญหา
  - `DefaultPath` = `Environment.SpecialFolder.ApplicationData` + `ColorIdentifier\settings.json`
  - ข้อความของ `Validate()`:
    - `สี{a}และสี{b}ใช้สัญลักษณ์เดียวกัน`
    - `คีย์ลัด {x} ถูกใช้ซ้ำ`
    - `คีย์ลัด {x} ต้องมี Ctrl, Alt หรือ Win`
- [ ] **Step 4:** รัน `dotnet test` → PASS
- [ ] **Step 5:** Commit: `feat(core): settings, hotkeys and JSON store`

---

### Task 5: ส่วนประกอบของการวิเคราะห์ภาพ

**Files:**
- Create: `src/ColorIdentifier.Core/Analysis/Geometry.cs`, `PixelImage.cs`, `AnalyzerOptions.cs`, `ColorClusterer.cs`, `RegionFinder.cs`, `ChangeDetector.cs`, `LegendLayout.cs`
- Test: `tests/ColorIdentifier.Core.Tests/TestImage.cs`, `AnalysisPartsTests.cs`

**Interfaces:**
- Consumes: `Rgb`, `ColorSpace`, `DeltaE`
- Produces:
  - **เรขาคณิต:**
    - `public readonly record struct PointI(int X, int Y)`
    - `public readonly record struct RectI(int X, int Y, int Width, int Height)` มี `Right`, `Bottom` และ `bool Contains(PointI p)`
    - `public static class CoordinateMap { public static PointI ToImage(PointI screen, RectI virtualScreen); }`
  - **ภาพ:** `public sealed class PixelImage(int width, int height, Rgb[] pixels)` มี `Width`, `Height`, `Rgb this[int x, int y]` และ `PixelImage Crop(RectI r)`
  - **ค่าตั้งการวิเคราะห์:** `public sealed record AnalyzerOptions` มีค่าเริ่มต้นดังนี้
    - `double Scale = 1.0` (DPI / 96)
    - `double ClusterDeltaE = 5`
    - `int MinSeedPixels = 20`
    - `int MinAreaPixels = 30`
    - `double MinAreaFill = 0.6`
    - `int MinLineLength = 18`
    - `int MaxLineThickness = 6`
    - `int LineSpacing = 90`
    - `int MinSymbol = 10`
    - `int MaxSymbol = 28`
    - ค่าที่เป็นความยาวต้องคูณ `Scale` และค่าที่เป็นจำนวนพิกเซล (`MinSeedPixels`, `MinAreaPixels`) ต้องคูณ `Scale²` ก่อนใช้งาน
  - **จัดกลุ่มสี:**
    - `public sealed record ColorCluster(int Id, Rgb Color, int PixelCount)`
    - `public sealed record ClusterResult(IReadOnlyList<ColorCluster> Clusters, int[] Labels, int BackgroundId)` (`Labels` มีค่าต่อพิกเซล, `-1` = ไม่จัดกลุ่ม)
    - `public static class ColorClusterer { public static ClusterResult Cluster(PixelImage img, AnalyzerOptions o); }`
  - **หาบริเวณ:**
    - `public enum RegionKind { Area, Line }`
    - `public sealed record Region(int ClusterId, RegionKind Kind, RectI Bounds, IReadOnlyList<PointI> Pixels)`
    - `public static class RegionFinder { public static IReadOnlyList<Region> Find(ClusterResult c, int width, int height, AnalyzerOptions o); }`
  - **ตรวจการเปลี่ยนแปลง:** `public static class ChangeDetector { public static bool HasChanged(PixelImage before, PixelImage after, double fraction = 0.02); }`
  - **วางกล่องคำอธิบาย:** `public static class LegendLayout { public static PointI Place(RectI region, int legendWidth, int legendHeight, RectI screen, int gap = 8); }`

- [ ] **Step 1:** สร้าง `TestImage` (ตัวช่วยในโปรเจกต์เทสต์) ที่คืน `PixelImage` ได้ มีเมธอด:
  - `Blank(w, h, Rgb bg)`
  - `FillRect(x, y, w, h, Rgb c)`
  - `Line(x0, y0, x1, y1, int thickness, Rgb c)`
  - `Text(x, y, int chars, Rgb c, double scale)` วาด "ตัวอักษรปลอม": ตัวละ 7×10 px คูณ scale ทำจากเส้นหนา 1 px คูณ scale (เส้นตั้ง เส้นนอน และเส้นทแยงสั้น ๆ) เว้นระยะ 2 px
  - `Build()`
- [ ] **Step 2: เขียนเทสต์ที่ยังไม่ผ่าน**

```csharp
[Fact] public void Coordinate_map_handles_negative_origin()
    => Assert.Equal(new PointI(100, 50),
        CoordinateMap.ToImage(new PointI(-1820, 50), new RectI(-1920, 0, 3840, 1080)));

[Fact] public void Clusterer_finds_background_and_merges_near_shades()
{
    var img = TestImage.Blank(200, 100, Rgb.FromHex("#FFFFFF"))
        .FillRect(10, 10, 40, 40, Rgb.FromHex("#4472C4"))
        .FillRect(60, 10, 40, 40, Rgb.FromHex("#4573C5"))   // ต่างกันนิดเดียว → กลุ่มเดียวกัน
        .FillRect(110, 10, 40, 40, Rgb.FromHex("#ED7D31")).Build();
    var r = ColorClusterer.Cluster(img, new AnalyzerOptions());
    Assert.Equal(Rgb.FromHex("#FFFFFF"), r.Clusters.Single(c => c.Id == r.BackgroundId).Color);
    Assert.Equal(3, r.Clusters.Count);
}

[Fact] public void RegionFinder_keeps_areas_and_lines_drops_text_and_gridlines()
{
    var img = TestImage.Blank(400, 200, Rgb.FromHex("#FFFFFF"))
        .Line(0, 100, 399, 100, 1, Rgb.FromHex("#D9D9D9"))       // เส้นตาราง 1 px
        .FillRect(20, 20, 30, 60, Rgb.FromHex("#4472C4"))         // แท่ง
        .FillRect(20, 150, 7, 7, Rgb.FromHex("#ED7D31"))          // ช่อง legend
        .Line(100, 180, 380, 20, 3, Rgb.FromHex("#70AD47"))       // เส้นกราฟ
        .Text(200, 150, 6, Rgb.FromHex("#595959"), 1.0).Build();  // ตัวอักษร
    var regions = RegionFinder.Find(ColorClusterer.Cluster(img, new()), 400, 200, new());
    Assert.Equal(2, regions.Count(r => r.Kind == RegionKind.Area));
    Assert.Single(regions, r => r.Kind == RegionKind.Line);
}

[Fact] public void ChangeDetector_threshold()
{
    var a = TestImage.Blank(100, 100, new Rgb(255,255,255)).Build();
    var small = TestImage.Blank(100, 100, new Rgb(255,255,255)).FillRect(0,0,10,10,new Rgb(0,0,0)).Build();  // 1%
    var big = TestImage.Blank(100, 100, new Rgb(255,255,255)).FillRect(0,0,30,30,new Rgb(0,0,0)).Build();   // 9%
    Assert.False(ChangeDetector.HasChanged(a, a));
    Assert.False(ChangeDetector.HasChanged(a, small));
    Assert.True(ChangeDetector.HasChanged(a, big));
}

[Fact] public void Legend_goes_outside_right_then_left_then_inside()
{
    var screen = new RectI(0, 0, 1920, 1080);
    Assert.Equal(new PointI(908, 100), LegendLayout.Place(new RectI(100, 100, 800, 400), 150, 100, screen));
    Assert.Equal(new PointI(1462, 100), LegendLayout.Place(new RectI(1620, 100, 300, 400), 150, 100, screen)); // ซ้าย
    Assert.Equal(new PointI(1762, 8), LegendLayout.Place(new RectI(0, 0, 1920, 1080), 150, 100, screen));     // ด้านในมุมขวาบน
}
```

- [ ] **Step 3:** รัน `dotnet test` → FAIL
- [ ] **Step 4:** ทำ `ColorClusterer`:
  1. นับฮิสโตแกรมของสีตรงตัว
  2. สีที่มีพิกเซล ≥ `MinSeedPixels` ใช้เป็น seed เรียงจากจำนวนมากไปน้อย
  3. รวม seed ที่ ΔE00 < `ClusterDeltaE` เข้ากับ seed ที่ใหญ่กว่า
  4. แต่ละพิกเซล → seed ที่ใกล้ที่สุดถ้า ΔE00 < `ClusterDeltaE` ไม่อย่างนั้น `-1` (ขอบ anti-aliasing)
  5. ใช้ cache สีตรงตัว → label เพื่อความเร็ว
  6. `BackgroundId` = กลุ่มที่มีพิกเซลมากที่สุด
- [ ] **Step 5:** ทำ `RegionFinder`:
  1. หา connected components (4-connected) ของแต่ละกลุ่ม ยกเว้นกลุ่มพื้นหลัง
  2. **ทิ้ง:** component ที่ `min(w,h) ≤ max(1, round(Scale))` และเป็นเส้นตรงแนวนอนหรือแนวตั้ง (เส้นตาราง แกน กรอบ)
  3. **Area:** `PixelCount ≥ MinAreaPixels` และ `PixelCount / (w*h) ≥ MinAreaFill`
  4. **Line:** `max(w,h) ≥ MinLineLength` และความหนาเฉลี่ย (`PixelCount / max(w,h)`) ≤ `MaxLineThickness`
  5. ที่เหลือทั้งหมดทิ้ง (ตัวอักษร จุดรบกวน)
- [ ] **Step 6:** ทำ `ChangeDetector`: สุ่มตัวอย่างแบบตารางทุก 4 px นับสัดส่วนจุดที่สีต่างกัน (เกิน 0 ในช่องใดช่องหนึ่ง) เทียบกับ `fraction` ถ้าขนาดภาพไม่เท่ากันให้ถือว่าเปลี่ยน
- [ ] **Step 7:** ทำ `LegendLayout` ให้ผ่านเทสต์ (ชิดบนของกรอบ ห่าง `gap`)
  - ลองวางนอกกรอบด้านขวาก่อน แล้วลองด้านซ้าย สุดท้ายวางด้านในมุมขวาบน
  - ด้านในห่างขอบ `gap` และต้อง clamp ไม่ให้เลยขอบจอ
- [ ] **Step 8:** รัน `dotnet test` → PASS
- [ ] **Step 9:** Commit: `feat(core): clustering, region finding, change detection`

---

### Task 6: กำหนดสัญลักษณ์ วางตำแหน่ง และ ChartAnalyzer

**Files:**
- Create: `src/ColorIdentifier.Core/Analysis/SymbolAssigner.cs`, `SymbolPlacer.cs`, `ChartAnalyzer.cs`
- Test: `tests/ColorIdentifier.Core.Tests/ChartAnalyzerTests.cs`

**Interfaces:**
- Consumes: ทุกอย่างจาก Task 3–5
- Produces:
  - **กำหนดสัญลักษณ์:**
    - `public sealed record LegendEntry(SymbolMark Mark, Rgb Color, string Label)`
    - `public static class SymbolAssigner { public static (IReadOnlyDictionary<int, SymbolMark> Marks, IReadOnlyList<LegendEntry> Legend) Assign(IEnumerable<ColorCluster> clusters, IReadOnlyDictionary<BasicColor, SymbolShape?> map); }`
    - `Label`: เฉดที่ 1 = ชื่อไทย (เช่น `น้ำเงิน`), เฉดที่ n ≥ 2 = `น้ำเงิน เฉด {n}`
    - Legend เรียงตามลำดับ enum ของ `BasicColor` แล้วตามเฉด
  - **วางตำแหน่ง:**
    - `public sealed record Placement(PointI Center, int Size, SymbolMark Mark)`
    - `public static class SymbolPlacer { public static IReadOnlyList<Placement> Place(Region r, SymbolMark m, AnalyzerOptions o); }`
  - **ตัววิเคราะห์หลัก:**
    - `public sealed record AnalysisResult(IReadOnlyList<Placement> Placements, IReadOnlyList<LegendEntry> Legend)`
    - `public static class ChartAnalyzer { public static AnalysisResult Analyze(PixelImage img, IReadOnlyDictionary<BasicColor, SymbolShape?> map, AnalyzerOptions o); }`

- [ ] **Step 1: เขียนเทสต์ที่ยังไม่ผ่าน** (ตัวช่วย `PlacementsIn(result, rect)` คืน placement ที่ Center อยู่ใน rect)

```csharp
static readonly Rgb Blue = Rgb.FromHex("#4472C4"), Orange = Rgb.FromHex("#ED7D31"), Gray = Rgb.FromHex("#A5A5A5");

static PixelImage ExcelBarChart(double s) => TestImage.Blank((int)(600*s), (int)(400*s), new Rgb(255,255,255))
    .Line(0,(int)(300*s),(int)(599*s),(int)(300*s),1,Rgb.FromHex("#D9D9D9"))
    .FillRect((int)(50*s),(int)(100*s),(int)(30*s),(int)(200*s),Blue)
    .FillRect((int)(90*s),(int)(150*s),(int)(30*s),(int)(150*s),Orange)
    .FillRect((int)(130*s),(int)(200*s),(int)(30*s),(int)(100*s),Gray)
    .FillRect((int)(300*s),(int)(350*s),(int)(7*s),(int)(7*s),Blue)
    .FillRect((int)(360*s),(int)(350*s),(int)(7*s),(int)(7*s),Orange)
    .FillRect((int)(420*s),(int)(350*s),(int)(7*s),(int)(7*s),Gray)
    .Text((int)(50*s),(int)(320*s),12,Rgb.FromHex("#595959"),s)
    .Text((int)(200*s),(int)(20*s),10,Rgb.FromHex("#595959"),s*1.4).Build();

[Theory] [InlineData(1.0)] [InlineData(1.5)]
public void Bar_chart_bars_and_legend_share_marks_and_text_is_ignored(double s)
{
    var r = ChartAnalyzer.Analyze(ExcelBarChart(s), AppSettings.CreateDefault().Symbols, new AnalyzerOptions { Scale = s });
    var bar = PlacementsIn(r, new RectI((int)(50*s),(int)(100*s),(int)(30*s),(int)(200*s))).Single().Mark;
    var key = PlacementsIn(r, new RectI((int)(300*s),(int)(350*s),(int)(7*s),(int)(7*s))).Single().Mark;
    Assert.Equal(bar, key);
    Assert.Equal(new SymbolMark(SymbolShape.Circle, true, null), bar);   // น้ำเงิน = วงกลมทึบ
    Assert.Equal(3, r.Legend.Count);
    Assert.Empty(PlacementsIn(r, new RectI(0,(int)(315*s),(int)(600*s),(int)(30*s))));   // แถวตัวอักษรแกน
    Assert.Empty(PlacementsIn(r, new RectI(0,0,(int)(600*s),(int)(60*s))));              // ชื่อกราฟ
    Assert.Empty(r.Placements.Where(p => p.Center.Y == (int)(300*s)));                    // เส้นตาราง
}

[Fact] public void Same_family_shades_get_distinct_marks_dark_first()
{
    var img = TestImage.Blank(500, 200, new Rgb(255,255,255))
        .FillRect(20,20,60,100,Rgb.FromHex("#1F3864"))
        .FillRect(100,20,60,100,Rgb.FromHex("#2F5597"))
        .FillRect(180,20,60,100,Rgb.FromHex("#4472C4")).Build();
    var r = ChartAnalyzer.Analyze(img, AppSettings.CreateDefault().Symbols, new());
    var marks = r.Placements.Select(p => p.Mark).Distinct().ToList();
    Assert.Equal(3, marks.Count);
    Assert.Contains(new SymbolMark(SymbolShape.Circle, true, null), marks);
    Assert.Contains(new SymbolMark(SymbolShape.Circle, false, null), marks);
    Assert.Contains(new SymbolMark(SymbolShape.Circle, false, 3), marks);
    Assert.Equal(new[] { "น้ำเงิน", "น้ำเงิน เฉด 2", "น้ำเงิน เฉด 3" }, r.Legend.Select(l => l.Label));
}

[Fact] public void Line_chart_lines_get_repeated_marks_and_legend_segments_one()
{
    var img = TestImage.Blank(600, 400, new Rgb(255,255,255))
        .Line(20, 300, 580, 60, 3, Blue).Line(20, 60, 580, 300, 3, Orange)
        .FillRect(200, 370, 20, 3, Blue).FillRect(300, 370, 20, 3, Orange).Build();
    var r = ChartAnalyzer.Analyze(img, AppSettings.CreateDefault().Symbols, new());
    Assert.True(r.Placements.Count(p => p.Mark.Shape == SymbolShape.Circle) >= 4);   // ≥3 บนเส้น + 1 ใน legend
    Assert.Single(PlacementsIn(r, new RectI(195, 365, 30, 13)));
}

[Fact] public void Unmapped_and_empty_regions_produce_nothing()
{
    var map = AppSettings.CreateDefault().Symbols; map[BasicColor.Red] = null;
    var red = TestImage.Blank(200, 200, new Rgb(255,255,255)).FillRect(20,20,80,80,new Rgb(255,0,0)).Build();
    Assert.Empty(ChartAnalyzer.Analyze(red, map, new()).Placements);
    var blank = TestImage.Blank(3, 3, new Rgb(255,255,255)).Build();
    var r = ChartAnalyzer.Analyze(blank, map, new());
    Assert.Empty(r.Placements); Assert.Empty(r.Legend);
}
```

- [ ] **Step 2:** รัน `dotnet test` → FAIL
- [ ] **Step 3:** ทำ `SymbolAssigner`:
  1. ตั้งชื่อพื้นฐานให้แต่ละกลุ่มด้วย `ColorNamer.Basic`
  2. ข้ามกลุ่มที่ map เป็น `null`
  3. จับกลุ่มตามชื่อพื้นฐาน แล้วเรียงตาม L* จากน้อยไปมาก
  4. กำหนดแบบ: เฉดที่ 1 → ทึบ, เฉดที่ 2 → โปร่ง, เฉดที่ k ≥ 3 → `(shape, false, k)`
- [ ] **Step 4:** ทำ `SymbolPlacer`:
  - **Area:** ทำ chamfer distance transform บน mask ของ region แล้ววางสัญลักษณ์ตรงจุดที่ห่างขอบมากที่สุด ขนาด = `clamp(2 × ระยะนั้น × 0.8, MinSymbol, MaxSymbol)` (คูณ `Scale` แล้ว) ได้ 1 ตัวต่อ region
  - **Line:** ใช้แกนหลัก (x ถ้า bbox กว้างกว่าสูง ไม่อย่างนั้นใช้ y) วางทุก `LineSpacing` เริ่มที่กลางช่วงแรก ที่แต่ละตำแหน่งเลือกพิกเซลของเส้นที่อยู่ตรงกลางในแนวตั้งฉาก ขนาด = `MinSymbol` อย่างน้อย 1 ตัวต่อเส้น
- [ ] **Step 5:** ทำ `ChartAnalyzer`: Cluster → Find → เก็บเฉพาะกลุ่มที่มี region อย่างน้อย 1 อัน → Assign → Place
- [ ] **Step 6:** รัน `dotnet test` → PASS ถ้าไม่ผ่าน ให้ปรับค่าเริ่มต้นใน `AnalyzerOptions` (ห้ามแก้เทสต์)
- [ ] **Step 7:** Commit: `feat(core): assign and place symbols for charts`

---

### Task 7: แอปในถาดระบบ คีย์ลัด และโหมดดูสี

**Files:**
- Create: `src/ColorIdentifier.App/Program.cs`, `TrayApp.cs`, `Native/NativeMethods.cs`, `HotkeyManager.cs`, `Capture/ScreenCapture.cs`, `Picking/CaptureOverlayForm.cs`, `Picking/ColorPopupForm.cs`

**Interfaces:**
- Consumes: `SettingsStore`, `AppSettings`, `Hotkey`, `ColorNamer.Describe`, `PixelImage`, `CoordinateMap`, `RectI`, `PointI`
- Produces:
  - **คีย์ลัด:**
    - `public enum HotkeyAction { PickColor = 1, MarkSymbols = 2, ToggleKeyPanel = 3 }`
    - `public sealed class HotkeyManager : NativeWindow, IDisposable`
      - `IReadOnlyList<HotkeyAction> RegisterAll(AppSettings s)` คืนรายการที่ลงทะเบียนไม่สำเร็จ
      - `event Action<HotkeyAction>? Pressed`
  - **จับภาพจอ:** `public static class ScreenCapture`
    - `RectI VirtualScreen`
    - `Bitmap CaptureVirtualScreen()`
    - `PixelImage ToPixelImage(Bitmap bmp, RectI area)` (พิกัดของ `area` เทียบกับภาพ ใช้ `LockBits`)
    - `PixelImage CaptureArea(RectI screenArea)`
    - `double ScaleAt(RectI screenArea)` (DPI ของจอที่กรอบอยู่ / 96 ใช้ `MonitorFromRect` + `GetDpiForMonitor`)
  - **หน้าต่างเลือก:** `public sealed class CaptureOverlayForm : Form`
    - `enum Mode { Point, Rectangle }`
    - `static PointI? PickPoint(Bitmap frozen)`
    - `static RectI? PickRectangle(Bitmap frozen)` (คืนพิกัดจอ)
  - **ป๊อปอัป:** `public sealed class ColorPopupForm : Form` มี `static void ShowAt(PointI screen, Rgb color, string text)`
  - **ตัวแอป:** `TrayApp : ApplicationContext` มี `void ReloadSettings(AppSettings s)` ให้ Task 8–10 ต่อยอด

- [ ] **Step 1:** `Program.cs`:
  - กันเปิดซ้ำด้วย `Mutex` ชื่อ `Global\ColorIdentifier.SingleInstance` ถ้าเปิดอยู่แล้วให้ออกเงียบ ๆ
  - `Application.Run(new TrayApp())`
- [ ] **Step 2:** `TrayApp`:
  - โหลดการตั้งค่าจาก `SettingsStore.DefaultPath` แล้วสร้าง `NotifyIcon` ที่มีข้อความ `ตัวช่วยบอกสี`
  - เมนู: `ดูสี`, `แปะสัญลักษณ์`, `ลบสัญลักษณ์`, `แสดง/ซ่อนแผงสัญลักษณ์`, `ตั้งค่า…`, `ออก` (สามรายการกลางเป็น no-op ไว้ก่อนจนถึง Task 8–10)
  - เรียก `RegisterAll` ถ้ามีคีย์ลัดที่ลงทะเบียนไม่ได้ ให้แสดง balloon `คีย์ลัด {x} ถูกโปรแกรมอื่นใช้อยู่ กรุณาตั้งใหม่` และโปรแกรมต้องทำงานต่อได้ (การเปิดหน้าตั้งค่าอัตโนมัติจะเพิ่มใน Task 10)
- [ ] **Step 3:** `HotkeyManager`: `RegisterHotKey`/`UnregisterHotKey` บน handle ของตัวเอง ใช้ `MOD_NOREPEAT` และจัดการ `WM_HOTKEY` (0x0312)
- [ ] **Step 4:** `CaptureOverlayForm`:
  - ไม่มีขอบ อยู่บนสุด `AutoScaleMode = None` ขนาดเท่า `ScreenCapture.VirtualScreen` และวาดภาพที่ freeze ไว้เป็นพื้นหลัง
  - เคอร์เซอร์เป็นกากบาท
  - **Point mode:** แว่นขยาย 120×120 px (ขยาย 8 เท่า) ข้างเมาส์ ตรงกลางมีกรอบพิกเซล
  - **Rectangle mode:** ลากเพื่อวาดกรอบ
  - คลิกขวาหรือ `Esc` = ยกเลิก และคลิกต้องไม่ทะลุไปโดนโปรแกรมข้างใต้
- [ ] **Step 5:** `ColorPopupForm`:
  - ไม่มีขอบ อยู่บนสุด ไม่แย่งโฟกัส (`ShowWithoutActivation`)
  - มีช่องสี 32×32 และข้อความฟอนต์ `Segoe UI` 16pt ตัวหนา
  - วางห่างเมาส์ 16 px และต้องอยู่ในจอ
  - หายเองใน 3 วินาที คลิกเพื่อคัดลอกข้อความลงคลิปบอร์ด แล้วเปลี่ยนข้อความเป็น `คัดลอกแล้ว`
- [ ] **Step 6:** ต่อ `PickColor` (ทั้งคีย์ลัดและเมนู): จับภาพ → `PickPoint` → `CoordinateMap.ToImage` → อ่านพิกเซล → `ColorNamer.Describe(color, settings.DetailLevel)` → `ColorPopupForm.ShowAt`
- [ ] **Step 7:** รัน `dotnet build` → 0 errors แล้ว `dotnet run --project src/ColorIdentifier.App` และตรวจด้วยมือ:
  - คลิกบนช่องสี Excel `#4472C4` → ได้ `สีน้ำเงิน`
  - `Esc` ยกเลิกได้ และคลิกไม่ไปโดนโปรแกรมข้างใต้
  - ถ้ามีหลายจอ คลิกบนจอที่สองต้องได้สีถูกต้อง
  - ป๊อปอัปหายเองใน 3 วินาที
  - เปิดโปรแกรมซ้ำ → ไม่มีตัวที่สองเกิดขึ้น
  - ปิดโปรแกรม แล้วให้โปรแกรมอื่นลงทะเบียน `Ctrl+Alt+C` ไว้ก่อน (เช่น AutoHotkey หรือแอปทดสอบเล็ก ๆ) แล้วเปิดใหม่ → ต้องเห็น balloon แจ้งเตือน และโปรแกรมยังทำงานต่อได้
- [ ] **Step 8:** Commit: `feat(app): tray app, hotkeys and color pick mode`

---

### Task 8: โหมดแปะสัญลักษณ์

**Files:**
- Create: `src/ColorIdentifier.App/Native/LayeredWindow.cs`, `Native/EscKeyWatcher.cs`, `Symbols/SymbolRenderer.cs`, `Symbols/SymbolOverlayForm.cs`
- Modify: `src/ColorIdentifier.App/TrayApp.cs`

**Interfaces:**
- Consumes: `ChartAnalyzer.Analyze`, `AnalysisResult`, `LegendEntry`, `LegendLayout.Place`, `ChangeDetector.HasChanged`, `ScreenCapture.*`, `CaptureOverlayForm.PickRectangle`
- Produces:
  - **วาดสัญลักษณ์:** `public static class SymbolRenderer { public static void Draw(Graphics g, SymbolMark mark, PointF center, float size); }`
    - เส้นดำหนา `max(1.5, size/8)` มีขอบขาวหนากว่า 2 px
    - แบบทึบ = เติมดำ, แบบโปร่ง = เส้นขอบอย่างเดียว
    - ถ้ามี `Number` ให้เขียนตัวเลขขนาด `size × 0.45` ที่มุมขวาล่าง (ตัวดำ ขอบขาว)
    - เปิด antialias
  - **หน้าต่างโปร่งใส:** `public static class LayeredWindow`
    - `void MakeClickThrough(Form f)` ตั้ง `WS_EX_LAYERED | WS_EX_TRANSPARENT | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE`
    - `void ExcludeFromCapture(Form f)` เรียก `SetWindowDisplayAffinity` ด้วย `0x11` ถ้าล้มเหลวไม่ต้อง throw
    - `void Update(Form f, Bitmap argb)` ใช้ `UpdateLayeredWindow` กับภาพ ARGB แบบ premultiplied
  - **ดักปุ่ม Esc:** `public sealed class EscKeyWatcher : IDisposable` มี `event Action? EscPressed` ใช้ `WH_KEYBOARD_LL` แบบแค่สังเกต ห้ามกลืนปุ่ม (ต้อง `CallNextHookEx` เสมอ) ทำงานเฉพาะตอนที่มี overlay
  - **overlay:** `public sealed class SymbolOverlayForm : Form`
    - `SymbolOverlayForm(RectI region, AnalysisResult result, PixelImage baseline)`
    - `event Action? Closed`
    - วาดสัญลักษณ์และกล่องคำอธิบายใน bitmap เดียวที่ครอบทั้งกรอบและกล่อง

- [ ] **Step 1:** ทำ `SymbolRenderer` ให้ครบทั้ง 12 รูปทรง (Crescent = วงกลมลบด้วยวงกลมที่เลื่อนไป)
- [ ] **Step 2:** ทำ `LayeredWindow` และ `EscKeyWatcher`
- [ ] **Step 3:** ทำ `SymbolOverlayForm`:
  - **กล่องคำอธิบาย:** พื้นขาวโปร่ง 90% ขอบเทา แต่ละแถวมี [สัญลักษณ์ 18 px][ช่องสี 14 px][ข้อความ] ฟอนต์ `Segoe UI` 11pt ตำแหน่งจาก `LegendLayout.Place`
  - `Timer` 500 ms: `ScreenCapture.CaptureArea(region)` → ถ้า `ChangeDetector.HasChanged(baseline, now)` ให้ปิด
- [ ] **Step 4:** ต่อเข้ากับ `TrayApp`:
  - **MarkSymbols** (คีย์ลัดหรือเมนู): ถ้ามี overlay อยู่แล้ว → ปิด แล้วจบแค่นั้น ไม่อย่างนั้น:
    1. ซ่อน `KeyPanelForm` ถ้ามี
    2. freeze จอ แล้วให้ผู้ใช้ `PickRectangle`
    3. ถ้ากรอบเล็กกว่า 10×10 ให้ยกเลิก
    4. `CaptureArea` → `ChartAnalyzer.Analyze` (ใช้ `Scale = ScreenCapture.ScaleAt(region)`) แล้วกลับมาแสดงแผงอีกครั้ง
    5. ถ้า `Placements` ว่าง ให้แสดง balloon `ไม่พบสีที่ต้องแปะในกรอบนี้`
    6. ไม่อย่างนั้นแสดง `SymbolOverlayForm` (ปิดตัวเก่าก่อน) และเริ่ม `EscKeyWatcher`
  - **ลบสัญลักษณ์:** เมนู `ลบสัญลักษณ์` หรือ Esc → ปิด overlay และหยุด `EscKeyWatcher`
- [ ] **Step 5:** รัน `dotnet build` → 0 errors แล้วตรวจด้วยมือบน Excel ที่มีกราฟแท่ง กราฟเส้น และกราฟพายแบบธีมเริ่มต้น พร้อมกราฟธีม Monochromatic ทั้งที่ DPI 100% และ 150%:
  - ทุก series และช่อง legend ได้สัญลักษณ์ตรงกัน
  - ตัวอักษรและเส้นตารางไม่ได้สัญลักษณ์
  - คลิกทะลุ overlay ไปโดน Excel ได้
  - เลื่อนหน้าจอใน Excel → สัญลักษณ์หายภายใน ~1 วินาที
  - กด `Esc` ใน Excel → overlay หาย และ Excel ยังได้รับ Esc
  - ลากกรอบบนพื้นที่ว่าง → ขึ้นข้อความแจ้ง
- [ ] **Step 6:** Commit: `feat(app): symbol overlay mode`

---

### Task 9: แผงคู่สีกับสัญลักษณ์

**Files:**
- Create: `src/ColorIdentifier.App/KeyPanel/KeyPanelForm.cs`
- Modify: `src/ColorIdentifier.App/TrayApp.cs`

**Interfaces:**
- Consumes: `AppSettings.Symbols`, `KeyPanelSettings`, `SettingsStore.Save`, `SymbolRenderer.Draw`, `LayeredWindow.ExcludeFromCapture`, `BasicPalette` (ใช้สีตัวแทนของแต่ละสีพื้นฐานเป็นช่องตัวอย่าง: ให้เพิ่ม `public static Rgb Representative(BasicColor c)` ใน `BasicPalette`)
- Produces: `public sealed class KeyPanelForm : Form`
  - `KeyPanelForm(AppSettings s, Action<KeyPanelSettings> persist)`
  - `void ApplySettings(AppSettings s)`

- [ ] **Step 1:** ทำ `KeyPanelForm`:
  - ไม่มีขอบ อยู่บนสุด ไม่แย่งโฟกัส ใช้ `ExcludeFromCapture` ความโปร่งใสตาม `Opacity`
  - **แต่ละแถว:** [ช่องสี][ชื่อไทย][สัญลักษณ์ทึบ][สัญลักษณ์โปร่ง] แสดงเฉพาะสีที่ไม่ใช่ `null`
  - **แถบหัว:** ข้อความ `สัญลักษณ์สี` + ปุ่ม `–`/`+` สำหรับย่อหรือขยาย ลากแถบหัวเพื่อย้ายได้
  - **บันทึก:** ทุกครั้งที่ย้าย ย่อ/ขยาย หรือแสดง/ซ่อน ให้เรียก `persist`
  - **ตำแหน่งเริ่มต้น:** ถ้า X/Y เป็น null หรืออยู่นอกทุกจอ ให้วางมุมขวาล่างของจอหลัก ห่างขอบ 16 px
- [ ] **Step 2:** ต่อเข้ากับ `TrayApp`:
  - `ToggleKeyPanel` (คีย์ลัดหรือเมนู) สลับแสดง/ซ่อนแล้วบันทึก `Visible`
  - ตอนเริ่มโปรแกรม ถ้า `Visible = true` ให้แสดงแผงทันที
  - `ReloadSettings` ให้เรียก `ApplySettings`
- [ ] **Step 3:** รัน `dotnet build` → 0 errors แล้วตรวจด้วยมือ:
  - `Ctrl+Alt+L` เปิดและปิดได้
  - ลากย้ายได้ ปิดโปรแกรมแล้วเปิดใหม่ → อยู่ตำแหน่งเดิมและสถานะเดิม
  - ตอนลากกรอบแปะสัญลักษณ์ แผงไม่ติดไปในการวิเคราะห์
- [ ] **Step 4:** Commit: `feat(app): floating color-symbol key panel`

---

### Task 10: หน้าตั้งค่า และไฟล์ exe

**Files:**
- Create: `src/ColorIdentifier.App/SettingsUi/SettingsForm.cs`
- Modify: `src/ColorIdentifier.App/TrayApp.cs`, `src/ColorIdentifier.App/ColorIdentifier.App.csproj`

**Interfaces:**
- Consumes: `AppSettings` (clone ก่อนแก้), `AppSettings.Validate`, `Hotkey`, `SettingsStore.Save`, `HotkeyManager.RegisterAll`, `SymbolRenderer.Draw`, `TrayApp.ReloadSettings`
- Produces: `public sealed class SettingsForm : Form` มี `static AppSettings? ShowDialog(AppSettings current)` คืน `null` เมื่อกดยกเลิก

- [ ] **Step 1:** ทำ `SettingsForm` (ข้อความ UI ภาษาไทยทั้งหมด) แบ่งเป็น 4 ส่วน:
  - **คีย์ลัด:** ช่อง `ดูสี`, `แปะสัญลักษณ์`, `แสดง/ซ่อนแผง` เป็นกล่องที่กดปุ่มผสมแล้วจับเป็น `Hotkey` ได้ (Backspace = ล้าง)
  - **ความละเอียดชื่อสี:** radio 3 ตัวพร้อมตัวอย่าง `สีแดง` / `Indian Red` / `Indian Red #CD5C5C`
  - **สัญลักษณ์:** ตาราง 12 แถว แต่ละแถวมี [ช่องสี][ชื่อ][ComboBox ที่วาดรูปทรงด้วย `SymbolRenderer` + ตัวเลือก `ไม่ต้องแปะ`][ตัวอย่างแบบทึบและโปร่ง]
  - **แผง:** slider ความโปร่งใส 30–100%
  - ปุ่ม `บันทึก` / `ยกเลิก` / `คืนค่าเริ่มต้น`
  - กดบันทึกแล้วถ้า `Validate()` ไม่ว่าง ให้แสดงรายการข้อความและไม่ปิดหน้าต่าง
- [ ] **Step 2:** ต่อเข้ากับ `TrayApp`:
  - **หลังบันทึก:**
    1. `Save` → `RegisterAll` ใหม่
    2. ถ้ามีคีย์ลัดที่ลงทะเบียนไม่ได้ ให้แสดง balloon แล้วเปิดหน้าตั้งค่าอีกครั้ง
    3. `ReloadSettings`
  - **ตอนเริ่มโปรแกรม:** ถ้ามีคีย์ลัดที่ลงทะเบียนไม่ได้ ให้เปิดหน้าตั้งค่าหลัง balloon (ตาม spec)
- [ ] **Step 3:** ใน csproj ตั้งค่าสำหรับ publish:
  - `<PublishSingleFile>true</PublishSingleFile>`
  - `<SelfContained>false</SelfContained>`
  - `<RuntimeIdentifier>win-x64</RuntimeIdentifier>`
  - ใส่ไอคอนแอป `app.ico` (ทำไอคอนหยดสีแบบง่าย ๆ)
- [ ] **Step 4:** รัน `dotnet test` → PASS ทั้งหมด แล้ว `dotnet publish src/ColorIdentifier.App -c Release -o publish` → ต้องได้ `publish/ColorIdentifier.exe` ไฟล์เดียว
- [ ] **Step 5:** ตรวจด้วยมือครบวงจรจาก `publish/ColorIdentifier.exe`:
  - เปลี่ยนคีย์ลัดเป็น `Ctrl+Shift+F9` แล้วใช้งานได้
  - ตั้งระดับ 3 แล้วดูสีได้ `… #RRGGBB`
  - เปลี่ยนแดงเป็นดาว → ระบบเตือนเรื่องซ้ำกับเหลือง → เปลี่ยนเหลืองเป็นกากบาท X → บันทึก → แผงและการแปะสัญลักษณ์ใช้ค่าใหม่ทันที
  - ลบ `settings.json` แล้วเปิดใหม่ → ได้ค่าเริ่มต้น
- [ ] **Step 6:** Commit: `feat(app): settings window and single-file publish`
