using ColorIdentifier.Core.Symbols;

namespace ColorIdentifier.Core.Localization;

public enum Language { Thai, English }

/// <summary>Every piece of text the program shows, in one language.</summary>
public sealed class UiText
{
    public static UiText For(Language language) => language == Language.English ? English : Thai;

    // Color names
    /// <summary>Basic color names in enum order (Red … White).</summary>
    public required string BasicNames { get; init; }
    /// <summary>Level-1 description from a basic name, e.g. "แดง" → "สีแดง", "Red" → "Red".</summary>
    public required Func<string, string> ColorPhrase { get; init; }
    /// <summary>Legend label for the k-th (k ≥ 2) shade of a basic color.</summary>
    public required Func<string, string, string> ShadeLabel { get; init; }

    // Tray app
    public required string AppTitle { get; init; }
    public required string MenuPick { get; init; }
    public required string MenuMark { get; init; }
    public required string MenuClear { get; init; }
    public required string MenuCapture { get; init; }
    public required string MenuTogglePanel { get; init; }
    public required string MenuSettings { get; init; }
    public required string MenuExit { get; init; }
    public required Func<string, string> HotkeysTaken { get; init; }
    public required string NothingToMark { get; init; }
    public required string TooManyColors { get; init; }
    public required string NoMarksYet { get; init; }
    public required Func<string, string> SavedAndCopied { get; init; }
    public required Func<string, string> SavedOnly { get; init; }
    public required string CopiedImageOnly { get; init; }
    public required string CaptureFailed { get; init; }
    public required string SettingsSaveFailed { get; init; }
    public required Func<string, string> UnexpectedError { get; init; }

    // Picker, popup, panel, capture button
    public required string PickHint { get; init; }
    public required string DragHint { get; init; }
    public required string Copied { get; init; }
    public required string KeyPanelTitle { get; init; }
    public required string CaptureButton { get; init; }
    public required string RemoveMarks { get; init; }
    public required string RemoveDone { get; init; }
    public required string RemoveHint { get; init; }

    // Settings window
    public required string SettingsTitle { get; init; }
    public required string GroupLanguage { get; init; }
    public required string GroupHotkeys { get; init; }
    public required string HotkeyPick { get; init; }
    public required string HotkeyMark { get; init; }
    public required string HotkeyPanel { get; init; }
    public required string HotkeyCapture { get; init; }
    public required string HotkeyHelp { get; init; }
    public required string GroupDetail { get; init; }
    public required Func<int, string> LevelLabel { get; init; }
    public required string GroupPanel { get; init; }
    public required string GroupStartup { get; init; }
    public required string StartWithWindows { get; init; }
    public required string StartupFailed { get; init; }
    public required string PanelOpacity { get; init; }
    public required string GroupSymbols { get; init; }
    public required string NoSymbol { get; init; }
    public required IReadOnlyDictionary<SymbolShape, string> ShapeNames { get; init; }
    public required string Save { get; init; }
    public required string Cancel { get; init; }
    public required string Reset { get; init; }
    public required string CannotSave { get; init; }
    public required string MissingPick { get; init; }
    public required string MissingMark { get; init; }
    public required string MissingPanel { get; init; }
    public required string MissingCapture { get; init; }

    // Validation
    public required Func<string, string> HotkeyNeedsModifier { get; init; }
    public required Func<string, string> HotkeyDuplicate { get; init; }
    public required Func<string, string, string> SameSymbol { get; init; }

