namespace ColorIdentifier.Core.Naming;

/// <summary>The 12 basic color names used at detail level 1 and for symbols.</summary>
public enum BasicColor { Red, Orange, Yellow, Green, LightBlue, Blue, Purple, Pink, Brown, Gray, Black, White }

public static class BasicColorNames
{
    private static readonly string[] ThaiNames =
        ["แดง", "ส้ม", "เหลือง", "เขียว", "ฟ้า", "น้ำเงิน", "ม่วง", "ชมพู", "น้ำตาล", "เทา", "ดำ", "ขาว"];

    /// <summary>Thai name without the "สี" prefix, e.g. "แดง".</summary>
    public static string Thai(this BasicColor c) => ThaiNames[(int)c];
}
