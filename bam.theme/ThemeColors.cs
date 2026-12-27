namespace Bam.Theme;

/// <summary>
/// One mode's colours (light or dark).  Each sets a CSS custom property a site's stylesheet already reads; a null value
/// leaves the stylesheet's default in place.
/// </summary>
public sealed record ThemeColors
{
    /// <summary>Page background, <c>--bg</c>.</summary>
    public string? Background { get; init; }

    /// <summary>Text colour, <c>--fg</c>.</summary>
    public string? Foreground { get; init; }

    /// <summary>Quieter text such as taglines and footers, <c>--muted</c>.</summary>
    public string? Muted { get; init; }

    /// <summary>Links and buttons, <c>--accent</c>.</summary>
    public string? Accent { get; init; }

    /// <summary>Card background, <c>--card</c>.</summary>
    public string? Card { get; init; }

    /// <summary>Borders and rules, <c>--line</c>.</summary>
    public string? Line { get; init; }

    /// <summary>The "live" state, <c>--live</c>.</summary>
    public string? Live { get; init; }

    /// <summary>The "waiting" state, <c>--waiting</c>.</summary>
    public string? Waiting { get; init; }

    /// <summary>Whether any colour is set.</summary>
    public bool IsEmpty => !Declarations().Any(declaration => declaration.IsSet);

    /// <summary>
    /// Every colour with the CSS custom property it sets, in a fixed order, set or not.
    /// </summary>
    /// <returns>Eight declarations.</returns>
    public IReadOnlyList<ThemeDeclaration> Declarations()
    {
        return new List<ThemeDeclaration>
        {
            new ThemeDeclaration(nameof(Background), "--bg", Background),
            new ThemeDeclaration(nameof(Foreground), "--fg", Foreground),
            new ThemeDeclaration(nameof(Muted), "--muted", Muted),
            new ThemeDeclaration(nameof(Accent), "--accent", Accent),
            new ThemeDeclaration(nameof(Card), "--card", Card),
            new ThemeDeclaration(nameof(Line), "--line", Line),
            new ThemeDeclaration(nameof(Live), "--live", Live),
            new ThemeDeclaration(nameof(Waiting), "--waiting", Waiting),
        };
    }

    /// <summary>
    /// Throws <see cref="InvalidOperationException"/> when a colour isn't a single CSS value (see
    /// <see cref="ThemeValue"/>).
    /// </summary>
    /// <exception cref="InvalidOperationException">A colour isn't a single CSS value.</exception>
    public void Validate()
    {
        Validate(nameof(ThemeColors));
    }

    /// <summary>
    /// Throws <see cref="InvalidOperationException"/>, naming the colour under <paramref name="owner"/>, when a colour
    /// isn't a single CSS value.
    /// </summary>
    /// <param name="owner">The name the message gives the set, for example <c>SiteTheme.Dark</c>.</param>
    /// <exception cref="InvalidOperationException">A colour isn't a single CSS value.</exception>
    public void Validate(string owner)
    {
        foreach (ThemeDeclaration declaration in Declarations())
        {
            ThemeValue.Check(owner, declaration.Name, declaration.Value);
        }
    }
}