    public static readonly UiText Thai = new()
    {
        BasicNames = "แดง|ส้ม|เหลือง|เขียว|ฟ้า|น้ำเงิน|ม่วง|ชมพู|น้ำตาล|เทา|ดำ|ขาว",
        ColorPhrase = name => "สี" + name,
        ShadeLabel = (name, k) => $"{name} เฉด {k}",

        AppTitle = "ตัวช่วยบอกสี",
        MenuPick = "ดูสี",
        MenuMark = "แปะสัญลักษณ์",
        MenuClear = "ลบสัญลักษณ์",
        MenuCapture = "แคปภาพพร้อมสัญลักษณ์",
        MenuTogglePanel = "แสดง/ซ่อนแผงสัญลักษณ์",
        MenuSettings = "ตั้งค่า…",
        MenuExit = "ออก",
        HotkeysTaken = keys => $"คีย์ลัด {keys} ถูกโปรแกรมอื่นใช้อยู่ กรุณาตั้งใหม่",
        NothingToMark = "ไม่พบสีที่ต้องแปะในกรอบนี้",
        TooManyColors = "กรอบนี้มีสีมากเกินไป (เช่น มีรูปภาพ) ลองลากกรอบให้พอดีกับกราฟ",
        NoMarksYet = "ยังไม่มีสัญลักษณ์บนจอ กดแปะสัญลักษณ์ก่อน",
        SavedAndCopied = path => $"บันทึกภาพแล้ว และคัดลอกไว้ในคลิปบอร์ด\n{path}\n(คลิกเพื่อเปิดภาพ)",
        SavedOnly = path => $"บันทึกภาพแล้ว\n{path}\n(คลิกเพื่อเปิดภาพ)",
        CopiedImageOnly = "คัดลอกภาพไว้ในคลิปบอร์ดแล้ว (บันทึกไฟล์ไม่สำเร็จ)",
        CaptureFailed = "แคปภาพไม่สำเร็จ",
        SettingsSaveFailed = "บันทึกการตั้งค่าไม่สำเร็จ",
        UnexpectedError = message => $"เกิดข้อผิดพลาด: {message}",

        PickHint = "คลิก = คัดลอก   Esc = ปิด",
        DragHint = "ลากกรอบรอบกราฟ  (Esc = ยกเลิก)",
        Copied = "คัดลอกแล้ว",
        KeyPanelTitle = "สัญลักษณ์สี",
        CaptureButton = "แคปภาพพร้อมสัญลักษณ์",
        RemoveMarks = "เลือกลบสัญลักษณ์",
        RemoveDone = "เสร็จ",
        RemoveHint = "คลิกสัญลักษณ์ = ลบตัวนั้น\nคลิกแถวในกล่อง = ลบทั้งสี",

        SettingsTitle = "ตั้งค่า — ตัวช่วยบอกสี",
        GroupLanguage = "ภาษา / Language",
        GroupHotkeys = "คีย์ลัด",
        HotkeyPick = "ดูสี",
        HotkeyMark = "แปะสัญลักษณ์",
        HotkeyPanel = "แสดง/ซ่อนแผง",
        HotkeyCapture = "แคปภาพพร้อมสัญลักษณ์",
        HotkeyHelp = "คลิกช่องแล้วกดปุ่มผสม เช่น Ctrl+Alt+C\n(Backspace = ล้าง)",
        GroupDetail = "ความละเอียดชื่อสี",
        LevelLabel = level => $"ระดับ {level}",
        GroupPanel = "แผงสัญลักษณ์",
        GroupStartup = "การเริ่มต้น",
        StartWithWindows = "เปิดโปรแกรมพร้อม Windows",
        StartupFailed = "ตั้งค่าเปิดพร้อม Windows ไม่สำเร็จ",
        PanelOpacity = "ความทึบของแผง",
        GroupSymbols = "สัญลักษณ์ของแต่ละสี",
        NoSymbol = "ไม่ต้องแปะ",
        ShapeNames = new Dictionary<SymbolShape, string>
        {
            [SymbolShape.Square] = "สี่เหลี่ยม",
            [SymbolShape.Triangle] = "สามเหลี่ยม",
            [SymbolShape.Circle] = "วงกลม",
            [SymbolShape.Diamond] = "ข้าวหลามตัด",
            [SymbolShape.Star] = "ดาว",
            [SymbolShape.Plus] = "บวก",
            [SymbolShape.Cross] = "กากบาท",
            [SymbolShape.Heart] = "หัวใจ",
            [SymbolShape.Pentagon] = "ห้าเหลี่ยม",
            [SymbolShape.Hexagon] = "หกเหลี่ยม",
            [SymbolShape.TriangleDown] = "สามเหลี่ยมคว่ำ",
            [SymbolShape.Crescent] = "พระจันทร์เสี้ยว",
        },
        Save = "บันทึก",
        Cancel = "ยกเลิก",
        Reset = "คืนค่าเริ่มต้น",
        CannotSave = "ยังบันทึกไม่ได้",
        MissingPick = "กรุณาตั้งคีย์ลัดดูสี",
        MissingMark = "กรุณาตั้งคีย์ลัดแปะสัญลักษณ์",
        MissingPanel = "กรุณาตั้งคีย์ลัดแสดง/ซ่อนแผง",
        MissingCapture = "กรุณาตั้งคีย์ลัดแคปภาพพร้อมสัญลักษณ์",

        HotkeyNeedsModifier = key => $"คีย์ลัด {key} ต้องมี Ctrl, Alt หรือ Win",
        HotkeyDuplicate = key => $"คีย์ลัด {key} ถูกใช้ซ้ำ",
        SameSymbol = (a, b) => $"สี{a}และสี{b}ใช้สัญลักษณ์เดียวกัน",
    };

