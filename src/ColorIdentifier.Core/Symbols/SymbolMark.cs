namespace ColorIdentifier.Core.Symbols;

/// <summary>A concrete symbol: shape, filled or outlined, and an optional shade number (3, 4, ...).</summary>
public readonly record struct SymbolMark(SymbolShape Shape, bool Filled, int? Number);
