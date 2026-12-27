namespace Bam.Theme;

/// <summary>
/// One theme value and the CSS custom property it sets.
/// </summary>
/// <param name="Name">The property holding the value, for messages (for example <c>Accent</c>).</param>
/// <param name="Property">The CSS custom property it sets (for example <c>--accent</c>).</param>
/// <param name="Value">The value, or null to leave the stylesheet's default in place.</param>
public sealed record ThemeDeclaration(string Name, string Property, string? Value)
{
    /// <summary>Whether the value is set: not null, empty or white space.</summary>
    public bool IsSet => !string.IsNullOrWhiteSpace(Value);
}
