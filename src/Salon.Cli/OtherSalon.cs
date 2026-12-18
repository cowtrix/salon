namespace Salon.Cli;

/// <summary>How salon starts this build again: as <paramref name="FileName"/> with <paramref name="Leading"/> before the rest.</summary>
internal sealed record OtherSalon(string FileName, IReadOnlyList<string> Leading);