    public static readonly UiText English = new()
    {
        BasicNames = "Red|Orange|Yellow|Green|Light blue|Blue|Purple|Pink|Brown|Gray|Black|White",
        ColorPhrase = name => name,
        ShadeLabel = (name, k) => $"{name} shade {k}",

        AppTitle = "Color Helper",
        MenuPick = "Identify color",
        MenuMark = "Mark chart with symbols",
        MenuClear = "Clear symbols",
        MenuCapture = "Capture with symbols",
        MenuTogglePanel = "Show/hide symbol panel",
        MenuSettings = "Settings…",
        MenuExit = "Exit",
        HotkeysTaken = keys => $"Shortcut {keys} is used by another program. Please choose another.",
        NothingToMark = "No colors to mark in this area.",
        TooManyColors = "Too many colors in this area (e.g. a picture). Try a box that fits the chart.",
        NoMarksYet = "No symbols on screen yet. Mark a chart first.",
        SavedAndCopied = path => $"Image saved and copied to the clipboard\n{path}\n(click to open)",
        SavedOnly = path => $"Image saved\n{path}\n(click to open)",
        CopiedImageOnly = "Image copied to the clipboard (saving the file failed)",
        CaptureFailed = "Capture failed",
        SettingsSaveFailed = "Could not save settings",
        UnexpectedError = message => $"Something went wrong: {message}",

        PickHint = "Click = copy   Esc = close",
        DragHint = "Drag a box around the chart  (Esc = cancel)",
        Copied = "Copied",
        KeyPanelTitle = "Color symbols",
        CaptureButton = "Capture with symbols",
        RemoveMarks = "Remove symbols…",
        RemoveDone = "Done",
        RemoveHint = "Click a symbol to remove it\nClick a legend row to remove that color",

        SettingsTitle = "Settings — Color Helper",
        GroupLanguage = "Language",
        GroupHotkeys = "Shortcuts",
        HotkeyPick = "Identify color",
        HotkeyMark = "Mark with symbols",
        HotkeyPanel = "Show/hide panel",
        HotkeyCapture = "Capture with symbols",
        HotkeyHelp = "Click a box, then press a key combination, e.g. Ctrl+Alt+C\n(Backspace = clear)",
        GroupDetail = "Color name detail",
        LevelLabel = level => $"Level {level}",
        GroupPanel = "Symbol panel",
        GroupStartup = "Startup",
        StartWithWindows = "Start with Windows",
        StartupFailed = "Could not change the Start with Windows setting",
        PanelOpacity = "Panel opacity",
        GroupSymbols = "Symbol for each color",
        NoSymbol = "No symbol",
        ShapeNames = new Dictionary<SymbolShape, string>
        {
            [SymbolShape.Square] = "Square",
            [SymbolShape.Triangle] = "Triangle",
            [SymbolShape.Circle] = "Circle",
            [SymbolShape.Diamond] = "Diamond",
            [SymbolShape.Star] = "Star",
            [SymbolShape.Plus] = "Plus",
            [SymbolShape.Cross] = "Cross",
            [SymbolShape.Heart] = "Heart",
            [SymbolShape.Pentagon] = "Pentagon",
            [SymbolShape.Hexagon] = "Hexagon",
            [SymbolShape.TriangleDown] = "Down triangle",
            [SymbolShape.Crescent] = "Crescent",
        },
        Save = "Save",
        Cancel = "Cancel",
        Reset = "Restore defaults",
        CannotSave = "Can't save yet",
        MissingPick = "Please set the Identify color shortcut",
        MissingMark = "Please set the Mark with symbols shortcut",
        MissingPanel = "Please set the Show/hide panel shortcut",
        MissingCapture = "Please set the Capture with symbols shortcut",

        HotkeyNeedsModifier = key => $"Shortcut {key} needs Ctrl, Alt or Win",
        HotkeyDuplicate = key => $"Shortcut {key} is used more than once",
        SameSymbol = (a, b) => $"{a} and {b} use the same symbol",
    };
}
